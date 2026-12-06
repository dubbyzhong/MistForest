using System;
using MistForestCore.Utils;

namespace MistForest.Core.Protocol.Wire.Auth
{
    public struct RestoreSessionRequest
    {
        public const string Path = "/api/auth/session/restore";
        public string Type { get; set; }

        private RestoreSessionRequest(string type)
        {
            Type = type;
        }

        public static RestoreSessionRequest New()
        {
            return new(EnvelopeMsg.RestoreSession);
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

    public struct RestoreSessionResponse
    {
        public string Type { get; set; }
        public string WebSocketTicket { get; set; }
        public DateTimeOffset SessionExpiresAt { get; set; }
        public CookieResponse CookieData;

        private RestoreSessionResponse(
            string type,
            string webTicket,
            CookieResponse cookieData,
            DateTimeOffset sessionExpiresAt
        )
        {
            Type = type;
            WebSocketTicket = webTicket;
            CookieData = cookieData;
            SessionExpiresAt = sessionExpiresAt;
        }

        public static RestoreSessionResponse New(
            string webSocketTicket,
            DateTimeOffset sessionExpiresAt,
            CookieResponse cookieData
        )
        {
            return new(EnvelopeMsg.RestoreSession, webSocketTicket, cookieData, sessionExpiresAt);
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

    public class RestoreSessionError : Error
    {
        public static readonly string ErrorType = EnvelopeMsg.Error(EnvelopeMsg.RestoreSession);
        public string Type { get; set; }
        public ErrorKind Kind { get; set; }

        public enum ErrorKind
        {
            InvalidSessionToken,
            DbError,
        }

        public RestoreSessionError()
            : this(null!) { }

        private RestoreSessionError(string type)
        {
            Type = type;
        }

        public static RestoreSessionError New(ErrorKind kind)
        {
            return new(ErrorType) { Kind = kind };
        }

        public static RestoreSessionError? FromJson(string json, IJsonParser parser)
        {
            if (parser.Parse<RestoreSessionError>(json) is not RestoreSessionError error)
            {
                return null;
            }
            return error.Kind switch
            {
                ErrorKind.InvalidSessionToken => parser.Parse<InvalidSessionToken>(json),
                ErrorKind.DbError => parser.Parse<DbError>(json),
                _ => throw new NotImplementedException(),
            };
        }

        public class InvalidSessionToken : RestoreSessionError
        {
            public InvalidSessionToken()
                : base(null!) { }

            private InvalidSessionToken(string type)
                : base(type) { }

            public static InvalidSessionToken New()
            {
                return new(ErrorType) { Kind = ErrorKind.InvalidSessionToken };
            }
        }

        public class DbError : RestoreSessionError
        {
            public DbError()
                : base(null!) { }

            private DbError(string type)
                : base(type) { }

            public static DbError New()
            {
                return new(ErrorType) { Kind = ErrorKind.DbError };
            }
        }
    }
}
