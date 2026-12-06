using System;
using MistForestCore.Utils;

namespace MistForest.Core.Protocol.Wire.Auth
{
    public struct RegisterStartRequest
    {
        public const string Path = "/auth/register/start";
        public string Type { get; set; }
        public string Email { get; set; }
        public string DisplayName { get; set; }
        public string Password { get; set; }
        public Language EmailLanguage { get; set; }

        private RegisterStartRequest(
            string type,
            string email,
            string displayName,
            string password,
            Language emailLanguage
        )
        {
            Type = type;
            Email = email;
            DisplayName = displayName;
            Password = password;
            EmailLanguage = emailLanguage;
        }

        public static RegisterStartRequest New(
            string email,
            string displayName,
            string password,
            Language emailLanguage
        )
        {
            return new(EnvelopeMsg.RegisterStart, email, displayName, password, emailLanguage);
        }
    }

    public struct RegisterStartResponse
    {
        public string Type { get; set; }
        public string RegistrationId { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset ResendAfter { get; set; }

        private RegisterStartResponse(
            string type,
            string registrationId,
            DateTimeOffset expiresAt,
            DateTimeOffset resendAfter
        )
        {
            Type = type;
            RegistrationId = registrationId;
            ExpiresAt = expiresAt;
            ResendAfter = resendAfter;
        }

        public static RegisterStartResponse New(
            string registrationId,
            DateTimeOffset expiresAt,
            DateTimeOffset resendAfter
        )
        {
            return new(EnvelopeMsg.RegisterStart, registrationId, expiresAt, resendAfter);
        }
    }

    public class RegisterStartError : Error
    {
        public static readonly string ErrorType = EnvelopeMsg.Error(EnvelopeMsg.RegisterStart);
        public string Type { get; set; }
        public ErrorKind Kind { get; set; }

        public enum ErrorKind
        {
            InvalidInput,
            TooManyRequests,
            DeliveryUnavailable,
            DbError,
        }

        public RegisterStartError()
            : this(null!) { }

        private RegisterStartError(string type)
        {
            Type = type;
        }

        public static RegisterStartError New(ErrorKind kind)
        {
            return new(ErrorType) { Kind = kind };
        }

        public static RegisterStartError? FromJson(string json, IJsonParser parser)
        {
            if (parser.Parse<RegisterStartError>(json) is not RegisterStartError error)
            {
                return null;
            }
            return error.Kind switch
            {
                ErrorKind.InvalidInput => parser.Parse<InvalidInput>(json),
                ErrorKind.TooManyRequests => parser.Parse<TooManyRequests>(json),
                ErrorKind.DeliveryUnavailable => parser.Parse<DeliveryUnavailable>(json),
                ErrorKind.DbError => parser.Parse<DbError>(json),
                _ => throw new NotImplementedException(),
            };
        }

        public class InvalidInput : RegisterStartError
        {
            public InvalidInput()
                : base(null!) { }

            private InvalidInput(string type)
                : base(type) { }

            public static InvalidInput New()
            {
                return new(ErrorType) { Kind = ErrorKind.InvalidInput };
            }
        }

        public class TooManyRequests : RegisterStartError
        {
            public TooManyRequests()
                : base(null!) { }

            private TooManyRequests(string type)
                : base(type) { }

            public static TooManyRequests New()
            {
                return new(ErrorType) { Kind = ErrorKind.TooManyRequests };
            }
        }

        public class DeliveryUnavailable : RegisterStartError
        {
            public DeliveryUnavailable()
                : base(null!) { }

            private DeliveryUnavailable(string type)
                : base(type) { }

            public static DeliveryUnavailable New()
            {
                return new(ErrorType) { Kind = ErrorKind.DeliveryUnavailable };
            }
        }

        public class DbError : RegisterStartError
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

    public struct RegisterVerifyRequest
    {
        public const string Path = "/auth/register/verify";
        public string Type { get; set; }
        public string Code { get; set; }
        public string RegistrationId { get; set; }

        private RegisterVerifyRequest(string type, string code, string registrationId)
        {
            Type = type;
            Code = code;
            RegistrationId = registrationId;
        }

        public static RegisterVerifyRequest New(string registrationId, string code)
        {
            return new(EnvelopeMsg.RegisterVerify, code, registrationId);
        }
    }

    public struct RegisterVerifyResponse
    {
        public string Type { get; set; }

        private RegisterVerifyResponse(string type)
        {
            Type = type;
        }

        public static RegisterVerifyResponse New()
        {
            return new(EnvelopeMsg.RegisterVerify);
        }
    }

    public class RegisterVerifyError : Error
    {
        public static readonly string ErrorType = EnvelopeMsg.Error(EnvelopeMsg.RegisterVerify);
        public string Type { get; set; }
        public ErrorKind Kind { get; set; }

        public enum ErrorKind
        {
            InvalidCode,
            UsernameTaken,
            EmailTaken,
            DbError,
        }

        public RegisterVerifyError()
            : this(null!) { }

        private RegisterVerifyError(string type)
        {
            Type = type;
        }

        public static RegisterVerifyError New(ErrorKind kind)
        {
            return new(ErrorType) { Kind = kind };
        }

        public static RegisterVerifyError? FromJson(string json, IJsonParser parser)
        {
            if (parser.Parse<RegisterVerifyError>(json) is not RegisterVerifyError error)
            {
                return null;
            }
            return error.Kind switch
            {
                ErrorKind.InvalidCode => parser.Parse<InvalidCode>(json),
                ErrorKind.UsernameTaken => parser.Parse<UsernameTaken>(json),
                ErrorKind.EmailTaken => parser.Parse<EmailTaken>(json),
                ErrorKind.DbError => parser.Parse<DbError>(json),
                _ => throw new NotImplementedException(),
            };
        }

        public class InvalidCode : RegisterVerifyError
        {
            public InvalidCode()
                : base(null!) { }

            private InvalidCode(string type)
                : base(type) { }

            public static InvalidCode New()
            {
                return new(ErrorType) { Kind = ErrorKind.InvalidCode };
            }
        }

        public class UsernameTaken : RegisterVerifyError
        {
            public UsernameTaken()
                : base(null!) { }

            private UsernameTaken(string type)
                : base(type) { }

            public static UsernameTaken New()
            {
                return new(ErrorType) { Kind = ErrorKind.UsernameTaken };
            }
        }

        public class EmailTaken : RegisterVerifyError
        {
            public EmailTaken()
                : base(null!) { }

            private EmailTaken(string type)
                : base(type) { }

            public static EmailTaken New()
            {
                return new(ErrorType) { Kind = ErrorKind.EmailTaken };
            }
        }

        public class DbError : RegisterVerifyError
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

    public enum Language
    {
        English,
        Chinese,
    }
}
