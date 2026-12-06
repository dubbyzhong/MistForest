using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Core.Utils;
using MistForest.Server.Utils;
using MistForestCore.Utils;
using Npgsql;

namespace MistForest.Server.Auth
{
    public sealed class AuthService
    {
        private readonly AuthDbContext _store;
        private readonly IPasswordHasher<AuthAccount> _passwordHasher;

        private AuthService(AuthDbContext store, IPasswordHasher<AuthAccount> passwordHasher)
        {
            _store = store;
            _passwordHasher = passwordHasher;
        }

        public static AuthService New(
            AuthDbContext store,
            IPasswordHasher<AuthAccount> passwordHasher
        )
        {
            return new AuthService(store, passwordHasher);
        }

        public async Task<Result<CreateGuestResponse, CreateGuestError>> CreateGuestAsync(
            string displayName,
            CancellationToken cancellationToken
        )
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            string accountId = TokenTool.CreateToken(Program.ServerConfig.Auth.AccountIdBytes);

            if (await AuthTools.IsValidDisplayName(_store, displayName, cancellationToken) is false)
            {
                return new Err<CreateGuestResponse, CreateGuestError>(
                    CreateGuestError.InvalidDisplayName.New(displayName)
                );
            }

            AuthAccount account = AuthAccountBuilder
                .New()
                .SetAccountId(accountId)
                .SetKind(AccountType.Guest)
                .SetDisplayName(displayName)
                .SetCreatedAt(now)
                .Build()!;

            try
            {
                _store.Accounts.Add(account);
            }
            catch (DbUpdateException)
            {
                return new Err<CreateGuestResponse, CreateGuestError>(
                    CreateGuestError.DbError.New()
                );
            }

            DateTimeOffset idleExpiry = now.AddDuration(Program.ServerConfig.Auth.GuestIdleExpiry);
            DateTimeOffset absoluteExpiry = now.AddDuration(
                Program.ServerConfig.Auth.GuestAbsoluteExpiry
            );
            return (
                await IssueSessionAndTicketAsync(
                    account,
                    now,
                    idleExpiry,
                    absoluteExpiry,
                    cancellationToken
                )
            )
                .Map(issue => (issue as IInto<CreateGuestResponse>).Into())
                .MapErr(err => (err as IInto<CreateGuestError>).Into());
        }

        private async Task<Result<AuthIssue, AuthError>> IssueSessionAndTicketAsync(
            AuthAccount account,
            DateTimeOffset now,
            DateTimeOffset idleExpiresAt,
            DateTimeOffset absoluteExpiresAt,
            CancellationToken cancellationToken
        )
        {
            DateTimeOffset effectiveExpiry =
                idleExpiresAt <= absoluteExpiresAt ? idleExpiresAt : absoluteExpiresAt;
            DateTimeOffset ticketExpiry = now.Add(
                Program.ServerConfig.Auth.WebSocketTicketLifetime
            );
            string sessionToken = TokenTool.CreateToken(
                Program.ServerConfig.Auth.SessionTokenBytes
            );
            string ticket = TokenTool.CreateToken(Program.ServerConfig.Auth.WebTicketBytes);
            //TODO: add original expiry time.
            AuthSession authSession = AuthSessionBuilder
                .New()
                .SetSessionTokenHash(Convert.ToBase64String(TokenTool.Hash(sessionToken)))
                .SetAccount(account)
                .SetCreatedAt(now)
                .SetIdleExpiresAt(
                    effectiveExpiry.AddDuration(
                        Program.ServerConfig.Auth.DatabaseDeltaTimeFromCookie
                    )
                )
                .SetAbsoluteExpiresAt(
                    absoluteExpiresAt.AddDuration(
                        Program.ServerConfig.Auth.DatabaseDeltaTimeFromCookie
                    )
                )
                .Build()!;

            WebSocketTicket ticketRow = WebSocketTicketBuilder
                .New()
                .SetTicketHash(Convert.ToBase64String(TokenTool.Hash(ticket)))
                .SetAccount(account)
                .SetCreatedAt(now)
                .SetExpiresAt(ticketExpiry)
                .Build()!;

            try
            {
                _store.Sessions.Add(authSession);
                _store.WebSocketTickets.Add(ticketRow);
                await _store.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                return new Err<AuthIssue, AuthError>(new AuthError.DbError());
            }

            return new Ok<AuthIssue, AuthError>(
                new AuthIssue(
                    AccountId: account.AccountId,
                    DisplayName: account.DisplayName,
                    sessionToken,
                    WebSocketTicket: ticket,
                    SessionExpiresAt: effectiveExpiry
                )
            );
        }

