using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Video;

// Temporary room-202 integration. Replace the borrowed mirror/torch art independently of the event.
[DefaultExecutionOrder(-100)]
public sealed class MirrorScare : MonoBehaviour
{
    public enum Stage { Idle, Dropping, Raising, WaitingForVideo, Playing, Complete }
    public Camera viewCamera;
    public Transform mirror;
    public Collider mirrorCollider;
    public float interactionDistance = 3f;
    public string videoFile = "MirrorScare.mp4";
    public UnityEvent onScareCompleted = new UnityEvent(); // Future sanity system: no invented damage value.
    public Stage CurrentStage { get; private set; }
    public string LastError { get; private set; }
    public VideoPlayer Player { get; private set; }
    public Transform Flashlight => flashlight;
    public bool Busy => CurrentStage != Stage.Idle && CurrentStage != Stage.Complete;
    public int CompletedCount { get; private set; }

    Transform flashlight;
    Light beam;
    RenderTexture videoTexture;
    readonly List<Behaviour> paused = new List<Behaviour>();
    Vector3 savedPosition;
    Quaternion savedRotation;
    float savedFov;
    CursorLockMode savedCursor;
    bool savedCursorVisible, acquired, ended, receivedFrame, showVideo;
    Coroutine sequence;
    float errorUntil;
    Material torchMaterial, lensMaterial;

    void Awake()
    {
        if (!viewCamera) viewCamera = Camera.main;
        var audio = gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0;
        Player = gameObject.AddComponent<VideoPlayer>();
        Player.playOnAwake = false;
        Player.isLooping = false;
        Player.waitForFirstFrame = true;
        Player.skipOnDrop = false;
        Player.source = VideoSource.Url;
        Player.url = new Uri(Path.Combine(Application.streamingAssetsPath, videoFile)).AbsoluteUri;
        Player.renderMode = VideoRenderMode.RenderTexture;
        videoTexture = new RenderTexture(768, 768, 0, RenderTextureFormat.ARGB32);
        videoTexture.Create();
        Player.targetTexture = videoTexture;
        Player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        Player.controlledAudioTrackCount = 1;
        Player.EnableAudioTrack(0, true);
        Player.SetTargetAudioSource(0, audio);
        Player.sendFrameReadyEvents = true;
        Player.frameReady += OnFrame;
        Player.loopPointReached += OnEnd;
        Player.errorReceived += OnError;
        Player.Prepare();
        CreateTemporaryFlashlight();
    }

    void OnFrame(VideoPlayer p, long frame) { receivedFrame = true; }
    void OnEnd(VideoPlayer p) { ended = true; }
    void OnError(VideoPlayer p, string message) { LastError = message; Debug.LogWarning("MIRROR_VIDEO_ERROR " + message); }

