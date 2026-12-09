using System.Collections.Generic;
using UnityEngine;

// The same procedural models are used by scenery, avatars and choice cards.
public static class SquishHideProps {
    public static readonly int[] CustomKinds={100,101,102,103,104,105,106,107,108,109,110,111};
    static readonly string[] Names={"薑餅人","巧克力餅乾","糖果拐杖","糖霜杯子蛋糕","庭院長椅","庭院樹","花盆","禮物盒","咖啡杯","木箱","蘑菇","野餐籃"};
    public static string Name(int k){return k>=100&&k<100+Names.Length?Names[k-100]:k>=0&&k<SquishPad.Names.Length?SquishPad.Names[k]:"—";}
    static readonly Dictionary<string,Material> mats=new Dictionary<string,Material>();
    public static Material ColorMat(string key,Color color){if(!mats.TryGetValue(key,out var m)||m==null){m=SquishArt.Mat(key,color,.22f);mats[key]=m;}return m;}
    static Material Biscuit=>ColorMat("Baked gingerbread",new Color(.68f,.38f,.18f));
    static Material Choc=>ColorMat("Chocolate",new Color(.29f,.16f,.12f));
    static Material Frost=>ColorMat("Vanilla icing",new Color(.99f,.95f,.84f));
    static Material Red=>ColorMat("Berry icing",new Color(.88f,.32f,.38f));
    static Material Green=>ColorMat("Garden sage",new Color(.34f,.61f,.36f));
    static void Box(Transform t,string n,float x,float y,float z,float a,float b,float c,Material m,float r=.06f){SquishArt.Round(n,t,new Vector3(x,y,z),new Vector3(a,b,c),r,m);}
    static void Ball(Transform t,string n,float x,float y,float z,float a,float b,float c,Material m){SquishArt.Ball(n,t,new Vector3(x,y,z),new Vector3(a,b,c),m);}
    static void Tube(Transform t,string n,float x,float y,float z,float r,float h,Material m){SquishArt.Tube(n,t,new Vector3(x,y,z),r,h,m);}
    public static void Make(Transform t,int k){
        switch(k){
        case 100:
            Ball(t,"Cookie head",0,1.12f,0,.54f,.54f,.27f,Biscuit);Box(t,"Cookie torso",0,.67f,0,.58f,.7f,.25f,Biscuit,.18f);
            for(int s=-1;s<=1;s+=2){Box(t,"Cookie arm",s*.45f,.77f,0,.47f,.24f,.24f,Biscuit,.11f);Box(t,"Cookie leg",s*.17f,.22f,0,.26f,.46f,.25f,Biscuit,.12f);Ball(t,"Icing eye",s*.1f,1.18f,-.14f,.07f,.07f,.04f,Frost);}
            for(int i=0;i<3;i++)Ball(t,"Icing button",0,.48f+i*.15f,-.14f,.09f,.09f,.04f,Red);break;
        case 101:
            Tube(t,"Cookie",0,.18f,0,.69f,.32f,Biscuit);for(int i=0;i<8;i++){float a=i*2.4f;Ball(t,"Chocolate chip",Mathf.Cos(a)*.48f,.35f,Mathf.Sin(a)*.48f,.16f,.075f,.16f,Choc);}break;
        case 102:
            for(int i=0;i<8;i++)Box(t,"Striped candy",0,.13f+i*.17f,0,.25f,.18f,.25f,i%2==0?Red:Frost,.08f);
            for(int i=0;i<6;i++){float a=Mathf.PI-i*Mathf.PI/5;Ball(t,"Candy hook",.32f+Mathf.Cos(a)*.32f,1.32f+Mathf.Sin(a)*.32f,0,.26f,.26f,.26f,i%2==0?Frost:Red);}break;
        case 103:
            Tube(t,"Cupcake wrapper",0,.31f,0,.49f,.62f,Biscuit);Ball(t,"Frosting",0,.76f,0,1.1f,.66f,1.1f,Frost);Ball(t,"Sugar swirl",0,1.03f,0,.65f,.42f,.65f,Red);Ball(t,"Cherry",0,1.28f,0,.24f,.24f,.24f,Red);break;
        case 104:
            for(int s=-1;s<=1;s+=2)for(int z=-1;z<=1;z+=2)Box(t,"Bench leg",s*.63f,.23f,z*.27f,.16f,.46f,.16f,Choc);
            Box(t,"Bench seat",0,.48f,0,1.65f,.18f,.77f,Biscuit);Box(t,"Bench back",0,.94f,.32f,1.65f,.55f,.16f,Biscuit);break;
        case 105:
            Tube(t,"Tree trunk",0,.61f,0,.17f,1.22f,Biscuit);Ball(t,"Tree canopy",0,1.56f,0,1.65f,1.47f,1.65f,Green);Ball(t,"Canopy detail",-.42f,1.67f,.08f,.8f,.8f,.8f,Green);break;
        case 106:
            Tube(t,"Flower pot",0,.28f,0,.36f,.56f,Biscuit);Tube(t,"Soil",0,.56f,0,.37f,.07f,Choc);for(int i=0;i<5;i++){float a=i*1.26f;Ball(t,"Leaf",Mathf.Cos(a)*.27f,.83f,Mathf.Sin(a)*.27f,.35f,.47f,.35f,Green);Ball(t,"Flower",Mathf.Cos(a)*.28f,1.05f,Mathf.Sin(a)*.28f,.25f,.24f,.25f,Red);}break;
        case 107:
            Box(t,"Gift box",0,.43f,0,1.06f,.86f,1.06f,Red);Box(t,"Gift lid",0,.9f,0,1.12f,.16f,1.12f,Red);Box(t,"Ribbon",0,.99f,0,1.12f,.045f,.15f,Frost);Box(t,"Ribbon",0,.99f,0,.15f,.045f,1.12f,Frost);Ball(t,"Bow",-.14f,1.09f,0,.35f,.17f,.22f,Frost);Ball(t,"Bow",.14f,1.09f,0,.35f,.17f,.22f,Frost);break;
        case 108:
            Tube(t,"Mug",0,.47f,0,.49f,.94f,Frost);Tube(t,"Coffee",0,.95f,0,.43f,.04f,Choc);SquishArt.Ring("Mug handle",t,new Vector3(.55f,.51f,0),.25f,.08f,Frost);break;
        case 109:
            Box(t,"Crate",0,.5f,0,1.2f,1,1.1f,Biscuit);for(int s=-1;s<=1;s+=2){Box(t,"Crate slat",0,.5f,s*.56f,1.2f,.13f,.07f,Choc);Box(t,"Crate edge",s*.57f,.5f,-.56f,.13f,1,.07f,Choc);}break;
        case 110:
            Tube(t,"Mushroom stalk",0,.35f,0,.21f,.7f,Frost);Ball(t,"Mushroom cap",0,.77f,0,1.35f,.69f,1.35f,Red);for(int i=0;i<5;i++){float a=i*1.26f;Ball(t,"Cap dot",Mathf.Cos(a)*.39f,1.01f,Mathf.Sin(a)*.39f,.19f,.06f,.19f,Frost);}break;
        case 111:
            Box(t,"Picnic basket",0,.35f,0,1.25f,.7f,.8f,Biscuit,.14f);Box(t,"Lid",0,.73f,0,1.3f,.13f,.84f,Choc);SquishArt.Ring("Basket handle",t,new Vector3(0,.79f,0),.41f,.055f,Biscuit);break;
        }
    }
    public static Bounds HitBounds(int k,Vector3 p){float h=k==105?2.35f:k==102?1.82f:k==100||k==103?1.45f:k==104||k==106||k==107||k==108||k==109||k==110||k==111?1.35f:.78f;return new Bounds(p+Vector3.up*(h*.5f),new Vector3(k==104?1.8f:k==105?1.85f:k==100||k==102?1.5f:1.8f,h,1.8f));}
}
