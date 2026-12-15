using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Repairs two "exists on the maintainer's machine but not in git" defects:
/// 1. TMP Essential Resources (TMP Settings + LiberationSans SDF) were never
///    committed, so any TMP text falling back to the default font asset fails.
/// 2. The vJoy StatusView's gameState override in NewDesktopUI.prefab targets a
///    stale fileID and never applies, leaving gameState null (runtime NRE).
/// </summary>
public static class PortFixes
{
    public static void Apply()
    {
        // --- 1. TMP essential resources ---
        if (AssetDatabase.LoadAssetAtPath<Object>("Assets/TextMesh Pro/Resources/TMP Settings.asset") == null)
        {
            var pkg = "Library/PackageCache/com.unity.textmeshpro@3.0.6/Package Resources/TMP Essential Resources.unitypackage";
            if (System.IO.File.Exists(pkg))
            {
                AssetDatabase.ImportPackage(pkg, false);
                Debug.Log("PortFixes: imported TMP Essential Resources");
            }
            else Debug.LogError("PortFixes: TMP essential resources package not found at " + pkg);
        }
        else Debug.Log("PortFixes: TMP Settings already present");

        // --- 2. vJoy StatusView gameState ---
        var vjoyState = AssetDatabase.LoadAssetAtPath<Object>(
            AssetDatabase.GUIDToAssetPath("6e76b948f29825342b2ade83571d5cb9"));
        var prefabPath = "Assets/Prefabs/NewDesktopUI.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            int fixedCount = 0;
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Name != "StatusView") continue;
                var so = new SerializedObject(mb);
                var gs = so.FindProperty("gameState");
                var ln = so.FindProperty("statusUxmlLabelName");
                if (gs != null && gs.objectReferenceValue == null && ln != null && ln.stringValue == "vJoy-vr-status")
                {
                    gs.objectReferenceValue = vjoyState;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    fixedCount++;
                }
            }
            if (fixedCount > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"PortFixes: wired gameState on {fixedCount} StatusView instance(s)");
            }
            else Debug.Log("PortFixes: no null gameState found on vJoy StatusView");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // --- 2b. Scene-level overrides (authoritative at runtime) ---
        var edState = AssetDatabase.LoadAssetAtPath<Object>(
            AssetDatabase.GUIDToAssetPath("de65acd1f8087ff4cb3c04f687b0f89f"));
        var vrState = AssetDatabase.LoadAssetAtPath<Object>(
            AssetDatabase.GUIDToAssetPath("25d4adda955fdac47a3eb997224de168"));
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EVRC.unity", OpenSceneMode.Single);
        int sceneFixed = 0;
        foreach (var rootGo in scene.GetRootGameObjects())
        {
            foreach (var mb in rootGo.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Name != "StatusView") continue;
                var so = new SerializedObject(mb);
                var gs = so.FindProperty("gameState");
                var ln = so.FindProperty("statusUxmlLabelName");
                if (gs == null || gs.objectReferenceValue != null) continue;
                Object target = ln.stringValue switch
                {
                    "vJoy-vr-status" => vjoyState,
                    "elitedangerous-status" => edState,
                    "openVR-vr-status" => vrState,
                    _ => null,
                };
                if (target == null) continue;
                gs.objectReferenceValue = target;
                so.ApplyModifiedPropertiesWithoutUndo();
                sceneFixed++;
                Debug.Log($"PortFixes: scene override gameState={target.name} on {mb.gameObject.name}");
            }
        }
        if (sceneFixed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PortFixes: done");
    }
}
