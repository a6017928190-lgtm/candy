using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Host-managed race; all machines build the same isolated route from the seed.
public partial class SquishOnline {
    [Serializable] public class RaceRow {
        public long id; public string name; public bool bot, finished;
        public int step, checkpoint, rank, item, coins, pranks, falls, slot, raceTool; public string title; public bool falling, infected, firstGhost, escaped; public int keyMask; public int catches, disguise=-1, taunts; public int hideChoiceState, hideA=-1, hideB=-1, hideC=-1; public bool hideMove; public Vector3 hideOrigin; public float score, finish, roleSince;
    }
    const int RaceLength=20;
    const float RaceDuration=100f;
    const float RaceIntroSeconds=20f;
    const float QuickIntroSeconds=3f;
    readonly Dictionary<ulong,int> completedModes=new Dictionary<ulong,int>();
    public bool QuickRound {get;private set;}
    bool AllKnowMode(int mode){
        foreach(ulong id in ActorIds())if(!bots.ContainsKey(id)&&(!completedModes.TryGetValue(id,out int mask)||(mask&(1<<mode))==0))return false;
        return true;
    }
    void RememberCompletedMode(){foreach(var r in raceActors.Values)if(!r.bot){ulong id=(ulong)r.id;completedModes.TryGetValue(id,out int mask);completedModes[id]=mask|(1<<PartyMode);}}

    const float RaceBreakDelay=3f;
    public int RaceTool {get;private set;}
    public bool RaceToolIntro {get{return Racing && RaceCountdown>0;}}
    public bool RaceToolAllowed(ulong id,int tool){return !Racing || (raceActors.TryGetValue(id,out var r)&&r.raceTool==tool);}
    public void DrawBreakingPads(System.Action<Vector3,float> draw){if(!Racing)return;foreach(var kv in pendingBreaks)if(kv.Key>=0&&kv.Key<racePads.Count&&racePads[kv.Key].gameObject.activeSelf)draw(racePads[kv.Key].transform.position+Vector3.up*.65f,Mathf.Max(0,kv.Value-Time.realtimeSinceStartup));}
    readonly List<SquishPad> racePads=new List<SquishPad>();
    readonly Dictionary<ulong,RaceRow> raceActors=new Dictionary<ulong,RaceRow>();
    readonly Dictionary<ulong,int[]> beforeRaceKits=new Dictionary<ulong,int[]>();
    readonly Dictionary<ulong,float> touchAt=new Dictionary<ulong,float>();
    
