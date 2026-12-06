using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using MistForest.Protocol;

namespace MistForest.Server.Auth.Email
{
    public sealed class RegistrationCodeMac
    {
        private readonly byte[] _key;

        private RegistrationCodeMac(byte[] key)
        {
            _key = key;
        }

        public static RegistrationCodeMac? FromConfiguration(IConfiguration configuration)
        {
            var strKey = configuration.GetSection("Auth:EmailCodeKey").Value;
            if (strKey is null)
            {
                return null;
            }
            byte[] key = Convert.FromBase64String(strKey);
            if (key.Length < 32)
            {
                return null;
            }
            return new(key);
        }

        public static string NewCode()
        {
            int exclusiveUpperBound = 1;
            for (int i = 0; i < GeneralConfig.RegistrationCodeLength; i++)
                exclusiveUpperBound = checked(exclusiveUpperBound * 10);

            return RandomNumberGenerator
                .GetInt32(exclusiveUpperBound)
                .ToString($"D{GeneralConfig.RegistrationCodeLength}", CultureInfo.InvariantCulture);
        }

        public string Compute(string registrationId, string code)
        {
            byte[] data = Encoding.UTF8.GetBytes($"{registrationId}:{code}");
            return Convert.ToBase64String(HMACSHA256.HashData(_key, data));
        }

        public bool Verify(string registrationId, string code, string storedMac)
        {
            if (code is null || code.Length != GeneralConfig.RegistrationCodeLength)
            {
                return false;
            }
            foreach (char digit in code)
            {
                if (digit is < '0' or > '9')
                    return false;
            }

            try
            {
                return CryptographicOperations.FixedTimeEquals(
                    Convert.FromBase64String(storedMac),
                    Convert.FromBase64String(Compute(registrationId, code))
                );
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
