using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RoomAssembly
{
    [Serializable] public class RoomSpec
    {
        public int id;
        public string model;
        public float[] cameraBlender, targetBlender;
        public float fieldOfView = 80;
    }
    [Serializable] public class RoomReport
    {
        public int room, renderers, triangles;
        public string bounds;
        public string[] missingMaterials;
    }
    [Serializable] public class Reports { public RoomReport[] rooms; }
    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../room-assembly-unity"));

    [MenuItem("LUX/Assemble Available Rooms")]
    public static void Apply() => ApplyRooms(new[] {102,201,202,301,302});
    [MenuItem("LUX/Assemble Bedroom 301")]
    public static void ApplyBedroom() => ApplyRooms(new[] {301});
    static void ApplyRooms(int[] selectedRooms)
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play before room assembly");
        EditorSceneManager.OpenScene("Assets/Scenes/MainBuilding.unity");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var controller = UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
        if (!controller || !controller.meshRoot) throw new Exception("Building preview missing");
        Directory.CreateDirectory(Output);
        string reportPath=Path.Combine(Output,"unity-room-report.json");
        var reports=File.Exists(reportPath)?JsonUtility.FromJson<Reports>(File.ReadAllText(reportPath)).rooms.ToList():new List<RoomReport>();
        controller.SetView(0);
        Capture(controller.viewCamera, "room-101");
        var roomViews = controller.assembledRoomViews.ToList();
        foreach (int id in selectedRooms)
        {
            string folder = "Assets/Room" + id;
            if (!File.Exists(folder + "/room.json")) continue;
            var spec = JsonUtility.FromJson<RoomSpec>(File.ReadAllText(folder + "/room.json"));
            if (spec.id != id) throw new Exception("Room ID mismatch: " + id);
            var list = JsonUtility.FromJson<PreviewSetup.MatList>(File.ReadAllText(folder + "/materials.json"));
            Directory.CreateDirectory(folder + "/Materials");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var materials = new Dictionary<string, Material>();
            foreach (var s in list.materials)
            {
                string path = folder + "/Materials/" + s.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool fresh = !mat;
                if (fresh) mat = new Material(Shader.Find("Standard")) {name = s.name};
                mat.color = new Color(s.color[0], s.color[1], s.color[2], s.color[3]);
                mat.SetFloat("_Metallic", s.metallic);
                mat.SetFloat("_Glossiness", 1 - s.roughness);
                foreach (var p in new[] {(s.@base, "_MainTex", false, false), (s.normal, "_BumpMap", true, true), (s.metal, "_MetallicGlossMap", false, true)})
                {
                    if (string.IsNullOrEmpty(p.Item1)) continue;
                    AssetDatabase.ImportAsset(p.Item1, ImportAssetOptions.ForceSynchronousImport);
                    var ti = AssetImporter.GetAtPath(p.Item1) as TextureImporter;
                    if (!ti) throw new Exception("Texture importer missing: " + p.Item1);
                    var wantedType=p.Item3 ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    if(ti.textureType!=wantedType || ti.sRGBTexture!=!p.Item4 || ti.maxTextureSize!=4096 || ti.textureCompression!=TextureImporterCompression.Uncompressed || ti.anisoLevel!=8) {
                        ti.textureType=wantedType;ti.sRGBTexture=!p.Item4;ti.maxTextureSize=4096;
                        ti.textureCompression=TextureImporterCompression.Uncompressed;ti.anisoLevel=8;ti.SaveAndReimport();
                    }
                    mat.SetTexture(p.Item2, AssetDatabase.LoadAssetAtPath<Texture2D>(p.Item1));
                }
                if (!string.IsNullOrEmpty(s.normal)) {mat.SetFloat("_BumpScale", s.normalScale);mat.EnableKeyword("_NORMALMAP");}
                if (!string.IsNullOrEmpty(s.metal)) {mat.SetFloat("_GlossMapScale", 1);mat.EnableKeyword("_METALLICGLOSSMAP");}
                if (fresh) AssetDatabase.CreateAsset(mat, path); else EditorUtility.SetDirty(mat);
                materials.Add(s.name, mat);
            }
            string fbx = folder + "/" + spec.model;
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (!importer) throw new Exception("FBX importer missing: " + fbx);
            if(importer.globalScale!=1 || !importer.useFileScale || importer.importCameras || importer.importLights || !importer.isReadable || importer.materialImportMode!=ModelImporterMaterialImportMode.ImportStandard) {
                importer.globalScale=1;importer.useFileScale=true;importer.importCameras=false;importer.importLights=false;importer.isReadable=true;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.SaveAndReimport();
            }
            string rootName = "Room " + id + " - repository assembly";
            var old = controller.meshRoot.transform.Find(rootName);
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            model.name = rootName;
            model.transform.SetParent(controller.meshRoot.transform, false);
            var missing = new HashSet<string>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => {
                    string name = m ? m.name : "<null>";
                    if (materials.TryGetValue(name, out var replacement)) return replacement;
                    missing.Add(name); return m;
                }).ToArray();
            if (missing.Count > 0) throw new Exception("Unmapped room materials " + id + ": " + string.Join(", ", missing));
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            reports.RemoveAll(r=>r.room==id);
            reports.Add(new RoomReport {room=id, renderers=renderers.Length, triangles=model.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3), bounds=bounds.ToString(), missingMaterials=missing.ToArray()});
            controller.SetMode(0);
            if (spec.cameraBlender != null && spec.cameraBlender.Length == 3)
            {
                controller.viewCamera.transform.position = FromBlender(controller, spec.cameraBlender);
                controller.target = FromBlender(controller, spec.targetBlender);
                controller.viewCamera.fieldOfView = spec.fieldOfView;
                controller.viewCamera.transform.LookAt(controller.target);
                roomViews.RemoveAll(v=>v.id==id);
                roomViews.Add(new BuildingPreview.RoomView {id=id,position=controller.viewCamera.transform.position,target=controller.target,fieldOfView=spec.fieldOfView});
            }
            else controller.SetView(Array.IndexOf(new[] {101,102,201,202,301,302}, id));
            Capture(controller.viewCamera, "room-" + id);
            Debug.Log("ROOM_ASSEMBLY_VERIFIED_" + id);
        }
        foreach(int id in new[]{102,201,202,301,302}) {
            string specPath="Assets/Room"+id+"/room.json";
            if(!File.Exists(specPath) || !controller.meshRoot.transform.Find("Room "+id+" - repository assembly")) continue;
            var spec=JsonUtility.FromJson<RoomSpec>(File.ReadAllText(specPath));
            roomViews.RemoveAll(v=>v.id==id);
            roomViews.Add(new BuildingPreview.RoomView{id=id,position=FromBlender(controller,spec.cameraBlender),target=FromBlender(controller,spec.targetBlender),fieldOfView=spec.fieldOfView});
        }
        controller.assembledRoomViews=roomViews.ToArray();
        for(int i=0;i<6;i++) {
            int id=new[]{101,102,201,202,301,302}[i];
            if(id!=101 && !controller.meshRoot.transform.Find("Room "+id+" - repository assembly")) continue;
            controller.SetView(i);Capture(controller.viewCamera,"room-"+id);
        }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        controller.SetView(-1);
        Capture(controller.viewCamera, "building-all-rooms");
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();
        File.WriteAllText(Path.Combine(Output, "unity-room-report.json"), JsonUtility.ToJson(new Reports {rooms=reports.ToArray()}, true));
        Debug.Log("AVAILABLE_ROOMS_ASSEMBLY_COMPLETE");
    }
    static Vector3 FromBlender(BuildingPreview c, float[] p) => c.Map(new Vector3(p[0], p[2], -p[1]));
    static void Capture(Camera camera, string name)
    {
        var rt = RenderTexture.GetTemporary(1800,1200,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        camera.targetTexture=rt;camera.Render();camera.Render();RenderTexture.active=rt;
        var image=new Texture2D(1800,1200,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1800,1200),0,0);image.Apply();
        File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(image);
    }
}
