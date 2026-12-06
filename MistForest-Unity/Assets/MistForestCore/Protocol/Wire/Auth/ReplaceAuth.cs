using MistForest.Core.Protocol.Wire;

namespace MistForestCore.Protocol.Wire.Auth
{
    public struct ReplaceAuth
    {
        public string Type { get; set; }

        private ReplaceAuth(string type)
        {
            Type = type;
        }

        public static ReplaceAuth New()
        {
            return new(type: EnvelopeMsg.ReplaceAuth);
        }
    }
}
