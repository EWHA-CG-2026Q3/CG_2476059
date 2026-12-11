using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.VFX;

/// <summary>Scene-scoped rendering, restored on exit; shared project URP assets are never edited.</summary>
public sealed class Final_Atmosphere : MonoBehaviour
{
    public RenderPipelineAsset finalPipeline;
    public Final_WindField wind;
    public Volume volume;
    public VisualEffect flow;
    public Light sun;
    RenderPipelineAsset previous;bool applied;
    void OnEnable(){previous=QualitySettings.renderPipeline;if(finalPipeline){QualitySettings.renderPipeline=finalPipeline;applied=true;}}
    void Update()
    {
        if(!wind)return;
        float storm=wind.stormBlend;
        if(sun){sun.intensity=Mathf.Lerp(1.0f,.62f,storm);sun.color=Color.Lerp(new Color(1,.92f,.79f),new Color(.72f,.82f,1),storm);}
        if(volume&&volume.profile.TryGet<ColorAdjustments>(out var grade)){grade.colorFilter.value=Color.Lerp(new Color(1,.97f,.91f),new Color(.86f,.93f,1),storm);}
        if(flow)
        {
            // Local simulation space turns with the same direction shown by the vane.
            flow.transform.rotation=Quaternion.Euler(0,wind.directionDegrees,0);
            flow.playRate=Mathf.Lerp(.65f,1.6f,wind.strength);
        }
    }
    void OnDisable(){if(applied&&QualitySettings.renderPipeline==finalPipeline)QualitySettings.renderPipeline=previous;applied=false;}
}
