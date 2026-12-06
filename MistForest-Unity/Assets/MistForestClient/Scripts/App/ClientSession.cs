using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using MistForest.Client.Consts;
using MistForest.Client.Message;
using MistForest.Client.Utils;
using MistForest.Core.Protocol.Wire;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Core.Protocol.Wire.Lobby;
using MistForest.Core.Utils;
using MistForestCore.Utils;
using NativeWebSocket;
using Newtonsoft.Json;
using UnityEngine;

namespace MistForest.Client.App
{
    public sealed class ClientSession
    {
        private readonly Queue<ClientMessage> _messages;
        private WebSocket? _webSocket;
        private string? _connectionId;
        private TaskCompletionSource<AuthenticateResponse>? _authReply;
        private ConnectionState _connectionState;
        public string? RoomId { get; private set; }
        public string? AccountId { get; private set; }
        public string? DisplayName { get; private set; }

        public event Action<string>? Error;
        public event Action<int, string>? Disconnected;
        public event Action<CreateRoomResponse>? RoomCreated;

        public bool IsAuthenticated => _connectionState is ConnectionState.Authenticated;
        public bool IsConnected =>
            _connectionState is ConnectionState.Connected or ConnectionState.Authenticated;

        private ClientSession(Queue<ClientMessage> messages)
        {
            _messages = messages;
        }

        public static ClientSession New()
        {
            return new(messages: [])
            {
                _connectionState = ConnectionState.Disconnected,
                RoomId = null,
                AccountId = null,
                DisplayName = null,
            };
        }

        public async Task ConnectAsync(string url)
        {
            if (_connectionState is not ConnectionState.Disconnected)
            {
                return;
            }
            _connectionState = ConnectionState.Connecting;

            TaskCompletionSource<bool> opened = new(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            try
            {
                _webSocket = new(url);
                string connectionId = TokenTool.CreateToken(GeneralConsts.ConnectionIdBytes);
                _connectionId = connectionId;

                _webSocket.OnOpen += () =>
                {
                    if (_connectionId != connectionId)
                    {
                        return;
                    }
                    if (Debug.isDebugBuild)
                        Debug.Log("[Client] WebSocket OnOpen received");
                    _connectionState = ConnectionState.Connected;
                    opened.TrySetResult(true);
                };

                _webSocket.OnMessage += bytes =>
                {
                    if (_connectionId != connectionId)
                    {
                        return;
                    }
                    _messages.Enqueue(Payload.New(bytes, connectionId));
                };

                _webSocket.OnError += error =>
                {
                    if (_connectionId != connectionId)
                    {
                        return;
                    }
                    if (_connectionState is ConnectionState.Connecting)
                    {
                        opened.TrySetException(new InvalidOperationException(error));
                        _authReply?.TrySetException(new InvalidOperationException(error));
                    }
                    else
                    {
                        _messages.Enqueue(
                            ClientError.New(
                                (int)WebSocketCloseCode.InvalidData,
                                error,
                                connectionId
                            )
                        );
                    }
                };

                _webSocket.OnClose += code =>
                {
                    if (_connectionId != connectionId)
                    {
                        return;
                    }
                    bool wasConnecting = _connectionState is ConnectionState.Connecting;
                    if (wasConnecting)
                    {
                        var InvalidOperationException = new InvalidOperationException(
                            $"WebSocket closed before opening: {code}"
                        );

                        opened.TrySetException(InvalidOperationException);
                        _authReply?.TrySetException(InvalidOperationException);
                    }
                    else
                    {
                        _messages.Enqueue(
                            ClientDisconnected.New((int)code, code.ToString(), connectionId)
                        );
                    }
                };

                _ = ObserveConnectAsync(opened);

                await WaitForOpenAsync(opened, _webSocket);
            }
            catch (Exception e)
            {
                WebSocket? socket = _webSocket;
                _connectionId = null;
                _webSocket = null;
                _connectionState = ConnectionState.Disconnected;
                try
                {
                    if (socket?.State is WebSocketState.Connecting or WebSocketState.Open)
                        await socket.Close(WebSocketCloseCode.Normal, "Connection failed");
                }
                catch (Exception closeError)
                {
                    Debug.LogWarning($"[Client] Closing failed connection: {closeError.Message}");
                }
                ReportError(e.Message);
                throw;
            }
        }

        private async Task WaitForOpenAsync(TaskCompletionSource<bool> opened, WebSocket socket)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            float startedAt = Time.realtimeSinceStartup;
            while (!opened.Task.IsCompleted)
            {
                // The browser's readyState is authoritative even if the plugin's OnOpen
                // callback is delayed or missed on this frame.
                if (socket.State is WebSocketState.Open)
                {
                    if (Debug.isDebugBuild)
                        Debug.LogWarning("[Client] WebSocket open detected through readyState");
                    _connectionState = ConnectionState.Connected;
                    opened.TrySetResult(true);
                    break;
                }
                if (Time.realtimeSinceStartup - startedAt >= GeneralConsts.ConnectTimeout)
                    throw new TimeoutException("WebSocket connection timed out");

                await Awaitable.NextFrameAsync();
            }
#else
            Task timeout = Task.Delay(TimeSpan.FromSeconds(GeneralConsts.ConnectTimeout));
            if (await Task.WhenAny(opened.Task, timeout) == timeout)
                throw new TimeoutException("WebSocket connection timed out");
#endif
            await opened.Task;
        }

