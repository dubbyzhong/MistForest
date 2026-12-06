using System;
using MistForestCore.Utils;

namespace MistForest.Core.Protocol.Wire.Auth
{
    public struct CreateGuestRequest
    {
        public const string Path = "/api/auth/guest/create";
        public string Type { get; set; }
        public string DisplayName { get; set; }

        private CreateGuestRequest(string type, string displayName)
        {
            Type = type;
            DisplayName = displayName;
        }

        public static CreateGuestRequest New(string displayName)
        {
            return new(type: EnvelopeMsg.CreateGuest, displayName);
        }
    }

    public struct CreateGuestResponse
    {
        public string Type { get; set; }
        public string WebSocketTicket { get; set; }
        public DateTimeOffset SessionExpiresAt { get; set; }
        public CookieResponse CookieData;

        private CreateGuestResponse(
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

        public static CreateGuestResponse New(
            string webTicket,
            DateTimeOffset sessionExpiresAt,
            CookieResponse cookieData
        )
        {
            return new(EnvelopeMsg.CreateGuest, webTicket, sessionExpiresAt, cookieData);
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

    public class CreateGuestError : Error
    {
        public static readonly string ErrorType = EnvelopeMsg.Error(EnvelopeMsg.CreateGuest);
        public string Type { get; set; }
        public ErrorKind Kind { get; set; }

        public enum ErrorKind
        {
            ConflictDisplayName,
            InvalidDisplayName,
            DbError,
        }

        public static CreateGuestError? FromJson(string json, IJsonParser parser)
        {
            if (parser.Parse<CreateGuestError>(json) is not CreateGuestError error)
            {
                return null;
            }
            return error.Kind switch
            {
                ErrorKind.ConflictDisplayName => parser.Parse<ConflictDisplayName>(json),
                ErrorKind.InvalidDisplayName => parser.Parse<InvalidDisplayName>(json),
                ErrorKind.DbError => parser.Parse<DbError>(json),
                _ => throw new NotImplementedException(),
            };
        }

        public CreateGuestError()
            : this(null!) { }

        private CreateGuestError(string type)
        {
            Type = type;
        }

        public static CreateGuestError New(ErrorKind kind)
        {
            return new(ErrorType) { Kind = kind };
        }

        public class ConflictDisplayName : CreateGuestError
        {
            public string DisplayName { get; set; }

            public ConflictDisplayName()
                : this(null!, null!) { }

            private ConflictDisplayName(string type, string displayName)
                : base(type)
            {
                DisplayName = displayName;
            }

            public static ConflictDisplayName New(string displayName)
            {
                return new(ErrorType, displayName) { Kind = ErrorKind.ConflictDisplayName };
            }
        }

        public class InvalidDisplayName : CreateGuestError
        {
            public string DisplayName { get; set; }

            public InvalidDisplayName()
                : this(null!, null!) { }

            private InvalidDisplayName(string type, string displayName)
                : base(type)
            {
                DisplayName = displayName;
            }

            public static InvalidDisplayName New(string displayName)
            {
                return new(ErrorType, displayName) { Kind = ErrorKind.InvalidDisplayName };
            }
        }

        public class DbError : CreateGuestError
        {
            public DbError()
                : this(null!) { }

            private DbError(string type)
                : base(type) { }

            public static DbError New()
            {
                return new(ErrorType) { Kind = ErrorKind.DbError };
            }
        }
    }
}
