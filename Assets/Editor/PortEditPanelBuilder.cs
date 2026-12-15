using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using EVRC.Core;
using EVRC.Core.Overlay;
using EVRC.Core.Actions;

/// <summary>
/// Builds the EditPanel holographic shell (fork ButtonPanel pattern) around the
/// ported original UGUI EditPanel prefab, then wires it into the EVRC scene.
/// Run: Unity.exe -batchmode -nographics -projectPath <proj> -executeMethod PortEditPanelBuilder.BuildAll -quit
/// </summary>
public static class PortEditPanelBuilder
{
    const string ShellPath = "Assets/Overlay/Prefabs/EditPanel/EditPanelHologram.prefab";
    const string RtPath = "Assets/Textures/Render/EditPanelInterface.renderTexture";
    const string ScenePath = "Assets/Scenes/EVRC.unity";

    static T Load<T>(string guid) where T : Object
    {
        var path = AssetDatabase.GUIDToAssetPath(guid);
        var obj = AssetDatabase.LoadAssetAtPath<T>(path);
        if (obj == null) Debug.LogError($"PortEditPanelBuilder: could not load {typeof(T).Name} guid {guid} ({path})");
        return obj;
    }

    /// <summary>
    /// The ported original prefabs carry components whose scripts no longer
    /// exist (legacy settings stack). Unity refuses to save prefabs containing
    /// missing scripts, so drop those m_Component entries from the instance.
    /// </summary>
    static void RemoveMissingScripts(GameObject root)
    {
        int removed = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var so = new SerializedObject(t.gameObject);
            var comps = so.FindProperty("m_Component");
            if (comps == null) continue;
            for (int i = comps.arraySize - 1; i >= 0; i--)
            {
                var compProp = comps.GetArrayElementAtIndex(i).FindPropertyRelative("component");
                if (compProp != null && compProp.objectReferenceValue == null)
                {
                    comps.DeleteArrayElementAtIndex(i);
                    removed++;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Debug.Log($"PortEditPanelBuilder: removed {removed} missing-script component entries");
    }

    public static void BuildAll()
    {
        var editLockState = Load<OverlayEditLockState>("4ee608606afd3c847a9446b3f46de540");
        var editLockEvent = Load<BoolEvent>("c3a93ca9e5e94bb4c9efd3e400fd976b");
        var menuModeEvent = Load<BoolEvent>("f82fe1d89aa552d4db8d236aaf4b565f");
        var hudColor = Load<HudColor>("9cdab6a8c4197cf47bc32b708128459d");
        var editPanelPrefab = Load<GameObject>("a46a5085ded4f4c4f9389aea18a6d36e");
        var backface = Load<Texture>("8a24bff7d43462c47962f54c61f47f47");

        // --- RenderTexture ---
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(RtPath);
        if (rt == null)
        {
            rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 8;
            rt.graphicsFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.B8G8R8A8_UNorm;
            rt.name = "EditPanelInterface";
            AssetDatabase.CreateAsset(rt, RtPath);
        }

        // --- Shell root ---
        var root = new GameObject("EditPanelHologram");
        root.layer = 10;

        var movable = root.AddComponent<Movable>(); // auto-adds BoolEventListener
        movable.objectType = Movable.ObjectType.Panel;
        movable.rotatable = true;
        movable.targetTransform = root.transform;
        movable.editLockState = editLockState;
        var lockListener = root.GetComponent<BoolEventListener>();
        lockListener.Source = editLockEvent;
        if (lockListener.Response == null) lockListener.Response = new UnityEngine.Events.UnityEvent<bool>();
        UnityEventTools.AddPersistentListener(lockListener.Response, movable.OnEditLockedStateChanged);

        root.AddComponent<OnDemandRenderer>();
        var forwarder = root.AddComponent<HolographicImageRenderableForwarder>();
        var renderFps = root.AddComponent<RenderFps>();
        renderFps.fps = 10;
        var anchor = root.AddComponent<StaticLocationAnchor>();
        anchor.movable = movable;
        anchor.key = "editPanel";

        var box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(0.5f, 0.5f, 0.05f);
        box.isTrigger = false;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var source = root.AddComponent<InteractiveUIPanelInteractionSource>();
        source.size = new Vector2(0.5f, 0.5f);

        // --- Capture camera ---
        var camGO = new GameObject("EditPanelCaptureCamera");
        camGO.transform.SetParent(root.transform, false);
        camGO.layer = 10;
        camGO.transform.localPosition = new Vector3(0, 0, -0.01f);
        var cam = camGO.AddComponent<Camera>();
        cam.enabled = false;
        cam.orthographic = true;
        cam.orthographicSize = 0.25f;
        cam.nearClipPlane = 0f;
        cam.farClipPlane = 0.02f;
        cam.cullingMask = 1 << 10;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.targetTexture = rt;

        // --- Canvas ---
        var canvasGO = new GameObject("EditPanelCanvas");
        canvasGO.transform.SetParent(root.transform, false);
        canvasGO.layer = 10;
        var canvasRect = canvasGO.AddComponent<RectTransform>();
        // Original UGUI tree was authored for a 200x200 px canvas; keep that
        // design size and convert to meters via scale (RT stays 1024 for resolution).
        canvasRect.localScale = Vector3.one * (0.5f / 200f);
        canvasRect.sizeDelta = new Vector2(200, 200);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();
        var destination = canvasGO.AddComponent<InteractiveUIPanelInteractionDestination>();
        destination.ui = canvas;
        destination.layerMask = ~0;
        source.destination = destination;

        var pageSelection = canvasGO.AddComponent<EditPanelPageSelection>();
        var menuListener = canvasGO.AddComponent<BoolEventListener>();
        menuListener.Source = menuModeEvent;
        if (menuListener.Response == null) menuListener.Response = new UnityEngine.Events.UnityEvent<bool>();
        UnityEventTools.AddPersistentListener(menuListener.Response, pageSelection.OnMenuModeStateChanged);

        // --- Ported EditPanel UGUI tree ---
        var panel = (GameObject)PrefabUtility.InstantiatePrefab(editPanelPrefab, canvasGO.transform);
        panel.name = "EditPanel";
        RemoveMissingScripts(panel);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        panelRect.localScale = Vector3.one;

        // --- Overlay child ---
        var overlayGO = new GameObject("EditPanelOverlay");
        overlayGO.transform.SetParent(root.transform, false);
        overlayGO.layer = 5;
        var holoImage = overlayGO.AddComponent<HolographicImage>();
        holoImage.id = "EditPanel";
        holoImage.size = 0.5f;
        holoImage.renderMode = HolographicImage.RenderMode.OnDemand;
        holoImage.renderCamera = cam;
        holoImage.SetTexture(rt);
        holoImage.backface = backface;
        var holoColor = overlayGO.AddComponent<HolographicColor>();
        holoColor.hudColor = hudColor;
        forwarder.holoImage = holoImage;

        // --- SpawnPanel + SpawnZone ---
        var spawnPanel = new GameObject("SpawnPanel");
        spawnPanel.transform.SetParent(root.transform, false);
        spawnPanel.transform.localPosition = new Vector3(0, -0.285f, -0.015f);
        spawnPanel.transform.localRotation = Quaternion.Euler(30, 0, 0);
        var spawnZone = spawnPanel.AddComponent<SpawnZone>();
        var cells = new SpawnZoneCell[8];
        for (int i = 0; i < 8; i++)
        {
            var cell = new GameObject("Cell" + (i == 0 ? "" : " (" + i + ")"));
            cell.transform.SetParent(spawnPanel.transform, false);
            cell.transform.localPosition = new Vector3(i * 0.055f, 0, 0);
            var cellBox = cell.AddComponent<BoxCollider>();
            cellBox.size = new Vector3(0.05f, 0.05f, 0.01f);
            cellBox.isTrigger = true;
            cells[i] = cell.AddComponent<SpawnZoneCell>();
        }
        spawnZone.spawnCells = cells;

        // --- Wire generators / tabs / settings inside the panel instance ---
        var generator = panel.GetComponentInChildren<ButtonListGenerator>(true);
        if (generator != null) generator.spawnZone = spawnZone;
        else Debug.LogWarning("PortEditPanelBuilder: ButtonListGenerator not found in EditPanel prefab");

        foreach (var tab in panel.GetComponentsInChildren<TextToggle>(true))
        {
            // Read the TMP label without a compile-time TMPro reference (editor
            // assembly doesn't reference the package): find it by type name.
            var text = "";
            foreach (var mb in tab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null && mb.GetType().Name == "TextMeshProUGUI")
                {
                    var so = new SerializedObject(mb);
                    var p = so.FindProperty("text");
                    if (p != null) text = p.stringValue.ToLowerInvariant();
                    break;
                }
            }
            if (text.Contains("controls")) pageSelection.menuOffPreferentialTab = tab;
            else if (text.Contains("map")) pageSelection.menuOnPreferentialTab = tab;
        }

        var joystickSetting = Load<BoolGameSetting>("3b2b710e34f95b043851a4fa3b05c3b6");
        var throttleSetting = Load<BoolGameSetting>("c1064cd1bb531ad4089c365098e0a3f2");
        var powerSetting = Load<BoolGameSetting>("6e8e463f37fe7044488aa8f4fd24e1e4");
        foreach (var mb in panel.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || mb.GetType().Name != "SegmentedControl") continue;
            BoolGameSetting setting = null;
            for (var t = mb.transform; t != null && t != panel.transform; t = t.parent)
            {
                var n = t.name.ToLowerInvariant();
                if (n.Contains("joystick")) { setting = joystickSetting; break; }
                if (n.Contains("throttle")) { setting = throttleSetting; break; }
                if (n.Contains("power")) { setting = powerSetting; break; }
            }
            var segSo = new SerializedObject(mb);
            var segs = segSo.FindProperty("segments");
            if (setting == null || segs == null || segs.arraySize < 2) continue;
            var adapter = mb.gameObject.AddComponent<EditPanelSettingToggle>();
            var aso = new SerializedObject(adapter);
            aso.FindProperty("stateToggle").objectReferenceValue = mb;
            aso.FindProperty("offButton").objectReferenceValue = segs.GetArrayElementAtIndex(0).objectReferenceValue;
            aso.FindProperty("onButton").objectReferenceValue = segs.GetArrayElementAtIndex(1).objectReferenceValue;
            aso.FindProperty("setting").objectReferenceValue = setting;
            aso.ApplyModifiedPropertiesWithoutUndo();
        }

        // --- Save shell prefab ---
        var saved = PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        if (saved == null) { Debug.LogError("PortEditPanelBuilder: SaveAsPrefabAsset failed"); return; }
        Debug.Log("PortEditPanelBuilder: shell prefab saved to " + ShellPath);

        // --- Scene wiring ---
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject universalUi = null;
        GameObject eventSystem = null;
        foreach (var rootGo in scene.GetRootGameObjects())
        {
            foreach (var t in rootGo.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "UniversalUI") universalUi = t.gameObject;
                if (t.name == "EventSystem") eventSystem = t.gameObject;
            }
        }
        if (universalUi == null) { Debug.LogError("PortEditPanelBuilder: UniversalUI not found"); return; }

