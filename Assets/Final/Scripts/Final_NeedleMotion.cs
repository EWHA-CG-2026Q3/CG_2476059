using UnityEngine;

/// <summary>Different movement: explicit combined translation and rotation matrices, not a second vane instance.</summary>
public sealed class Final_NeedleMotion : MonoBehaviour
{
    public Final_WindField wind;
    public Transform recordingTip;
    Vector3 origin;Quaternion rotation;
    void Awake(){origin=transform.localPosition;rotation=transform.localRotation;}
    void Update()
    {
        if(!wind)return;
        Matrix4x4 pose=Final_WindMechanism.CarriagePose(origin,rotation,wind.strength);
        transform.localPosition=pose.MultiplyPoint3x4(Vector3.zero);
        transform.localRotation=pose.rotation;
        if(recordingTip)recordingTip.localRotation=Quaternion.Euler(0,0,-Mathf.Lerp(-6,6,wind.strength)*.65f);
    }
}
