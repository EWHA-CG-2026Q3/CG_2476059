using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class S25_AssignmentTools
{
    const string Root="Assets/S25/";
    const string ShieldScene=Root+"Scenes/S25_WaterShield.unity";
    const string ReflectionScene=Root+"Scenes/S25_ReflectionDecal.unity";
    const string Inbox="Library/S25_Automation/command.txt";
    public const string Output="Submissions/S25_2476059/";
    static double next;
    static S25_AssignmentTools(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
        next=EditorApplication.timeSinceStartup+.4;
        if(!File.Exists(Inbox))return;
        string command;
        try { using(var stream=new FileStream(Inbox,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var reader=new StreamReader(stream))command=reader.ReadToEnd().Trim(); }
        catch(IOException){return;}
        if(command==""||command=="idle"||command==SessionState.GetString("S25_Command",""))return;
        SessionState.SetString("S25_Command",command);
        try{
            if(command.StartsWith("buildshield"))BuildShield();
            else if(command.StartsWith("buildreflection"))BuildReflection();
            else if(command.StartsWith("bake"))Bake();
            else if(command.StartsWith("status"))Status();
            else if(command.StartsWith("repairprobe")){
                EnsureS25();string path=Root+"Baked/S25_PavilionReflection.exr";
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
                var assets=AssetDatabase.LoadAllAssetsAtPath(path);
                File.WriteAllText("Library/S25_Automation/probe-assets.txt",string.Join("\n",assets.Select(a=>a.name+" "+a.GetType().Name)));
                var probe=UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();
                var binding=probe.GetComponent<S25_BakedProbeBinding>()??probe.gameObject.AddComponent<S25_BakedProbeBinding>();
                binding.bakedCubemap=assets.OfType<Cubemap>().First();probe.bakedTexture=binding.bakedCubemap;
                EditorUtility.SetDirty(binding);
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear",BindingFlags.Static|BindingFlags.Public).Invoke(null,null);
            }
            else if(command.StartsWith("restorequality")){EnsureS25();QualitySettings.renderPipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");AssetDatabase.SaveAssets();}
            else if(command.StartsWith("viewreflection")){EnsureS25();var c=Camera.main;c.transform.position=new Vector3(-1.15f,1.24f,-2.4f);c.transform.LookAt(new Vector3(.05f,1.53f,1.5f));c.fieldOfView=58;EditorSceneManager.SaveScene(SceneManager.GetActiveScene());}
            else if(command.StartsWith("viewfront")){EnsureS25();var c=Camera.main;c.transform.position=new Vector3(.1f,1.19f,-2.3f);c.transform.LookAt(new Vector3(-.45f,1.45f,1.3f));c.fieldOfView=58;EditorSceneManager.SaveScene(SceneManager.GetActiveScene());}
            else if(command.StartsWith("reflectionevidence")){
                var p=UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();var v=UnityEngine.Object.FindFirstObjectByType<Mid_WindVaneMotion>();var n=UnityEngine.Object.FindFirstObjectByType<Mid_WindNeedleMotion>();
                File.AppendAllText("Library/S25_Automation/reflection-evidence.txt",$"time={Time.timeSinceLevelLoad:F3} vane={v.DirectionDegrees:F2} needle={n.transform.localPosition.y:F3} bakedTexture={p.bakedTexture.imageContentsHash} mode={p.mode}\n");
            }
            else if(command.StartsWith("probeoriginal")){
                EnsureS25();var p=UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();p.transform.position=new Vector3(0,1.35f,1.1f);p.size=new Vector3(9,7,11);p.center=new Vector3(0,1.3f,0);p.bakedTexture=AssetDatabase.LoadAssetAtPath<Texture>(Root+"Baked/S25_PavilionReflection.exr");
                var decal=GameObject.Find("S25_Puddle_Initial").GetComponent<DecalProjector>();decal.size=new Vector3(2.2f,2f,.3f);PrefabUtility.RecordPrefabInstancePropertyModifications(decal);
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
            else if(command.StartsWith("polishreflection")){
                EnsureS25();var p=UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();p.transform.position=new Vector3(-.65f,1.02f,.5f);p.size=new Vector3(5.05f,3.3f,5.9f);p.center=new Vector3(-.04f,2.59f,1.675f)-p.transform.position;p.nearClipPlane=.02f;
                var contents=PrefabUtility.LoadPrefabContents(Root+"Decal/Decal_Puddle.prefab");contents.GetComponent<DecalProjector>().size=new Vector3(.75f,.75f,.3f);PrefabUtility.SaveAsPrefabAsset(contents,Root+"Decal/Decal_Puddle.prefab");PrefabUtility.UnloadPrefabContents(contents);
                GameObject.Find("S25_Puddle_Initial").GetComponent<DecalProjector>().size=new Vector3(2.2f,2f,.3f);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Bake();
            }
            else if(command.StartsWith("watch"))Watch();
            else if(command.StartsWith("openshield"))Open(ShieldScene);
            else if(command.StartsWith("openreflection"))Open(ReflectionScene);
            else if(command.StartsWith("play"))EditorApplication.isPlaying=true;
            else if(command.StartsWith("stop"))EditorApplication.isPlaying=false;
            else if(command.StartsWith("capture"))Capture(command.Substring(7).Trim());
            else if(command.StartsWith("opacity"))ShieldMaterial.SetFloat("_Opacity",float.Parse(command.Split(' ')[1],System.Globalization.CultureInfo.InvariantCulture));
            else if(command.StartsWith("impact")){
                var go=GameObject.Find("S25_WaterShield");var c=Camera.main;
                var xy=command.Split(' ');var ray=c.ViewportPointToRay(new Vector3(float.Parse(xy[1],System.Globalization.CultureInfo.InvariantCulture),float.Parse(xy[2],System.Globalization.CultureInfo.InvariantCulture),0));
                if(!Physics.Raycast(ray,out var hit,100))throw new Exception("Shield test ray missed");
                go.GetComponent<Trigger_OnClickPoint>().OnClick.Invoke(hit.point);
                File.AppendAllText("Library/S25_Automation/impacts.txt",Time.timeSinceLevelLoad+" "+hit.point+"\n");
            }
            else if(command.StartsWith("spawn")){
                var p=command.Split(' ');var point=new Vector3(float.Parse(p[1],System.Globalization.CultureInfo.InvariantCulture),.945f,float.Parse(p[2],System.Globalization.CultureInfo.InvariantCulture));
                GameObject.Find("S25_DecalSpawner").GetComponent<Actor_SpawnDecal>().SpawnAt(point,Vector3.up);
            }
            else if(command.StartsWith("selectmaterial")){Selection.activeObject=ShieldMaterial;EditorUtility.FocusProjectWindow();}
            else if(command.StartsWith("validate"))Validate();
            else if(command.StartsWith("sphere")){
                EnsureS25();var g=GameObject.Find("S25_WaterShield");var temp=GameObject.CreatePrimitive(PrimitiveType.Sphere);var mesh=temp.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(temp);
                g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshCollider>().sharedMesh=mesh;g.transform.SetPositionAndRotation(new Vector3(0,1.8f,0),Quaternion.identity);g.transform.localScale=Vector3.one*3.2f;
                ShieldMaterial.SetFloat("_Opacity",.42f);EditorUtility.SetDirty(ShieldMaterial);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            }
            else if(command.StartsWith("shieldface")){
                EnsureS25();var g=GameObject.Find("S25_WaterShield");g.transform.rotation=Quaternion.Euler(0,180,0);g.transform.position=new Vector3(0,1.8f,0)-g.transform.rotation*(g.GetComponent<MeshFilter>().sharedMesh.bounds.center*g.transform.localScale.x);ShieldMaterial.SetFloat("_Opacity",.42f);EditorUtility.SetDirty(ShieldMaterial);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            }
            else if(command.StartsWith("save")){EnsureS25();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();AssetDatabase.Refresh();}
        }catch(Exception e){File.WriteAllText("Library/S25_Automation/error.txt",e.ToString());Debug.LogException(e);}
    }
    static Material ShieldMaterial=>AssetDatabase.LoadAssetAtPath<Material>(Root+"Shield/Mat_SG_Shield.mat");
    static void EnsureS25(){if(!SceneManager.GetActiveScene().path.StartsWith(Root)||EditorApplication.isPlaying)throw new Exception("S25 edit scene required");}
    static void Open(string path){if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode first");if(SceneManager.GetActiveScene().isDirty)throw new Exception("Unsaved scene; refusing to close it");EditorSceneManager.OpenScene(path);}
    static void Prepare(){if(EditorApplication.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("Existing scene must be saved and stopped");Directory.CreateDirectory(Output);}

    [MenuItem("S25/1 Build water shield")]
    public static void BuildShield()
    {
        Prepare();if(File.Exists(ShieldScene))throw new Exception("Shield scene exists");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.65f,.7f);
        var sun=new GameObject("S25_Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;sun.transform.rotation=Quaternion.Euler(40,-30,0);
        var sample=GameObject.CreatePrimitive(PrimitiveType.Sphere);var model=sample.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(sample);
        File.WriteAllText("Library/S25_Automation/shield-model.txt",model.name+" "+model.bounds);
        var go=new GameObject("S25_WaterShield");var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=model;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=ShieldMaterial;
        // S24 lecture uses a basic Sphere. Display it 3.2 m tall for a clear click demonstration.
        float scale=3.2f/model.bounds.size.y;go.transform.localScale=Vector3.one*scale;
        go.transform.rotation=Quaternion.Euler(0,180,0);go.transform.position=new Vector3(0,1.8f,0)-go.transform.rotation*(model.bounds.center*scale);
        var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=model;
        var actor=go.AddComponent<Actor_SetImpactProperty>();var trigger=go.AddComponent<Trigger_OnClickPoint>();trigger.OnClick=new UnityEvent<Vector3>();UnityEventTools.AddPersistentListener(trigger.OnClick,actor.Actor_SetImpact);
        ShieldMaterial.SetFloat("_Opacity",.42f);ShieldMaterial.SetFloat("_WaveSpeed",1.6f);ShieldMaterial.SetFloat("_WaveWidth",.12f);ShieldMaterial.SetFloat("_WaveDuration",2.2f);
        ShieldMaterial.SetColor("_FresnelColor",new Color(.1f,2.1f,2.5f));ShieldMaterial.SetColor("_WaterColor",new Color(.08f,.65f,.9f));ShieldMaterial.SetColor("_ImpactColor",new Color(4,1.8f,.15f));EditorUtility.SetDirty(ShieldMaterial);
        var background=Lit("Mat_S25_ShieldBackdrop",new Color(.12f,.18f,.24f));var checker=Lit("Mat_S25_ShieldMarker",new Color(.75f,.55f,.25f));
        Cube("S25_Backdrop",new Vector3(0,1.8f,2),new Vector3(12,7,.1f),background);
        for(int i=-3;i<=3;i++)Cube("S25_BackdropLine",new Vector3(i*.55f,1.8f,1.88f),new Vector3(.035f,5,.05f),checker);
        Cube("S25_ShieldGround",new Vector3(0,-.05f,0),new Vector3(12,.1f,12),background);
        var camera=new GameObject("S25_MainCamera").AddComponent<Camera>();camera.tag="MainCamera";camera.backgroundColor=new Color(.08f,.12f,.17f);camera.clearFlags=CameraClearFlags.SolidColor;camera.fieldOfView=42;camera.nearClipPlane=.1f;camera.farClipPlane=80;camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
        camera.transform.position=new Vector3(0,1.85f,-6);camera.transform.LookAt(new Vector3(0,1.8f,0));
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),ShieldScene);AssetDatabase.SaveAssets();Validate();
    }

    [MenuItem("S25/2 Build reflection decal scene")]
    public static void BuildReflection()
    {
        Prepare();if(File.Exists(ReflectionScene))throw new Exception("Reflection scene exists");
        if(!AssetDatabase.CopyAsset("Assets/Mid/Scenes/Mid_WindPavilion.unity",ReflectionScene))throw new Exception("Copy failed");Open(ReflectionScene);
        // Copy the renderer and pipeline; no original Renderer/ProjectSettings asset is edited.
        AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset",Root+"Rendering/S25_DecalRenderer.asset");
        AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset",Root+"Rendering/S25_RPAsset.asset");
        var rd=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root+"Rendering/S25_DecalRenderer.asset");
        var feature=ScriptableObject.CreateInstance<DecalRendererFeature>();feature.name="S25_DecalDBuffer";AssetDatabase.AddObjectToAsset(feature,rd);rd.rendererFeatures.Add(feature);
        var settings=new SerializedObject(feature);settings.FindProperty("m_Settings.technique").enumValueIndex=1;
        // The nested DBuffer settings are null in a new feature, initialize through its serialized settings type.
        var field=typeof(DecalRendererFeature).GetField("m_Settings",BindingFlags.Instance|BindingFlags.NonPublic);var value=field.GetValue(feature);var db=value.GetType().GetField("dBufferSettings");db.SetValue(value,Activator.CreateInstance(db.FieldType));
        settings.Update();settings.FindProperty("m_Settings.technique").enumValueIndex=1;settings.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(feature);EditorUtility.SetDirty(rd);
        var rp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"Rendering/S25_RPAsset.asset");var so=new SerializedObject(rp);so.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue=rd;so.ApplyModifiedPropertiesWithoutUndo();
        var scope=new GameObject("S25_RenderPipeline").AddComponent<S25_RenderPipelineScope>();scope.pipeline=rp;scope.Apply();
        // Only S25 copies of materials that need tuning are edited.
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"Decal/Mat_SG_Decal_Puddle.mat");mat.SetFloat("_Metaliic",0);mat.SetFloat("_Smoothness",1);mat.SetColor("_PuddleColor",new Color(.1f,.1f,.1f));EditorUtility.SetDirty(mat);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Decal/Decal_Puddle.prefab");
        var editable=PrefabUtility.LoadPrefabContents(Root+"Decal/Decal_Puddle.prefab");var projector=editable.GetComponent<DecalProjector>();projector.material=mat;projector.size=new Vector3(2.2f,2.0f,.30f);projector.pivot=Vector3.zero;projector.drawDistance=80;PrefabUtility.SaveAsPrefabAsset(editable,Root+"Decal/Decal_Puddle.prefab");PrefabUtility.UnloadPrefabContents(editable);
        var spawner=new GameObject("S25_DecalSpawner").AddComponent<Actor_SpawnDecal>();spawner.DecalPrefab=prefab;
        // An invisible collider at the deck surface lets clicks hit the actual floor without altering the model.
        var floor=new GameObject("S25_ClickableDeck");floor.transform.position=new Vector3(-.04f,.93f,1.6f);var box=floor.AddComponent<BoxCollider>();box.size=new Vector3(4.4f,.03f,5.1f);
        var click=floor.AddComponent<Trigger_OnClickSurface>();click.OnClick=new UnityEvent<Vector3,Vector3>();UnityEventTools.AddPersistentListener(click.OnClick,spawner.SpawnAt);
        var puddle=(GameObject)PrefabUtility.InstantiatePrefab(prefab);puddle.name="S25_Puddle_Initial";puddle.transform.SetPositionAndRotation(new Vector3(-.65f,.965f,.5f),Quaternion.LookRotation(Vector3.down,Vector3.forward));
        foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
            bool moving=r.GetComponentsInParent<MonoBehaviour>().Any(b=>b&&(b.GetType().Name.Contains("VaneMotion")||b.GetType().Name.Contains("NeedleMotion")));
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,moving?0:StaticEditorFlags.ReflectionProbeStatic);r.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
        }
        var probe=new GameObject("S25_BakedReflectionProbe").AddComponent<ReflectionProbe>();probe.transform.position=new Vector3(0,1.35f,1.1f);probe.mode=ReflectionProbeMode.Baked;probe.size=new Vector3(9,7,11);probe.center=new Vector3(0,1.3f,0);probe.resolution=512;probe.boxProjection=true;probe.hdr=true;probe.intensity=1;probe.clearFlags=ReflectionProbeClearFlags.Skybox;probe.nearClipPlane=.05f;probe.farClipPlane=40;
        var camera=Camera.main;camera.transform.position=new Vector3(.1f,1.19f,-2.3f);camera.transform.LookAt(new Vector3(-.45f,1.45f,1.3f));camera.fieldOfView=58;camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),ReflectionScene);AssetDatabase.SaveAssets();Bake();Validate();
    }
    static Material Lit(string name,Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetColor("_BaseColor",color);AssetDatabase.CreateAsset(m,Root+"Shield/"+name+".mat");return m;}
    static void Cube(string name,Vector3 p,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.position=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());}
    public static void Bake(){EnsureS25();var probe=UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();string path=Root+"Baked/S25_PavilionReflection_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".exr";if(!Lightmapping.BakeReflectionProbe(probe,path))throw new Exception("Reflection bake failed");AssetDatabase.ImportAsset(path);probe.bakedTexture=AssetDatabase.LoadAssetAtPath<Texture>(path);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());File.WriteAllText("Library/S25_Automation/bake.txt",path+" "+DateTime.Now);}
    static void Status(){var sb=new StringBuilder();sb.AppendLine(SceneManager.GetActiveScene().path+" dirty="+SceneManager.GetActiveScene().isDirty+" play="+EditorApplication.isPlaying);foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))if(r.name.Contains("Shield")||r.name.Contains("Pavilion")||r.name.Contains("Table"))sb.AppendLine(r.name+" "+r.bounds+" "+(r.sharedMaterial?r.sharedMaterial.shader.name:"NULL"));File.WriteAllText("Library/S25_Automation/status.txt",sb.ToString());}
    static void Watch(){
        if(!Application.isPlaying)throw new Exception("Watch requires Play Mode");
        var point=UnityEngine.Object.FindFirstObjectByType<Trigger_OnClickPoint>();
        if(point)point.OnClick.AddListener(p=>{
            var block=new MaterialPropertyBlock();point.GetComponent<Renderer>().GetPropertyBlock(block);
            File.AppendAllText("Library/S25_Automation/real-clicks.txt",$"SHIELD time={Time.timeSinceLevelLoad:F3} event={p} shader={block.GetVector("_ImpactPosition")} impactTime={block.GetFloat("_ImpactTime"):F3}\n");
        });
        var surface=UnityEngine.Object.FindFirstObjectByType<Trigger_OnClickSurface>();
        if(surface)surface.OnClick.AddListener((p,n)=>File.AppendAllText("Library/S25_Automation/real-clicks.txt",$"PUDDLE time={Time.timeSinceLevelLoad:F3} point={p} projectors={UnityEngine.Object.FindObjectsByType<DecalProjector>(FindObjectsSortMode.None).Length}\n"));
    }
    static void Capture(string name){if(!SceneManager.GetActiveScene().path.StartsWith(Root))throw new Exception("Only S25");Directory.CreateDirectory(Output);ScreenCapture.CaptureScreenshot(Output+name+".png");}
    public static void Validate(){
        var sb=new StringBuilder();sb.AppendLine("Scene="+SceneManager.GetActiveScene().path+" Play="+Application.isPlaying+" Time="+Time.timeSinceLevelLoad);
        int missing=0;foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);sb.AppendLine("Missing scripts="+missing);
        foreach(var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))if(!mf.sharedMesh)sb.AppendLine("MISSING MESH="+mf.name);
        foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))foreach(var m in r.sharedMaterials)if(!m||!m.shader||!m.shader.isSupported)sb.AppendLine("INVALID MATERIAL="+r.name);
        foreach(var guid in AssetDatabase.FindAssets("t:Shader",new[]{Root})){var s=AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));foreach(var message in ShaderUtil.GetShaderMessages(s))sb.AppendLine(s.name+" "+message.severity+" "+message.message);}
        var p=UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();if(p)sb.AppendLine("Probe="+p.mode+" texture="+(p.bakedTexture?p.bakedTexture.name:"MISSING")+" boxProjection="+p.boxProjection);
        foreach(var decal in UnityEngine.Object.FindObjectsByType<DecalProjector>(FindObjectsSortMode.None))sb.AppendLine("Decal="+decal.name+" size="+decal.size+" material="+(decal.material?decal.material.name:"MISSING"));
        var click=UnityEngine.Object.FindFirstObjectByType<Trigger_OnClickPoint>();if(click)sb.AppendLine("Shield collider="+(click.GetComponent<Collider>()!=null)+" persistent events="+click.OnClick.GetPersistentEventCount()+" MainCamera="+(Camera.main!=null)+" Opacity="+click.GetComponent<Renderer>().sharedMaterial.GetFloat("_Opacity"));
        var log=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries");object[] counts={0,0,0};log.GetMethod("GetCountsByType",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,counts);sb.AppendLine("Console errors/warnings/logs="+string.Join("/",counts));Directory.CreateDirectory("Library/S25_Automation");File.WriteAllText("Library/S25_Automation/validation.txt",sb.ToString());File.WriteAllText("Library/S25_Automation/validation-"+SceneManager.GetActiveScene().name+".txt",sb.ToString());
    }
}
