using System;
using System.Threading;
using System.Threading.Tasks;
using MistForest.Core.Protocol.Wire.Auth;

namespace MistForest.Server.Auth.Email
{
    public interface IRegistrationEmailSender
    {
        Task<bool> SendCodeAsync(
            string emailKey,
            string code,
            TimeSpan expiredTime,
            Language language,
            CancellationToken cancellationToken
        );
    }
}
