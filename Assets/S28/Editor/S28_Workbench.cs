using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.Recorder.Encoder;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.VFX;

[InitializeOnLoad]
public static class S28_Workbench
{
    const string R="Assets/S28/",D="Library/S28_Automation/",ScenePath=R+"Scenes/S28_Landscape.unity";
    static double next;
    static RecorderController recorder;
    static bool recording;
    static EditorWindow inspector;
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static S28_Workbench(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(recording)RecordTick();
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.5;
        if(!File.Exists(D+"command.txt"))return;string c;
        try{using(var s=new FileStream(D+"command.txt",FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var r=new StreamReader(s))c=r.ReadToEnd().Trim();}catch(IOException){return;}
        if(c==""||c=="idle"||c==SessionState.GetString("S28_Command",""))return;SessionState.SetString("S28_Command",c);
        try{
            if(c.StartsWith("build"))Build();
            else if(c.StartsWith("play"))EditorApplication.isPlaying=true;
            else if(c.StartsWith("stop")){if(recorder!=null)recorder.StopRecording();recording=false;EditorApplication.isPlaying=false;}
            else if(c.StartsWith("record"))Record();
            else if(c.StartsWith("status"))Status();
            else if(c.StartsWith("brighten"))Brighten();
            else if(c.StartsWith("off"))Preview(0);
            else if(c.StartsWith("outside"))Preview(100);
            else if(c.StartsWith("inside"))Preview(280);
            else if(c.StartsWith("capture"))ScreenCapture.CaptureScreenshot(D+"preview.png");
            else if(c.StartsWith("global"))ShowInspector("S28_Profile");
            else if(c.StartsWith("local"))ShowInspector("S28_Local_Profile");
            else if(c.StartsWith("snap"))InspectorCapture(c.Substring(5));
            else if(c.StartsWith("closeinspector")){if(inspector)inspector.Close();}
        }catch(Exception e){File.WriteAllText(D+"error.txt",e.ToString());Debug.LogException(e);}
    }
    static void Build()
    {
        if(Application.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("Current scene is playing or unsaved; preserve it before switching.");
        if(File.Exists(ScenePath))throw new Exception("S28 scene exists; not overwriting.");
        foreach(var dir in new[]{"Scenes","Profiles","Rendering"})if(!AssetDatabase.IsValidFolder(R+dir))AssetDatabase.CreateFolder("Assets/S28",dir);
        if(!AssetDatabase.CopyAsset("Assets/S27/Scenes/S27_Landscape.unity",ScenePath))throw new Exception("Could not copy S27 scene");
        EditorSceneManager.OpenScene(ScenePath);
        foreach(var v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include,FindObjectsSortMode.None))v.gameObject.SetActive(false);
        var global=ScriptableObject.CreateInstance<VolumeProfile>();global.name="S28_Profile";AssetDatabase.CreateAsset(global,R+"Profiles/S28_Profile.asset");
        var bloom=global.Add<Bloom>();bloom.threshold.Override(1);bloom.intensity.Override(1);bloom.scatter.Override(.7f);bloom.tint.Override(Color.white);
        var tone=global.Add<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
        var grade=global.Add<ColorAdjustments>();grade.contrast.Override(15);grade.colorFilter.Override(new Color32(200,220,255,255));grade.saturation.Override(-15);grade.postExposure.Override(.5f);
        var vignette=global.Add<Vignette>();vignette.color.Override(Color.black);vignette.center.Override(new Vector2(.5f,.5f));vignette.intensity.Override(.35f);vignette.smoothness.Override(.4f);vignette.rounded.Override(false);
        foreach(var component in global.components){AssetDatabase.AddObjectToAsset(component,global);EditorUtility.SetDirty(component);}EditorUtility.SetDirty(global);
        var gv=new GameObject("Global Volume").AddComponent<Volume>();gv.isGlobal=true;gv.priority=0;gv.weight=1;gv.sharedProfile=global;
        var local=ScriptableObject.CreateInstance<VolumeProfile>();local.name="S28_Local_Profile";AssetDatabase.CreateAsset(local,R+"Profiles/S28_Local_Profile.asset");
        var warm=local.Add<ColorAdjustments>();warm.colorFilter.Override(new Color32(255,210,170,255));warm.postExposure.Override(.3f);AssetDatabase.AddObjectToAsset(warm,local);EditorUtility.SetDirty(warm);EditorUtility.SetDirty(local);
        var lv=new GameObject("Pavilion Volume",typeof(BoxCollider)).AddComponent<Volume>();lv.isGlobal=false;lv.priority=1;lv.weight=1;lv.blendDistance=3;lv.sharedProfile=local;lv.transform.position=new Vector3(0,2,1.5f);var box=lv.GetComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(3.5f,4,3.5f);
        var current=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var pipeline=UnityEngine.Object.Instantiate(current);pipeline.name="S28_HDR_URP";pipeline.supportsHDR=true;AssetDatabase.CreateAsset(pipeline,R+"Rendering/S28_HDR_URP.asset");
        var cam=Camera.main;cam.gameObject.name="Main Camera";cam.allowHDR=true;cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;cam.GetUniversalAdditionalCameraData().volumeLayerMask=1;cam.GetUniversalAdditionalCameraData().volumeTrigger=cam.transform;
        var demo=new GameObject("S28_ComparisonDemo").AddComponent<S28_PostProcessingDemo>();demo.pipeline=pipeline;demo.mainCamera=cam;
        var canvas=new GameObject("S28_Status",typeof(Canvas),typeof(CanvasScaler));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
        var text=new GameObject("ComparisonPhase",typeof(RectTransform),typeof(Text)).GetComponent<Text>();text.transform.SetParent(canvas.transform,false);text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=24;text.color=new Color(.92f,.95f,1);text.raycastTarget=false;var rt=text.rectTransform;rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(28,-24);rt.sizeDelta=new Vector2(1100,50);demo.caption=text;
        demo.ApplyFrame(100);cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Clear();Status();EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
    static S28_PostProcessingDemo Demo()=>UnityEngine.Object.FindFirstObjectByType<S28_PostProcessingDemo>();
    static void Preview(int frame){if(!Application.isPlaying)throw new Exception("S28 Play required");Demo().captureFrame=frame;Demo().ApplyFrame(frame);Status();}
    static void Record()
    {
        if(!Application.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("S28 Play required");
        Application.runInBackground=true;Demo().captureFrame=0;Demo().ApplyFrame(0);
        var settings=ScriptableObject.CreateInstance<RecorderControllerSettings>();var movie=ScriptableObject.CreateInstance<MovieRecorderSettings>();movie.name="S28 Post Processing comparison";movie.Enabled=true;
        movie.EncoderSettings=new CoreEncoderSettings{Codec=CoreEncoderSettings.OutputCodec.MP4,EncodingQuality=CoreEncoderSettings.VideoEncodingQuality.High};movie.CaptureAlpha=false;movie.ImageInputSettings=new GameViewInputSettings{OutputWidth=1920,OutputHeight=1080};movie.AudioInputSettings.PreserveAudio=false;
        string path="Recordings/S28_PostProcessing_2476059";if(File.Exists(path+".mp4"))path+="_"+DateTime.Now.ToString("yyyyMMdd_HHmmss");movie.OutputFile=Path.GetFullPath(path);
        settings.AddRecorderSettings(movie);settings.SetRecordModeToFrameInterval(0,299);settings.FrameRate=30;settings.CapFrameRate=true;
        recorder=new RecorderController(settings);recorder.PrepareRecording();recording=recorder.StartRecording();
        File.WriteAllText(D+"recording.txt","Output="+movie.OutputFile+"\nStarted="+recording);
    }
    static int RecorderFrame()
    {
        var sessions=typeof(RecorderController).GetField("m_RecordingSessions",F).GetValue(recorder) as IEnumerable;if(sessions==null)return -1;
        foreach(var session in sessions)return (int)session.GetType().GetProperty("frameIndex",F).GetValue(session);return -1;
    }
    static void RecordTick()
    {
        if(!Application.isPlaying){if(recorder!=null)recorder.StopRecording();recording=false;return;}
        int frame=RecorderFrame();if(frame>=0)Demo().captureFrame=Mathf.Min(frame,299);
        EditorApplication.QueuePlayerLoopUpdate();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        if(frame>=300||!recorder.IsRecording()){
            recorder.StopRecording();recording=false;File.AppendAllText(D+"recording.txt","\nCompleted frames="+frame);Status();EditorApplication.isPlaying=false;
        }
    }
    static void ShowInspector(string name)
    {
        if(inspector)inspector.Close();
        Selection.activeObject=AssetDatabase.LoadAssetAtPath<VolumeProfile>(R+"Profiles/"+name+".asset");
        inspector=ScriptableObject.CreateInstance(typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow")) as EditorWindow;inspector.ShowUtility();inspector.position=new Rect(20,10,1100,810);inspector.Focus();
    }
    static void Brighten()
    {
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(R+"Profiles/S28_Profile.asset");profile.TryGet<ColorAdjustments>(out var color);color.postExposure.Override(.5f);EditorUtility.SetDirty(color);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);
        if(SceneManager.GetActiveScene().path==ScenePath&&!Application.isPlaying)EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        ShowInspector("S28_Profile");
    }
    static void InspectorCapture(string suffix)
    {
        if(!inspector)throw new Exception("Open the Profile Inspector first");Directory.CreateDirectory("Submissions/S28");var r=inspector.position;var image=new Texture2D((int)r.width,(int)r.height,TextureFormat.RGB24,false);image.SetPixels(UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(r.position,(int)r.width,(int)r.height));image.Apply();File.WriteAllBytes("Submissions/S28/"+suffix+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
    }
    static void Clear()=>typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear",F).Invoke(null,null);
    static void Status()
    {
        var sb=new StringBuilder();sb.AppendLine("Scene="+SceneManager.GetActiveScene().path+" Play="+Application.isPlaying);
        var camera=Camera.main;if(camera)sb.AppendLine($"PP={camera.GetUniversalAdditionalCameraData().renderPostProcessing} HDR={camera.allowHDR} Position={camera.transform.position}");
        foreach(var vol in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)){sb.AppendLine($"Volume {vol.name}: Global={vol.isGlobal}, Priority={vol.priority}, Blend={vol.blendDistance}, Weight={vol.weight}, Profile={vol.sharedProfile?.name}");foreach(var component in vol.sharedProfile.components)sb.AppendLine("  "+component.GetType().Name+" Active="+component.active);}
        foreach(var fx in UnityEngine.Object.FindObjectsByType<VisualEffect>(FindObjectsSortMode.None))sb.AppendLine($"VFX {fx.name}: {fx.aliveParticleCount} culled={fx.culled}");
        int missing=0;foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);sb.AppendLine("MissingScripts="+missing);
        object[] counts={0,0,0};typeof(Editor).Assembly.GetType("UnityEditor.LogEntries").GetMethod("GetCountsByType",F).Invoke(null,counts);sb.AppendLine("Console errors/warnings/logs="+string.Join("/",counts));
        File.WriteAllText(D+"status.txt",sb.ToString());
    }
}
