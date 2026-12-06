using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MistForest.Server.Utils;
using Serilog;

namespace MistForest.Server.Auth
{
    public class AuthClean(IServiceScopeFactory scopeFactory) : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Program.ServerConfig.Auth.AuthCleanInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    try
                    {
                        await CleanAuthDataAsync(stoppingToken);
                    }
                    catch (OperationCanceledException e) when (e.CancellationToken == stoppingToken)
                    {
                        return;
                    }
                    catch (Exception e)
                    {
                        Log.Error($"Failed to clean auth data: {e.Message}");
                    }
                }
            }
            catch (OperationCanceledException e) when (e.CancellationToken == stoppingToken) { }
        }

        private async Task CleanAuthDataAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();

            AuthDbContext store = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

            DateTimeOffset now = DateTimeOffset.UtcNow;
            DateTimeOffset cutoff = now.AddDuration(
                -Program.ServerConfig.Auth.ExpirySavingDuration
            );

            int ticketCount = await store
                .WebSocketTickets.Where(ticket => ticket.ExpiresAt <= now)
                .ExecuteDeleteAsync(stoppingToken);

            int pendingCount = await store
                .PendingRegistrations.Where(pending =>
                    pending.ExpiresAt <= now && pending.NextSendAt <= now
                )
                .ExecuteDeleteAsync(stoppingToken);

            int sessionCount = await store
                .Sessions.Where(session =>
                    session.AbsoluteExpiresAt <= cutoff
                    || session.IdleExpiresAt <= cutoff
                    || session.RevokedAt != null && session.RevokedAt <= cutoff
                )
                .ExecuteDeleteAsync(stoppingToken);

            Log.Information(
                "Cleaned {TicketCount} tickets, {PendingCount} pending registrations and {SessionCount} sessions",
                ticketCount,
                pendingCount,
                sessionCount
            );
        }
    }
}
