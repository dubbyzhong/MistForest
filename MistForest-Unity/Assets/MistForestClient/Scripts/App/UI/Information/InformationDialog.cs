using System;
using System.Collections;
using MistForestClient.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace MistForest.UI
{
    /// <summary>A modal status line, with the same dot sequence as the loading-screen status.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class InformationDialog : MonoBehaviour
    {
        [SerializeField]
        private CanvasGroup group = null!;

        [SerializeField]
        private TMP_Text statusText = null!;

        private const float DotsInterval = 0.5f;
        private Awaitable? dotsAnimation;
        private GameObject? previousSelection;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (group == null)
                group = GetComponent<CanvasGroup>();
            Hide();
        }

        public void Configure(CanvasGroup canvasGroup, TMP_Text text)
        {
            group = canvasGroup;
            statusText = text;
            if (Application.isPlaying)
                Hide();
        }

        /// <summary>Completes when the translated status is displayed. Hide closes it separately.</summary>
        public async Awaitable ShowAsync(LocalizedString message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));
            EnsureReady();
            StopDots();
            // Keep an existing modal's focus while a replacement translation is loading.

            string value = await message.GetLocalizedStringAsync().IntoTask();
            if (this == null || !isActiveAndEnabled)
                return;
            ShowReady(value);
        }

        public void Show(string message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));
            EnsureReady();
            StopDots();
            ShowReady(message);
        }

        public void Hide()
        {
            StopDots();
            bool wasOpen = IsOpen;
            SetVisible(false);
            if (wasOpen)
                RestoreSelection();
        }

        public void Close() => Hide();

        private void EnsureReady()
        {
            if (!isActiveAndEnabled || group == null || statusText == null)
                throw new InvalidOperationException(
                    "InformationDialog must be active and have its CanvasGroup and status text assigned."
                );
        }

        private void ShowReady(string message)
        {
            if (!IsOpen)
                previousSelection = EventSystem.current?.currentSelectedGameObject;
            statusText.text = message + " ";
            SetVisible(true);
            // Deselect an underlying TMP_InputField so it cannot keep receiving keyboard input.
            EventSystem.current?.SetSelectedGameObject(gameObject);
            dotsAnimation = AnimateDots(message);
        }

        private void RestoreSelection()
        {
            var oldSelection = previousSelection;
            previousSelection = null;
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;
            if (oldSelection != null && oldSelection.activeInHierarchy)
            {
                var selectable = oldSelection.GetComponent<Selectable>();
                if (selectable != null && selectable.IsActive() && selectable.IsInteractable())
                {
                    eventSystem.SetSelectedGameObject(oldSelection);
                    return;
                }
            }
            var selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform))
                eventSystem.SetSelectedGameObject(null!);
        }

        private async Awaitable AnimateDots(string message)
        {
            int dotsCount = 0;
            while (true)
            {
                await Awaitable.WaitForSecondsAsync(DotsInterval);
                dotsCount = (dotsCount + 1) % 4;
                statusText.text = $"{message} {new string('.', dotsCount)}";
            }
        }

        private void StopDots()
        {
            dotsAnimation?.Cancel();
            dotsAnimation = null;
        }

        private void SetVisible(bool visible)
        {
            IsOpen = visible;
            if (group == null)
                return;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }

        private void OnDisable() => Hide();

        private void OnDestroy() => Hide();
    }
}
