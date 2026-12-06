using System;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MistForest.Core.Protocol.Wire;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Core.Utils;
using MistForest.Protocol;
using MistForest.Server.Utils;
using MistForestCore.Utils;
using Npgsql;
using Serilog;

namespace MistForest.Server.Auth.Email
{
    public sealed class RegistrationService(
        AuthDbContext store,
        IPasswordHasher<AuthAccount> passwordHasher,
        RegistrationCodeMac codeMac,
        IRegistrationEmailSender emailSender
    )
    {
        private readonly AuthDbContext _store = store;
        private readonly IPasswordHasher<AuthAccount> _passwordHasher = passwordHasher;
        private readonly RegistrationCodeMac _codeMac = codeMac;
        private readonly IRegistrationEmailSender _emailSender = emailSender;

        public async Task<Result<RegisterStartResponse, RegisterStartError>> StartAsync(
            RegisterStartRequest request,
            CancellationToken cancellationToken
        )
        {
            if (
                request.Type != EnvelopeMsg.RegisterStart
                || request.Email is null
                || request.DisplayName is null
                || string.IsNullOrWhiteSpace(request.DisplayName)
                || request.DisplayName.Contains('@')
                || request.DisplayName.Length > GeneralConfig.MaxDisplayNameLength
                || request.Password is null
                || request.Password.Length
                    is < GeneralConfig.MinPasswordLength
                        or > GeneralConfig.MaxPasswordLength
                || request.EmailLanguage is not (Language.English or Language.Chinese)
            )
            {
                return new Err<RegisterStartResponse, RegisterStartError>(
                    RegisterStartError.InvalidInput.New()
                );
            }

            var parsedEmail = ParseEmail.TryParseEmail(request.Email);
            if (parsedEmail is null)
            {
                return new Err<RegisterStartResponse, RegisterStartError>(
                    RegisterStartError.InvalidInput.New()
                );
            }

            var (email, emailKey) = parsedEmail.Value;
            DateTimeOffset now = DateTimeOffset.UtcNow;
            string registrationId = TokenTool.CreateToken(
                Program.ServerConfig.Auth.RegistrationIdLength
            );
            string code = RegistrationCodeMac.NewCode();
            DateTimeOffset expiresAt = now.Add(Program.ServerConfig.Auth.RegistrationCodeExpiry);
            DateTimeOffset resendAfter = now.Add(GeneralConfig.RegistrationCodeInterval);
            string codeMac = _codeMac.Compute(registrationId, code);
            string passwordHash = _passwordHasher.HashPassword(null!, request.Password);

            bool saved = false;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    PendingRegistration? pending = await _store
                        .PendingRegistrations.AsNoTracking()
                        .SingleOrDefaultAsync(
                            current => current.EmailKey == emailKey,
                            cancellationToken
                        );

                    if (pending is not null && pending.NextSendAt > now)
                    {
                        Log.Information(
                            "Registration email not attempted: resend cooldown is active"
                        );
                        return new Err<RegisterStartResponse, RegisterStartError>(
                            RegisterStartError.TooManyRequests.New()
                        );
                    }

                    if (pending is null)
                    {
                        _store.PendingRegistrations.Add(
                            new PendingRegistration
                            {
                                RegistrationId = registrationId,
                                Email = email,
                                EmailKey = emailKey,
                                CodeMac = codeMac,
                                CreatedAt = now,
                                ExpiresAt = expiresAt,
                                NextSendAt = resendAfter,
                                DisplayName = request.DisplayName,
                                PasswordHash = passwordHash,
                            }
                        );
                        await _store.SaveChangesAsync(cancellationToken);
                        saved = true;
                        break;
                    }

                    int replaced = await _store
                        .PendingRegistrations.Where(current =>
                            current.Id == pending.Id && current.NextSendAt <= now
                        )
                        .ExecuteUpdateAsync(
                            setters =>
                                setters
                                    .SetProperty(current => current.RegistrationId, registrationId)
                                    .SetProperty(current => current.Email, email)
                                    .SetProperty(current => current.CodeMac, codeMac)
                                    .SetProperty(current => current.CreatedAt, now)
                                    .SetProperty(current => current.ExpiresAt, expiresAt)
                                    .SetProperty(current => current.NextSendAt, resendAfter)
                                    .SetProperty(
                                        current => current.DisplayName,
                                        request.DisplayName
                                    )
                                    .SetProperty(current => current.PasswordHash, passwordHash),
                            cancellationToken
                        );
                    if (replaced == 1)
                    {
                        saved = true;
                        break;
                    }
                    if (replaced > 1)
                    {
                        return new Err<RegisterStartResponse, RegisterStartError>(
                            RegisterStartError.DbError.New()
                        );
                    }
                    // Another request changed the pending registration; read it again.
                }
                catch (DbUpdateException exception)
                    when (exception.InnerException is PostgresException pg
                        && pg.SqlState == PostgresErrorCodes.UniqueViolation
                        && pg.ConstraintName == "ix_pending_registrations_email_key"
                    )
                {
                    foreach (var entry in exception.Entries)
                        entry.State = EntityState.Detached;
                }
                catch (DbUpdateException)
                {
                    return new Err<RegisterStartResponse, RegisterStartError>(
                        RegisterStartError.DbError.New()
                    );
                }
                catch (DbException)
                {
                    return new Err<RegisterStartResponse, RegisterStartError>(
                        RegisterStartError.DbError.New()
                    );
                }
            }

