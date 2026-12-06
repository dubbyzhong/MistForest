using UnityEngine;
using UnityEngine.EventSystems;

namespace MistForest.UI
{
    /// <summary>Also handles Escape while TMP_InputField is the selected control.</summary>
    [DisallowMultipleComponent]
    public sealed class GuestNameDialogCancelRelay : MonoBehaviour, ICancelHandler
    {
        [SerializeField]
        private GuestNameDialog dialog = null!;

        public void Configure(GuestNameDialog target) => dialog = target;

        public void OnCancel(BaseEventData eventData)
        {
            if (dialog == null || !dialog.IsOpen)
                return;
            dialog.Cancel();
            eventData.Use();
        }
    }
}
