using System;
using System.Collections;
using System.Threading.Tasks;
using MistForest.Client.I18n.LoadingScene.LoginPanel;
using MistForestClient.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace MistForest.UI
{
    /// <summary>A local name editor. The caller decides when and how to create the guest account.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class GuestNameDialog : MonoBehaviour
    {
        public const int MaximumNameLength = 32;

        [SerializeField]
        private CanvasGroup group = null!;

        [SerializeField]
        private RectTransform panelRect = null!;

        [SerializeField]
        private TMP_Text titleText = null!;

        [SerializeField]
        private TMP_InputField nameInput = null!;

        [SerializeField]
        private TMP_Text hintText = null!;

        [SerializeField]
        private TMP_Text confirmText = null!;

        [SerializeField]
        private Button randomizeButton = null!;

        [SerializeField]
        private Button confirmButton = null!;

        [SerializeField]
        private Button closeButton = null!;

        private GuestNameGenerator? generator;
        private Coroutine? focusRoutine;
        private static Color32 normalHintColor = new(157, 192, 201, 255);
        private static Color32 errorHintColor = new(242, 191, 138, 255);
        private string defaultHint = string.Empty;
        private string requiredMessage = string.Empty;
        private string invalidMessage = string.Empty;
        private bool bound;
        private bool visible;
        private Func<string, Awaitable>? createGuest;

        public bool IsOpen;
        public string CurrentName => nameInput != null ? nameInput.text : string.Empty;
        public string ConflictMessage { get; private set; } = string.Empty;
        public string RandomizeLabel { get; private set; } = string.Empty;

        private void Awake()
        {
            if (group == null)
                group = GetComponent<CanvasGroup>();
            SetVisible(false);
            Bind();
        }

        /// <summary>Used by prefab authoring; all references belong to this modal's hierarchy.</summary>
        public void Configure(
            CanvasGroup canvasGroup,
            RectTransform panel,
            TMP_Text title,
            TMP_InputField input,
            TMP_Text hint,
            TMP_Text confirmLabel,
            Button randomize,
            Button confirm,
            Button close
        )
        {
            Unbind();
            group = canvasGroup;
            panelRect = panel;
            titleText = title;
            nameInput = input;
            hintText = hint;
            confirmText = confirmLabel;
            randomizeButton = randomize;
            confirmButton = confirm;
            closeButton = close;
            ConfigureCancelRelays();
            if (Application.isPlaying)
                Bind();
        }

        public void SetStatus(bool status)
        {
            group.interactable = status;
        }

        public bool Status() => group.interactable;

        /// <summary>Returns the edited, trimmed name, or null when the user cancels.</summary>
        public async Awaitable ShowAsync(
            GuestNameGenerator nameGenerator,
            LoginPanelI18n i18n,
            string? initialName,
            string? validationMessage,
            Func<string, Awaitable>? createGuest
        )
        {
            if (i18n == null)
                throw new ArgumentNullException(nameof(i18n));
            if (!isActiveAndEnabled || !Bind())
                throw new InvalidOperationException(
                    "GuestNameDialog must be active and configured before opening."
                );
            if (IsOpen)
                throw new InvalidOperationException("GuestNameDialog is already open.");

            IsOpen = true;
            this.createGuest = createGuest;
            generator = nameGenerator ?? throw new ArgumentNullException(nameof(nameGenerator));
            try
            {
                if (this == null || !isActiveAndEnabled)
                    return;

                titleText.text = await i18n.GuestNameTitle.GetLocalizedStringAsync().IntoTask();
                defaultHint = await i18n.GuestNameHint.GetLocalizedStringAsync().IntoTask();
                (nameInput.placeholder as TMP_Text)!.text = await i18n
                    .GuestNamePlaceholder.GetLocalizedStringAsync()
                    .IntoTask();
                confirmText.text = await i18n.GuestNameConfirm.GetLocalizedStringAsync().IntoTask();
                RandomizeLabel = await i18n.GuestNameRandomize.GetLocalizedStringAsync().IntoTask();
                var randomizeText = randomizeButton.GetComponentInChildren<TMP_Text>(true);
                if (randomizeText != null)
                    randomizeText.text = RandomizeLabel;
                requiredMessage = await i18n.GuestNameRequired.GetLocalizedStringAsync().IntoTask();
                invalidMessage = await i18n.GuestNameInvalid.GetLocalizedStringAsync().IntoTask();
                ConflictMessage = await i18n.GuestNameConflict.GetLocalizedStringAsync().IntoTask();

                nameInput.SetTextWithoutNotify(initialName ?? nameGenerator.Generate());
                SetHint(
                    validationMessage ?? defaultHint,
                    !string.IsNullOrWhiteSpace(validationMessage)
                );
                SetVisible(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
                await Awaitable.NextFrameAsync();
                SelectInput();
                return;
            }
            catch
            {
                if (IsOpen)
                    Finish();
                throw;
            }
        }

        public void Randomize()
        {
            if (!visible || generator == null)
                return;
            nameInput.SetTextWithoutNotify(generator.Generate());
            SetHint(defaultHint, false);
            SelectInput();
        }

        public async void Confirm()
        {
            if (!visible)
                return;
            string name = nameInput.text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                SetHint(requiredMessage, true);
                SelectInput();
                return;
            }
            if (name.Length > MaximumNameLength)
            {
                SetHint(invalidMessage, true);
                SelectInput();
                return;
            }
            nameInput.SetTextWithoutNotify(name);
            await createGuest!.Invoke(name);
        }

        public void Cancel() => Finish();

        private bool Bind()
        {
            if (bound)
                return true;
            if (
                group == null
                || panelRect == null
                || titleText == null
                || nameInput == null
                || hintText == null
                || confirmText == null
                || randomizeButton == null
                || confirmButton == null
                || closeButton == null
            )
                return false;

            nameInput.characterLimit = MaximumNameLength;
            nameInput.lineType = TMP_InputField.LineType.SingleLine;
            nameInput.richText = false;
            nameInput.onSubmit.AddListener(OnInputSubmit);
            nameInput.onEndEdit.AddListener(OnInputEndEdit);
            nameInput.onValueChanged.AddListener(OnInputChanged);
            randomizeButton.onClick.AddListener(Randomize);
            confirmButton.onClick.AddListener(Confirm);
            closeButton.onClick.AddListener(Cancel);
            ConfigureCancelRelays();
            bound = true;
            return true;
        }

        private void ConfigureCancelRelays()
        {
            AddCancelRelay(nameInput);
            AddCancelRelay(randomizeButton);
            AddCancelRelay(confirmButton);
            AddCancelRelay(closeButton);
        }

        private void AddCancelRelay(Component target)
        {
            if (target == null)
                return;
            var relay = target.GetComponent<GuestNameDialogCancelRelay>();
            if (relay == null)
                relay = target.gameObject.AddComponent<GuestNameDialogCancelRelay>();
            relay.Configure(this);
        }

        private void OnInputSubmit(string _) => Confirm();

        private void OnInputEndEdit(string _)
        {
            // TMP can consume the keyboard Escape event before the UI module sends ICancelHandler.
            if (visible && nameInput.wasCanceled)
                Cancel();
        }

        private void OnInputChanged(string _) => SetHint(defaultHint, false);

        private void SetHint(string text, bool error)
        {
            hintText.text = text;
            hintText.color = error ? errorHintColor : normalHintColor;
        }

        private void SetVisible(bool show)
        {
            visible = show;
            if (group == null)
                return;
            group.alpha = show ? 1f : 0f;
            group.interactable = show;
            group.blocksRaycasts = show;
        }

        private void SelectInput()
        {
            if (EventSystem.current == null || nameInput == null)
                return;
            EventSystem.current.SetSelectedGameObject(nameInput.gameObject);
            nameInput.ActivateInputField();
            nameInput.MoveTextEnd(false);
        }

        private void LateUpdate()
        {
            if (!visible || !group.interactable || EventSystem.current == null)
                return;
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null || !selected.transform.IsChildOf(transform))
                SelectInput();
        }

        private void Finish()
        {
            generator = null;
            IsOpen = false;
            createGuest = null;
            StopFocus();
            SetVisible(false);
            RestoreSelection();
        }

        private void RestoreSelection()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;
            var selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform))
                eventSystem.SetSelectedGameObject(null!);
        }

        private void StopFocus()
        {
            if (focusRoutine != null)
                StopCoroutine(focusRoutine);
            focusRoutine = null;
        }

        private void OnDisable()
        {
            Finish();
            StopFocus();
            SetVisible(false);
        }

        private void Unbind()
        {
            if (!bound)
                return;
            nameInput?.onSubmit.RemoveListener(OnInputSubmit);
            nameInput?.onEndEdit.RemoveListener(OnInputEndEdit);
            nameInput?.onValueChanged.RemoveListener(OnInputChanged);
            randomizeButton?.onClick.RemoveListener(Randomize);
            confirmButton?.onClick.RemoveListener(Confirm);
            closeButton?.onClick.RemoveListener(Cancel);
            bound = false;
        }

        private void OnDestroy()
        {
            Finish();
            Unbind();
        }
    }
}
