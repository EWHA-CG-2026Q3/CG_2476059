using UnityEngine;
using System.Collections.Generic;

/// <summary>Hollow faceted collector: four independent vertices per quad, UV seam at every panel.</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public sealed class Final_CodeCollector : MonoBehaviour
{
    [Range(6,32)] public int panels=12;
    [Min(.05f)] public float inletRadius=.34f, outletRadius=.13f, length=.48f;
    public float wall=.025f;
    Mesh mesh; bool dirty;
    void OnEnable()=>Build();
    void OnValidate()=>dirty=true;
    void Update(){if(dirty)Build();}
    public void Build()
    {
        dirty=false; panels=Mathf.Clamp(panels,6,32);
        var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        for(int i=0;i<panels;i++)
        {
            float a=2*Mathf.PI*i/panels,b=2*Mathf.PI*(i+1)/panels;
            Vector3 ia=P(a,inletRadius,0),ib=P(b,inletRadius,0),oa=P(a,outletRadius,length),ob=P(b,outletRadius,length);
            Vector3 ii=P(a,inletRadius-wall,0),ij=P(b,inletRadius-wall,0),oi=P(a,outletRadius-wall,length),oj=P(b,outletRadius-wall,length);
            Quad(v,uv,tri,ia,ib,ob,oa); // exterior
            Quad(v,uv,tri,ii,oi,oj,ij); // inside: opposite winding
            Quad(v,uv,tri,ia,ii,ij,ib); // inlet rim
            Quad(v,uv,tri,oa,ob,oj,oi); // outlet rim
        }
        if(!mesh)mesh=new Mesh{name="Final_Collector_FacetedUV",hideFlags=HideFlags.DontSave};
        mesh.Clear();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh=mesh; // Inspector material is deliberately untouched.
    }
    static Vector3 P(float a,float r,float z)=>new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
    public static void Quad(List<Vector3> v,List<Vector2> uv,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        int s=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
        t.AddRange(new[]{s,s+1,s+2,s,s+2,s+3});
    }
    void OnDisable(){if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
}
