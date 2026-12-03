using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.SceneManagement;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.Recorder.Encoder;

// Editor-only authoring helper: edits native VFX Graph models, never substitutes ParticleSystem effects.
[InitializeOnLoad]
public static class S27_Workbench
{
    const string Root="Assets/S27/",Data="Library/S27_Automation/";
    static double next;
    static RecorderController recorder;
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static S27_Workbench(){EditorApplication.update+=Poll;}
    static void Poll(){
        if(recorder!=null&&recorder.IsRecording()){EditorApplication.QueuePlayerLoopUpdate();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();}
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.5;
        if(!File.Exists(Data+"command.txt"))return;string c;try{using(var s=new FileStream(Data+"command.txt",FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var r=new StreamReader(s))c=r.ReadToEnd().Trim();}catch(IOException){return;}
        if(c==""||c=="idle"||c==SessionState.GetString("S27_Command",""))return;SessionState.SetString("S27_Command",c);
        try{
            if(c.StartsWith("probe"))Probe();
            else if(c.StartsWith("configure"))Configure();
            else if(c.StartsWith("buildscene"))BuildScene();
            else if(c.StartsWith("record"))Record();
            else if(c.StartsWith("view")){if(Application.isPlaying||!SceneManager.GetActiveScene().path.StartsWith(Root))throw new Exception("S27 edit scene required");var cam=GameObject.Find("S27_Camera").GetComponent<Camera>();cam.transform.position=new Vector3(0,2.2f,-1.2f);cam.transform.LookAt(new Vector3(0,2.25f,2.4f));cam.fieldOfView=75;EditorSceneManager.SaveScene(SceneManager.GetActiveScene());ClearLogs();EditorApplication.ExecuteMenuItem("Window/General/Game");}
            else if(c.StartsWith("framegraph")){var w=Resources.FindObjectsOfTypeAll<EditorWindow>().First(x=>x.GetType().Name=="VFXViewWindow");Call(Get(w,"graphView"),"FrameAll");}
            else if(c.StartsWith("preview"))ScreenCapture.CaptureScreenshot(Data+"preview.png");
            else if(c.StartsWith("capture"))Capture();
            else if(c.StartsWith("play"))EditorApplication.isPlaying=true;
            else if(c.StartsWith("stop"))EditorApplication.isPlaying=false;
            else if(c.StartsWith("status"))Status();
            else if(c.StartsWith("openfirefly"))AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(Root+"S27_Firefly.vfx"));
        }catch(Exception e){File.WriteAllText(Data+"error.txt",e.ToString());Debug.LogException(e);}
    }
    static Type T(string n){return AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(n,false)).FirstOrDefault(t=>t!=null)??throw new Exception("Type not found: "+n);}
    static object Get(object o,string n){for(var t=o.GetType();t!=null;t=t.BaseType){var p=t.GetProperty(n,Flags|BindingFlags.DeclaredOnly);if(p!=null)return p.GetValue(o);var f=t.GetField(n,Flags|BindingFlags.DeclaredOnly);if(f!=null)return f.GetValue(o);}throw new Exception(o.GetType().Name+" member "+n);}
    static object Call(object o,string name,params object[] a){return Invoke(o.GetType(),o,name,a);}
    static object Static(string type,string name,params object[] a){return Invoke(T(type),null,name,a);}
    static object Invoke(Type type,object target,string name,object[] a){
        var methods=type.GetMethods(Flags).Where(m=>m.Name==name&&m.GetParameters().Length>=a.Length&&m.GetParameters().Skip(a.Length).All(p=>p.IsOptional));
        foreach(var m in methods){var ps=m.GetParameters();if(a.Where((v,i)=>v!=null&&!ps[i].ParameterType.IsInstanceOfType(v)).Any())continue;var args=new object[ps.Length];Array.Copy(a,args,a.Length);for(int i=a.Length;i<ps.Length;i++)args[i]=ps[i].DefaultValue;return m.Invoke(target,args);}throw new Exception(type.Name+" method "+name+"/"+a.Length);
    }
    static object[] Items(object o,string n){return ((IEnumerable)Get(o,n)).Cast<object>().ToArray();}
    static void Set(object o,string n,object v){
        FieldInfo field=null;for(var t=o.GetType();t!=null&&field==null;t=t.BaseType)field=t.GetField(n,Flags|BindingFlags.DeclaredOnly);
        if(field!=null){var ft=field.FieldType;if(ft.IsEnum)v=Enum.Parse(ft,v.ToString());else if(v!=null&&!ft.IsInstanceOfType(v))v=Convert.ChangeType(v,ft);}
        Call(o,"SetSettingValue",n,v);
    }
    static void Value(object slot,object value){slot.GetType().GetProperty("value",Flags).SetValue(slot,value);}
    static object Slot(object model,string name){var slots=Items(model,"inputSlots");return slots.FirstOrDefault(s=>string.Equals(((string)Get(s,"name")).TrimStart('_'),name.TrimStart('_'),StringComparison.OrdinalIgnoreCase))??throw new Exception(model.GetType().Name+" missing input "+name+"; available="+string.Join(",",slots.Select(s=>Get(s,"name"))));}
    static void SV(object model,string name,object value){Value(Slot(model,name),value);}
    static void CV(object slot,string name,object value){Value(Items(slot,"children").First(s=>string.Equals((string)Get(s,"name"),name,StringComparison.OrdinalIgnoreCase)),value);}
    static object Add(object parent,string type){var block=ScriptableObject.CreateInstance(T("UnityEditor.VFX.Block."+type));Call(parent,"AddChild",block);return block;}
    static void Enabled(object block,bool active){Value(Get(block,"activationSlot"),active);}
    static object Attribute(object parent,string attribute){return Items(parent,"children").FirstOrDefault(b=>b.GetType().Name=="SetAttribute"&&(string)Get(b,"attribute")==attribute);}
    static object Resource(string path){return Static("UnityEditor.VFX.VisualEffectObjectExtensions","GetResource",AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(path));}
    static object Graph(string path){return Static("UnityEditor.VFX.VisualEffectResourceExtensions","GetOrCreateGraph",Resource(path));}
    static void Write(string path){var graph=Graph(path);Call(graph,"UpdateSubAssets");Call(Resource(path),"WriteAsset");AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);}
    static void Probe(){
        if(!File.Exists(Root+"S27_Dust.vfx")){var template=UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.visualeffectgraph").assetPath+"/Editor/Templates/02_Simple_Loop.vfx";if(!AssetDatabase.CopyAsset(template,Root+"S27_Dust.vfx"))throw new Exception("Template copy failed: "+template);}
        var b=new StringBuilder();DumpModel(Graph(Root+"S27_Dust.vfx"),b,0);File.WriteAllText(Data+"graph-probe.txt",b.ToString());
    }
    static void Configure(){
        if(Application.isPlaying)throw new Exception("Exit Play Mode first");
        ConfigureGraph(Root+"S27_Dust.vfx",false);
        if(!File.Exists(Root+"S27_Firefly.vfx"))AssetDatabase.CopyAsset(Root+"S27_Dust.vfx",Root+"S27_Firefly.vfx");
        ConfigureGraph(Root+"S27_Firefly.vfx",true);AssetDatabase.SaveAssets();
    }
    static void ConfigureGraph(string path,bool firefly){
        var g=Graph(path);var contexts=Items(g,"children");
        var spawn=contexts.First(c=>c.GetType().Name=="VFXBasicSpawner");var init=contexts.First(c=>c.GetType().Name=="VFXBasicInitialize");var update=contexts.First(c=>c.GetType().Name=="VFXBasicUpdate");var output=contexts.First(c=>c.GetType().Name=="VFXPlanarPrimitiveOutput");
        SV(Items(spawn,"children").First(),"Rate",firefly?.5f:20f);
        var data=Call(init,"GetData");Set(data,"capacity",firefly?10u:300u);Set(data,"boundsMode","Manual");var space=data.GetType().GetProperty("space",Flags);space.SetValue(data,Enum.Parse(space.PropertyType,"Local"));
        CV(Slot(init,"bounds"),"center",new Vector3(0,1.5f,0));CV(Slot(init,"bounds"),"size",new Vector3(3.5f,4,3.5f));
        var life=Attribute(init,"lifetime");SV(life,"A",firefly?4f:8f);SV(life,"B",firefly?6f:12f);
        var position=Items(init,"children").First(b=>b.GetType().Name=="PositionShape");Set(position,"shape","OrientedBox");Set(position,"positionMode","Volume");CV(Slot(position,"Box"),"center",new Vector3(0,1.5f,0));CV(Slot(position,"Box"),"size",new Vector3(3,3,3));
        var velocity=Items(init,"children").First(b=>b.GetType().Name=="VelocityDirection");SV(velocity,"MinSpeed",0f);SV(velocity,"MaxSpeed",.02f);
        var size=Attribute(init,"size");if(size==null){size=Add(init,"SetAttribute");Set(size,"attribute","size");Set(size,"Random","Uniform");}SV(size,"A",firefly?.03f:.001f);SV(size,"B",firefly?.05f:.01f);
        if(firefly){var color=Attribute(init,"color");if(color==null){color=Add(init,"SetAttribute");Set(color,"attribute","color");}SV(color,"Color",new Vector3(91f/255,191f/255,0)*Mathf.Pow(2,4.7f));}
        foreach(var gravity in Items(update,"children").Where(b=>b.GetType().Name=="Gravity"))Enabled(gravity,false);
        var drag=Items(update,"children").First(b=>b.GetType().Name=="Drag");SV(drag,"dragCoefficient",.5f);
        var turbulence=Items(update,"children").FirstOrDefault(b=>b.GetType().Name=="Turbulence")??Add(update,"Turbulence");SV(turbulence,"Intensity",firefly?.6f:.1f);SV(turbulence,"frequency",firefly?.4f:.5f);SV(turbulence,"Drag",1f);
        Set(output,"blendMode",firefly?"Additive":"Alpha");
        foreach(var curve in Items(output,"children").Where(b=>b.GetType().Name=="AttributeFromCurve")){
            string attribute=(string)Get(curve,"attribute");if(attribute=="size"){Enabled(curve,false);continue;}if(attribute!="color"){Enabled(curve,false);continue;}
            Enabled(curve,true);var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},firefly?new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,1f/6),new GradientAlphaKey(0,2f/6),new GradientAlphaKey(1,3f/6),new GradientAlphaKey(0,4f/6),new GradientAlphaKey(1,5f/6),new GradientAlphaKey(0,1)}:new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(80f/255,.5f),new GradientAlphaKey(0,1)});SV(curve,"Color",gradient);
        }
        // Put Initialize and Output alongside each other for the required graph-window screenshot.
        var positions=new[]{new Vector2(-390,0),new Vector2(0,0),new Vector2(-390,300),new Vector2(490,0)};
        var ordered=new[]{spawn,init,update,output};for(int i=0;i<ordered.Length;i++){var so=new SerializedObject((UnityEngine.Object)ordered[i]);so.FindProperty("m_UIPosition").vector2Value=positions[i];so.FindProperty("m_UICollapsed").boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();}
        var ui=Get(g,"UIInfos") as UnityEngine.Object;if(ui){var so=new SerializedObject(ui);so.FindProperty("groupInfos").arraySize=0;so.ApplyModifiedPropertiesWithoutUndo();}
        Write(path);var b=new StringBuilder();DumpModel(Graph(path),b,0);DumpModel(Call(Items(Graph(path),"children").First(c=>c.GetType().Name=="VFXBasicInitialize"),"GetData"),b,0);File.WriteAllText(Data+(firefly?"firefly":"dust")+"-configured.txt",b.ToString());
    }
    static void BuildScene(){
        if(Application.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("Current scene is playing or unsaved; protected");
        Directory.CreateDirectory(Root+"Scenes");AssetDatabase.Refresh();string path=Root+"Scenes/S27_Landscape.unity";
        if(!File.Exists(path)&&!AssetDatabase.CopyAsset("Assets/S13/S13_Landscape.unity",path))throw new Exception("Scene copy failed");EditorSceneManager.OpenScene(path);
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())if(!new[]{"Pavilion","Lamp_Light","Plane_Ground","Directional Light"}.Contains(root.name))root.SetActive(false);
        var table=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(t=>t.parent==null&&t.name=="Table");if(table){table.gameObject.SetActive(true);foreach(Transform child in table)child.gameObject.SetActive(child.name=="Model");}
        foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        RenderSettings.fog=false;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.15f,.17f,.20f);
        var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.intensity=.65f;
        foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){light.shadows=LightShadows.None;}
        foreach(string name in new[]{"S27_Dust","S27_Firefly"}){
            var go=GameObject.Find(name);if(!go)go=new GameObject(name);go.transform.position=new Vector3(0,.85f,1.5f);var vfx=go.GetComponent<VisualEffect>();if(!vfx)vfx=go.AddComponent<VisualEffect>();vfx.visualEffectAsset=AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(Root+name+".vfx");vfx.resetSeedOnPlay=false;vfx.startSeed=name=="S27_Dust"?2476059u:2476060u;
        }
        var cam=new GameObject("S27_Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.gameObject.AddComponent<AudioListener>();cam.transform.position=new Vector3(.15f,2.15f,-1.7f);cam.transform.LookAt(new Vector3(0,2.3f,1.5f));cam.fieldOfView=62;cam.nearClipPlane=.1f;cam.farClipPlane=60;cam.useOcclusionCulling=false;
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();ClearLogs();EditorApplication.ExecuteMenuItem("Window/General/Game");Status();
    }
    static void ClearLogs(){typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear",Flags).Invoke(null,null);}
    static void Record(){
        if(!Application.isPlaying||!SceneManager.GetActiveScene().path.StartsWith(Root))throw new Exception("S27 Play Mode required");
        Application.runInBackground=true;var settings=ScriptableObject.CreateInstance<RecorderControllerSettings>();var movie=ScriptableObject.CreateInstance<MovieRecorderSettings>();movie.name="S27 Game View";movie.Enabled=true;movie.EncoderSettings=new CoreEncoderSettings{Codec=CoreEncoderSettings.OutputCodec.MP4,EncodingQuality=CoreEncoderSettings.VideoEncodingQuality.High};movie.CaptureAlpha=false;movie.ImageInputSettings=new GameViewInputSettings{OutputWidth=1920,OutputHeight=1080};string output="Recordings/S27_DustFirefly_2476059";if(File.Exists(output+".mp4"))output+="_Final";movie.OutputFile=Path.GetFullPath(output);movie.AudioInputSettings.PreserveAudio=false;settings.AddRecorderSettings(movie);settings.SetRecordModeToFrameInterval(0,299);settings.FrameRate=30;settings.CapFrameRate=true;recorder=new RecorderController(settings);recorder.PrepareRecording();recorder.StartRecording();File.WriteAllText(Data+"recording.txt","Started "+DateTime.Now+" "+movie.OutputFile);
    }
    static void Capture(){Directory.CreateDirectory("Submissions/S27");var window=EditorWindow.focusedWindow;var r=window&&window.GetType().Name=="VFXViewWindow"?window.position:EditorGUIUtility.GetMainWindowPosition();var image=new Texture2D((int)r.width,(int)r.height,TextureFormat.RGB24,false);image.SetPixels(UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(r.position,(int)r.width,(int)r.height));image.Apply();File.WriteAllBytes("Submissions/S27/S27_Firefly_Graph_2476059.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
    static void DumpModel(object m,StringBuilder b,int depth){
        b.AppendLine(new string(' ',depth*2)+m.GetType().FullName+" name="+Get(m,"name"));
        if(m is UnityEngine.Object u){var so=new SerializedObject(u);var p=so.GetIterator();bool enter=true;while(p.NextVisible(enter)){enter=false;if(p.depth==0)b.AppendLine("  setting "+p.name+" = "+(p.propertyType==SerializedPropertyType.String?p.stringValue:p.propertyType==SerializedPropertyType.Enum?p.enumValueIndex.ToString():p.propertyType==SerializedPropertyType.Integer?p.longValue.ToString():p.propertyType==SerializedPropertyType.Boolean?p.boolValue.ToString():p.propertyType.ToString()));}}
        try{foreach(var s in Items(m,"inputSlots"))DumpSlot(s,b,depth+1);}catch{}
        foreach(var child in Items(m,"children"))DumpModel(child,b,depth+1);
    }
    static void DumpSlot(object s,StringBuilder b,int depth){var v=Get(s,"value");b.AppendLine(new string(' ',depth*2)+"SLOT "+Get(s,"name")+" type="+(v==null?"null":v.GetType().FullName)+" value="+v);foreach(var c in Items(s,"children"))DumpSlot(c,b,depth+1);}
    static void Status(){var b=new StringBuilder(SceneManager.GetActiveScene().path+" Play="+Application.isPlaying+"\n");foreach(var v in UnityEngine.Object.FindObjectsByType<VisualEffect>(FindObjectsSortMode.None))b.AppendLine(v.name+" alive="+v.aliveParticleCount+" culled="+v.culled+" asset="+(v.visualEffectAsset?v.visualEffectAsset.name:"MISSING"));int missing=0;foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);b.AppendLine("Missing scripts="+missing);foreach(var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))if(!mf.sharedMesh)b.AppendLine("MISSING MESH="+mf.name);foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))foreach(var m in r.sharedMaterials)if(!m||!m.shader||!m.shader.isSupported)b.AppendLine("INVALID MATERIAL="+r.name);var log=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries");object[] counts={0,0,0};log.GetMethod("GetCountsByType",Flags).Invoke(null,counts);b.AppendLine("Console errors/warnings/logs="+string.Join("/",counts));if(recorder!=null)b.AppendLine("Recording="+recorder.IsRecording());File.WriteAllText(Data+"status.txt",b.ToString());}
}
