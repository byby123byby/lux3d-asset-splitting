#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

// Opt-in integration check in the real scene; never runs during normal play.
public sealed class MirrorScareAudit : MonoBehaviour
{
    string output;
    MirrorScare scare;
    Camera cam;
    StreamWriter log;
    void Check(bool condition, string detail)
    {
        log.WriteLine((condition ? "PASS " : "FAIL ") + detail);
        log.Flush();
        if (!condition) throw new Exception("MIRROR_AUDIT_FAILED " + detail);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Environment.GetCommandLineArgs().Contains("-mirrorAudit")) new GameObject("Mirror integration audit").AddComponent<MirrorScareAudit>();
    }

    IEnumerator Start()
    {
        output = Environment.GetEnvironmentVariable("LUX_MIRROR_AUDIT_OUTPUT");
        if (string.IsNullOrEmpty(output)) output = Path.Combine(Application.dataPath, "../MirrorAudit");
        Directory.CreateDirectory(output);
        log = new StreamWriter(Path.Combine(output, "audit.txt"));
        Application.logMessageReceived += WatchErrors;
        yield return null;
        yield return null;
        scare = FindFirstObjectByType<MirrorScare>();
        Check(scare != null, "Mirror event exists in real scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        cam = scare.viewCamera;
        var preview = FindFirstObjectByType<BuildingPreview>();
        var survivor = FindFirstObjectByType<SurvivorWalkTest>();
        if (survivor)
        {
            // Position the actual character; leave camera/animation code enabled for lock/restore verification.
            var cc = survivor.GetComponent<CharacterController>();
            cc.enabled = false;
            survivor.transform.position = new Vector3(-2.45f, 3.12f, -1.28f);
            cc.enabled = true;
        }
        if (preview) { preview.SetMode(0); preview.SetView(3); }
        // Let the walk controller settle before aiming the click ray.
        for (int i = 0; i < 5; i++) yield return null;
        cam.transform.position = new Vector3(-2.46f, 4.52f, -.98f);
        cam.transform.LookAt(scare.mirror.position);
        var origin = cam.transform.position;
        var originalRotation = cam.transform.rotation;
        Physics.SyncTransforms();
        var ray = new Ray(origin, scare.mirror.position - origin);
        Check(!scare.TryInteract(new Ray(origin, Vector3.up)), "Unrelated click does not trigger");
        cam.transform.position = origin + Vector3.forward * 5;
        Check(!scare.TryInteract(new Ray(cam.transform.position, scare.mirror.position - cam.transform.position)), "Out-of-range click rejected");
        cam.transform.position = origin;
        var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blocker.transform.position = Vector3.Lerp(origin, scare.mirror.position, .5f);
        blocker.transform.localScale = Vector3.one * .2f;
        Physics.SyncTransforms();
        Check(!scare.TryInteract(ray), "Occluded mirror cannot be clicked through another object");
        DestroyImmediate(blocker);
        Physics.SyncTransforms();
        Capture("01-room-mirror");
        bool restoredPose = false;
        scare.onScareCompleted.AddListener(() => restoredPose = Vector3.Distance(cam.transform.position, origin) < .001f && Quaternion.Angle(cam.transform.rotation, originalRotation) < .01f);
        Check(scare.TryInteract(ray), "Visible mirror click starts event");
        Check(!scare.TryInteract(ray), "Repeated click is locked during event");
        Check(!preview || !preview.enabled, "Preview camera is locked");
        Check(!survivor || !survivor.enabled, "Walk camera and movement are locked");
        bool sawDrop = false, sawRaise = false, sawVideo = false, capturedLate = false;
        float deadline = Time.realtimeSinceStartup + 35;
        while (scare.Busy && Time.realtimeSinceStartup < deadline)
        {
            if (!sawDrop && scare.CurrentStage == MirrorScare.Stage.Dropping && scare.Flashlight.position.y < 3.5f)
            { sawDrop = true; Capture("02-flashlight-falling"); }
            if (!sawRaise && scare.CurrentStage == MirrorScare.Stage.Raising)
            { sawRaise = true; Capture("03-head-raising"); }
            if (!sawVideo && scare.CurrentStage == MirrorScare.Stage.Playing && scare.Player.time > .5)
            {
                sawVideo = true;
                SaveVideo("04-video-start");
                Check(sawDrop && sawRaise, "Flashlight drops and head raises before video");
                Check(scare.Player.width == 768 && scare.Player.height == 768, "Original 768-square video decodes");
                Check(!scare.Player.isLooping && scare.Player.audioTrackCount == 1, "One-shot playback with original audio track");
            }
            if (!capturedLate && scare.CurrentStage == MirrorScare.Stage.Playing && scare.Player.time > 4.65)
            { capturedLate = true; SaveVideo("05-video-face"); log.WriteLine("Decoded video frame=" + scare.Player.frame + " time=" + scare.Player.time); log.Flush(); }
            yield return null;
        }
        Check(sawVideo && capturedLate, "Playback reaches late jump-scare frames");
        Check(scare.CurrentStage == MirrorScare.Stage.Complete && scare.CompletedCount == 1, "Full video completes once");
        Check(!preview || preview.enabled, "Preview control restored");
        Check(!survivor || survivor.enabled, "Walk control restored");
        Check(restoredPose, "Camera pose restored before returning control");
        Check(!scare.TryInteract(ray), "Completed one-shot mirror rejects another trigger");
        Capture("06-return-to-room");
        if (!survivor)
        {
            // Independent instance exercises the real error recovery, without consuming the valid event.
            var failure = new GameObject("Media failure probe").AddComponent<MirrorScare>();
            failure.viewCamera = cam; failure.mirror = scare.mirror; failure.mirrorCollider = scare.mirrorCollider;
            failure.Player.Stop();
            failure.Player.url = new Uri(Path.Combine(Application.streamingAssetsPath, "intentionally-missing.mp4")).AbsoluteUri;
            failure.Player.Prepare();
            Check(failure.TryInteract(ray), "Media failure scenario starts through normal input path");
            deadline = Time.realtimeSinceStartup + 15;
            while (failure.Busy && Time.realtimeSinceStartup < deadline) yield return null;
            Check(failure.CurrentStage == MirrorScare.Stage.Idle && !string.IsNullOrEmpty(failure.LastError), "Missing video returns event to retryable idle");
            Check(preview.enabled && Vector3.Distance(cam.transform.position, origin) < .001f, "Missing video restores input and camera");
            Destroy(failure.gameObject);
        }
        log.WriteLine("MIRROR_AUDIT_COMPLETE"); log.Dispose(); log = null;
        Application.logMessageReceived -= WatchErrors;
        EditorApplication.Exit(0);
    }

    void Capture(string name)
    {
        var rt = RenderTexture.GetTemporary(1200, 800, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
        SaveTexture(rt, name);
        RenderTexture.ReleaseTemporary(rt);
        ScreenCapture.CaptureScreenshot(Path.Combine(output, name + "-screen.png"));
    }
    void SaveVideo(string name)
    {
        SaveTexture(scare.Player.targetTexture, name);
        ScreenCapture.CaptureScreenshot(Path.Combine(output, name + "-screen.png"));
    }
    void SaveTexture(RenderTexture rt, string name)
    {
        var old = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(output, name + ".png"), t.EncodeToPNG());
        RenderTexture.active = old; Destroy(t);
    }
    void WatchErrors(string message, string stack, LogType type)
    {
        if (type != LogType.Exception) return;
        log?.WriteLine("EXCEPTION " + message + "\n" + stack); log?.Flush();
        EditorApplication.Exit(1);
    }
}
#endif
