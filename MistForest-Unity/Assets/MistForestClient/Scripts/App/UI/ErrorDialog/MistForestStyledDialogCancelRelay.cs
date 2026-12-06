using UnityEngine;
using UnityEngine.EventSystems;

namespace MistForest.UI.V2
{
    // Cancel is sent to the selected GameObject; put a relay on both buttons.
    public sealed class MistForestStyledDialogCancelRelay : MonoBehaviour, ICancelHandler
    {
        [SerializeField]
        private ErrorDialog dialog;

        public void Configure(ErrorDialog target) => dialog = target;

        public void OnCancel(BaseEventData eventData)
        {
            if (dialog == null || !dialog.IsOpen)
                return;
            dialog.Cancel();
            eventData.Use();
        }
    }
}
