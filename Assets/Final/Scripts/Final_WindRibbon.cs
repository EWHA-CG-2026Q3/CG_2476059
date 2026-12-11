using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Soft air streaks advected by the instruments' shared wind; no curled ribbon.</summary>
[RequireComponent(typeof(LineRenderer))]
public sealed class Final_WindRibbon : MonoBehaviour
{
    public Final_WindField wind;
    const int StreamCount=8, Points=16;
    sealed class Gust
    {
        public LineRenderer line;
        public Vector3 head;
        public float age,life,length,width,speed,seed;
    }
    Gust[] gusts;
    System.Random random;
    Camera viewer;
    float Range(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());

    void Awake()
    {
        random=new System.Random(2476059);viewer=Camera.main;
        var source=GetComponent<LineRenderer>();gusts=new Gust[StreamCount];
        for(int i=0;i<StreamCount;i++)
        {
            var line=source;
            if(i>0){var child=new GameObject("AirStreak_"+i);child.transform.SetParent(transform,false);line=child.AddComponent<LineRenderer>();}
            line.sharedMaterial=source.sharedMaterial; // Preserve Inspector material.
            line.useWorldSpace=true;line.positionCount=Points;line.textureMode=LineTextureMode.Stretch;
            line.alignment=LineAlignment.View;line.numCapVertices=2;line.numCornerVertices=0;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
            line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.3f,.7f),new Keyframe(.65f,1),new Keyframe(1,0));
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.90f,.3f),new GradientAlphaKey(.65f,.8f),new GradientAlphaKey(0,1)});
            line.colorGradient=gradient;
            var gust=new Gust{line=line};gusts[i]=gust;Respawn(gust);
            gust.age=Range(0,gust.life);gust.head+=(wind?wind.Direction:Vector3.forward)*gust.age*.65f;
        }
    }

    void Respawn(Gust gust)
    {
        Vector3 dir=wind?wind.Direction:Vector3.forward,side=Vector3.Cross(Vector3.up,dir);
        gust.age=0;gust.life=Range(1.6f,3.3f);gust.length=Range(.20f,.48f);
        gust.width=Range(.022f,.034f);gust.speed=Range(.85f,1.20f);gust.seed=Range(0,100);
        gust.head=transform.position-dir*Range(.8f,1.3f)+side*Range(-.75f,.75f)+Vector3.up*Range(-.16f,.28f);
    }

    void LateUpdate()
    {
        if(!wind)return;
        Vector3 dir=wind.Direction,side=Vector3.Cross(Vector3.up,dir);
        float strength=wind.strength;
        for(int i=0;i<gusts.Length;i++)
        {
            var gust=gusts[i];gust.age+=Time.deltaTime;
            if(gust.age>=gust.life)Respawn(gust);
            // Integrate velocity: changing heading never rotates/teleports a whole ribbon.
            gust.head+=dir*(Mathf.Lerp(.48f,1.05f,strength)*gust.speed*Time.deltaTime);
            float t=gust.age/gust.life;
            float fade=Mathf.SmoothStep(0,1,t/.20f)*(1-Mathf.SmoothStep(0,1,(t-.68f)/.32f));
            float density=Mathf.Clamp01(Mathf.Lerp(3,8,strength)-i);
            float near=viewer?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1.1f,Vector3.Distance(viewer.transform.position,gust.head))):1;
            gust.line.widthMultiplier=gust.width*fade*density*near;
            float length=gust.length*Mathf.Lerp(.8f,1.2f,strength);
            for(int j=0;j<Points;j++)
            {
                float u=j/(float)(Points-1),tail=1-u;
                // Millimetres of irregular cross-flow, never a loop or spiral.
                float bend=(Mathf.PerlinNoise(gust.seed+u*.7f,Time.time*.32f)-.5f)*.028f*tail;
                gust.line.SetPosition(j,gust.head-dir*(tail*length)+side*bend);
            }
        }
    }
}
