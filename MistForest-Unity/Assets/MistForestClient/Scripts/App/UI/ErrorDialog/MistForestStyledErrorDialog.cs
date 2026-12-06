using System;
using System.Collections;
using MistForestClient.I18n.Dialog;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MistForest.UI
{
    /// <summary>
    /// Keep ModalRoot active. Visibility and hit blocking use CanvasGroup.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ErrorDialog : MonoBehaviour
    {
        public enum Result
        {
            Confirmed,
            Dismissed,
        }

        [SerializeField]
        private CanvasGroup group = null!;

        [SerializeField]
        private TMP_Text titleText = null!;

        [SerializeField]
        private TMP_Text messageText = null!;

        [SerializeField]
        private TMP_Text confirmText = null!;

        [SerializeField]
        private Button confirmButton = null!;

        [SerializeField]
        private Button closeButton = null!;

        [SerializeField]
        private bool allowCancel = true;

        [SerializeField]
        private UnityEvent onConfirmed = new();

        [SerializeField]
        private UnityEvent onDismissed = new();

        [SerializeField]
        private DialogI18n dialogI18n = null!;

        private Action<Result>? completion;
        private bool bound;
        public bool IsOpen { get; private set; }

        private async Awaitable Awake()
        {
            if (group == null)
                group = GetComponent<CanvasGroup>();
            SetVisible(false);
            Bind();
            confirmText.text = await dialogI18n!.ConfirmText.GetLocalizedStringAsync().Task;
        }

        // Used by the editor builder. Assign the same fields in Inspector for manual assembly.
        public void Configure(
            CanvasGroup canvasGroup,
            TMP_Text title,
            TMP_Text message,
            TMP_Text confirmLabel,
            Button confirm,
            Button close
        )
        {
            Unbind();
            group = canvasGroup;
            titleText = title;
            messageText = message;
            confirmText = confirmLabel;
            confirmButton = confirm;
            closeButton = close;
            if (Application.isPlaying)
            {
                Bind();
            }
        }

        /// <returns>False if already open or not configured; the current dialog is preserved.</returns>
        public bool Show(string title, string message, Action<Result> onClosed)
        {
            if (!isActiveAndEnabled || !Bind() || IsOpen)
                return false;
            titleText.text = title;
            messageText.text = message ?? string.Empty;
            completion = onClosed;
            IsOpen = true;
            SetVisible(true);
            // Resolve the new text height before the first visible frame.
            var layoutRoot = messageText.GetComponentInParent<ContentSizeFitter>();
            if (layoutRoot != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layoutRoot.transform);
            }
            return true;
        }

        public void Confirm()
        {
            EventSystem.current.SetSelectedGameObject(null!);
            Finish(Result.Confirmed);
        }

        public void Dismiss() => Finish(Result.Dismissed);

        public void Cancel()
        {
            if (allowCancel)
                Dismiss();
        }

        private bool Bind()
        {
            if (bound)
                return true;
            if (
                group == null
                || titleText == null
                || messageText == null
                || confirmText == null
                || confirmButton == null
                || closeButton == null
            )
            {
                Debug.LogError("MistForestStyledErrorDialog: assign all UI references.", this);
                return false;
            }
            confirmButton.onClick.AddListener(Confirm);
            closeButton.onClick.AddListener(Dismiss);
            bound = true;
            return true;
        }

        private void Finish(Result result)
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            SetVisible(false);
            var callback = completion;
            completion = null;
            // Notify the project even if a per-call callback throws.
            try
            {
                callback?.Invoke(result);
            }
            finally
            {
                if (result == Result.Confirmed)
                    onConfirmed.Invoke();
                else
                    onDismissed.Invoke();
            }
        }

        private void SetVisible(bool visible)
        {
            if (group == null)
            {
                return;
            }
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            IsOpen = visible;
        }

        private void OnDisable()
        {
            IsOpen = false;
            completion = null;
            SetVisible(false);
        }

        private void Unbind()
        {
            if (bound)
            {
                confirmButton?.onClick.RemoveListener(Confirm);
                closeButton?.onClick.RemoveListener(Dismiss);
            }
            bound = false;
        }

        private void OnDestroy() => Unbind();
    }
}
