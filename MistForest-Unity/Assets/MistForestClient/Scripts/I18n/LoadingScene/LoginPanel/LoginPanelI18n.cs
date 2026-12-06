using System;
using UnityEngine;
using UnityEngine.Localization;

namespace MistForest.Client.I18n.LoadingScene.LoginPanel
{
    public class LoginPanelI18n : MonoBehaviour
    {
        [SerializeField]
        public LocalizedString User = [];

        [SerializeField]
        public LocalizedString Password = [];

        [SerializeField]
        public LocalizedString Login_Button = [];

        [SerializeField]
        public LocalizedString LoginErrorTitle =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "LoginErrorTitle");

        [SerializeField]
        public LocalizedString LoginInputRequired =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "LoginInputRequired");

        [SerializeField]
        public LocalizedString LoginAccountNotFound =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "LoginAccountNotFound");

        [SerializeField]
        public LocalizedString LoginWrongPassword =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "LoginWrongPassword");

        [SerializeField]
        public LocalizedString LoginSuccess =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "LoginSuccess");

        [SerializeField]
        public LocalizedString Register = [];

        [SerializeField]
        public LocalizedString GuestLogin = [];

        [SerializeField]
        public LocalizedString RememberAccount = [];

        [SerializeField]
        public LocalizedString AutoLogin = [];

        [SerializeField]
        public LocalizedString ConnectFailedTitle = [];

        [SerializeField]
        public LocalizedString ConnectFailedContent = [];

        [SerializeField]
        public LocalizedString AutoLoginExpiredTitle = [];

        [SerializeField]
        public LocalizedString AutoLoginExpiredContent = [];

        [SerializeField]
        public LocalizedString ServerErrorTitle = [];

        [SerializeField]
        public LocalizedString ServerErrorContent = [];

        [SerializeField]
        public LocalizedString GuestNameTitle = [];

        [SerializeField]
        public LocalizedString GuestNameHint = [];

        [SerializeField]
        public LocalizedString GuestNamePlaceholder = [];

        [SerializeField]
        public LocalizedString GuestNameConfirm = [];

        [SerializeField]
        public LocalizedString GuestNameRandomize = [];

        [SerializeField]
        public LocalizedString GuestNameRequired = [];

        [SerializeField]
        public LocalizedString GuestNameErrorTitle = [];

        [SerializeField]
        public LocalizedString GuestNameInvalid = [];

        [SerializeField]
        public LocalizedString GuestNameConflict = [];

        [SerializeField]
        public LocalizedString Connecting =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "Connecting");

        [SerializeField]
        public LocalizedString RegisterEmail =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterEmail");

        [SerializeField]
        public LocalizedString RegisterUsername =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterUsername");

        [SerializeField]
        public LocalizedString RegisterPassword =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterPassword");

        [SerializeField]
        public LocalizedString RegisterConfirmPassword =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterConfirmPassword");

        [SerializeField]
        public LocalizedString RegisterVerificationCode =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterVerificationCode");

        [SerializeField]
        public LocalizedString RegisterSendCode =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterSendCode");

        [SerializeField]
        public LocalizedString RegisterResendCode =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterResendCode");

        [SerializeField]
        public LocalizedString RegisterBack =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterBack");

        [SerializeField]
        public LocalizedString RegisterHint =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterHint");

        [SerializeField]
        public LocalizedString RegisterPasswordMismatch =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterPasswordMismatch");

        [SerializeField]
        public LocalizedString RegisterEmailInvalid =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterEmailInvalid");

        [SerializeField]
        public LocalizedString RegisterUsernameInvalid =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterUsernameInvalid");

        [SerializeField]
        public LocalizedString RegisterPasswordInvalid =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterPasswordInvalid");

        [SerializeField]
        public LocalizedString RegisterCodeSent =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterCodeSent");

        [SerializeField]
        public LocalizedString RegisterCodeInvalid =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterCodeInvalid");

        [SerializeField]
        public LocalizedString RegisterCodeExpired =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterCodeExpired");

        [SerializeField]
        public LocalizedString RegisterTooManyRequests =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterTooManyRequests");

        [SerializeField]
        public LocalizedString RegisterDeliveryUnavailable =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterDeliveryUnavailable");

        [SerializeField]
        public LocalizedString RegisterServerError =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterServerError");

        [SerializeField]
        public LocalizedString RegisterNetworkError =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterNetworkError");

        [SerializeField]
        public LocalizedString RegisterInvalidInput =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterInvalidInput");

        [SerializeField]
        public LocalizedString RegisterUsernameTaken =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterUsernameTaken");

        [SerializeField]
        public LocalizedString RegisterEmailTaken =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterEmailTaken");

        [SerializeField]
        public LocalizedString RegisterSuccess =
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), "RegisterSuccess");

        private static LocalizedString GuestNameString(string key) =>
            new(new Guid("f4de92eece99205e3ab9d0c43327e42e"), key);
    }
}
