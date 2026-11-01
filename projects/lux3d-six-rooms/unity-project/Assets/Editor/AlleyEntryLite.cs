using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

public static class AlleyEntryLite {
 const string Work="/Users/xujinhan/Documents/Codex/2026-11-01/1-2/work/game-entry";
 const string Out="/Users/xujinhan/Documents/Codex/2026-11-01/1-2/outputs/game-entry";
 const string Lite="Assets/GameEntry/Lite";
 static Dictionary<Texture,Texture> textures=new Dictionary<Texture,Texture>();
 public static void Build(){
  EditorSceneManager.OpenScene("Assets/Scenes/AlleyGameEntry.unity");
  var g=UnityEngine.Object.FindFirstObjectByType<AlleyGameEntry>();
  var p=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();var mesh=p.meshRoot;
  var before=Stats();
  foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects()) {
   if(root.name.StartsWith("LUX-")||root.name.Contains("Preview ground")||root.name.Contains("Reference environment"))UnityEngine.Object.DestroyImmediate(root);
  }
  foreach(var t in mesh.GetComponentsInChildren<Transform>(true).ToArray()) {
   if(!t)continue;string n=t.name;
   if((n.StartsWith("Room ")&&!n.StartsWith("Room 301 "))||n.StartsWith("Workshop 101"))UnityEngine.Object.DestroyImmediate(t.gameObject);
  }
  var area=new Bounds(new Vector3(1.6f,8.3f,-.35f),new Vector3(6f,3.3f,4.4f));
  foreach(var r in mesh.GetComponentsInChildren<Renderer>(true).ToArray()) {
   if(!r.enabled||!r.gameObject.activeInHierarchy||!area.Intersects(r.bounds))UnityEngine.Object.DestroyImmediate(r.gameObject);
  }
  foreach(var b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
   if(b is AlleyGameEntry)continue;
   // Scene-specific preview scripts retain the full Gaussian and other room assets.
   UnityEngine.Object.DestroyImmediate(b);
  }
  g.playerCamera.farClipPlane=25;
  foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){
   if(l.type==LightType.Directional)l.shadows=l.name.Contains("fill")?LightShadows.None:LightShadows.Hard;
   else if(Vector3.Distance(l.transform.position,new Vector3(1.5f,8f,-.5f))>5)UnityEngine.Object.DestroyImmediate(l.gameObject);
   else l.shadows=LightShadows.None;
  }
  Directory.CreateDirectory(Lite);AssetDatabase.Refresh();textures.Clear();
  var materials=new Dictionary<Material,Material>();
  foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
   var mats=r.sharedMaterials;
   for(int i=0;i<mats.Length;i++){
    var src=mats[i];if(!src)continue;
    if(!materials.TryGetValue(src,out var dst)){
     dst=new Material(src);AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src,out string guid,out long localId);
     string path=Lite+"/material-"+(guid.Length>0?guid+"-"+localId:src.GetInstanceID().ToString())+".mat";
     if(AssetDatabase.LoadAssetAtPath<Material>(path))AssetDatabase.DeleteAsset(path);
     foreach(var prop in dst.GetTexturePropertyNames()){
      var tex=dst.GetTexture(prop);if(!tex)continue;
      // Retain native normal encoding; GPU normal maps cannot be copied as color.
      if(prop.ToLowerInvariant().Contains("bump")||prop.ToLowerInvariant().Contains("normal"))continue;
      dst.SetTexture(prop,SmallTexture(tex));
     }
     AssetDatabase.CreateAsset(dst,path);materials.Add(src,dst);
    }
    mats[i]=dst;
   }
   r.sharedMaterials=mats;
  }
  g.gameObject.AddComponent<AlleyPerformanceReport>();
  EditorSceneManager.SaveScene(g.gameObject.scene,"Assets/Scenes/AlleyGameEntryLite.unity");AssetDatabase.SaveAssets();
  File.WriteAllText(Work+"/lite-scene-stats.txt","Before: "+before+"\nAfter: "+Stats()+"\nMaterials: "+materials.Count+"; downsampled textures: "+textures.Count+"\n");
  string oldName=PlayerSettings.productName;var oldId=PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone);bool oldRetina=PlayerSettings.macRetinaSupport;
  try{
   PlayerSettings.productName="ALLEY - 01 Lite";PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.ALLEY.EntryLite");
   PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
   PlayerSettings.macRetinaSupport=false;PlayerSettings.SplashScreen.show=false;
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/AlleyGameEntryLite.unity"},locationPathName=Out+"/ALLEY-Lite.app",target=BuildTarget.StandaloneOSX,options=BuildOptions.CompressWithLz4});
   File.WriteAllText(Work+"/lite-build.txt",report.summary.result+" bytes="+report.summary.totalSize+" errors="+report.summary.totalErrors);
  }finally{PlayerSettings.productName=oldName;PlayerSettings.macRetinaSupport=oldRetina;PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,oldId);}
 }
 static string Stats(){var rs=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None);long vertices=0;foreach(var r in rs){var m=r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;if(m)vertices+=m.vertexCount;}return $"renderers={rs.Length}, vertices={vertices}";}
 static Texture SmallTexture(Texture src){
  if(textures.TryGetValue(src,out var known))return known;
  var sourcePath=AssetDatabase.GetAssetPath(src);var importer=AssetImporter.GetAtPath(sourcePath) as TextureImporter;
  bool srgb=importer==null||importer.sRGBTexture;
  float scale=Mathf.Min(1,1024f/Mathf.Max(src.width,src.height));int w=Mathf.Max(1,Mathf.RoundToInt(src.width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(src.height*scale));
  var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,srgb?RenderTextureReadWrite.sRGB:RenderTextureReadWrite.Linear);
  var old=RenderTexture.active;Graphics.Blit(src,rt);RenderTexture.active=rt;
  var copy=new Texture2D(w,h,TextureFormat.RGBA32,false,!srgb);copy.ReadPixels(new Rect(0,0,w,h),0,0);copy.Apply();
  var guid=AssetDatabase.AssetPathToGUID(sourcePath);string path=Lite+"/texture-"+(guid.Length>0?guid:src.GetInstanceID().ToString())+".png";
  File.WriteAllBytes(path,copy.EncodeToPNG());RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(copy);
  AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.maxTextureSize=1024;ti.sRGBTexture=srgb;ti.mipmapEnabled=true;ti.textureCompression=TextureImporterCompression.Compressed;ti.isReadable=false;ti.SaveAndReimport();
  var result=AssetDatabase.LoadAssetAtPath<Texture2D>(path);textures[src]=result;return result;
 }
}
