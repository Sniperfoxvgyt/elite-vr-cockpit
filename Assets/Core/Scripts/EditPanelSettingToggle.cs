using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;
using EVRC.Core.Overlay;

namespace EVRC.Core
{
    /// <summary>
    /// Binds an EditPanel "Controls" tab SegmentedControl (off/on segments) to a
    /// fork BoolGameSetting, replacing the original CockpitSettingsState stack.
    /// Keeps the segments in sync when the setting changes elsewhere (desktop UI).
    /// </summary>
    public class EditPanelSettingToggle : MonoBehaviour
    {
        public SegmentedControl stateToggle;
        public Selectable offButton;
        public Selectable onButton;
        public BoolGameSetting setting;

        private void OnEnable()
        {
            if (stateToggle == null)
            {
                stateToggle = GetComponent<UnityEngine.UI.Extensions.SegmentedControl>();
            }
            if (stateToggle == null)
            {
                Debug.LogWarning("EditPanelSettingToggle: no SegmentedControl found; disabling.");
                enabled = false;
                return;
            }
            // m_segments is not serialized; the segments property populates
            // itself from child Segment components at runtime.
            if (offButton == null || onButton == null)
            {
                var segs = stateToggle.segments;
                if (segs != null && segs.Length >= 2)
                {
                    offButton = segs[0];
                    onButton = segs[1];
                }
            }
            stateToggle.onValueChanged.AddListener(OnStateToggleValueChanged);
            if (setting != null && setting.boolGameEvent != null)
            {
                setting.boolGameEvent.Event += OnSettingChanged;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (stateToggle != null)
            {
                stateToggle.onValueChanged.RemoveListener(OnStateToggleValueChanged);
            }
            if (setting != null && setting.boolGameEvent != null)
            {
                setting.boolGameEvent.Event -= OnSettingChanged;
            }
        }

        private void OnStateToggleValueChanged(int index)
        {
            if (index == -1 || setting == null) return; // happens while loading
            bool enabled = stateToggle.segments[index] == onButton;
            setting.value = enabled;
            setting.boolGameEvent.Raise(enabled);
        }

        private void OnSettingChanged(bool value)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (setting == null) return;
            var target = setting.value ? onButton : offButton;
            var index = System.Array.IndexOf(stateToggle.segments, target);
            if (index >= 0)
            {
                stateToggle.selectedSegmentIndex = index;
            }
        }
    }
}
