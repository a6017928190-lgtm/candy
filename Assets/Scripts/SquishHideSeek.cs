using System;
using System.Collections.Generic;
using UnityEngine;

// Prop hunt: host owns roles, checks, time, results; local clients render matching props.
public partial class SquishOnline {
    static readonly Vector3 HideCenter=new Vector3(180,16,-160);
    static readonly Vector3 HideHolding=HideCenter+new Vector3(58,0,0);
    static readonly Vector3 HideWatch=HideCenter+new Vector3(58,0,12);
    static readonly int[][] HidePools={new[]{100,101,102,103,107,104,105,106},new[]{101,103,108,109,1,14,104,106},new[]{104,105,106,109,110,111,7,0},new[]{100,102,103,107,104,105,106,109},new[]{100,107,108,109,104,105,106,111}};
    int hideTheme; int previousHideTheme=-1;
    int[] HideKinds=>HidePools[hideTheme];
    public string HideMapName=>new[]{"薑餅屋與糖霜庭院","甜點咖啡館與露台","森林度假村","糖果遊樂園","雪境市集"}[hideTheme];
    public const float HideSearchSeconds=150f, HidePrepSeconds=30f, HideChangeAtRemaining=HideSearchSeconds-60f, HideChoiceSeconds=10f;
    public bool HideChoiceOpen=>IsHideSeek&&!RaceFinished&&!HidePreparing&&HideLocalRow!=null&&!HideIsSeeker(HideLocalRow)&&!HideLocalRow.finished&&HideLocalRow.hideChoiceState==1&&RaceRemaining>HideChangeAtRemaining-HideChoiceSeconds;
    public float HideChoiceTime=>Mathf.Clamp(RaceRemaining-(HideChangeAtRemaining-HideChoiceSeconds),0,HideChoiceSeconds);
    public int HideOption(int i){var r=HideLocalRow;return r==null?-1:i==0?r.hideA:i==1?r.hideB:r.hideC;}
    public bool HideMustMove=>HideLocalRow!=null&&HideLocalRow.hideMove;
    public float HideMoveDistance=>HideLocalRow==null?0:Mathf.Max(0,5f-HideHorizontalDistance(game.Player.transform.position,HideLocalRow.hideOrigin));
    float HideHorizontalDistance(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
    public void PickHideOption(int i){if(HideChoiceOpen&&i>=0&&i<3)HideRequest("hidePick",i);}
    readonly List<int> hidePropKinds=new List<int>();
    readonly Dictionary<ulong,float> hideMoveHintAt=new Dictionary<ulong,float>();
    bool hideEventAnnounced;
    bool HideOutside(Vector3 p){return p.y<HideCenter.y-2||Mathf.Abs(p.x-HideCenter.x)>42||Mathf.Abs(p.z-HideCenter.z)>34;}
    Vector3 HideEntrance=>HideCenter+new Vector3(10,.12f,0);
    readonly List<Vector3> hideProps=new List<Vector3>();
    readonly List<Transform> hidePropObjects=new List<Transform>();
    readonly Dictionary<ulong,float> hideCheckAt=new Dictionary<ulong,float>();
    readonly Dictionary<ulong,float> hideChangeAt=new Dictionary<ulong,float>();
    readonly Dictionary<ulong,float> hideTauntAt=new Dictionary<ulong,float>();
    bool hideSearchOpened;
    float hideLocalActionAt;
    public bool IsHideSeek {get{return Racing&&PartyMode==3;}}
    public bool HidePreparing {get{return IsHideSeek&&Time.realtimeSinceStartup<raceStarts+HidePrepSeconds;}}
    public float HideTime {get{return Mathf.Max(0,raceStarts+HidePrepSeconds-Time.realtimeSinceStartup);}}
    RaceRow HideLocalRow {get{return net==null?null:standings.Find(r=>(ulong)r.id==net.LocalClientId);}}
    bool HideIsSeeker(RaceRow r){return r!=null&&(r.firstGhost||r.infected);}
    public bool HideAmSeeker {get{return HideIsSeeker(HideLocalRow);}}
    public bool HideAmFound {get{return HideLocalRow!=null&&HideLocalRow.finished;}}
    public int HideShapeIndex {get{return HideLocalRow==null?-1:HideLocalRow.disguise;}}
    public string HideMyShape {get{var r=HideLocalRow;return r==null||r.disguise<0?"—":SquishHideProps.Name(r.disguise);}}
    public float HideActionCooldown {get{return Mathf.Max(0,hideLocalActionAt-Time.realtimeSinceStartup);}}
    bool HideLocalLocked {get{return IsHideSeek&&(HideAmSeeker&&HidePreparing||HideChoiceOpen);}}
    Vector3 HideSpawn(int slot){return HideCenter+new Vector3(12+(slot%3)*3.5f,.12f,slot<3?-3.2f:3.2f);}
    Vector3 HideWatchPoint(int slot){return HideWatch+new Vector3((slot%3-1)*1.5f,.12f,(slot/3-.5f)*1.5f);}
    void HideBlock(string name,Vector3 offset,Vector3 size,Material m,bool solid=true){SquishArt.Round(name,raceRoot,HideCenter+offset,size,.10f,m,solid);}
    void AddHideProp(Vector3 offset,int kind){
        Vector3 pos=HideCenter+offset;var prop=new GameObject("Scene prop "+SquishHideProps.Name(kind));prop.transform.SetParent(raceRoot,false);prop.transform.position=pos;
        SquishPlayer.MakeHideToy(prop.transform,kind);hideProps.Add(pos);hidePropKinds.Add(kind);hidePropObjects.Add(prop.transform);
    }
    void BuildHideArena(int seed){
        ClearHideRecon();hideTheme=seed%HidePools.Length;hideProps.Clear();hidePropObjects.Clear();hidePropKinds.Clear();hideCheckAt.Clear();hideChangeAt.Clear();hideTauntAt.Clear();hideMoveHintAt.Clear();hideEventAnnounced=false;hideSearchOpened=false;hideLocalActionAt=0;ResetHideUpgrade();
        var rng=new System.Random(seed);var wall=SquishHideProps.ColorMat("Theme wall "+hideTheme,hideTheme==0?new Color(.72f,.43f,.24f):hideTheme==1?new Color(.73f,.59f,.50f):hideTheme==4?new Color(.38f,.49f,.60f):new Color(.55f,.42f,.28f));
        var trim=SquishHideProps.ColorMat("Theme trim "+hideTheme,hideTheme==0?new Color(.99f,.91f,.78f):hideTheme==1?new Color(.92f,.76f,.66f):hideTheme==4?new Color(.92f,.95f,.99f):new Color(.79f,.65f,.42f));
        var ground=SquishHideProps.ColorMat("Theme grass "+hideTheme,hideTheme==0?new Color(.53f,.75f,.61f):hideTheme==1?new Color(.68f,.76f,.66f):hideTheme==4?new Color(.77f,.87f,.91f):new Color(.42f,.65f,.40f));
        HideBlock("Large connected outdoor courtyard",new Vector3(0,-.4f,0),new Vector3(84,.8f,68),ground);
        BuildHideLandscape(seed,wall,trim,ground);
        // A walk-through interior and connected courtyard: roof is cut away for third-person visibility.
        HideBlock("Interior floor",new Vector3(-7,.025f,0),new Vector3(18,.05f,16),trim,false);
        foreach(int side in new[]{-1,1}){
            if(hideTheme>=2){foreach(int z in new[]{-7,0,7})HideBlock("Open pavilion post",new Vector3(-7+side*9,1.8f,z),new Vector3(.65f,3.6f,.65f),wall);}
            else HideBlock("Room side wall",new Vector3(-7+side*9,1.8f,0),new Vector3(.65f,3.6f,16),wall);
            HideBlock("Icing eave",new Vector3(-7+side*9,3.69f,0),new Vector3(1.1f,.3f,16.6f),trim,false);
            foreach(int x in new[]{-1,1}){if(hideTheme<2)HideBlock("Door side",new Vector3(-7+x*5.65f,1.8f,side*8),new Vector3(6.7f,3.6f,.65f),wall);HideBlock("Icing trim",new Vector3(-7+x*5.65f,3.69f,side*8),new Vector3(7.1f,.3f,1.1f),trim,false);}
            HideBlock("Open doorway lintel",new Vector3(-7,3.43f,side*8),new Vector3(4.6f,.35f,.65f),trim,false);
        }
        if(hideTheme==0){
            // Sloped gingerbread roof edges, large open central cutaway; doors remain open.
            for(int side=-1;side<=1;side+=2){var roof=SquishArt.Round("Gingerbread roof edge",raceRoot,HideCenter+new Vector3(-7+side*7.8f,4.25f,0),new Vector3(3.6f,.48f,17.2f),.12f,wall,false);roof.transform.localRotation=Quaternion.Euler(0,0,-side*25);}
            for(int i=0;i<9;i++)SquishArt.Ball("Sugar roof drops",raceRoot,HideCenter+new Vector3(-15+i*2,3.88f,-8.5f),new Vector3(.65f,.58f,.65f),i%2==0?SquishWorld.pink:SquishWorld.cream);
        }else if(hideTheme==1){
            for(int i=0;i<9;i++)HideBlock("Striped cafe awning",new Vector3(-15+i*2,3.65f,-9.1f),new Vector3(2,.22f,2.5f),i%2==0?SquishWorld.pink:trim,false);
            HideBlock("Cafe counter",new Vector3(-13,.65f,0),new Vector3(1.2f,1.3f,6),wall);
            HideBlock("Cafe outdoor deck",new Vector3(17,.035f,0),new Vector3(13,.07f,16),trim,false);
            foreach(int z in new[]{-7,7})HideBlock("Terrace privacy screen",new Vector3(19,1.05f,z),new Vector3(6,2.1f,.55f),wall);
        }else{
            for(int i=0;i<5;i++)HideBlock("Picnic pavilion beam",new Vector3(-15+i*4,3.85f,0),new Vector3(.35f,.35f,16),wall,false);
            foreach(int z in new[]{-7,7})HideBlock("Park hedge island",new Vector3(11,1f,z),new Vector3(.9f,2f,5),ground);
        }
        SquishWorld.WorldWord(raceRoot,hideTheme==0?"GINGERBREAD HOUSE":hideTheme==1?"DESSERT CAFE":hideTheme==2?"PICNIC PAVILION":hideTheme==4?"WINTER MARKET":"CANDY ARCADE",HideCenter+new Vector3(-7,4.1f,-8.8f),.65f,Color.white);
        HideBlock("Connecting path",new Vector3(-7,.035f,-15),new Vector3(4,.07f,12),trim,false);
        HideBlock("Garden pathway",new Vector3(9,.035f,0),new Vector3(3,.07f,42),trim,false);
        // Small hedges create genuine occlusion without blocking the connecting paths.
        foreach(int z in new[]{-14,14}){HideBlock("Low garden hedge",new Vector3(16,.65f,z),new Vector3(5,1.3f,.8f),ground);HideBlock("Low garden hedge",new Vector3(-19,.65f,z),new Vector3(3,1.3f,.8f),ground);}
        int[] indoor={HideKinds[0],HideKinds[1],HideKinds[2],HideKinds[3]};int[] outdoor={HideKinds[4],HideKinds[5],HideKinds[6],HideKinds[7]};
        // Every selectable disguise occurs multiple times; fixed zones plus seeded order/jitter.
        int n=0;foreach(int z in new[]{-5,-2,2,5})foreach(int x in new[]{-11,-7,-3}){int k=indoor[(n++ + seed%4)%4];AddHideProp(new Vector3(x+(float)(rng.NextDouble()-.5)*.35f,0,z),k);}
        n=0;foreach(int z in new[]{-18,-11,0,11,18})foreach(int x in new[]{-22,-18,5,15,22}){if(z==0&&x==5)continue;int k=outdoor[(n++ + seed%4)%4];AddHideProp(new Vector3(x,0,z+(float)(rng.NextDouble()-.5)*.35f),k);}
        // Additional dessert stands outside the building, so indoor disguises also work in the yard.
        for(int i=0;i<8;i++)AddHideProp(new Vector3(-13+i*3.6f,0,i%2==0?-16:16),indoor[(i+seed%4)%4]);
        BuildHideOuterDistricts(seed,wall,trim,ground);
        BuildHideDetails(wall,trim,ground);
        SquishArt.Round("Seeker waiting terrace",raceRoot,HideHolding-Vector3.up*.35f,new Vector3(7,.7f,7),.18f,SquishWorld.yellow,true);
        SquishArt.Round("Found players terrace",raceRoot,HideWatch-Vector3.up*.35f,new Vector3(8,.7f,7),.18f,SquishWorld.sky,true);
    }
    void ChooseHideSeeker(){
        var ids=new List<ulong>();foreach(var kv in raceActors)if(!kv.Value.finished)ids.Add(kv.Key);
        if(ids.Count==0)return;
        ulong chosen=ids[UnityEngine.Random.Range(0,ids.Count)];var row=raceActors[chosen];row.firstGhost=true;row.disguise=-1;row.hideChoiceState=0;row.hideMove=false;
        PartyTeleport(chosen,hideSearchOpened?HideEntrance:HideHolding+Vector3.up*.12f);
    }
    string HideRole(RaceRow r){return r==null?"準備中":r.firstGhost?"尋找者":r.infected?"協助尋找者":r.finished?"已被找到 · 觀戰":"躲藏者 · "+SquishHideProps.Name(r.disguise);}
    void SyncHideVisuals(){
        if(!IsHideSeek)return;
        var me=HideLocalRow;if(me!=null)game.Player.SetHideDisguise(!HideIsSeeker(me)&&!me.finished?me.disguise:-1);
        foreach(var kv in peers){if(kv.Value.avatar==null)continue;var row=standings.Find(r=>(ulong)r.id==kv.Key);kv.Value.avatar.SetHideDisguise(row!=null&&!HideIsSeeker(row)&&!row.finished?row.disguise:-1);}
    }
    void ClearHideVisuals(){ClearHideRecon();if(game!=null&&game.Player!=null)game.Player.SetHideDisguise(-1);foreach(var p in peers.Values)if(p.avatar!=null)p.avatar.SetHideDisguise(-1);hideProps.Clear();hidePropObjects.Clear();hideCheckAt.Clear();hideChangeAt.Clear();hideTauntAt.Clear();hideMoveHintAt.Clear();hidePropKinds.Clear();hideSearchOpened=false;ResetHideUpgrade();}
    bool HideWallBetween(Vector3 a,Vector3 b){Vector3 d=b-a;if(d.sqrMagnitude<.001f)return false;foreach(var hit in Physics.RaycastAll(a,d.normalized,d.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider.transform.IsChildOf(raceRoot))return true;return false;}
    bool HideCanCheck(Vector3 a,Vector3 b,int kind){return HideHorizontalDistance(a,b)<=14f&&Mathf.Abs(a.y-b.y)<3f&&!HideWallBetween(a+Vector3.up*.85f,SquishHideProps.HitBounds(kind,b).center);}
    public void HideInput(){
        if(!IsHideSeek||RaceFrozen||net==null||HideLocalRow==null)return;
        if(!HideAmSeeker){if(HidePreparing&&Input.GetKeyDown(KeyCode.Q))HideRequest("hideChange",-1);if(Input.GetKeyDown(KeyCode.F)&&!HidePreparing)HideRequest("hideTaunt",-1);return;}
        if(!HidePreparing){for(int i=0;i<4;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))UseHideSkill(i);}
        if(!HidePreparing&&HideActionCooldown<=0&&Input.GetKeyDown(KeyCode.E)){HideRequest("hideSweep",-1);return;}
        if(HidePreparing||HideActionCooldown>0||!Input.GetMouseButtonDown(0)||Camera.main==null||SquishGUI.PointerOverHud(game))return;
        Ray ray=Camera.main.ScreenPointToRay(Input.mousePosition);float nearest=100f;long target=-2;
        // Actual walls occlude candidates; choose nearest toy-shaped bounding volume along cursor ray.
        foreach(var hit in Physics.RaycastAll(ray,100f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider.transform.IsChildOf(raceRoot))nearest=Mathf.Min(nearest,hit.distance);
        for(int i=0;i<hideProps.Count;i++){if(HideModelRay(hidePropObjects[i],ray,out float distance)&&distance<nearest){nearest=distance;target=-1;}}
        foreach(var r in standings){if(HideIsSeeker(r)||r.finished)continue;ulong id=(ulong)r.id;if(!peers.TryGetValue(id,out var peer)||peer.avatar==null)continue;if(peer.avatar.HideDisguiseRay(ray,out float distance)&&distance<nearest){nearest=distance;target=r.id;}}
        if(target==-2)return;
        HideRequest("hideCheck",target);
    }
    public static bool HideModelRay(Transform model,Ray ray,out float distance){distance=float.MaxValue;if(model==null)return false;bool hit=false;foreach(var r in model.GetComponentsInChildren<Renderer>()){if(!r.enabled)continue;var b=r.bounds;b.Expand(.22f);if(b.IntersectRay(ray,out float d)&&d<distance){distance=d;hit=true;}}return hit;}
    void HideRequest(string op,long target){if(IsHost)HostHideAction(net.LocalClientId,op,target);else Send(Unity.Netcode.NetworkManager.ServerClientId,new Packet{op=op,id=target,text=raceToken});}
    void HideSetCooldown(ulong id,float seconds){if(id==net.LocalClientId)hideLocalActionAt=Time.realtimeSinceStartup+seconds;else if(!bots.ContainsKey(id))Send(id,new Packet{op="hideCooldown",text=raceToken,remaining=seconds});}
    void HostHideAction(ulong id,string op,long target){
        if(!IsHost||!IsHideSeek||RaceRoundLocked||!raceActors.TryGetValue(id,out var actor)||actor.finished)return;
        float now=Time.realtimeSinceStartup;
        if(op=="hideSkill"){if(HideIsSeeker(actor)&&hideSearchOpened&&target>=0&&target<4)HostHideSkill(id,(int)target,now);return;}
        if(op=="hidePick"&&!HideIsSeeker(actor)){if(actor.hideChoiceState==1&&RaceRemaining>HideChangeAtRemaining-HideChoiceSeconds&&target>=0&&target<3)ApplyHideChoice(id,actor,(int)target,now);return;}
        if(op=="hideChange"&&!HideIsSeeker(actor)&&!hideSearchOpened){if(hideChangeAt.TryGetValue(id,out float until)&&now<until)return;hideChangeAt[id]=now+3f;int i=Array.IndexOf(HideKinds,actor.disguise);actor.disguise=HideKinds[(i+1)%HideKinds.Length];UpdateStandings();BroadcastRaceState();return;}
        if(op=="hideTaunt"&&!HideIsSeeker(actor)&&hideSearchOpened){if(hideTauntAt.TryGetValue(id,out float until)&&now<until)return;hideTauntAt[id]=now+12;actor.taunts=Mathf.Min(3,actor.taunts+1);Vector3 p=ActorPos(id);PlayHideSound(p);Broadcast(new Packet{op="hideSound",text=raceToken,pos=p});Notice(id,"捏捏聲已發出！成功躲到最後可獲得額外獎勵。");return;}
        if((op!="hideCheck"&&op!="hideSweep")||!HideIsSeeker(actor)||!hideSearchOpened||(hideCheckAt.TryGetValue(id,out float next)&&now<next))return;
        if(op=="hideSweep"){
            target=-1;float best=3.2f;Vector3 p=ActorPos(id);
            foreach(var kv in raceActors){if(HideIsSeeker(kv.Value)||kv.Value.finished)continue;Vector3 q=ActorPos(kv.Key);float d=HideHorizontalDistance(p,q);if(d<=best&&HideCanCheck(p,q,kv.Value.disguise)){best=d;target=(long)kv.Key;}}
            if(target<0){hideCheckAt[id]=now+3f;HideSetCooldown(id,3f);Notice(id,"近距離檢查：3.2 公尺內沒有可確認的躲藏者。");return;}
        }
        if(target>=0&&raceActors.TryGetValue((ulong)target,out var found)&&!HideIsSeeker(found)&&!found.finished&&HideCanCheck(ActorPos(id),ActorPos((ulong)target),found.disguise)){
            found.infected=true;found.disguise=-1;found.hideChoiceState=0;found.hideMove=false;found.finish=now-raceStarts-HidePrepSeconds;if(bots.TryGetValue((ulong)target,out var helper))helper.nextThink=0;actor.catches++;hideCheckAt[(ulong)target]=now+3f;HideSetCooldown((ulong)target,3f);PartyTeleport((ulong)target,HideEntrance);hideCheckAt[id]=now+1f;HideSetCooldown(id,1f);Notice(id,"找到一位躲藏者！");Notice((ulong)target,"被找到了！加入尋找者隊伍，協助尋找其他玩家。");UpdateStandings();BroadcastRaceState();
        }else{hideCheckAt[id]=now+.8f;HideSetCooldown(id,.8f);Notice(id,"沒找到，再試其他物品！冷卻 0.8 秒。");}
    }
    void PlayHideSound(Vector3 p){var clip=Resources.Load<AudioClip>("Audio/Squish_Workshop_1");if(clip==null)return;var obj=new GameObject("Hide seek spatial taunt");obj.transform.position=p;var source=obj.AddComponent<AudioSource>();source.clip=clip;source.spatialBlend=1;source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=2;source.maxDistance=32;source.volume=.9f;source.Play();Destroy(obj,clip.length+.2f);}
    void OfferHideChoice(RaceRow row){
        var choices=new List<int>(HideKinds);choices.Remove(row.disguise);
        for(int i=choices.Count-1;i>0;i--){int j=UnityEngine.Random.Range(0,i+1);int t=choices[i];choices[i]=choices[j];choices[j]=t;}
        row.hideA=choices[0];row.hideB=choices[1];row.hideC=choices[2];row.hideChoiceState=1;
    }
    void ApplyHideChoice(ulong id,RaceRow row,int option,float now){
        if(row.hideChoiceState!=1||row.finished||HideIsSeeker(row))return;
        row.disguise=option==0?row.hideA:option==1?row.hideB:row.hideC;row.hideChoiceState=2;row.hideMove=true;row.hideOrigin=ActorPos(id);hideMoveHintAt[id]=now+15f;
        Vector3 pos=ActorPos(id);PlayHideSound(pos);Broadcast(new Packet{op="hideSound",text=raceToken,pos=pos});
        Notice(id,"變身成功！請移動至少 5 公尺換藏身處，否則 15 秒後會反覆發出提示聲。");
        if(bots.TryGetValue(id,out var bot)){bot.nextThink=now+8;float best=float.MaxValue;for(int i=0;i<hideProps.Count;i++){if(hidePropKinds[i]!=row.disguise)continue;float d=HideHorizontalDistance(pos,hideProps[i]);if(d>=6&&d<best){best=d;bot.goal=hideProps[i]+Vector3.right*1.2f;}}}
        UpdateStandings();BroadcastRaceState();
    }
    void TickHideChoices(float now){
        if(!hideSearchOpened||RaceRemaining>HideChangeAtRemaining)return;
        if(!hideEventAnnounced){hideEventAnnounced=true;foreach(var kv in raceActors)if(HideIsSeeker(kv.Value))Notice(kv.Key,"變身事件！躲藏者必須換造型及藏身位置，注意提示聲。");}
        foreach(var kv in raceActors){var row=kv.Value;ulong id=kv.Key;if(HideIsSeeker(row)||row.finished)continue;
            if(row.hideChoiceState==0)OfferHideChoice(row);
            if(row.hideChoiceState==1&&(row.bot||RaceRemaining<=HideChangeAtRemaining-HideChoiceSeconds))ApplyHideChoice(id,row,UnityEngine.Random.Range(0,3),now);
            if(row.hideMove){if(HideHorizontalDistance(ActorPos(id),row.hideOrigin)>=5f){row.hideMove=false;hideMoveHintAt.Remove(id);}
                else if(hideMoveHintAt.TryGetValue(id,out float hint)&&now>=hint){hideMoveHintAt[id]=now+5f;Vector3 pos=ActorPos(id);PlayHideSound(pos);Broadcast(new Packet{op="hideSound",text=raceToken,pos=pos});Notice(id,"還沒換藏身處！提示聲每 5 秒發出，移動 5 公尺即可停止。");}}
        }
    }
    void TickHideSeek(float now){
        if(!hideSearchOpened&&now>=raceStarts+HidePrepSeconds){hideSearchOpened=true;foreach(var kv in raceActors)if(HideIsSeeker(kv.Value))PartyTeleport(kv.Key,HideEntrance);BroadcastRaceState();}
        bool seeker=false;int alive=0;foreach(var kv in raceActors){var row=kv.Value;if(HideIsSeeker(row)){seeker=true;continue;}if(row.finished)continue;alive++;var p=ActorPos(kv.Key);if(HideOutside(p))PartyTeleport(kv.Key,HideSpawn(row.slot));}
        if(!seeker&&alive>0){ChooseHideSeeker();alive--;}
        foreach(var kv in raceActors)if(HideIsSeeker(kv.Value)&&hideSearchOpened){var p=ActorPos(kv.Key);if(HideOutside(p))PartyTeleport(kv.Key,HideEntrance);}
        TickHideChoices(now);TickHideUpgrade(now);UpdateStandings();if(alive==0||now>=raceEnds){FinishRace(now);return;}if(now>=raceStateAt){raceStateAt=now+.25f;BroadcastRaceState();}
    }
    void SortHideSeek(){
        int survivors=standings.FindAll(r=>!HideIsSeeker(r)&&!r.finished).Count;
        standings.Sort((a,b)=>{int A=a.firstGhost?(survivors==0?0:1):a.infected||a.finished?2:0;int B=b.firstGhost?(survivors==0?0:1):b.infected||b.finished?2:0;int c=A.CompareTo(B);if(c!=0)return c;if(a.infected&&b.infected){c=b.finish.CompareTo(a.finish);if(c!=0)return c;}return a.slot.CompareTo(b.slot);});
        for(int i=0;i<standings.Count;i++)standings[i].rank=!HideIsSeeker(standings[i])&&!standings[i].finished?1:i+1;
    }
    void TickHideBot(ulong id,Bot bot,RaceRow row,Peer peer,float now){
        if(HideIsSeeker(row)&&!hideSearchOpened)return;
        Vector3 p=bot.motor.transform.position;float dt=Mathf.Min(Time.deltaTime,.05f);if(dt<=0)return;
        if(HideIsSeeker(row)){
            if(now>=bot.nextThink||Vector3.Distance(p,bot.goal)<.8f){bot.nextThink=now+UnityEngine.Random.Range(2f,4f);if(hideProps.Count>0){bot.goal=hideProps[UnityEngine.Random.Range(0,hideProps.Count)];var suspects=new List<ulong>();foreach(var kv in raceActors)if(!HideIsSeeker(kv.Value)&&!kv.Value.finished)suspects.Add(kv.Key);if(suspects.Count>0&&UnityEngine.Random.value<.65f){Vector3 hint=ActorPos(suspects[UnityEngine.Random.Range(0,suspects.Count)]);bot.goal=hint+new Vector3(UnityEngine.Random.Range(-3f,3f),0,UnityEngine.Random.Range(-3f,3f));}}}
            if(now>=bot.prankAt){bot.prankAt=now+UnityEngine.Random.Range(2.2f,4.5f);foreach(var kv in raceActors){if(HideIsSeeker(kv.Value)||kv.Value.finished)continue;Vector3 target=ActorPos(kv.Key);if(Vector3.Distance(p,target)<3.6f&&HideCanCheck(p,target,kv.Value.disguise)&&UnityEngine.Random.value<.48f){HostHideAction(id,"hideCheck",(long)kv.Key);break;}}}
        }else if(hideProps.Count>0){
            if(now>=bot.nextThink){bot.nextThink=now+UnityEngine.Random.Range(hideSearchOpened?8f:3f,hideSearchOpened?15f:5f);if(!hideSearchOpened||UnityEngine.Random.value<.2f){var spots=new List<Vector3>();for(int i=0;i<hideProps.Count;i++)if(hidePropKinds[i]==row.disguise)spots.Add(hideProps[i]);Vector3 spot=spots.Count>0?spots[UnityEngine.Random.Range(0,spots.Count)]:hideProps[UnityEngine.Random.Range(0,hideProps.Count)];bot.goal=spot+new Vector3(1.5f,0,0);}}
        }
        Vector3 destination=bot.goal;
        if(hideTheme<2){
            Vector3 from=p-HideCenter,to=destination-HideCenter;
            bool inRoom=Mathf.Abs(from.x+7)<8.7f&&Mathf.Abs(from.z)<7.9f;
            bool targetRoom=Mathf.Abs(to.x+7)<8.7f&&Mathf.Abs(to.z)<7.9f;
            if(inRoom!=targetRoom){
                float side=(inRoom?to.z:from.z)<0?-1:1;
                if(inRoom)destination=HideCenter+new Vector3(-7,0,side*9.6f);
                else if(Mathf.Abs(from.x+7)>1.4f||Mathf.Abs(from.z)<7.9f)destination=HideCenter+new Vector3(-7,0,side*10.2f);
                else destination=HideCenter+new Vector3(-7,0,side*6f);
            }
        }
        Vector3 d=destination-p;d.y=0;Vector3 dir=d.magnitude>.35f?d.normalized:Vector3.zero;
        if(dir.sqrMagnitude>.01f&&HideWallBetween(p+Vector3.up*.65f,p+Vector3.up*.65f+dir*1.5f)){Vector3 left=Quaternion.Euler(0,-80,0)*dir;dir=HideWallBetween(p+Vector3.up*.65f,p+Vector3.up*.65f+left*1.7f)?Quaternion.Euler(0,80,0)*dir:left;}
        if(bot.motor.isGrounded&&bot.vy<0)bot.vy=-2;bot.vy-=20.6f*dt;
        var flags=bot.motor.Move((dir*(HideIsSeeker(row)?4.5f:3.2f)+Vector3.up*bot.vy)*dt);if((flags&CollisionFlags.Below)!=0&&bot.vy<0)bot.vy=-2;
        peer.pose.pos=bot.motor.transform.position;peer.pose.grounded=bot.motor.isGrounded;if(dir.sqrMagnitude>.01f)peer.pose.yaw=Quaternion.LookRotation(dir).eulerAngles.y;peer.pose.tool=0;peer.pose.flag=false;peer.pose.effect=0;peer.avatar.RemotePose(peer.pose.pos,peer.pose.yaw,false,dir.magnitude);
    }
}
