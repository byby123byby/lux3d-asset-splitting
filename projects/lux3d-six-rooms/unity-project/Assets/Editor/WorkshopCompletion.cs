using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class WorkshopCompletion
{
 static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../main-building-workshop-v2"));
 [MenuItem("LUX/Complete Workshop 101")]
 public static void Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play before placement");
  EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var c=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
  var specs=JsonUtility.FromJson<PreviewSetup.MatList>(File.ReadAllText("Assets/Workshop101Completion/materials.json"));
  foreach(var s in specs.materials)
  {
   string path="Assets/Workshop101Completion/Materials/"+s.name+".mat";
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);bool fresh=!m;
   if(fresh)m=new Material(Shader.Find("Standard")){name=s.name};
   m.color=new Color(s.color[0],s.color[1],s.color[2],s.color[3]);m.SetFloat("_Metallic",s.metallic);m.SetFloat("_Glossiness",1-s.roughness);
   foreach(var p in new[]{(s.@base,"_MainTex",false,false),(s.normal,"_BumpMap",true,true),(s.metal,"_MetallicGlossMap",false,true)})
   {
    if(string.IsNullOrEmpty(p.Item1))continue;
    AssetDatabase.ImportAsset(p.Item1,ImportAssetOptions.ForceSynchronousImport);
    var ti=AssetImporter.GetAtPath(p.Item1) as TextureImporter;
    if(ti==null)throw new Exception("Texture importer missing: "+p.Item1);
    ti.textureType=p.Item3?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=!p.Item4;ti.maxTextureSize=4096;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.anisoLevel=8;ti.SaveAndReimport();
    m.SetTexture(p.Item2,AssetDatabase.LoadAssetAtPath<Texture2D>(p.Item1));
   }
   m.SetFloat("_BumpScale",s.normalScale);m.SetFloat("_GlossMapScale",1);m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICGLOSSMAP");
   if(fresh)AssetDatabase.CreateAsset(m,path);else EditorUtility.SetDirty(m);
  }
  string fbx="Assets/Workshop101Completion/Workshop101Completion.fbx";
  var imp=(ModelImporter)AssetImporter.GetAtPath(fbx);imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;imp.globalScale=1;imp.useFileScale=true;imp.isReadable=true;imp.importCameras=false;imp.importLights=false;imp.SaveAndReimport();
  foreach(string name in new[]{"Workshop 101 - placement v1","Workshop 101 - completion v2"}){var old=c.meshRoot.transform.Find(name);if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);}
  var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));model.name="Workshop 101 - completion v2";model.transform.SetParent(c.meshRoot.transform,false);
  foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Workshop101Completion/Materials/"+m.name+".mat")??m).ToArray();
  Point(model.transform,"Pendant warm light",c.Map(new Vector3(-2.65f,2.54f,-1.55f)),1.3f,4,new Color(1,.73f,.43f));
  Point(model.transform,"Wall warm light",c.Map(new Vector3(-1.1f,2.85f,-2.2f)),.65f,3,new Color(1,.78f,.53f));
  c.SetMode(0);c.SetView(0);c.viewCamera.transform.position=c.Map(new Vector3(-2.30f,2.65f,1.00f));c.target=c.Map(new Vector3(-2.40f,2.10f,-1.70f));c.viewCamera.fieldOfView=86;c.viewCamera.transform.LookAt(c.target);Capture(c,"01-unity-workshop-interior");
  c.viewCamera.transform.position=c.Map(new Vector3(-1.55f,2.55f,.50f));c.target=c.Map(new Vector3(-2.5f,2.05f,-2.5f));c.viewCamera.fieldOfView=85;c.viewCamera.transform.LookAt(c.target);Capture(c,"02-unity-workshop-front");
  c.viewCamera.transform.position=c.Map(new Vector3(-3.05f,2.50f,0f));c.target=c.Map(new Vector3(-1.30f,1.85f,-1.20f));c.viewCamera.fieldOfView=70;c.viewCamera.transform.LookAt(c.target);Capture(c,"04-unity-right-props");
  c.SetView(-1);Capture(c,"03-unity-building-with-workshop");c.SetView(0);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveOpenScenes();
  File.WriteAllText(Path.Combine(Output,"unity-placement-report.json"),JsonUtility.ToJson(new Report{meshObjects=model.GetComponentsInChildren<MeshRenderer>().Length,triangles=model.GetComponentsInChildren<MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3),bedroomPlaced=false},true));
  Selection.activeGameObject=model;Debug.Log("WORKSHOP101_COMPLETION_VERIFIED");
 }
 static void Point(Transform parent,string name,Vector3 pos,float power,float range,Color color){var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.position=pos;var l=o.AddComponent<Light>();l.type=LightType.Point;l.intensity=power;l.range=range;l.color=color;l.shadows=LightShadows.Soft;}
 [Serializable]class Report{public int meshObjects,triangles;public bool bedroomPlaced;}
 static void Capture(BuildingPreview c,string name){Directory.CreateDirectory(Output);var cam=c.viewCamera;var rt=RenderTexture.GetTemporary(1800,1200,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;var im=new Texture2D(1800,1200,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,1800,1200),0,0);im.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),im.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(im);}
}
