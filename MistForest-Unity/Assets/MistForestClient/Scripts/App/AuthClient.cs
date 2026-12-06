using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using MistForest.Client.Utils;
using MistForest.Core.Protocol.Wire;
using MistForest.Core.Protocol.Wire.Auth;
using MistForestCore.Utils;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace MistForest.Client.App
{
    public sealed class AuthClient
    {
        private readonly string _apiBaseUrl;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void ConfigureAuthFetchCredentials(string apiBaseUrl);
#endif

        private AuthClient(string apiBaseUrl)
        {
            _apiBaseUrl = apiBaseUrl;
#if UNITY_WEBGL && !UNITY_EDITOR
            ConfigureAuthFetchCredentials(_apiBaseUrl);
#endif
        }

        public static AuthClient New(string apiBaseUrl)
        {
            return new(apiBaseUrl.TrimEnd('/'));
        }

        public async Task<Result<TResponse, TError>> PostAsync<TRequest, TResponse, TError>(
            string path,
            TRequest body,
            Func<string, TError> fromJson
        )
        {
            byte[] json = Encoding.UTF8.GetBytes(JsonParser.Instance.IntoJson(body));

            using UnityWebRequest request = new(
                $"{_apiBaseUrl}{path}",
                UnityWebRequest.kHttpVerbPOST
            );
            request.uploadHandler = new UploadHandlerRaw(json);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            await request.SendWebRequest();

            string rawText = request.downloadHandler.text ?? string.Empty;

            if (request.result is not UnityWebRequest.Result.Success)
            {
                if (string.IsNullOrWhiteSpace(rawText))
                {
                    throw new InvalidOperationException(
                        $"Auth request {path} failed (HTTP {request.responseCode}): {request.error ?? "empty response"}"
                    );
                }
                try
                {
                    EnvelopeMsg envelope = JsonParser.Instance.Parse<EnvelopeMsg>(rawText);
                    if (envelope.IsError() is false)
                    {
                        throw new Exception(
                            $"Request failed with status code {request.responseCode} and response body: {rawText} but is not an valid error envelope."
                        );
                    }
                    return new Err<TResponse, TError>(fromJson(rawText));
                }
                catch (JsonException)
                {
                    throw new Exception(
                        $"Request failed with status code {request.responseCode} and response body: {rawText} but is not a valid envelope."
                    );
                }
            }

            return new Ok<TResponse, TError>(JsonParser.Instance.Parse<TResponse>(rawText)!);
        }

        /// <summary>
        /// </summary>
        /// <param name="displayName"></param>
        /// <returns>
        /// ErrorType:
        /// <see cref = "PostError"/>,
        /// <see cref = "CreateGuestError"/>
        /// </returns>
        public async Task<Result<CreateGuestResponse, Error>> CreateGuestAsync(string displayName)
        {
            CreateGuestRequest request = CreateGuestRequest.New(displayName);
            try
            {
                return (
                    await PostAsync<CreateGuestRequest, CreateGuestResponse, CreateGuestError>(
                        CreateGuestRequest.Path,
                        request,
                        json => CreateGuestError.FromJson(json, JsonParser.Instance)!
                    )
                ).MapErr(error => error as Error);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return new Err<CreateGuestResponse, Error>(new PostError.ConnectFail());
            }
        }

        public abstract class PostError : Error
        {
            public class ConnectFail : PostError { }
        }

        public async Task<Result<RestoreSessionResponse, Error>> RestoreSessionAsync()
        {
            RestoreSessionRequest request = RestoreSessionRequest.New();
            try
            {
                return (
                    await PostAsync<
                        RestoreSessionRequest,
                        RestoreSessionResponse,
                        RestoreSessionError
                    >(
                        RestoreSessionRequest.Path,
                        request,
                        json => RestoreSessionError.FromJson(json, JsonParser.Instance)!
                    )
                ).MapErr(error => error as Error);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return new Err<RestoreSessionResponse, Error>(new PostError.ConnectFail());
            }
        }

        public Task<Result<RegisteredLoginResponse, RegisteredLoginError>> RegisteredLoginAsync(
            string loginIdentifier,
            string password
        )
        {
            RegisteredLoginRequest request = RegisteredLoginRequest.New(loginIdentifier, password);
            return PostAsync<RegisteredLoginRequest, RegisteredLoginResponse, RegisteredLoginError>(
                RegisteredLoginRequest.Path,
                request,
                json => RegisteredLoginError.FromJson(json, JsonParser.Instance)!
            );
        }

        public Task<Result<RegisterStartResponse, RegisterStartError>> RegisterStartAsync(
            string email,
            string displayName,
            string password,
            Language emailLanguage
        )
        {
            RegisterStartRequest request = RegisterStartRequest.New(
                email,
                displayName,
                password,
                emailLanguage
            );
            return PostAsync<RegisterStartRequest, RegisterStartResponse, RegisterStartError>(
                RegisterStartRequest.Path,
                request,
                json => RegisterStartError.FromJson(json, JsonParser.Instance)!
            );
        }

        public Task<Result<RegisterVerifyResponse, RegisterVerifyError>> RegisterVerifyAsync(
            string registrationId,
            string code
        )
        {
            RegisterVerifyRequest request = RegisterVerifyRequest.New(registrationId, code);
            return PostAsync<RegisterVerifyRequest, RegisterVerifyResponse, RegisterVerifyError>(
                RegisterVerifyRequest.Path,
                request,
                json => RegisterVerifyError.FromJson(json, JsonParser.Instance)!
            );
        }
    }
}
