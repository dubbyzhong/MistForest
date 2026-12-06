using MistForest.Client.I18n.LoadingScene.LoginPanel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LoginContent : MonoBehaviour
{
    private TMP_InputField _usernameInput = null!;
    private TMP_InputField _passwordInput = null!;
    private Toggle _rememberAccountToggle = null!;
    private Toggle _autoLoginToggle = null!;
    private Button _loginButton = null!;
    private Button _guestLoginButton = null!;
    private Button _registerButton = null!;
    private TMP_Text _loginButtonText = null!;
    private string _defaultLoginButtonText = string.Empty;
    private string _loginSuccessText = string.Empty;
    private bool _showLoginSuccess;
    public LoginPanelI18n LoginPanelI18n = null!;

    public const string RememberAccountKey = "MistForest.RememberAccount";
    public const string RememberedLoginIdentifierKey = "MistForest.RememberedLoginIdentifier";
    public const string AutoLoginKey = "MistForest.AutoLogin";
    public const string LastGuestLoginKey = "MistForest.LastGuestLogin";
    private const string LegacyRememberPasswordKey = "MistForest.RememberPassword";
    private const string LegacyRememberedPasswordKey = "MistForest.RememberedPassword";

    private void Awake()
    {
        // Carry over the old preference, then remove the plaintext password saved by older builds.
        bool changed = false;
        if (!PlayerPrefs.HasKey(RememberAccountKey) && PlayerPrefs.HasKey(LegacyRememberPasswordKey))
        {
            PlayerPrefs.SetInt(RememberAccountKey, PlayerPrefs.GetInt(LegacyRememberPasswordKey));
            changed = true;
        }
        if (PlayerPrefs.HasKey(LegacyRememberPasswordKey))
        {
            PlayerPrefs.DeleteKey(LegacyRememberPasswordKey);
            changed = true;
        }
        if (PlayerPrefs.HasKey(LegacyRememberedPasswordKey))
        {
            PlayerPrefs.DeleteKey(LegacyRememberedPasswordKey);
            changed = true;
        }
        if (changed)
            PlayerPrefs.Save();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private async Awaitable Start()
    {
        _usernameInput = transform.Find("UsernameInput").GetComponent<TMP_InputField>();
        _passwordInput = transform.Find("PasswordInput").GetComponent<TMP_InputField>();
        _rememberAccountToggle = transform
            .Find("PreferencesRow/RememberAccountToggle")
            .GetComponent<Toggle>();
        _autoLoginToggle = transform.Find("PreferencesRow/AutoLoginToggle").GetComponent<Toggle>();
        _loginButton = transform.Find("LoginButton").GetComponent<Button>();
        _loginButtonText = _loginButton.GetComponentInChildren<TMP_Text>();
        _guestLoginButton = transform
            .Find("SecondaryButtons/GuestLoginButton")
            .GetComponent<Button>();
        _registerButton = transform.Find("SecondaryButtons/RegisterButton").GetComponent<Button>();

        (_usernameInput.placeholder as TMP_Text)!.text = await LoginPanelI18n
            .User.GetLocalizedStringAsync()
            .Task;
        (_passwordInput.placeholder as TMP_Text)!.text = await LoginPanelI18n
            .Password.GetLocalizedStringAsync()
            .Task;
        _rememberAccountToggle.GetComponentInChildren<TMP_Text>()!.text = await LoginPanelI18n
            .RememberAccount.GetLocalizedStringAsync()
            .Task;
        _autoLoginToggle.GetComponentInChildren<TMP_Text>()!.text = await LoginPanelI18n
            .AutoLogin.GetLocalizedStringAsync()
            .Task;
        _defaultLoginButtonText = await LoginPanelI18n
            .Login_Button.GetLocalizedStringAsync()
            .Task;
        _loginSuccessText = await LoginPanelI18n.LoginSuccess.GetLocalizedStringAsync().Task;
        _loginButtonText.text = _showLoginSuccess
            ? _loginSuccessText
            : _defaultLoginButtonText;
        _guestLoginButton.GetComponentInChildren<TMP_Text>()!.text = await LoginPanelI18n
            .GuestLogin.GetLocalizedStringAsync()
            .Task;
        _registerButton.GetComponentInChildren<TMP_Text>()!.text = await LoginPanelI18n
            .Register.GetLocalizedStringAsync()
            .Task;

        _rememberAccountToggle.isOn = PlayerPrefs.GetInt(RememberAccountKey) == 1;
        _autoLoginToggle.isOn = PlayerPrefs.GetInt(AutoLoginKey) == 1;
        if (_rememberAccountToggle.isOn)
        {
            if (PlayerPrefs.HasKey(RememberedLoginIdentifierKey))
            {
                _usernameInput.SetTextWithoutNotify(
                    PlayerPrefs.GetString(RememberedLoginIdentifierKey)
                );
            }
        }
        else if (PlayerPrefs.HasKey(RememberedLoginIdentifierKey))
        {
            PlayerPrefs.DeleteKey(RememberedLoginIdentifierKey);
            PlayerPrefs.Save();
        }

        _loginButton.onClick.AddListener(OnLoginButtonClick);
        _guestLoginButton.onClick.AddListener(OnGuestLoginButtonClick);
        _registerButton.onClick.AddListener(OnRegisterButtonClick);
        _rememberAccountToggle.onValueChanged.AddListener(OnRememberAccountToggleChanged);
        _autoLoginToggle.onValueChanged.AddListener(OnAutoLoginToggleChanged);
    }

    private async void OnLoginButtonClick()
    {
        EventSystem.current?.SetSelectedGameObject(null!);
        await GetComponentInParent<LoginPanel>().RegisteredLogin(
            _usernameInput.text,
            _passwordInput.text
        );
    }

    private async void OnGuestLoginButtonClick()
    {
        EventSystem.current?.SetSelectedGameObject(null!);
        await GetComponentInParent<LoginPanel>().GuestLogin();
    }

    private void OnRegisterButtonClick()
    {
        EventSystem.current?.SetSelectedGameObject(null!);
        GetComponentInParent<LoginPanel>().ShowRegisterContent();
    }

    private void OnRememberAccountToggleChanged(bool isOn)
    {
        if (!isOn)
        {
            _autoLoginToggle.isOn = false;
            PlayerPrefs.DeleteKey(RememberedLoginIdentifierKey);
        }
        SavePreferenceFlags();
    }

    private void OnAutoLoginToggleChanged(bool isOn)
    {
        if (isOn)
        {
            _rememberAccountToggle.isOn = true;
        }
        SavePreferenceFlags();
    }

    private void OnDestroy()
    {
        SavePreferenceFlags();
    }

    public void ResetLoginButtonText()
    {
        _showLoginSuccess = false;
        if (_loginButtonText != null)
            _loginButtonText.text = _defaultLoginButtonText;
    }

    public void ShowLoginSuccess()
    {
        _showLoginSuccess = true;
        if (_passwordInput != null)
            _passwordInput.SetTextWithoutNotify(string.Empty);
        if (_loginButtonText != null)
            _loginButtonText.text = _loginSuccessText;
    }

    public void MarkGuestLogin()
    {
        PlayerPrefs.SetInt(LastGuestLoginKey, 1);
        PlayerPrefs.Save();
    }

    public void MarkRegisteredLogin(string loginIdentifier)
    {
        PlayerPrefs.SetInt(LastGuestLoginKey, 0);
        if (_rememberAccountToggle.isOn)
        {
            PlayerPrefs.SetString(RememberedLoginIdentifierKey, loginIdentifier);
        }
        else
        {
            PlayerPrefs.DeleteKey(RememberedLoginIdentifierKey);
        }
        PlayerPrefs.Save();
    }

    public void PrefillIdentifier(string loginIdentifier)
    {
        _usernameInput.SetTextWithoutNotify(loginIdentifier);
        _passwordInput.SetTextWithoutNotify(string.Empty);
        if (_loginButtonText != null)
            _loginButtonText.text = _defaultLoginButtonText;
    }

    private void SavePreferenceFlags()
    {
        if (_rememberAccountToggle == null)
        {
            Debug.LogError("RememberAccountToggle is null");
            return;
        }
        PlayerPrefs.SetInt(RememberAccountKey, _rememberAccountToggle.isOn ? 1 : 0);
        PlayerPrefs.SetInt(AutoLoginKey, _autoLoginToggle.isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    // Update is called once per frame
    void Update() { }
}
