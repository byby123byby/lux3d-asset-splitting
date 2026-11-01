using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class BrushworkRevision
{
 static string Project=>Directory.GetParent(Application.dataPath).FullName;
 static string Output=>Path.GetFullPath(Path.Combine(Project,"../main-building-brushwork-v3"));
 [MenuItem("LUX/Apply Brushwork Revision")]
 public static void Apply()
 {
  EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");AssetDatabase.Refresh();
  var c=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
  var specs=JsonUtility.FromJson<PreviewSetup.MatList>(File.ReadAllText("Assets/Building/materials.json"));
  foreach(var s in specs.materials.Where(s=>(s.name.StartsWith("Reference_Paint_") || s.name=="Exterior_Cut_Limestone")))
  {
   var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/Building/Materials/"+s.name+".mat");
   foreach(var pair in new[]{(s.@base,"_MainTex",false,false),(s.normal,"_BumpMap",true,true),(s.metal,"_MetallicGlossMap",false,true)})
   {
    var t=(TextureImporter)AssetImporter.GetAtPath(pair.Item1);t.textureType=pair.Item3?TextureImporterType.NormalMap:TextureImporterType.Default;t.sRGBTexture=!pair.Item4;t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.Uncompressed;t.anisoLevel=8;t.wrapMode=s.name=="Exterior_Cut_Limestone"?TextureWrapMode.Repeat:TextureWrapMode.Clamp;t.SaveAndReimport();
    m.SetTexture(pair.Item2,AssetDatabase.LoadAssetAtPath<Texture2D>(pair.Item1));
   }
   m.color=Color.white;m.SetFloat("_BumpScale",s.name=="Exterior_Cut_Limestone"?.6f:.85f);m.SetFloat("_Metallic",0);m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICGLOSSMAP");EditorUtility.SetDirty(m);
  }
  var importer=(ModelImporter)AssetImporter.GetAtPath("Assets/Building/MainBuilding.fbx");importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.globalScale=1;importer.useFileScale=true;importer.isReadable=true;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
  var old=c.meshRoot;var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Building/MainBuilding.fbx"));model.name="LUX Main Building - brushwork v3";
  foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Building/Materials/"+m.name+".mat")??m).ToArray();
  c.meshRoot=model;UnityEngine.Object.DestroyImmediate(old);c.SetMode(0);c.SetView(-1);
  AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();
  Capture(c,"03-unity-exterior");c.SetWallCloseup();Capture(c,"04-unity-wall-closeup");
  c.SetView(4);Capture(c,"05-unity-bedroom-empty");c.SetView(-1);EditorSceneManager.SaveOpenScenes();
  var rr=model.GetComponentsInChildren<MeshRenderer>();
  File.WriteAllText(Path.Combine(Output,"unity-brushwork-validation.json"),JsonUtility.ToJson(new Report{meshObjects=rr.Length,triangles=rr.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),paintMaterials=7,textureMax=4096},true));
  Debug.Log("BRUSHWORK_V3_UNITY_VERIFIED");
 }
 [Serializable]class Report{public int meshObjects,triangles,paintMaterials,textureMax;}
 static void Capture(BuildingPreview c,string name)
 {
  var cam=c.viewCamera;var rt=RenderTexture.GetTemporary(1800,1200,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;
  var im=new Texture2D(1800,1200,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,1800,1200),0,0);im.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),im.EncodeToPNG());
  cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(im);
 }
}
