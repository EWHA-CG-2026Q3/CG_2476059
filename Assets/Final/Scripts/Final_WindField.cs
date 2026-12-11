using UnityEngine;

/// <summary>Shared synthetic wind, not real weather or a physics simulation.</summary>
public sealed class Final_WindField : MonoBehaviour
{
    [Range(0,1)] public float strength;
    public float directionDegrees;
    public float stormBlend;
    public Vector3 Direction => Quaternion.Euler(0,directionDegrees,0)*Vector3.forward;
    void Update()
    {
        float t=Time.timeSinceLevelLoad;
        stormBlend=Mathf.SmoothStep(0,1,0.5f+0.5f*Mathf.Sin(t*0.075f-1.2f));
        float gust=Mathf.PerlinNoise(t*0.095f,3.7f);
        strength=Mathf.Clamp01(0.13f+0.47f*gust+0.36f*stormBlend+0.08f*Mathf.Sin(t*1.1f));
        directionDegrees=20+48*Mathf.Sin(t*0.16f)+24*(Mathf.PerlinNoise(8.2f,t*0.12f)-0.5f);
    }
}
