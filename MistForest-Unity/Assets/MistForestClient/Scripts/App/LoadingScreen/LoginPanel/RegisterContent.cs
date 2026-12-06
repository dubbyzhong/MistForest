using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using MistForest.Client.I18n.LoadingScene.LoginPanel;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Protocol;
using MistForestClient.Utils;
using MistForestCore.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public sealed class RegisterContent : MonoBehaviour
{
    public LoginPanelI18n LoginPanelI18n = null!;

    private TMP_InputField _emailInput = null!;
    private TMP_InputField _usernameInput = null!;
    private TMP_InputField _passwordInput = null!;
    private TMP_InputField _confirmPasswordInput = null!;
    private TMP_InputField _codeInput = null!;
    private TMP_Text _hintText = null!;
    private Button _sendCodeButton = null!;
    private Button _registerButton = null!;
    private Button _backButton = null!;
    private LoginPanel _parent = null!;

    private readonly Dictionary<LocalizedString, string> _strings = [];
    private readonly Dictionary<string, DateTimeOffset> _resendAfterByEmail = new(
        StringComparer.OrdinalIgnoreCase
    );
    private static readonly Color32 NormalColor = new(157, 192, 201, 255);
    private static readonly Color32 ErrorColor = new(242, 191, 138, 255);
    private static readonly Color32 SuccessColor = new(158, 211, 176, 255);
    private string _registrationId = string.Empty;
    private string _sentEmail = string.Empty;
    private string _sentUsername = string.Empty;
    private string _sentPassword = string.Empty;
    private string _sentConfirmation = string.Empty;
    private DateTimeOffset _expiresAt;
    private bool _codeSent;
    private bool _bound;
    private bool _ready;
    private bool _active;
    private bool _busy;
    private bool _destroyed;
    private int _revision;
    private float _nextRefreshAt;

    private async Awaitable Start()
    {
        _parent = GetComponentInParent<LoginPanel>();
        _emailInput = transform.Find("EmailInput").GetComponent<TMP_InputField>();
        _usernameInput = transform.Find("UsernameInput").GetComponent<TMP_InputField>();
        _passwordInput = transform.Find("PasswordInput").GetComponent<TMP_InputField>();
        _confirmPasswordInput = transform
            .Find("ConfirmPasswordInput")
            .GetComponent<TMP_InputField>();
        _codeInput = transform.Find("CodeRow/VerificationCodeInput").GetComponent<TMP_InputField>();
        _sendCodeButton = transform.Find("CodeRow/SendCodeButton").GetComponent<Button>();
        _hintText = transform.Find("HintTMP").GetComponent<TMP_Text>();
        _registerButton = transform.Find("ButtonsRow/RegisterButton").GetComponent<Button>();
        _backButton = transform.Find("ButtonsRow/BackButton").GetComponent<Button>();

        ConfigureInput(
            _emailInput,
            GeneralConfig.MaxEmailLength,
            TMP_InputField.ContentType.Standard
        );
        ConfigureInput(
            _usernameInput,
            GeneralConfig.MaxDisplayNameLength,
            TMP_InputField.ContentType.Standard
        );
        ConfigureInput(
            _passwordInput,
            GeneralConfig.MaxPasswordLength,
            TMP_InputField.ContentType.Password
        );
        ConfigureInput(
            _confirmPasswordInput,
            GeneralConfig.MaxPasswordLength,
            TMP_InputField.ContentType.Password
        );
        ConfigureInput(
            _codeInput,
            GeneralConfig.RegistrationCodeLength,
            TMP_InputField.ContentType.Standard
        );
        _emailInput.keyboardType = TouchScreenKeyboardType.EmailAddress;
        _codeInput.keyboardType = TouchScreenKeyboardType.NumberPad;
        _codeInput.characterValidation = TMP_InputField.CharacterValidation.Digit;
        _emailInput.onValueChanged.AddListener(OnCredentialsChanged);
        _usernameInput.onValueChanged.AddListener(OnCredentialsChanged);
        _passwordInput.onValueChanged.AddListener(OnCredentialsChanged);
        _confirmPasswordInput.onValueChanged.AddListener(OnCredentialsChanged);
        _codeInput.onValueChanged.AddListener(OnCodeChanged);
        _sendCodeButton.onClick.AddListener(OnSendCodeClick);
        _registerButton.onClick.AddListener(OnRegisterClick);
        _backButton.onClick.AddListener(Back);
        _bound = true;
        ClearSensitiveInputs();
        RefreshUi();

        try
        {
            await LoadLabelsAsync();
            if (_destroyed || this == null)
                return;
            _ready = true;
            if (_active)
            {
                SetHint(LoginPanelI18n.RegisterHint, NormalColor);
                RefreshUi();
            }
        }
        catch (Exception exception)
        {
            if (!_destroyed && this != null)
                Debug.LogException(exception, this);
        }
    }

    private static void ConfigureInput(
        TMP_InputField input,
        int limit,
        TMP_InputField.ContentType contentType
    )
    {
        input.contentType = contentType;
        input.characterLimit = limit;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.richText = false;
    }

    private async Task LoadLabelsAsync()
    {
        LocalizedString[] entries =
        {
            LoginPanelI18n.RegisterEmail,
            LoginPanelI18n.RegisterUsername,
            LoginPanelI18n.RegisterPassword,
            LoginPanelI18n.RegisterConfirmPassword,
            LoginPanelI18n.RegisterVerificationCode,
            LoginPanelI18n.RegisterSendCode,
            LoginPanelI18n.RegisterResendCode,
            LoginPanelI18n.RegisterBack,
            LoginPanelI18n.RegisterHint,
            LoginPanelI18n.RegisterPasswordMismatch,
            LoginPanelI18n.RegisterEmailInvalid,
            LoginPanelI18n.RegisterUsernameInvalid,
            LoginPanelI18n.RegisterPasswordInvalid,
            LoginPanelI18n.RegisterCodeSent,
            LoginPanelI18n.RegisterCodeInvalid,
            LoginPanelI18n.RegisterCodeExpired,
            LoginPanelI18n.RegisterTooManyRequests,
            LoginPanelI18n.RegisterDeliveryUnavailable,
            LoginPanelI18n.RegisterServerError,
            LoginPanelI18n.RegisterNetworkError,
            LoginPanelI18n.RegisterInvalidInput,
            LoginPanelI18n.RegisterUsernameTaken,
            LoginPanelI18n.RegisterEmailTaken,
            LoginPanelI18n.RegisterSuccess,
            LoginPanelI18n.Register,
        };
        var loads = new Task<string>[entries.Length];
        for (int i = 0; i < entries.Length; i++)
            loads[i] = entries[i].GetLocalizedStringAsync().IntoTask();
        string[] values = await Task.WhenAll(loads);
        if (_destroyed || this == null)
        {
            return;
        }
        for (int i = 0; i < entries.Length; i++)
        {
            _strings[entries[i]] = values[i];
        }
        SetPlaceholder(_emailInput, LoginPanelI18n.RegisterEmail);
        SetPlaceholder(_usernameInput, LoginPanelI18n.RegisterUsername);
        SetPlaceholder(_passwordInput, LoginPanelI18n.RegisterPassword);
        SetPlaceholder(_confirmPasswordInput, LoginPanelI18n.RegisterConfirmPassword);
        SetPlaceholder(_codeInput, LoginPanelI18n.RegisterVerificationCode);
        _registerButton.GetComponentInChildren<TMP_Text>(true).text = Text(LoginPanelI18n.Register);
        _backButton.GetComponentInChildren<TMP_Text>(true).text = Text(LoginPanelI18n.RegisterBack);
    }

    private void SetPlaceholder(TMP_InputField input, LocalizedString message)
    {
        if (input.placeholder is TMP_Text placeholder)
            placeholder.text = Text(message);
    }

    private string Text(LocalizedString message) =>
        _strings.TryGetValue(message, out string value) ? value : string.Empty;

    private void OnEnable()
    {
        _active = true;
        ++_revision;
        if (!_bound)
            return;
        ResetRegistration();
        if (_ready)
            SetHint(LoginPanelI18n.RegisterHint, NormalColor);
        RefreshUi();
    }

    private void OnDisable()
    {
        _active = false;
        ++_revision;
        ResetRegistration();
        ClearSensitiveInputs();
        // Keep _busy until an outstanding request finishes, including after reopening this form.
    }

    public void Back()
    {
        EventSystem.current?.SetSelectedGameObject(null!);
        ++_revision;
        ResetRegistration();
        ClearSensitiveInputs();
        _parent?.ShowLoginContent();
    }

    private void OnCredentialsChanged(string _)
    {
        ++_revision;
        ResetRegistration();
        if (_ready)
        {
            LocalizedString? message = null;
            if (
                _confirmPasswordInput.text.Length > 0
                && _passwordInput.text != _confirmPasswordInput.text
            )
                message = LoginPanelI18n.RegisterPasswordMismatch;
            else if (_emailInput.text.Length > 0 && !TryEmail(_emailInput.text, out _, out _))
                message = LoginPanelI18n.RegisterEmailInvalid;
            else if (_usernameInput.text.Length > 0 && !ValidUsername(_usernameInput.text))
                message = LoginPanelI18n.RegisterUsernameInvalid;
            else if (_passwordInput.text.Length > 0 && !ValidPassword(_passwordInput.text))
                message = LoginPanelI18n.RegisterPasswordInvalid;
            SetHint(
                message ?? LoginPanelI18n.RegisterHint,
                message == null ? NormalColor : ErrorColor
            );
        }
        RefreshUi();
    }

    private void OnCodeChanged(string _) => RefreshUi();

    private async void OnSendCodeClick() => await SendCodeAsync();

    private async void OnRegisterClick() => await RegisterAsync();

    public async Awaitable SendCodeAsync()
    {
        if (!CanUseForm())
        {
            return;
        }
        var invalid = CredentialsError();
        if (invalid != null)
        {
            SetHint(invalid, ErrorColor);
            return;
        }
        TryEmail(_emailInput.text, out string email, out string emailKey);
        if (CooldownSeconds(emailKey) > 0)
        {
            SetHint(LoginPanelI18n.RegisterTooManyRequests, ErrorColor);
            RefreshUi();
            return;
        }

        string rawEmail = _emailInput.text;
        string rawUsername = _usernameInput.text;
        string password = _passwordInput.text;
        string confirmation = _confirmPasswordInput.text;
        ResetRegistration();
        int revision = ++_revision;
        _busy = true;
        RefreshUi();
        try
        {
            var locale = LocalizationSettings.SelectedLocale;
            Language language =
                locale != null
                && locale.Identifier.Code.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
                    ? Language.Chinese
                    : Language.English;
            var result = await _parent.ClientManager.RegisterStartAsync(
                email,
                rawUsername.Trim(),
                password,
                language
            );

            // The server throttle applies even if the user left or edited before its response arrived.
            if (result is Ok<RegisterStartResponse, RegisterStartError> sent)
                RememberCooldown(emailKey, sent.Value.ResendAfter);
            else if (
                result is Err<RegisterStartResponse, RegisterStartError> limited
                && limited.Value.Kind
                    is RegisterStartError.ErrorKind.TooManyRequests
                        or RegisterStartError.ErrorKind.DeliveryUnavailable
            )
                RememberCooldown(
                    emailKey,
                    DateTimeOffset.UtcNow.Add(GeneralConfig.RegistrationCodeInterval)
                );
            if (!IsCurrent(revision))
                return;

            if (result is Ok<RegisterStartResponse, RegisterStartError> ok)
            {
                if (
                    string.IsNullOrWhiteSpace(ok.Value.RegistrationId)
                    || ok.Value.ExpiresAt <= DateTimeOffset.UtcNow
                )
                {
                    SetHint(LoginPanelI18n.RegisterServerError, ErrorColor);
                    return;
                }
                _registrationId = ok.Value.RegistrationId;
                _expiresAt = ok.Value.ExpiresAt;
                _sentEmail = rawEmail;
                _sentUsername = rawUsername;
                _sentPassword = password;
                _sentConfirmation = confirmation;
                _codeSent = true;
                SetHint(LoginPanelI18n.RegisterCodeSent, SuccessColor);
            }
            else if (result is Err<RegisterStartResponse, RegisterStartError> error)
            {
                SetHint(
                    error.Value.Kind switch
                    {
                        RegisterStartError.ErrorKind.InvalidInput =>
                            LoginPanelI18n.RegisterInvalidInput,
                        RegisterStartError.ErrorKind.TooManyRequests =>
                            LoginPanelI18n.RegisterTooManyRequests,
                        RegisterStartError.ErrorKind.DeliveryUnavailable =>
                            LoginPanelI18n.RegisterDeliveryUnavailable,
                        _ => LoginPanelI18n.RegisterServerError,
                    },
                    ErrorColor
                );
            }
            else
                SetHint(LoginPanelI18n.RegisterServerError, ErrorColor);
        }
        catch (Exception)
        {
            if (IsCurrent(revision))
                SetHint(LoginPanelI18n.RegisterNetworkError, ErrorColor);
        }
        finally
        {
            _busy = false;
            if (!_destroyed && this != null && _active)
                RefreshUi();
        }
    }

    public async Awaitable RegisterAsync()
    {
        if (!CanUseForm())
            return;
        var invalid = CredentialsError();
        if (invalid != null)
        {
            SetHint(invalid, ErrorColor);
            return;
        }
        if (!_codeSent || string.IsNullOrWhiteSpace(_registrationId) || !CredentialsMatch())
        {
            SetHint(LoginPanelI18n.RegisterInvalidInput, ErrorColor);
            return;
        }
        if (_expiresAt <= DateTimeOffset.UtcNow)
        {
            ExpireRegistration();
            return;
        }
        string code = _codeInput.text;
        if (!ValidCode(code))
        {
            SetHint(LoginPanelI18n.RegisterCodeInvalid, ErrorColor);
            return;
        }

        int revision = _revision;
        string registrationId = _registrationId;
        _busy = true;
        RefreshUi();
        try
        {
            var result = await _parent.ClientManager.RegisterVerifyAsync(registrationId, code);
            if (!IsCurrent(revision))
                return;
            if (result is Ok<RegisterVerifyResponse, RegisterVerifyError>)
            {
                string registeredName = _sentUsername.Trim();
                ++_revision;
                ResetRegistration();
                ClearSensitiveInputs();
                _parent.ShowLoginContent(registeredName);
            }
            else if (result is Err<RegisterVerifyResponse, RegisterVerifyError> error)
            {
                if (error.Value.Kind == RegisterVerifyError.ErrorKind.InvalidCode)
                {
                    if (_expiresAt <= DateTimeOffset.UtcNow)
                        ExpireRegistration();
                    else
                        SetHint(LoginPanelI18n.RegisterCodeInvalid, ErrorColor);
                }
                else if (
                    error.Value.Kind
                    is RegisterVerifyError.ErrorKind.UsernameTaken
                        or RegisterVerifyError.ErrorKind.EmailTaken
                )
                {
                    ResetRegistration();
                    SetHint(
                        error.Value.Kind == RegisterVerifyError.ErrorKind.UsernameTaken
                            ? LoginPanelI18n.RegisterUsernameTaken
                            : LoginPanelI18n.RegisterEmailTaken,
                        ErrorColor
                    );
                }
                else
                    SetHint(LoginPanelI18n.RegisterServerError, ErrorColor);
            }
            else
                SetHint(LoginPanelI18n.RegisterServerError, ErrorColor);
        }
        catch (Exception)
        {
            if (IsCurrent(revision))
                SetHint(LoginPanelI18n.RegisterNetworkError, ErrorColor);
        }
        finally
        {
            _busy = false;
            if (!_destroyed && this != null && _active)
                RefreshUi();
        }
    }

    private bool CanUseForm() =>
        _bound && _ready && _active && !_busy && !_destroyed;

    private bool IsCurrent(int revision) =>
        !_destroyed && this != null && _active && revision == _revision;

    private LocalizedString? CredentialsError()
    {
        if (!TryEmail(_emailInput.text, out _, out _))
            return LoginPanelI18n.RegisterEmailInvalid;
        if (!ValidUsername(_usernameInput.text))
            return LoginPanelI18n.RegisterUsernameInvalid;
        if (!ValidPassword(_passwordInput.text))
            return LoginPanelI18n.RegisterPasswordInvalid;
        if (_passwordInput.text != _confirmPasswordInput.text)
            return LoginPanelI18n.RegisterPasswordMismatch;
        return null;
    }

    private static bool ValidUsername(string username)
    {
        username = username.Trim();
        return !string.IsNullOrWhiteSpace(username)
            && username.Length <= GeneralConfig.MaxDisplayNameLength
            && !username.Contains('@');
    }

    private static bool ValidPassword(string password) =>
        password.Length >= GeneralConfig.MinPasswordLength
        && password.Length <= GeneralConfig.MaxPasswordLength;

    private static bool ValidCode(string code)
    {
        if (code.Length != GeneralConfig.RegistrationCodeLength)
            return false;
        foreach (char digit in code)
            if (digit is < '0' or > '9')
                return false;
        return true;
    }

    private static bool TryEmail(string input, out string email, out string key)
    {
        email = input.Trim();
        key = string.Empty;
        if (
            email.Length is < GeneralConfig.MinEmailLength or > GeneralConfig.MaxEmailLength
            || Encoding.UTF8.GetByteCount(email) > GeneralConfig.MaxEmailLength
        )
            return false;
        if (email.Any(character => char.IsControl(character) || character is '\u2028' or '\u2029'))
            return false;
        try
        {
            var parsed = new MailAddress(email);
            if (
                parsed.DisplayName.Length != 0
                || parsed.Address != email
                || parsed.User.Length == 0
                || parsed.Host.Length == 0
                || parsed.Host.StartsWith("[", StringComparison.Ordinal)
            )
                return false;
            string domain = new IdnMapping { UseStd3AsciiRules = true }
                .GetAscii(parsed.Host)
                .ToLowerInvariant();
            if (
                domain
                    .Split('.')
                    .Any(label => label.Length is < 1 or > GeneralConfig.MaxLabelLength)
            )
                return false;
            key = parsed.User + "@" + domain;
            return Encoding.UTF8.GetByteCount(key) <= GeneralConfig.MaxEmailLength;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private bool CredentialsMatch() =>
        _sentEmail == _emailInput.text
        && _sentUsername == _usernameInput.text
        && _sentPassword == _passwordInput.text
        && _sentConfirmation == _confirmPasswordInput.text;

    private void ResetRegistration()
    {
        _registrationId = string.Empty;
        _expiresAt = default;
        _codeSent = false;
        _sentEmail = _sentUsername = _sentPassword = _sentConfirmation = string.Empty;
        _codeInput?.SetTextWithoutNotify(string.Empty);
    }

    private void ClearSensitiveInputs()
    {
        _passwordInput?.SetTextWithoutNotify(string.Empty);
        _confirmPasswordInput?.SetTextWithoutNotify(string.Empty);
        _codeInput?.SetTextWithoutNotify(string.Empty);
    }

    private void RememberCooldown(string emailKey, DateTimeOffset deadline)
    {
        if (
            !_resendAfterByEmail.TryGetValue(emailKey, out DateTimeOffset current)
            || deadline > current
        )
            _resendAfterByEmail[emailKey] = deadline;
    }

    private int CooldownSeconds(string emailKey)
    {
        if (!_resendAfterByEmail.TryGetValue(emailKey, out DateTimeOffset deadline))
            return 0;
        return (int)Math.Max(0, Math.Ceiling((deadline - DateTimeOffset.UtcNow).TotalSeconds));
    }

    private void ExpireRegistration()
    {
        ++_revision;
        ResetRegistration();
        SetHint(LoginPanelI18n.RegisterCodeExpired, ErrorColor);
        RefreshUi();
    }

    private void Update()
    {
        if (!_bound || !_ready || Time.unscaledTime < _nextRefreshAt)
            return;
        _nextRefreshAt = Time.unscaledTime + 0.2f;
        // Let an already-submitted verification finish; the server decides its actual validity.
        if (!_busy && _codeSent && _expiresAt <= DateTimeOffset.UtcNow)
            ExpireRegistration();
        else
            RefreshUi();
    }

    private void RefreshUi()
    {
        if (!_bound)
            return;
        bool editable = CanUseForm();
        _emailInput.interactable = editable;
        _usernameInput.interactable = editable;
        _passwordInput.interactable = editable;
        _confirmPasswordInput.interactable = editable;
        bool hasRegistration =
            _codeSent
            && !string.IsNullOrWhiteSpace(_registrationId)
            && CredentialsMatch()
            && _expiresAt > DateTimeOffset.UtcNow;
        _codeInput.interactable = editable && hasRegistration;
        bool credentialsValid = _ready && CredentialsError() == null;
        TryEmail(_emailInput.text, out _, out string emailKey);
        int seconds = CooldownSeconds(emailKey);
        _sendCodeButton.interactable = editable && credentialsValid && seconds == 0;
        _registerButton.interactable =
            editable && credentialsValid && hasRegistration && ValidCode(_codeInput.text);
        _backButton.interactable = true;
        if (!_ready)
            return;
        string label = Text(
            _resendAfterByEmail.ContainsKey(emailKey)
                ? LoginPanelI18n.RegisterResendCode
                : LoginPanelI18n.RegisterSendCode
        );
        if (seconds > 0)
            label +=
                " ("
                + (seconds / 60).ToString("00", CultureInfo.InvariantCulture)
                + ":"
                + (seconds % 60).ToString("00", CultureInfo.InvariantCulture)
                + ")";
        _sendCodeButton.GetComponentInChildren<TMP_Text>(true).text = label;
    }

    private void SetHint(LocalizedString message, Color32 color)
    {
        _hintText.text = Text(message);
        _hintText.color = color;
    }

    private void OnDestroy()
    {
        _destroyed = true;
        _active = false;
        ++_revision;
        ResetRegistration();
        ClearSensitiveInputs();
        if (!_bound)
            return;
        _emailInput.onValueChanged.RemoveListener(OnCredentialsChanged);
        _usernameInput.onValueChanged.RemoveListener(OnCredentialsChanged);
        _passwordInput.onValueChanged.RemoveListener(OnCredentialsChanged);
        _confirmPasswordInput.onValueChanged.RemoveListener(OnCredentialsChanged);
        _codeInput.onValueChanged.RemoveListener(OnCodeChanged);
        _sendCodeButton.onClick.RemoveListener(OnSendCodeClick);
        _registerButton.onClick.RemoveListener(OnRegisterClick);
        _backButton.onClick.RemoveListener(Back);
    }
}
