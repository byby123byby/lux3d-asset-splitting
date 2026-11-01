using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class WorkshopSurfaceRevision
{
    const string Work = "/Users/xujinhan/Documents/Codex/2026-11-01/unity/work/workshop-101";
    const string Output = "/Users/xujinhan/Documents/Codex/2026-11-01/unity/outputs/workshop-101";
    const string AssetsRoot = "Assets/Workshop101Surfaces";
    static WorkshopSurfaceRevision() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if(SessionState.GetBool("WorkshopRuntimeCapture",false) && EditorApplication.isPlaying && !EditorApplication.isCompiling && Time.frameCount>10) {
            SessionState.SetBool("WorkshopRuntimeCapture",false);
            try { var c=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();c.SetView(0);CaptureViews("runtime");File.WriteAllText(Output+"/runtime-validation.txt","isPlaying="+EditorApplication.isPlaying+" frameCount="+Time.frameCount+" scene="+EditorSceneManager.GetActiveScene().path+"\n"+DateTime.Now.ToString("O")); }
            catch(Exception ex){File.WriteAllText(Work+"/runtime-error.txt",ex.ToString());}
        }
        string flag = Work + "/command.txt";
        if (!File.Exists(flag) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string command = File.ReadAllText(flag).Trim(); File.Delete(flag);
        try {
            if (command == "play") { SessionState.SetBool("WorkshopRuntimeCapture",true);EditorApplication.isPlaying=true; }
            if (command == "stop") EditorApplication.isPlaying=false;
            if (command == "fixnames") { foreach(var path in Directory.GetFiles(AssetsRoot+"/Meshes","*.asset")){ var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);m.name=Path.GetFileNameWithoutExtension(path);EditorUtility.SetDirty(m); }AssetDatabase.SaveAssets(); }
            if (command == "inspect") Inspect();
            if(command == "diagnose") Diagnose();
            if(command == "probe") Probe();
            if (command == "apply") Apply();
            if (command == "capture") CaptureViews("after");
            if (command == "runtime") { CaptureViews("runtime"); File.WriteAllText(Output+"/runtime-validation.txt", "isPlaying="+EditorApplication.isPlaying+" scene="+EditorSceneManager.GetActiveScene().path+"\n"+DateTime.Now.ToString("O")); }
            if (command == "kitchen") { var preview=UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();preview.SetView(0); }
            File.WriteAllText(Work + "/" + command + "-done.txt", DateTime.Now.ToString("O"));
        } catch (Exception ex) { File.WriteAllText(Work + "/error.txt", ex.ToString()); Debug.LogException(ex); }
    }
    static MeshFilter Find(string name) => UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(f => f.name == name);
    public static void Inspect()
    {
        Directory.CreateDirectory(Work); Directory.CreateDirectory(Output);
        var s = EditorSceneManager.GetActiveScene();
        var report = new StringBuilder("scene=" + s.path + " dirty=" + s.isDirty + " playing=" + EditorApplication.isPlaying + "\n");
        var c = UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
        report.AppendLine("axisX=" + c.axisX);
        foreach (var name in new[] { "101_Floor_Slab", "101_Floor_Joint_Inlays", "101_Workshop_Empty_Shell" }) {
            var f = Find(name); var r = f.GetComponent<Renderer>(); var m = f.sharedMesh;
            report.AppendLine(name + " bounds=" + r.bounds + " mesh=" + AssetDatabase.GetAssetPath(m) + " materials=" + string.Join(",", r.sharedMaterials.Select(x => x.name)));
            var vs = m.vertices;
            for (int sub = 0; sub < m.subMeshCount; sub++) {
                var ts = m.GetTriangles(sub);
                var groups = Enumerable.Range(0, ts.Length / 3).Select(t => {
                    var p = Enumerable.Range(0,3).Select(k=>f.transform.TransformPoint(vs[ts[t*3+k]])).ToArray();
                    var n = Vector3.Cross(p[1]-p[0],p[2]-p[0]).normalized;
                    return "normal=" + n.ToString("F2") + " height=" + ((p[0].y+p[1].y+p[2].y)/3).ToString("F3");
                }).GroupBy(x=>x).Select(g=>g.Key + " triangles=" + g.Count());
                report.AppendLine("sub=" + sub + " " + string.Join("; ", groups));
            }
        }
        File.WriteAllText(Work + "/geometry-inspection.txt", report.ToString());
        CaptureViews("before");
    }
    static void CaptureViews(string prefix)
    {
        var c = UnityEngine.Object.FindFirstObjectByType<BuildingPreview>();
        var cam=c.viewCamera; var pos=cam.transform.position;var rot=cam.transform.rotation;float fov=cam.fieldOfView;var target=c.target;string view=c.currentView;int mode=c.mode;
        c.SetView(0); Capture(cam, Output + "/" + prefix + "-entrance.png");
        var p=cam.transform.position;var q=cam.transform.rotation;
        cam.transform.rotation=q*Quaternion.Euler(32,0,0);Capture(cam,Output+"/"+prefix+"-floor.png");
        cam.transform.rotation=q*Quaternion.Euler(-40,0,0);Capture(cam,Output+"/"+prefix+"-ceiling.png");
        cam.transform.rotation=q*Quaternion.Euler(8,-38,0);Capture(cam,Output+"/"+prefix+"-left.png");
        cam.transform.rotation=q*Quaternion.Euler(8,38,0);Capture(cam,Output+"/"+prefix+"-right.png");
        c.SetMode(mode);cam.transform.position=pos;cam.transform.rotation=rot;cam.fieldOfView=fov;c.target=target;c.currentView=view;
    }
    static void Capture(Camera cam,string path)
    {
        var old=cam.targetTexture;var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1600,1100,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        try {
            cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;
            var t=new Texture2D(1600,1100,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1600,1100),0,0);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
        } finally {cam.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
    }
    
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before apply");
        var active=EditorSceneManager.GetActiveScene();
        if(active.isDirty)throw new Exception("Active scene has unsaved changes; preserve first");
        string originalScene=active.path;
        string[] scenes={"Assets/Scenes/MainBuilding.unity","Assets/Scenes/SurvivorWalkTest.unity","Assets/Scenes/MainBuildingReferenceEnvironment.unity",originalScene};
        Directory.CreateDirectory(Work+"/backup");
        foreach(var scene in scenes.Distinct()) {
            string backup=Work+"/backup/"+Path.GetFileName(scene);
            if(!File.Exists(backup))File.Copy(scene,backup);
        }
        foreach(string folder in new[]{"Textures","Materials","Meshes"})Directory.CreateDirectory(AssetsRoot+"/"+folder);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var floor=Surface("Floor",new Color(1,1,1),true);
        var ceiling=Surface("Ceiling",new Color(1,1,1),true);
        var report=new StringBuilder("101 Workshop surface revision\n");
        foreach(var scene in scenes.Distinct()) {
            EditorSceneManager.OpenScene(scene);
            var all=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            int count=all.Length;
            foreach(var name in new[]{"101_Floor_Slab","101_Floor_Joint_Inlays","101_Workshop_Empty_Shell"}) {
                var f=Find(name);var r=f.GetComponent<Renderer>();
                // Reapplication always starts with the pre-revision source, preserving wall UVs.
                var source=name.EndsWith("Empty_Shell")?AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RoomRevisions/Meshes/101_Workshop_Empty_Shell.asset"):
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Building/MainBuilding.fbx").GetComponentsInChildren<MeshFilter>(true).Single(x=>x.name==name).sharedMesh;
                var originals=name.EndsWith("Empty_Shell")?new[]{AssetDatabase.LoadAssetAtPath<Material>("Assets/RoomRevisions/Materials/Room101_ReferenceWall.mat"),AssetDatabase.LoadAssetAtPath<Material>("Assets/RoomRevisions/Materials/Room101_Ceiling.mat")}:
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Building/MainBuilding.fbx").GetComponentsInChildren<MeshFilter>(true).Single(x=>x.name==name).GetComponent<Renderer>().sharedMaterials;
                int start=originals.Length;
                var verts=new List<Vector3>();var normals=new List<Vector3>();var uvs=new List<Vector2>();var uv2=new List<Vector2>();
                var groups=Enumerable.Range(0,start+2).Select(_=>new List<int>()).ToArray();
                var vs=source.vertices;var ns=source.normals;var uv=source.uv;var second=source.uv2;
                int floorTris=0,ceilingTris=0;
                for(int sub=0;sub<source.subMeshCount;sub++) {
                    var ts=source.GetTriangles(sub);
                    for(int i=0;i<ts.Length;i+=3) {
                        var world=Enumerable.Range(0,3).Select(k=>f.transform.TransformPoint(vs[ts[i+k]])).ToArray();
                        var normal=Vector3.Cross(world[1]-world[0],world[2]-world[0]).normalized;
                        float height=world.Average(x=>x.y);
                        bool shell=name.EndsWith("Empty_Shell");
                        bool ground=shell?sub==1 && height<1.5f:name.EndsWith("Inlays") || height>1.08f && Mathf.Abs(normal.y)>.5f;
                        bool roof=shell && sub==1 && height>3.0f;
                        int dest=ground?start:roof?start+1:sub;
                        if(ground)floorTris++;if(roof)ceilingTris++;
                        for(int k=0;k<3;k++) {
                            int index=ts[i+k];groups[dest].Add(verts.Count);verts.Add(vs[index]);
                            normals.Add(ns.Length==vs.Length?ns[index]:f.transform.InverseTransformDirection(normal));
                            var w=world[k];
                            uvs.Add(ground?new Vector2((w.x+4f)/1.4f,(w.z+3f)/1.4f):roof?new Vector2((w.x+4f)/2.4f,(w.z+3f)/2.4f):uv.Length==vs.Length?uv[index]:Vector2.zero);
                            uv2.Add(second.Length==vs.Length?second[index]:Vector2.zero);
                        }
                    }
                }
                var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);mesh.SetUVs(1,uv2);mesh.subMeshCount=groups.Length;
                for(int sub=0;sub<groups.Length;sub++)mesh.SetTriangles(groups[sub],sub);
                mesh.RecalculateBounds();mesh.RecalculateTangents();
                if(mesh.triangles.Length!=source.triangles.Length)throw new Exception("Triangle count changed");
                if(mesh.bounds!=source.bounds)throw new Exception("Local bounds changed: "+name);
                string path=AssetsRoot+"/Meshes/"+name+".asset";
                var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(stored){
                    // Update the live vertex/index buffers as well as the serialized asset.
                    stored.Clear();stored.indexFormat=mesh.indexFormat;
                    stored.SetVertices(verts);stored.SetNormals(normals);stored.SetUVs(0,uvs);stored.SetUVs(1,uv2);stored.subMeshCount=groups.Length;
                    for(int sub=0;sub<groups.Length;sub++)stored.SetTriangles(groups[sub],sub);
                    stored.RecalculateBounds();stored.RecalculateTangents();stored.UploadMeshData(false);
                    UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(stored);
                }else{stored=mesh;AssetDatabase.CreateAsset(stored,path);}
                f.sharedMesh=stored;r.sharedMaterials=originals.Concat(new[]{floor,ceiling}).ToArray();
                EditorUtility.SetDirty(f);EditorUtility.SetDirty(r);
                report.AppendLine(scene+" | "+name+" | floorTriangles="+floorTris+" ceilingTriangles="+ceilingTris+" | geometry preserved; original wall UV/material retained");
            }
            if(count!=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length)throw new Exception("Object count changed");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
        }
        EditorSceneManager.OpenScene(originalScene);
        CaptureViews("after");
        File.WriteAllText(Output+"/unity-validation.txt",report.ToString());
    }
    static void Diagnose()
    {
        var report=new StringBuilder();
        var origin=new Vector3(-2.73f,1.5f,-1.6f);
        foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
            var r=f.GetComponent<Renderer>();if(!r || !r.bounds.Contains(new Vector3(origin.x,r.bounds.center.y,origin.z)) || !r.enabled || !r.gameObject.activeInHierarchy || !f.sharedMesh || !f.sharedMesh.isReadable)continue;
            var m=f.sharedMesh;var vs=m.vertices;
            for(int sub=0;sub<m.subMeshCount;sub++) {
                var ts=m.GetTriangles(sub);
                for(int i=0;i<ts.Length;i+=3) {
                    var a=f.transform.TransformPoint(vs[ts[i]]);var b=f.transform.TransformPoint(vs[ts[i+1]]);var c=f.transform.TransformPoint(vs[ts[i+2]]);
                    var n=Vector3.Cross(b-a,c-a);if(Mathf.Abs(n.y)<.000001f)continue;
                    float y=a.y-(n.x*(origin.x-a.x)+n.z*(origin.z-a.z))/n.y;
                    if(y>origin.y || y<.3f)continue;
                    var p=new Vector3(origin.x,y,origin.z);
                    float s1=Vector3.Dot(Vector3.Cross(b-a,p-a),n),s2=Vector3.Dot(Vector3.Cross(c-b,p-b),n),s3=Vector3.Dot(Vector3.Cross(a-c,p-c),n);
                    if(s1<0||s2<0||s3<0)continue;
                    var mat=r.sharedMaterials[Mathf.Min(sub,r.sharedMaterials.Length-1)];
                    report.AppendLine(f.name+" y="+y+" sub="+sub+" mat="+mat.name+" texture="+(mat.mainTexture?mat.mainTexture.name:"none")+" normal="+n.normalized+" normals="+f.transform.TransformDirection(m.normals[ts[i]])+" uv="+string.Join(",",Enumerable.Range(0,3).Select(k=>m.uv[ts[i+k]].ToString("F3")))+" propertyBlock="+r.HasPropertyBlock()+" mesh="+AssetDatabase.GetAssetPath(m));
                }
            }
        }
        File.WriteAllText(Work+"/diagnosis.txt",report.ToString());
    }
    static void Probe()
    {
        var r=Find("101_Floor_Slab").GetComponent<Renderer>();var originals=r.sharedMaterials;
        var probe=new Material(Shader.Find("Unlit/Texture"));probe.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetsRoot+"/Textures/Workshop101-floor.png");
        try { r.sharedMaterials=Enumerable.Repeat(probe,originals.Length).ToArray();CaptureViews("probe"); }
        finally {r.sharedMaterials=originals;UnityEngine.Object.DestroyImmediate(probe);}
        Diagnose();
    }
    static Material Surface(string kind,Color color,bool textured)
    {
        string texturePath=AssetsRoot+"/Textures/Workshop101-"+kind.ToLower()+".png";
        File.Copy(Output+"/generated-"+kind.ToLower()+".png",texturePath,true);
        AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.maxTextureSize=2048;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=true;importer.anisoLevel=8;
        importer.wrapMode=TextureWrapMode.Mirror;importer.SaveAndReimport();
        string path=AssetsRoot+"/Materials/Workshop101-"+kind+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("Standard")){name="Workshop101_"+kind};AssetDatabase.CreateAsset(mat,path);}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);mat.color=color;
        mat.SetFloat("_Glossiness",.06f);mat.SetFloat("_Metallic",0);
        EditorUtility.SetDirty(mat);return mat;
    }

}
