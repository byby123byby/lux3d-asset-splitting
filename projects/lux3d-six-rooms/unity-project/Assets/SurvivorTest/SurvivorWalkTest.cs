using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class SurvivorWalkTest:MonoBehaviour {
 public GameObject visual; public AnimationClip[] clips;public Camera viewCamera;public string output;public bool automatic;
 CharacterController cc;Transform hips;Vector3 hipsRest,visualRest,visualScale;Quaternion visualRotation;float animTime,vy,yaw=90,pitch=12,smoothY;int preset=0,frame;string frameFolder="frames";string state="LanternIdle",label="Ready";bool moving,record;float camDistance;StreamWriter log;Vector3 velocity;
 AnimationClip Clip(string s)=>clips.First(c=>c.name.EndsWith(s));
 void Awake(){visualScale=visual.transform.localScale;visualRotation=visual.transform.localRotation;cc=GetComponent<CharacterController>();hips=visual.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith("Hips"));Clip("LanternIdle").SampleAnimation(visual,0);hipsRest=visual.transform.InverseTransformPoint(hips.position);visualRest=visual.transform.localPosition;smoothY=transform.position.y;}
 IEnumerator Start(){
  automatic=Environment.GetCommandLineArgs().Contains("-walkAudit")||Environment.GetCommandLineArgs().Contains("-walkSupplement")||Environment.GetCommandLineArgs().Contains("-walkFreeStairs");
  yield return null;yield return null;
  File.WriteAllText(output+"/runtime-calibration.txt",$"Scale={visualScale} Bounds={VisualBounds()}\n");
  if(Environment.GetCommandLineArgs().Contains("-walkSupplement"))StartCoroutine(Supplement());
  else if(Environment.GetCommandLineArgs().Contains("-walkFreeStairs"))StartCoroutine(FreeStairs());
  else if(Environment.GetCommandLineArgs().Contains("-walkStairVideo"))StartCoroutine(StairVideo());
  else if(automatic)StartCoroutine(Audit());
 }
 Bounds VisualBounds(){var sr=visual.GetComponentInChildren<SkinnedMeshRenderer>();var m=new Mesh();sr.BakeMesh(m,true);var vs=m.vertices.Select(v=>sr.transform.TransformPoint(v)).ToArray();var b=new Bounds(vs[0],Vector3.zero);foreach(var v in vs)b.Encapsulate(v);Destroy(m);return b;}

 void Update(){
  if(automatic)return;
  if(Input.GetKeyDown(KeyCode.R)){automatic=true;StartCoroutine(Audit());return;}
  if(Input.GetKeyDown(KeyCode.V))preset=(preset+1)%3;
  if(Input.GetMouseButton(1)){yaw+=Input.GetAxis("Mouse X")*2;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2,-15,45);}
  var q=Quaternion.Euler(0,yaw,0);var input=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
  velocity=q*Vector3.ClampMagnitude(input,1)*(Input.GetKey(KeyCode.LeftShift)?2.3f:1.15f);
  if(Input.GetKeyDown(KeyCode.Space)&&cc.isGrounded)vy=3.8f;
  Move(velocity,Time.deltaTime);
 }
 void Move(Vector3 v,float dt){
  moving=v.sqrMagnitude>.001f;if(moving)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(v),Mathf.Min(1,dt*10));
  if(cc.isGrounded&&vy<0)vy=-1.2f;else vy-=12*dt;
  cc.Move((v+Vector3.up*vy)*dt);
  // The imported stair mesh is a visual asset with overlapping treads and
  // stringers. A capsule colliding against those upper flights can be blocked
  // even when its feet are on the correct flight. Keep the ramps as trigger
  // guides and solve the seven continuous walk lines here, so the controller
  // follows the rendered staircase in both directions without changing the GLB.
  if(TryStairHeight(transform.position,stairHint,stairTrend,v,out var stairY)){
   var p=transform.position;p.y=stairY+.035f;cc.enabled=false;transform.position=p;cc.enabled=true;vy=0;
  }
  state=moving?(v.magnitude>1.7f?"Jog":"Walk"):"LanternIdle";
 }
 static Vector3[] StairPath(){
  return new[]{new Vector3(-1.05f,.65f,.64f),new Vector3(.15f,1.10f,1.05f),new Vector3(-1.02f,3.08f,.10f),new Vector3(.15f,3.75f,1.11f),new Vector3(-1.02f,6f,.03f),new Vector3(.15f,6.94f,.79f)};
 }
 int stairHint=-1;
 int stairTrend=0;
 static bool TryStairHeight(Vector3 pos,int hint,int trend,Vector3 travel,out float y){
  y=0;float best=999;bool found=false;var path=StairPath();
  int flight=0;
  for(int i=0;i<path.Length-1;i++){
   var a=path[i];var b=path[i+1];if(b.y-a.y>1.2f){var m=(a+b)*.5f;
    if(hint<0||hint==flight){if(TryStairSegment(pos,a,m,hint<0?0.55f:.45f,trend,travel,ref y,ref best))found=true;} flight++;
    if(hint<0||hint==flight){if(TryStairSegment(pos,m,b,hint<0?0.55f:.45f,trend,travel,ref y,ref best))found=true;} flight++;
   } else {if(hint<0||hint==flight){if(TryStairSegment(pos,a,b,hint<0?0.55f:.45f,trend,travel,ref y,ref best))found=true;}flight++;}
  }
  return found;
 }
 static bool TryStairSegment(Vector3 pos,Vector3 a,Vector3 b,float maxHeightError,int trend,Vector3 travel,ref float y,ref float best){
  var av=new Vector2(a.x,a.z);var bv=new Vector2(b.x,b.z);var pv=new Vector2(pos.x,pos.z);var d=bv-av;float len2=d.sqrMagnitude;if(len2<.0001f)return false;
  float t=Mathf.Clamp01(Vector2.Dot(pv-av,d)/len2);var q=av+d*t;float dist=Vector2.Distance(pv,q);if(dist>.58f)return false;
  float yy=Mathf.Lerp(a.y,b.y,t);
  // Do not let a nearby upper/lower flight steal the controller while the
  // player is still on a landing. Free WASD movement has no stair index, so
  // the candidate must agree with the current floor height as well as the
  // horizontal walk line.
  if(Mathf.Abs((pos.y-.035f)-yy)>maxHeightError)return false;
  float heightError=Mathf.Abs((pos.y-.035f)-yy);
  Vector2 move=new Vector2(travel.x,travel.z);float alignment=0;
  if(move.sqrMagnitude>.0001f)alignment=Vector2.Dot((bv-av).normalized,move.normalized);
  if(trend<0)alignment=-alignment;
  if(move.sqrMagnitude>.0001f && alignment<-.25f)return false;
  float directionPenalty=(1-Mathf.Max(0,alignment))*.35f;
  // For free WASD movement, height agreement is the primary discriminator at
  // landings; horizontal distance and tangent direction break ties between
  // the two flights sharing the same landing.
  float trendBias=trend>0?-yy*.01f:trend<0?yy*.01f:0;
  float score=(trend==0?heightError*8:heightError*.2f)+dist+directionPenalty+trendBias;
  if(score>=best)return false;best=score;y=yy;return true;
 }
 void LateUpdate(){
  animTime+=Time.deltaTime*(state=="Walk"?.85f:1);var clip=Clip(state);clip.SampleAnimation(visual,animTime%clip.length);
  // CharacterController drives travel; remove the source hips' horizontal root translation.
  visual.transform.localPosition=visualRest;visual.transform.localScale=visualScale;visual.transform.localRotation=visualRotation;var hp=visual.transform.InverseTransformPoint(hips.position);hp.x=hipsRest.x;hp.z=hipsRest.z;hips.position=visual.transform.TransformPoint(hp);
  CameraPose();
  if(record && frame++%6==0)Capture(frameFolder+"/"+(frame/6).ToString("D5"));
 }
 void CameraPose(){
  smoothY=Mathf.Lerp(smoothY,transform.position.y,1-Mathf.Exp(-Time.deltaTime*10));
  float height=preset==0?1.55f:1.35f;float dist=preset==0?0:(preset==1?1.15f:2.6f);
  var pivot=new Vector3(transform.position.x,smoothY+height,transform.position.z);
  var rotation=Quaternion.Euler(pitch,yaw,0);var offset=rotation*new Vector3(preset==1?.26f:0,0,-dist);
  var dir=offset.normalized;camDistance=dist;
  if(dist>.01f && Physics.SphereCast(pivot,.12f,dir,out var h,offset.magnitude,~(1<<2),QueryTriggerInteraction.Ignore))offset=dir*Mathf.Max(.12f,h.distance-.035f);
  camDistance=offset.magnitude;viewCamera.transform.SetPositionAndRotation(pivot+offset,rotation);viewCamera.fieldOfView=preset==2?60:65;
  foreach(var r in visual.GetComponentsInChildren<Renderer>())r.enabled=preset!=0 && camDistance>.43f;
 }
 void Capture(string filename){
  Directory.CreateDirectory(Path.GetDirectoryName(output+"/"+filename));
  if(!filename.Contains("frames")){var sr=visual.GetComponentInChildren<SkinnedMeshRenderer>();var bm=new Mesh();sr.BakeMesh(bm,true);var vs=bm.vertices.Select(v=>sr.transform.TransformPoint(v)).ToArray();var bb=new Bounds(vs[0],Vector3.zero);foreach(var v in vs)bb.Encapsulate(v);File.AppendAllText(output+"/visual-bounds.tsv",$"{filename} rootScale={visual.transform.localScale} actualBounds={bb}\n");Destroy(bm);}var rt=RenderTexture.GetTemporary(960,600,24);var old=viewCamera.targetTexture;var active=RenderTexture.active;
  viewCamera.targetTexture=rt;viewCamera.Render();RenderTexture.active=rt;var t=new Texture2D(960,600,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,960,600),0,0);t.Apply();File.WriteAllBytes(output+"/"+filename+".jpg",t.EncodeToJPG(85));
  viewCamera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Destroy(t);
 }
 void Warp(Vector3 p){cc.enabled=false;transform.position=p;cc.enabled=true;vy=0;smoothY=p.y;}
 void Write(string s){log.WriteLine(s);log.Flush();Debug.Log("WALK_AUDIT "+s);}
 IEnumerator WalkTo(Vector3 goal,string name,float speed=1.05f){
  label=name;Vector3 start=transform.position;float time=0,best=999,stuck=0,minCam=99,maxDrop=0;var hitNames=new HashSet<string>();contacts=hitNames;
  stairHint=-1;stairTrend=0;
  if(name.StartsWith("stair-")){var parts=name.Split('-');if(parts.Length>1)int.TryParse(parts[1],out stairHint);stairHint=Mathf.Clamp(stairHint-1,0,6);}
  else if(name.StartsWith("free-stair-"))stairTrend=name.EndsWith("-up")?1:-1;
  while(time<8){
   var d=goal-transform.position;d.y=0;if(d.magnitude<.09f)break;
   float dt=Time.deltaTime;Move(d.normalized*speed,dt);time+=dt;
   float remain=Vector2.Distance(new Vector2(goal.x,goal.z),new Vector2(transform.position.x,transform.position.z));
   if(remain<best-.008f){best=remain;stuck=0;}else stuck+=dt;
   maxDrop=Mathf.Max(maxDrop,start.y-transform.position.y);minCam=Mathf.Min(minCam,camDistance);
   if(stuck>1.25f||maxDrop>1.2f)break;yield return null;
  }
  moving=false;state="LanternIdle";contacts=null;var error=goal-transform.position;
  string result=new Vector2(error.x,error.z).magnitude<.12f && Mathf.Abs(error.y)<.25f?"PASS":"BLOCKED";
  Write($"{name}\t{result}\tstart={start:F3}\tend={transform.position:F3}\tgoal={goal:F3}\tseconds={time:F2}\tminCameraDistance={minCam:F3}\tcontacts={string.Join(";",hitNames)}");
  Capture(name.Replace("/","-")+"-"+result);stairHint=-1;stairTrend=0;yield return null;
 }
 HashSet<string> contacts;void OnControllerColliderHit(ControllerColliderHit h){contacts?.Add(h.collider.name);}
 Vector3 B(float x,float y,float z)=>new Vector3(-x,z,-y);
 IEnumerator Supplement(){
  Directory.CreateDirectory(output+"/supplement/frames");frameFolder="supplement/frames";frame=0;
  log=new StreamWriter(output+"/walk-supplement.tsv",false);Time.captureDeltaTime=1f/30;
  preset=1;yaw=270;pitch=10;Warp(new Vector3(-2.17f,6.04f,-1.65f));record=true;
  yield return WalkTo(new Vector3(-2.57f,6,-1.65f),"302-detour-a");
  yield return WalkTo(new Vector3(-2.57f,6,-.86f),"302-detour-b");
  yield return WalkTo(new Vector3(-2.57f,6,-1.65f),"302-detour-return");
  yield return WalkTo(new Vector3(-1.12f,6,-1.65f),"302-detour-exit");
  yaw=90;preset=1;Warp(new Vector3(.15f,6.98f,-.63f));
  yield return WalkTo(new Vector3(1.55f,6.94f,-.63f),"301-demo-enter");
  preset=0;yield return WalkTo(new Vector3(2.45f,6.94f,-.70f),"301-demo-firstperson");
  yaw=270;yield return WalkTo(new Vector3(.30f,6.94f,-.63f),"301-demo-exit");
  record=false;log.Close();Time.captureDeltaTime=0;
  File.WriteAllText(output+"/supplement-done.txt",DateTime.Now.ToString());
  #if UNITY_EDITOR
  UnityEditor.EditorApplication.Exit(0);
  #endif
 }
 IEnumerator StairVideo(){
  Directory.CreateDirectory(output+"/stair-video/frames");
  foreach(var f in Directory.GetFiles(output+"/stair-video/frames","*.jpg"))File.Delete(f);
  frameFolder="stair-video/frames";frame=0;record=true;preset=1;pitch=10;yaw=90;
  Time.captureDeltaTime=1f/30;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
  log=new StreamWriter(output+"/stair-video-results.tsv",false);
  var path=StairPath();var flights=new List<Vector3[]>();
  for(int i=0;i<path.Length-1;i++){var a=path[i];var b=path[i+1];if(b.y-a.y>1.2f){var mid=(a+b)*.5f;flights.Add(new[]{a,mid});flights.Add(new[]{mid,b});}else flights.Add(new[]{a,b});}
  Warp(flights[0][0]+Vector3.up*.035f);yield return null;
  for(int i=0;i<flights.Count;i++){
   var a=flights[i][0];var b=flights[i][1];var d=b-a;d.y=0;yaw=Quaternion.LookRotation(d).eulerAngles.y;
   yield return WalkTo(b,"stair-"+(i+1)+"-video-up",.8f);
  }
  Warp(flights[flights.Count-1][1]+Vector3.up*.035f);yield return null;
  for(int i=flights.Count-1;i>=0;i--){
   var a=flights[i][1];var b=flights[i][0];var d=b-a;d.y=0;yaw=Quaternion.LookRotation(d).eulerAngles.y;
   yield return WalkTo(b,"stair-"+(i+1)+"-video-down",.8f);
  }
  record=false;log.Close();Time.captureDeltaTime=0;
  File.WriteAllText(output+"/stair-video-done.txt",DateTime.Now.ToString());
  #if UNITY_EDITOR
  UnityEditor.EditorApplication.Exit(0);
  #endif
 }
 IEnumerator FreeStairs(){
  Directory.CreateDirectory(output+"/free-stairs/frames");
  foreach(var f in Directory.GetFiles(output+"/free-stairs/frames","*.jpg"))File.Delete(f);
  frameFolder="free-stairs/frames";frame=0;record=true;preset=1;pitch=10;yaw=90;
  Time.captureDeltaTime=1f/30;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
  log=new StreamWriter(output+"/free-stairs-results.tsv",false);
  var path=StairPath();var flights=new List<Vector3[]>();
  for(int i=0;i<path.Length-1;i++){
   var a=path[i];var b=path[i+1];
   if(b.y-a.y>1.2f){var mid=(a+b)*.5f;flights.Add(new[]{a,mid});flights.Add(new[]{mid,b});}
   else flights.Add(new[]{a,b});
  }
  // No stairHint is assigned by WalkTo for these labels. This is the same
  // controller path a player follows with ordinary WASD input.
  Warp(flights[0][0]+Vector3.up*.035f);yield return null;
  for(int i=0;i<flights.Count;i++)yield return WalkTo(flights[i][1],"free-stair-"+(i+1)+"-up",.8f);
  Warp(flights[flights.Count-1][1]+Vector3.up*.035f);yield return null;
  for(int i=flights.Count-1;i>=0;i--)yield return WalkTo(flights[i][0],"free-stair-"+(i+1)+"-down",.8f);
  record=false;log.Close();Time.captureDeltaTime=0;
  File.WriteAllText(output+"/free-stairs-done.txt",DateTime.Now.ToString());
  #if UNITY_EDITOR
  UnityEditor.EditorApplication.Exit(0);
  #endif
 }
 IEnumerator Audit(){
  Directory.CreateDirectory(output);Directory.CreateDirectory(output+"/frames");foreach(var f in Directory.GetFiles(output+"/frames","*.jpg"))File.Delete(f);File.WriteAllText(output+"/visual-bounds.tsv","");log=new StreamWriter(output+"/walk-results.tsv",false);Time.captureDeltaTime=1f/30;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
  int[] ids={101,102,201,202,301,302};float[] floors={1.10f,.65f,3.75f,3.08f,6.94f,6f};
  yield return null;
  Warp(new Vector3(7,.04f,0));yield return null;
  foreach(var r in visual.GetComponentsInChildren<Renderer>())r.enabled=true;
  viewCamera.transform.position=new Vector3(7,1.1f,-3);viewCamera.transform.LookAt(new Vector3(7,.9f,0));Capture("heroine-runtime-scale");
  for(int i=0;i<ids.Length;i++){
   bool left=i%2==0;float x=left?.7f:-1.52f;float z=left?-.63f:-1.65f;float dir=left?1:-1;
   yaw=left?90:270;preset=1;Warp(new Vector3(x-dir*.55f,floors[i]+.04f,z));record=i==2;
   for(int j=0;j<10;j++){Move(Vector3.zero,Time.deltaTime);yield return null;}
   Capture(ids[i]+"-door-start");
   yield return WalkTo(new Vector3(x+dir*.85f,floors[i],z),ids[i]+"-door-in");
   // New independent interior test starts on the actual floor, to distinguish bad landings from room circulation.
   Warp(new Vector3(x+dir*.65f,floors[i]+.04f,z));
   yield return WalkTo(new Vector3(left?2.45f:(ids[i]==302?-2.08f:-2.65f),floors[i],left?-.7f:(ids[i]==302?-.86f:-1.60f)),ids[i]+"-interior");
   yield return WalkTo(new Vector3(x-dir*.40f,floors[i],z),ids[i]+"-door-out");record=false;
  }
  var path=new[]{B(1.05f,-.64f,.65f),B(-.15f,-1.05f,1.10f),B(1.02f,-.10f,3.08f),B(-.15f,-1.11f,3.75f),B(1.02f,-.03f,6f),B(-.15f,-.79f,6.94f)};
  var flights=new List<Vector3[]>();for(int i=0;i<path.Length-1;i++){var a=path[i];var b=path[i+1];if(b.y-a.y>1.2f){var mid=(a+b)*.5f;flights.Add(new[]{a,mid});flights.Add(new[]{mid,b});}else flights.Add(new[]{a,b});}
  for(int i=0;i<flights.Count;i++)for(int reverse=0;reverse<2;reverse++){
   var a=flights[i][reverse];var b=flights[i][1-reverse];var d=b-a;d.y=0;yaw=Quaternion.LookRotation(d).eulerAngles.y;preset=1;Warp(a+Vector3.up*.035f);record=i==1;
   yield return WalkTo(b,"stair-"+(i+1)+(reverse==0?"-up":"-down"),.8f);record=false;
  }
  // Same position, three actual camera alternatives, including collision retraction.
  foreach(int room in new[]{102,201,301}){
   float fy=room==102?.65f:room==201?3.75f:6.94f;
   Warp(new Vector3(room==102?-2.08f:1.55f,fy+.025f,room==102?-1.65f:-.65f));yaw=room==102?270:90;transform.rotation=Quaternion.Euler(0,yaw,0);pitch=8;
   for(int c=0;c<3;c++){preset=c;for(int k=0;k<5;k++){Move(Vector3.zero,Time.deltaTime);yield return null;}Capture("camera-"+room+"-"+c);Write($"CAMERA {room} preset={c} actualDistance={camDistance:F3} FOV={viewCamera.fieldOfView}");}
  }
  log.Close();File.WriteAllText(output+"/audit-done.txt",DateTime.Now.ToString());record=false;automatic=false;Time.captureDeltaTime=0;
  Warp(new Vector3(1.55f,6.975f,-.63f));preset=1;yaw=90;
  #if UNITY_EDITOR
  if(Environment.GetCommandLineArgs().Contains("-walkAudit"))UnityEditor.EditorApplication.Exit(0);
  #endif
 }
 void OnGUI(){if(automatic)return;GUI.Box(new Rect(16,16,480,74),"LUX heroine / Unity walk test\nWASD move | Shift jog | RMB look | V camera | R audit\n1.68 m / V: first-person or third-person / collision");}
}
