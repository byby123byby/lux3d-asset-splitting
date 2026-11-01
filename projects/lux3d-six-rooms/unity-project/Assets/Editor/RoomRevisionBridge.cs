using System;
using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class RoomRevisionBridge {
 static string Flag=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../../work/room-revision-v2/unity-command.txt"));
 static bool busy;
 static RoomRevisionBridge(){EditorApplication.update+=Tick;Debug.Log("ROOM_REVISION_BRIDGE_READY");}
 static void Tick(){
  if(busy || !File.Exists(Flag) || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
  if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
  string cmd=File.ReadAllText(Flag).Trim();if(File.Exists(Flag+".consumed"))File.Delete(Flag+".consumed");File.Move(Flag,Flag+".consumed");busy=true;
  try {
   if(cmd=="assemble")RoomAssembly.Apply();
   else if(cmd=="revise")RoomSpaceRevision.Apply();
   else if(cmd=="inspect")Debug.Log("REVISION_INSPECT "+UnityEngine.Object.FindFirstObjectByType<BuildingPreview>().meshRoot.name);
  }catch(Exception e){Debug.LogException(e);}finally{busy=false;}
 }
}
