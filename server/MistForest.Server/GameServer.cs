using System;
using System.Buffers;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MistForest.Core.Protocol.Wire;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Core.Protocol.Wire.Lobby;
using MistForest.Core.Utils;
using MistForest.Server.Auth;
using MistForest.Server.Manager;
using MistForest.Server.Utils;
using MistForestCore.Protocol.Wire.Auth;
using Serilog;

namespace MistForest.Server
{
    public class GameServer(IServiceScopeFactory scopeFactory) : BackgroundService
    {
        private static readonly ConnectionManager _connectionManager = new();
        private readonly RoomManager _roomManager = new();
        private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

        private readonly Channel<InboundMessage> _globalMsgChannel =
            Channel.CreateBounded<InboundMessage>(
                new BoundedChannelOptions(Program.ServerConfig.GlobalMsgCapacity)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = true,
                    SingleWriter = false,
                }
            );

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await foreach (
                    InboundMessage message in _globalMsgChannel.Reader.ReadAllAsync(stoppingToken)
                )
                {
                    Func<Task> task = message switch
                    {
                        ClientPayload clientPayload => async () =>
                        {
                            if (_connectionManager.IsExisted(clientPayload.Session) is false)
                            {
                                return;
                            }
                            if (clientPayload.IsLobbyMessage())
                            {
                                await HandleLobbyMessage(clientPayload, stoppingToken);
                            }
                        },
                        ClientDisconnected clientDisconnected => async () =>
                            await HandleDisconnected(clientDisconnected, stoppingToken),
                        RoomPayload roomPayload => async () => await HandleRoomPayload(roomPayload),
                        _ => throw new NotImplementedException(),
                    };
                    await task();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                Log.Information("GameServer stopped");
            }
            finally
            {
                await _roomManager.StopAllAsync();
            }
        }

        private async Task HandleLobbyMessage(
            ClientPayload clientPayload,
            CancellationToken stoppingToken
        )
        {
            switch (clientPayload.Type())
            {
                case EnvelopeMsg.CreateRoom:
                    await CreateRoom(clientPayload, stoppingToken);
                    break;
            }
        }

        private async Task HandleRoomPayload(RoomPayload roomPayload)
        {
            Func<Task> task = roomPayload switch
            {
                RoomPayload.RoomCompleted roomCompleted => async () =>
                    await CompleteRoom(roomCompleted),
                _ => throw new NotImplementedException(),
            };
            await task();
        }

        private async Task CompleteRoom(RoomPayload.RoomCompleted roomCompleted)
        {
            _roomManager.RemoveIfExisted(roomCompleted.Room);
        }

        private async Task CreateRoom(ClientPayload clientPayload, CancellationToken stoppingToken)
        {
            CreateRoomRequest createRoomRequest;
            try
            {
                createRoomRequest = JsonSerializer.Deserialize<CreateRoomRequest>(
                    clientPayload.Data.Span,
                    Program.JsonOptions
                );
            }
            catch (JsonException)
            {
                await clientPayload.Session.CloseOutputAsyncWithStatus(
                    WebSocketCloseStatus.PolicyViolation,
                    "Invalid JSON",
                    stoppingToken
                );
                return;
            }

            if (
                Room.FromMsg(
                    ref createRoomRequest,
                    clientPayload.Session.ConnectionId,
                    Program.ServerConfig,
                    _globalMsgChannel
                )
                is not Room room
            )
            {
                await clientPayload.Session.CloseOutputAsyncWithStatus(
                    WebSocketCloseStatus.InvalidPayloadData,
                    "Invalid room configuration",
                    stoppingToken
                );
                return;
            }
            clientPayload.Session.Room = room;
            _roomManager.AddRoom(room);
            await clientPayload.Session.SendAsync(
                JsonSerializer.Serialize(CreateRoomResponse.New(room.Id), Program.JsonOptions),
                stoppingToken
            );
            Log.Information(
                $"Create room with id={room.Id}, mode={createRoomRequest.Mode}, playerCount={createRoomRequest.PlayerCount}, teamCount={createRoomRequest.TeamCount}"
            );
        }

        private async Task HandleDisconnected(
            ClientDisconnected clientDisconnected,
            CancellationToken stoppingToken
        )
        {
            if (clientDisconnected.Session.Room is Room room)
            {
                await room.EnqueueAsync(clientDisconnected, stoppingToken);
            }
            _connectionManager.RemoveIfExisted(clientDisconnected.Session);
            Log.Information($"Client {clientDisconnected.Session.AccountId} disconnected");
        }

        private static async Task<string?> ReceiveAuthenticationTicketAsync(
            WebSocket webSocket,
            CancellationToken connectionToken,
            CancellationToken stoppingToken
        )
        {
            using CancellationTokenSource authenticationTimeout = new(
                Program.ServerConfig.Auth.AuthenticationTimeout
            );
            using CancellationTokenSource receiveCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(
                    connectionToken,
                    authenticationTimeout.Token
                );
            byte[] buffer = ArrayPool<byte>.Shared.Rent(
                Program.ServerConfig.Auth.AuthenticationBufferSize
            );
            try
            {
                ValueWebSocketReceiveResult result = await webSocket.ReceiveAsync(
                    new Memory<byte>(buffer),
                    receiveCancellation.Token
                );
                if (result.EndOfMessage is false)
                {
                    Log.Warning("WebSocket authentication message exceeded its buffer");
                    return null;
                }
                if (result.MessageType is not WebSocketMessageType.Text)
                {
                    Log.Warning("WebSocket first message was not authentication text");
                    return null;
                }

                if (
                    JsonSerializer
                        .Deserialize<EnvelopeMsg>(
                            buffer.AsSpan(..result.Count),
                            Program.JsonOptions
                        )
                        .Type
                    is not EnvelopeMsg.Authenticate
                )
                {
                    Log.Warning("WebSocket first message was not authenticate");
                    return null;
                }

                string ticket = JsonSerializer
                    .Deserialize<AuthenticateRequest>(
                        buffer.AsSpan(..result.Count),
                        Program.JsonOptions
                    )
                    .Ticket;
                Log.Information("Received WebSocket authentication request");
                return ticket;
            }
            catch (JsonException)
            {
                Log.Warning("Invalid WebSocket authentication JSON");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                Log.Information("Server closed; client disconnected");
                CancellationToken closeToken = CancellationTokenSource
                    .CreateLinkedTokenSource(
                        connectionToken,
                        new CancellationTokenSource(Program.ServerConfig.CloseTimeout).Token
                    )
                    .Token;
                try
                {
                    await webSocket.CloseOutputAsync(
                        WebSocketCloseStatus.EndpointUnavailable,
                        "Server closed",
                        closeToken
                    );
                }
                catch { }
            }
            catch (OperationCanceledException) when (authenticationTimeout.IsCancellationRequested)
            {
                Log.Warning("WebSocket authentication timed out before the first message");
            }
            catch (OperationCanceledException)
            {
                Log.Information("WebSocket client disconnected before authentication");
            }
            catch (WebSocketException e)
            {
                Log.Warning($"Websocket error: {e.Message}");
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
            return null;
        }

        private static async Task CloseRejectedSocketAsync(
            WebSocket webSocket,
            CancellationToken stoppingToken
        )
        {
            if (webSocket.State is WebSocketState.Closed or WebSocketState.Aborted)
            {
                return;
            }

            CancellationToken closeToken = CancellationTokenSource
                .CreateLinkedTokenSource(
                    stoppingToken,
                    new CancellationTokenSource(Program.ServerConfig.CloseTimeout).Token
                )
                .Token;

            try
            {
                if (webSocket.State is WebSocketState.Open)
                {
                    await webSocket.CloseAsync(
                        WebSocketCloseStatus.PolicyViolation,
                        "Authentication failed",
                        closeToken
                    );
                }
                else if (webSocket.State is WebSocketState.CloseReceived)
                {
                    await webSocket.CloseOutputAsync(
                        webSocket.CloseStatus ?? WebSocketCloseStatus.NormalClosure,
                        webSocket.CloseStatusDescription ?? "Closing",
                        closeToken
                    );
                }
            }
            catch (OperationCanceledException)
            {
                webSocket.Abort();
            }
            catch (WebSocketException)
            {
                webSocket.Abort();
            }
            finally
            {
                if (webSocket.State is not WebSocketState.Closed)
                {
                    webSocket.Abort();
                }
            }
        }

        public async Task HandleClientAsync(
            HttpContext context,
            CancellationToken connectionToken,
            CancellationToken stoppingToken
        )
        {
            WebSocket webSocket = await context.WebSockets.AcceptWebSocketAsync();
            string? ticket = await ReceiveAuthenticationTicketAsync(
                webSocket,
                connectionToken,
                stoppingToken
            );
            AuthAccount? account = null;
            if (ticket is not null)
            {
                await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
                AuthService auth = scope.ServiceProvider.GetRequiredService<AuthService>();
                account = await auth.ConsumeWebSocketTicketAsync(ticket, stoppingToken);
            }
            if (account is null)
            {
                await CloseRejectedSocketAsync(webSocket, stoppingToken);
                return;
            }
            Log.Information("Client {AccountId} authenticated", account.AccountId);
            string connectionId = TokenTool.CreateToken(Program.ServerConfig.SessionIdBytes);
            PlayerSession session = PlayerSession.New(
                connectionId,
                account.AccountId,
                webSocket: webSocket
            );
            PlayerSession? oldSession = _connectionManager.ReplaceSession(session);
            if (oldSession is not null)
            {
                await oldSession.SendAsync(
                    JsonSerializer.Serialize(ReplaceAuth.New(), Program.JsonOptions),
                    stoppingToken
                );
                await oldSession.CloseOutputAsyncWithStatus(
                    WebSocketCloseStatus.EndpointUnavailable,
                    "Server closed",
                    stoppingToken
                );
            }
            await session.SendAsync(
                JsonSerializer.Serialize(
                    AuthenticateResponse.New(account.AccountId, account.DisplayName),
                    Program.JsonOptions
                ),
                stoppingToken
            );
            await ReceiveAuthenticatedMessagesAsync(session, connectionToken, stoppingToken);
        }

        public async Task ReceiveAuthenticatedMessagesAsync(
            PlayerSession session,
            CancellationToken connectionToken,
            CancellationToken stoppingToken
        )
        {
            const string PendingSizeOverflows = "pending size overflows";

            byte[] buffer = ArrayPool<byte>.Shared.Rent(Program.ServerConfig.BufferSize);
            List<byte> pending = [];
            try
            {
                while (session.WebSocket.State is WebSocketState.Open or WebSocketState.CloseSent)
                {
                    ValueWebSocketReceiveResult result = await session.WebSocket.ReceiveAsync(
                        new Memory<byte>(buffer),
                        connectionToken
                    );
                    if (result.MessageType is not WebSocketMessageType.Text)
                    {
                        CancellationToken closeToken = CancellationTokenSource
                            .CreateLinkedTokenSource(
                                connectionToken,
                                new CancellationTokenSource(Program.ServerConfig.CloseTimeout).Token
                            )
                            .Token;
                        if (result.MessageType is WebSocketMessageType.Close)
                        {
                            await session.CloseOutputAsync(closeToken);
                        }
                        else
                        {
                            await session.CloseOutputAsyncWithStatus(
                                WebSocketCloseStatus.InvalidMessageType,
                                "Invalid message type",
                                stoppingToken
                            );
                        }
                        break;
                    }
                    pending.AddRange(buffer.AsSpan(..result.Count));
                    if (result.EndOfMessage is false)
                    {
                        if (pending.Count >= Program.ServerConfig.MaxPendingSize)
                        {
                            throw new Exception(PendingSizeOverflows);
                        }
                        continue;
                    }
                    await _globalMsgChannel.Writer.WriteAsync(
                        ClientPayload.New(session, data: new Memory<byte>([.. pending])),
                        connectionToken
                    );
                    pending.Clear();
                }
            }
            catch (OperationCanceledException e) when (e.CancellationToken == stoppingToken)
            {
                Log.Information("Server closed; client disconnected");
                CancellationToken closeToken = CancellationTokenSource
                    .CreateLinkedTokenSource(
                        connectionToken,
                        new CancellationTokenSource(Program.ServerConfig.CloseTimeout).Token
                    )
                    .Token;
                try
                {
                    await session.CloseOutputAsyncWithStatus(
                        WebSocketCloseStatus.EndpointUnavailable,
                        "Server closed",
                        closeToken
                    );
                }
                catch { }
            }
            catch (OperationCanceledException)
            {
                Log.Warning("Client disconnected");
            }
            catch (WebSocketException e)
            {
                Log.Warning($"Websocket error: {e.Message}");
            }
            catch (Exception e) when (e.Message == PendingSizeOverflows)
            {
                Log.Warning(
                    $"Client {session.AccountId} pending size overflows {SizeTomlConverter.Format(Program.ServerConfig.MaxPendingSize)}"
                );
            }
            finally
            {
                if (session.WebSocket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                {
                    Log.Warning("Client aborted");
                    session.WebSocket.Abort();
                }
                if (stoppingToken.IsCancellationRequested is false)
                {
                    try
                    {
                        await _globalMsgChannel.Writer.WriteAsync(
                            ClientDisconnected.New(session),
                            stoppingToken
                        );
                    }
                    catch (OperationCanceledException e) when (e.CancellationToken == stoppingToken)
                    { }
                    catch (ChannelClosedException) { }
                }
                ArrayPool<byte>.Shared.Return(buffer, clearArray: false);
            }
        }
    }
}
