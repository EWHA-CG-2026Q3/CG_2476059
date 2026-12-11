using UnityEngine;

/// <summary>Two distinct mechanisms driven by the same wind field.</summary>
public static class Final_WindMechanism
{
    public static Matrix4x4 CarriagePose(Vector3 origin,Quaternion rotation,float strength)
    {
        return Matrix4x4.Translate(origin+Vector3.up*((strength-.5f)*.5f))
            *Matrix4x4.Rotate(rotation*Quaternion.Euler(0,0,Mathf.Lerp(-6,6,strength)));
    }
}
