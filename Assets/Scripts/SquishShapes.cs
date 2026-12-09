using UnityEngine;
using System.Collections.Generic;

// Every model is a distinct, original low-poly sculpt, shared by the world, build preview and shop thumbnail.
public static class SquishShapes
{
    const int N=96;
    static readonly Dictionary<SquishKind,Mesh> bodyMeshes=new Dictionary<SquishKind,Mesh>();
    static readonly Dictionary<SquishKind,Mesh> colliders=new Dictionary<SquishKind,Mesh>();
    static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static Material Tint(string name,Color c,float gloss=.4f){string key=name+ColorUtility.ToHtmlStringRGBA(c)+gloss; if(!materials.TryGetValue(key,out Material m)||m==null){m=SquishArt.Mat(name,c,gloss);materials[key]=m;}return m;}
    static Vector2[] Polygon(params float[] coords){var p=new Vector2[coords.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Vector2(coords[i*2],coords[i*2+1]);return p;}
    static readonly Vector2[] Berry=Polygon(0,-1.36f, .52f,-1.14f,1.04f,-.60f,1.29f,.05f,1.23f,.66f,.88f,1.09f,.38f,1.22f,0,1.05f,-.38f,1.22f,-.88f,1.09f,-1.23f,.66f,-1.29f,.05f,-1.04f,-.60f,-.52f,-1.14f);
    static readonly Vector2[] Toast=Polygon(-.90f,-1.22f,.90f,-1.22f,1.06f,-1.02f,1.06f,.40f,1.32f,.63f,1.32f,.92f,.99f,1.20f,.53f,1.35f,-.53f,1.35f,-.99f,1.20f,-1.32f,.92f,-1.32f,.63f,-1.06f,.40f,-1.06f,-1.02f);
    static readonly Vector2[] Bunny=Polygon(0,-1.13f,.72f,-1.04f,1.18f,-.65f,1.27f,-.19f,1.09f,.31f,.79f,.53f,.80f,1.23f,.68f,1.62f,.48f,1.72f,.31f,1.54f,.24f,.64f,-.24f,.64f,-.31f,1.54f,-.48f,1.72f,-.68f,1.62f,-.80f,1.23f,-.79f,.53f,-1.09f,.31f,-1.27f,-.19f,-1.18f,-.65f,-.72f,-1.04f);
    static readonly Vector2[] Crystal=Polygon(0,-1.36f,.95f,-.70f,1.12f,.43f,0,1.37f,-1.12f,.43f,-.95f,-.70f);
    static float Cross(Vector2 a,Vector2 b){return a.x*b.y-a.y*b.x;}
    static float RayRadius(Vector2 d,Vector2[] p){float best=0;for(int i=0;i<p.Length;i++){Vector2 a=p[i],e=p[(i+1)%p.Length]-a;float den=Cross(d,e);if(Mathf.Abs(den)<.00001f)continue;float t=Cross(a,e)/den,u=Cross(a,d)/den;if(t>best&&u>=0&&u<=1)best=t;}return best>0?best:1.15f;}
    static readonly Vector2[] Crown=Polygon(-1.22f,-.90f,1.22f,-.90f,1.40f,1.12f,.64f,.42f,0,1.46f,-.64f,.42f,-1.40f,1.12f);
    static float Raw(SquishKind k,float a){Vector2 d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));if(k==SquishKind.PrizeCrown)return RayRadius(d,Crown);switch(SquishPad.BaseShape(k)){
        case SquishKind.StrawberryMochi:case SquishKind.CrispyStrawberry:return RayRadius(d,Berry);
        case SquishKind.CrispyToast:return RayRadius(d,Toast);
        case SquishKind.BunnyBun:return RayRadius(d,Bunny)*.91f;
        case SquishKind.CrispyCrystal:return RayRadius(d,Crystal);
        case SquishKind.CrispyStar:return RayRadius(d,Star());
        case SquishKind.CrispyFlower:return 1.04f+.27f*Mathf.Cos(5*(a-Mathf.PI/2));
        case SquishKind.CloudMarshmallow:return 1.12f+.13f*Mathf.Cos(5*a+.8f)+.06f*Mathf.Cos(3*a);
        case SquishKind.CrispyEgg:return 1.15f+.13f*Mathf.Cos(3*a+.6f)+.07f*Mathf.Sin(2*a);
        case SquishKind.BlueJelly:return 1.16f/Mathf.Pow(Mathf.Pow(Mathf.Abs(d.x),4)+Mathf.Pow(Mathf.Abs(d.y),4),.25f);
        case SquishKind.CrispyPopsicle:return 1f/Mathf.Pow(Mathf.Pow(Mathf.Abs(d.x)/1.02f,3.4f)+Mathf.Pow(Mathf.Abs(d.y)/1.30f,3.4f),1f/3.4f);
        case SquishKind.RainbowSlime:case SquishKind.CrispyRainbow:return 1.22f+.06f*Mathf.Sin(3*a);
        default:return 1.24f;}}
    static Vector2[] star;
    static Vector2[] Star(){if(star==null){star=new Vector2[10];for(int i=0;i<10;i++){float a=Mathf.PI/2+i*Mathf.PI/5;float r=i%2==0?1.46f:.67f;star[i]=new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);}}return star;}
    public static Vector2 Outline(SquishKind k,float a){float step=2*Mathf.PI/N;float r=(Raw(k,a-step)*.22f+Raw(k,a)*.56f+Raw(k,a+step)*.22f);return new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r)+(k==SquishKind.CrispyPopsicle?new Vector2(0,.20f):Vector2.zero);}
    static Mesh MakeMesh(SquishKind k,bool collision){
        // Rounded dome with broad, walkable top; no rectangular base under the silhouette.
        float[] sizes=collision?new[]{1f,1f}:new[]{.72f,.91f,1f,1f,.91f,.73f,.44f};
        float[] heights=collision?new[]{-.72f,0f}:new[]{-.33f,-.27f,-.12f,.12f,.28f,.37f,.40f};
        var v=new List<Vector3>();var tris=new List<int>();
        for(int r=0;r<sizes.Length;r++)for(int i=0;i<N;i++){Vector2 o=Outline(k,i*2*Mathf.PI/N);float scale=sizes[r];if(!collision&&k==SquishKind.CaramelPudding&&r>=3)scale*=Mathf.Lerp(1,.82f,(r-3)/3f);v.Add(new Vector3(o.x*scale,heights[r],o.y*scale));}
        for(int r=0;r<sizes.Length-1;r++)for(int i=0;i<N;i++){int a=r*N+i,b=r*N+(i+1)%N,c=a+N,d=b+N;tris.Add(a);tris.Add(c);tris.Add(b);tris.Add(b);tris.Add(c);tris.Add(d);}
        int bottom=v.Count;v.Add(new Vector3(0,heights[0],0));int top=v.Count;v.Add(new Vector3(0,collision?0:.415f,0));int last=(sizes.Length-1)*N;
        for(int i=0;i<N;i++){tris.Add(bottom);tris.Add(i);tris.Add((i+1)%N);tris.Add(top);tris.Add(last+(i+1)%N);tris.Add(last+i);}
        Mesh mesh=new Mesh{name=collision?"Toy footprint collider":"Rounded sculpt - "+k};mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    public static Mesh Footprint(SquishKind k){if(!colliders.TryGetValue(k,out Mesh mesh)||mesh==null){mesh=MakeMesh(k,true);colliders[k]=mesh;}return mesh;}
    public static void Core(SquishKind k,Transform t,Material m){if(!bodyMeshes.TryGetValue(k,out Mesh mesh)||mesh==null){mesh=MakeMesh(k,false);bodyMeshes[k]=mesh;}var o=new GameObject("Sculpted toy body");o.transform.SetParent(t,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=m;}
    static void Dot(string name,Transform t,float x,float z,float size,Material m,float y=.417f){SquishArt.Ball(name,t,new Vector3(x,y,z),new Vector3(size,.055f,size),m);}
    static void Face(Transform t,float z,float y){Material dark=Tint("Chocolate face",new Color(.22f,.15f,.19f),.12f);Material blush=Tint("Rosy cheeks",new Color(.99f,.48f,.53f),.33f);for(int i=-1;i<=1;i+=2){Dot("Shiny candy eye",t,i*.25f,z,.145f,dark,y);Dot("Cheek",t,i*.43f,z-.14f,.16f,blush,y);}for(int i=-2;i<=2;i++)Dot("Smile",t,i*.054f,z-.20f+.021f*i*i,.066f,dark,y);}
    public static void PopsicleStick(Transform t){SquishArt.Round("Rounded wooden ice pop stick",t,new Vector3(0,-.06f,-1.43f),new Vector3(.36f,.16f,1.13f),.075f,Tint("Biscuit wood",new Color(.83f,.62f,.36f),.16f));}
    public static void Make(SquishKind k,Transform t,bool includeStick=true){
        Color color=SquishPad.Colors[(int)k];Material m=Tint("Toy coat",color,.50f), pale=Tint("Vanilla",new Color(.99f,.94f,.82f),.35f),pink=Tint("Pink sugar",new Color(.96f,.56f,.72f),.46f),dark=Tint("Dark chocolate",new Color(.23f,.16f,.18f),.2f);
        if(k==SquishKind.CrispyToast)m=Tint("Toasted crust",new Color(.73f,.41f,.20f),.34f);
        if(k==SquishKind.CrispyEgg)m=pale;
        if(k==SquishKind.CrispyWatermelon)m=Tint("Melon green",new Color(.40f,.76f,.42f),.43f);
        Core(k,t,m);
        switch(SquishPad.BaseShape(k)){
            case SquishKind.StrawberryMochi:case SquishKind.CrispyStrawberry:
                for(int i=0;i<5;i++){float a=i*1.2566f;var leaf=SquishArt.Ball("Berry leaf",t,new Vector3(Mathf.Cos(a)*.29f,.36f,.72f+Mathf.Sin(a)*.19f),new Vector3(.59f,.15f,.35f),SquishWorld.leaf);leaf.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);}
                for(int i=0;i<7;i++){float a=i*2.399f;float r=.50f+(i%2)*.23f;Dot("Cream seed",t,Mathf.Cos(a)*r,Mathf.Sin(a)*r+.13f,.075f,pale,.40f);}break;
            case SquishKind.CaramelPudding:
                SquishArt.Ball("Caramel glaze",t,new Vector3(0,.35f,0),new Vector3(1.91f,.16f,1.91f),Tint("Caramel",new Color(.62f,.34f,.15f),.68f));break;
            case SquishKind.BlueJelly:
                for(int i=0;i<3;i++)SquishArt.Ball("Blueberry",t,new Vector3((i-1)*.43f,.40f,.44f),new Vector3(.37f,.19f,.37f),Tint("Blueberry purple",new Color(.35f,.36f,.72f),.6f));break;
            case SquishKind.CloudMarshmallow:break;
            case SquishKind.BunnyBun:
                for(int i=-1;i<=1;i+=2)SquishArt.Ball("Pink ear",t,new Vector3(i*.43f,.30f,1.0f),new Vector3(.23f,.085f,.60f),pink);break;
            case SquishKind.CrispyToast:{Transform inset=new GameObject("Cream bread interior").transform;inset.SetParent(t,false);inset.localScale=new Vector3(.79f,.30f,.80f);inset.localPosition=new Vector3(0,.29f,0);Core(k,inset,pale);break;}
            case SquishKind.CrispyFlower:SquishArt.Ball("Yellow flower centre",t,new Vector3(0,.38f,0),new Vector3(.91f,.19f,.91f),SquishWorld.yellow);break;
            case SquishKind.CrispyEgg:SquishArt.Ball("Golden yolk",t,new Vector3(0,.36f,.12f),new Vector3(1.24f,.37f,1.24f),Tint("Golden egg",new Color(.98f,.73f,.26f),.57f));break;
            case SquishKind.CrispyWatermelon:
                SquishArt.Ball("White rind",t,new Vector3(0,.27f,0),new Vector3(2.29f,.26f,2.29f),pale);SquishArt.Ball("Pink fruit",t,new Vector3(0,.33f,0),new Vector3(2.09f,.22f,2.09f),m=Tint("Watermelon flesh",new Color(.95f,.40f,.49f),.43f));for(int i=0;i<9;i++){float a=i*2.399f;float r=.34f+(i%3)*.20f;Dot("Seed",t,Mathf.Cos(a)*r,Mathf.Sin(a)*r,.085f,dark,.435f);}break;
            case SquishKind.CrispyCrystal:{ // Facet lines contrast with the jewel silhouette.
                Material facet=Tint("Crystal glint",new Color(.72f,.90f,1f),.75f);for(int i=0;i<3;i++){var jewel=SquishArt.Round("Sugar facet",t,new Vector3((i-1)*.35f,.36f,0),new Vector3(.30f,.10f,1.24f-Mathf.Abs(i-1)*.25f),.03f,facet);jewel.transform.localRotation=Quaternion.Euler(0,15*i-15,0);}break;}
            case SquishKind.RainbowSlime:case SquishKind.CrispyRainbow:
                Material[] rainbow={pink,SquishWorld.peach,SquishWorld.yellow,SquishWorld.mint,SquishWorld.sky,SquishWorld.violet};for(int i=0;i<6;i++){float x=(i-2.5f)*.31f;SquishArt.Ball("Rainbow icing",t,new Vector3(x,.35f,.08f),new Vector3(.36f,.15f,1.8f-Mathf.Abs(x)*.55f),rainbow[i]);}break;
            case SquishKind.CrispyPopsicle:if(includeStick)PopsicleStick(t);break;
        }
        if(k==SquishKind.PrizeCrown){for(int i=0;i<5;i++){float a=i*1.2566f;SquishArt.Ball("Crown jewel",t,new Vector3(Mathf.Cos(a)*.64f,.46f,Mathf.Sin(a)*.64f),new Vector3(.22f,.20f,.22f),pink);}}
        if(k!=SquishKind.CrispyPopsicle&&k!=SquishKind.CrispyCrystal&&k!=SquishKind.CrispyWatermelon){float z=(k==SquishKind.CrispyFlower||k==SquishKind.CrispyEgg)?-.03f:-.18f;float y=k==SquishKind.CrispyEgg?.535f:k==SquishKind.CrispyFlower?.47f:k==SquishKind.CaramelPudding?.44f:.417f;Face(t,z,y);}
    }
}
