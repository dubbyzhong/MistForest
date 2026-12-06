using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Threading.Tasks;
using MistForest.Client.Consts;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Core.Protocol.Wire.Lobby;
using MistForestCore.Utils;
using UnityEngine;
using UnityEngine.Serialization;
using static MistForest.Client.App.AuthClient;
using static MistForest.Client.App.ClientSession;

namespace MistForest.Client.App
{
    public sealed class ClientRoot : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("serverUrl")]
        private string _serverUrl = $"ws://localhost:{GeneralConsts.DefaultPort}/ws";

        [SerializeField, FormerlySerializedAs("apiBaseUrl")]
        private string _apiBaseUrl = $"http://localhost:{GeneralConsts.DefaultPort}";
        private AuthClient _authClient = null!;

        private readonly List<UnityEngine.Object> _startupResources = [];

        public ClientSession Session { get; set; } = null!;

        private void Awake()
        {
            Application.runInBackground = true;

            DontDestroyOnLoad(gameObject);

            _authClient = New(_apiBaseUrl);

            Session = New();
            Session.RoomCreated += (response) => OnRoomCreated(ref response);
            Session.Error += OnError;
            Session.Disconnected += OnDisconnected;
        }

        /// <summary>
        ///
        /// </summary>
        /// <returns>
        /// ErrorType:
        /// <see cref = "PostError"/>,
        /// <see cref = "RestoreSessionError"/>,
        /// <see cref = "ConnectAndAuthenticateError"/>
        /// </returns>
        /// <exception cref="NotImplementedException"></exception>
        public async Task<Result<UnitType, Error>> TryRestoreAsync()
        {
            var result = await _authClient.RestoreSessionAsync();

            Func<Task<Result<UnitType, Error>>> task = result switch
            {
                Ok<RestoreSessionResponse, Error> ok
                    when ok.Value is RestoreSessionResponse response => async () =>
                {
                    return (
                        (
                            await Session.ConnectAndAuthenticateAsync(
                                _serverUrl,
                                response.WebSocketTicket
                            )
                        ).MapErr(error => error as Error)
                    );
                },
                Err<RestoreSessionResponse, Error> err => async () => err.Map(_ => new UnitType()),
                _ => throw new NotImplementedException(),
            };
            return await task();
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="displayName"></param>
        /// <returns>
        /// ErrorType:
        /// <see cref = "PostError"/>,
        /// <see cref = "CreateGuestError"/>,
        /// <see cref = "ConnectAndAuthenticateError"/>
        /// </returns>
        /// <exception cref="NotImplementedException"></exception>
        public async Task<Result<UnitType, Error>> CreateGuestAsync(string displayName)
        {
            var result = await _authClient.CreateGuestAsync(displayName);
            Func<Task<Result<UnitType, Error>>> task = result switch
            {
                Ok<CreateGuestResponse, Error> ok when ok.Value is CreateGuestResponse response =>
                    async () =>
                    {
                        return (
                            await Session.ConnectAndAuthenticateAsync(
                                _serverUrl,
                                response.WebSocketTicket
                            )
                        ).MapErr(error => error as Error);
                    },
                Err<CreateGuestResponse, Error> err => async () => err.Map(_ => new UnitType()),
                _ => throw new NotImplementedException(),
            };
            return await task();
        }

        public async Task<Result<UnitType, Error>> RegisteredLoginAsync(
            string loginIdentifier,
            string password
        )
        {
            Result<RegisteredLoginResponse, RegisteredLoginError> login;
            try
            {
                login = await _authClient.RegisteredLoginAsync(loginIdentifier, password);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return new Err<UnitType, Error>(new PostError.ConnectFail());
            }

            if (login is Err<RegisteredLoginResponse, RegisteredLoginError> error)
                return new Err<UnitType, Error>(error.Value);

            if (login is not Ok<RegisteredLoginResponse, RegisteredLoginError> success)
                throw new InvalidOperationException("Unexpected registered login result.");

            await Session.DisconnectAsync(
                (int)WebSocketCloseStatus.NormalClosure,
                "Switching account"
            );
            return (
                await Session.ConnectAndAuthenticateAsync(
                    _serverUrl,
                    success.Value.WebSocketTicket
                )
            ).MapErr(error => error as Error);
        }

        public Task<Result<RegisterStartResponse, RegisterStartError>> RegisterStartAsync(
            string email,
            string displayName,
            string password,
            Language emailLanguage
        )
        {
            return _authClient.RegisterStartAsync(email, displayName, password, emailLanguage);
        }

        public Task<Result<RegisterVerifyResponse, RegisterVerifyError>> RegisterVerifyAsync(
            string registrationId,
            string code
        )
        {
            return _authClient.RegisterVerifyAsync(registrationId, code);
        }

        public Task ConnectAsync(string ticket)
        {
            return Session.ConnectAndAuthenticateAsync(_serverUrl, ticket);
        }

        public void RetainStartupResources(IReadOnlyList<UnityEngine.Object> assets)
        {
            _startupResources.Clear();
            foreach (UnityEngine.Object asset in assets)
            {
                _startupResources.Add(asset);
            }
        }

        public void ClearStartupResources()
        {
            _startupResources.Clear();
        }

        private void Start() { }

        private void Update()
        {
            Session.Pump();
        }

        private void OnDestroy()
        {
            if (Session != null)
            {
                _ = Session.DisconnectAsync(
                    (int)WebSocketCloseStatus.NormalClosure,
                    "Client disconnected"
                );
            }
        }

        private void OnRoomCreated(ref CreateRoomResponse response)
        {
            Debug.Log($"[Client] Room created: {response.RoomId}");
        }

        private void OnError(string message)
        {
            Debug.LogError($"[Client] Error: {message}");
        }

        private void OnDisconnected(int closeStatus, string closeStatusDescription)
        {
            Debug.Log($"[Client] Disconnected: {closeStatus} {closeStatusDescription}");
        }
    }
}
