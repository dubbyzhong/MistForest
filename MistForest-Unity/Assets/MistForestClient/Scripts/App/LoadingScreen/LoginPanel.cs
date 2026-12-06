using System;
using System.Threading.Tasks;
using DG.Tweening;
using MistForest.Client.App;
using MistForest.Client.I18n.LoadingScene.LoginPanel;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.UI;
using MistForestClient.Art.UI.GuestName;
using MistForestClient.Utils;
using MistForestCore.Utils;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using static MistForest.Client.App.AuthClient;
using static MistForest.Client.App.ClientSession;

public class LoginPanel : MonoBehaviour
{
    private CanvasGroup _loginPanelGroup = null!;
    private RectTransform _rect = null!;
    private LoginContent _loginContent = null!;
    private RegisterContent _registerContent = null!;
    public ClientRoot ClientManager = null!;

    [NonSerialized]
    public GuestNameGenerator GuestNameGenerator = null!;

    [SerializeField]
    private LoginPanelI18n _loginPanelI18n = null!;

    [SerializeField]
    private ErrorDialog _errorDialog = null!;

    [SerializeField]
    private GuestNameI18n _guestNameI18n = null!;

    [SerializeField]
    private GuestNameDialog _guestNameDialog = null!;

    [SerializeField]
    private InformationDialog _informationDialog = null!;

    private bool _guestLoginInProgress;
    private bool _guestCreationInProgress;
    private bool _registeredLoginInProgress;
    private bool _loginSucceeded;
    private bool _destroyed;

    /// <summary>Raised after authentication succeeds and the login UI is disabled. The loading scene can use this to enter the lobby.</summary>
    public event Action? LoginSucceeded;

    void Awake()
    {
        _loginContent = transform.Find("LoginContent").GetComponent<LoginContent>();
        _loginContent.LoginPanelI18n = _loginPanelI18n;
        _registerContent = transform.Find("RegisterContent").GetComponent<RegisterContent>();
        _registerContent.LoginPanelI18n = _loginPanelI18n;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _loginPanelGroup = GetComponent<CanvasGroup>();
        _rect = GetComponent<RectTransform>();
        _loginPanelGroup.gameObject.SetActive(false);
        ClientManager.Session.Disconnected += OnSessionDisconnected;
    }

    public async Awaitable RevealLoginPanel()
    {
        const float startPosY = 90;
        const float endPosY = 140;
        const float duration = 0.8f;
        _loginPanelGroup.gameObject.SetActive(true);
        _loginPanelGroup.alpha = 0;
        _loginPanelGroup.blocksRaycasts = false;
        _rect.anchoredPosition = new Vector2(0, startPosY);
        Sequence sequence = DOTween
            .Sequence()
            .Append(_loginPanelGroup.DOFade(1, 0.5f).SetEase(Ease.InOutSine))
            .Join(_rect.DOAnchorPosY(endPosY, duration).SetEase(Ease.OutCubic))
            .SetUpdate(true)
            .SetLink(_loginPanelGroup.gameObject)
            .SetLink(_rect.gameObject);
        await sequence.AsyncWaitForCompletion();
        _loginPanelGroup.blocksRaycasts = true;
    }

    public void Disable()
    {
        _loginPanelGroup.interactable = false;
    }

    public void Enable()
    {
        if (_loginSucceeded)
            return;
        _loginContent.ResetLoginButtonText();
        _loginPanelGroup.interactable = true;
    }

