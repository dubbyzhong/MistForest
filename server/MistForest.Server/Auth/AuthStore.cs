using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Protocol;
using MistForestCore.Utils;

namespace MistForest.Server.Auth
{
    [Index(nameof(AccountId), IsUnique = true)]
    [Index(nameof(Kind), nameof(DisplayName), IsUnique = true)]
    [Index(nameof(EmailKey))]
    public sealed class AuthAccount
    {
        [Key]
        public long Id { get; set; }
        public string AccountId { get; set; }
        public AccountType Kind { get; set; }

        [MaxLength(GeneralConfig.MaxDisplayNameLength)]
        public string DisplayName { get; set; }
        public string? PasswordHash { get; set; }
        public DateTimeOffset CreatedAt { get; set; }

        [MaxLength(GeneralConfig.MaxEmailLength)]
        public string? Email { get; set; }

        [MaxLength(GeneralConfig.MaxEmailLength)]
        public string? EmailKey { get; set; }

        private AuthAccount()
            : this(accountId: null!, displayName: null!) { }

        private AuthAccount(string accountId, string displayName)
        {
            AccountId = accountId;
            DisplayName = displayName;
        }

        public static AuthAccount New(
            string accountId,
            AccountType kind,
            string displayName,
            string? passwordHash,
            DateTimeOffset createdAt
        )
        {
            return new(accountId, displayName)
            {
                Id = 0,
                Kind = kind,
                PasswordHash = passwordHash,
                CreatedAt = createdAt,
            };
        }
    };

    public sealed class AuthAccountBuilder
    {
        private string? _accountId { get; set; }
        private AccountType? _kind { get; set; }
        private string? _displayName { get; set; }
        private string? _passwordHash { get; set; }
        private DateTimeOffset? _createdAt { get; set; }

        private AuthAccountBuilder() { }

        public static AuthAccountBuilder New()
        {
            return new AuthAccountBuilder();
        }

        public AuthAccountBuilder SetAccountId(string accountId)
        {
            _accountId = accountId;
            return this;
        }

        public AuthAccountBuilder SetKind(AccountType kind)
        {
            _kind = kind;
            return this;
        }

        public AuthAccountBuilder SetDisplayName(string displayName)
        {
            _displayName = displayName;
            return this;
        }

        public AuthAccountBuilder SetPasswordHash(string passwordHash)
        {
            _passwordHash = passwordHash;
            return this;
        }

        public AuthAccountBuilder SetCreatedAt(DateTimeOffset createdAt)
        {
            _createdAt = createdAt;
            return this;
        }

        public AuthAccount? Build()
        {
            if (
                _accountId is not string AccountId
                || _kind is not AccountType kind
                || _displayName is not string displayName
                || _createdAt is not DateTimeOffset createdAt
            )
            {
                return null;
            }
            return AuthAccount.New(
                accountId: _accountId,
                kind: kind,
                displayName: _displayName,
                passwordHash: _passwordHash,
                createdAt: createdAt
            );
        }
    }

    public enum AccountType : byte
    {
        Guest = 0,
        Registered = 1,
    }

    [Index(nameof(SessionTokenHash), IsUnique = true)]
    public sealed class AuthSession
    {
        [Key]
        public long Id { get; set; }
        public string SessionTokenHash { get; set; }
        public AuthAccount Account { get; set; }

        [ForeignKey(nameof(Account))]
        public long AccountEntityId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset IdleExpiresAt { get; set; }
        public DateTimeOffset AbsoluteExpiresAt { get; set; }
        public DateTimeOffset? RevokedAt { get; set; }

        private AuthSession()
            : this(null!, null!) { }

        private AuthSession(string sessionTokenHash, AuthAccount account)
        {
            SessionTokenHash = sessionTokenHash;
            Account = account;
        }

        public static AuthSession New(
            string sessionTokenHash,
            AuthAccount account,
            long accountEntityId,
            DateTimeOffset createdAt,
            DateTimeOffset idleExpiresAt,
            DateTimeOffset absoluteExpiresAt,
            DateTimeOffset? revokedAt
        )
        {
            return new(sessionTokenHash, account)
            {
                Id = 0,
                AccountEntityId = accountEntityId,
                CreatedAt = createdAt,
                IdleExpiresAt = idleExpiresAt,
                AbsoluteExpiresAt = absoluteExpiresAt,
                RevokedAt = revokedAt,
            };
        }
    }

