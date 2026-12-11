using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Collections;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.Recorder.Encoder;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Submission capture only. Never saves scene objects or changes the project pipeline.</summary>
[InitializeOnLoad]
public static class Final_SubmissionCapture
{
    const string D="Library/Final_Submit_InkFix_20261212/", O="Submissions/Final_20261212_InkFix/";
    static RecorderController recorder;
    static bool recording,previousBackground;
    static string last;
    static double next,lastProgress,stableSince;
    static int lastFrame=-1;
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    static Final_SubmissionCapture(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(recording)Tick();
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
        next=EditorApplication.timeSinceStartup+.4;
        if(!File.Exists(D+"command.txt"))return;
        string c;try{c=File.ReadAllText(D+"command.txt").Trim();}catch(IOException){return;}
        if(c=="idle"||c==last||c=="")return;last=c;
        try{
            if(c=="play"){
                if(SceneManager.GetActiveScene().path!="Assets/Final/Scenes/Final_WindPavilion.unity"||SceneManager.GetActiveScene().isDirty)throw new Exception("Saved Final scene required");
                EditorApplication.isPlaying=true;
            }
            else if(c=="record")Start();
            else if(c=="stop"){Finish();EditorApplication.isPlaying=false;}
        }catch(Exception e){File.WriteAllText(D+"capture-error.txt",e.ToString());Debug.LogException(e);}
    }
    static void Start()
    {
        if(!Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/Final/Scenes/Final_WindPavilion.unity")throw new Exception("Final Play required");
        Directory.CreateDirectory(O);Directory.CreateDirectory("Recordings");
        previousBackground=Application.runInBackground;Application.runInBackground=true;
        var camera=Camera.main;var tour=camera.GetComponent<Final_CameraTour>();tour.enabled=true;tour.touring=true;
        typeof(Final_CameraTour).GetField("start",F).SetValue(tour,Time.time);
        camera.transform.position=tour.p0;camera.transform.LookAt(tour.target);
        typeof(FinalLabel).GetField("show",F).SetValue(null,true);
        var settings=ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movie=ScriptableObject.CreateInstance<ImageRecorderSettings>();movie.Enabled=true;
        movie.OutputFormat=ImageRecorderSettings.ImageRecorderOutputFormat.JPEG;movie.JpegQuality=95;
        movie.CaptureAlpha=false;movie.imageInputSettings=new GameViewInputSettings{OutputWidth=1920,OutputHeight=1080};
        string path="Library/Final_Submit_InkFix_20261212/Frames_"+DateTime.Now.ToString("HHmmss")+"/Frame_";
        movie.OutputFile=Path.GetFullPath(path)+DefaultWildcard.Frame;settings.AddRecorderSettings(movie);settings.SetRecordModeToFrameInterval(0,3599);settings.FrameRate=30;settings.FrameRatePlayback=FrameRatePlayback.Constant;settings.CapFrameRate=false;
        overview=detail=end=false;recorder=new RecorderController(settings);recorder.PrepareRecording();recording=recorder.StartRecording();lastFrame=-1;stableSince=EditorApplication.timeSinceStartup;
        File.WriteAllText(D+"recording.txt","Output="+movie.OutputFile+"\nStarted="+recording);
    }
    static int Frame()
    {
        var sessions=typeof(RecorderController).GetField("m_RecordingSessions",F).GetValue(recorder) as IEnumerable;
        if(sessions!=null)foreach(var session in sessions)return (int)session.GetType().GetProperty("frameIndex",F).GetValue(session);
        return -1;
    }
    static bool overview,detail,end;
    static void Tick()
    {
        if(!Application.isPlaying){Finish();return;}
        int frame=Frame();
        typeof(FinalLabel).GetField("show",F).SetValue(null,frame<900);
        if(frame>=960&&!overview){overview=true;ScreenCapture.CaptureScreenshot(O+"Final_Overview.png");Points("Final_Overview_Points.json");}
        if(frame>=1740&&!detail){detail=true;ScreenCapture.CaptureScreenshot(O+"Final_Detail.png");Points("Final_Detail_Points.json");}
        if(frame>=2520&&!end){end=true;ScreenCapture.CaptureScreenshot(O+"Final_TourEnd.png");}
        double now=EditorApplication.timeSinceStartup;
        if(frame!=lastFrame){lastFrame=frame;stableSince=now;}
        if(now-lastProgress>.7){lastProgress=now;File.WriteAllText(D+"progress.txt",$"Frame={frame} / 3600\nSeconds={frame/30f:F2}\n");}
        EditorApplication.QueuePlayerLoopUpdate();
        if(frame>=3599&&now-stableSince>1.2){Finish();EditorApplication.isPlaying=false;}
    }
    static void Points(string file)
    {
        string[] names={"Mid_WindRecordDrum","Mid_WindVane","Mid_WindNeedle","Final_WindCollector","Final_ObservationCase_ProBuilder","Final_CurvedWindChannel","Final_ObservationInkDecal","Final_WindDust_VFX"};
        var sb=new StringBuilder("{\n");
        foreach(var name in names){var go=GameObject.Find(name);if(!go)continue;var p=Camera.main.WorldToViewportPoint(go.transform.position);sb.AppendLine($"\"{name}\": [{p.x.ToString("F5",System.Globalization.CultureInfo.InvariantCulture)},{p.y.ToString("F5",System.Globalization.CultureInfo.InvariantCulture)},{p.z.ToString("F5",System.Globalization.CultureInfo.InvariantCulture)}],");}
        File.WriteAllText(O+file,sb.ToString().TrimEnd('\r','\n',',')+"\n}");
    }
    static void Finish()
    {
        if(!recording)return;
        recorder.StopRecording();recording=false;Application.runInBackground=previousBackground;
        File.AppendAllText(D+"recording.txt","\nFinalized=True\nLastFrame="+lastFrame);
    }
}