        public abstract class ConnectAndAuthenticateError : Error
        {
            public class AlreadyConnect : ConnectAndAuthenticateError { }

            public class ConnectFail : ConnectAndAuthenticateError { }
        }

        public async Task<
            Result<UnitType, ConnectAndAuthenticateError>
        > ConnectAndAuthenticateAsync(string url, string ticket)
        {
            if (_connectionState is not ConnectionState.Disconnected)
            {
                return new Err<UnitType, ConnectAndAuthenticateError>(
                    new ConnectAndAuthenticateError.AlreadyConnect()
                );
            }
            if (string.IsNullOrWhiteSpace(ticket))
            {
                return new Err<UnitType, ConnectAndAuthenticateError>(
                    new ConnectAndAuthenticateError.ConnectFail()
                );
            }

            try
            {
                await ConnectAsync(url);
            }
            catch
            {
                return new Err<UnitType, ConnectAndAuthenticateError>(
                    new ConnectAndAuthenticateError.ConnectFail()
                );
            }

            if (!IsConnected || _webSocket is null)
            {
                return new Err<UnitType, ConnectAndAuthenticateError>(
                    new ConnectAndAuthenticateError.ConnectFail()
                );
            }
            var reply = new TaskCompletionSource<AuthenticateResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _authReply = reply;
            _connectionState = ConnectionState.Authenticating;
            try
            {
                if (Debug.isDebugBuild)
                    Debug.Log("[Client] Sending WebSocket authentication message");
                await _webSocket.SendText(
                    JsonParser.Instance.IntoJson(AuthenticateRequest.New(ticket))
                );
                if (Debug.isDebugBuild)
                    Debug.Log("[Client] WebSocket authentication message sent");

                if (await WaitForAuthenticationAsync(reply))
                {
                    if (Debug.isDebugBuild)
                        Debug.LogWarning("[Client] Timed out waiting for WebSocket authentication reply");
                    reply.TrySetCanceled();
                    _authReply = null;
                    await DisconnectAsync(
                        (int)WebSocketCloseCode.Normal,
                        "Authentication timed out"
                    );
                    return new Err<UnitType, ConnectAndAuthenticateError>(
                        new ConnectAndAuthenticateError.ConnectFail()
                    );
                }
                await reply.Task;
            }
            catch (Exception e)
            {
                if (Debug.isDebugBuild)
                    Debug.LogWarning($"[Client] WebSocket authentication failed: {e.Message}");
                await DisconnectAsync((int)WebSocketCloseCode.Normal, "Authentication failed");
                return new Err<UnitType, ConnectAndAuthenticateError>(
                    new ConnectAndAuthenticateError.ConnectFail()
                );
            }
            finally
            {
                _authReply = null;
            }
            return new Ok<UnitType, ConnectAndAuthenticateError>(new UnitType());
        }

        private async Task<bool> WaitForAuthenticationAsync(
            TaskCompletionSource<AuthenticateResponse> reply
        )
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            float startedAt = Time.realtimeSinceStartup;
            while (!reply.Task.IsCompleted)
            {
                if (_webSocket?.State is WebSocketState.Closed or WebSocketState.Closing)
                    throw new InvalidOperationException("WebSocket closed before authentication");
                if (Time.realtimeSinceStartup - startedAt >= GeneralConsts.AuthenticateTimeout)
                    return true;

                await Awaitable.NextFrameAsync();
            }
#else
            Task timeout = Task.Delay(TimeSpan.FromSeconds(GeneralConsts.AuthenticateTimeout));
            if (await Task.WhenAny(reply.Task, timeout) == timeout)
                return true;
#endif
            await reply.Task;
            return false;
        }

