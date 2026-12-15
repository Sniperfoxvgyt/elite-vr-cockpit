using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PortDiag
{
    public static void CheckStatusViews()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EVRC.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Name != "StatusView") continue;
                var so = new SerializedObject(mb);
                var gs = so.FindProperty("gameState");
                var ud = so.FindProperty("uiDocument");
                var ln = so.FindProperty("statusUxmlLabelName");
                Debug.Log($"DIAG StatusView on {Path(mb.transform)} | gameState={(gs != null && gs.objectReferenceValue != null ? gs.objectReferenceValue.name : "NULL")} | uiDocument={(ud != null && ud.objectReferenceValue != null ? ud.objectReferenceValue.name : "NULL")} | label={ln?.stringValue}");
            }
        }
        // also check the NewDesktopUI prefab asset itself
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NewDesktopUI.prefab");
        if (prefab != null)
        {
            foreach (var mb in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Name != "StatusView") continue;
                var so = new SerializedObject(mb);
                var gs = so.FindProperty("gameState");
                var ud = so.FindProperty("uiDocument");
                Debug.Log($"DIAG prefab StatusView {mb.gameObject.name} | gameState={(gs != null && gs.objectReferenceValue != null ? gs.objectReferenceValue.name : "NULL")} | uiDocument={(ud != null && ud.objectReferenceValue != null ? ud.objectReferenceValue.name : "NULL")}");
            }
        }
        Debug.Log("DIAG done");
    }

    static string Path(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
