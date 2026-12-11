using UnityEngine;

/// <summary>Bounded actual history: each line stores the strength sampled at that time.</summary>
public sealed class Final_RecordHistory : MonoBehaviour
{
    public Final_WindField wind;
    public Material ink;
    public int slots=24;
    public float sampleSeconds=1.8f;
    float next;int cursor;
    LineRenderer[] marks;
    void Start(){marks=new LineRenderer[slots];next=Time.time+.8f;}
    void Update()
    {
        if(!wind||Time.time<next)return;next=Time.time+sampleSeconds;
        int index=cursor++%slots;
        if(!marks[index])
        {
            var g=new GameObject("Sample_"+index);g.transform.SetParent(transform,false);
            var l=g.AddComponent<LineRenderer>();l.useWorldSpace=false;l.positionCount=2;l.startWidth=l.endWidth=.006f;l.sharedMaterial=ink;l.numCapVertices=2;l.generateLightingData=true;marks[index]=l;
        }
        // A front-facing strip on the drum: line height encodes measured strength, chronological columns wrap.
        float x=Mathf.Lerp(-.29f,.29f,index/(float)(slots-1));
        float z=FrontSurface(x)-.004f;
        marks[index].SetPosition(0,new Vector3(x,.06f,z));
        marks[index].SetPosition(1,new Vector3(x,.06f+wind.strength*.34f,z));
    }
    float FrontSurface(float x)
    {
        // Intersect the vertical sample column with the actual polygon outline;
        // a fixed Z plane would float in front of the curved/faceted outer columns.
        var drum=GetComponent<Final_WindRecordDrum>();int n=drum?drum.Sides:12;
        var filter=GetComponent<MeshFilter>();float radius=filter.sharedMesh.bounds.max.x;
        float front=float.PositiveInfinity;
        for(int i=0;i<n;i++)
        {
            float a=2*Mathf.PI*i/n,b=2*Mathf.PI*(i+1)/n;
            float ax=radius*Mathf.Cos(a),bx=radius*Mathf.Cos(b);
            if(Mathf.Abs(bx-ax)<.00001f)continue;
            float u=(x-ax)/(bx-ax);
            if(u>=0&&u<=1)front=Mathf.Min(front,Mathf.Lerp(radius*Mathf.Sin(a),radius*Mathf.Sin(b),u));
        }
        return float.IsInfinity(front)?-.46f:front;
    }
}
