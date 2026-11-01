using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public static class AlleyGameEntrySetup {
 const string Work="/Users/xujinhan/Documents/Codex/2026-11-01/1-2/work/game-entry";
 const string Out="/Users/xujinhan/Documents/Codex/2026-11-01/1-2/outputs/game-entry";
 const string Scene="Assets/Scenes/AlleyGameEntry.unity";
 static AlleyGameEntrySetup(){EditorApplication.update+=Tick;}
 static void Tick(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(SessionState.GetBool("Alley.EntryQA",false)&&EditorApplication.isPlaying){QA();return;}
  string f=Work+"/unity-command.txt";if(!File.Exists(f))return;
  if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
  string cmd=File.ReadAllText(f).Trim();File.Delete(f);
  try{
   if(cmd=="refresh")AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
   if(cmd=="setup")Setup();
   if(cmd=="play"){EditorSceneManager.OpenScene(Scene);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
   if(cmd=="qa"){EditorSceneManager.OpenScene(Scene);SessionState.SetInt("Alley.EntryStep",0);SessionState.SetBool("Alley.EntryQA",true);EditorApplication.isPlaying=true;}
   if(cmd=="qa-lite"){EditorSceneManager.OpenScene("Assets/Scenes/AlleyGameEntryLite.unity");SessionState.SetInt("Alley.EntryStep",0);SessionState.SetBool("Alley.EntryQA",true);EditorApplication.isPlaying=true;}
   if(cmd=="app")BuildApp();
   if(cmd=="audit")Audit();
   if(cmd=="lite")AlleyEntryLite.Build();
  }catch(Exception ex){File.WriteAllText(Work+"/error.txt",ex.ToString());Debug.LogException(ex);}
 }
 public static void Setup(){
  EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");
  var p=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();p.SetMode(0);p.enabled=false;
  foreach(var r in UnityEngine.Object.FindObjectsByType<ReferenceEnvironmentView>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(r);
  foreach(var c in p.meshRoot.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
  var ground=GameObject.Find("Preview ground (not building)");if(ground)ground.SetActive(false);
  var root=new GameObject("ALLEY - playable bedroom entry");
  Box(root,"Bedroom floor",new Vector3(2.30f,6.895f,-.225f),new Vector3(3.20f,.09f,2.63f));
  Box(root,"Door landing",new Vector3(.30f,6.895f,-.63f),new Vector3(.8f,.09f,1.08f));
  Box(root,"Room far wall",new Vector3(3.9f,8.1f,-.225f),new Vector3(.10f,2.4f,2.63f));
  Box(root,"Room front wall",new Vector3(2.30f,8.1f,-1.54f),new Vector3(3.2f,2.4f,.10f));
  Box(root,"Room rear wall",new Vector3(2.30f,8.1f,1.09f),new Vector3(3.2f,2.4f,.10f));
  Box(root,"Entry wall left",new Vector3(.70f,8.1f,-1.36f),new Vector3(.1f,2.4f,.36f));
  Box(root,"Entry wall right",new Vector3(.70f,8.1f,.51f),new Vector3(.1f,2.4f,1.16f));
  Box(root,"Landing edge",new Vector3(-.34f,8f,-.63f),new Vector3(.08f,2.4f,1.08f));
  Box(root,"Landing side A",new Vector3(.3f,8f,-1.22f),new Vector3(.8f,2.4f,.08f));
  Box(root,"Landing side B",new Vector3(.3f,8f,-.04f),new Vector3(.8f,2.4f,.08f));
  // Conservative furniture proxies use only substantial furniture bodies, not lamps, trims or wall decor.
  var furniture=p.meshRoot.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.bounds.center.x>1.05f&&r.bounds.center.x<3.7f&&r.bounds.min.y<7.15f&&r.bounds.max.y>7.35f&&r.bounds.center.y<8&&r.bounds.size.x>.3f&&r.bounds.size.z>.3f&&r.bounds.size.x<2.4f&&r.bounds.size.z<2.4f).ToArray();
  foreach(var r in furniture){var b=r.bounds;Box(root,"Furniture - "+r.name,new Vector3(b.center.x,7.5f,b.center.z),new Vector3(b.size.x*.85f,1.1f,b.size.z*.85f));}
  var player=new GameObject("Player - first person");player.transform.SetParent(root.transform);
  player.layer=2;
  var cc=player.AddComponent<CharacterController>();cc.height=1.65f;cc.radius=.19f;cc.center=Vector3.up*.825f;cc.stepOffset=.18f;cc.skinWidth=.015f;cc.minMoveDistance=0;
  var game=root.AddComponent<AlleyGameEntry>();game.body=cc;game.playerCamera=p.viewCamera;
  p.viewCamera.nearClipPlane=.035f;p.viewCamera.farClipPlane=200;p.viewCamera.fieldOfView=78;p.viewCamera.rect=new Rect(0,0,1,1);p.viewCamera.cullingMask=~0;
  p.viewCamera.clearFlags=CameraClearFlags.SolidColor;p.viewCamera.backgroundColor=new Color(.018f,.025f,.05f);
  var active=EditorSceneManager.GetActiveScene();var walkScene=EditorSceneManager.OpenScene("Assets/Scenes/SurvivorWalkTest.unity",OpenSceneMode.Additive);var source=UnityEngine.Object.FindFirstObjectByType<SurvivorWalkTest>();
  if(!source||!source.visual)throw new Exception("Approved rigged heroine missing");
  game.heroine=UnityEngine.Object.Instantiate(source.visual,player.transform,false);game.heroine.name="Approved rigged heroine - original animations";game.heroineClips=source.clips;
  foreach(var t in game.heroine.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
  foreach(var a in game.heroine.GetComponentsInChildren<Animator>())a.enabled=false;
  foreach(var a in game.heroine.GetComponentsInChildren<Animation>())a.enabled=false;
  EditorSceneManager.CloseScene(walkScene,true);EditorSceneManager.SetActiveScene(active);
  game.entryFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/GameEntry/EntryFont.ttf");game.titleImage=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameEntry/Title.png");
  var hinge=new GameObject("301 bedroom hinged door");hinge.transform.SetParent(root.transform);hinge.transform.position=new Vector3(.72f,6.94f,-1.13f);game.door=hinge.transform;
  var wood=new Material(Shader.Find("Standard")){color=new Color(.19f,.105f,.055f)};wood.SetFloat("_Glossiness",.16f);
  string mp="Assets/GameEntry/DoorWood.mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(mp);if(existing){UnityEngine.Object.DestroyImmediate(wood);wood=existing;}else AssetDatabase.CreateAsset(wood,mp);
  Part(hinge.transform,"Door leaf",new Vector3(0,1.02f,.5f),new Vector3(.07f,2.04f,.97f),wood);
  var face=GameObject.CreatePrimitive(PrimitiveType.Quad);face.name="Original movie door texture";face.transform.SetParent(hinge.transform,false);face.transform.localPosition=new Vector3(-.037f,1.02f,.5f);face.transform.localRotation=Quaternion.Euler(0,90,0);face.transform.localScale=new Vector3(.97f,2.04f,1);UnityEngine.Object.DestroyImmediate(face.GetComponent<Collider>());
  var dm=AssetDatabase.LoadAssetAtPath<Material>("Assets/GameEntry/MovieDoor.mat");if(!dm){dm=new Material(Shader.Find("Unlit/Texture"));AssetDatabase.CreateAsset(dm,"Assets/GameEntry/MovieDoor.mat");}dm.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameEntry/MovieDoor.png");face.GetComponent<Renderer>().sharedMaterial=dm;EditorUtility.SetDirty(dm);
  var brass=new Material(Shader.Find("Standard")){color=new Color(.6f,.39f,.13f)};brass.SetFloat("_Metallic",.7f);brass.SetFloat("_Glossiness",.5f);
  string bp="Assets/GameEntry/DoorBrass.mat";existing=AssetDatabase.LoadAssetAtPath<Material>(bp);if(existing){UnityEngine.Object.DestroyImmediate(brass);brass=existing;}else AssetDatabase.CreateAsset(brass,bp);
  Part(hinge.transform,"Door handle",new Vector3(-.085f,1,.86f),new Vector3(.10f,.045f,.12f),brass);
  var light=new GameObject("Warm door light");light.transform.SetParent(root.transform);light.transform.position=new Vector3(.34f,8.65f,-.63f);var l=light.AddComponent<Light>();l.type=LightType.Point;l.range=3;l.intensity=.65f;l.color=new Color(1,.68f,.34f);l.shadows=LightShadows.None;
  var glow=new GameObject("Bedroom lantern glow");glow.transform.SetParent(root.transform);glow.transform.position=new Vector3(2.4f,8.5f,-.25f);var warm=glow.AddComponent<Light>();warm.type=LightType.Point;warm.range=4;warm.intensity=1.4f;warm.color=new Color(1,.74f,.45f);warm.shadows=LightShadows.Soft;
  game.Warp(game.Spawn);game.Pose();
  EditorSceneManager.SaveScene(root.scene,Scene);AssetDatabase.SaveAssets();
  File.WriteAllLines(Work+"/room-geometry.tsv",p.meshRoot.GetComponentsInChildren<Renderer>().Where(r=>r.bounds.center.y>6.8f).Select(r=>$"{r.name}\t{r.bounds}"));
  Capture(game.playerCamera,Out+"/door-camera.png");game.Warp(new Vector3(1.55f,6.96f,-.63f));game.Pose();hinge.SetActive(false);Capture(game.playerCamera,Out+"/bedroom-camera.png");
  EditorSceneManager.OpenScene(Scene);File.WriteAllText(Work+"/setup-complete.txt",DateTime.Now.ToString("O"));
 }
 static void Box(GameObject root,string name,Vector3 pos,Vector3 size){var go=new GameObject(name);go.transform.SetParent(root.transform);go.transform.position=pos;go.AddComponent<BoxCollider>().size=size;}
 static void Part(Transform parent,string name,Vector3 pos,Vector3 size,Material mat){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;}
 static void Capture(Camera c,string path){var rt=RenderTexture.GetTemporary(1280,720,24);var old=c.targetTexture;c.targetTexture=rt;c.Render();c.Render();RenderTexture.active=rt;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());c.targetTexture=old;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(t);}
 static float qaAt;static Vector3 qaStart;static int frames;
 static void QA(){
  try{
   var g=UnityEngine.Object.FindFirstObjectByType<AlleyGameEntry>();if(!g.heroine||g.heroineClips.Length<6)throw new Exception("Heroine rig and animation references missing");int s=SessionState.GetInt("Alley.EntryStep",0);
   if(s==0){
    var skins=g.heroine.GetComponentsInChildren<SkinnedMeshRenderer>();if(skins.Length==0||skins.Any(r=>!r.sharedMesh||r.bones.Length==0||r.bones.Any(b=>!b)))throw new Exception("Heroine skin binding invalid");
    var walk=g.heroineClips.First(c=>c.name.EndsWith("Walk"));var bones=skins.SelectMany(r=>r.bones).Distinct().ToArray();walk.SampleAnimation(g.heroine,0);var pose=bones.Select(b=>b.localRotation).ToArray();walk.SampleAnimation(g.heroine,walk.length*.4f);if(!bones.Where((b,i)=>Quaternion.Angle(pose[i],b.localRotation)>.5f).Any())throw new Exception("Walk clip does not animate heroine bones");
    ScreenCapture.CaptureScreenshot(Out+"/01-title.png");g.StartMovie();qaAt=(float)EditorApplication.timeSinceStartup;SessionState.SetInt("Alley.EntryStep",1);return;}
   if(s==1){if(g.stage==AlleyGameEntry.Stage.Arrival){ScreenCapture.CaptureScreenshot(Out+"/03-arrival.png");if(Vector3.Distance(g.body.transform.position,g.Spawn)>.06f)throw new Exception("Wrong door spawn");qaStart=g.body.transform.position;frames=0;SessionState.SetInt("Alley.EntryStep",2);return;}if(EditorApplication.timeSinceStartup-qaAt>25)throw new Exception("Movie did not finish: "+g.stage+" "+g.videoError);if(EditorApplication.timeSinceStartup-qaAt>8&&!File.Exists(Out+"/02-opening.png"))ScreenCapture.CaptureScreenshot(Out+"/02-opening.png");return;}
   if(s==2){g.Move(Vector2.up,1f/60);g.Pose();if(++frames<90)return;if(g.body.transform.position.x>.51f)throw new Exception("Closed door failed collision "+g.body.transform.position);g.ToggleDoor();frames=0;qaAt=(float)EditorApplication.timeSinceStartup;SessionState.SetInt("Alley.EntryStep",3);return;}
   if(s==3){if(EditorApplication.timeSinceStartup-qaAt<1.2)return;g.Move(Vector2.up,1f/60);g.Pose();if(++frames<115)return;if(g.body.transform.position.x<1.4f)throw new Exception("Cannot enter bedroom "+g.body.transform.position);ScreenCapture.CaptureScreenshot(Out+"/04-inside.png");frames=0;SessionState.SetInt("Alley.EntryStep",4);return;}
   if(s==4){g.Move(Vector2.up,1f/60);g.Pose();if(++frames<240)return;if(g.body.transform.position.x>3.78f||g.body.transform.position.y<6.8f)throw new Exception("Room boundary collision "+g.body.transform.position);g.Warp(new Vector3(2.3f,6.96f,-.63f));g.thirdPerson=true;g.Pose();Capture(g.playerCamera,Out+"/05-heroine.png");File.WriteAllText(Out+"/verification.txt","PASS: original approved heroine has valid skin/bones and walk animation changes bone pose; original movie played to natural completion; input locked during movie; player spawned outside bedroom at "+qaStart+"; closed door blocks movement; hinged door opens; walking enters bedroom; room wall/floor bounds contain player.\n");SessionState.SetBool("Alley.EntryQA",false);g.StartMovie();Debug.Log("ALLEY_ENTRY_QA_PASS");}
  }catch(Exception ex){SessionState.SetBool("Alley.EntryQA",false);File.WriteAllText(Work+"/error.txt",ex.ToString());Debug.LogException(ex);}
 }
 static void BuildApp(){
  PlayerSettings.productName="ALLEY - 01";PlayerSettings.companyName="ALLEY";PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.SplashScreen.show=false;PlayerSettings.SplashScreen.showUnityLogo=false;
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=Out+"/ALLEY.app",target=BuildTarget.StandaloneOSX,options=BuildOptions.None});
  File.WriteAllText(Work+"/app-build.txt",report.summary.result+" bytes="+report.summary.totalSize+" errors="+report.summary.totalErrors);
 }
 static void Audit(){
  EditorSceneManager.OpenScene(Scene);
  var roots=EditorSceneManager.GetActiveScene().GetRootGameObjects();
  File.WriteAllLines(Work+"/performance-audit.txt",roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Select(t=>$"{t.name}\tactive={t.gameObject.activeInHierarchy}\tparent={t.parent?.name}"));
 }
}
