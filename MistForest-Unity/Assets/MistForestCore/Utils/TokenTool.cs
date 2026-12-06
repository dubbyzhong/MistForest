using System;
using System.Security.Cryptography;
using System.Text;

namespace MistForest.Core.Utils
{
    public static class TokenTool
    {
        public static string CreateToken(int length)
        {
            byte[] bytes = new byte[length];
            RandomNumberGenerator.Fill(bytes);
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public static byte[] Hash(string token)
        {
            return SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(token));
        }
    }
}
