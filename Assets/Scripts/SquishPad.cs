using UnityEngine;

public enum SquishKind { StrawberryMochi, CaramelPudding, BlueJelly, CloudMarshmallow, BunnyBun, RainbowSlime, CrispyToast, CrispyFlower, CrispyEgg, CrispyWatermelon, CrispyStrawberry, CrispyStar, CrispyCrystal, CrispyRainbow, CrispyPopsicle, PrizeFlower, PrizeCrystal, PrizeCrown, PrizeRainbow }

/// <summary>Plush, reactive parkour tile with a persistent position and tactile spring.</summary>
public class SquishPad : MonoBehaviour
{
    public int index;
    public SquishKind kind;
    private Transform skin;
    private Vector3 skinRest;
    private float squishAmount;
    private float lastTouch = -9;
    private float lastContact = -9;
    private SquishCrispy crispy;
    public static bool IsCrispy(SquishKind type) { return (int)type >= 6; }
    public float Top { get { return transform.position.y; } }
    public static readonly string[] Names = { "草莓麻糬", "焦糖布丁", "藍莓果凍", "雲朵棉花糖", "兔兔軟包", "彩虹史萊姆", "脆皮吐司", "脆皮小花", "脆皮荷包蛋", "脆皮西瓜", "脆皮草莓", "脆皮星星", "水晶脆皮", "彩虹脆皮", "脆皮冰棒", "R 夢幻小花", "SR 星空水晶", "SSR 黃金皇冠", "SSR 幻彩捏捏" };
    public static readonly string[] Descriptions = { "慢回彈・不彈射", "Q彈布丁・不彈射", "透亮果凍・高跳躍", "柔軟棉花糖・安全落地", "兔兔軟包・柔軟壓縮", "彩虹史萊姆・慢回彈", "酥脆外殼・慢回彈", "花瓣脆裂・慢回彈", "薄殼碎裂・慢回彈", "清脆外殼・柔軟內芯", "草莓糖霜・慢回彈", "星星薄殼・高跳", "晶糖裂紋・慢回彈", "彩虹糖衣・自動彈跳", "薄荷脆殼・柔軟內餡", "競賽收藏・碎裂", "競賽收藏・碎裂", "傳說收藏・碎裂", "傳說收藏・碎裂" };
    public static readonly int[] Prices = { 65, 110, 165, 220, 300, 420, 90, 145, 185, 240, 125, 360, 440, 560, 195, 0, 0, 0, 0 };
    public static readonly Color[] Colors = {
        new Color(.89f,.56f,.68f), new Color(.91f,.72f,.43f), new Color(.46f,.73f,.89f),
        new Color(.85f,.86f,.93f), new Color(.69f,.62f,.87f), new Color(.51f,.82f,.71f), new Color(.82f,.55f,.30f), new Color(.89f,.53f,.69f), new Color(.94f,.79f,.39f), new Color(.86f,.36f,.46f), new Color(.94f,.46f,.57f), new Color(.96f,.78f,.34f), new Color(.54f,.77f,.95f), new Color(.75f,.61f,.91f), new Color(.52f,.84f,.57f), new Color(.78f,.48f,.87f), new Color(.35f,.42f,.82f), new Color(.96f,.72f,.23f), new Color(.94f,.58f,.82f)
    };
    public bool RaceTile;
    private float breakDeadline=-1f;
    public void WarnBreak(float seconds){breakDeadline=Time.realtimeSinceStartup+seconds;if(crispy!=null)crispy.Crack();}
    public void ClearBreakWarning(){breakDeadline=-1f;}

    public bool Fragile { get { return IsCrispy(kind); } }
    public float BounceVelocity { get { return kind==SquishKind.BlueJelly?10.1f:kind==SquishKind.CrispyStar?10.1f:kind==SquishKind.CrispyRainbow?9.6f:0f; } }
    public static SquishKind BaseShape(SquishKind k){switch(k){case SquishKind.PrizeFlower:return SquishKind.CrispyFlower;case SquishKind.PrizeCrystal:return SquishKind.CrispyCrystal;case SquishKind.PrizeCrown:return SquishKind.CrispyStar;case SquishKind.PrizeRainbow:return SquishKind.CrispyRainbow;default:return k;}}
    public static SquishPad Create(Transform parent, SquishKind type, Vector3 topCentre, int index, float yaw = 0f)
    {
        GameObject root = new GameObject(string.Format("Floor {0:00} - {1}", index+1, Names[(int)type]));
        root.transform.SetParent(parent);
        root.transform.position = topCentre; root.transform.rotation=Quaternion.Euler(0,yaw,0);
        SquishPad tile = root.AddComponent<SquishPad>();
        tile.index = index;tile.kind = type;
        MeshCollider box = root.AddComponent<MeshCollider>();
        box.sharedMesh=SquishShapes.Footprint(type);
        Transform visuals=new GameObject("SOFT ANIMATED VISUALS").transform;
        visuals.SetParent(root.transform,false); visuals.localPosition=new Vector3(0,-.415f,0);
        tile.skin=visuals;tile.skinRest=visuals.localScale;
        if(IsCrispy(type))
        {
            tile.crispy=visuals.gameObject.AddComponent<SquishCrispy>();
            tile.crispy.Setup(type);
            return tile;
        }
        SquishShapes.Make(type,visuals);
        return tile;
    }
    public void Land(SquishPlayer player, float impact)
    {
        float gap=Time.time-lastContact; lastContact=Time.time;
        if (Time.time - lastTouch < .43f || gap<.12f) return;
        lastTouch=Time.time;
        VisualLand(impact);
        if((RaceTile || (index+1)%10!=0) && BounceVelocity>0) player.QueueBounce(BounceVelocity,Vector3.zero);
        if(SquishyGame.Instance!=null) SquishyGame.Instance.PadLanded(this);
        if(SquishyGame.Instance!=null && SquishyGame.Instance.Online!=null && SquishyGame.Instance.Online.Active) SquishyGame.Instance.Online.ReportTouch(this,impact);
    }
    public void VisualLand(float impact,bool audible=true){
        squishAmount=1f;
        if(crispy!=null)crispy.Crack();
        if(audible) SquishSfx.PlayLanding(kind,impact);

    }
    void Update()
    {
        squishAmount=Mathf.MoveTowards(squishAmount,0,Time.deltaTime*(IsCrispy(kind)?.40f:kind==SquishKind.StrawberryMochi?.35f:1.5f));
        if(skin==null)return;
        float wave=Mathf.Sin(Time.time*1.55f+index*.8f)*.018f;
        float squeeze=Mathf.SmoothStep(0,1,squishAmount);
        skin.localScale=new Vector3(1+.09f*squeeze,1-.34f*squeeze+.018f*wave,1+.09f*squeeze);
        skin.localPosition=new Vector3(0,-.415f-.07f*squeeze+wave,0);
        if(breakDeadline>0){float left=Mathf.Max(0,breakDeadline-Time.realtimeSinceStartup);float urgency=1f-Mathf.Clamp01(left/3f);skin.localPosition+=new Vector3(Mathf.Sin(Time.realtimeSinceStartup*32f)*.035f*urgency,-.035f*urgency,Mathf.Cos(Time.realtimeSinceStartup*28f)*.035f*urgency);}

    }
}
