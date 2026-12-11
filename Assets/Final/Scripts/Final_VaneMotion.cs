using UnityEngine;

/// <summary>Parent pivot rotation inherited by its beam, tail and pointer.</summary>
public sealed class Final_VaneMotion : MonoBehaviour
{
    public Final_WindField wind;
    public Transform pitchPivot;
    [Range(0,8)] public float gustPitchDegrees=3;
    Quaternion origin;
    Quaternion pitchOrigin;
    void Awake(){origin=transform.localRotation;if(pitchPivot)pitchOrigin=pitchPivot.localRotation;}
    void Update()
    {
        // The authored pointer faces local +X; the shared wind's zero heading is world +Z.
        // This basis correction makes the vane point along the ribbon / particle flow.
        if(wind)transform.localRotation=origin*Quaternion.Euler(0,wind.directionDegrees-90,0);
        // Yaw pivot -> pitch pivot -> vane parts: two inherited transform levels.
        // A small pitch represents the hinged plate responding to stronger gusts.
        if(wind&&pitchPivot)pitchPivot.localRotation=pitchOrigin*Quaternion.Euler(0,0,-gustPitchDegrees*wind.strength);
    }
}
