using UnityEngine;
using System.Collections.Generic;

/// <summary>A swept open half-tube, not the course bilinear leaf/canopy patch.</summary>
[ExecuteAlways,RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public sealed class Final_CurveSurface : MonoBehaviour
{
    [Range(8,64)] public int pathSegments=24;
    [Range(4,24)] public int crossSegments=12;
    public Vector3 p0=new Vector3(0,0,0),p1=new Vector3(0,0,.35f),p2=new Vector3(.55f,-.12f,.45f),p3=new Vector3(.65f,-.18f,.9f);
    public float radius=.12f;
    Mesh mesh; bool dirty;
    public static Vector3 Bezier(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t){float s=1-t;return s*s*s*a+3*s*s*t*b+3*s*t*t*c+t*t*t*d;}
    void OnEnable()=>Build();void OnValidate()=>dirty=true;void Update(){if(dirty)Build();}
    public void Build()
    {
        dirty=false;int n=Mathf.Max(8,pathSegments),m=Mathf.Max(4,crossSegments);
        var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
        for(int i=0;i<=n;i++)
        {
            float t=(float)i/n;Vector3 c=Bezier(p0,p1,p2,p3,t);
            Vector3 tangent=(Bezier(p0,p1,p2,p3,Mathf.Min(1,t+.001f))-Bezier(p0,p1,p2,p3,Mathf.Max(0,t-.001f))).normalized;
            Vector3 side=Vector3.Cross(Vector3.up,tangent).normalized,up=Vector3.Cross(tangent,side).normalized;
            for(int j=0;j<=m;j++)
            {
                float u=(float)j/m,a=Mathf.PI*u;
                v.Add(c+radius*(side*Mathf.Cos(a)-up*Mathf.Sin(a)));uv.Add(new Vector2(u,t*3));
                if(i<n&&j<m){int k=i*(m+1)+j;tr.AddRange(new[]{k,k+m+1,k+1,k+1,k+m+1,k+m+2});}
            }
        }
        if(!mesh)mesh=new Mesh{name="Final_BezierSweptChannel",hideFlags=HideFlags.DontSave};
        mesh.Clear();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh=mesh;
    }
    void OnDisable(){if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
}
