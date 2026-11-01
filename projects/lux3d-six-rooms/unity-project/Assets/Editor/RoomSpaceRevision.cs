using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RoomSpaceRevision
{
 [Serializable] public class WallStyle {public int id;public string reference,baseTexture;public float[] tileMeters;public string[] notes;}
 [Serializable] public class Change {public int room;public string target,kind,before,after;public float depthBefore,depthAfter;}
 [Serializable] public class Validation {public Change[] changes;public int wallpaperRooms;public string[] missing;}
 static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
 static string Output=>Path.Combine(Root,"outputs/room-revision-v2");
 static readonly int[] Rooms={101,102,201,202,301,302};
 static readonly float[] Floors={1.1f,.65f,3.75f,3.08f,6.94f,6};
 [MenuItem("LUX/Revise Room Space and Walls")]
 public static void Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play before revision");
  Directory.CreateDirectory(Output);
  string scene="Assets/Scenes/MainBuilding.unity";
  if(!File.Exists(Path.Combine(Output,"MainBuilding-before-v2.unity")))File.Copy(scene,Path.Combine(Output,"MainBuilding-before-v2.unity"));
  EditorSceneManager.OpenScene(scene);
  var c=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
  if(!c || !c.meshRoot)throw new Exception("Scene missing mesh root");
  c.SetMode(0);
  Directory.CreateDirectory("Assets/RoomRevisions/Meshes");Directory.CreateDirectory("Assets/RoomRevisions/Materials");Directory.CreateDirectory("Assets/RoomRevisions/Textures");AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var changes=new List<Change>();var missing=new List<string>();int walls=0;
  for(int i=0;i<Rooms.Length;i++)
  {
   int id=Rooms[i];float floor=Floors[i];
   string config=Path.Combine(Root,"outputs/room-"+id+"/revision-v2/wall-style.json");
   if(!File.Exists(config)){missing.Add("Room "+id+" wall style");continue;}
   var style=JsonUtility.FromJson<WallStyle>(File.ReadAllText(config));
   if(style.id!=id || !File.Exists(style.baseTexture))throw new Exception("Invalid wall style "+id);
   var wall=WallMaterial(style);
   var trim=Solid("Room"+id+"_ThinFrame",id==301?new Color(.30f,.22f,.145f):new Color(.25f,.31f,.28f));
   var ceiling=Solid("Room"+id+"_Ceiling",id==101?new Color(.62f,.55f,.40f):new Color(.36f,.43f,.39f));
   foreach(var filter in c.meshRoot.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name.StartsWith(id+"_") && !m.transform.parent.name.Contains("repository assembly")))
   {
    if(filter.name.EndsWith("Empty_Shell") || filter.name.EndsWith("Sloped_Ceiling_Lining"))
    {
     var mesh=Original(filter);PaintShell(c,filter,mesh,wall,ceiling,style,floor);walls+=filter.name.EndsWith("Empty_Shell")?1:0;
     changes.Add(new Change{room=id,target=filter.name,kind="world metre wall UV; reference brush texture",before="shared plain plaster",after=style.baseTexture});
    }
    else if(filter.name.EndsWith("Side_Door_Jamb") || filter.name.EndsWith("Deep_Window_Reveal"))
    {
     var mesh=Original(filter);bool door=filter.name.EndsWith("Side_Door_Jamb");
     var before=new Bounds(filter.transform.TransformPoint(mesh.vertices[0]),Vector3.zero);
     foreach(var vertex in mesh.vertices)before.Encapsulate(filter.transform.TransformPoint(vertex));
     ThinFrame(c,filter,mesh,door,floor);filter.GetComponent<Renderer>().sharedMaterial=trim;
     var after=filter.GetComponent<Renderer>().bounds;
     changes.Add(new Change{room=id,target=filter.name,kind=door?"thin doorway; preserve opening":"shallow window reveal; preserve opening",before=before.ToString(),after=after.ToString(),depthBefore=door?before.size.x:before.size.z,depthAfter=door?after.size.x:after.size.z});
    }
   }
  }
  if(missing.Count>0)throw new Exception("Missing inputs: "+string.Join(", ",missing));
  EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveOpenScenes();
  for(int i=0;i<Rooms.Length;i++){c.SetView(i);Capture(c.viewCamera,"room-"+Rooms[i]);}
  c.SetView(-1);Capture(c.viewCamera,"building-all-rooms");
  EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveOpenScenes();
  File.WriteAllText(Path.Combine(Output,"unity-revision-validation.json"),JsonUtility.ToJson(new Validation{changes=changes.ToArray(),wallpaperRooms=walls,missing=missing.ToArray()},true));
  Debug.Log("ROOM_SPACE_WALL_REVISION_COMPLETE rooms="+walls+" changes="+changes.Count);
 }
 static Material Solid(string name,Color color)
 {
  string p="Assets/RoomRevisions/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
  if(!m){m=new Material(Shader.Find("Standard")){name=name};AssetDatabase.CreateAsset(m,p);}
  m.color=color;m.SetFloat("_Glossiness",.08f);m.SetFloat("_Metallic",0);EditorUtility.SetDirty(m);return m;
 }
 static Material WallMaterial(WallStyle style)
 {
  string path="Assets/RoomRevisions/Textures/Room"+style.id+"-wall.png";File.Copy(style.baseTexture,path,true);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
  var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.sRGBTexture=true;ti.textureType=TextureImporterType.Default;ti.maxTextureSize=2048;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.wrapModeU=TextureWrapMode.Repeat;ti.wrapModeV=TextureWrapMode.Clamp;ti.anisoLevel=8;ti.SaveAndReimport();
  var m=Solid("Room"+style.id+"_ReferenceWall",Color.white);m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);m.SetFloat("_Glossiness",.05f);return m;
 }
 static Mesh Original(MeshFilter f)
 {
  var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Building/MainBuilding.fbx").GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(x=>x.name==f.name);
  if(!source)throw new Exception("Original shell mesh absent: "+f.name);
  return source.sharedMesh;
 }
 static Vector3 ToBlender(BuildingPreview c,Vector3 v)=>new Vector3(v.x/c.axisX,-v.z,v.y);
 static Vector3 FromBlender(BuildingPreview c,Vector3 v)=>c.Map(new Vector3(v.x,v.z,-v.y));
 static Mesh Store(MeshFilter f,Mesh mesh)
 {
  string p="Assets/RoomRevisions/Meshes/"+f.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);
  if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(mesh);}else AssetDatabase.CreateAsset(mesh,p);
  f.sharedMesh=mesh;return mesh;
 }
 static void PaintShell(BuildingPreview c,MeshFilter filter,Mesh source,Material wall,Material ceiling,WallStyle style,float floor)
 {
  var v=source.vertices;var ns=source.normals;var ts=source.triangles;
  var worldZ=v.Select(p=>ToBlender(c,filter.transform.TransformPoint(p)).z).ToArray();
  float bottom=worldZ.Min(),height=Mathf.Max(.01f,worldZ.Max()-bottom);
  Debug.Log("ROOM_WALL_UV "+filter.name+" bottom="+bottom+" height="+height+" V=0.001..0.999");
  var verts=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var w=new List<int>();var roof=new List<int>();
  for(int i=0;i<ts.Length;i+=3)
  {
   Vector3 p0=filter.transform.TransformPoint(v[ts[i]]),p1=filter.transform.TransformPoint(v[ts[i+1]]),p2=filter.transform.TransformPoint(v[ts[i+2]]);
   var n=Vector3.Cross(p1-p0,p2-p0).normalized;bool isWall=Mathf.Abs(n.y)<.5f;
   for(int k=0;k<3;k++)
   {
    int index=ts[i+k];Vector3 p=ToBlender(c,filter.transform.TransformPoint(v[index]));int next=verts.Count;verts.Add(v[index]);normals.Add(ns.Length==v.Length?ns[index]:filter.transform.InverseTransformDirection(n));
    float u=Mathf.Abs(n.x)>Mathf.Abs(n.z)?p.y:p.x;uv.Add(new Vector2(u/style.tileMeters[0],.001f+.998f*(p.z-bottom)/height));
    (isWall?w:roof).Add(next);
   }
  }
  var mesh=new Mesh{name=filter.name+"_reference_wall_uv"};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.subMeshCount=2;mesh.SetTriangles(w,0);mesh.SetTriangles(roof,1);mesh.RecalculateBounds();Store(filter,mesh);filter.GetComponent<Renderer>().sharedMaterials=new[]{wall,ceiling};
 }
 static void ThinFrame(BuildingPreview c,MeshFilter filter,Mesh source,bool door,float floor)
 {
  var mesh=UnityEngine.Object.Instantiate(source);mesh.name=filter.name+"_thin";var verts=mesh.vertices;
  var b=verts.Select(v=>ToBlender(c,filter.transform.TransformPoint(v))).ToArray();
  float xmin=b.Min(p=>p.x),xmax=b.Max(p=>p.x),ymin=b.Min(p=>p.y),ymax=b.Max(p=>p.y),zmin=b.Min(p=>p.z),zmax=b.Max(p=>p.z);
  // Reconstruct the four box members with narrow profiles while preserving their clear aperture.
  int widthAxis=door?1:0,depthAxis=door?0:1;
  float wmin=door?ymin:xmin,wmax=door?ymax:xmax,wc=(wmin+wmax)/2;
  float depthCentre=door?(xmin+xmax)/2:(ymin+ymax)/2;
  float oldDepth=door?xmax-xmin:ymax-ymin;
  float depth=door?.10f:.18f;
  // Existing side jamb posts are 13cm, window posts17cm; inner opening must grow, never shrink.
  float oldPost=door?.13f:.085f,newPost=.055f;
  float openingMin=wmin+oldPost,openingMax=wmax-oldPost;
  float oldHead=door?.12f:.085f;
  float openingTop=zmax-oldHead,openingBottom=door?floor:zmin+.085f;
  for(int i=0;i<b.Length;i++)
  {
   var p=b[i];float horizontal=p[widthAxis];
   // Side box corner coordinates are far from centre, head/sill share these extremes.
   float leftInner=openingMin,rightInner=openingMax;
   if(horizontal<=leftInner+.001f)horizontal=leftInner-(leftInner-horizontal)/oldPost*newPost;
   else if(horizontal>=rightInner-.001f)horizontal=rightInner+(horizontal-rightInner)/oldPost*newPost;
   p[widthAxis]=horizontal;
   p[depthAxis]=depthCentre+(p[depthAxis]-depthCentre)/oldDepth*depth;
   if(p.z>openingTop)p.z=openingTop+(p.z-openingTop)/oldHead*newPost;
   if(door && p.z<floor+.003f)p.z=floor+.003f;
   else if(!door && p.z<openingBottom)p.z=openingBottom-(openingBottom-p.z)/.085f*newPost;
   verts[i]=filter.transform.InverseTransformPoint(FromBlender(c,p));
  }
  mesh.vertices=verts;mesh.RecalculateNormals();mesh.RecalculateBounds();Store(filter,mesh);
  var collider=filter.GetComponent<MeshCollider>();if(collider)collider.sharedMesh=mesh;
 }
 static void Capture(Camera camera,string name)
 {
  var rt=RenderTexture.GetTemporary(1800,1200,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);camera.targetTexture=rt;camera.Render();camera.Render();RenderTexture.active=rt;
  var im=new Texture2D(1800,1200,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,1800,1200),0,0);im.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),im.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(im);
 }
}
