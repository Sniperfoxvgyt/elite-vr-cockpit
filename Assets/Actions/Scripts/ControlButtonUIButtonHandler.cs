using UnityEngine;
using UnityEngine.UI;
using EVRC.Core.Overlay;

namespace EVRC.Core.Actions
{
    /// <summary>
    /// Click handler for the EditPanel spawn-grid previews. Ported from
    /// dantman/elite-vr-cockpit v0.9.0 (MPL-2.0), adapted to the fork's
    /// saved-state spawn flow (same path as the desktop AddControlButtonModal):
    /// append a SavedControlButton, save, then raise ControlButtonAddedEvent
    /// so ControlButtonManager places it and it participates in save/load.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ControlButtonUIButtonHandler : MonoBehaviour
    {
        public ControlButtonAsset controlButton;
        public SpawnZone spawnZone;
        public SavedGameState savedGameState;
        public ControlButtonAddedEvent controlButtonAddedEvent;
        private Button button;

        private void OnEnable()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClick);
            // v1: all previews interactable; the fork has no category/mode gating.
            button.interactable = true;
        }

        private void OnDisable()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(OnClick);
            }
        }

        public void OnClick()
        {
            if (controlButton == null || savedGameState == null || controlButtonAddedEvent == null)
            {
                Debug.LogWarning("ControlButtonUIButtonHandler missing references; cannot spawn.");
                return;
            }

            var spawnManager = new ControlButtonSpawnManager(savedGameState);
            // Anchor the button where the catalog says it belongs (ship/SRV/
            // fighter/foot contexts), falling back to main-ship cockpit.
            string anchorFlag;
            if (controlButton.statusFlagFilters != default(EDStatusFlags))
                anchorFlag = controlButton.statusFlagFilters.ToString();
            else if (controlButton.statusFlag2Filters != default(EDStatusFlags2))
                anchorFlag = controlButton.statusFlag2Filters.ToString();
            else
                anchorFlag = EDStatusFlags.InMainShip.ToString();
            var anchorFocus = (controlButton.guiFocusRequired != null && controlButton.guiFocusRequired.Length > 0)
                ? controlButton.guiFocusRequired[0]
                : EDGuiFocus.PanelOrNoFocus;
            var addedControlButton = new SavedControlButton()
            {
                type = controlButton.name,
                anchorGuiFocus = anchorFocus.ToString(),
                anchorStatusFlag = anchorFlag,
                overlayTransform = new OverlayTransform()
                {
                    pos = spawnManager.GetSpawnLocation(),
                    rot = Vector3.zero,
                }
            };

            savedGameState.controlButtons.Add(addedControlButton);
            savedGameState.Save();
            controlButtonAddedEvent.Raise(addedControlButton);
        }
    }
}