        private async Task ObserveConnectAsync(TaskCompletionSource<bool> opened)
        {
            try
            {
                await _webSocket!.Connect();
            }
            catch (Exception e)
            {
                opened.TrySetException(e);
            }
        }

        public void Pump()
        {
            while (_messages.Count > 0)
            {
                ClientMessage message = _messages.Dequeue();
                if (message.ConnectionId != _connectionId)
                {
                    continue;
                }
                Action action = message switch
                {
                    Payload payload => () => Dispatch(payload),
                    ClientDisconnected disconnected => () =>
                    {
                        RoomId = "";
                        _ = DisconnectAsync(
                            disconnected.CloseCode,
                            disconnected.CloseStatusDescription
                        );
                    },
                    ClientError error => () =>
                    {
                        _ = DisconnectAsync(error.CloseCode, error.Error);
                        ReportError(error.Error);
                    },
                    _ => throw new NotImplementedException(),
                };
                action();
            }
        }

        private void Dispatch(Payload payload)
        {
            Action action = payload.Type() switch
            {
                EnvelopeMsg.Authenticate when _connectionState is ConnectionState.Authenticating =>
                    () =>
                    {
                        AuthenticateResponse authenticateResponse =
                            JsonParser.Instance.Parse<AuthenticateResponse>(
                                Encoding.UTF8.GetString(payload.Data.Span)
                            )!;
                        _connectionState = ConnectionState.Authenticated;
                        AccountId = authenticateResponse.AccountId;
                        DisplayName = authenticateResponse.DisplayName;
                        _authReply?.TrySetResult(authenticateResponse);
                    },
                EnvelopeMsg.ReplaceAuth => () =>
                {
                    _ = DisconnectAsync((int)WebSocketCloseCode.Normal, "Signed in elsewhere");
                },
                EnvelopeMsg.CreateRoom => () =>
                {
                    CreateRoomResponse createRoomResponse =
                        JsonParser.Instance.Parse<CreateRoomResponse>(
                            Encoding.UTF8.GetString(payload.Data.Span)
                        )!;
                    RoomId = createRoomResponse.RoomId;
                    RoomCreated?.Invoke(createRoomResponse);
                },
                _ => throw new NotImplementedException(),
            };
            try
            {
                action();
            }
            catch (JsonException e)
            {
                ReportError(e.Message);
            }
        }

        private void ReportError(string message)
        {
            Error?.Invoke(message);
        }

        public async Task DisconnectAsync(int closeCode, string description)
        {
            if (_connectionState is ConnectionState.Disconnected or ConnectionState.Disconnecting)
            {
                return;
            }
            _connectionState = ConnectionState.Disconnecting;
            try
            {
                if (_webSocket?.State is WebSocketState.Open)
                {
                    int validCode =
                        closeCode == (int)WebSocketCloseCode.Normal
                        || (closeCode >= 3000 && closeCode <= 4999)
                            ? closeCode
                            : (int)WebSocketCloseCode.Normal;
                    await _webSocket.Close((WebSocketCloseCode)validCode, description);
                }
            }
            catch (Exception e)
            {
                _connectionState = ConnectionState.Disconnected;
                ReportError(e.Message);
            }
            finally
            {
                Disconnected?.Invoke(closeCode, description);
                _connectionState = ConnectionState.Disconnected;
                _connectionId = null;
                _webSocket = null;
                RoomId = null;
                AccountId = null;
                DisplayName = null;
                _authReply?.TrySetException(new InvalidOperationException("Disconnected"));
                _authReply = null;
            }
        }

        public async Task CreateRoomRequestAsync(string mode, int playerCount, int teamCount)
        {
            if (
                _connectionState is not ConnectionState.Authenticated
                || _webSocket is not WebSocket webSocket
            )
            {
                ReportError("Not connected server yet");
                return;
            }

            await webSocket.SendText(
                JsonParser.Instance.IntoJson(CreateRoomRequest.New(mode, playerCount, teamCount))
            );
        }

        private enum ConnectionState
        {
            Disconnected,
            Disconnecting,
            Connecting,
            Connected,
            Authenticating,
            Authenticated,
        }
    }
}
