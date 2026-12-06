using System;
using MistForestCore.Utils;

namespace MistForest.Core.Protocol.Wire.Auth
{
    public struct RegisteredLoginRequest
    {
        public const string Path = "/api/auth/registered/login";
        public string Type { get; set; }
        public string LoginIdentifier { get; set; }
        public string Password { get; set; }

        private RegisteredLoginRequest(string type, string loginIdentifier, string password)
        {
            Type = type;
            LoginIdentifier = loginIdentifier;
            Password = password;
        }

        public static RegisteredLoginRequest New(string loginIdentifier, string password)
        {
            return new(EnvelopeMsg.RegisteredLogin, loginIdentifier, password);
        }

        public readonly CookieOptionsAdapter CookieOptions()
        {
            return CookieOptionsAdapter.New(
                httpOnly: true,
                secure: true,
                sameSite: CookieOptionsAdapter.SameSiteMode.Lax,
                path: "/",
                expires: null,
                isEssential: true
            );
        }
    }

    public struct RegisteredLoginResponse
    {
        public string Type { get; set; }
        public string WebSocketTicket { get; set; }
        public DateTimeOffset SessionExpiresAt { get; set; }
        public CookieResponse CookieData;

        private RegisteredLoginResponse(
            string type,
            string webTicket,
            DateTimeOffset sessionExpiresAt,
            CookieResponse cookieData
        )
        {
            Type = type;
            WebSocketTicket = webTicket;
            SessionExpiresAt = sessionExpiresAt;
            CookieData = cookieData;
        }

        public static RegisteredLoginResponse New(
            string webTicket,
            DateTimeOffset sessionExpiresAt,
            CookieResponse cookieData
        )
        {
            return new(EnvelopeMsg.RegisteredLogin, webTicket, sessionExpiresAt, cookieData);
        }

        public readonly CookieOptionsAdapter CookieOptions()
        {
            return CookieOptionsAdapter.New(
                httpOnly: true,
                secure: true,
                sameSite: CookieOptionsAdapter.SameSiteMode.Lax,
                path: "/",
                expires: SessionExpiresAt,
                isEssential: true
            );
        }

        public struct CookieResponse
        {
            public string SessionToken { get; set; }

            private CookieResponse(string sessionToken)
            {
                SessionToken = sessionToken;
            }

            public static CookieResponse New(string sessionToken)
            {
                return new(sessionToken);
            }
        }
    }

    public class RegisteredLoginError : Error
    {
        public string Type { get; set; }
        public ErrorKind Kind { get; set; }

        public enum ErrorKind
        {
            AccountNotFound,
            WrongPassword,
            DbError,
            InvalidSessionToken,
        }

        public RegisteredLoginError()
            : this(null!) { }

        private RegisteredLoginError(string type)
        {
            Type = type;
        }

        public static RegisteredLoginError New(ErrorKind kind)
        {
            return new(EnvelopeMsg.Error(EnvelopeMsg.RegisteredLogin)) { Kind = kind };
        }

        public static RegisteredLoginError? FromJson(string json, IJsonParser parser)
        {
            if (parser.Parse<RegisteredLoginError>(json) is not RegisteredLoginError error)
            {
                return null;
            }
            return error.Kind switch
            {
                ErrorKind.AccountNotFound => parser.Parse<AccountNotFound>(json),
                ErrorKind.WrongPassword => parser.Parse<WrongPassword>(json),
                ErrorKind.DbError => parser.Parse<DbError>(json),
                ErrorKind.InvalidSessionToken => parser.Parse<InvalidSessionToken>(json),
                _ => throw new NotImplementedException(),
            };
        }

        public class AccountNotFound : RegisteredLoginError
        {
            public string LoginIdentifier { get; set; }

            public AccountNotFound()
                : this(null!, null!) { }

            private AccountNotFound(string type, string loginIdentifier)
                : base(type)
            {
                LoginIdentifier = loginIdentifier;
            }

            public static AccountNotFound New(string loginIdentifier)
            {
                return new(EnvelopeMsg.Error(EnvelopeMsg.RegisteredLogin), loginIdentifier)
                {
                    Kind = ErrorKind.AccountNotFound,
                };
            }
        }

        public class WrongPassword : RegisteredLoginError
        {
            public WrongPassword()
                : base(null!) { }

            private WrongPassword(string type)
                : base(type) { }

            public static WrongPassword New()
            {
                return new(EnvelopeMsg.Error(EnvelopeMsg.RegisteredLogin))
                {
                    Kind = ErrorKind.WrongPassword,
                };
            }
        }

        public class DbError : RegisteredLoginError
        {
            public DbError()
                : base(null!) { }

            private DbError(string type)
                : base(type) { }

            public static DbError New()
            {
                return new(EnvelopeMsg.Error(EnvelopeMsg.RegisteredLogin))
                {
                    Kind = ErrorKind.DbError,
                };
            }
        }

        public class InvalidSessionToken : RegisteredLoginError
        {
            public InvalidSessionToken()
                : base(null!) { }

            private InvalidSessionToken(string type)
                : base(type) { }

            public static InvalidSessionToken New()
            {
                return new(EnvelopeMsg.Error(EnvelopeMsg.RegisteredLogin))
                {
                    Kind = ErrorKind.InvalidSessionToken,
                };
            }
        }
    }
}
