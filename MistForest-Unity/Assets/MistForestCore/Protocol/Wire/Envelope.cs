namespace MistForest.Core.Protocol.Wire
{
    public struct EnvelopeMsg
    {
        public string Type { get; set; }

        public readonly bool IsError()
        {
            return Type.StartsWith(ErrorPrefix);
        }

        private EnvelopeMsg(string type)
        {
            Type = type;
        }

        public static EnvelopeMsg New(string type)
        {
            return new(type);
        }

        public const string ErrorPrefix = "error-";
        public const string CreateGuest = "createGuest";
        public const string Authenticate = "authenticate";
        public const string RestoreSession = "restoreSession";
        public const string RegisteredLogin = "registeredLogin";
        public const string RegisterStart = "registerStart";
        public const string RegisterVerify = "registerVerify";
        public const string ReplaceAuth = "replaceAuth";
        public const string CreateRoom = "createRoom";

        public static string Error(string Type)
        {
            return $"{ErrorPrefix}{Type}";
        }
    }

    public interface IJsonParser
    {
        T? Parse<T>(string json);
        string IntoJson<T>(T obj);
    }
}
