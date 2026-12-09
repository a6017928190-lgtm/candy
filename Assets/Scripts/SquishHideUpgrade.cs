using System.Collections.Generic;
using UnityEngine;

// Host-authoritative hints, scheduled events, and an isolated local training exercise.
public partial class SquishOnline {
    readonly Dictionary<ulong,float[]> hideSkillUntil=new Dictionary<ulong,float[]>();
    readonly Dictionary<ulong,Vector3> hideOldFoot=new Dictionary<ulong,Vector3>();
    readonly Dictionary<ulong,Vector3> hideNewFoot=new Dictionary<ulong,Vector3>();
    readonly float[] hideClientSkillUntil=new float[4];
    static readonly float[] HideSkillSeconds={10,15,18,20};
    float hideAutoHintAt,hideMapHintUntil; Vector3 hideMapHintPos;
    public bool HideMapHintVisible=>IsHideSeek&&HideAmSeeker&&!HidePreparing&&!RaceFinished&&Time.realtimeSinceStartup<hideMapHintUntil;
    public Vector2 HideMapHintUV=>HideMapPoint(hideMapHintPos);
    public string HideProximityText {get{if(!IsHideSeek||!HideAmSeeker||HidePreparing||RaceFinished)return "";float d=float.MaxValue;foreach(var r in standings)if(!HideIsSeeker(r)&&!r.finished){Vector3 q=ActorPos((ulong)r.id);if(!HideOutside(q))d=Mathf.Min(d,HideHorizontalDistance(game.Player.transform.position,q));}return d<=3.2f?"非常接近！按 E 檢查":d<=12?"附近有躲藏者":d<=25?"正在接近目標":"附近暫無線索";}}
    float hideFootAt,hideLastPingAt,hideHintUntil;int hideEvents;
    string hideHintText=""; GameObject hideFootMarker;
    int hidePracticeCount,hidePracticeTarget=4,hidePracticeKind;
    float hidePracticeNext;
    public int HidePracticeCount=>hidePracticeCount;
    public int HidePracticeTarget=>hidePracticeTarget;
    public int HidePracticeKind=>HideKinds[hidePracticeKind%HideKinds.Length];
    public string HideHintText=>Time.realtimeSinceStartup<hideHintUntil?hideHintText:"";
    public float HideSkillCooldown(int i)=>Mathf.Max(0,hideClientSkillUntil[i]-Time.realtimeSinceStartup);
    void ResetHideUpgrade(){hideSkillUntil.Clear();hideOldFoot.Clear();hideNewFoot.Clear();System.Array.Clear(hideClientSkillUntil,0,4);hideFootAt=hideLastPingAt=hideHintUntil=hideAutoHintAt=hideMapHintUntil=0;hideMapHintPos=Vector3.zero;hideEvents=0;hideHintText="";hidePracticeCount=0;hidePracticeKind=0;hidePracticeTarget=4;hidePracticeNext=0;if(hideFootMarker!=null){Destroy(hideFootMarker);hideFootMarker=null;}}
    public void HidePracticePick(int i){if(!IsHideSeek||!HideAmSeeker||!HidePreparing||RaceToolIntro||RaceFinished||Time.realtimeSinceStartup<hidePracticeNext)return;hidePracticeNext=Time.realtimeSinceStartup+.2f;if(i==hidePracticeTarget){hidePracticeCount++;hidePracticeKind++;hidePracticeTarget=(hidePracticeTarget+UnityEngine.Random.Range(1,9))%9;var clip=Resources.Load<AudioClip>("Audio/Squish_Workshop_1");if(clip!=null)AudioSource.PlayClipAtPoint(clip,game.Player.transform.position,.65f);}else hidePracticeNext=Time.realtimeSinceStartup+.7f;}
    public void UseHideSkill(int i){if(IsHideSeek&&!HidePreparing&&!RaceFrozen&&HideAmSeeker&&i>=0&&i<4&&HideSkillCooldown(i)<=0){hideClientSkillUntil[i]=Time.realtimeSinceStartup+.5f;HideRequest("hideSkill",i);}}
    string HideDistrict(Vector3 p){Vector3 d=p-HideCenter;if(Mathf.Abs(d.x+7)<10&&Mathf.Abs(d.z)<9)return "中央主題屋";if(d.x>12&&Mathf.Abs(d.z)<17)return "東側商店街";if(d.z>13)return "北側休憩區";if(d.z< -13)return "南側花園";if(d.x< -18)return "西側林道";return "中央廣場";}
    string HideDirection(Vector3 p,Vector3 q){Vector3 d=q-p;return Mathf.Abs(d.x)>Mathf.Abs(d.z)?(d.x>0?"東":"西"):(d.z>0?"北":"南");}
    void ReceiveHideHint(Packet p){if(p.index>=0&&p.index<4)hideClientSkillUntil[p.index]=Time.realtimeSinceStartup+p.remaining;hideHintText=p.name;hideHintUntil=Time.realtimeSinceStartup+8f;if(p.kind==1||p.flag){hideMapHintPos=p.pos;hideMapHintUntil=Time.realtimeSinceStartup+8f;}if(p.flag){if(hideFootMarker!=null)Destroy(hideFootMarker);hideFootMarker=SquishArt.Round("Temporary footprint",raceRoot,p.pos+Vector3.up*.06f,new Vector3(1.25f,.09f,1.25f),.04f,SquishWorld.yellow,false);Destroy(hideFootMarker,6f);}}
    void SendHideHint(ulong id,string hint,int skill=-1,float cd=0,Vector3 mark=default(Vector3),bool hasMark=false,bool mapArea=false){if(bots.ContainsKey(id))return;var p=new Packet{op="hideHint",text=raceToken,name=hint,index=skill,remaining=cd,pos=mark,flag=hasMark,kind=mapArea?1:0};if(id==net.LocalClientId)ReceiveHideHint(p);else Send(id,p);}
    List<ulong> HideSurvivors(){var ids=new List<ulong>();foreach(var kv in raceActors)if(!HideIsSeeker(kv.Value)&&!kv.Value.finished)ids.Add(kv.Key);return ids;}
    Vector3 HideApproximate(Vector3 p){Vector3 d=p-HideCenter;return HideCenter+new Vector3(Mathf.Clamp(Mathf.Round(d.x/8f)*8f,-40f,40f),0,Mathf.Clamp(Mathf.Round(d.z/8f)*8f,-32f,32f));}
    void HideAutoClues(float now){if(now<hideAutoHintAt)return;hideAutoHintAt=now+20f;var ids=HideSurvivors();if(ids.Count==0)return;foreach(var kv in raceActors){if(!HideIsSeeker(kv.Value)||bots.ContainsKey(kv.Key))continue;Vector3 from=ActorPos(kv.Key);ulong best=ids[0];foreach(var id in ids)if(HideHorizontalDistance(from,ActorPos(id))<HideHorizontalDistance(from,ActorPos(best)))best=id;Vector3 pos=ActorPos(best);SendHideHint(kv.Key,"自動線索："+HideDistrict(pos)+" · 小地圖黃色區域",-1,0,HideApproximate(pos),false,true);}}
    void HostHideSkill(ulong id,int i,float now){if(!hideSkillUntil.TryGetValue(id,out var cds)){cds=new float[4];hideSkillUntil[id]=cds;}if(now<cds[i]){SendHideHint(id,"技能冷卻中",i,cds[i]-now);return;}cds[i]=now+HideSkillSeconds[i];Vector3 pos=ActorPos(id);var ids=HideSurvivors();ulong nearest=0;float best=float.MaxValue;int nearby=0;foreach(var target in ids){float d=HideHorizontalDistance(pos,ActorPos(target));if(d<best){best=d;nearest=target;}if(d<=30)nearby++;}string msg;Vector3 mark=Vector3.zero;bool hasMark=false;
        if(i==0)msg=nearby>0?"雷達：30 公尺內有 "+nearby+" 位躲藏者；方向："+HideDirection(pos,ActorPos(nearest)):"雷達：附近沒有躲藏者，請往黃色線索區探索。";
        else if(i==1){if(ids.Count>0&&best<=38&&hideOldFoot.TryGetValue(nearest,out mark)){hasMark=true;msg="足跡："+HideDistrict(mark)+" · "+HideDirection(pos,mark)+"方，黃色地面標記是數秒前的位置。";}else msg="足跡：附近沒有可追蹤的舊足跡。";}
        else if(i==2){int count=0;foreach(var target in ids)if(HideHorizontalDistance(pos,ActorPos(target))<=28){HidePingSound(ActorPos(target));count++;}msg=count>0?"聲音探測：聽！附近 "+count+" 位躲藏者發出了聲響。":"聲音探測：附近沒有躲藏者。";}
        else msg=ids.Count>0?"區域線索：至少一位躲藏者在「"+HideDistrict(ActorPos(nearest))+"」。":"已無躲藏者。";
        bool area=ids.Count>0&&(i==0||i==3);if(area)mark=HideApproximate(ActorPos(nearest));SendHideHint(id,msg,i,HideSkillSeconds[i],mark,hasMark,area);
    }
    void HidePingSound(Vector3 p){PlayHideSound(p);Broadcast(new Packet{op="hideSound",text=raceToken,pos=p});}
    void HideAreaEvent(string prefix){var ids=HideSurvivors();if(ids.Count==0)return;Vector3 pos=ActorPos(ids[UnityEngine.Random.Range(0,ids.Count)]);string area=HideDistrict(pos);foreach(var kv in raceActors)if(HideIsSeeker(kv.Value))SendHideHint(kv.Key,prefix+"至少一位躲藏者在「"+area+"」。",-1,0,HideApproximate(pos),false,true);}
    void TickHideUpgrade(float now){if(!hideSearchOpened)return;float elapsed=HideSearchSeconds-RaceRemaining;if(elapsed>=8f)HideAutoClues(now);
        if(now>=hideFootAt){hideFootAt=now+3f;foreach(var id in HideSurvivors()){Vector3 pos=ActorPos(id);hideOldFoot[id]=hideNewFoot.TryGetValue(id,out var prev)?prev:pos;hideNewFoot[id]=pos;}}
        if(elapsed>=30&&(hideEvents&1)==0){hideEvents|=1;HideAreaEvent("區域提示：");}
        if(elapsed>=90&&(hideEvents&2)==0){hideEvents|=2;foreach(var id in HideSurvivors())HidePingSound(ActorPos(id));HideAreaEvent("全場聲響事件！");}
        if(elapsed>=120&&(hideEvents&4)==0){hideEvents|=4;foreach(var kv in raceActors)if(HideIsSeeker(kv.Value)){if(hideSkillUntil.TryGetValue(kv.Key,out var cd))cd[0]=0;SendHideHint(kv.Key,"免費雷達已就緒！按 1 使用。",0,0);}}
        if(RaceRemaining<=15&&now>=hideLastPingAt){hideLastPingAt=now+5;foreach(var id in HideSurvivors())HidePingSound(ActorPos(id));HideAreaEvent("最後倒數！");}
    }
    // Natural-looking scenery rather than visible rectangular walls. Invisible collision prevents leaving the play area.
    void BuildHideLandscape(int seed,Material wall,Material trim,Material ground){
        var rng=new System.Random(seed+124);var dark=SquishHideProps.ColorMat("Hide landscape green "+hideTheme,hideTheme==4?new Color(.65f,.78f,.84f):new Color(.33f,.54f,.37f));var foliage=SquishHideProps.ColorMat("Hide landscape leaves "+hideTheme,hideTheme==4?new Color(.90f,.94f,.97f):new Color(.49f,.68f,.46f));
        for(int i=0;i<4;i++){bool x=i<2;float sign=i%2==0?-1:1;var edge=new GameObject("Hidden map limit");edge.transform.SetParent(raceRoot,false);edge.transform.position=HideCenter+new Vector3(x?sign*42:0,3,x?0:sign*34);edge.AddComponent<BoxCollider>().size=new Vector3(x?.5f:84,6,x?68:.5f);}
        for(int i=0;i<14;i++){float z=-32+i*4.9f;foreach(int side in new[]{-1,1}){float y=1.2f+(float)rng.NextDouble();SquishArt.Ball("Rolling forest edge",raceRoot,HideCenter+new Vector3(side*43,y,z),new Vector3(7,4+y,7),i%2==0?dark:foliage);}}
        for(int i=0;i<16;i++){float x=-40+i*5.3f;foreach(int side in new[]{-1,1})SquishArt.Ball("Soft hills beyond trail",raceRoot,HideCenter+new Vector3(x,1.2f,side*35),new Vector3(7,5,6),i%2==0?foliage:dark);}
        HideBlock("East west main path",new Vector3(0,.04f,0),new Vector3(80,.08f,3.7f),trim,false);HideBlock("North south main path",new Vector3(0,.045f,0),new Vector3(3.7f,.09f,65),trim,false);
    }
    void BuildHideOuterDistricts(int seed,Material wall,Material trim,Material ground){
        // Open storefronts, garden, forest trail and a separate northern plaza.
        foreach(int z in new[]{-12,12}){HideBlock("Open shop floor",new Vector3(30,.04f,z),new Vector3(12,.08f,10),trim,false);HideBlock("Shop back",new Vector3(35,1.65f,z),new Vector3(.55f,3.3f,10),wall);foreach(int dz in new[]{-4,4})HideBlock("Awning post",new Vector3(25,1.5f,z+dz),new Vector3(.45f,3,.45f),wall);HideBlock("Shop awning",new Vector3(29,3.1f,z),new Vector3(9,.25f,10.5f),SquishWorld.pink,false);}
        HideBlock("North picnic plaza",new Vector3(0,.035f,26),new Vector3(22,.07f,10),trim,false);
        HideBlock("South garden terrace",new Vector3(0,.035f,-26),new Vector3(24,.07f,10),trim,false);
        foreach(int side in new[]{-1,1}){HideBlock("Garden hedge",new Vector3(side*12,.75f,-26),new Vector3(.85f,1.5f,8),ground);HideBlock("Picnic hedge",new Vector3(side*12,.65f,26),new Vector3(.85f,1.3f,8),ground);}
        if(hideTheme==3){for(int i=0;i<8;i++){float a=i*Mathf.PI/4;SquishArt.Ball("Candy carousel decoration",raceRoot,HideCenter+new Vector3(Mathf.Cos(a)*4,2.5f,26+Mathf.Sin(a)*4),new Vector3(.8f,1.2f,.8f),i%2==0?SquishWorld.pink:SquishWorld.yellow);}HideBlock("Carousel canopy",new Vector3(0,3.5f,26),new Vector3(9,.35f,9),SquishWorld.violet,false);}
        int n=0;foreach(int z in new[]{-29,-23,23,29})foreach(int x in new[]{-34,-18,-6,6,18,34})AddHideProp(new Vector3(x,0,z),HideKinds[(n++ + seed%8)%HideKinds.Length]);
        foreach(int z in new[]{-14,-9,9,14})foreach(int x in new[]{28,32,-34})AddHideProp(new Vector3(x,0,z),HideKinds[(n++ + seed%8)%HideKinds.Length]);
        SquishWorld.WorldWord(raceRoot,"NORTH PLAZA",HideCenter+new Vector3(0,2.3f,21),.55f,Color.white);SquishWorld.WorldWord(raceRoot,"SOUTH GARDEN",HideCenter+new Vector3(0,2.3f,-21),.55f,Color.white);SquishWorld.WorldWord(raceRoot,"EAST SHOPS",HideCenter+new Vector3(30,3.6f,-17),.55f,Color.white);
    }
}