    public sealed class AuthSessionBuilder
    {
        private string? _sessionTokenHash { get; set; }

        private AuthAccount? _account { get; set; }
        private long? _accountEntityId { get; set; }
        private DateTimeOffset? _createdAt { get; set; }
        private DateTimeOffset? _idleExpiresAt { get; set; }
        private DateTimeOffset? _absoluteExpiresAt { get; set; }
        private DateTimeOffset? _revokedAt { get; set; }

        private AuthSessionBuilder() { }

        public static AuthSessionBuilder New()
        {
            return new();
        }

        public AuthSessionBuilder SetSessionTokenHash(string sessionTokenHash)
        {
            _sessionTokenHash = sessionTokenHash;
            return this;
        }

        public AuthSessionBuilder SetAccount(AuthAccount account)
        {
            _account = account;
            return this;
        }

        public AuthSessionBuilder SetAccountEntityId(long accountEntityId)
        {
            _accountEntityId = accountEntityId;
            return this;
        }

        public AuthSessionBuilder SetCreatedAt(DateTimeOffset createdAt)
        {
            _createdAt = createdAt;
            return this;
        }

        public AuthSessionBuilder SetIdleExpiresAt(DateTimeOffset idleExpiresAt)
        {
            _idleExpiresAt = idleExpiresAt;
            return this;
        }

        public AuthSessionBuilder SetAbsoluteExpiresAt(DateTimeOffset absoluteExpiresAt)
        {
            _absoluteExpiresAt = absoluteExpiresAt;
            return this;
        }

        public AuthSessionBuilder SetRevokedAt(DateTimeOffset revokedAt)
        {
            _revokedAt = revokedAt;
            return this;
        }

        public AuthSession? Build()
        {
            if (
                _sessionTokenHash is not string sessionTokenHash
                || _createdAt is not DateTimeOffset createdAt
                || _idleExpiresAt is not DateTimeOffset idleExpiresAt
                || _absoluteExpiresAt is not DateTimeOffset absoluteExpiresAt
                || (_accountEntityId is null && _account is null)
            )
            {
                return null;
            }

            return AuthSession.New(
                sessionTokenHash: sessionTokenHash,
                account: _account!,
                accountEntityId: _accountEntityId ?? _account!.Id,
                createdAt: createdAt,
                idleExpiresAt: idleExpiresAt,
                absoluteExpiresAt: absoluteExpiresAt,
                revokedAt: _revokedAt
            );
        }
    }

    [Index(nameof(TicketHash), IsUnique = true)]
    public sealed class WebSocketTicket
    {
        [Key]
        public long Id { get; set; }
        public string TicketHash { get; set; }
        public AuthAccount Account { get; set; }

        [ForeignKey(nameof(Account))]
        public long AccountEntityId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? ConsumedAt { get; set; }

        private WebSocketTicket()
            : this(null!, null!) { }

        private WebSocketTicket(string ticketHash, AuthAccount account)
        {
            TicketHash = ticketHash;
            this.Account = account;
        }

        public static WebSocketTicket New(
            string ticketHash,
            AuthAccount account,
            long accountEntityId,
            DateTimeOffset createdAt,
            DateTimeOffset expiresAt,
            DateTimeOffset? consumedAt
        )
        {
            return new(ticketHash, account)
            {
                Id = 0,
                AccountEntityId = accountEntityId,
                CreatedAt = createdAt,
                ExpiresAt = expiresAt,
                ConsumedAt = consumedAt,
            };
        }
    }

    public sealed class WebSocketTicketBuilder
    {
        private string? _ticketHash { get; set; }
        private AuthAccount? _account { get; set; }
        private long? _accountEntityId { get; set; }
        private DateTimeOffset? _createdAt { get; set; }
        private DateTimeOffset? _expiresAt { get; set; }
        private DateTimeOffset? _consumedAt { get; set; }

        private WebSocketTicketBuilder() { }

        public static WebSocketTicketBuilder New()
        {
            return new();
        }

        public WebSocketTicketBuilder SetTicketHash(string ticketHash)
        {
            _ticketHash = ticketHash;
            return this;
        }

        public WebSocketTicketBuilder SetAccount(AuthAccount account)
        {
            _account = account;
            return this;
        }

        public WebSocketTicketBuilder SetAccountEntityId(long accountEntityId)
        {
            _accountEntityId = accountEntityId;
            return this;
        }

