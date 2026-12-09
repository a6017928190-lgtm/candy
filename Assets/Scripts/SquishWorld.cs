using UnityEngine;

/// <summary>A softly lit candy sky island. Decorative geometry has no colliders.</summary>
public static class SquishWorld
{
    public static Material grass, stone, cream, pink, peach, mint, violet, sky, yellow, wood, leaf, dark, coral, cloud, glow;
    public static Transform WorkshopToy;
    public static readonly Vector3 ShopEntrance=new Vector3(-12,0,-2.7f);
    private static Light daytimeSun;
    private static Material skyGradient;
    private const string LightingPreference = "SquishyParadise_Lighting_v2";
    private static int lightingMode;
    public static string LightingName { get { return lightingMode == 0 ? "柔和" : lightingMode == 1 ? "標準" : "明亮"; } }

    // Switch at runtime without rebuilding the island or affecting tower saves.
    public static void NextLighting()
    {
        lightingMode = (lightingMode + 1) % 3;
        PlayerPrefs.SetInt(LightingPreference, lightingMode);
        PlayerPrefs.Save();
        ApplyLighting();
    }

    public static void RefreshCameraColor()
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        camera.clearFlags=skyGradient!=null?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
        camera.backgroundColor = lightingMode == 0 ? new Color(.50f, .69f, .85f)
            : lightingMode == 1 ? new Color(.56f, .75f, .90f)
            : new Color(.63f, .81f, .95f);
    }

    private static void ApplyLighting()
    {
        if (daytimeSun != null)
        {
            daytimeSun.color = new Color(1.00f, .94f, .86f);
            daytimeSun.intensity = lightingMode == 0 ? .62f : lightingMode == 1 ? .78f : .94f;
            daytimeSun.shadows = LightShadows.Soft;
            daytimeSun.shadowStrength = .57f;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = lightingMode == 0 ? new Color(.43f, .47f, .53f)
            : lightingMode == 1 ? new Color(.49f, .54f, .62f)
            : new Color(.59f, .65f, .73f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 72f;
        RenderSettings.fogEndDistance = 185f;
        RenderSettings.fogColor = lightingMode == 0 ? new Color(.52f, .65f, .79f)
            : lightingMode == 1 ? new Color(.59f, .72f, .85f)
            : new Color(.67f, .80f, .92f);
        if(skyGradient==null){Shader skyShader=Resources.Load<Shader>("Shaders/SoftSky");if(skyShader!=null)skyGradient=new Material(skyShader);}
        if(skyGradient!=null){skyGradient.SetColor("_Horizon",new Color(.72f,.83f,.92f));skyGradient.SetColor("_Zenith",new Color(.34f,.59f,.82f));skyGradient.SetColor("_Below",new Color(.61f,.75f,.87f));}
        RenderSettings.skybox=skyGradient;
        RefreshCameraColor();
    }


    public static void Build(Transform parent)
    {
        grass = SquishArt.Mat("Soft meadow", new Color(.68f, .78f, .68f), .10f, "Grass_Stylized");
        stone = SquishArt.Mat("Terrazzo paving", new Color(.77f, .79f, .82f), .19f, "Plaza_Terrazzo");
        cream = SquishArt.Mat("Cream", new Color(.90f,.79f,.67f), .27f);
        pink = SquishArt.Mat("Strawberry icing", new Color(.90f,.53f,.68f), .31f);
        peach = SquishArt.Mat("Peach", new Color(.91f,.68f,.57f), .24f);
        mint = SquishArt.Mat("Mint", new Color(.50f,.80f,.73f), .25f);
        violet = SquishArt.Mat("Blueberry", new Color(.62f,.62f,.86f), .30f);
        sky = SquishArt.Mat("Sky frosting", new Color(.53f,.76f,.89f), .20f);
        yellow = SquishArt.Mat("Honey", new Color(.91f,.75f,.41f), .28f);
        wood = SquishArt.Mat("Waffle", new Color(.85f,.79f,.70f), .21f, "Waffle_Tile");
        leaf = SquishArt.Mat("Fresh leaves", new Color(.46f,.72f,.54f), .19f);
        dark = SquishArt.Mat("Berry ink", new Color(.25f,.30f,.44f), .38f);
        coral = SquishArt.Mat("Coral", new Color(.88f,.42f,.48f), .29f);
        cloud = SquishArt.Mat("Cotton cloud", new Color(.88f,.90f,.95f), .20f);
        glow = SquishArt.Mat("Golden glow", new Color(.92f,.75f,.47f), .17f, null, true);

        Camera old = Camera.main;
        if (old != null) old.gameObject.SetActive(false);
        // Disable Unity's default scene sun if a user presses Play in a non-empty scene;
        // otherwise two directional lights can overexpose the entire island.
        foreach (Light sceneLight in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (sceneLight.type == LightType.Directional) sceneLight.enabled = false;
        daytimeSun = new GameObject("Sun - adjustable soft candy daylight").AddComponent<Light>();
        daytimeSun.transform.SetParent(parent); daytimeSun.type = LightType.Directional;
        daytimeSun.transform.rotation = Quaternion.Euler(48, -32, 0);
        lightingMode = Mathf.Clamp(PlayerPrefs.GetInt(LightingPreference, 0), 0, 2);
        ApplyLighting();

        // The grass is physical. Floating sky décor and clouds aren't.
        SquishArt.Round("Floating meadow - playable island", parent, new Vector3(0,-.88f,7), new Vector3(52,1.76f,58), 1.4f, grass, true);
        SquishArt.Round("Layered biscuit underside", parent, new Vector3(0,-2.1f,7), new Vector3(50,1.0f,56), .7f, cream);
        SquishArt.Round("Floating island pink trim", parent, new Vector3(0,-2.47f,7), new Vector3(48, .5f,54), .22f, pink);
        SquishArt.Round("Pastel stone walkway", parent, new Vector3(0,.055f,-2), new Vector3(7,.11f,18.5f), .5f, stone);
        SquishArt.Round("Tower launch plaza", parent, new Vector3(0,.08f,9.4f), new Vector3(8,.17f,6), .7f, wood);
        SquishArt.Round("Workshop plaza", parent, new Vector3(12,.085f,-5), new Vector3(9,.16f,9), .5f, stone);
        SquishArt.Round("Boutique plaza", parent, new Vector3(-12,.085f,-5), new Vector3(9,.16f,9), .5f, stone);

        BuildPhysicalShop(parent, new Vector3(-12,0,-6));
        BuildShop(parent, new Vector3(12,0,-6), true);
        BuildFountain(parent);
        BuildFerris(parent);
        BuildTowerPortal(parent);

        for (int i = 0; i < 20; i++)
        {
            float a = i * Mathf.PI * 2f / 20f;
            Vector3 p = new Vector3(Mathf.Cos(a)*22.8f,0,7+Mathf.Sin(a)*23.5f);
            if (Mathf.Abs(p.x) < 6 && p.z > 8) continue;
            Tree(parent,p, i%3);
        }
        // A nearby grove makes the first coin earning loop obvious.
        Tree(parent,new Vector3(5,0,-3),0);
        Tree(parent,new Vector3(8,0,1),1);
        Tree(parent,new Vector3(11,0,4),2);
        Tree(parent,new Vector3(16,0,2),0);
        Tree(parent,new Vector3(7,0,-12),1);
        for (int i = 0; i < 100; i++)
        {
            Random.InitState(17 + i * 47);
            float x = Random.Range(-24f,24f), z = Random.Range(-18f,32f);
            if (Mathf.Abs(x) < 5 && z < 15 && z > -14) continue;
            if (Mathf.Abs(x-12) < 5 && Mathf.Abs(z+6) < 5) continue;
            if (Mathf.Abs(x+12) < 5 && Mathf.Abs(z+6) < 5) continue;
            Flower(parent,new Vector3(x,.09f,z),i%4);
        }
        for(int i=0;i<28;i++)
        {
            float a = i * 2.399f;
            float d = 47 + (i%6)*15;
            Vector3 p = new Vector3(Mathf.Cos(a)*d, 18+(i%7)*6, Mathf.Sin(a)*d+7);
            CottonCloud(parent,p, 2+(i%3));
        }
        // A few distant floating islets give an unmistakable layered skyline.
        for(int i=0;i<9;i++)
        {
            float a=i * Mathf.PI*2f/9f;
            Vector3 p = new Vector3(Mathf.Cos(a)*58f, -3f + i%3, 7f+Mathf.Sin(a)*56f);
            SquishArt.Round("Distant candy island",parent,p,new Vector3(13+(i%4)*4, 2, 11+(i%2)*3),.9f, i%2==0 ? mint:violet);
            CottonCloud(parent,p+new Vector3(1,4,0),2);
        }
    }

    private static void BuildShop(Transform parent, Vector3 position, bool workshop)
    {
        GameObject root = new GameObject(workshop ? "THE SQUISH WORKSHOP" : "THE CANDY SHOP");
        root.transform.SetParent(parent);root.transform.localPosition=position;
        Transform t=root.transform;
        SquishArt.Round("Store foundation",t,new Vector3(0,.19f,0),new Vector3(6.7f,.37f,5.5f),.22f,cream);
        SquishArt.Round("Store front",t,new Vector3(0,2.2f,.32f),new Vector3(6.1f,3.95f,4.4f),.35f,workshop ? mint:pink);
        SquishArt.Round("Awning top",t,new Vector3(0,4.35f,.22f),new Vector3(7.2f,.62f,5.1f),.22f,workshop ? sky:violet);
        SquishArt.Round("Striped roof",t,new Vector3(0,4.7f,.28f),new Vector3(6.7f,.31f,4.9f),.12f,cream);
        SquishArt.Round("Entrance",t,new Vector3(0,1.3f,-1.98f),new Vector3(2.55f,2.65f,.16f),.29f,cream);
        SquishArt.Round("Glass door",t,new Vector3(0,1.4f,-2.1f),new Vector3(1.95f,2.1f,.16f),.25f,workshop ? sky : pink);
        for(int side=-1;side<=1;side+=2)
        {
            SquishArt.Round("Window",t,new Vector3(side*2.1f,2.35f,-2.02f),new Vector3(1.3f,1.25f,.13f),.22f,sky);
            SquishArt.Ball("Candy roof ball",t,new Vector3(side*3.1f,4.9f,-1.95f),new Vector3(.7f,.7f,.7f),yellow);
        }
        // Oversized tactile hero props that read as recognizable toys.
        SquishArt.Ball("Giant squishy",t,new Vector3(0,5.8f,.0f),new Vector3(2.1f,1.75f,2.1f),workshop ? pink : yellow);
        SquishArt.Ball("Toy eye left",t,new Vector3(-.37f,5.99f,-.91f),new Vector3(.18f,.27f,.13f),dark);
        SquishArt.Ball("Toy eye right",t,new Vector3(.37f,5.99f,-.91f),new Vector3(.18f,.27f,.13f),dark);
        if(workshop) WorkshopToy = root.transform.Find("Giant squishy");
        WorldWord(t,workshop?"SQUISH LAB":"SOFT SHOP",new Vector3(0,3.66f,-2.13f),1.8f,dark.color);
        SquishArt.Round("Colorful sidewalk stripe",t,new Vector3(0,.13f,-3.1f),new Vector3(6.6f,.12f,.7f),.16f,workshop?sky:yellow);
    }

    private static void BuildFountain(Transform root)
    {
        Transform t = new GameObject("Central jelly fountain").transform;
        t.SetParent(root); t.localPosition = new Vector3(0,0,-10);
        SquishArt.Tube("Basin",t,new Vector3(0,.26f,0),2.6f,.44f,cream);
        SquishArt.Tube("Water surface",t,new Vector3(0,.5f,0),2.17f,.08f,sky);
        SquishArt.Ball("Big smiling jelly",t,new Vector3(0,1.62f,0),new Vector3(2.2f,2.4f,2.2f),mint);
        SquishArt.Ball("Eye L",t,new Vector3(-.43f,1.82f,-.97f),new Vector3(.17f,.24f,.13f),dark);
        SquishArt.Ball("Eye R",t,new Vector3(.43f,1.82f,-.97f),new Vector3(.17f,.24f,.13f),dark);
        for(int i=0;i<10;i++)
        {
            float a=i*Mathf.PI*2f/10f;
            SquishArt.Ball("Sparkling bubble",t,new Vector3(Mathf.Sin(a)*2.3f,1.2f+i%3*.34f,Mathf.Cos(a)*2.3f),new Vector3(.18f,.21f,.18f),i%2==0?cloud:yellow);
        }
    }

    private static void BuildTowerPortal(Transform root)
    {
        Transform t = new GameObject("Wiggle tower archway").transform;
        t.SetParent(root);t.localPosition=new Vector3(0,0,10.9f);
        for(int sign=-1;sign<=1;sign+=2)
        {
            SquishArt.Round("Marshmallow pillar",t,new Vector3(sign*3.2f,2.75f,0),new Vector3(.76f,5.5f,.8f),.34f,sign<0?pink:sky);
            SquishArt.Ball("Star topped pillar",t,new Vector3(sign*3.2f,5.6f,0),new Vector3(.9f,.9f,.9f),yellow);
        }
        SquishArt.Round("Start overhead",t,new Vector3(0,5.45f,0),new Vector3(6.4f,.6f,.7f),.3f,violet);
        WorldWord(t,"SQUISH TOWER",new Vector3(0,5.45f,-.40f),1.15f,Color.white);
        SquishArt.Round("Rainbow edge one",t,new Vector3(-1.1f,.09f,-.45f),new Vector3(.75f,.12f,1f),.09f,pink);
        SquishArt.Round("Rainbow edge two",t,new Vector3(0,.09f,-.45f),new Vector3(.75f,.12f,1f),.09f,yellow);
        SquishArt.Round("Rainbow edge three",t,new Vector3(1.1f,.09f,-.45f),new Vector3(.75f,.12f,1f),.09f,mint);
    }
    private static void BuildFerris(Transform root)
    {
        Transform holder = new GameObject("Spinning pastel sky wheel").transform;
        holder.SetParent(root);holder.localPosition=new Vector3(-20,8,16);
        SquishArt.Round("Wheel stand",root,new Vector3(-20,3.3f,16),new Vector3(.7f,6.6f,.8f),.22f,cream);
        SquishArt.Ball("Hub",holder,Vector3.zero,new Vector3(1.2f,1.2f,1f),yellow);
        SquishArt.Ring("Round candy wheel",holder,Vector3.zero,6.2f,.2f,pink);
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI*2/12f;
            Vector3 p=new Vector3(Mathf.Cos(a)*6.2f,Mathf.Sin(a)*6.2f,0);
            GameObject spoke=SquishArt.Round("Spoke",holder,p*.5f,new Vector3(.1f,6.2f,.1f),.03f,cream);
            spoke.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90);
            SquishArt.Ball("Candy gondola",holder,p,new Vector3(.95f,.85f,.8f),i%3==0?sky:i%3==1?mint:yellow);
        }
        SquishSpin spin=holder.gameObject.AddComponent<SquishSpin>(); spin.speed=3.3f;
    }
    public static void Tree(Transform parent,Vector3 p,int variant,int reward=60)
    {
        Transform root=new GameObject("Harvestable candy tree").transform;root.SetParent(parent,false);root.localPosition=p;
        Material bark=SquishArt.Mat("Cinnamon bark",new Color(.53f,.34f,.23f),.13f);
        SquishArt.Tube("Permanent stump",root,new Vector3(0,.18f,0),.31f,.36f,bark);
        Transform moving=new GameObject("Falling tree").transform;moving.SetParent(root,false);moving.localPosition=new Vector3(0,.35f,0);
        SquishArt.Tube("Trunk",moving,new Vector3(0,1.13f,0),.27f,2.26f,bark);
        Material m=variant==0?pink:variant==1?mint:violet;
        SquishArt.Ball("Canopy",moving,new Vector3(0,2.75f,0),new Vector3(2.6f,2.1f,2.6f),m);
        for(int i=0;i<5;i++)
        {
            float a=i*Mathf.PI*2f/5f;
            SquishArt.Ball("Fluffy leaves",moving,new Vector3(Mathf.Cos(a)*.85f,2.85f+i%2*.38f,Mathf.Sin(a)*.85f),new Vector3(1.45f,1.2f,1.45f),m);
        }
        BoxCollider solid=root.gameObject.AddComponent<BoxCollider>();solid.center=new Vector3(0,1.3f,0);solid.size=new Vector3(.58f,2.6f,.58f);
        var canopyHit=moving.gameObject.AddComponent<SphereCollider>();
        canopyHit.center=new Vector3(0,2.8f,0);canopyHit.radius=1.35f;canopyHit.isTrigger=true;
        root.gameObject.AddComponent<SquishTree>().Setup(moving,solid,reward);
    }
    public static void BuildPhysicalShop(Transform parent,Vector3 pos,int floor=0)
    {
        Transform t=new GameObject("Walk-up squishy market").transform;t.SetParent(parent,false);t.localPosition=pos;
        SquishArt.Round("Shop floor",t,new Vector3(0,.10f,0),new Vector3(7.5f,.20f,6.1f),.1f,cream);
        SquishArt.Round("Back wall",t,new Vector3(0,2,-2.55f),new Vector3(7.3f,4,.35f),.12f,pink,true);
        for(int i=-1;i<=1;i+=2)
        {
            SquishArt.Round("Corner post",t,new Vector3(i*3.4f,2,2.35f),new Vector3(.42f,4,.42f),.13f,cream,true);
            SquishArt.Round("Side wall",t,new Vector3(i*3.55f,1.8f,-.4f),new Vector3(.25f,3.6f,4.2f),.1f,pink,true);
        }
        SquishArt.Round("Counter",t,new Vector3(0,.66f,1.55f),new Vector3(6.5f,1.32f,1.3f),.2f,violet,true);
        SquishArt.Round("Counter top",t,new Vector3(0,1.34f,1.55f),new Vector3(6.8f,.18f,1.55f),.08f,cream);
        SquishArt.Round("Roof",t,new Vector3(0,4.1f,0),new Vector3(7.9f,.48f,6.6f),.2f,pink);
        for(int i=0;i<8;i++)SquishArt.Round("Striped awning",t,new Vector3(-3.5f+i,3.85f,2.7f),new Vector3(.98f,.35f,1.1f),.15f,i%2==0?cream:pink);
        WorldWord(t,"SQUISHY SHOP",new Vector3(0,3.35f,3.0f),1.5f,dark.color);
        t.Find("Sign: SQUISHY SHOP").localRotation=Quaternion.Euler(0,180,0);
        int[] samples=floor==0?new[]{0,1,2,3}:floor==10?new[]{0,6,10,14}:floor==20?new[]{6,7,9,10}:floor==30?new[]{4,7,8,9}:floor==40?new[]{7,8,11,12}:new[]{5,11,12,13};
        for(int i=0;i<4;i++)
        {
            SquishPad sample=SquishPad.Create(t,(SquishKind)samples[i],t.TransformPoint(new Vector3(-2.45f+i*1.63f,1.67f,1.55f)),-1);
            sample.transform.localScale=Vector3.one*.48f;sample.transform.localRotation=Quaternion.Euler(0,180,0);sample.GetComponent<Collider>().enabled=false;sample.enabled=false;
        }
        SquishArt.Round("Shop interaction mat",t,new Vector3(0,.15f,3.25f),new Vector3(4.5f,.10f,1.6f),.045f,mint);
    }
    private static void Flower(Transform parent,Vector3 p,int i)
    {
        Transform t=new GameObject("Tiny soft blossom").transform;t.SetParent(parent);t.localPosition=p;
        SquishArt.Tube("Stem",t,new Vector3(0,.22f,0),.035f,.4f,leaf);
        SquishArt.Ball("Bud",t,new Vector3(0,.46f,0),new Vector3(.24f,.22f,.24f),i%4==0?pink:i%4==1?yellow:i%4==2?violet:cloud);
    }
    private static void CottonCloud(Transform parent,Vector3 p,int size)
    {
        Transform t=new GameObject("Soft sky cloud").transform;t.SetParent(parent);t.localPosition=p;
        for(int i=0;i<5;i++)
        {
            float x=(i-2)*1.35f*size*.47f;
            SquishArt.Ball("Puff",t,new Vector3(x,(i%2)*size*.18f,0),new Vector3(size*1.65f,size*.8f,size*.72f),cloud);
        }
    }
    public static void WorldWord(Transform parent,string text,Vector3 local,float size,Color color)
    {
        GameObject go=new GameObject("Sign: "+text);
        go.transform.SetParent(parent,false);go.transform.localPosition=local;
        // 3D sign faces the approaching player (camera looks toward +Z).
        TextMesh mesh=go.AddComponent<TextMesh>();
        mesh.text=text;mesh.fontSize=80;mesh.characterSize=.018f*size;
        mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;
        mesh.color=color;
    }
}