        public async Task<Result<RestoreSessionResponse, RestoreSessionError>> RestoreSessionAsync(
            string sessionToken,
            CancellationToken cancellationToken
        )
        {
            string sessionTokenHash = Convert.ToBase64String(TokenTool.Hash(sessionToken));

            DateTimeOffset now = DateTimeOffset.UtcNow;
            if (
                await _store
                    .Sessions.Include(session => session.Account)
                    .FirstOrDefaultAsync(
                        session =>
                            session.SessionTokenHash == sessionTokenHash
                            && session.IdleExpiresAt > now
                            && session.AbsoluteExpiresAt > now,
                        cancellationToken
                    )
                is not AuthSession authSession
            )
            {
                return new Err<RestoreSessionResponse, RestoreSessionError>(
                    RestoreSessionError.InvalidSessionToken.New()
                );
            }

            await using var transaction = await _store.Database.BeginTransactionAsync(
                cancellationToken
            );
            int changed = await _store
                .Sessions.Where(session =>
                    session.Id == authSession.Id && session.RevokedAt == null
                )
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(session => session.RevokedAt, now),
                    cancellationToken
                );
            if (changed != 1)
            {
                return new Err<RestoreSessionResponse, RestoreSessionError>(
                    RestoreSessionError.InvalidSessionToken.New()
                );
            }

            DateTimeOffset idleExpiry = now.AddDuration(
                authSession.Account.Kind switch
                {
                    AccountType.Guest => Program.ServerConfig.Auth.GuestIdleExpiry,
                    AccountType.Registered => Program.ServerConfig.Auth.RegisteredIdleExpiry,
                    _ => throw new NotImplementedException(),
                }
            );
            DateTimeOffset absoluteExpiry = authSession.AbsoluteExpiresAt.AddDuration(
                -Program.ServerConfig.Auth.DatabaseDeltaTimeFromCookie
            );

