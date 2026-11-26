using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Use the S25 renderer only in Play Mode, restoring the previous quality pipeline on exit.</summary>
[ExecuteAlways]
public class S25_RenderPipelineScope : MonoBehaviour
{
    public RenderPipelineAsset pipeline;
    RenderPipelineAsset previous;
    bool applied;
    void OnEnable() { Apply(); }
    public void Apply()
    {
        if (!Application.isPlaying || !pipeline || applied) return;
        previous = QualitySettings.renderPipeline;
        QualitySettings.renderPipeline = pipeline;
        applied = true;
    }
    void OnDisable()
    {
        if (applied && QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previous;
        applied = false;
    }
}
