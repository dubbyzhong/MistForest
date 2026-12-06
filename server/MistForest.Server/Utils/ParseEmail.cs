using System;
using System.Globalization;
using System.Text;
using MimeKit;
using MistForest.Protocol;

namespace MistForest.Server.Utils
{
    public static class ParseEmail
    {
        public static (string email, string emailKey)? TryParseEmail(string input)
        {
            string email = input.Trim();
            if (email.Length is > GeneralConfig.MaxEmailLength or < GeneralConfig.MinEmailLength)
            {
                return null;
            }
            foreach (char ch in email)
            {
                if (char.IsControl(ch) || ch is '\u2029' or '\u2028')
                {
                    return null;
                }
            }

            ParserOptions options = new()
            {
                AddressParserComplianceMode = RfcComplianceMode.Strict,
                AllowAddressesWithoutDomain = false,
                AllowUnquotedCommasInAddresses = false,
            };
            if (
                MailboxAddress.TryParse(options, email, out var parsedEmail) is false
                || parsedEmail is null
                || string.IsNullOrEmpty(parsedEmail.Name) is false
                || parsedEmail.Route.Count != 0
                || string.Equals(parsedEmail.Address, email, StringComparison.Ordinal)
                    is false
                || string.IsNullOrEmpty(parsedEmail.LocalPart)
                || string.IsNullOrEmpty(parsedEmail.Domain)
                || parsedEmail.Domain.StartsWith('[')
            )
            {
                return null;
            }

            string localKey = parsedEmail.LocalPart;
            if (localKey.Contains('"') || localKey.Contains('\\'))
            {
                if (
                    TryCanonicalizeQuotedLocal(localKey, parsedEmail.Domain, options)
                    is not string newLocalKey
                )
                    return null;
                localKey = newLocalKey;
            }

            string domainKey;
            try
            {
                domainKey = new IdnMapping { UseStd3AsciiRules = true }
                    .GetAscii(parsedEmail.Domain)
                    .ToLowerInvariant();
            }
            catch (ArgumentException)
            {
                return null;
            }
            foreach (string label in domainKey.Split('.'))
                if (label.Length is < 1 or > GeneralConfig.MaxLabelLength)
                    return null;

            string key = $"{localKey}@{domainKey}";
            if (
                Encoding.UTF8.GetByteCount(key) > GeneralConfig.MaxEmailLength
                || Encoding.UTF8.GetByteCount(email) > GeneralConfig.MaxEmailLength
            )
            {
                return null;
            }

            return (email, key);
        }

        private static string? TryCanonicalizeQuotedLocal(
            string raw,
            string domain,
            ParserOptions options
        )
        {
            if (raw.Length < 2 || raw.StartsWith('"') is false || raw.EndsWith('"') is false)
            {
                return null;
            }
            var decoded = new StringBuilder(raw.Length - 2);
            for (int i = 1; i < raw.Length - 1; ++i)
            {
                char ch = raw[i];
                if (ch == '\\')
                {
                    ++i;
                    if (i >= raw.Length - 1)
                    {
                        return null;
                    }
                    ch = raw[i];
                }
                decoded.Append(ch);
            }
            if (decoded.Length == 0)
                return null;

            string content = decoded.ToString();
            string candidate = $"{content}@{domain}";
            if (
                MailboxAddress.TryParse(options, candidate, out MailboxAddress? plain)
                && plain is not null
                && string.IsNullOrEmpty(plain.Name)
                && plain.Route.Count == 0
                && string.Equals(plain.Address, candidate, StringComparison.Ordinal)
                && string.Equals(plain.LocalPart, content, StringComparison.Ordinal)
            )
            {
                return content;
            }

            var quoted = new StringBuilder(content.Length + 2).Append('"');
            foreach (char ch in content)
            {
                if (ch is '"' or '\\')
                    quoted.Append('\\');
                quoted.Append(ch);
            }
            return quoted.Append('"').ToString();
        }
    }
}
