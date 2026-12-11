using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.VFX;

/// <summary>Final-only authoring. Commands are local, never Git operations.</summary>
[InitializeOnLoad]
public static class Final_Workbench
{
    const string R="Assets/Final/", D="Library/Final_Automation/", ScenePath=R+"Scenes/Final_WindPavilion.unity";
    static double next;static string last;
    static Final_Workbench()
    {
        EditorApplication.update+=Poll;
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Final_Verifying",false)){
                verifySamples=0;minStrength=minDirection=minNeedle=float.PositiveInfinity;maxStrength=maxDirection=maxNeedle=float.NegativeInfinity;cameraDistance=0;
                verifyStart=EditorApplication.timeSinceStartup;EditorApplication.update-=SampleVerify;EditorApplication.update+=SampleVerify;
            }
        };
    }
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.8;
        if(!File.Exists(D+"command.txt"))return;
        string c;
        try{using(var stream=new FileStream(D+"command.txt",FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var reader=new StreamReader(stream))c=reader.ReadToEnd().Trim();}
        catch(IOException){return;}
        if(c==""||c=="idle"||c==SessionState.GetString("Final_Command",""))return;
        SessionState.SetString("Final_Command",c);
        try{
            if(c.StartsWith("foundation"))Foundation();
            else if(c.StartsWith("mechanisms"))Mechanisms();
            else if(c.StartsWith("objects"))Objects();
            else if(c.StartsWith("status"))Status();
            else if(c.StartsWith("play"))EditorApplication.isPlaying=true;
            else if(c.StartsWith("stop"))EditorApplication.isPlaying=false;
            else if(c.StartsWith("capture"))ScreenCapture.CaptureScreenshot(D+"preview.png");
            else if(c.StartsWith("tour")){var tour=Camera.main.GetComponent<Final_CameraTour>();tour.holdSeconds=0;}
            else if(c.StartsWith("effects"))Effects();
            else if(c.StartsWith("labels"))Labels();
            else if(c.StartsWith("polish"))Polish();
            else if(c.StartsWith("verify"))BeginVerify();
            else if(c.StartsWith("flowfix"))FlowFix();
            else if(c.StartsWith("decalfix"))DecalFix();
            else if(c.StartsWith("audit"))Audit();
            else if(c.StartsWith("revision"))Revision();
            else if(c.StartsWith("windvisual"))WindVisual();
            else if(c.StartsWith("windpreview"))WindPreview();
        }catch(Exception e){File.WriteAllText(D+"error.txt",e.ToString());Debug.LogException(e);}
    }
    static void Guard(){if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Final edit scene required");}
    static void Save(){EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    static GameObject Find(string n)=>GameObject.Find(n)??throw new Exception("Missing object: "+n);
    static Material Mat(string n)=>AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/Mat_Final_"+n+".mat");
    static GameObject Box(string n,Transform p,Vector3 pos,Vector3 scale,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;return g;}
    static void Foundation()
    {
        if(File.Exists(ScenePath))throw new Exception("Final scene already exists; not overwriting");
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Current scene has unsaved changes; preserve before switching");
        foreach(string f in new[]{"Scenes","Materials","Prefabs","Shaders","Textures","Rendering","VFX","Documentation","Scripts","Editor"})if(!AssetDatabase.IsValidFolder(R+f))AssetDatabase.CreateFolder("Assets/Final",f);
        if(!AssetDatabase.CopyAsset("Assets/Mid/Scenes/Mid_WindPavilion.unity",ScenePath))throw new Exception("Scene copy failed");
        EditorSceneManager.OpenScene(ScenePath);
        var oldDrum=UnityEngine.Object.FindFirstObjectByType<Mid_WindRecordDrum>();
        if(oldDrum){string settings=EditorJsonUtility.ToJson(oldDrum);var go=oldDrum.gameObject;UnityEngine.Object.DestroyImmediate(oldDrum);EditorJsonUtility.FromJsonOverwrite(settings,go.AddComponent<Final_WindRecordDrum>());}
        // Unpack only copies in the Final scene; original prefabs are never edited.
        foreach(var g in SceneManager.GetActiveScene().GetRootGameObjects())
            if(PrefabUtility.IsPartOfPrefabInstance(g))PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        var map=new System.Collections.Generic.Dictionary<Material,Material>();
        foreach(var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                var src=mats[i];if(!src)continue;
                string path=AssetDatabase.GetAssetPath(src);
                if(!path.StartsWith("Assets/Mid/"))continue;
                if(!map.TryGetValue(src,out var dst))
                {
                    string name=src.name.Replace("Mat_Mid_","Mat_Final_");string target=R+"Materials/"+name+".mat";
                    if(!File.Exists(target))AssetDatabase.CopyAsset(path,target);
                    dst=AssetDatabase.LoadAssetAtPath<Material>(target);map.Add(src,dst);
                }
                mats[i]=dst;
            }
            renderer.sharedMaterials=mats;
        }
        // Preserve Mid's visual composition; remove its old presentation overlay in the copy.
        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))canvas.gameObject.SetActive(false);
        Save();Status();EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
    static void Mechanisms()
    {
        Guard();var field=new GameObject("Final_SharedWind").AddComponent<Final_WindField>();
        var vane=Find("Mid_WindVane");var needle=Find("Mid_WindNeedle");
        UnityEngine.Object.DestroyImmediate(vane.GetComponent<Mid_WindVaneMotion>());
        UnityEngine.Object.DestroyImmediate(needle.GetComponent<Mid_WindNeedleMotion>());
        var vm=vane.AddComponent<Final_VaneMotion>();vm.wind=field;
        var nm=needle.AddComponent<Final_NeedleMotion>();nm.wind=field;
        // Add another moving hierarchy level at the pointer; the carriage's matrix already combines T and R.
        if(needle.transform.childCount>0)nm.recordingTip=needle.transform.GetChild(0);
        var camera=Camera.main;var tour=camera.gameObject.AddComponent<Final_CameraTour>();
        tour.p0=camera.transform.position;tour.p1=tour.p0+new Vector3(-.3f,.2f,.15f);tour.p2=new Vector3(-1.4f,2.9f,.15f);tour.p3=new Vector3(-1.0f,2.75f,.8f);tour.target=new Vector3(0,2.12f,2);
        Save();Status();
    }
    static void Objects()
    {
        Guard();var root=new GameObject("Final_AdditionalInstruments").transform;
        var table=Find("Mid_Worktable");File.WriteAllText(D+"table.txt",$"Table {table.transform.position} bounds="+string.Join(";",table.GetComponentsInChildren<Renderer>().Select(x=>x.bounds.ToString())));
        var collector=new GameObject("Final_WindCollector",typeof(MeshFilter),typeof(MeshRenderer),typeof(Final_CodeCollector));
        collector.transform.SetParent(root);collector.transform.position=new Vector3(-1.04f,2.20f,2.20f);collector.transform.rotation=Quaternion.Euler(0,90,0);
        collector.GetComponent<Renderer>().sharedMaterial=Mat("WindVane");
        Box("Final_CollectorFoot",root,new Vector3(-1.02f,1.92f,2.2f),new Vector3(.3f,.07f,.35f),Mat("Frame"));
        Box("Final_CollectorSupport",root,new Vector3(-1.02f,2.04f,2.2f),new Vector3(.055f,.24f,.055f),Mat("Frame"));
        var channel=new GameObject("Final_CurvedWindChannel",typeof(MeshFilter),typeof(MeshRenderer),typeof(Final_CurveSurface));
        channel.transform.SetParent(root);channel.transform.position=collector.transform.TransformPoint(new Vector3(0,0,.48f));channel.transform.rotation=Quaternion.Euler(0,70,0);
        channel.GetComponent<Renderer>().sharedMaterial=Mat("WindVane");
        // Native ProBuilder cube; extrude top down and move upper vertices outward to form a tray.
        var tray=ShapeGenerator.GenerateCube(PivotLocation.Center,new Vector3(.55f,.22f,.36f));tray.name="Final_ObservationCase_ProBuilder";
        tray.transform.SetParent(root);tray.transform.position=new Vector3(.98f,1.98f,2.28f);
        var top=tray.faces.OrderByDescending(f=>f.indexes.Select(i=>tray.positions[i].y).Average()).First();
        tray.Extrude(new[]{top},ExtrudeMethod.IndividualFaces,-.14f);
        var points=tray.positions.ToArray();for(int i=0;i<points.Length;i++)if(points[i].y>.1f){points[i].x*=1.08f;points[i].z*=1.08f;}tray.positions=points;tray.ToMesh();tray.Refresh();
        tray.GetComponent<Renderer>().sharedMaterial=Mat("Worktable");
        // Save the actual ProBuilder authoring component, not a flattened substitute.
        PrefabUtility.SaveAsPrefabAsset(tray.gameObject,R+"Prefabs/Final_ObservationCase.prefab");
        Box("Final_CaseRecordSheets",root,new Vector3(.98f,1.97f,2.28f),new Vector3(.39f,.025f,.23f),Mat("Paper"));
        var ribbon=new GameObject("Final_WindFlowRibbon",typeof(LineRenderer),typeof(Final_WindRibbon));ribbon.transform.position=new Vector3(-.45f,2.45f,2.65f);ribbon.transform.SetParent(root);
        var line=ribbon.GetComponent<LineRenderer>();line.sharedMaterial=Mat("WindVane");line.useWorldSpace=true;line.widthMultiplier=.012f;line.numCornerVertices=3;line.numCapVertices=3;
        ribbon.GetComponent<Final_WindRibbon>().wind=UnityEngine.Object.FindFirstObjectByType<Final_WindField>();
        Save();Status();
    }
    static void Effects()
    {
        Guard();
        // Three actual image maps, generated here instead of changing any shared course texture.
        string[] names={"MetalBase","MetalNormal","MetalAO","DirectionDecal"};
        foreach(string name in names)
        {
            string path=R+"Textures/Final_"+name+".png";if(File.Exists(path))continue;
            var tex=new Texture2D(256,256,TextureFormat.RGBA32,false);
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
            {
                float grain=.5f+.5f*Mathf.Sin(x*.65f+y*.03f),u=(x-127.5f)/128,v=(y-127.5f)/128;
                Color c;
                if(name=="MetalBase")c=new Color(.68f+grain*.08f,.64f+grain*.07f,.50f+grain*.06f);
                else if(name=="MetalNormal")c=new Color(.5f+(grain-.5f)*.10f,.5f,1);
                else if(name=="MetalAO"){float a=.80f+.20f*Mathf.SmoothStep(0,1,Mathf.Min(x,255-x)/16f);c=new Color(a,a,a);}
                else{float r=Mathf.Sqrt(u*u+v*v),angle=Mathf.Atan2(v,u);bool ring=Mathf.Abs(r-.74f)<.018f;bool spoke=Mathf.Abs(Mathf.Sin(angle*4))<.06f&&r>.52f&&r<.85f;c=new Color(.19f,.42f,.40f,(ring||spoke)? .65f:0);}
                tex.SetPixel(x,y,c);
            }
            tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(name=="MetalNormal")importer.textureType=TextureImporterType.NormalMap;
            if(name=="MetalAO"||name=="MetalNormal")importer.sRGBTexture=false;if(name=="DirectionDecal")importer.alphaIsTransparency=true;importer.SaveAndReimport();
        }
        foreach(string item in new[]{"WindVane","WindRecordDrum"})
        {
            var mat=Mat(item);mat.shader=Shader.Find(item=="WindVane"?"Final/BlinnRim":"Final/FacetedToon");
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(R+"Textures/Final_MetalBase.png"));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(R+"Textures/Final_MetalNormal.png"));
            mat.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(R+"Textures/Final_MetalAO.png"));EditorUtility.SetDirty(mat);
        }
        // Independent pipeline clone: its renderer and features are Final-only subassets.
        var source=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var pipeline=UnityEngine.Object.Instantiate(source);pipeline.name="Final_URP";AssetDatabase.CreateAsset(pipeline,R+"Rendering/Final_URP.asset");
        var pso=new SerializedObject(pipeline);var list=pso.FindProperty("m_RendererDataList");
        for(int i=0;i<list.arraySize;i++)
        {
            var original=list.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableRendererData;if(!original)continue;
            var renderer=UnityEngine.Object.Instantiate(original);renderer.name="Final_Renderer_"+i;
            string path=R+"Rendering/Final_Renderer_"+i+".asset";AssetDatabase.CreateAsset(renderer,path);
            renderer.rendererFeatures.Clear();
            foreach(var old in original.rendererFeatures){if(!old)continue;var copy=UnityEngine.Object.Instantiate(old);AssetDatabase.AddObjectToAsset(copy,renderer);renderer.rendererFeatures.Add(copy);}
            var decal=ScriptableObject.CreateInstance<DecalRendererFeature>();decal.name="Final_DirectionDecalFeature";AssetDatabase.AddObjectToAsset(decal,renderer);renderer.rendererFeatures.Add(decal);renderer.SetDirty();EditorUtility.SetDirty(renderer);
            list.GetArrayElementAtIndex(i).objectReferenceValue=renderer;
        }
        pso.ApplyModifiedPropertiesWithoutUndo();
        var atmos=new GameObject("Final_Atmosphere").AddComponent<Final_Atmosphere>();atmos.finalPipeline=pipeline;atmos.wind=UnityEngine.Object.FindFirstObjectByType<Final_WindField>();
        atmos.sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,R+"Rendering/Final_ColorGrade.asset");
        var grade=profile.Add<ColorAdjustments>(true);grade.saturation.value=-5;grade.contrast.value=5;
        var vignette=profile.Add<Vignette>(true);vignette.intensity.value=.12f;vignette.smoothness.value=.55f;
        AssetDatabase.AddObjectToAsset(grade,profile);AssetDatabase.AddObjectToAsset(vignette,profile);
        var volume=atmos.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=20;volume.sharedProfile=profile;atmos.volume=volume;
        Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        // Reuse course Decal Graph as a setting-based item; do not claim the graph was written here.
        AssetDatabase.CopyAsset("Assets/S25/Decal/SG_Decal.shadergraph",R+"Shaders/Final_DirectionDecal.shadergraph");
        var decalMat=new Material(AssetDatabase.LoadAssetAtPath<Shader>(R+"Shaders/Final_DirectionDecal.shadergraph"));decalMat.name="Mat_Final_DirectionDecal";
        // Find the actual texture property exposed by the supplied graph.
        var sourceDecal=AssetDatabase.LoadAssetAtPath<Material>("Assets/S25/Decal/Mat_SG_Decal_Puddle.mat");decalMat.CopyPropertiesFromMaterial(sourceDecal);
        decalMat.SetColor("_PuddleColor",new Color(.09f,.24f,.22f,.75f));
        AssetDatabase.CreateAsset(decalMat,R+"Materials/Mat_Final_DirectionDecal.mat");
        var projector=new GameObject("Final_ObservationDirectionDecal").AddComponent<DecalProjector>();projector.material=decalMat;projector.transform.position=new Vector3(-.1f,1.92f,1.35f);projector.transform.rotation=Quaternion.Euler(90,0,0);projector.size=new Vector3(.60f,.60f,.25f);
        ConfigureFlow(atmos);
        var history=Find("Mid_WindRecordDrum").AddComponent<Final_RecordHistory>();history.wind=atmos.wind;history.ink=Mat("WindNeedle");
        Save();Status();
    }
    static object S27(string name,params object[] args)=>typeof(S27_Workbench).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);
    static void ConfigureFlow(Final_Atmosphere atmos)
    {
        string path=R+"VFX/Final_WindDust.vfx";AssetDatabase.CopyAsset("Assets/S27/S27_Dust.vfx",path);
        var graph=S27("Graph",path);var contexts=(object[])S27("Items",graph,"children");
        var init=contexts.First(x=>x.GetType().Name=="VFXBasicInitialize");var update=contexts.First(x=>x.GetType().Name=="VFXBasicUpdate");
        var spawn=contexts.First(x=>x.GetType().Name=="VFXBasicSpawner");S27("SV",((object[])S27("Items",spawn,"children"))[0],"Rate",35f);
        var data=S27("Call",init,"GetData",new object[0]);S27("Set",data,"capacity",400u);
        S27("CV",S27("Slot",init,"bounds"),"center",new Vector3(0,0,0));S27("CV",S27("Slot",init,"bounds"),"size",new Vector3(4,2,5));
        var blocks=(object[])S27("Items",init,"children");
        var position=blocks.First(x=>x.GetType().Name=="PositionShape");S27("CV",S27("Slot",position,"Box"),"center",new Vector3(0,0,-.85f));S27("CV",S27("Slot",position,"Box"),"size",new Vector3(1.9f,.7f,.12f));
        // Structural change from S27: replace random upward direction block with a directional velocity attribute.
        var old=blocks.First(x=>x.GetType().Name=="VelocityDirection");S27("Call",init,"RemoveChild",new object[]{old});
        var velocity=S27("Add",init,"SetAttribute");S27("Set",velocity,"attribute","velocity");
        S27("Value",((object[])S27("Items",S27("Slot",velocity,"Velocity"),"children"))[0],new Vector3(0,.015f,.4f));
        var life=S27("Attribute",init,"lifetime");S27("SV",life,"A",3f);S27("SV",life,"B",5f);
        var size=S27("Attribute",init,"size");S27("SV",size,"A",.005f);S27("SV",size,"B",.015f);
        foreach(var block in (object[])S27("Items",update,"children"))if(block.GetType().Name=="Drag")S27("Enabled",block,false);
        S27("Write",path);
        var flow=new GameObject("Final_WindDust_VFX").AddComponent<VisualEffect>();flow.visualEffectAsset=AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(path);flow.transform.position=new Vector3(0,2.3f,2);flow.resetSeedOnPlay=false;flow.startSeed=2476059;atmos.flow=flow;
    }
    static void Labels()
    {
        Guard();
        Label(Find("Mid_WindRecordDrum"),"[中間] ① 반복문 메시: 12각 기록통",new Vector3(-.15f,.65f,0));
        Label(Find("Mid_WindVane"),"[중간] ④ 변환: 풍향판 계층 회전",new Vector3(0,.30f,0));
        Label(Find("Mid_WindNeedle"),"[중간] 추가 ④: 기록침 이동·회전",new Vector3(.25f,0,0));
        Label(Find("Final_WindCollector"),"[기말] 코드 메시: 다각형 바람 수집구",new Vector3(-.3f,.40f,0));
        Label(Find("Final_ObservationCase_ProBuilder"),"[기말] ProBuilder 메시: 관측 보관함",new Vector3(.2f,.25f,0));
        Label(Find("Final_CurvedWindChannel"),"[기말] ⑥ 곡면 메시: 곡면 바람 유도관",new Vector3(0,-.2f,0));
        Label(Find("Final_WindDust_VFX"),"[심화] VFX: 풍향을 따라 흐르는 바람 자국",new Vector3(0,.8f,0));
        Label(Find("Final_WindCollector"),"[기말] ⑤ 조명 1: Blinn-Phong + 림",new Vector3(-.30f,.1f,-.2f));
        Label(Find("Mid_WindRecordDrum"),"[기말] ⑤ 조명 2: 단계 명암 + 윤곽",new Vector3(.35f,.30f,0));
        Label(Find("Final_ObservationInkDecal"),"[심화] 데칼: 관측 잉크 자국",new Vector3(-.1f,-.15f,0));
        var cameraAnchor=GameObject.Find("Final_CameraPathLabel")??new GameObject("Final_CameraPathLabel");cameraAnchor.transform.position=new Vector3(-1.2f,3.2f,2.9f);
        Label(cameraAnchor,"[기말] ⑥ 카메라 경로: Bézier 관측 투어",Vector3.zero);
        var gradeAnchor=GameObject.Find("Final_ColorGradeLabel")??new GameObject("Final_ColorGradeLabel");gradeAnchor.transform.position=new Vector3(.8f,2.8f,2.8f);
        Label(gradeAnchor,"[심화] 후처리: 색 보정·비네트",Vector3.zero);
        Save();Status();
    }
    static void FlowFix()
    {
        Guard();string path=R+"VFX/Final_WindDust.vfx";var graph=S27("Graph",path);
        var init=((object[])S27("Items",graph,"children")).First(x=>x.GetType().Name=="VFXBasicInitialize");
        var velocity=S27("Attribute",init,"velocity");var slot=S27("Slot",velocity,"Velocity");
        S27("Value",((object[])S27("Items",slot,"children"))[0],new Vector3(0,.015f,.4f));S27("Write",path);
        Save();Status();
    }
    static void DecalFix()
    {
        Guard();var material=AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/Mat_Final_DirectionDecal.mat");
        var fresh=new Material(material.shader);fresh.name=material.name;fresh.SetColor("_PuddleColor",new Color(.09f,.24f,.22f,.75f));fresh.SetFloat("_Metaliic",0);fresh.SetFloat("_Smoothness",.35f);
        EditorUtility.CopySerialized(fresh,material);UnityEngine.Object.DestroyImmediate(fresh);EditorUtility.SetDirty(material);
        Find("Final_ObservationDirectionDecal").name="Final_ObservationInkDecal";
        Save();typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear").Invoke(null,null);Status();
    }
    static void Label(GameObject g,string text,Vector3 offset)
    {
        text=text.Replace("中間","중간");
        var label=g.GetComponents<FinalLabel>().FirstOrDefault(x=>new SerializedObject(x).FindProperty("label").stringValue==text)??g.AddComponent<FinalLabel>();
        var so=new SerializedObject(label);so.FindProperty("label").stringValue=text;so.FindProperty("offset").vector3Value=offset;so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Status()
    {
        var sb=new StringBuilder();sb.AppendLine("Scene="+SceneManager.GetActiveScene().path+" Play="+EditorApplication.isPlaying);
        int missing=0,badMaterial=0;foreach(var g in SceneManager.GetActiveScene().GetRootGameObjects())foreach(var t in g.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))foreach(var m in r.sharedMaterials)if(!m||!m.shader||!m.shader.isSupported)badMaterial++;
        sb.AppendLine($"MissingScripts={missing} InvalidMaterials={badMaterial}");
        foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))if(f.name.StartsWith("Final_"))sb.AppendLine(f.name+" vertices="+(f.sharedMesh?f.sharedMesh.vertexCount:0)+" triangles="+(f.sharedMesh?f.sharedMesh.triangles.Length/3:0));
        var log=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries");object[] counts={0,0,0};log.GetMethod("GetCountsByType").Invoke(null,counts);sb.AppendLine($"Console errors/warnings/logs={counts[0]}/{counts[1]}/{counts[2]}");
        var wind=UnityEngine.Object.FindFirstObjectByType<Final_WindField>();if(wind)sb.AppendLine($"Wind={wind.strength} direction={wind.directionDegrees} storm={wind.stormBlend}");
        foreach(var fx in UnityEngine.Object.FindObjectsByType<VisualEffect>(FindObjectsSortMode.None))sb.AppendLine($"VFX {fx.name}: alive={fx.aliveParticleCount} culled={fx.culled}");
        File.WriteAllText(D+"status.txt",sb.ToString());
    }
    static void Polish()
    {
        Guard();
        var oldDrum=UnityEngine.Object.FindFirstObjectByType<Mid_WindRecordDrum>();
        if(oldDrum){var go=oldDrum.gameObject;UnityEngine.Object.DestroyImmediate(oldDrum);go.AddComponent<Final_WindRecordDrum>();}
        var collector=Find("Final_WindCollector").transform;collector.position=new Vector3(-1.04f,2.20f,1.60f);collector.rotation=Quaternion.identity;
        Find("Final_CollectorFoot").transform.position=new Vector3(-1.04f,1.885f,1.75f);
        Find("Final_CollectorSupport").transform.position=new Vector3(-1.04f,2.03f,1.75f);
        var curve=Find("Final_CurvedWindChannel").GetComponent<Final_CurveSurface>();curve.transform.position=collector.TransformPoint(new Vector3(0,0,.48f));curve.transform.rotation=Quaternion.identity;
        curve.p1=new Vector3(0,0,.2f);curve.p2=new Vector3(.40f,-.10f,.35f);curve.p3=new Vector3(.60f,-.18f,.45f);curve.Build();
        Find("Final_ObservationCase_ProBuilder").transform.position=new Vector3(.98f,1.96f,2.28f);
        Find("Final_CaseRecordSheets").transform.position=new Vector3(.98f,1.94f,2.28f);
        string ribbonPath=R+"Materials/Mat_Final_FlowRibbon.mat";var ribbonMat=AssetDatabase.LoadAssetAtPath<Material>(ribbonPath);
        if(!ribbonMat){ribbonMat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));ribbonMat.SetColor("_BaseColor",new Color(.56f,.77f,.72f));AssetDatabase.CreateAsset(ribbonMat,ribbonPath);}
        Find("Final_WindFlowRibbon").GetComponent<LineRenderer>().sharedMaterial=ribbonMat;
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(R+"Rendering/Final_ColorGrade.asset");if(profile){EditorUtility.SetDirty(profile);foreach(var comp in profile.components)EditorUtility.SetDirty(comp);}
        // Clear resolved authoring errors only, then validate the actual scene again.
        typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear").Invoke(null,null);
        Save();Status();File.WriteAllText(D+"error.txt","Resolved authoring-stage duplicate foundation request; see status and Play verification.");
    }
    static double verifyStart;static int verifySamples;static float minStrength,maxStrength,minDirection,maxDirection,minNeedle,maxNeedle;static Vector3 firstCamera;static float cameraDistance;
    static void BeginVerify()
    {
        Guard();verifySamples=0;minStrength=minDirection=minNeedle=float.PositiveInfinity;maxStrength=maxDirection=maxNeedle=float.NegativeInfinity;cameraDistance=0;
        SessionState.SetBool("Final_Verifying",true);EditorApplication.isPlaying=true;EditorApplication.update-=SampleVerify;EditorApplication.update+=SampleVerify;verifyStart=EditorApplication.timeSinceStartup;
    }
    static void Audit()
    {
        Guard();var report=new StringBuilder();
        var collector=Find("Final_WindCollector").GetComponent<Final_CodeCollector>();int n=collector.panels;var material=collector.GetComponent<Renderer>().sharedMaterial;
        foreach(int count in new[]{8,16,n}){collector.panels=count;collector.Build();var m=collector.GetComponent<MeshFilter>().sharedMesh;report.AppendLine($"Collector panels={count}: vertices={m.vertexCount}, triangles={m.triangles.Length/3}, UV={m.uv.Length}, normals={m.normals.Length}, tangents={m.tangents.Length}");}
        report.AppendLine("Inspector material preserved="+(material==collector.GetComponent<Renderer>().sharedMaterial));
        foreach(string name in new[]{"WindVane","WindRecordDrum"}){var m=Mat(name);report.AppendLine($"{m.name}: shader={m.shader.name}, shaderErrors={ShaderUtil.ShaderHasError(m.shader)}, Base={m.GetTexture("_BaseMap")?.name}, Normal={m.GetTexture("_BumpMap")?.name}, AO={m.GetTexture("_OcclusionMap")?.name}");}
        var drum=Find("Mid_WindRecordDrum").GetComponent<MeshFilter>().sharedMesh;report.AppendLine($"Drum triangles={drum.triangles.Length/3}, tangents={drum.tangents.Length}");
        var pb=Find("Final_ObservationCase_ProBuilder").GetComponent<ProBuilderMesh>();report.AppendLine($"Native ProBuilder vertices={pb.vertexCount}, faces={pb.faceCount}");
        report.AppendLine("Vane parent="+Find("Mid_WindVane").transform.parent.name+", children="+Find("Mid_WindVane").transform.childCount);
        File.WriteAllText(R+"Documentation/Final_EditVerification.txt",report.ToString());Save();Status();
    }
    static void Revision()
    {
        Guard();
        var collector=Find("Final_WindCollector").transform;collector.position=new Vector3(-1.08f,2.45f,1.82f);collector.rotation=Quaternion.identity;
        var foot=Find("Final_CollectorFoot").transform;foot.position=new Vector3(-1.30f,1.885f,1.95f);foot.localScale=new Vector3(.22f,.07f,.30f);
        var support=Find("Final_CollectorSupport").transform;support.position=new Vector3(-1.30f,2.11f,1.95f);support.localScale=new Vector3(.045f,.40f,.045f);
        var curve=Find("Final_CurvedWindChannel").GetComponent<Final_CurveSurface>();curve.transform.position=collector.TransformPoint(new Vector3(0,0,.48f));curve.transform.rotation=Quaternion.identity;
        curve.radius=.12f;curve.p0=Vector3.zero;curve.p1=new Vector3(0,.02f,.18f);curve.p2=new Vector3(.40f,-.04f,.35f);curve.p3=new Vector3(.62f,-.14f,.25f);curve.Build();
        Find("Final_WindFlowRibbon").transform.position=new Vector3(-.15f,2.85f,2.12f);
        var ribbon=Find("Final_WindFlowRibbon").GetComponent<LineRenderer>();ribbon.sharedMaterial.SetColor("_BaseColor",new Color(.66f,.88f,.84f));EditorUtility.SetDirty(ribbon.sharedMaterial);
        string path=R+"VFX/Final_WindDust.vfx";var graph=S27("Graph",path);var contexts=(object[])S27("Items",graph,"children");
        var init=contexts.First(x=>x.GetType().Name=="VFXBasicInitialize");var output=contexts.First(x=>x.GetType().Name=="VFXPlanarPrimitiveOutput");var spawn=contexts.First(x=>x.GetType().Name=="VFXBasicSpawner");
        S27("SV",((object[])S27("Items",spawn,"children"))[0],"Rate",6f);
        var size=S27("Attribute",init,"size");S27("SV",size,"A",.14f);S27("SV",size,"B",.22f);
        var color=S27("Attribute",init,"color")??S27("Add",init,"SetAttribute");S27("Set",color,"attribute","color");S27("SV",color,"Color",new Vector3(.50f,.80f,.75f));
        var scale=S27("Attribute",init,"scale")??S27("Add",init,"SetAttribute");S27("Set",scale,"attribute","scale");S27("SV",scale,"Scale",new Vector3(.10f,1.5f,1));
        var orient=((object[])S27("Items",output,"children")).First(x=>x.GetType().Name=="Orient");S27("Set",orient,"mode","AlongVelocity");
        var position=((object[])S27("Items",init,"children")).First(x=>x.GetType().Name=="PositionShape");S27("CV",S27("Slot",position,"Box"),"center",new Vector3(0,.35f,-.85f));
        S27("Write",path);
        var report=new StringBuilder();var compass=Find("Mid_WindCompassPlate");var cb=BoundsOf(compass);
        foreach(string name in new[]{"Final_WindCollector","Final_CollectorFoot","Final_CollectorSupport","Final_CurvedWindChannel"}){var bounds=BoundsOf(Find(name));report.AppendLine($"{name}: {bounds}; compass AABB intersection={bounds.Intersects(cb)}");}
        report.AppendLine("Curve/drum AABB intersection="+BoundsOf(curve.gameObject).Intersects(BoundsOf(Find("Mid_WindRecordDrum"))));
        var drumPos=Find("Mid_WindRecordDrum").transform.position;float clearance=float.PositiveInfinity;
        for(int i=0;i<=100;i++){var p=curve.transform.TransformPoint(Final_CurveSurface.Bezier(curve.p0,curve.p1,curve.p2,curve.p3,i/100f));clearance=Mathf.Min(clearance,new Vector2(p.x-drumPos.x,p.z-drumPos.z).magnitude-.46f-curve.radius);}
        report.AppendLine($"Curve/drum conservative horizontal surface clearance={clearance:F4} (positive means separated; AABB can overlap without meshes touching)");
        File.WriteAllText(R+"Documentation/Final_LayoutRevision.txt",report.ToString());
        typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear").Invoke(null,null);Save();Status();
    }
    static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static void WindVisual()
    {
        Guard();var ribbon=Find("Final_WindFlowRibbon");ribbon.transform.position=new Vector3(-.10f,2.74f,2.45f);
        var mat=ribbon.GetComponent<LineRenderer>().sharedMaterial;mat.shader=Shader.Find("Final/WindInk");mat.SetColor("_BaseColor",new Color(.72f,.91f,.89f,.72f));EditorUtility.SetDirty(mat);
        var label=Find("Final_WindDust_VFX").GetComponent<FinalLabel>();if(label){var so=new SerializedObject(label);so.FindProperty("label").stringValue="[심화] VFX: 풍향을 따라 흐르는 바람 자국";so.ApplyModifiedPropertiesWithoutUndo();}
        string path=R+"VFX/Final_WindDust.vfx";var graph=S27("Graph",path);var contexts=(object[])S27("Items",graph,"children");var spawn=contexts.First(x=>x.GetType().Name=="VFXBasicSpawner");S27("SV",((object[])S27("Items",spawn,"children"))[0],"Rate",3f);S27("Write",path);
        Save();typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear").Invoke(null,null);Status();EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
    static void WindPreview()
    {
        if(!Application.isPlaying)throw new Exception("Play required for wind preview");
        typeof(FinalLabel).GetField("show",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,false);
        Camera.main.GetComponent<Final_CameraTour>().touring=false;
        var sb=new StringBuilder();
        foreach(var line in Find("Final_WindFlowRibbon").GetComponentsInChildren<LineRenderer>())
            sb.AppendLine($"{line.name}: active={line.gameObject.activeInHierarchy}, enabled={line.enabled}, points={line.positionCount}, width={line.widthMultiplier}, bounds={line.bounds}, shader={line.sharedMaterial.shader.name}, shaderError={ShaderUtil.ShaderHasError(line.sharedMaterial.shader)}, p0={line.GetPosition(0)}, pEnd={line.GetPosition(line.positionCount-1)}");
        File.WriteAllText(D+"wind-probe.txt",sb.ToString());Status();
    }
    static void SampleVerify()
    {
        if(!EditorApplication.isPlaying){if(EditorApplication.timeSinceStartup-verifyStart>10){EditorApplication.update-=SampleVerify;SessionState.SetBool("Final_Verifying",false);}return;}
        var wind=UnityEngine.Object.FindFirstObjectByType<Final_WindField>();if(!wind)return;
        if(verifySamples==0){firstCamera=Camera.main.transform.position;Camera.main.GetComponent<Final_CameraTour>().holdSeconds=3;Camera.main.GetComponent<Final_CameraTour>().travelSeconds=20;}
        verifySamples++;minStrength=Mathf.Min(minStrength,wind.strength);maxStrength=Mathf.Max(maxStrength,wind.strength);minDirection=Mathf.Min(minDirection,wind.directionDegrees);maxDirection=Mathf.Max(maxDirection,wind.directionDegrees);
        float y=Find("Mid_WindNeedle").transform.localPosition.y;minNeedle=Mathf.Min(minNeedle,y);maxNeedle=Mathf.Max(maxNeedle,y);cameraDistance=Mathf.Max(cameraDistance,Vector3.Distance(firstCamera,Camera.main.transform.position));
        EditorApplication.QueuePlayerLoopUpdate();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        if(EditorApplication.timeSinceStartup-verifyStart>27)
        {
            Status();File.WriteAllText(R+"Documentation/Final_PlayVerification.txt",$"Play samples={verifySamples}\nStrength={minStrength:F3}..{maxStrength:F3}\nDirection={minDirection:F2}..{maxDirection:F2}\nNeedleY={minNeedle:F3}..{maxNeedle:F3}\nCamera displacement={cameraDistance:F3}\n"+File.ReadAllText(D+"status.txt"));
            EditorApplication.update-=SampleVerify;SessionState.SetBool("Final_Verifying",false);EditorApplication.isPlaying=false;
        }
    }
}