            if (!saved)
            {
                return new Err<RegisterStartResponse, RegisterStartError>(
                    RegisterStartError.DbError.New()
                );
            }

            try
            {
                if (
                    !await _emailSender.SendCodeAsync(
                        emailKey,
                        code,
                        Program.ServerConfig.Auth.RegistrationCodeExpiry,
                        request.EmailLanguage,
                        cancellationToken
                    )
                )
                {
                    Log.Warning(
                        "Registration email was not submitted; pending cooldown remains active"
                    );
                    return new Err<RegisterStartResponse, RegisterStartError>(
                        RegisterStartError.DeliveryUnavailable.New()
                    );
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                Log.Warning(
                    "Registration email failed with {ExceptionType}; pending cooldown remains active",
                    exception.GetType().Name
                );
                return new Err<RegisterStartResponse, RegisterStartError>(
                    RegisterStartError.DeliveryUnavailable.New()
                );
            }

            return new Ok<RegisterStartResponse, RegisterStartError>(
                RegisterStartResponse.New(registrationId, expiresAt, resendAfter)
            );
        }

        public async Task<Result<RegisterVerifyResponse, RegisterVerifyError>> RegisterVerifyAsync(
            RegisterVerifyRequest request,
            CancellationToken cancellationToken
        )
        {
            if (
                request.Type != EnvelopeMsg.RegisterVerify
                || string.IsNullOrWhiteSpace(request.RegistrationId)
                || request.Code is null
                || request.Code.Length != GeneralConfig.RegistrationCodeLength
            )
            {
                return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyError.InvalidCode.New()
                );
            }
            if (request.Code.Any(digit => digit is < '0' or > '9'))
                return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyError.InvalidCode.New()
                );

            try
            {
                await using var scope = await _store.Database.BeginTransactionAsync(
                    cancellationToken
                );
                PendingRegistration? pending =
                    await _store.PendingRegistrations.SingleOrDefaultAsync(
                        x => x.RegistrationId == request.RegistrationId,
                        cancellationToken
                    );
                DateTimeOffset now = DateTimeOffset.UtcNow;
                if (
                    pending is null
                    || pending.ExpiresAt <= now
                    || !_codeMac.Verify(request.RegistrationId, request.Code, pending.CodeMac)
                )
                {
                    return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                        RegisterVerifyError.InvalidCode.New()
                    );
                }

                if (
                    await _store.Accounts.AnyAsync(
                        account => account.EmailKey == pending.EmailKey,
                        cancellationToken
                    )
                )
                {
                    return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                        RegisterVerifyError.EmailTaken.New()
                    );
                }
                if (
                    await _store.Accounts.AnyAsync(
                        account =>
                            account.Kind == AccountType.Registered
                            && account.DisplayName == pending.DisplayName,
                        cancellationToken
                    )
                )
                {
                    return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                        RegisterVerifyError.UsernameTaken.New()
                    );
                }

                int removed = await _store
                    .PendingRegistrations.Where(current =>
                        current.Id == pending.Id
                        && current.RegistrationId == request.RegistrationId
                        && current.CodeMac == pending.CodeMac
                    )
                    .ExecuteDeleteAsync(cancellationToken);
                if (removed != 1)
                {
                    return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                        RegisterVerifyError.InvalidCode.New()
                    );
                }

                AuthAccount account = AuthAccountBuilder
                    .New()
                    .SetAccountId(TokenTool.CreateToken(Program.ServerConfig.Auth.AccountIdBytes))
                    .SetKind(AccountType.Registered)
                    .SetDisplayName(pending.DisplayName)
                    .SetPasswordHash(pending.PasswordHash)
                    .SetCreatedAt(now)
                    .Build()!;
                account.Email = pending.Email;
                account.EmailKey = pending.EmailKey;

                _store.Accounts.Add(account);
                await _store.SaveChangesAsync(cancellationToken);
                await scope.CommitAsync(cancellationToken);
                return new Ok<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyResponse.New()
                );
            }
            catch (DbUpdateConcurrencyException)
            {
                return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyError.InvalidCode.New()
                );
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException pg
                    && pg.SqlState == PostgresErrorCodes.UniqueViolation
                    && pg.ConstraintName == "ix_accounts_kind_display_name"
                )
            {
                return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyError.UsernameTaken.New()
                );
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException pg
                    && pg.SqlState == PostgresErrorCodes.UniqueViolation
                    && pg.ConstraintName == "ix_accounts_email_key"
                )
            {
                return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyError.EmailTaken.New()
                );
            }
            catch (DbUpdateException)
            {
                return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyError.DbError.New()
                );
            }
            catch (DbException)
            {
                return new Err<RegisterVerifyResponse, RegisterVerifyError>(
                    RegisterVerifyError.DbError.New()
                );
            }
        }
    }
}
