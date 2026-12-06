using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DG.Tweening;
using MistForest.Client.I18n;
using MistForest.Client.I18n.LoadingScene.Logo;
using UnityEngine;
using UnityEngine.Localization.SmartFormat.Utilities;
using UnityEngine.UI;

namespace MistForest.Client.App.LoadingScreen
{
    public class Logo : MonoBehaviour
    {
        private Image _logoImage = null!;

        private CanvasGroup _logoGroup = null!;

        [SerializeField]
        private LogoI18n _logoI18n = null!;

        private void Start()
        {
            _logoGroup = GetComponent<CanvasGroup>();
            _logoImage = GetComponent<Image>();
            Disappear();
        }

        public void Disappear()
        {
            _logoGroup.alpha = 0;
        }

        public async Awaitable RevealLogo()
        {
            RectTransform rect = _logoImage.rectTransform;

            const int startPosY = 215;
            const int endPosY = 265;
            const float duration = 0.8f;

            _logoGroup.alpha = 0;
            _logoGroup.blocksRaycasts = false;
            rect.anchoredPosition = new Vector2(0, startPosY);

            Sequence sequence = DOTween
                .Sequence()
                .Append(_logoGroup.DOFade(1, duration).SetEase(Ease.InOutSine))
                .Join(rect.DOAnchorPosY(endPosY, duration).SetEase(Ease.OutCubic))
                .SetUpdate(true)
                .SetLink(_logoGroup.gameObject)
                .SetLink(rect.gameObject);

            await sequence.AsyncWaitForCompletion();
            _logoGroup.blocksRaycasts = true;
        }

        public async Task SetLogoFromCode(Language language)
        {
            _logoImage.sprite = await (
                language switch
                {
                    Language.Chinese => _logoI18n.Logo.LoadAssetAsync().Task,
                    Language.English => _logoI18n.Logo.LoadAssetAsync().Task,
                    _ => throw new NotImplementedException(),
                }
            );
        }
    }
}
