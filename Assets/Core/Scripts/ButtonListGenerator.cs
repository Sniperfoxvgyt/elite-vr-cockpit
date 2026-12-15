using UnityEngine;
using UnityEngine.UI;
using EVRC.Core.Actions;
using EVRC.Core.Overlay;

namespace EVRC.Core
{
    /// <summary>
    /// Populates the EditPanel "Buttons" tab spawn grid from the control button
    /// catalog. Ported from dantman/elite-vr-cockpit v0.9.0 (MPL-2.0).
    /// </summary>
    public class ButtonListGenerator : MonoBehaviour
    {
        public GameObject buttonPreviewPrefab;
        public SpawnZone spawnZone;
        public ControlButtonAssetCatalog controlButtonCatalog;

        private void Start()
        {
            buttonPreviewPrefab.SetActive(false);
            foreach (var controlButton in controlButtonCatalog.controlButtons)
            {
                var buttonPreview = Instantiate(buttonPreviewPrefab);
                var image = buttonPreview.GetComponentInChildren<Image>();
                var textMesh = buttonPreview.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                var handler = buttonPreview.GetComponentInChildren<ControlButtonUIButtonHandler>();

                buttonPreview.name = controlButton.name;
                handler.controlButton = controlButton;
                handler.spawnZone = spawnZone;
                var sprite = controlButton.GetPreviewTexture();
                if (sprite)
                {
                    image.sprite = sprite;
                }
                textMesh.text = controlButton.GetLabelText();

                buttonPreview.transform.SetParent(transform, false);
                buttonPreview.SetActive(true);
            }
        }
    }
}
