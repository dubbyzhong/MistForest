using System;

namespace MistForest.Protocol
{
    public static class GeneralConfig
    {
        public const int MaxPasswordLength = 20;
        public const int MinPasswordLength = 6;
        public const int RegistrationCodeLength = 6;
        public const int MaxDisplayNameLength = 32;
        public const int MinEmailLength = 3;
        public const int MaxEmailLength = 254;
        public const int MaxLabelLength = 63;
        public static readonly TimeSpan RegistrationCodeInterval = TimeSpan.FromMinutes(1);
    }
}
