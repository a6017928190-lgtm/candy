using UnityEngine;
using System.Collections.Generic;

// Stable collider remains in place; only the cosmetic shell is broken and regenerated.
public class SquishCrispy : MonoBehaviour
{
    private Transform shell;
    private Transform filling;
    private GameObject cracks;
    private readonly List<Transform> flakes=new List<Transform>();
    private readonly List<Vector3> flakeOrigins=new List<Vector3>();
    private readonly List<Vector3> flakeDirections=new List<Vector3>();
    private float crackedAt=-100f;
    private Material crust;
    private Mesh ShardMesh(Vector2 a,Vector2 b,Vector2 c){
        // Irregular triangular wafer with a real edge thickness; double-sided closed mesh.
        var v=new[]{new Vector3(a.x,.025f,a.y),new Vector3(b.x,.025f,b.y),new Vector3(c.x,.025f,c.y),new Vector3(a.x,-.025f,a.y),new Vector3(b.x,-.025f,b.y),new Vector3(c.x,-.025f,c.y)};
        var tr=new[]{0,2,1,3,4,5,0,1,4,0,4,3,1,2,5,1,5,4,2,0,3,2,3,5};
        Mesh m=new Mesh{name="Broken crunchy wax shard"};m.vertices=v;m.triangles=tr;m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    public void Setup(SquishKind kind){
        Color tint=SquishPad.Colors[(int)kind];
        crust=SquishArt.Mat("Crunchy shell shard",tint,.45f);
        Color soft=kind==SquishKind.CrispyPopsicle?new Color(.83f,.96f,.68f):Color.Lerp(tint,new Color(1f,.86f,.87f),.65f);
        Material inside=SquishArt.Mat("Soft exposed filling",soft,.16f);
        shell=new GameObject("Brittle icing and decorations").transform;shell.SetParent(transform,false);
        filling=new GameObject("Soft interior").transform;filling.SetParent(transform,false);
        SquishShapes.Core(kind,filling,inside);filling.localScale=new Vector3(.92f,.88f,.92f);filling.localPosition=Vector3.down*.015f;
        filling.gameObject.SetActive(false);
        SquishShapes.Make(kind,shell,false);
        if(kind==SquishKind.CrispyPopsicle)SquishShapes.PopsicleStick(transform);
        cracks=new GameObject("Crack pattern");cracks.transform.SetParent(transform,false);
        Material seam=SquishArt.Mat("Cracked shell seam",Color.Lerp(tint,new Color(.16f,.22f,.16f),.65f),.04f);
        // Radial zigzag cracks follow each specific toy's top silhouette instead of a generic square.
        const int sectors=9;
        Vector2 centre=kind==SquishKind.CrispyPopsicle?new Vector2(0,.2f):Vector2.zero;
        for(int i=0;i<sectors;i++){
            float a=(i*2*Mathf.PI/sectors)+.1f;Vector2 edge=SquishShapes.Outline(kind,a)-centre;
            Vector2 side=new Vector2(-edge.y,edge.x).normalized;
            Vector2 p0=centre+edge*.09f,p1=centre+edge*.31f+side*.08f,p2=centre+edge*.50f-side*.08f,p3=centre+edge*.72f+side*.05f,p4=centre+edge*.90f;
            var line=new GameObject("Jagged shell seam").AddComponent<LineRenderer>();line.transform.SetParent(cracks.transform,false);line.useWorldSpace=false;line.sharedMaterial=seam;line.startWidth=.036f;line.endWidth=.02f;line.positionCount=5;line.numCornerVertices=2;
            line.SetPositions(new[]{new Vector3(p0.x,.437f,p0.y),new Vector3(p1.x,.437f,p1.y),new Vector3(p2.x,.423f,p2.y),new Vector3(p3.x,.388f,p3.y),new Vector3(p4.x,.30f,p4.y)});
            for(int j=0;j<2;j++){
                float angle=a+(j-.5f)*.26f;Vector2 radial=SquishShapes.Outline(kind,angle)-centre;Vector2 mid=centre+radial*(j==0?.46f:.72f);Vector2 tangent=new Vector2(-radial.y,radial.x).normalized;
                float w=j==0?.20f:.24f;
                GameObject shard=new GameObject("Irregular wax shell flake");shard.transform.SetParent(transform,false);shard.AddComponent<MeshFilter>().sharedMesh=ShardMesh(-tangent*w-radial.normalized*.13f,tangent*w-radial.normalized*.12f,radial.normalized*(.19f+j*.05f));shard.AddComponent<MeshRenderer>().sharedMaterial=crust;
                Vector3 origin=new Vector3(mid.x,j==0?.408f:.34f,mid.y);shard.transform.localPosition=origin;shard.SetActive(false);flakes.Add(shard.transform);flakeOrigins.Add(origin);flakeDirections.Add(new Vector3(radial.x,0,radial.y).normalized);
            }
        }
        cracks.SetActive(false);
    }
    public bool Crack(){if(Time.time-crackedAt<3.4f)return false;crackedAt=Time.time;cracks.SetActive(true);foreach(var flake in flakes)flake.gameObject.SetActive(true);return true;}
    void Update(){
        if(cracks==null)return;
        float age=Time.time-crackedAt;bool active=age>=0&&age<3.4f;
        cracks.SetActive(active&&age<.38f);
        shell.gameObject.SetActive(!active||age<.30f);
        filling.gameObject.SetActive(active&&age>=.25f);
        for(int i=0;i<flakes.Count;i++){
            bool stuck=i%3==0;bool show=active&&(stuck?age>=.30f:age>=.06f&&age<.76f);flakes[i].gameObject.SetActive(show);if(!show)continue;
            float t=Mathf.Max(0,age-.06f);Vector3 dir=flakeDirections[i];
            if(stuck){flakes[i].localPosition=flakeOrigins[i]+dir*.08f+Vector3.down*.055f;flakes[i].localRotation=Quaternion.Euler(i*13%24,0,i*9%25);flakes[i].localScale=Vector3.one;}
            else{flakes[i].localPosition=flakeOrigins[i]+dir*t*1.5f+Vector3.up*(t*2.2f-3.8f*t*t);flakes[i].localRotation=Quaternion.Euler(t*300,i*37,t*230);flakes[i].localScale=Vector3.one*Mathf.Clamp01(1-t/.78f);}
        }
    }
}
