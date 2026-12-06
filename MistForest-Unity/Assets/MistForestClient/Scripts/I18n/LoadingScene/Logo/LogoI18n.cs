using UnityEngine;
using UnityEngine.Localization;

namespace MistForest.Client.I18n.LoadingScene.Logo
{
    public class LogoI18n : MonoBehaviour
    {
        [SerializeField]
        public LocalizedAsset<Sprite> Logo = null!;
    }
}