    List<RaceRow> standings=new List<RaceRow>();
    Transform raceRoot;
    Vector3 raceReturn;
    int[] beforeRaceStock;
    int raceSeed;
    string raceToken;
    float raceStarts,raceEnds,raceStateAt;
    bool replayRequested;
    readonly Dictionary<ulong,int> previousRaceSlots=new Dictionary<ulong,int>();
    readonly Dictionary<ulong,int> plannedRaceSlots=new Dictionary<ulong,int>();
    bool raceFinished;
    static readonly Vector3 RaceStart=new Vector3(85,8,-85);
    Vector3 raceFinish;
    BoxCollider raceFinishCollider;
    public bool Racing {get{return raceRoot!=null;}}
    public bool RaceFrozen {get{return Racing&&(Time.realtimeSinceStartup<raceStarts||raceFinished||LocalRaceFinished||HideLocalLocked);}}
    bool LocalRaceFinished {get{foreach(var r in standings)if(net!=null&&(ulong)r.id==net.LocalClientId)return r.finished;return false;}}
    public bool RaceFinished {get{return raceFinished;}}
    public float RaceRemaining {get{return Mathf.Max(0,raceEnds-Time.realtimeSinceStartup);}}
    public float RaceCountdown {get{return Mathf.Max(0,raceStarts-Time.realtimeSinceStartup);}}
    public List<RaceRow> Standings {get{return standings;}}
    public int MyRank {get{if(net!=null)foreach(var r in standings)if((ulong)r.id==net.LocalClientId)return r.rank;return 0;}}
    List<SquishPad> ActionPads {get{return Racing?racePads:game.Pads;}}
    // Slots are assigned by the host and serialized in RaceRow; standings order never changes spawn positions.
    Vector3 RaceSpawn(int slot){if(PartyMode!=0)return PartySpawn(slot);return RaceStart+new Vector3((Mathf.Clamp(slot,0,5)-2.5f)*1.35f,.12f,0);}
    int FreeRaceSlot(){var free=new List<int>();for(int i=0;i<6;i++){bool used=false;foreach(var row in raceActors.Values)if(row.slot==i){used=true;break;}if(!used)free.Add(i);}return free.Count==0?0:free[UnityEngine.Random.Range(0,free.Count)];}
    // Shuffle without replacement; continuing racers cannot repeat their previous slot.
    // Avoid either outside lane twice in succession for continuing racers.
    bool PlanSlots(List<ulong> ids,int at,bool[] used){
        if(at>=ids.Count)return true;
        ulong id=ids[at];var options=new List<int>();
        for(int i=0;i<6;i++)if(!used[i])options.Add(i);
        for(int i=options.Count-1;i>0;i--){int j=UnityEngine.Random.Range(0,i+1);int temp=options[i];options[i]=options[j];options[j]=temp;}
        foreach(int slot in options){
            if(previousRaceSlots.TryGetValue(id,out int prev)&&(slot==prev||((prev==0||prev==5)&&(slot==0||slot==5))))continue;
            used[slot]=true;plannedRaceSlots[id]=slot;
            if(PlanSlots(ids,at+1,used))return true;
            used[slot]=false;plannedRaceSlots.Remove(id);
        }
        return false;
    }
    void PlanRaceStarts(List<ulong> ids){
        plannedRaceSlots.Clear();if(PartyMode!=0)return;
        // Host first, then the remaining racers; backtracking ensures unique legal slots.
        ids.Remove(net.LocalClientId);ids.Insert(0,net.LocalClientId);
        if(!PlanSlots(ids,0,new bool[6]))plannedRaceSlots.Clear();
    }
    int AssignRaceSlot(ulong id){
        int slot=PartyMode==0&&plannedRaceSlots.TryGetValue(id,out int chosen)?chosen:FreeRaceSlot();
        if(PartyMode==0)previousRaceSlots[id]=slot;
        return slot;
    }
    bool RaceRoundLocked {get{return Racing&&(Time.realtimeSinceStartup<raceStarts||raceFinished);}}
    bool RaceActorLocked(ulong id){return RaceRoundLocked||RaceActorFinished(id);}
    bool ShouldBreakRacePad(int index){return Racing && index>=0 && index<racePads.Count && racePads[index]!=null && racePads[index].Fragile && !missing.ContainsKey(index) && !pendingBreaks.ContainsKey(index);}
    void QueueRacePadBreak(int index){if(!ShouldBreakRacePad(index))return;ApplyRaceBreakWarning(index,RaceBreakDelay);Broadcast(new Packet{op="raceCrack",index=index,remaining=RaceBreakDelay,text=raceToken});}
    void ApplyRaceBreakWarning(int index,float seconds){if(!Racing||index<0||index>=racePads.Count||!racePads[index].gameObject.activeSelf)return;pendingBreaks[index]=Time.realtimeSinceStartup+Mathf.Max(0,seconds);racePads[index].WarnBreak(seconds);}
    void SetActivePadHidden(int i,bool hidden){if(i>=0&&i<ActionPads.Count&&ActionPads[i]!=null){if(Racing){pendingBreaks.Remove(i);ActionPads[i].ClearBreakWarning();}ActionPads[i].gameObject.SetActive(!hidden);}}
    string RankLabel(ulong id){if(!Racing)return "";foreach(var r in standings)if((ulong)r.id==id)return (r.rank==1?"♛ ":"")+"第 "+r.rank+" 名 · ";return "";}
    bool RaceSafe(Vector3 pos){if(PartyMode!=0)return false;return (Mathf.Abs(pos.x-RaceStart.x)<5.7f&&Mathf.Abs(pos.z-RaceStart.z)<3.5f&&Mathf.Abs(pos.y-8)<3f)||(Vector3.Distance(pos,raceFinish)<3.6f);}
    public void StartRace(){StartParty(0);}
    public void StartParty(int mode){
        if(!Active||!IsHost||Racing)return;
        ClearPrankEffects();PartyMode=Mathf.Clamp(mode,0,3);raceSeed=UnityEngine.Random.Range(1,1000000000);raceToken=Guid.NewGuid().ToString("N");
        if(PartyMode==2){if(raceSeed%3==previousEscapeTheme)raceSeed++;previousEscapeTheme=raceSeed%3;}
        if(PartyMode==3){if(raceSeed%HidePools.Length==previousHideTheme)raceSeed++;previousHideTheme=raceSeed%HidePools.Length;}
        QuickRound=AllKnowMode(PartyMode);BuildRace(raceSeed);raceStarts=Time.realtimeSinceStartup+(QuickRound?QuickIntroSeconds:RaceIntroSeconds);raceEnds=raceStarts+(PartyMode==0?RaceDuration:PartyMode==1?120f:PartyMode==3?HidePrepSeconds+HideSearchSeconds:TagDuration);
        var participants=ActorIds();PlanRaceStarts(participants);
        foreach(var id in participants)AddRaceActor(id);
        plannedRaceSlots.Clear();
        if(PartyMode==2)ChooseFirstGhost();
        if(PartyMode==3)ChooseHideSeeker();
        ApplyRaceActorCollision(true);
        UpdateStandings();Broadcast(RaceStartPacket());BroadcastRaceState();
        game.SetMessage(PartyMode==0?"惡作劇大賽！沿賽道前進，抵達終點即記錄成績。":PartyTitle,4);
    }
    Packet RaceStartPacket(){return new Packet{op="raceStart",flag=QuickRound,kind=PartyMode,seed=raceSeed,text=raceToken,remaining=Mathf.Max(0,raceStarts-Time.realtimeSinceStartup),yaw=RaceRemaining,racers=standings,hidden=PartyHiddenSnapshot(),breaking=RaceBreakingSnapshot()};}
    List<BreakState> RaceBreakingSnapshot(){var result=new List<BreakState>();foreach(var kv in pendingBreaks)result.Add(new BreakState{index=kv.Key,remaining=Mathf.Max(0,kv.Value-Time.realtimeSinceStartup)});return result;}
    void BuildRace(int seed){
        if(Racing)return;raceFinished=false;raceStateAt=0;raceReturn=game.Player.transform.position;
        raceRoot=new GameObject("V2.2.5 isolated prank race").transform;racePads.Clear();standings.Clear();raceActors.Clear();beforeRaceKits.Clear();touchAt.Clear();pendingBreaks.Clear();permanentBroken.Clear();
        beforeRaceStock=(int[])localStock.Clone();Array.Clear(localStock,0,11);Array.Clear(localCd,0,11);hostPrankAt=clientPrankAt=localShieldUntil=0;
        game.CloseOverlay();game.Player.ApplyPrank(0,Vector3.zero,0);RaceTool=0;Equip(0);
        if(PartyMode!=0){BuildPartyArena(seed);game.Player.Teleport(RaceSpawn(0));game.Player.FaceRaceForward();return;}
        var random=new System.Random(seed);var mat=SquishArt.Mat("Race stage vanilla",new Color(.77f,.82f,.97f),.2f);
        SquishArt.Round("Safe starting terrace",raceRoot,RaceStart-Vector3.up*.35f,new Vector3(12,.7f,6),.2f,mat,true);
        // Six distinct slots on one starting line, not six rows at different distances.
        for(int slot=0;slot<6;slot++){
            Vector3 mark=RaceSpawn(slot)-Vector3.up*.105f;
            SquishArt.Round("Start slot "+(slot+1),raceRoot,mark,new Vector3(1.08f,.025f,1.35f),.01f,slot%2==0?SquishWorld.mint:SquishWorld.violet,false);
        }
        SquishArt.Round("Shared starting line",raceRoot,RaceStart+new Vector3(0,.018f,.8f),new Vector3(10,.025f,.12f),.01f,SquishWorld.yellow,false);
        Vector3 p=RaceStart+new Vector3(0,0,4.3f);
        for(int i=0;i<RaceLength;i++){
            // Moderate turns and a small rise, reachable with ordinary manual jump.
            if(i>0)p+=new Vector3((float)(random.NextDouble()-.5)*1.8f,(float)(random.NextDouble()*.28),2.85f);
            var tile=SquishPad.Create(raceRoot,(SquishKind)random.Next(0,15),p,i,random.Next(-25,26));tile.RaceTile=true;racePads.Add(tile);
            // No mid-race tool boxes: each racer keeps their assigned ability.
            // Decorative continuous large side walls, placed well outside the jumping corridor.
        }
        SquishWorld.WorldWord(raceRoot,"START",RaceStart+new Vector3(0,2.5f,-2.6f),1.25f,Color.white);
        raceFinish=p+Vector3.forward*3.0f;
        raceFinishCollider=SquishArt.Round("Finish terrace",raceRoot,raceFinish-Vector3.up*.35f,new Vector3(9,.7f,4),.2f,SquishWorld.mint,true).GetComponent<BoxCollider>();
        SquishWorld.WorldWord(raceRoot,"FINISH",raceFinish+new Vector3(0,2.3f,1.7f),1.2f,Color.white);
        SquishArt.Round("Rose grand wall",raceRoot,RaceStart+new Vector3(-11,6,29),new Vector3(.9f,12,66),.12f,SquishWorld.pink);
        SquishArt.Round("Lilac grand wall",raceRoot,RaceStart+new Vector3(11,6,29),new Vector3(.9f,12,66),.12f,SquishWorld.violet);
        game.Player.Teleport(RaceStart+Vector3.up*.12f);game.Player.FaceRaceForward();
    }
    void AddRaceActor(ulong id){
        if(!Racing||raceFinished||raceActors.ContainsKey(id))return;
        var row=new RaceRow{id=(long)id,name=id==net.LocalClientId?Nickname:peers[id].pose.name,bot=bots.ContainsKey(id),step=0,rank=1,slot=AssignRaceSlot(id),raceTool=PartyMode>=2?0:UnityEngine.Random.Range(1,11),disguise=PartyMode==3?HideKinds[UnityEngine.Random.Range(0,HideKinds.Length)]:-1};raceActors[id]=row;
        row.roleSince=raceStarts;
        if(peers.TryGetValue(id,out var racePeer))racePeer.nextPrank=0;
        var kit=GetKit(id);beforeRaceKits[id]=(int[])kit.stock.Clone();Array.Clear(kit.stock,0,11);Array.Clear(kit.until,0,11);kit.shield=0;kit.stock[row.raceTool]=1;
        Vector3 spawn=RaceSpawn(row.slot);
        if(id==net.LocalClientId){game.Player.Teleport(spawn);RaceTool=row.raceTool;Equip(RaceTool);}
        else if(bots.TryGetValue(id,out var bot)){bot.effect=0;bot.until=0;bot.impulse=Vector3.zero;bot.vy=0;bot.nextThink=0;bot.goal=spawn;bot.prankAt=raceStarts+UnityEngine.Random.Range(4f,9f);peers[id].pose.tool=row.raceTool;bot.motor.enabled=false;bot.motor.transform.position=spawn;bot.motor.enabled=true;peers[id].pose.pos=spawn;}
        else {peers[id].pose.pos=spawn;peers[id].pose.tool=row.raceTool;}
        if(PartyMode==1&&Time.realtimeSinceStartup>raceStarts)EliminateParty(id,row,Time.realtimeSinceStartup);
        ApplyRaceActorCollision(true);
    }
    void RemoveRaceActor(ulong id){raceActors.Remove(id);beforeRaceKits.Remove(id);touchAt.Remove(id);}
    void JoinRunningRace(ulong id){if(!Racing)return;AddRaceActor(id);if(!raceFinished)UpdateStandings();Send(id,RaceStartPacket());BroadcastRaceState();if(raceFinished)Send(id,new Packet{op="raceEnd",text=raceToken,racers=standings});}
    void ReceiveRaceStart(Packet p){
        if(Racing)EndRaceLocal();raceSeed=p.seed;raceToken=p.text;PartyMode=Mathf.Clamp(p.kind,0,3);QuickRound=p.flag;BuildRace(p.seed);raceStarts=Time.realtimeSinceStartup+p.remaining;raceEnds=Time.realtimeSinceStartup+p.yaw;
        standings=p.racers??new List<RaceRow>();
        var me=standings.Find(r=>(ulong)r.id==net.LocalClientId);RaceTool=me!=null?me.raceTool:0;Equip(RaceTool);game.Player.Teleport(PartyMode==3&&me!=null&&me.firstGhost?HideHolding+Vector3.up*.12f:PartyMode==2&&me!=null&&me.firstGhost?EscapeHunterSpawn:RaceSpawn(me!=null?me.slot:0));game.Player.FaceRaceForward();
        if(p.hidden!=null)foreach(int i in p.hidden)SetActivePadHidden(i,true);
        if(p.breaking!=null)foreach(var state in p.breaking)ApplyRaceBreakWarning(state.index,state.remaining);
        SyncPartyLocal();
    }
    void ReceiveRaceState(Packet p){if(!Racing||p.text!=raceToken)return;standings=p.racers??new List<RaceRow>();raceEnds=Time.realtimeSinceStartup+p.remaining;SyncPartyLocal();}
    // Race ranking is independent of prank count and falls. Finished racers always precede unfinished racers.
    void UpdateStandings(){
        standings=new List<RaceRow>(raceActors.Values);
        if(PartyMode==3){SortHideSeek();return;}
        if(PartyMode!=0){SortParty();return;}
        standings.Sort((a,b)=>{
            if(a.finished!=b.finished)return a.finished?-1:1;
            int c;
            if(a.finished){c=a.finish.CompareTo(b.finish);if(c!=0)return c;}
            else {c=b.score.CompareTo(a.score);if(c!=0)return c;c=b.checkpoint.CompareTo(a.checkpoint);if(c!=0)return c;}
            return a.slot.CompareTo(b.slot);
        });
        for(int i=0;i<standings.Count;i++)standings[i].rank=i+1;
    }
    void ApplyRaceActorCollision(bool ignore){
        if(!IsHost||game==null||game.Player==null)return;
        var motors=new List<CharacterController>();var local=game.Player.GetComponent<CharacterController>();if(local!=null)motors.Add(local);
        foreach(var bot in bots.Values)if(bot.motor!=null)motors.Add(bot.motor);
        for(int i=0;i<motors.Count;i++)for(int j=i+1;j<motors.Count;j++)if(motors[i].enabled&&motors[j].enabled&&Physics.GetIgnoreCollision(motors[i],motors[j])!=ignore)Physics.IgnoreCollision(motors[i],motors[j],ignore);
    }
    // Route centres are in increasing Z. Progress is continuous, independent of exact pad contact order.
    // A jump over a pad is legal. Only real supported landings set respawn checkpoints.
    float RouteProgress(RaceRow row,Vector3 pos){
        Vector3 from=RaceStart;
        for(int i=0;i<=RaceLength;i++){
            Vector3 to=i<RaceLength?racePads[i].transform.position:raceFinish;
            if(pos.z<=to.z || i==RaceLength){
                if(pos.z<from.z-.8f||pos.z>to.z+2.3f)return row.checkpoint;
                float t=Mathf.Clamp01((pos.z-from.z)/Mathf.Max(.01f,to.z-from.z));
                Vector3 middle=Vector3.Lerp(from,to,t);
                // A wider start lane is necessary because six racers start side by side.
                float halfWidth=i==0?Mathf.Lerp(4.8f,2.25f,t):i==RaceLength?Mathf.Lerp(2.25f,4.5f,t):2.25f;
                if(Mathf.Abs(pos.x-middle.x)>halfWidth||pos.y<middle.y-.6f||pos.y>middle.y+3.8f)return row.checkpoint;
                return Mathf.Max(row.checkpoint,Mathf.Min(RaceLength+.99f,i+t));
            }
            from=to;
        }
        return row.checkpoint;
    }
    bool ActorGrounded(ulong id){
        if(id==net.LocalClientId)return game.Player.GroundedNow;
        if(bots.TryGetValue(id,out var bot))return bot.motor!=null&&bot.motor.isGrounded;
        return peers.TryGetValue(id,out var peer)&&peer.pose!=null&&peer.pose.grounded;
    }
    static readonly Vector3[] RaceFootSamples={Vector3.zero,Vector3.left*.24f,Vector3.right*.24f,Vector3.forward*.24f,Vector3.back*.24f};
    bool FootOn(Collider surface,Vector3 feet){
        if(surface==null||!surface.enabled||!surface.gameObject.activeInHierarchy)return false;
        Bounds bounds=surface.bounds;
        if(feet.x<bounds.min.x-.4f||feet.x>bounds.max.x+.4f||feet.z<bounds.min.z-.4f||feet.z>bounds.max.z+.4f||feet.y<bounds.max.y-.18f||feet.y>bounds.max.y+.35f)return false;
        foreach(var offset in RaceFootSamples)if(surface.Raycast(new Ray(feet+offset+Vector3.up*.30f,Vector3.down),out RaycastHit hit,.72f)&&hit.normal.y>.45f)return true;
        return false;
    }
    void ObserveRaceActor(ulong id,RaceRow row,Vector3 pos,float now){
        if(ActorGrounded(id)){
            // The entire finish terrace counts, not only a small circle at its centre.
            if(FootOn(raceFinishCollider,pos)){
                row.step=row.checkpoint=RaceLength;row.score=RaceLength+1;row.finished=true;row.finish=Mathf.Max(0,now-raceStarts);return;
            }
            for(int i=RaceLength-1;i>=0;i--){
                var tile=racePads[i];
                if(!FootOn(tile.GetComponent<Collider>(),pos))continue;
                row.checkpoint=Mathf.Max(row.checkpoint,i+1);
                if(ShouldBreakRacePad(i))HostTouch(id,i,.5f,id==net.LocalClientId);
                break;
            }
        }
        row.score=RouteProgress(row,pos);
        row.step=Mathf.Clamp(Mathf.FloorToInt(row.score+.001f),0,RaceLength);
    }
    void BroadcastRaceState(){Broadcast(new Packet{op="raceState",text=raceToken,remaining=RaceRemaining,racers=standings});}
    void TickRace(float now){
        if(!Racing||!IsHost)return;
        if(raceFinished){if(replayRequested){replayRequested=false;int mode=PartyMode;ExitRace();StartParty(mode);}return;}
        if(now<raceStarts)return;
        if(PartyMode==3){TickHideSeek(now);return;}
        if(PartyMode!=0){TickParty(now);return;}
        foreach(var kv in raceActors){var row=kv.Value;if(row.finished)continue;Vector3 pos=ActorPos(kv.Key);if(pos.y<4.8f&&!row.falling){row.falls++;row.falling=true;}else if(pos.y>7)row.falling=false;
            ObserveRaceActor(kv.Key,row,pos,now);
        }
        UpdateStandings();bool all=standings.Count>0&&standings.TrueForAll(r=>r.finished);
        if(now>=raceEnds||all){FinishRace(now);return;}
        if(now>=raceStateAt){raceStateAt=now+.35f;BroadcastRaceState();}
    }
    void FinishRace(float now){
        raceFinished=true;RememberCompletedMode();UpdateStandings();int[] prizes={500,350,250,150,100,60};
        foreach(var row in standings){row.coins=prizes[Mathf.Clamp(row.rank-1,0,5)];float r=UnityEngine.Random.value;
            row.item=row.rank==1?(r<.18f?17:r<.30f?18:r<.70f?16:15):row.rank==2?(r<.40f?16:15):row.rank==3?(r<.15f?16:15):row.rank==4?(r<.35f?15:0):row.rank==5?1:0;}
        var topPrank=standings.Count>0?standings[0]:null;var topFall=topPrank;foreach(var r in standings){if(topPrank==null||r.pranks>topPrank.pranks)topPrank=r;if(topFall==null||r.falls>topFall.falls)topFall=r;r.title=r.rank==1?(PartyMode==1?"捏捏生存王":PartyMode==2?"鬼抓人冠軍":"跑酷冠軍"):r.pranks==0?"和平大使":"跑酷挑戰者";}if(topPrank!=null&&topPrank.pranks>0&&topPrank.rank!=1)topPrank.title="惡作劇之王";if(topFall!=null&&topFall.falls>0&&topFall.rank!=1&&topFall!=topPrank)topFall.title="最慘玩家";
        if(PartyMode==2)foreach(var row in standings){row.item=row.escaped&&row.rank==1?UnityEngine.Random.Range(15,19):-1;row.title=row.escaped?"逃脫冠軍":row.firstGhost&&row.rank==1?"追捕勝利":"逃脫挑戰者";}
        if(PartyMode==3)foreach(var row in standings){if(!HideIsSeeker(row)&&!row.finished){row.coins=450+row.taunts*10;row.title="捏捏躲藏王";}else row.title=row.firstGhost&&row.rank==1?"捏捏尋找王":row.infected?"協助尋找者":"躲貓貓挑戰者";}
        Packet result=new Packet{op="raceEnd",text=raceToken,racers=standings};Broadcast(result);ReceiveRaceEnd(result);
    }
    void ReceiveRaceEnd(Packet p){if(!Racing||p.text!=raceToken)return;raceFinished=true;standings=p.racers??new List<RaceRow>();SyncPartyLocal();foreach(var row in standings)if(net!=null&&(ulong)row.id==net.LocalClientId&&!row.bot&&row.coins>0){row.item=game.ClaimRace(raceToken,row.rank,row.item,row.coins,row.title);SquishSfx.PlayWin();break;}}
    public void ReplayParty(){if(Active&&IsHost&&Racing&&raceFinished)replayRequested=true;}
    public void ExitRace(){if(!IsHost||!Racing||!raceFinished)return;replayRequested=false;ClearPrankEffects();Broadcast(new Packet{op="raceExit",text=raceToken});EndRaceLocal();FillBots();}
    void EndRaceLocal(){
        replayRequested=false;plannedRaceSlots.Clear();
        if(!Racing)return;
        ClearHideVisuals();ApplyRaceActorCollision(false);touchAt.Clear();RaceTool=0;foreach(var peer in peers.Values)if(peer.avatar!=null)peer.avatar.SetRaceGhost(false);
        if(IsHost){foreach(var kv in beforeRaceKits)if(kits.TryGetValue(kv.Key,out var k)){Array.Copy(kv.Value,k.stock,11);Array.Clear(k.until,0,11);k.shield=0;}foreach(var b in bots.Values){if(b.motor==null)continue;b.motor.enabled=false;b.motor.transform.position=game.Player.Spawn+Vector3.forward*2;b.motor.enabled=true;b.phase=0;b.nextPad=0;b.checkpoint=0;b.nextThink=0;b.vy=0;b.effect=0;b.impulse=Vector3.zero;}foreach(var id in bots.Keys)if(peers.TryGetValue(id,out var peer)){peer.pose.tool=0;peer.nextPrank=0;}}
        if(beforeRaceStock!=null)Array.Copy(beforeRaceStock,localStock,11);Array.Clear(localCd,0,11);localShieldUntil=0;hostPrankAt=clientPrankAt=0;beforeRaceStock=null;beforeRaceKits.Clear();raceActors.Clear();standings.Clear();pendingBreaks.Clear();missing.Clear();
        foreach(var o in trapVisuals.Values)if(o!=null)Destroy(o);trapVisuals.Clear();traps.Clear();
        raceRoot.gameObject.SetActive(false);Destroy(raceRoot.gameObject);raceRoot=null;raceFinishCollider=null;racePads.Clear();raceFinished=false;PartyMode=0;QuickRound=false;ClearTagZones();ClearEscape();permanentBroken.Clear();
        if(game!=null&&game.Player!=null){game.Player.ApplyPrank(0,Vector3.zero,0);game.Player.Teleport(raceReturn);game.CloseOverlay();Equip(0);}
    }
    
