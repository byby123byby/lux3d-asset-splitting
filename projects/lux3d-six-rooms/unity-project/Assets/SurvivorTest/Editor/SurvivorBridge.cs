using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class SurvivorBridge {
 public static string Output="/Users/xujinhan/Documents/Codex/2026-10-31/ai/outputs/Unity实走测试";
 [MenuItem("LUX/Survivor/Open walk-test scene")]
 public static void Open(){EditorSceneManager.OpenScene("Assets/Scenes/SurvivorWalkTest.unity");}
 [MenuItem("LUX/Survivor/Rebuild from current MainBuilding")]
 public static void Rebuild(){Directory.CreateDirectory(Output);SurvivorSetup.Build();}
}
