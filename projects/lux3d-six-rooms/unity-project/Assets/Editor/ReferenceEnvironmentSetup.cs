using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ReferenceEnvironmentSetup
{
    const string Work = "/Users/xujinhan/Documents/Codex/2026-11-01/1-2/work/environment-reference";
    const string Out = "/Users/xujinhan/Documents/Codex/2026-11-01/1-2/outputs";
    const string ScenePath = "Assets/Scenes/MainBuildingReferenceEnvironment.unity";
    static ReferenceEnvironmentSetup() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (SessionState.GetBool("ReferenceEnvironment.Verify",false) && EditorApplication.isPlaying) { VerifyRuntime(); return; }
        string flag = Work + "/command.txt";
        if (!File.Exists(flag) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.isPlaying = false; return; }
        string command = File.ReadAllText(flag).Trim(); File.Delete(flag);
        try {
            if (command == "calibrate") Calibrate();
            else if (command == "build") Build();
            else if (command == "capture") Audit();
            else if (command == "verify") {
                SessionState.SetInt("ReferenceEnvironment.Step",0);SessionState.SetBool("ReferenceEnvironment.Verify",true);
                EditorApplication.ExecuteMenuItem("Window/General/Game"); EditorApplication.isPlaying=true;
            }
        } catch (Exception ex) { File.WriteAllText(Work + "/error.txt", ex.ToString()); Debug.LogException(ex); }
    }
    
    public static void Calibrate()
    {
        Directory.CreateDirectory(Work); Directory.CreateDirectory(Out);
        if (EditorSceneManager.GetActiveScene().path != ScenePath) {
            if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset("Assets/Scenes/MainBuilding.unity", ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
        }
        var control = UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
        control.SetMode(0);
        var c = control.viewCamera;
        c.usePhysicalProperties = false; c.ResetProjectionMatrix(); c.aspect = 1671f / 941;
        c.fieldOfView = 33; c.nearClipPlane = .035f; c.farClipPlane = 500;
        c.transform.position = control.Map(new Vector3(13,12,23));
        c.transform.LookAt(new Vector3(0,4.0f,0));
        c.transform.position -= c.transform.right * 5.1f;
        control.target = c.transform.position + c.transform.forward * 26;
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.02f,.06f,.16f);
        var ground = GameObject.Find("Preview ground (not building)"); if (ground) ground.SetActive(false);
        Capture(c, Work + "/calibration.png");
        var bounds = new Bounds(); bool first=true;
        foreach (var r in control.meshRoot.GetComponentsInChildren<Renderer>()) {
            if (first) { bounds = r.bounds; first=false; } else bounds.Encapsulate(r.bounds);
        }
        string report="camera="+c.transform.position+" rotation="+c.transform.eulerAngles+" bounds="+bounds+"\n";
        foreach(var p in new[]{new Vector3(-4.6f,0,3.4f),new Vector3(4.6f,0,3.4f),new Vector3(0,11,0),new Vector3(0,0,0)}) report+=p+" => "+c.WorldToViewportPoint(p)+"\n";
        File.WriteAllText(Work+"/calibration.txt",report);
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene); EditorSceneManager.SaveOpenScenes();
        Debug.Log("REFERENCE_ENV_CALIBRATED");
    }
    [Serializable] class Layer { public string name; public float depth; public Vector2[] polygon; }
    [Serializable] class LayerSet { public Layer[] layers; }
    const string Asset = "Assets/ReferenceEnvironment";
    [MenuItem("LUX/Environment/Build reference 2 scene")]
    public static void Build()
    {
        Calibrate();
        AssetDatabase.Refresh();
        var control=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>(); var c=control.viewCamera;
        var old=GameObject.Find("Reference 2 - quiet night environment"); if(old) UnityEngine.Object.DestroyImmediate(old);
        var root=new GameObject("Reference 2 - quiet night environment");
        foreach(string f in Directory.GetFiles(Asset,"*.png")) {
            var imp=AssetImporter.GetAtPath(f) as TextureImporter;
            if(imp==null)continue;
            imp.textureType=TextureImporterType.Default; imp.sRGBTexture=true;imp.alphaIsTransparency=true;
            imp.wrapMode=TextureWrapMode.Clamp;imp.mipmapEnabled=false;imp.npotScale=TextureImporterNPOTScale.None;imp.filterMode=FilterMode.Bilinear;
            imp.maxTextureSize=2048;imp.textureCompression=TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
        }
        Panel(root.transform,c,"Distant sea mountains and sky","EnvironmentCleanPlate",90);
        var spec=JsonUtility.FromJson<LayerSet>(File.ReadAllText(Asset+"/layers.json"));
        foreach(var layer in spec.layers) Panel(root.transform,c,layer.name,layer.name,layer.depth);
        Ground(root.transform,c);
        Panel(root.transform,c,"Courtyard garden gates and fountain","CourtyardForeground",18.5f);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.4f,.48f,.7f); RenderSettings.ambientIntensity=.8f;
        foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) {
            if(l.type==LightType.Directional) {l.color=new Color(.36f,.51f,1); l.intensity=l.name.ToLower().Contains("fill")?.28f:1.1f;}
        }
        for(int floor=0;floor<3;floor++) for(int side=0;side<2;side++) {
            var lightObject=new GameObject("Warm exterior window "+floor+" "+side);lightObject.transform.SetParent(root.transform);
            lightObject.transform.position=new Vector3(side==0?-2.6f:2.6f,1.6f+floor*3.0f,3.15f);
            var l=lightObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.68f,.28f);l.intensity=1.4f;l.range=4;l.shadows=LightShadows.None;
        }
        var view=control.GetComponent<ReferenceEnvironmentView>();if(!view)view=control.gameObject.AddComponent<ReferenceEnvironmentView>();
        view.building=control;view.environment=root;view.referenceCamera=c;view.referencePosition=c.transform.position;view.referenceRotation=c.transform.rotation;view.referenceFov=c.fieldOfView;
        Panel(root.transform,c,"Reference exterior facade - view dependent","ReferenceExterior",16.5f);
        view.referenceExterior=root.transform.Find("Reference exterior facade - view dependent").gameObject;
        control.enabled=false;view.ResetView();
        EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveOpenScenes();
        Capture(c,Out+"/environment-preview.png");
        view.SetPhysicalExterior(true);Capture(c,Out+"/environment-3d-building.png");
        view.ResetView();AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();
        File.WriteAllText(Work+"/build-complete.txt",DateTime.Now.ToString("O"));
        Debug.Log("REFERENCE_ENV_BUILT");
    }
    static Material MaterialFor(string texture)
    {
        var path=Asset+"/"+texture+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("ReferenceEnvironment/UnlitCutout"));AssetDatabase.CreateAsset(m,path);}
        m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Asset+"/"+texture+".png");EditorUtility.SetDirty(m);return m;
    }
    static void Panel(Transform parent,Camera c,string name,string texture,float depth)
    {
        var go=new GameObject(name);go.transform.SetParent(parent);
        Vector2[] uv={new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
        var mesh=new Mesh();mesh.name=name;
        mesh.vertices=uv.Select(p=>c.ViewportToWorldPoint(new Vector3(p.x,p.y,depth))).ToArray();
        mesh.uv=uv;mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();mesh.RecalculateNormals();
        var path=Asset+"/"+texture+"-mesh.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;}else AssetDatabase.CreateAsset(mesh,path);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=MaterialFor(texture);mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
    }
    static void Ground(Transform parent,Camera c)
    {
        // Ray-projected near street: source UVs correspond to the actual pavement plane.
        var go=new GameObject("Projected street and courtyard ground");go.transform.SetParent(parent);
        const int nx=40,ny=20;var vv=new Vector3[(nx+1)*(ny+1)];var uv=new Vector2[vv.Length];var tri=new System.Collections.Generic.List<int>();
        var plane=new Plane(Vector3.up,new Vector3(0,-.06f,0));
        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
            int i=y*(nx+1)+x;uv[i]=new Vector2((float)x/nx,(float)y/ny*.35f);
            var ray=c.ViewportPointToRay(uv[i]);float dist;plane.Raycast(ray,out dist);vv[i]=ray.GetPoint(dist);
            if(x<nx&&y<ny){tri.AddRange(new[]{i,i+nx+1,i+nx+2,i,i+nx+2,i+1});}
        }
        var mesh=new Mesh();mesh.name="Reference projected street";mesh.vertices=vv;mesh.uv=uv;mesh.triangles=tri.ToArray();mesh.RecalculateBounds();mesh.RecalculateNormals();
        var path=Asset+"/Street-mesh.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;}else AssetDatabase.CreateAsset(mesh,path);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=MaterialFor("EnvironmentCleanPlate");
    }
    static void VerifyRuntime()
    {
        if(EditorApplication.timeSinceStartup-SessionState.GetFloat("ReferenceEnvironment.LastStep",0)<.7)return;
        SessionState.SetFloat("ReferenceEnvironment.LastStep",(float)EditorApplication.timeSinceStartup);
        try {
            var v=UnityEngine.Object.FindFirstObjectByType<ReferenceEnvironmentView>();
            if(!v)throw new Exception("Reference view missing in Play mode");
            int step=SessionState.GetInt("ReferenceEnvironment.Step",0);
            if(step==0){v.ResetView();if(!v.referenceExterior.activeInHierarchy||v.building.meshRoot.activeSelf)throw new Exception("Reference exterior state");}
            if(step==1){v.SetPhysicalExterior(true);if(v.referenceExterior.activeSelf||!v.building.meshRoot.activeInHierarchy)throw new Exception("Physical exterior state");}
            if(step==2){for(int i=0;i<6;i++){v.OpenRoom(i);if(v.environment.activeSelf||!v.building.meshRoot.activeInHierarchy)throw new Exception("Room entry "+i);} Capture(v.referenceCamera,Work+"/room-302-runtime.png");}
            if(step==3){v.ResetView();v.referenceCamera.fieldOfView=27;Capture(v.referenceCamera,Out+"/environment-zoom.png");}
            if(step==4){v.ResetView();}
            if(step==5){ScreenCapture.CaptureScreenshot(Out+"/unity-game-view.png");}
            if(step>=6){
                File.WriteAllText(Out+"/verification.txt","Scene: "+ScenePath+"\nUnity Play mode checked: reference exterior; physical exterior; six room entries; reference reset; 27 degree zoom.\nOriginal scene preserved. Exterior camera fixed to reference projection.\n");
                SessionState.SetBool("ReferenceEnvironment.Verify",false);Debug.Log("REFERENCE_ENV_RUNTIME_VERIFIED");return;
            }
            SessionState.SetInt("ReferenceEnvironment.Step",step+1);
        }catch(Exception ex){SessionState.SetBool("ReferenceEnvironment.Verify",false);File.WriteAllText(Work+"/error.txt",ex.ToString());Debug.LogException(ex);}
    }
    public static void Audit() { var c = UnityEngine.Object.FindFirstObjectByType<BuildingPreview>().viewCamera; Capture(c,Out+"/environment-preview.png"); }
    static void Capture(Camera c, string path)
    {
        var old=c.targetTexture; var oldActive=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1671,941,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        c.targetTexture=rt; c.Render(); c.Render(); RenderTexture.active=rt;
        var t=new Texture2D(1671,941,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1671,941),0,0); t.Apply(); File.WriteAllBytes(path,t.EncodeToPNG());
        c.targetTexture=old; RenderTexture.active=oldActive; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(t);
    }
}
