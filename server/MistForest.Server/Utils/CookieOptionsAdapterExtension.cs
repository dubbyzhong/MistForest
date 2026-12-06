using System;
using Microsoft.AspNetCore.Http;
using MistForest.Core.Protocol;

namespace MistForest.Server.Utils
{
    public static class CookieOptionsAdapterExtension
    {
        public static CookieOptions IntoCookieOptions(this CookieOptionsAdapter adapter)
        {
            return new CookieOptions
            {
                HttpOnly = adapter.HttpOnly,
                Secure = adapter.Secure,
                SameSite = adapter.SameSite switch
                {
                    CookieOptionsAdapter.SameSiteMode.Unspecified => SameSiteMode.Unspecified,
                    CookieOptionsAdapter.SameSiteMode.Lax => SameSiteMode.Lax,
                    CookieOptionsAdapter.SameSiteMode.Strict => SameSiteMode.Strict,
                    CookieOptionsAdapter.SameSiteMode.None => SameSiteMode.None,
                    _ => throw new NotImplementedException(),
                },
                Path = adapter.Path,
                Expires = adapter.Expires,
                IsEssential = adapter.IsEssential,
            };
        }
    }
}
