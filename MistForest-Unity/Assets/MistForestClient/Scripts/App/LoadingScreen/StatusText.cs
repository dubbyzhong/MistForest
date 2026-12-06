using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace MistForest.Client.App.LoadingScreen
{
    public class StatusText : MonoBehaviour
    {
        private TMP_Text _statusText = null!;
        private int _dotsCount = 0;
        private Awaitable? _dotsAnimation = null;
        private const float _dotsInterval = 0.5f;

        private void Start()
        {
            _statusText = GetComponent<TMP_Text>();
            _statusText.text = "";
        }

        public async Awaitable SetLoadingTextWithDots(
            LocalizedString content,
            Dictionary<string, object>? parameters
        )
        {
            string value = await ExtractString(content, parameters);

            StopLoadingText();
            _dotsCount = 0;
            RenderLoadingText(value, true);
            _dotsAnimation = PlayDotsAnimation(value);
        }

        public async Task SetLoadingText(
            LocalizedString content,
            Dictionary<string, object>? parameters
        )
        {
            string value = await ExtractString(content, parameters);

            StopLoadingText();
            _dotsCount = 0;
            RenderLoadingText(value, false);
        }

        private async Task<string> ExtractString(
            LocalizedString content,
            Dictionary<string, object>? parameters
        )
        {
            var getHandle =
                parameters != null
                    ? content.GetLocalizedStringAsync(parameters)
                    : content.GetLocalizedStringAsync();
            return await getHandle.Task;
        }

        public void StopLoadingText()
        {
            if (_dotsAnimation is not Awaitable dotsAnimation)
            {
                return;
            }

            dotsAnimation.Cancel();
            _dotsAnimation = null;
        }

        public void Disappear()
        {
            _statusText.alpha = 0;
        }

        private void RenderLoadingText(string value, bool dotsDisplay)
        {
            _statusText.text = value + (dotsDisplay ? $" {new string('.', _dotsCount)}" : "");
        }

        private async Awaitable PlayDotsAnimation(string value)
        {
            while (true)
            {
                await Awaitable.WaitForSecondsAsync(_dotsInterval);
                _dotsCount = (_dotsCount + 1) % 4;
                RenderLoadingText(value, true);
            }
        }
    }
}
