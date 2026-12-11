using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Cubic Bezier camera tour; C toggles the tour, R restarts. First 30 seconds hold the overview for labels.</summary>
public sealed class Final_CameraTour : MonoBehaviour
{
    public Vector3 p0,p1,p2,p3,target;
    public bool touring=true;
    public float holdSeconds=30,travelSeconds=55;
    float start;Vector3 fixedPosition;Quaternion fixedRotation;
    void Start(){start=Time.time;fixedPosition=transform.position;fixedRotation=transform.rotation;}
    void Update()
    {
        if(Keyboard.current!=null){if(Keyboard.current.cKey.wasPressedThisFrame)touring=!touring;if(Keyboard.current.rKey.wasPressedThisFrame)start=Time.time;}
        if(!touring){transform.SetPositionAndRotation(fixedPosition,fixedRotation);return;}
        float elapsed=Time.time-start-holdSeconds;
        float u=elapsed<=0?0:Mathf.PingPong(elapsed/Mathf.Max(1,travelSeconds),1);
        transform.position=Final_CurveSurface.Bezier(p0,p1,p2,p3,Mathf.SmoothStep(0,1,u));
        transform.LookAt(target);
    }
}
