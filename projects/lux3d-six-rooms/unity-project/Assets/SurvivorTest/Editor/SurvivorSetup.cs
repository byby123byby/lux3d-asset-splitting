using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class SurvivorSetup {
 public static void ValidateSaved(){
  EditorSceneManager.OpenScene("Assets/Scenes/SurvivorWalkTest.unity");
  var test=UnityEngine.Object.FindFirstObjectByType<SurvivorWalkTest>();
  if(!test||!test.visual||!test.viewCamera||test.clips.Length!=6)throw new Exception("Walk scene references invalid");
  int missing=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
  if(missing!=0)throw new Exception("Missing scripts: "+missing);
  File.WriteAllText(SurvivorBridge.Output+"/scene-validation.txt",$"Saved scene loaded; six clips; no missing scripts.\nController height={test.GetComponent<CharacterController>().height}\nCamera FOV={test.viewCamera.fieldOfView}\n");
  Debug.Log("WALK_SAVED_SCENE_VALIDATED");
 }
 public static void BuildAndRun(){Build();EditorApplication.isPlaying=true;}
 public static void RunWalkTest(){
  EditorSceneManager.OpenScene("Assets/Scenes/SurvivorWalkTest.unity");
  EditorApplication.isPlaying=true;
 }
 public static void Build(){
  EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");
  var p=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();p.SetMode(0);p.enabled=false;
  // MainBuilding is reused while iterating. Remove colliders created by an earlier
  // audit before rebuilding the collision proxy; otherwise old ramps overlap the
  // new route and produce false blocks in Play mode.
  foreach(var c in p.meshRoot.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
  foreach(var go in p.meshRoot.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Walkable stair ")).Select(t=>t.gameObject).ToArray()) UnityEngine.Object.DestroyImmediate(go);
  foreach(var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None))
   if(c.gameObject.name=="Preview ground (not building)") UnityEngine.Object.DestroyImmediate(c);
  // Use a deliberately small collision proxy. The imported visual meshes contain
  // closed shells, stair stringers and rail bolts, so their MeshColliders create
  // invisible walls and vertical traps for a capsule controller. Visual geometry
  // stays untouched; only floors, door thresholds and the seven stair flights
  // participate in movement collision.
  int count=BuildWalkableFloors(p.meshRoot.transform);
  File.WriteAllLines(SurvivorBridge.Output+"/geometry.tsv",p.meshRoot.GetComponentsInChildren<MeshRenderer>().Select(r=>$"{r.gameObject.activeInHierarchy}\t{r.name}\t{r.bounds.center.x:F3},{r.bounds.center.y:F3},{r.bounds.center.z:F3}\t{r.bounds.size.x:F3},{r.bounds.size.y:F3},{r.bounds.size.z:F3}"));
  count+=BuildWalkableStairs(p.meshRoot.transform);

  var hero=new GameObject("LUX Heroine / 1.68 m");hero.layer=2;
  var vis=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SurvivorTest/Heroine.fbx"));vis.name="Approved heroine";vis.transform.SetParent(hero.transform,false);
  foreach(var t in vis.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
  var clips=AssetDatabase.LoadAllAssetsAtPath("Assets/SurvivorTest/Heroine.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview")).ToArray();
  foreach(var anim in vis.GetComponentsInChildren<Animation>())anim.enabled=false;
  var idle=clips.First(c=>c.name.EndsWith("LanternIdle"));idle.SampleAnimation(vis,0);
  // Bake the actual pose: imported skinned renderer bounds include all animation ranges.
  var sr=vis.GetComponentInChildren<SkinnedMeshRenderer>();var m=new Mesh();sr.BakeMesh(m,true);
  var verts=m.vertices.Select(v=>sr.transform.TransformPoint(v)).ToArray();
  var bnd=new Bounds(verts[0],Vector3.zero);foreach(var v in verts)bnd.Encapsulate(v);
  float scale=1.68f/bnd.size.y;vis.transform.localScale=Vector3.one*scale;
  vis.transform.localPosition=new Vector3(-bnd.center.x*scale,-bnd.min.y*scale,-bnd.center.z*scale);
  // FBX faces +Z after Blender -Y export. Keep flashlight grip baked in all six clips.
  var material=new Material(Shader.Find("Standard")){name="Heroine original albedo"};material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SurvivorTest/Textures/Heroine.png");material.SetFloat("_Glossiness",.12f);
  var oldMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/SurvivorTest/Heroine.mat");if(oldMat){EditorUtility.CopySerialized(material,oldMat);UnityEngine.Object.DestroyImmediate(material);material=oldMat;}else AssetDatabase.CreateAsset(material,"Assets/SurvivorTest/Heroine.mat");sr.sharedMaterial=material;sr.updateWhenOffscreen=true;
  var cc=hero.AddComponent<CharacterController>();cc.height=1.68f;cc.radius=.23f;cc.center=Vector3.up*.84f;cc.stepOffset=.2f;cc.slopeLimit=60;cc.skinWidth=.015f;cc.minMoveDistance=0;
  var test=hero.AddComponent<SurvivorWalkTest>();test.visual=vis;test.clips=clips;test.viewCamera=p.viewCamera;test.output=SurvivorBridge.Output;test.automatic=false;
  hero.transform.position=new Vector3(1.55f,6.98f,-.63f);
  p.viewCamera.cullingMask=~0;p.viewCamera.nearClipPlane=.05f;p.viewCamera.fieldOfView=65;
  // Dedicated test scene only.
  EditorSceneManager.SaveScene(hero.scene,"Assets/Scenes/SurvivorWalkTest.unity");AssetDatabase.SaveAssets();
  File.WriteAllText(SurvivorBridge.Output+"/setup.txt",$"Scale={scale}\nBakedSourceBounds={bnd}\nCharacterHeight=1.68 radius=.23 step=.20\nColliders={count}\nScene=Assets/Scenes/SurvivorWalkTest.unity\n");
  Debug.Log("SURVIVOR_TEST_SETUP_DONE");
 }

 static bool VisualOnly(string n){
  return n.Contains("Central_Zigzag_Stair_Treads") || n.Contains("Central_Stair_Stringers") ||
   n.Contains("Exterior_Iron_Rails_And_Balusters") || n.Contains("Exterior_Rail_Anchor_Bolts") ||
   n.Contains("Exterior_Rail_Baseplates_And_Joints") || n.Contains("Rebuilt_Balcony_And_Stair_Landings") ||
   n.Contains("Exterior_Facade_Repair") || n.Contains("Facade_Stone_Coping") ||
   n.Contains("Deep_Window_Reveal") || n.Contains("LUX_G1_4538072_Exterior_Retouched") ||
   n.Contains("Side_Door_Jamb") || n.Contains("Empty_Shell") || n.Contains("Facade_Stone_Coping");
 }

 static int BuildWalkableStairs(Transform parent){
  var path=new[]{B(1.05f,-.64f,.65f),B(-.15f,-1.05f,1.10f),B(1.02f,-.10f,3.08f),B(-.15f,-1.11f,3.75f),B(1.02f,-.03f,6f),B(-.15f,-.79f,6.94f)};
  var ramps=new System.Collections.Generic.List<Vector3[]>();
  for(int i=0;i<path.Length-1;i++){
   var a=path[i];var b=path[i+1];
   if(b.y-a.y>1.2f){var mid=(a+b)*.5f;ramps.Add(new[]{a,mid});ramps.Add(new[]{mid,b});}
   else ramps.Add(new[]{a,b});
  }
  int count=0;
  for(int i=0;i<ramps.Count;i++){
   AddRamp(parent,ramps[i][0],ramps[i][1],.98f,i+1);count++;
  }
  return count;
 }
 static int BuildWalkableFloors(Transform parent){
  int count=0;
  var rooms=new[]{
   new Vector3(2.30f,1.10f,-.70f),new Vector3(-2.73f,.65f,-1.605f),
   new Vector3(2.30f,3.75f,-.765f),new Vector3(-2.73f,3.08f,-1.775f),
   new Vector3(2.30f,6.94f,-.225f),new Vector3(-2.73f,6f,-1.805f)};
  var sizes=new[]{
   new Vector3(3.20f,4.48f),new Vector3(2.42f,2.67f),
   new Vector3(3.20f,4.35f),new Vector3(2.42f,2.33f),
   new Vector3(3.20f,2.63f),new Vector3(2.42f,2.27f)};
  for(int i=0;i<rooms.Length;i++){AddFloor(parent,rooms[i],sizes[i],"Walkable room floor "+new[]{101,102,201,202,301,302}[i]);count++;}
  var ys=new[]{1.10f,.65f,3.75f,3.08f,6.94f,6f};
  for(int i=0;i<ys.Length;i++){
   bool left=i%2==1;float doorX=left?-1.52f:.70f;float outward=left?.40f:-.40f;
   AddBox(parent,new Vector3(doorX+outward,ys[i]-.045f,left?-1.65f:-.63f),new Vector3(.80f,.09f,1.08f),"Walkable door landing "+new[]{101,102,201,202,301,302}[i]);count++;
  }
  return count;
 }
 static void AddFloor(Transform parent,Vector3 topCenter,Vector2 size,string name){
  AddBox(parent,new Vector3(topCenter.x,topCenter.y-.045f,topCenter.z),new Vector3(size.x,.09f,size.y),name);
 }
 static void AddBox(Transform parent,Vector3 center,Vector3 size,string name){
  var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=center;var bc=go.AddComponent<BoxCollider>();bc.size=size;
 }
 static Vector3 B(float x,float y,float z)=>new Vector3(-x,z,-y);
 static void AddLanding(Transform parent,Vector3 c,int i){
  var go=new GameObject("Walkable stair landing "+i);go.transform.SetParent(parent,false);go.transform.position=c;
  var bc=go.AddComponent<BoxCollider>();bc.size=new Vector3(1.02f,.18f,1.02f);
 }
 static void AddRamp(Transform parent,Vector3 a,Vector3 b,float width,int i){
  var go=new GameObject("Walkable stair ramp "+i);go.transform.SetParent(parent,false);
  var d=b-a;var h=new Vector3(d.x,0,d.z);if(h.sqrMagnitude<.01f)return;
  var z=d.normalized;var x=Vector3.Cross(Vector3.up,h.normalized).normalized;var y=Vector3.Cross(z,x).normalized;
  // The upper face follows the desired walk line exactly; the small thickness
  // hangs below it so the capsule never meets a hidden step at either end.
  go.transform.position=(a+b)*.5f - y*.06f;
  go.transform.rotation=Quaternion.LookRotation(z,y);
  var bc=go.AddComponent<BoxCollider>();bc.size=new Vector3(width,.12f,d.magnitude+.16f);bc.isTrigger=true;
 }
}
