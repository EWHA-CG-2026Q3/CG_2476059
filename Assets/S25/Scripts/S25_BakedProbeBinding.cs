using UnityEngine;

// Keep the externally baked cube map reference across scene reloads.
[ExecuteAlways, RequireComponent(typeof(ReflectionProbe))]
public sealed class S25_BakedProbeBinding : MonoBehaviour
{
    public Cubemap bakedCubemap;
    void OnEnable()
    {
        if (bakedCubemap) GetComponent<ReflectionProbe>().bakedTexture = bakedCubemap;
    }
}