    void CreateTemporaryFlashlight()
    {
        flashlight = new GameObject("Temporary handheld flashlight").transform;
        torchMaterial = new Material(Shader.Find("Standard")) { color = new Color(.09f, .105f, .10f) };
        lensMaterial = new Material(Shader.Find("Standard")) { color = new Color(.8f, .88f, .74f) };
        foreach (var spec in new[] { ("Body", .035f, .16f, 0f), ("Head", .055f, .05f, .10f), ("Lens", .047f, .006f, .128f) })
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = spec.Item1;
            part.transform.SetParent(flashlight, false);
            part.transform.localPosition = new Vector3(0, 0, spec.Item4);
            part.transform.localRotation = Quaternion.Euler(90, 0, 0);
            part.transform.localScale = new Vector3(spec.Item2 * 2, spec.Item3 * .5f, spec.Item2 * 2);
            part.GetComponent<Renderer>().sharedMaterial = spec.Item1 == "Lens" ? lensMaterial : torchMaterial;
            Destroy(part.GetComponent<Collider>());
        }
        beam = new GameObject("Flashlight beam").AddComponent<Light>();
        beam.transform.SetParent(flashlight, false);
        beam.transform.localPosition = new Vector3(0, 0, .14f);
        beam.type = LightType.Spot;
        beam.spotAngle = 48;
        beam.range = 5;
        beam.intensity = 2.5f;
        beam.color = new Color(.93f, .96f, .8f);
        ResetFlashlight();
    }

    void ResetFlashlight()
    {
        if (!flashlight || !viewCamera) return;
        flashlight.SetParent(viewCamera.transform, false);
        flashlight.localPosition = new Vector3(.24f, -.20f, .42f);
        flashlight.localRotation = Quaternion.Euler(-8, -7, -12);
        beam.enabled = true;
        flashlight.gameObject.SetActive(false);
    }

    bool InRoom()
    {
        if (!viewCamera || !mirror) return false;
        var p = viewCamera.transform.position;
        return Mathf.Abs(p.y - 4.5f) < 1.5f && Vector3.Distance(p, mirror.position) < 3.6f;
    }

    void Update()
    {
        if (!Busy && CurrentStage == Stage.Idle && flashlight) flashlight.gameObject.SetActive(InRoom());
        if (CurrentStage == Stage.Idle && viewCamera && Input.GetMouseButtonDown(0))
        {
            // Keep the existing preview menu clicks out of the world interaction.
            float scale = Mathf.Max(1, Screen.height / 900f);
            if (Input.mousePosition.x < 250 * scale && Input.mousePosition.y > Screen.height - 500 * scale) return;
            TryInteract(viewCamera.ScreenPointToRay(Input.mousePosition));
        }
    }

    // Input and audit share the same distance + first-hit visibility check.
    public bool TryInteract(Ray ray)
    {
        if (CurrentStage != Stage.Idle || !viewCamera || !mirrorCollider) return false;
        if (Vector3.Distance(ray.origin, viewCamera.transform.position) > .1f) return false;
        if (!Physics.Raycast(ray, out var hit, interactionDistance, ~0, QueryTriggerInteraction.Collide)) return false;
        if (hit.collider != mirrorCollider) return false;
        LastError = null;
        if (!Player.isPrepared) Player.Prepare();
        sequence = StartCoroutine(PlaySequence());
        return true;
    }

    void AcquireCamera()
    {
        savedPosition = viewCamera.transform.position;
        savedRotation = viewCamera.transform.rotation;
        savedFov = viewCamera.fieldOfView;
        savedCursor = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if ((b is BuildingPreview || b is SurvivorWalkTest) && b.enabled) { paused.Add(b); b.enabled = false; }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        acquired = true;
    }

    IEnumerator PlaySequence()
    {
        CurrentStage = Stage.Dropping;
        AcquireCamera();
        flashlight.gameObject.SetActive(true);
        flashlight.SetParent(null, true);
        Vector3 start = flashlight.position;
        Quaternion rotation = flashlight.rotation;
        // Room-202 floor is y=3.08. Place the body above the floor, independent of frame rate.
        Vector3 landing = new Vector3(start.x, 3.145f, start.z + .12f);
        Quaternion down = Quaternion.LookRotation(landing - savedPosition, Vector3.up);
        for (float t = 0; t < .68f; t += Time.unscaledDeltaTime)
        {
            float u = Mathf.Clamp01(t / .68f);
            flashlight.position = Vector3.Lerp(start, landing, u * u);
            flashlight.rotation = rotation * Quaternion.Euler(100 * u, 0, 120 * u);
            viewCamera.transform.rotation = Quaternion.Slerp(savedRotation, down, Mathf.SmoothStep(0, 1, u));
            yield return null;
        }
        flashlight.position = landing;
        beam.enabled = false;
        yield return new WaitForSecondsRealtime(.18f);
        CurrentStage = Stage.Raising;
        Quaternion up = Quaternion.LookRotation(mirror.position - savedPosition, Vector3.up);
        var from = viewCamera.transform.rotation;
        for (float t = 0; t < .60f; t += Time.unscaledDeltaTime)
        {
            viewCamera.transform.rotation = Quaternion.Slerp(from, up, Mathf.SmoothStep(0, 1, t / .60f));
            yield return null;
        }
        viewCamera.transform.rotation = up;
        CurrentStage = Stage.WaitingForVideo;
        float deadline = Time.realtimeSinceStartup + 8;
        while (!Player.isPrepared && LastError == null && Time.realtimeSinceStartup < deadline) yield return null;
        if (!Player.isPrepared || LastError != null) { Fail(LastError ?? "Video preparation timed out"); yield break; }
        ended = receivedFrame = false;
        Player.Play();
        deadline = Time.realtimeSinceStartup + 4;
        while (!receivedFrame && !ended && LastError == null && Time.realtimeSinceStartup < deadline) yield return null;
        if (!receivedFrame || LastError != null) { Fail(LastError ?? "Video did not produce a frame"); yield break; }
        showVideo = true;
        CurrentStage = Stage.Playing;
        Debug.Log("MIRROR_VIDEO_STARTED " + Player.width + "x" + Player.height);
        deadline = Time.realtimeSinceStartup + 15;
        while (!ended && LastError == null && Time.realtimeSinceStartup < deadline) yield return null;
        if (!ended || LastError != null) { Fail(LastError ?? "Video playback timed out"); yield break; }
        showVideo = false;
        Player.Stop();
        CurrentStage = Stage.Complete;
        CompletedCount++;
        ReleaseCamera();
        sequence = null;
        Debug.Log("MIRROR_SCARE_COMPLETE");
        onScareCompleted.Invoke();
    }

    void Fail(string message)
    {
        LastError = message;
        errorUntil = Time.unscaledTime + 5;
        showVideo = false;
        Player.Stop();
        ReleaseCamera();
        ResetFlashlight();
        CurrentStage = Stage.Idle; // Retry is allowed after a media failure.
        sequence = null;
        Debug.LogWarning("MIRROR_SCARE_RECOVERED " + message);
    }

    void ReleaseCamera()
    {
        if (!acquired) return;
        viewCamera.transform.SetPositionAndRotation(savedPosition, savedRotation);
        viewCamera.fieldOfView = savedFov;
        Cursor.lockState = savedCursor;
        Cursor.visible = savedCursorVisible;
        foreach (var b in paused) if (b) b.enabled = true;
        paused.Clear();
        acquired = false;
    }

    void OnGUI()
    {
        if (showVideo)
        {
            GUI.depth = -1000;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), videoTexture, ScaleMode.ScaleToFit, false);
        }
        else if (!Busy && InRoom())
        {
            GUI.matrix = Matrix4x4.identity;
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
            string message = Time.unscaledTime < errorUntil ? "视频暂时无法播放，可再次点击镜子重试" :
                CurrentStage == Stage.Complete ? "镜子事件已完成" : "点击洗手池上方的镜子";
            GUI.Box(new Rect(Screen.width / 2 - 180, Screen.height - 58, 360, 36), message, style);
        }
    }

    void OnDisable()
    {
        if (sequence != null) { StopCoroutine(sequence); sequence = null; }
        if (Player) Player.Stop();
        showVideo = false;
        ReleaseCamera();
        if (Busy) { CurrentStage = Stage.Idle; ResetFlashlight(); }
    }
    void OnDestroy()
    {
        if (flashlight) Destroy(flashlight.gameObject);
        if (videoTexture) { videoTexture.Release(); Destroy(videoTexture); }
        if (torchMaterial) Destroy(torchMaterial);
        if (lensMaterial) Destroy(lensMaterial);
    }
}
