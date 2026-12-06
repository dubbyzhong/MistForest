using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MistForest.Protocol;

namespace MistForest.Server.Auth
{
    public static class AuthTools
    {
        public static async Task<bool> IsValidDisplayName(
            AuthDbContext store,
            string displayName,
            CancellationToken cancellationToken
        )
        {
            if (
                string.IsNullOrWhiteSpace(displayName)
                || displayName.Contains('@')
                || displayName.Length > GeneralConfig.MaxDisplayNameLength
            )
                return false;

            return !await store.Accounts.AsNoTracking().AnyAsync(
                account => account.Kind == AccountType.Guest && account.DisplayName == displayName,
                cancellationToken
            );
        }
    }
}
