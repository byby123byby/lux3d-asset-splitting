using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

public class AlleyGameEntry : MonoBehaviour
{
 public Camera playerCamera;
 public CharacterController body;
 public Texture2D titleImage; public Font entryFont;
 public Transform door;
 public GameObject heroine; public AnimationClip[] heroineClips; public bool thirdPerson;
 Transform hips;Vector3 hipsRest,visualRest;Quaternion visualRot;Vector3 visualScale;float animTime;bool moving;
 public enum Stage { Title, Preparing, Movie, Arrival, Playing, Paused }
 public Stage stage;
 public bool doorOpen;
 public float yaw=90,pitch=-8;
 public string videoError="";
 VideoPlayer video; RenderTexture movie; Font font; float entered,vertical,doorAngle; Stage resume;
 public Vector3 Spawn=>new Vector3(-.03f,6.96f,-.63f);
 public bool CanWalk=>stage==Stage.Playing;
 Renderer[] heroineRenderers; AnimationClip idleClip,walkClip;
 public void Awake(){
  if(heroine){hips=Array.Find(heroine.GetComponentsInChildren<Transform>(),t=>t.name.EndsWith("Hips"));visualRest=heroine.transform.localPosition;visualRot=heroine.transform.localRotation;visualScale=heroine.transform.localScale;var idle=Array.Find(heroineClips,c=>c.name.EndsWith("LanternIdle"));idle.SampleAnimation(heroine,0);hipsRest=heroine.transform.InverseTransformPoint(hips.position);}
  heroineRenderers=heroine?heroine.GetComponentsInChildren<Renderer>():Array.Empty<Renderer>();
  idleClip=Array.Find(heroineClips,c=>c.name.EndsWith("LanternIdle"));walkClip=Array.Find(heroineClips,c=>c.name.EndsWith("Walk"));
  Application.targetFrameRate=30; Application.runInBackground=false;
  QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=0;QualitySettings.pixelLightCount=2;
  QualitySettings.shadows=ShadowQuality.HardOnly;QualitySettings.shadowResolution=ShadowResolution.Low;QualitySettings.shadowDistance=12;
  QualitySettings.skinWeights=SkinWeights.FourBones;QualitySettings.globalTextureMipmapLimit=1;
  QualitySettings.realtimeReflectionProbes=false;playerCamera.allowHDR=false;playerCamera.allowMSAA=false;
  font=entryFont ? entryFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  movie=new RenderTexture(1248,704,0,RenderTextureFormat.ARGB32);movie.Create();
  video=gameObject.AddComponent<VideoPlayer>();video.playOnAwake=false;video.isLooping=false;
  video.source=VideoSource.Url;video.url=Path.Combine(Application.streamingAssetsPath,"alley-opening.mp4");
  video.renderMode=VideoRenderMode.RenderTexture;video.targetTexture=movie;video.audioOutputMode=VideoAudioOutputMode.Direct;
  video.waitForFirstFrame=true;video.skipOnDrop=true;
  video.prepareCompleted+=v=>{if(stage==Stage.Preparing){stage=Stage.Movie;entered=Time.unscaledTime;v.Play();Log("movie-start");}};
  video.loopPointReached+=v=>Arrive();video.errorReceived+=(v,error)=>{videoError=error;Log("video-error "+error);};
  Warp(Spawn);Pose();stage=Stage.Title;Unlock();Log("title");
 }
 public void StartMovie(){doorOpen=false;doorAngle=0;door.localRotation=Quaternion.identity;Warp(Spawn);yaw=90;pitch=-8;Pose();videoError="";stage=Stage.Preparing;entered=Time.unscaledTime;video.Prepare();Unlock();}
 public void Arrive(){video.Stop();Warp(Spawn);yaw=90;pitch=-8;Pose();stage=Stage.Arrival;entered=Time.unscaledTime;Unlock();Log("movie-ended-at-door position="+body.transform.position);}
 public void EnterControl(){stage=Stage.Playing;entered=Time.unscaledTime;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;Log("control-unlocked");}
 public void ToggleDoor(){if(Vector3.Distance(body.transform.position,new Vector3(.7f,6.96f,-.63f))<1.7f){doorOpen=!doorOpen;Log("door="+doorOpen);}}
 public void Move(Vector2 input,float dt){
  var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;var right=Quaternion.Euler(0,yaw,0)*Vector3.right;
  var direction=Vector3.ClampMagnitude(forward*input.y+right*input.x,1);
  moving=direction.sqrMagnitude>.001f;if(moving)body.transform.rotation=Quaternion.Slerp(body.transform.rotation,Quaternion.LookRotation(direction),Mathf.Min(1,dt*10));
  vertical=body.isGrounded?-1:vertical-18*dt;
  body.Move((direction*1.05f+Vector3.up*vertical)*dt);
  if(body.transform.position.y<6.5f)Warp(Spawn);
 }
 void Update(){
  // The opaque title/movie UI covers the world; avoid rendering it underneath.
  playerCamera.enabled=stage!=Stage.Title&&stage!=Stage.Preparing&&stage!=Stage.Movie;
  doorAngle=Mathf.MoveTowards(doorAngle,doorOpen?100:0,Time.unscaledDeltaTime*115);door.localRotation=Quaternion.Euler(0,doorAngle,0);
  if(stage==Stage.Title&&Input.GetKeyDown(KeyCode.Return))StartMovie();
  if(stage==Stage.Arrival&&(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.Return)||Input.GetMouseButtonDown(0))){EnterControl();return;}
  if(stage==Stage.Playing){
   if(Input.GetKeyDown(KeyCode.Escape)){resume=stage;stage=Stage.Paused;Unlock();return;}
   if(Cursor.lockState!=CursorLockMode.Locked){stage=Stage.Arrival;Unlock();return;}
   yaw+=Input.GetAxis("Mouse X")*1.7f;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*1.4f,-55,65);
   if(Input.GetKeyDown(KeyCode.V))thirdPerson=!thirdPerson;
   if(Input.GetKeyDown(KeyCode.E))ToggleDoor();
   Move(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),Time.deltaTime);Pose();
  }
 }
 public void Warp(Vector3 p){body.enabled=false;body.transform.position=p;body.transform.rotation=Quaternion.Euler(0,yaw,0);body.enabled=true;vertical=0;}
 public void Pose(){
  var rotation=Quaternion.Euler(pitch,yaw,0);var pivot=body.transform.position+Vector3.up*(thirdPerson?1.36f:1.52f);var offset=rotation*new Vector3(.22f,0,-1.12f);float distance=offset.magnitude;
  if(thirdPerson&&Physics.SphereCast(pivot,.10f,offset.normalized,out var hit,distance,~(1<<2),QueryTriggerInteraction.Ignore))offset=offset.normalized*Mathf.Max(.10f,hit.distance-.03f);
  playerCamera.transform.SetPositionAndRotation(pivot+(thirdPerson?offset:Vector3.zero),rotation);
  if(heroineRenderers!=null)foreach(var r in heroineRenderers)r.enabled=thirdPerson&&offset.magnitude>.42f;
 }
 void LateUpdate(){
  if(!heroine)return;
  if(thirdPerson&&stage!=Stage.Title&&stage!=Stage.Preparing&&stage!=Stage.Movie){animTime+=Time.deltaTime*(moving?.85f:1);var clip=moving&&stage==Stage.Playing?walkClip:idleClip;clip.SampleAnimation(heroine,animTime%clip.length);heroine.transform.localPosition=visualRest;heroine.transform.localRotation=visualRot;heroine.transform.localScale=visualScale;var hp=heroine.transform.InverseTransformPoint(hips.position);hp.x=hipsRest.x;hp.z=hipsRest.z;hips.position=heroine.transform.TransformPoint(hp);}
  Pose();moving=false;
 }
 void Unlock(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void Log(string s){Debug.Log("ALLEY_GAME "+s);}
 Rect Fit(float aspect){float w=Screen.width,h=w/aspect;if(h>Screen.height){h=Screen.height;w=h*aspect;}return new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h);}
 void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
 GUIStyle Text(int size,Color color,TextAnchor anchor=TextAnchor.UpperLeft){return new GUIStyle(GUI.skin.label){font=font,fontSize=size,normal={textColor=color},alignment=anchor,wordWrap=true};}
 bool Button(Rect r,string text){Fill(r,new Color(.08f,.12f,.15f,.88f));var style=Text(19,new Color(.95f,.85f,.65f),TextAnchor.MiddleCenter);GUI.Label(r,text,style);return GUI.Button(r,GUIContent.none,GUIStyle.none);}
 void OnGUI(){
  float w=Screen.width,h=Screen.height;GUI.depth=-10;
  if(stage==Stage.Title){
   Fill(new Rect(0,0,w,h),Color.black);if(titleImage)GUI.DrawTexture(Fit(titleImage.width/(float)titleImage.height),titleImage,ScaleMode.StretchToFill);
   Fill(new Rect(0,0,w,h),new Color(.015f,.025f,.05f,.38f));Fill(new Rect(0,0,w*.4f,h),new Color(.01f,.02f,.04f,.48f));
   GUI.Label(new Rect(w*.09f,h*.24f,400,65),"巷",Text(48,new Color(1,.9f,.7f)));
   GUI.Label(new Rect(w*.093f,h*.24f+65,400,35),"A L L E Y  /  0 1",Text(19,new Color(.8f,.85f,.87f)));
   GUI.Label(new Rect(w*.093f,h*.24f+125,400,70),"夜深了。\n还有一扇门，为你亮着灯。",Text(18,new Color(.85f,.85f,.8f)));
   if(Button(new Rect(w*.093f,h*.65f,225,52),"开始游戏    →"))StartMovie();
   GUI.Label(new Rect(w*.093f,h*.65f+67,400,35),"建议戴上耳机",Text(13,new Color(.7f,.74f,.77f)));return;
  }
  if(stage==Stage.Movie||stage==Stage.Preparing){Fill(new Rect(0,0,w,h),Color.black);if(stage==Stage.Movie)GUI.DrawTexture(Fit(1248f/704),movie,ScaleMode.StretchToFill);else GUI.Label(new Rect(0,h/2,w,40),"正在进入夜色……",Text(18,Color.white,TextAnchor.MiddleCenter));
   if(!string.IsNullOrEmpty(videoError)){GUI.Label(new Rect(w*.2f,h*.4f,w*.6f,100),"动画暂时无法播放",Text(20,Color.white,TextAnchor.MiddleCenter));if(Button(new Rect(w/2-110,h*.6f,220,45),"前往卧室门口"))Arrive();}return;}
  if(stage==Stage.Arrival){float fade=Mathf.Clamp01(1-(Time.unscaledTime-entered)/.7f);Fill(new Rect(0,0,w,h),new Color(0,0,0,fade));
   Fill(new Rect(0,h-125,w,125),new Color(0,0,0,.53f));GUI.Label(new Rect(0,h-112,w,32),"301 · 卧室门口",Text(19,new Color(1,.88f,.65f),TextAnchor.MiddleCenter));
   GUI.Label(new Rect(0,h-77,w,55),"点击画面接管视角  ·  E 开门  ·  W A S D 行走\n鼠标环顾  ·  V 查看主角  ·  Esc 暂停",Text(15,Color.white,TextAnchor.MiddleCenter));return;}
  if(stage==Stage.Playing){Fill(new Rect(w/2-2,h/2-2,4,4),new Color(1,1,1,.7f));
   bool near=Vector3.Distance(body.transform.position,new Vector3(.7f,6.96f,-.63f))<1.7f;
   if(near)GUI.Label(new Rect(0,h*.78f,w,36),doorOpen?"E 关门  ·  W 走进卧室":"E 打开卧室门",Text(17,new Color(1,.9f,.7f),TextAnchor.MiddleCenter));
   if(Time.unscaledTime-entered<6)GUI.Label(new Rect(20,h-37,w-40,30),"W A S D 行走     鼠标环顾     V 查看主角     Esc 暂停",Text(13,new Color(.85f,.86f,.83f)));return;}
  if(stage==Stage.Paused){Fill(new Rect(0,0,w,h),new Color(0,0,0,.7f));GUI.Label(new Rect(0,h*.28f,w,50),"夜，稍作停留",Text(27,Color.white,TextAnchor.MiddleCenter));
   if(Button(new Rect(w/2-120,h*.44f,240,48),"继续游戏"))EnterControl();
   if(Button(new Rect(w/2-120,h*.44f+66,240,48),"重看开场"))StartMovie();
   if(Button(new Rect(w/2-120,h*.44f+132,240,48),"返回开始画面")){stage=Stage.Title;Unlock();}}
 }
 void OnDestroy(){Unlock();if(movie){movie.Release();Destroy(movie);}}
}
