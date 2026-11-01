using UnityEngine;
public static class RoomRevisionBatch {
 public static void Run(){RoomAssembly.Apply();RoomSpaceRevision.Apply();Debug.Log("ROOM_REVISION_BATCH_SUCCESS");}
}
