using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MistForest.Server
{
    public class PlayerSession
    {
        public string ConnectionId { get; set; }
        public string AccountId { get; set; }
        public WebSocket WebSocket { get; set; }
        private readonly SemaphoreSlim _sendLock = new(initialCount: 1, maxCount: 1);
        public Room? Room;

        private PlayerSession(string sessionId, string accountId, WebSocket webSocket)
        {
            ConnectionId = sessionId;
            WebSocket = webSocket;
            AccountId = accountId;
        }

        public static PlayerSession New(string sessionId, string accountId, WebSocket webSocket)
        {
            return new PlayerSession(sessionId, accountId, webSocket) { Room = null };
        }

        public async Task CloseOutputAsync(CancellationToken stoppingToken)
        {
            await CloseOutputAsyncWithStatus(
                WebSocket.CloseStatus ?? WebSocketCloseStatus.NormalClosure,
                WebSocket.CloseStatusDescription ?? "close session",
                stoppingToken
            );
        }

        public async Task CloseOutputAsyncWithStatus(
            WebSocketCloseStatus status,
            string description,
            CancellationToken stoppingToken
        )
        {
            CancellationTokenSource closeToken = new(Program.ServerConfig.CloseTimeout);
            await _sendLock.WaitAsync(stoppingToken);
            try
            {
                switch (WebSocket.State)
                {
                    case WebSocketState.Open:
                        await WebSocket.CloseAsync(status, description, closeToken.Token);
                        break;
                    case WebSocketState.CloseReceived:
                        await WebSocket.CloseOutputAsync(
                            WebSocket.CloseStatus ?? WebSocketCloseStatus.NormalClosure,
                            WebSocket.CloseStatusDescription ?? "close session",
                            stoppingToken
                        );
                        break;
                }
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public async Task SendAsync(string json, CancellationToken stoppingToken)
        {
            if (WebSocket.State is not WebSocketState.Open)
            {
                return;
            }

            await _sendLock.WaitAsync(stoppingToken);
            try
            {
                await WebSocket.SendAsync(
                    Encoding.UTF8.GetBytes(json).AsMemory(),
                    WebSocketMessageType.Text,
                    endOfMessage: true,
                    stoppingToken
                );
            }
            finally
            {
                _sendLock.Release();
            }
        }
    }
}
