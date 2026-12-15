using UnityEngine;
using UnityEditor;
using System.Text.RegularExpressions;
using EVRC.Core;
using EVRC.Core.Overlay;

/// <summary>
/// The ported EditPanel UGUI tree was authored for the original rig's 200x200 px
/// canvas. Our shell initially used a 1024 px canvas, which collapsed all content
/// into a top-left band. Restore the 200 px design size and convert to meters via
/// localScale (0.5 m / 200 px), keeping the 1024 px RenderTexture as resolution.
/// </summary>
public static class PortFixes2
{
    public static void FixCanvasScale()
    {
        var path = "Assets/Overlay/Prefabs/EditPanel/EditPanelHologram.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var canvas = root.GetComponentInChildren<Canvas>(true);
            if (canvas == null) { Debug.LogError("PortFixes2: canvas not found"); return; }
            var rect = canvas.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(200, 200);
            rect.localScale = Vector3.one * (0.5f / 200f);
            Debug.Log($"PortFixes2: canvas sizeDelta={rect.sizeDelta} localScale={rect.localScale}");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PortFixes2: done");
    }

    public static void Polish()
    {
        // Map the four legacy settings components (deleted from the ported
        // ControlsContents) to fork BoolGameSettings by document order, and
        // hide the 6DOF section (the fork has no 6DOF setting).
        var origPath = "E:/AI/VR hotas/dantman-original/Assets/Prefabs/EditPanel/ControlsContents.prefab";
        var origText = System.IO.File.ReadAllText(origPath);
        var legacy = new[]
        {
            "19da440f409f9ba4b98878599243f5e0", // SixDofController
            "e440f544e2f14f849b8619533fce71c9", // JoystickSettings
            "976de906239ef4b49a029f44a559f091", // ThrottleSettings
            "25321db7f735cc64197863431425910a", // PowerDistributionPanel
        };
        var order = new System.Collections.Generic.List<string>();
        foreach (Match m in Regex.Matches(origText, "m_Script: \\{fileID: 11500000, guid: ([0-9a-f]{32})"))
        {
            var g = m.Groups[1].Value;
            if (System.Array.IndexOf(legacy, g) >= 0 && !order.Contains(g)) order.Add(g);
        }
        Debug.Log("PortFixes2: legacy settings order = " + string.Join(",", order));

        var joystick = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath("3b2b710e34f95b043851a4fa3b05c3b6"));
        var throttle = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath("c1064cd1bb531ad4089c365098e0a3f2"));
        var power = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath("6e8e463f37fe7044488aa8f4fd24e1e4"));

        var path = "Assets/Overlay/Prefabs/EditPanel/EditPanelHologram.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var segs = root.GetComponentsInChildren<MonoBehaviour>(true);
            var list = new System.Collections.Generic.List<MonoBehaviour>();
            foreach (var mb in segs)
                if (mb != null && mb.GetType().Name == "SegmentedControl") list.Add(mb);
            foreach (var seg in list)
            {
                // section root = direct child of the ControlsContents page
                var t = seg.transform;
                while (t.parent != null && t.parent.name != "ControlsContents") t = t.parent;
                var title = "";
                foreach (var mb in t.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb != null && mb.GetType().Name == "TextMeshProUGUI")
                    {
                        var so = new SerializedObject(mb);
                        var p = so.FindProperty("text");
                        if (p != null) title += " " + p.stringValue.ToLowerInvariant();
                    }
                }
                Object setting = null;
                bool hide = false;
                var key = (t.name + " " + title).ToLowerInvariant();
                if (key.Contains("joystick")) setting = joystick;
                else if (key.Contains("throttle")) setting = throttle;
                else if (key.Contains("power")) setting = power;
                else if (key.Contains("dof") || key.Contains("six")) hide = true;
                else { Debug.LogWarning("PortFixes2: unmatched settings section: " + title + " | seg=" + seg.name + " parent=" + (seg.transform.parent ? seg.transform.parent.name : "null") + " t=" + t.name + " tparent=" + (t.parent ? t.parent.name : "null") + " types=" + string.Join(",", System.Array.ConvertAll(t.GetComponentsInChildren<MonoBehaviour>(true), x => x ? x.GetType().Name : "null"))); continue; }

                if (hide)
                {
                    t.gameObject.SetActive(false);
                    Debug.Log("PortFixes2: hid 6DOF section " + t.name);
                    continue;
                }
                var existing = seg.GetComponent<EditPanelSettingToggle>();
                var adapter = existing != null ? existing : seg.gameObject.AddComponent<EditPanelSettingToggle>();
                adapter.GetType().GetField("stateToggle").SetValue(adapter, seg);
                adapter.setting = (BoolGameSetting)setting;
                // off/on buttons resolve at runtime from child Segment components
                Debug.Log($"PortFixes2: wired settings adapter {setting.name} on section '{t.name}'");
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PortFixes2: polish done");
    }

    public static void FixPosition()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/EVRC.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "EditPanel" && t.parent != null && t.parent.name == "UniversalUI")
                {
                    // Fork's UniversalUI origin is at floor level (MetaPanel sits at
                    // y=1.0); the original hologram offset assumed head-level origin.
                    t.localPosition = new Vector3(0, 0.75f, 0.65f);
                    Debug.Log("PortFixes2: panel repositioned to " + t.localPosition);
                }
            }
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Debug.Log("PortFixes2: position saved");
    }

    public static void Diagnose()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/EVRC.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        GameObject panel = null;
        GameObject meta = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "EditPanel" && t.parent != null && t.parent.name == "UniversalUI") panel = t.gameObject;
                if (t.name == "MetaPanel") meta = t.gameObject;
            }
        }
        if (panel == null) { Debug.LogError("DIAG: panel instance not found"); return; }
        Debug.Log($"DIAG panel world pos={panel.transform.position} scale={panel.transform.lossyScale} rot={panel.transform.eulerAngles}");
        if (meta != null) Debug.Log($"DIAG meta world pos={meta.transform.position}");
        var canvas = panel.GetComponentInChildren<Canvas>(true);
        var cam = panel.GetComponentInChildren<Camera>(true);
        var holo = panel.GetComponentInChildren<EVRC.Core.Overlay.HolographicImage>(true);
        Debug.Log($"DIAG canvas world pos={canvas.transform.position} scale={canvas.transform.lossyScale} sizeDelta={canvas.GetComponent<RectTransform>().sizeDelta}");
        Debug.Log($"DIAG cam world pos={cam.transform.position} fwd={cam.transform.forward} ortho={cam.orthographicSize} near={cam.nearClipPlane} far={cam.farClipPlane} mask={cam.cullingMask} enabled={cam.enabled} rt={cam.targetTexture}");
        Debug.Log($"DIAG holo pos={holo.transform.position} size={holo.size} rot={holo.transform.eulerAngles}");
        cam.Render();
        var rt = cam.targetTexture;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes("C:/Users/roblo/AppData/Local/Temp/opencode/editpanel-capture.png", tex.EncodeToPNG());
        Debug.Log("DIAG: capture PNG written");
    }
}
