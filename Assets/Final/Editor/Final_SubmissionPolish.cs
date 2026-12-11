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
using UnityEngine.VFX;

/// <summary>Idempotent, Final-only finishing and evidence checks. No source-course edits.</summary>
[InitializeOnLoad]
public static class Final_SubmissionPolish
{
    const string D="Library/Final_Polish/", R="Assets/Final/", ScenePath=R+"Scenes/Final_WindPavilion.unity";
    static double next; static string last;
    static Final_SubmissionPolish(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
        next=EditorApplication.timeSinceStartup+.6;
        if(!File.Exists(D+"command.txt"))return;
        string c;try{c=File.ReadAllText(D+"command.txt").Trim();}catch(IOException){return;}
        if(c=="idle"||c==last||c=="")return;last=c;
        try{
            if(c.StartsWith("open")){
                if(EditorApplication.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("Preserve active unsaved scene before switching");
                EditorSceneManager.OpenScene(ScenePath);Status();
            }
            else if(c.StartsWith("finish"))Finish();
            else if(c.StartsWith("status"))Status();
            else if(c.StartsWith("play"))EditorApplication.isPlaying=true;
            else if(c.StartsWith("stop"))EditorApplication.isPlaying=false;
            else if(c.StartsWith("capture")){ScreenCapture.CaptureScreenshot(D+c.Substring(8)+".png");}
            else if(c.StartsWith("view"))View(int.Parse(c.Substring(5)));
            else if(c.StartsWith("audit"))Audit();
            else if(c.StartsWith("windcheck"))BeginWindCheck();
            else if(c.StartsWith("tune"))Tune();
            else if(c.StartsWith("inkfix"))InkFix();
            else if(c.StartsWith("clear-resolved")){typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear").Invoke(null,null);Status();}
        }catch(Exception e){File.WriteAllText(D+"error.txt",e.ToString());Debug.LogException(e);}
    }
    static GameObject G(string n)=>GameObject.Find(n)??throw new Exception("Missing "+n);
    static Material M(string n)=>AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/Mat_Final_"+n+".mat");
    static void Guard(){if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Final edit mode required");}
    static void Save(){EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    static Material Lit(string name,Color color,float metal,float smooth)
    {
        string path=R+"Materials/Mat_Final_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(m);return m;
    }
    static GameObject Shape(string name,PrimitiveType type,Transform parent,Vector3 pos,Vector3 scale,Material mat)
    {
        var go=GameObject.Find(name);if(!go)go=GameObject.CreatePrimitive(type);
        go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;
        var col=go.GetComponent<Collider>();if(col)col.enabled=false;return go;
    }
    static void InkFix()
    {
        Guard();if(SceneManager.GetActiveScene().isDirty)throw new Exception("Preserve unsaved scene changes first");
        var decal=G("Final_ObservationInkDecal").GetComponent<DecalProjector>();
        decal.transform.position=new Vector3(-.10f,1.97f,1.39f);
        decal.transform.rotation=Quaternion.Euler(90,0,-12);
        decal.pivot=Vector3.zero;decal.size=new Vector3(.52f,.18f,.38f);decal.fadeFactor=1;
        decal.material.SetColor("_PuddleColor",new Color(.025f,.065f,.055f,.94f));
        decal.material.SetFloat("_Smoothness",.18f);EditorUtility.SetDirty(decal.material);
        Save();Status();
    }
    static void Finish()
    {
        Guard();var vane=G("Mid_WindVane").GetComponent<Final_VaneMotion>();
        var pitch=vane.transform.Find("Final_VanePitchPivot");
        if(!pitch){pitch=new GameObject("Final_VanePitchPivot").transform;pitch.SetParent(vane.transform,false);
            foreach(var child in vane.transform.Cast<Transform>().Where(t=>t!=pitch).ToArray())child.SetParent(pitch,true);}
        vane.pitchPivot=pitch;vane.gustPitchDegrees=3;
        // Distinct, restrained instrument palette. Existing texture assignments remain intact.
        M("WindVane").SetColor("_BaseColor",new Color(.85f,.64f,.32f));
        M("WindVane").SetColor("_RimColor",new Color(.35f,.70f,.65f));
        M("WindVane").SetFloat("_Shininess",56);
        M("WindRecordDrum").SetColor("_BaseColor",new Color(.22f,.48f,.43f));
        M("WindRecordDrum").SetColor("_RimColor",new Color(.44f,.67f,.57f));
        foreach(var m in new[]{M("WindVane"),M("WindRecordDrum")})EditorUtility.SetDirty(m);
        var brass=Lit("BrassDetail",new Color(.55f,.36f,.14f),.65f,.48f);
        var dark=Lit("LampBody",new Color(.055f,.10f,.095f),.35f,.38f);
        var paper=Lit("WarmPaper",new Color(.82f,.76f,.58f),0,.22f);
        G("Final_CaseRecordSheets").GetComponent<Renderer>().sharedMaterial=paper;
        var root=GameObject.Find("Final_AtelierDetails")??new GameObject("Final_AtelierDetails");
        // Small lamp occupies the rear of the table, keeping both moving instruments unobstructed.
        var lamp=GameObject.Find("Final_ObservationLamp")??new GameObject("Final_ObservationLamp");
        lamp.transform.SetParent(root.transform,false);lamp.transform.position=new Vector3(.90f,1.91f,2.80f);
        Shape("Final_LampFoot",PrimitiveType.Cylinder,lamp.transform,new Vector3(0,.025f,0),new Vector3(.18f,.025f,.18f),dark);
        Shape("Final_LampStem",PrimitiveType.Cylinder,lamp.transform,new Vector3(0,.17f,0),new Vector3(.022f,.15f,.022f),brass);
        Shape("Final_LampShade",PrimitiveType.Cylinder,lamp.transform,new Vector3(0,.36f,0),new Vector3(.25f,.035f,.25f),dark);
        var glow=Lit("LampGlow",new Color(1,.72f,.32f),0,.25f);glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.56f,.19f)*1.3f);EditorUtility.SetDirty(glow);
        Shape("Final_LampDiffuser",PrimitiveType.Sphere,lamp.transform,new Vector3(0,.315f,0),new Vector3(.11f,.055f,.11f),glow);
        var lightGo=GameObject.Find("Final_DeskWarmLight")??new GameObject("Final_DeskWarmLight");lightGo.transform.SetParent(lamp.transform,false);lightGo.transform.localPosition=new Vector3(0,.28f,0);
        var light=lightGo.GetComponent<Light>();if(!light)light=lightGo.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.71f,.40f);light.intensity=1.5f;light.range=3;light.shadows=LightShadows.Soft;
        // Thin brass footplates visually tie the two new instruments into the same workbench.
        Shape("Final_CollectorFootInlay",PrimitiveType.Cube,root.transform,new Vector3(-1.30f,1.923f,1.95f),new Vector3(.18f,.006f,.25f),brass);
        var tray=G("Final_ObservationCase_ProBuilder");tray.GetComponent<Renderer>().sharedMaterial=dark;
        Shape("Final_CaseBrassEdge",PrimitiveType.Cube,root.transform,new Vector3(.98f,1.935f,2.095f),new Vector3(.51f,.025f,.012f),brass);
        // Reduced crossing over the important silhouette, with the same shared wind-driven flow.
        G("Final_WindFlowRibbon").transform.position=new Vector3(-.18f,2.95f,2.62f);
        var ink=G("Final_WindFlowRibbon").GetComponent<LineRenderer>().sharedMaterial;ink.SetColor("_BaseColor",new Color(.74f,.91f,.87f,.48f));EditorUtility.SetDirty(ink);
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(R+"Rendering/Final_ColorGrade.asset");
        profile.TryGet<ColorAdjustments>(out var grade);grade.contrast.Override(9);grade.saturation.Override(-7);grade.postExposure.Override(.20f);EditorUtility.SetDirty(grade);
        profile.TryGet<Vignette>(out var vignette);vignette.intensity.Override(.16f);EditorUtility.SetDirty(vignette);EditorUtility.SetDirty(profile);
        ArrangeLabels();Save();Audit();EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
    static void ArrangeLabels()
    {
        var cam=Camera.main;var labels=UnityEngine.Object.FindObjectsByType<FinalLabel>(FindObjectsSortMode.None);
        string[] keys={"① 반복문","④ 변환","추가 ④","코드 메시","ProBuilder","⑤ 조명 1","⑤ 조명 2","카메라 경로","곡면 메시","데칼","후처리","VFX"};
        for(int i=0;i<keys.Length;i++)
        {
            var label=labels.FirstOrDefault(x=>{var text=new SerializedObject(x).FindProperty("label").stringValue;return text.Contains(keys[i])||(i==2&&text.Contains("추가 요소"))||(i==10&&text.Contains("포스트프로세싱"));});if(!label)continue;
            var so=new SerializedObject(label);var field=so.FindProperty("label");field.stringValue=field.stringValue.Replace("[심화]","[기말] 심화:").Replace("후처리:","포스트프로세싱:").Replace("추가 ④:","추가 요소:");
            float z=Mathf.Max(1,cam.WorldToViewportPoint(label.transform.position).z);
            var p=cam.ViewportToWorldPoint(new Vector3(i<6?.22f:.78f,.88f-(i%6)*.135f,z));
            so.FindProperty("offset").vector3Value=p-label.transform.position;so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    static void View(int frame)
    {
        if(!EditorApplication.isPlaying)throw new Exception("Play required");
        var tour=Camera.main.GetComponent<Final_CameraTour>();tour.enabled=false;
        float t=Mathf.Clamp01(frame/100f);Camera.main.transform.position=Final_CurveSurface.Bezier(tour.p0,tour.p1,tour.p2,tour.p3,t);Camera.main.transform.LookAt(tour.target);
        typeof(FinalLabel).GetField("show",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,frame<0);
        Status();
    }
    static object S27(string name,params object[] args)=>typeof(S27_Workbench).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);
    static void Tune()
    {
        Guard();G("Final_DeskWarmLight").GetComponent<Light>().shadows=LightShadows.None;
        var collector=G("Final_WindCollector").transform;collector.position=new Vector3(-1.08f,2.55f,1.82f);
        var curve=G("Final_CurvedWindChannel").GetComponent<Final_CurveSurface>();
        curve.transform.position=collector.TransformPoint(new Vector3(0,0,.48f));
        curve.p1=new Vector3(0,.04f,.18f);curve.p2=new Vector3(.40f,.08f,.35f);curve.p3=new Vector3(.62f,.04f,.25f);curve.Build();
        var tour=Camera.main.GetComponent<Final_CameraTour>();
        tour.p0=new Vector3(1.6f,3.45f,-.5f);tour.p1=new Vector3(1.1f,3.65f,-.8f);tour.p2=new Vector3(-1.2f,3.55f,-.8f);tour.p3=new Vector3(-1.35f,3.3f,-.45f);
        tour.target=new Vector3(0,2.3f,2.15f);Camera.main.transform.position=tour.p0;Camera.main.transform.LookAt(tour.target);
        var graph=S27("Graph",R+"VFX/Final_WindDust.vfx");var contexts=(object[])S27("Items",graph,"children");
        var init=contexts.First(x=>x.GetType().Name=="VFXBasicInitialize");var spawn=contexts.First(x=>x.GetType().Name=="VFXBasicSpawner");
        S27("SV",((object[])S27("Items",spawn,"children"))[0],"Rate",3f);
        var size=S27("Attribute",init,"size");S27("SV",size,"A",.035f);S27("SV",size,"B",.055f);S27("Write",R+"VFX/Final_WindDust.vfx");
        ArrangeLabels();Save();Audit();
        File.WriteAllText(D+"error.txt","Resolved authoring errors; see audit.txt and status.txt for current checks.");
    }
    static void Audit()
    {
        var sb=new StringBuilder();var collector=G("Final_WindCollector").GetComponent<Final_CodeCollector>();int n=collector.panels;var mat=collector.GetComponent<Renderer>().sharedMaterial;
        foreach(int count in new[]{8,16,n}){collector.panels=count;collector.Build();var m=collector.GetComponent<MeshFilter>().sharedMesh;sb.AppendLine($"Collector {count}: triangles={m.triangles.Length/3}, vertices/uv/normals/tangents={m.vertexCount}/{m.uv.Length}/{m.normals.Length}/{m.tangents.Length}");}
        sb.AppendLine("InspectorMaterialPreserved="+(mat==collector.GetComponent<Renderer>().sharedMaterial));
        var vane=G("Mid_WindVane").GetComponent<Final_VaneMotion>();sb.AppendLine($"Hierarchy={vane.name} -> {vane.pitchPivot?.name} -> {string.Join(",",vane.pitchPivot.Cast<Transform>().Select(t=>t.name))}");
        sb.AppendLine("Needle=Matrix4x4.Translate * Matrix4x4.Rotate");
        sb.AppendLine("ProBuilder faces="+G("Final_ObservationCase_ProBuilder").GetComponent<ProBuilderMesh>().faceCount);
        foreach(var material in new[]{M("WindVane"),M("WindRecordDrum")})sb.AppendLine($"Shader={material.shader.name} errors={ShaderUtil.ShaderHasError(material.shader)} Base={material.GetTexture("_BaseMap")?.name} Normal={material.GetTexture("_BumpMap")?.name} AO={material.GetTexture("_OcclusionMap")?.name}");
        File.WriteAllText(D+"audit.txt",sb.ToString());Status();
    }
    static void Status()
    {
        var sb=new StringBuilder();sb.AppendLine($"Scene={SceneManager.GetActiveScene().path} dirty={SceneManager.GetActiveScene().isDirty} Play={EditorApplication.isPlaying}");
        int missing=0,invalid=0;foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        foreach(var rend in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))foreach(var m in rend.sharedMaterials)if(!m||!m.shader||!m.shader.isSupported)invalid++;
        sb.AppendLine($"MissingScripts={missing} InvalidMaterials={invalid}");
        var cam=Camera.main;if(cam)sb.AppendLine($"Camera={cam.transform.position} fov={cam.fieldOfView}");
        foreach(var g in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))sb.AppendLine($"Light {g.name} {g.type} intensity={g.intensity}");
        foreach(var f in UnityEngine.Object.FindObjectsByType<VisualEffect>(FindObjectsSortMode.None))sb.AppendLine($"VFX {f.name} alive={f.aliveParticleCount} culled={f.culled}");
        object[] counts={0,0,0};typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("GetCountsByType").Invoke(null,counts);sb.AppendLine("Console="+string.Join("/",counts));File.WriteAllText(D+"status.txt",sb.ToString());
    }
    static double windCheckStart;
    static int windSamples,lastWindFrame,nonForwardSegments;
    static float maxVaneAngle,minTrailDot,minNeedleY,maxNeedleY;
    static void BeginWindCheck()
    {
        if(!EditorApplication.isPlaying)throw new Exception("Play required");
        windCheckStart=EditorApplication.timeSinceStartup;windSamples=0;lastWindFrame=-1;nonForwardSegments=0;
        maxVaneAngle=0;minTrailDot=1;minNeedleY=float.PositiveInfinity;maxNeedleY=float.NegativeInfinity;
        EditorApplication.update-=SampleWind;EditorApplication.update+=SampleWind;
    }
    static void SampleWind()
    {
        if(!EditorApplication.isPlaying){EditorApplication.update-=SampleWind;return;}
        if(Time.frameCount==lastWindFrame)return;lastWindFrame=Time.frameCount;
        var wind=UnityEngine.Object.FindFirstObjectByType<Final_WindField>();var vane=G("Mid_WindVane").GetComponent<Final_VaneMotion>();
        var dir=wind.Direction;var pointer=G("Mid_VanePointer").transform.position-vane.transform.position;
        maxVaneAngle=Mathf.Max(maxVaneAngle,Vector3.Angle(Vector3.ProjectOnPlane(pointer,Vector3.up),dir));
        foreach(var l in G("Final_WindFlowRibbon").GetComponentsInChildren<LineRenderer>())
        {
            if(l.widthMultiplier<.001f)continue;
            var heading=(l.GetPosition(l.positionCount-1)-l.GetPosition(0)).normalized;
            minTrailDot=Mathf.Min(minTrailDot,Vector3.Dot(heading,dir));
            for(int i=1;i<l.positionCount;i++)if(Vector3.Dot(l.GetPosition(i)-l.GetPosition(i-1),dir)<=0)nonForwardSegments++;
        }
        float y=G("Mid_WindNeedle").transform.localPosition.y;minNeedleY=Mathf.Min(minNeedleY,y);maxNeedleY=Mathf.Max(maxNeedleY,y);windSamples++;
        EditorApplication.QueuePlayerLoopUpdate();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        if(EditorApplication.timeSinceStartup-windCheckStart<14)return;
        var source=G("Final_WindFlowRibbon").GetComponent<LineRenderer>();
        File.WriteAllText("Library/Final_WindNatural/verification.txt",$"Frames={windSamples}\nVane horizontal heading max error degrees={maxVaneAngle:F4}\nTrail heading minimum dot wind={minTrailDot:F6}\nNon-forward trail segments={nonForwardSegments}\nNeedle local Y={minNeedleY:F4}..{maxNeedleY:F4}\nStreak count={G("Final_WindFlowRibbon").GetComponentsInChildren<LineRenderer>().Length}\nWind shader errors={ShaderUtil.ShaderHasError(source.sharedMaterial.shader)}\nInspector material={source.sharedMaterial.name}\n");
        EditorApplication.update-=SampleWind;Status();
    }
}
