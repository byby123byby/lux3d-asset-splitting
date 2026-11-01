using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;

public sealed class AlleyPerformanceReport : MonoBehaviour {
 float elapsed;int frames;float maxFrame;AlleyGameEntry game;AlleyGameEntry.Stage sampled;
 IEnumerator Start(){
  game=GetComponent<AlleyGameEntry>();sampled=game.stage;Debug.Log("ALLEY_LITE start resolution="+Screen.width+"x"+Screen.height);
  if(!Environment.GetCommandLineArgs().Contains("--alley-qa"))yield break;
  Application.runInBackground=true;yield return new WaitForSecondsRealtime(2);
  game.StartMovie();float deadline=Time.realtimeSinceStartup+35;
  while(game.stage!=AlleyGameEntry.Stage.Arrival&&Time.realtimeSinceStartup<deadline)yield return null;
  if(game.stage!=AlleyGameEntry.Stage.Arrival){Fail("movie did not reach door");yield break;}
  if(Vector3.Distance(game.body.transform.position,game.Spawn)>.06f){Fail("spawn mismatch");yield break;}
  yield return new WaitForSecondsRealtime(2);
  for(int i=0;i<60;i++){game.Move(Vector2.up,1f/60);game.Pose();yield return null;}
  if(game.body.transform.position.x>.51f){Fail("closed door collision");yield break;}
  game.ToggleDoor();yield return new WaitForSecondsRealtime(1.2f);
  for(int i=0;i<115;i++){game.Move(Vector2.up,1f/60);game.Pose();yield return null;}
  if(game.body.transform.position.x<1.4f){Fail("entry movement");yield break;}
  game.stage=AlleyGameEntry.Stage.Arrival;game.Warp(new Vector3(2.3f,6.96f,-.63f));game.thirdPerson=true;game.Pose();
  float begin=Time.realtimeSinceStartup;int count=0;float worst=0;var samples=new System.Collections.Generic.List<float>();
  while(Time.realtimeSinceStartup-begin<10){game.yaw=90+Mathf.Sin((Time.realtimeSinceStartup-begin)*.7f)*35;game.Pose();count++;worst=Mathf.Max(worst,Time.unscaledDeltaTime);samples.Add(Time.unscaledDeltaTime);yield return null;}
  samples.Sort();float p95=samples[(int)(samples.Count*.95f)]*1000;
  ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath,"lite-room.png"));yield return new WaitForSecondsRealtime(.5f);
  string result=$"PASS movie natural completion, door spawn, closed-door collision, open-door movement; room FPS={count/(Time.realtimeSinceStartup-begin-.5f):F1}, p95_ms={p95:F1}, worst_ms={worst*1000:F1}, allocated_mb={Profiler.GetTotalAllocatedMemoryLong()/1048576}, reserved_mb={Profiler.GetTotalReservedMemoryLong()/1048576}";
  Debug.Log("ALLEY_LITE_QA "+result);File.WriteAllText(Path.Combine(Application.persistentDataPath,"lite-qa.txt"),result);Application.Quit();
 }
 void Fail(string message){Debug.LogError("ALLEY_LITE_QA FAIL "+message);File.WriteAllText(Path.Combine(Application.persistentDataPath,"lite-qa.txt"),"FAIL "+message);Application.Quit(1);}
 void Update(){
  if(!Application.isFocused&&!Environment.GetCommandLineArgs().Contains("--alley-qa")){elapsed=0;frames=0;maxFrame=0;return;}
  if(sampled!=game.stage){sampled=game.stage;elapsed=0;frames=0;maxFrame=0;}
  float dt=Time.unscaledDeltaTime;elapsed+=dt;frames++;maxFrame=Mathf.Max(maxFrame,dt);
  if(elapsed<5)return;
  Debug.Log($"ALLEY_PERF stage={sampled} fps={frames/elapsed:F1} worst_ms={maxFrame*1000:F1} allocated_mb={Profiler.GetTotalAllocatedMemoryLong()/1048576} reserved_mb={Profiler.GetTotalReservedMemoryLong()/1048576}");elapsed=0;frames=0;maxFrame=0;
 }
}
