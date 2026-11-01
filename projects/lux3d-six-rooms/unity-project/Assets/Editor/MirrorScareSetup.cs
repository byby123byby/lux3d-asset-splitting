using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MirrorScareSetup
{
    [MenuItem("LUX/Mirror scare/Install temporary mirror in both scenes")]
    public static void Install()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string name in new[] { "MainBuilding", "SurvivorWalkTest" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var existing = UnityEngine.Object.FindFirstObjectByType<MirrorScare>();
            if (existing) { Debug.Log("MIRROR_ALREADY_INSTALLED " + name); continue; }
            var frame = GameObject.Find("302_MirrorFrame");
            var glass = GameObject.Find("302_BrokenMirror");
            if (!frame || !glass) throw new Exception("Existing repository mirror objects missing in " + name);
            var source = frame.GetComponentsInChildren<Renderer>().Concat(glass.GetComponentsInChildren<Renderer>()).ToArray();
            var bounds = source[0].bounds;
            foreach (var r in source) bounds.Encapsulate(r.bounds);
            var root = new GameObject("202 Temporary mirror event - borrowed 302 art");
            root.transform.position = bounds.center;
            foreach (var original in new[] { frame, glass })
            {
                var clone = UnityEngine.Object.Instantiate(original, root.transform, true);
                clone.name = "Temporary202_" + original.name;
                foreach (var collider in clone.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
            }
            float factor = .76f / bounds.size.y;
            root.transform.localScale = Vector3.one * factor;
            root.transform.position = new Vector3(-2.46f, 4.40f, -2.87f);
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(bounds.size.x, bounds.size.y, Mathf.Max(bounds.size.z, .06f));
            var controller = root.AddComponent<MirrorScare>();
            controller.viewCamera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            controller.mirror = root.transform;
            controller.mirrorCollider = box;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("MIRROR_INSTALLED " + name + " visualSize=" + bounds.size * factor + " target=" + root.transform.position);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");
        Debug.Log("MIRROR_SETUP_COMPLETE");
    }

    public static void InstallAndAudit()
    {
        Install();
        BeginAudit();
    }

    public static void BeginAudit()
    {
        string scene = Environment.GetCommandLineArgs().Contains("-mirrorWalkScene") ? "SurvivorWalkTest" : "MainBuilding";
        EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
        var gv = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        EditorWindow.GetWindow(gv).Focus();
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("LUX/Mirror scare/Open room 202 preview")]
    public static void OpenPreview()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");
        var preview = UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
        preview.SetView(3);
        EditorSceneManager.MarkSceneDirty(preview.gameObject.scene);
        Selection.activeObject = UnityEngine.Object.FindFirstObjectByType<MirrorScare>();
    }
}