            return (
                await IssueSessionAndTicketAsync(
                    authSession.Account,
                    now,
                    idleExpiry,
                    absoluteExpiry,
                    cancellationToken
                )
            )
                .Map(issue =>
                {
                    Task.Run(async () => await transaction.CommitAsync(cancellationToken)).Wait();
                    return (issue as IInto<RestoreSessionResponse>).Into();
                })
                .MapErr(err => (err as IInto<RestoreSessionError>).Into());
        }

        public async Task<
            Result<RegisteredLoginResponse, RegisteredLoginError>
        > RegisteredLoginAsync(
            RegisteredLoginRequest request,
            string? sessionToken,
            CancellationToken cancellationToken
        )
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.LoginIdentifier))
                {
                    return new Err<RegisteredLoginResponse, RegisteredLoginError>(
                        RegisteredLoginError.AccountNotFound.New(request.LoginIdentifier ?? "")
                    );
                }

                IQueryable<AuthAccount> accounts = _store.Accounts.Where(account =>
                    account.Kind == AccountType.Registered
                );
                if (request.LoginIdentifier.Contains('@'))
                {
                    var parsedEmail = ParseEmail.TryParseEmail(request.LoginIdentifier);
                    if (parsedEmail is null)
                    {
                        return new Err<RegisteredLoginResponse, RegisteredLoginError>(
                            RegisteredLoginError.AccountNotFound.New(request.LoginIdentifier)
                        );
                    }

                    string emailKey = parsedEmail.Value.emailKey;
                    accounts = accounts.Where(account => account.EmailKey == emailKey);
                }
                else
                {
                    accounts = accounts.Where(account =>
                        account.DisplayName == request.LoginIdentifier
                    );
                }

                AuthAccount[] matches = await accounts.Take(2).ToArrayAsync(cancellationToken);
                if (matches.Length == 0)
                {
                    return new Err<RegisteredLoginResponse, RegisteredLoginError>(
                        RegisteredLoginError.AccountNotFound.New(request.LoginIdentifier)
                    );
                }
                if (matches.Length > 1)
                {
                    return new Err<RegisteredLoginResponse, RegisteredLoginError>(
                        RegisteredLoginError.DbError.New()
                    );
                }

                AuthAccount account = matches[0];
                if (request.Password is null || account.PasswordHash is null)
                {
                    return new Err<RegisteredLoginResponse, RegisteredLoginError>(
                        RegisteredLoginError.WrongPassword.New()
                    );
                }
                string savedHash = account.PasswordHash;

                PasswordVerificationResult verification = _passwordHasher.VerifyHashedPassword(
                    account,
                    savedHash,
                    request.Password
                );

                if (verification is PasswordVerificationResult.Failed)
                {
                    return new Err<RegisteredLoginResponse, RegisteredLoginError>(
                        RegisteredLoginError.WrongPassword.New()
                    );
                }

                if (verification is PasswordVerificationResult.SuccessRehashNeeded)
                {
                    account.PasswordHash = _passwordHasher.HashPassword(account, request.Password);
                }

                DateTimeOffset now = DateTimeOffset.UtcNow;
                DateTimeOffset idleExpiry = now.AddDuration(
                    Program.ServerConfig.Auth.RegisteredIdleExpiry
                );
                DateTimeOffset absoluteExpiry = now.AddDuration(
                    Program.ServerConfig.Auth.RegisteredAbsoluteExpiry
                );

                if (
                    sessionToken is not null
                    && Convert.ToBase64String(TokenTool.Hash(sessionToken))
                        is string sessionTokenHash
                    && await _store.Sessions.FirstOrDefaultAsync(
                        session => session.SessionTokenHash == sessionTokenHash,
                        cancellationToken
                    )
                        is AuthSession authSession
                )
                {
                    _store.Sessions.Remove(authSession);
                }

                return (
                    await IssueSessionAndTicketAsync(
                        account,
                        now,
                        idleExpiry,
                        absoluteExpiry,
                        cancellationToken
                    )
                )
                    .Map(issue => (issue as IInto<RegisteredLoginResponse>).Into())
                    .MapErr(err => (err as IInto<RegisteredLoginError>).Into());
            }
            catch (PostgresException)
            {
                return new Err<RegisteredLoginResponse, RegisteredLoginError>(
                    RegisteredLoginError.DbError.New()
                );
            }
        }

        public async Task<AuthAccount?> ConsumeWebSocketTicketAsync(
            string ticketRaw,
            CancellationToken cancellationToken
        )
        {
            if (
                await _store
                    .WebSocketTickets.Include(ticketRow => ticketRow.Account)
                    .FirstOrDefaultAsync(
                        ticket =>
                            ticket.TicketHash == Convert.ToBase64String(TokenTool.Hash(ticketRaw)),
                        cancellationToken
                    )
                is not WebSocketTicket ticket
            )
            {
                return null;
            }
            DateTimeOffset now = DateTimeOffset.UtcNow;
            int update = await _store
                .WebSocketTickets.Where(ticketRow =>
                    ticketRow.Id == ticket.Id
                    && ticketRow.ConsumedAt == null
                    && ticketRow.ExpiresAt > now
                )
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(ticketRow => ticketRow.ConsumedAt, now),
                    cancellationToken
                );
            return update == 1 ? ticket.Account : null;
        }
    }
}