    public void RespawnRace(){if(!Racing||RaceFrozen)return;if(PartyMode!=0)return;int step=0,slot=0;foreach(var r in standings)if((ulong)r.id==net.LocalClientId){step=r.checkpoint;slot=r.slot;}game.Player.ApplyPrank(0,Vector3.zero,0);game.Player.Teleport(RespawnPoint(step,slot));}
    Vector3 RespawnPoint(int step,int slot){for(int i=Mathf.Min(step-1,RaceLength-1);i>=0;i--)if(racePads[i].gameObject.activeSelf&&!pendingBreaks.ContainsKey(i))return racePads[i].transform.position+Vector3.up*.14f;return RaceSpawn(slot);}
    void TickRaceBot(ulong id,Bot bot,float now){
        if(!raceActors.TryGetValue(id,out var row)||!peers.TryGetValue(id,out var peer)||bot.motor==null)return;
        if(now<raceStarts||raceFinished||row.finished)return;
        if(PartyMode==3){TickHideBot(id,bot,row,peer,now);return;}
        if(PartyMode!=0){TickPartyBot(id,bot,row,peer,now);return;}
        Vector3 pos=bot.motor.transform.position;float dt=Mathf.Min(Time.deltaTime,.05f);if(dt<=0)return;
        if(pos.y<4){bot.motor.enabled=false;bot.motor.transform.position=RespawnPoint(row.checkpoint,row.slot);bot.motor.enabled=true;bot.vy=0;bot.effect=0;bot.impulse=Vector3.zero;pos=bot.motor.transform.position;}
        Vector3 goal=row.checkpoint<RaceLength?racePads[row.checkpoint].transform.position:raceFinish;Vector3 delta=goal-pos;float dy=delta.y;delta.y=0;float dist=delta.magnitude;Vector3 dir=dist>.20f?delta.normalized:Vector3.zero;
        int effect=now<bot.until?bot.effect:0;if(effect==5)dir=Vector3.zero;if(effect==7)dir=-dir;
        if(row.checkpoint<RaceLength&&!racePads[row.checkpoint].gameObject.activeSelf)dir=Vector3.zero;
        if(bot.motor.isGrounded&&bot.vy<0)bot.vy=-2;
        if(bot.motor.isGrounded&&dist>1.5f&&dist<5.5f&&dir.sqrMagnitude>.01f&&effect!=5)bot.vy=7.5f;
        bot.vy+=(effect==4?-3.2f:-20.6f)*dt;if(effect==4)bot.vy=Mathf.Max(-1.8f,bot.vy);bot.impulse=Vector3.MoveTowards(bot.impulse,Vector3.zero,dt*8);
        float speed=3.7f+(float)(id%5)*.22f;if(effect==3)speed*=.4f; if(effect==5)speed=0;
        var flags=bot.motor.Move((dir*speed+bot.impulse+Vector3.up*bot.vy)*dt);if((flags&CollisionFlags.Below)!=0&&bot.vy<0)bot.vy=-2;
        if(now>bot.prankAt&&AllowPranks){
            bot.prankAt=now+UnityEngine.Random.Range(8f,14f);
            int tool=row.raceTool;peer.pose.tool=tool;peer.pose.pos=bot.motor.transform.position;
            if(tool==10)HostUse(id,tool,(long)id,-1);
            else if(tool==3){int i=Mathf.Clamp(row.checkpoint,0,RaceLength-1);HostUse(id,tool,-1,i);}
            else if(tool==1){for(int i=0;i<racePads.Count;i++){if(!racePads[i].gameObject.activeSelf||Vector3.Distance(pos,racePads[i].transform.position)>8)continue;bool occupied=false;foreach(var target in ActorIds())if(target!=id&&CanTarget(target,pos,8)&&OnPad(ActorPos(target),racePads[i].transform.position)){occupied=true;break;}if(occupied){HostPrank(id,peer,i);break;}}}
            else foreach(var target in ActorIds())if(target!=id&&CanTarget(target,pos,5f)){HostUse(id,tool,(long)target,-1);break;}
        }
        peer.pose.pos=bot.motor.transform.position;if(dir.sqrMagnitude>.01f)peer.pose.yaw=Quaternion.LookRotation(dir).eulerAngles.y;peer.pose.effect=effect;peer.pose.shield=Shielded(id);peer.pose.flag=false;peer.avatar.RemotePose(peer.pose.pos,peer.pose.yaw,false,dir.magnitude);
        peer.pose.grounded=bot.motor.isGrounded;
    }
    public void ReportTouch(SquishPad pad,float impact){if(!Active||pad.RaceTile!=Racing)return;if(IsHost)HostTouch(net.LocalClientId,pad.index,impact,true);else Send(NetworkManager.ServerClientId,new Packet{op="touch",index=pad.index,remaining=impact,flag=Racing});}
    bool RaceActorFinished(ulong id){return Racing&&raceActors.TryGetValue(id,out var row)&&row.finished;}
    void RecordPrank(ulong id){if(Racing&&!raceFinished&&raceActors.TryGetValue(id,out var row))row.pranks++;}
    void HostTouch(ulong id,int index,float impact,bool localAlready=false){if(Racing&&RaceActorLocked(id))return;if(index<0||index>=ActionPads.Count||!ActionPads[index].gameObject.activeSelf)return;if(Vector3.Distance(ActorPos(id),ActionPads[index].transform.position)>3.2f)return;if(Racing&&ShouldBreakRacePad(index)){QueueRacePadBreak(index);if(PartyMode==1&&raceActors.TryGetValue(id,out var survivor))survivor.checkpoint++;}if(touchAt.TryGetValue(id,out float t)&&Time.realtimeSinceStartup<t)return;touchAt[id]=Time.realtimeSinceStartup+.4f;impact=Mathf.Clamp01(impact);if(!localAlready)PlayRemoteTouch(index,impact);Broadcast(new Packet{op="touchFx",index=index,remaining=impact,flag=Racing},false,id);}
    void PlayRemoteTouch(int index,float impact){if(index>=0&&index<ActionPads.Count&&ActionPads[index].gameObject.activeSelf)ActionPads[index].VisualLand(impact,false);}
}
