using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>10-second comparison. The local effect comes from the camera entering a real Box Volume.</summary>
public sealed class S28_PostProcessingDemo : MonoBehaviour
{
    public UniversalRenderPipelineAsset pipeline;
    public Camera mainCamera;
    public Text caption;
    public int captureFrame=-1;
    public Vector3 outside=new Vector3(0,2.25f,-4.4f);
    public Vector3 inside=new Vector3(0,2.25f,-.1f);
    RenderPipelineAsset previous;
    bool applied,previousRunInBackground;
    UniversalAdditionalCameraData data;
    void OnEnable()
    {
        if(!Application.isPlaying)return;
        previous=QualitySettings.renderPipeline;
        if(pipeline){QualitySettings.renderPipeline=pipeline;applied=true;}
        data=mainCamera.GetUniversalAdditionalCameraData();
        previousRunInBackground=Application.runInBackground;Application.runInBackground=true;
    }
    void Update(){ApplyFrame(captureFrame>=0?captureFrame:(int)(Mathf.Repeat(Time.timeSinceLevelLoad,10)*30));}
    public void ApplyFrame(int frame)
    {
        if(!mainCamera)return;
        if(!data)data=mainCamera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=frame>=60;
        float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(120,240,frame));
        mainCamera.transform.position=Vector3.Lerp(outside,inside,u);
        mainCamera.transform.LookAt(new Vector3(0,2.25f,2.0f));
        mainCamera.fieldOfView=Mathf.Lerp(65,75,u);
        if(caption)caption.text=frame<60?"POST PROCESSING: OFF":frame<120?"ON  |  OUTSIDE: COOL NIGHT":frame<240?"ON  |  ENTERING THE PAVILION":"ON  |  INSIDE: WARM LIGHT";
    }
    void OnDisable()
    {
        if(applied&&QualitySettings.renderPipeline==pipeline)QualitySettings.renderPipeline=previous;
        if(applied)Application.runInBackground=previousRunInBackground;
        applied=false;
    }
}