    private void CompleteLogin()
    {
        if (_destroyed || _loginSucceeded)
            return;

        _loginSucceeded = true;
        if (_guestNameDialog != null && _guestNameDialog.IsOpen)
            _guestNameDialog.Cancel();
        _loginContent.ShowLoginSuccess();
        Disable();

        try
        {
            LoginSucceeded?.Invoke();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    public void ShowRegisterContent()
    {
        _loginContent.gameObject.SetActive(false);
        _registerContent.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
    }

    public void ShowLoginContent(string? loginIdentifier = null)
    {
        _registerContent.gameObject.SetActive(false);
        _loginContent.gameObject.SetActive(true);
        if (loginIdentifier != null)
            _loginContent.PrefillIdentifier(loginIdentifier);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
    }

    public async Awaitable RegisteredLogin(string loginIdentifier, string password)
    {
        if (
            _destroyed
            || _loginSucceeded
            || _registeredLoginInProgress
            || _guestLoginInProgress
            || _guestCreationInProgress
            || (_errorDialog != null && _errorDialog.IsOpen)
        )
            return;

        _registeredLoginInProgress = true;
        bool waitingForErrorDismissal = false;
        try
        {
            Disable();
            if (string.IsNullOrWhiteSpace(loginIdentifier) || string.IsNullOrEmpty(password))
            {
                waitingForErrorDismissal = await ShowRegisteredLoginErrorAsync(
                    null,
                    inputRequired: true
                );
                return;
            }

            if (_informationDialog == null)
                throw new InvalidOperationException("Assign the information dialog.");

            await _informationDialog.ShowAsync(_loginPanelI18n.Connecting);
            if (_destroyed || this == null)
                return;

            Result<UnitType, Error> result = await ClientManager.RegisteredLoginAsync(
                loginIdentifier.Trim(),
                password
            );
            if (_destroyed || this == null)
                return;

            _informationDialog.Hide();
            if (result is Ok<UnitType, Error>)
            {
                _loginContent.MarkRegisteredLogin(loginIdentifier);
                CompleteLogin();
                return;
            }
            if (result is Err<UnitType, Error> error)
            {
                waitingForErrorDismissal = await ShowRegisteredLoginErrorAsync(error.Value);
                return;
            }
            throw new InvalidOperationException("Unexpected registered login result.");
        }
        catch (Exception exception)
        {
            if (_destroyed || this == null)
                return;

            Debug.LogException(exception, this);
            _informationDialog?.Hide();
            try
            {
                waitingForErrorDismissal = await ShowRegisteredLoginErrorAsync(null);
            }
            catch (Exception displayException)
            {
                Debug.LogException(displayException, this);
            }
        }
        finally
        {
            _informationDialog?.Hide();
            _registeredLoginInProgress = false;
            if (!_destroyed && this != null && !_loginSucceeded && !waitingForErrorDismissal)
                Enable();
        }
    }

    private async Task<bool> ShowRegisteredLoginErrorAsync(
        Error? error,
        bool inputRequired = false
    )
    {
        (LocalizedString title, LocalizedString content) = error switch
        {
            _ when inputRequired =>
                (_loginPanelI18n.LoginErrorTitle, _loginPanelI18n.LoginInputRequired),
            PostError.ConnectFail or ConnectAndAuthenticateError =>
                (_loginPanelI18n.ConnectFailedTitle, _loginPanelI18n.ConnectFailedContent),
            RegisteredLoginError.AccountNotFound =>
                (_loginPanelI18n.LoginErrorTitle, _loginPanelI18n.LoginAccountNotFound),
            RegisteredLoginError.WrongPassword =>
                (_loginPanelI18n.LoginErrorTitle, _loginPanelI18n.LoginWrongPassword),
            _ => (_loginPanelI18n.ServerErrorTitle, _loginPanelI18n.ServerErrorContent),
        };
        string titleText = await title.GetLocalizedStringAsync().Task;
        string contentText = await content.GetLocalizedStringAsync().Task;
        if (_destroyed || this == null)
            return false;

        return _errorDialog.Show(
            titleText,
            contentText,
            _ =>
            {
                if (!_destroyed && this != null)
                    Enable();
            }
        );
    }

    private void OnSessionDisconnected(int closeCode, string description)
    {
        if (_destroyed)
            return;

        _loginSucceeded = false;
        if (
            !_registeredLoginInProgress
            && !_guestLoginInProgress
            && !_guestCreationInProgress
            && (_errorDialog == null || !_errorDialog.IsOpen)
        )
            Enable();
    }

    public async Awaitable<Result<UnitType, Error>> RestoreSessionWithInformationAsync()
    {
        _guestCreationInProgress = true;
        bool guestNameWasInteractable = _guestNameDialog.Status();
        try
        {
            _guestNameDialog?.SetStatus(false);

            if (_informationDialog == null)
                throw new InvalidOperationException("Assign the information dialog.");

            await _informationDialog.ShowAsync(_loginPanelI18n.Connecting);
            if (_destroyed || this == null)
                throw new InvalidOperationException("Guest creation canceled.");

            return await ClientManager.TryRestoreAsync();
        }
        finally
        {
            _guestCreationInProgress = false;
            try
            {
                _guestNameDialog?.SetStatus(guestNameWasInteractable);
            }
            finally
            {
                _informationDialog?.Hide();
            }
        }
    }

    public async Awaitable RestoreSession()
    {
        Disable();
        var result = await RestoreSessionWithInformationAsync();
        if (result is Err<UnitType, Error> err)
        {
            (string title, string content) = err.Value switch
            {
                PostError.ConnectFail or ConnectAndAuthenticateError => (
                    await _loginPanelI18n.ConnectFailedTitle.GetLocalizedStringAsync().Task,
                    await _loginPanelI18n.ConnectFailedContent.GetLocalizedStringAsync().Task
                ),
                RestoreSessionError.InvalidSessionToken => (
                    await _loginPanelI18n.AutoLoginExpiredTitle.GetLocalizedStringAsync().Task,
                    await _loginPanelI18n.AutoLoginExpiredContent.GetLocalizedStringAsync().Task
                ),
                RestoreSessionError.DbError => (
                    await _loginPanelI18n.ServerErrorTitle.GetLocalizedStringAsync().Task,
                    await _loginPanelI18n.ServerErrorContent.GetLocalizedStringAsync().Task
                ),
                _ => throw new NotImplementedException(),
            };

            _errorDialog.Show(title, content, (_) => Enable());
        }
        else
        {
            CompleteLogin();
        }
    }

    public async Awaitable GuestLogin()
    {
        if (
            _destroyed
            || _loginSucceeded
            || _guestLoginInProgress
            || _registeredLoginInProgress
            || _guestCreationInProgress
            || (_guestNameDialog != null && _guestNameDialog.IsOpen)
            || (_errorDialog != null && _errorDialog.IsOpen)
        )
        {
            return;
        }

        _guestLoginInProgress = true;
        bool waitingForErrorDismissal = false;
        try
        {
            Disable();
            var restoreResult = await ClientManager.TryRestoreAsync();
            if (_destroyed || this == null)
                return;

            if (restoreResult is Ok<UnitType, Error>)
            {
                _loginContent.MarkGuestLogin();
                CompleteLogin();
                return;
            }

            if (restoreResult is not Err<UnitType, Error> restoreError)
                throw new InvalidOperationException("Unexpected guest session restore result.");

            if (restoreError.Value is not RestoreSessionError.InvalidSessionToken)
            {
                waitingForErrorDismissal = await ShowGuestLoginErrorAsync(restoreError.Value);
                return;
            }

            if (_guestNameDialog == null || _guestNameI18n == null)
                throw new InvalidOperationException(
                    "Assign the guest name dialog and localization."
                );

            if (GuestNameGenerator == null)
                GuestNameGenerator = await GuestNameGenerator.NewAsync(_guestNameI18n);
            else
                await GuestNameGenerator.RefreshAsync();

            if (_destroyed || this == null)
                return;

            string? draft = GuestNameGenerator.Generate();
            string? validationMessage = null;
            await _guestNameDialog!.ShowAsync(
                GuestNameGenerator,
                _loginPanelI18n,
                draft,
                validationMessage,
                CreateGuest
            );
        }
        catch (Exception exception)
        {
            if (_destroyed || this == null)
                return;

            Debug.LogException(exception, this);
            try
            {
                waitingForErrorDismissal = await ShowGuestLoginErrorAsync(null);
            }
            catch (Exception displayException)
            {
                Debug.LogException(displayException, this);
            }
        }
        finally
        {
            _guestLoginInProgress = false;
            if (!_destroyed && this != null && !_loginSucceeded && !waitingForErrorDismissal)
                Enable();
        }
    }

    public async Awaitable CreateGuest(string name)
    {
        if (_destroyed || this == null || _loginSucceeded || _guestCreationInProgress)
            return;

        var createResult = await CreateGuestWithInformationAsync(name);
        if (_destroyed || this == null)
            return;

        if (createResult is Ok<UnitType, Error>)
        {
            _loginContent.MarkGuestLogin();
            CompleteLogin();
            return;
        }

        if (createResult is Err<UnitType, Error> err)
        {
            (string title, string content) = err.Value switch
            {
                AuthClient.PostError.ConnectFail or ConnectAndAuthenticateError => (
                    await _loginPanelI18n.ConnectFailedTitle.GetLocalizedStringAsync().IntoTask(),
                    await _loginPanelI18n.ConnectFailedContent.GetLocalizedStringAsync().IntoTask()
                ),
                CreateGuestError.ConflictDisplayName => (
                    await _loginPanelI18n.GuestNameErrorTitle.GetLocalizedStringAsync().IntoTask(),
                    await _loginPanelI18n.GuestNameConflict.GetLocalizedStringAsync().IntoTask()
                ),
                CreateGuestError.InvalidDisplayName => (
                    await _loginPanelI18n.GuestNameErrorTitle.GetLocalizedStringAsync().IntoTask(),
                    await _loginPanelI18n.GuestNameInvalid.GetLocalizedStringAsync().IntoTask()
                ),
                CreateGuestError.DbError => (
                    await _loginPanelI18n.ServerErrorTitle.GetLocalizedStringAsync().IntoTask(),
                    await _loginPanelI18n.ServerErrorContent.GetLocalizedStringAsync().IntoTask()
                ),
                _ => throw new NotImplementedException(),
            };
            _errorDialog.Show(title, content, (_) => Enable());
            return;
        }
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="name"></param>
    /// <returns>
    /// <see cref = "PostError"/>,
    /// <see cref = "CreateGuestError"/>,
    /// <see cref = "ConnectAndAuthenticateError"/>
    /// </returns>
    /// <exception cref="InvalidOperationException"></exception>
    private async Task<Result<UnitType, Error>> CreateGuestWithInformationAsync(string name)
    {
        _guestCreationInProgress = true;
        bool guestNameWasInteractable = _guestNameDialog.Status();
        try
        {
            _guestNameDialog?.SetStatus(false);

            if (_informationDialog == null)
                throw new InvalidOperationException("Assign the information dialog.");

            await _informationDialog.ShowAsync(_loginPanelI18n.Connecting);
            if (_destroyed || this == null)
                throw new InvalidOperationException("Guest creation canceled.");

            return await ClientManager.CreateGuestAsync(name);
        }
        finally
        {
            _guestCreationInProgress = false;
            try
            {
                _guestNameDialog?.SetStatus(guestNameWasInteractable);
            }
            finally
            {
                _informationDialog?.Hide();
            }
        }
    }

    private async Task<bool> ShowGuestLoginErrorAsync(Error? error)
    {
        bool connectionFailed =
            error is AuthClient.PostError.ConnectFail or ConnectAndAuthenticateError;
        string title = await (
            connectionFailed ? _loginPanelI18n.ConnectFailedTitle : _loginPanelI18n.ServerErrorTitle
        )
            .GetLocalizedStringAsync()
            .Task;
        string content = await (
            connectionFailed
                ? _loginPanelI18n.ConnectFailedContent
                : _loginPanelI18n.ServerErrorContent
        )
            .GetLocalizedStringAsync()
            .Task;

        if (_destroyed || this == null)
            return false;

        return _errorDialog.Show(
            title,
            content,
            _ =>
            {
                if (!_destroyed && this != null)
                    Enable();
            }
        );
    }

    private void OnDestroy()
    {
        _destroyed = true;
        if (ClientManager != null && ClientManager.Session != null)
            ClientManager.Session.Disconnected -= OnSessionDisconnected;
        if (_informationDialog != null)
            _informationDialog.Hide();
        if (_guestNameDialog != null)
            _guestNameDialog.Cancel();
    }

    // Update is called once per frame
    void Update() { }
}
