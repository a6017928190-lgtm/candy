using UnityEngine;

// A walkable, permanent side island. Its bridge meets the tenth pad at exactly its top.
public class SquishStation : MonoBehaviour
{
    public int Floor { get; private set; }
    public Vector3 Entrance { get; private set; }
    public Vector3 Spawn { get; private set; }
    public string Theme { get { return Themes[Mathf.Clamp(Floor/10,0,6)]; } }
    static readonly string[] Themes={"青青草原","草莓森林","糖果樂園","夢幻雲朵","星空樂園","彩虹天堂","雲端花園"};
    public static int RewardFor(int floor) { return new[]{60,85,110,145,180,240,300}[Mathf.Clamp(floor/10,0,6)]; }
    public bool Contains(Vector3 pos) {
        Vector3 d=pos-transform.position;
        return Mathf.Abs(d.x)<6.5f && Mathf.Abs(d.z)<6.2f && d.y>=-.15f && d.y<1.1f;
    }
    public static SquishStation Create(Transform parent,SquishPad pad)
    {
        int floor=pad.index+1;
        Vector3 p=pad.transform.position;
        int sign=p.x>=0?1:-1;
        GameObject go=new GameObject("SUPPLY ISLAND - Floor "+floor);
        go.transform.SetParent(parent,false);
        go.transform.position=new Vector3(p.x+sign*17,p.y,p.z);
        var s=go.AddComponent<SquishStation>();s.Floor=floor;
        Transform t=go.transform;
        Material[] accents={SquishWorld.pink,SquishWorld.yellow,SquishWorld.mint,SquishWorld.violet,SquishWorld.sky,SquishWorld.peach};
        Material accent=accents[(floor/10-1)%accents.Length];
        SquishArt.Round("Permanent supply deck",t,new Vector3(0,-.36f,0),new Vector3(14,.72f,13.4f),.22f,SquishWorld.stone,true);
        SquishArt.Round("Thick candy island edge",t,new Vector3(0,-.85f,0),new Vector3(13.5f,.42f,12.9f),.18f,accent);
        float from=p.x+sign*.45f, to=p.x+sign*10f;
        float length=Mathf.Abs(to-from);
        SquishArt.Round("Walkable bridge",t,new Vector3((from+to)*.5f-t.position.x,-.20f,0),new Vector3(length+.08f,.40f,2.35f),.06f,accent,true);
        // Low edge rails outside the route; no overhead collision or walls across the bridge.
        for(int edge=-1;edge<=1;edge+=2)
        {
            SquishArt.Round("Bridge railing",t,new Vector3((from+to)*.5f-t.position.x,.4f,edge*1.18f),new Vector3(length,.8f,.13f),.05f,SquishWorld.cream,true);
            SquishArt.Round("Deck edge fence",t,new Vector3(0,.45f,edge*6.55f),new Vector3(13.8f,.9f,.25f),.1f,accent,true);
        }
        SquishArt.Round("Outer safety rail",t,new Vector3(sign*6.85f,.45f,0),new Vector3(.25f,.9f,13),.1f,accent,true);
        // Large, thick wall reads as a tower's colour block, with the route and bridge left open.
        SquishArt.Round("Tall tower colour wall",t,new Vector3(sign*6.7f,2.85f,-2.0f),new Vector3(.85f,5.7f,8.5f),.18f,accent,true);
        SquishWorld.BuildPhysicalShop(t,new Vector3(0,0,-3.1f),floor);
        s.Entrance=t.TransformPoint(new Vector3(0,0,.15f));
        s.Spawn=t.TransformPoint(new Vector3(-sign*3.8f,.16f,1.2f));
        for(int i=0;i<3;i++)SquishWorld.Tree(t,new Vector3((i-1)*3.5f,0,4.35f),i,RewardFor(floor));
        SquishWorld.WorldWord(t,"FLOOR "+floor+"  /  SUPPLY",new Vector3(0,2.5f,2.6f),1.45f,SquishWorld.dark.color);
        SquishArt.Round("Checkpoint mat",t,new Vector3(-sign*3.8f,.045f,1.2f),new Vector3(2.4f,.09f,1.7f),.04f,SquishWorld.mint);
        return s;
    }
    public static void AddTowerWall(Transform parent,SquishPad pad)
    {
        // Every five floors, a large solid backdrop outside the playable x range.
        int floor=pad.index+1; if(floor%5!=0 || floor%10==0)return;
        Vector3 p=pad.transform.position;
        float sign=p.x>=0?-1:1;
        Material accent=floor%20==5?SquishWorld.sky:SquishWorld.yellow;
        SquishArt.Round("Large candy tower wall "+floor,parent,new Vector3(sign*10.2f,p.y+2.0f,p.z),new Vector3(.9f,5.5f,8.5f),.18f,accent,true);
    }
}
