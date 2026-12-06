using System;

namespace MistForest.Core.Protocol
{
    public sealed partial class CookieOptionsAdapter
    {
        public bool HttpOnly { get; set; }
        public bool Secure { get; set; }
        public SameSiteMode SameSite { get; set; }
        public string Path { get; set; }
        public DateTimeOffset? Expires { get; set; }
        public bool IsEssential { get; set; }

        private CookieOptionsAdapter(string path)
        {
            Path = path;
        }

        public static CookieOptionsAdapter New(
            bool httpOnly,
            bool secure,
            SameSiteMode sameSite,
            string path,
            DateTimeOffset? expires,
            bool isEssential
        )
        {
            return new(path)
            {
                HttpOnly = httpOnly,
                Secure = secure,
                SameSite = sameSite,
                Expires = expires,
                IsEssential = isEssential,
            };
        }

        public enum SameSiteMode
        {
            Unspecified,
            Lax,
            Strict,
            None,
        }
    }
}