        // Idempotency: remove previous port instances/helpers before re-adding
        var old = new System.Collections.Generic.List<GameObject>();
        foreach (Transform t in universalUi.transform)
            if (t.name == "EditPanel") old.Add(t.gameObject);
        foreach (var go in old) Object.DestroyImmediate(go);
        foreach (var v in universalUi.GetComponents<EditStateVisibilityHelper>())
            Object.DestroyImmediate(v);

        var shellAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        if (shellAsset == null)
        {
            AssetDatabase.Refresh();
            shellAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
        }
        if (shellAsset == null) { Debug.LogError("PortEditPanelBuilder: shell asset missing at " + ShellPath); return; }
        var instance = PrefabUtility.InstantiatePrefab(shellAsset, universalUi.transform) as GameObject;
        if (instance == null) { Debug.LogError("PortEditPanelBuilder: InstantiatePrefab returned null"); return; }
        instance.name = "EditPanel";
        // Fork's UniversalUI origin is floor-level (MetaPanel at y=1.0).
        instance.transform.localPosition = new Vector3(0, 0.75f, 0.65f);
        instance.transform.localRotation = Quaternion.identity;

        var visibility = universalUi.AddComponent<EditStateVisibilityHelper>();
        visibility.editLockState = editLockState;
        visibility.target = instance;
        visibility.visibleWhenEditLocked = false;

        if (eventSystem != null)
        {
            eventSystem.SetActive(true);
            var module = eventSystem.GetComponent<StandaloneInputModule>();
            if (module != null) module.enabled = true;
            Debug.Log("PortEditPanelBuilder: EventSystem enabled");
        }
        else Debug.LogWarning("PortEditPanelBuilder: EventSystem not found");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("PortEditPanelBuilder: scene wired and saved.");
    }
}
