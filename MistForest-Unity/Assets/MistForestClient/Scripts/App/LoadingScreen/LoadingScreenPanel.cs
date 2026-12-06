using System.Collections.Generic;
using MistForest.Client.I18n;
using MistForest.Client.I18n.LoadingScene.StatusText;
using MistForest.Core.Utils;
using MistForest.UI;
using MistForestCore.Utils;
using UnityEngine;
using UnityEngine.Localization.Settings;
using ZLinq;

namespace MistForest.Client.App.LoadingScreen
{
    public class LoadingScreenPanel : MonoBehaviour
    {
        [SerializeField]
        private ClientRoot _clientRoot = null!;

        [SerializeField]
        private ProgressBar _progressBar = null!;

        [SerializeField]
        private StatusText _statusText = null!;

        [SerializeField]
        private StatusTextI18n _statusTextI18n = null!;

        [SerializeField]
        private Logo _logo = null!;

        [SerializeField]
        private string[] _startupResourcePaths = [];

        [SerializeField]
        private LoginPanel _loginPanel = null!;

        private readonly List<Object> _loadedResources = [];

        private void Awake()
        {
            _loginPanel.ClientManager = _clientRoot;
        }

        private async Awaitable Start()
        {
            try
            {
                await RunStartup();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        private async Awaitable RunStartup()
        {
            var localizationInitialTask = LocalizationSettings.InitializationOperation;

            while (!localizationInitialTask.IsDone)
            {
                await Awaitable.NextFrameAsync();
            }

            string code = LocalizationSettings.SelectedLocale?.Identifier.Code ?? "en-US";
            Language language = LanguageExtensions.FromCode(code);
            await _logo.SetLogoFromCode(language);

            await _statusText.SetLoadingTextWithDots(
                _statusTextI18n.LoadingResource,
                parameters: null
            );

            foreach ((string path, int i) in _startupResourcePaths.AsValueEnumerable().WithIndex())
            {
                ResourceRequest request = Resources.LoadAsync(path);

                while (!request.isDone)
                {
                    float completedItems = i + request.progress;
                    _progressBar.SetValue(completedItems / _startupResourcePaths.Length);
                    await Awaitable.NextFrameAsync();
                }

                if (request.asset == null)
                {
                    await LoadingResourcesFailed(path);
                    return;
                }

                _loadedResources.Add(request.asset);
                _progressBar.SetValue((float)(i + 1) / _startupResourcePaths.Length);
            }

            float elapsed = 0f;

            while (elapsed < 3f)
            {
                elapsed += Time.deltaTime;
                _progressBar.SetValue(elapsed / 3f);
                await Awaitable.NextFrameAsync();
            }

            _clientRoot.RetainStartupResources(_loadedResources.AsReadOnly());
            _progressBar.SetValue(1);

            await RevealLoginPanel();

            if (
                PlayerPrefs.GetInt(LoginContent.LastGuestLoginKey) == 1
                || PlayerPrefs.GetInt(LoginContent.AutoLoginKey) == 1
            )
            {
                Debug.Log("try restore");
                await _loginPanel.RestoreSession();
            }

            // Task connectTask = _clientRoot.ConnectAsync();
            // _progressBar.value = 0.85f;

            // while (!connectTask.IsCompleted)
            // {
            //     yield return null;
            // }

            // if (connectTask.IsFaulted || _clientRoot.Session.IsConnected is false)
            // {
            //     var getConnectingServerFailed =
            //         _loadingScreenI18n.ConnectingServerFailed.GetLocalizedStringAsync();
            //     yield return getConnectingServerFailed;
            //     ShowFailure(getConnectingServerFailed.Result);
            //     yield break;
            // }

            // _progressBar.value = 1;

            // var getConnectingSuccess =
            //     _loadingScreenI18n.ConnectingSuccess.GetLocalizedStringAsync();
            // yield return getConnectingSuccess;
            // SetLoadingTextWithDots(getConnectingSuccess.Result);

            // if (string.IsNullOrWhiteSpace(_nextSceneName) is false)
            // {
            //     var sceneLoad = SceneManager.LoadSceneAsync(_nextSceneName);
            //     if (sceneLoad == null)
            //     {
            //         var getLoadingSceneFailed =
            //             _loadingScreenI18n.LoadingSceneFailed.GetLocalizedStringAsync();
            //         yield return getLoadingSceneFailed;
            //         ShowFailure($"{getLoadingSceneFailed.Result}{_nextSceneName}");
            //         yield break;
            //     }
            // }
            // else
            // {
            //     StopLoadingText();
            //     _statusText.text = "Connecting server successfully";
            // }
        }

        private async Awaitable LoadingResourcesFailed(string path)
        {
            await _statusText.SetLoadingText(
                _statusTextI18n.LoadingResourcesFailed,
                parameters: new() { ["path"] = path }
            );
            Debug.LogError($"[LoadingScreen] Loading resources failed: {path}");
            _progressBar.SetValue(Mathf.Clamp(_progressBar.Value(), 0, 0.95f));
        }

        private async Awaitable RevealLoginPanel()
        {
            _statusText.StopLoadingText();
            _statusText.Disappear();

            var revealLogoTask = _logo.RevealLogo();
            var disappearTask = _progressBar.Disappear();
            var revealLoginPanelTask = _loginPanel.RevealLoginPanel();

            await revealLogoTask;
            await disappearTask;
            await revealLoginPanelTask;
        }
    }
}
