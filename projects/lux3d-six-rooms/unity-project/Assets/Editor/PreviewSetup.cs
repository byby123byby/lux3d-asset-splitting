using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using GaussianSplatting.Runtime;
using GaussianSplatting.Editor;

public class PreviewSetup
{
    [Serializable] public class MatSpec {public string name;public float[] color;public float metallic,roughness,normalScale;public string @base,metal,normal;}
    [Serializable] public class MatList {public MatSpec[] materials;}
    static string Project => Directory.GetParent(Application.dataPath).FullName;
    static string Work => Path.GetFullPath(Path.Combine(Project,"../../work/unity-preview"));
    [MenuItem("LUX/Build Preview Scene")]
    public static void Build()
    {
        PlayerSettings.productName="LUX Main Building";
        PlayerSettings.companyName="ALLEY";
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.runInBackground=true;
        QualitySettings.antiAliasing=0;
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance=50;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        var importer=AssetImporter.GetAtPath("Assets/Building/MainBuilding.fbx") as ModelImporter;
        importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        importer.globalScale=1;importer.useFileScale=true;
        importer.isReadable=true;importer.importCameras=false;importer.importLights=false;
        importer.SaveAndReimport();
        var matSpecs=JsonUtility.FromJson<MatList>(File.ReadAllText("Assets/Building/materials.json"));
        Directory.CreateDirectory("Assets/Building/Materials");
        var mats=matSpecs.materials.ToDictionary(s=>s.name,s=>CreateMat(s));
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Building/MainBuilding.fbx"));model.name="LUX Main Building - corrected mesh";
        foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>m && mats.ContainsKey(m.name)?mats[m.name]:m).ToArray();
        var renderers=model.GetComponentsInChildren<MeshRenderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        var floor=renderers.FirstOrDefault(r=>r.name.Contains("101") && r.name.ToLower().Contains("floor"));
        Debug.Log("LUX_IMPORT_BOUNDS "+bounds+" FLOOR101="+(floor?floor.bounds.ToString():"none"));
        foreach(var r in renderers)Debug.Log("LUX_MESH "+r.name+" "+r.bounds.center);
        float axisX=floor?(Mathf.Sign(floor.bounds.center.x)==-1?1:-1):-1;
        var camObj=new GameObject("Main Camera");var cam=camObj.AddComponent<Camera>();camObj.tag="MainCamera";
        cam.nearClipPlane=.035f;cam.farClipPlane=150;cam.fieldOfView=42;cam.allowHDR=true;cam.allowMSAA=false;cam.backgroundColor=new Color(.105f,.13f,.145f);cam.clearFlags=CameraClearFlags.SolidColor;cam.depthTextureMode=DepthTextureMode.Depth;
        camObj.AddComponent<AudioListener>();
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.64f,.68f,.70f);RenderSettings.ambientEquatorColor=new Color(.40f,.43f,.43f);RenderSettings.ambientGroundColor=new Color(.27f,.25f,.23f);RenderSettings.ambientIntensity=1;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.69f,.71f);var sh=new SphericalHarmonicsL2();sh.AddAmbientLight(new Color(.65f,.69f,.71f));RenderSettings.ambientProbe=sh;
        var sun=new GameObject("Preview daylight").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.color=new Color(1,.92f,.81f);sun.transform.rotation=Quaternion.Euler(45,-145,0);sun.shadows=LightShadows.Soft;sun.shadowBias=.025f;
        var fill=new GameObject("Preview fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.32f;fill.color=new Color(.75f,.86f,1);fill.transform.rotation=Quaternion.Euler(20,140,0);fill.shadows=LightShadows.None;
        var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Preview ground (not building)";ground.transform.position=new Vector3(0,-.025f,0);ground.transform.localScale=Vector3.one*3;
        var groundMat=new Material(Shader.Find("Standard"));groundMat.color=new Color(.15f,.175f,.175f);groundMat.SetFloat("_Glossiness",.05f);AssetDatabase.CreateAsset(groundMat,"Assets/Building/Materials/PreviewGround.mat");ground.GetComponent<Renderer>().sharedMaterial=groundMat;
        var go=new GameObject("Preview controls");var control=go.AddComponent<BuildingPreview>();control.meshRoot=model;control.viewCamera=cam;control.axisX=axisX;control.SetView(-1);
        control.gaussianFull=CreateGaussian("LUX-Full",axisX);control.gaussianExterior=CreateGaussian("LUX-Exterior",axisX);control.SetMode(0);
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/MainBuilding.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/MainBuilding.unity",true)};
        AssetDatabase.SaveAssets();
        var sv=SceneView.lastActiveSceneView;if(sv){sv.LookAt(new Vector3(0,5.2f,0),cam.transform.rotation,18);sv.sceneLighting=true;}
        CaptureAll();
        File.WriteAllText(Path.Combine(Project,"unity-import-report.json"),JsonUtility.ToJson(new Report{meshObjects=renderers.Length,triangles=renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),bounds=bounds.ToString(),axisX=axisX,gaussianFull=control.gaussianFull.GetComponent<GaussianSplatRenderer>().m_Asset.splatCount,gaussianExterior=control.gaussianExterior.GetComponent<GaussianSplatRenderer>().m_Asset.splatCount},true));
        Debug.Log("LUX_UNITY_SETUP_COMPLETE");
    }
    [Serializable]class Report {public int meshObjects,triangles,gaussianFull,gaussianExterior;public float axisX;public string bounds;}
    static Material CreateMat(MatSpec s)
    {
        var m=new Material(Shader.Find("Standard")){name=s.name};m.color=new Color(s.color[0],s.color[1],s.color[2],s.color[3]);m.SetFloat("_Metallic",s.metallic);m.SetFloat("_Glossiness",1-s.roughness);
        if(!string.IsNullOrEmpty(s.@base))m.SetTexture("_MainTex",ImportTex(s.@base,false,false));
        if(!string.IsNullOrEmpty(s.metal)){m.SetTexture("_MetallicGlossMap",ImportTex(s.metal,false,true));m.EnableKeyword("_METALLICGLOSSMAP");m.SetFloat("_GlossMapScale",1);}
        if(!string.IsNullOrEmpty(s.normal)){m.SetTexture("_BumpMap",ImportTex(s.normal,true,true));m.SetFloat("_BumpScale",s.normalScale);m.EnableKeyword("_NORMALMAP");}
        AssetDatabase.CreateAsset(m,"Assets/Building/Materials/"+s.name+".mat");return m;
    }
    static Texture2D ImportTex(string path,bool normal,bool linear)
    {var t=(TextureImporter)AssetImporter.GetAtPath(path);t.sRGBTexture=!linear;t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.Uncompressed;t.anisoLevel=8;t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
    static GameObject CreateGaussian(string name,float axisX)
    {
        var assetPath="Assets/GaussianAssets/"+name+".asset";
        var asset=AssetDatabase.LoadAssetAtPath<GaussianSplatAsset>(assetPath);
        if(!asset)
        {
            var creator=ScriptableObject.CreateInstance<GaussianSplatAssetCreator>();var typ=creator.GetType();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typ.GetField("m_InputFile",flags).SetValue(creator,Path.Combine(Work,name+".ply"));typ.GetField("m_OutputFolder",flags).SetValue(creator,"Assets/GaussianAssets");
            var q=typ.GetField("m_Quality",flags);q.SetValue(creator,Enum.ToObject(q.FieldType,1));typ.GetMethod("ApplyQualityLevel",flags).Invoke(creator,null);typ.GetMethod("CreateAsset",flags).Invoke(creator,null);
            UnityEngine.Object.DestroyImmediate(creator);asset=AssetDatabase.LoadAssetAtPath<GaussianSplatAsset>(assetPath);
        }
        if(!asset)throw new Exception("Gaussian import failed: "+name);
        var go=new GameObject(name);go.SetActive(false);go.transform.position=new Vector3(0,5.5f,0);
        // Raw PLY axes: X right, Y down, Z back. Match native FBX's handedness.
        go.transform.localScale=new Vector3(16.6686907f*axisX,-16.294991f,-16.1713667f);
        var gs=go.AddComponent<GaussianSplatRenderer>();gs.m_Asset=asset;gs.m_SHOrder=0;
        const string shaders="Packages/org.nesnausk.gaussian-splatting/Shaders/";
        gs.m_ShaderSplats=AssetDatabase.LoadAssetAtPath<Shader>(shaders+"RenderGaussianSplats.shader");gs.m_ShaderComposite=AssetDatabase.LoadAssetAtPath<Shader>(shaders+"GaussianComposite.shader");gs.m_ShaderDebugPoints=AssetDatabase.LoadAssetAtPath<Shader>(shaders+"GaussianDebugRenderPoints.shader");gs.m_ShaderDebugBoxes=AssetDatabase.LoadAssetAtPath<Shader>(shaders+"GaussianDebugRenderBoxes.shader");gs.m_CSSplatUtilities=AssetDatabase.LoadAssetAtPath<ComputeShader>(shaders+"SplatUtilities.compute");return go;
    }
    [MenuItem("LUX/Capture All Views")]
    public static void CaptureAll()
    {
        var c=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
        c.SetMode(0);c.SetView(-1);Capture(c.viewCamera,"01-unity-exterior");
        for(int i=0;i<6;i++){c.SetView(i);Capture(c.viewCamera,$"{i+2:00}-unity-room-{new[]{101,102,201,202,301,302}[i]}");}
        c.SetView(-1);c.SetMode(1);Capture(c.viewCamera,"08-unity-gaussian");c.SetMode(2);Capture(c.viewCamera,"09-unity-hybrid");c.SetMode(0);
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveOpenScenes();
    }
    static void Capture(Camera c,string name)
    {
        var rt=RenderTexture.GetTemporary(1600,1000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);c.targetTexture=rt;
        c.Render();c.Render();RenderTexture.active=rt;var im=new Texture2D(1600,1000,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,1600,1000),0,0);im.Apply();
        Directory.CreateDirectory(Path.Combine(Project,"PreviewCaptures"));File.WriteAllBytes(Path.Combine(Project,"PreviewCaptures",name+".png"),im.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(im);
    }
    [MenuItem("LUX/Open and Play")]
    public static void OpenAndPlay(){EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");EditorApplication.isPlaying=true;EditorApplication.delayCall+=()=>{var t=typeof(Editor).Assembly.GetType("UnityEditor.GameView");var w=EditorWindow.GetWindow(t);w.Show();w.Focus();w.maximized=true;};}
}