        public WebSocketTicketBuilder SetCreatedAt(DateTimeOffset createdAt)
        {
            _createdAt = createdAt;
            return this;
        }

        public WebSocketTicketBuilder SetExpiresAt(DateTimeOffset expiresAt)
        {
            _expiresAt = expiresAt;
            return this;
        }

        public WebSocketTicketBuilder SetConsumedAt(DateTimeOffset consumedAt)
        {
            _consumedAt = consumedAt;
            return this;
        }

        public WebSocketTicket? Build()
        {
            if (
                _ticketHash is not string ticketHash
                || _createdAt is not DateTimeOffset createdAt
                || _expiresAt is not DateTimeOffset expiresAt
                || (_accountEntityId is null && _account is null)
            )
            {
                return null;
            }

            return WebSocketTicket.New(
                ticketHash: ticketHash,
                account: _account!,
                accountEntityId: _accountEntityId ?? _account!.Id,
                createdAt: createdAt,
                expiresAt: expiresAt,
                consumedAt: _consumedAt
            );
        }
    }

    public sealed record AuthIssue(
        string AccountId,
        string DisplayName,
        string SessionToken,
        string WebSocketTicket,
        DateTimeOffset SessionExpiresAt
    ) : IInto<CreateGuestResponse>, IInto<RestoreSessionResponse>, IInto<RegisteredLoginResponse>
    {
        RestoreSessionResponse IInto<RestoreSessionResponse>.Into()
        {
            return RestoreSessionResponse.New(
                WebSocketTicket,
                SessionExpiresAt,
                RestoreSessionResponse.CookieResponse.New(SessionToken)
            );
        }

        CreateGuestResponse IInto<CreateGuestResponse>.Into()
        {
            return CreateGuestResponse.New(
                WebSocketTicket,
                SessionExpiresAt,
                CreateGuestResponse.CookieResponse.New(SessionToken)
            );
        }

        RegisteredLoginResponse IInto<RegisteredLoginResponse>.Into()
        {
            return RegisteredLoginResponse.New(
                WebSocketTicket,
                SessionExpiresAt,
                RegisteredLoginResponse.CookieResponse.New(SessionToken)
            );
        }
    }

    public abstract record AuthError
        : IInto<CreateGuestError>,
            IInto<RestoreSessionError>,
            IInto<RegisteredLoginError>
    {
        CreateGuestError IInto<CreateGuestError>.Into()
        {
            return IntoCreateGuestError();
        }

        RestoreSessionError IInto<RestoreSessionError>.Into()
        {
            return IntoRestoreSessionError();
        }

        RegisteredLoginError IInto<RegisteredLoginError>.Into()
        {
            return IntoRegisteredLoginError();
        }

        protected abstract CreateGuestError IntoCreateGuestError();

        protected abstract RestoreSessionError IntoRestoreSessionError();

        protected abstract RegisteredLoginError IntoRegisteredLoginError();

        public sealed record DbError() : AuthError
        {
            protected override CreateGuestError IntoCreateGuestError()
            {
                return CreateGuestError.DbError.New();
            }

            protected override RestoreSessionError IntoRestoreSessionError()
            {
                return RestoreSessionError.DbError.New();
            }

            protected override RegisteredLoginError IntoRegisteredLoginError()
            {
                return RegisteredLoginError.DbError.New();
            }
        }
    }

    public sealed record RotatedAuthSession(AuthAccount Account, DateTimeOffset SessionExpiresAt);

    public sealed record PasswordLoginRequest(string UserName, string Password);

    public class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
    {
        public DbSet<AuthAccount> Accounts { get; set; } = null!;
        public DbSet<AuthSession> Sessions { get; set; } = null!;
        public DbSet<WebSocketTicket> WebSocketTickets { get; set; } = null!;
        public DbSet<PendingRegistration> PendingRegistrations { get; set; } = null!;
    }

    [Index(nameof(EmailKey), IsUnique = true)]
    public sealed class PendingRegistration
    {
        [Key]
        public long Id { get; set; }

        public string RegistrationId { get; set; } = null!;

        [MaxLength(GeneralConfig.MaxEmailLength)]
        public string Email { get; set; } = null!;

        [MaxLength(GeneralConfig.MaxEmailLength)]
        public string EmailKey { get; set; } = null!;
        public string CodeMac { get; set; } = null!;
        public string DisplayName { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset NextSendAt { get; set; }
    }
}
