using UnityEngine;
using UnityEngine.Localization;

namespace MistForest.Client.I18n.LoadingScene.StatusText
{
    public class StatusTextI18n : MonoBehaviour
    {
        [SerializeField]
        public LocalizedString LoadingResource = [];

        [SerializeField]
        public LocalizedString LoadingResourcesFailed = [];
    }
}
