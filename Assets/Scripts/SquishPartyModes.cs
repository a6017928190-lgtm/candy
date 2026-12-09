using System;
using System.Collections.Generic;
using UnityEngine;

// Reuses the private-room race lifecycle. Host is authoritative for elimination, keys and escape.
public partial class SquishOnline {
    public int PartyMode {get;private set;} // 0 = race, 1 = survival, 2 = key escape, 3 = prop hunt
    public string PartyTitle {get{return PartyMode==1?"捏捏地板生存戰":PartyMode==2?"捏捏鑰匙逃脫戰":PartyMode==3?"百變偽裝":"惡作劇跑酷大賽";}}
    readonly HashSet<int> permanentBroken=new HashSet<int>();
    static readonly Vector3 SurvivalCenter=new Vector3(85,30,-85);
    static readonly Vector3 TagCenter=new Vector3(85,12,-85);
    static readonly Vector3 WatchCenter=new Vector3(100,30,-85);
    // Shared timed chase events derive from the host-synchronized remaining time.
    const float TagDuration=120f;
    readonly GameObject[] tagZones=new GameObject[4];
    readonly Dictionary<ulong,float> tagBoostUntil=new Dictionary<ulong,float>(),tagBoostReady=new Dictionary<ulong,float>();
    readonly Vector3[] tagZoneOffsets={new Vector3(-21,0,0),new Vector3(21,0,0),new Vector3(-14,0,16),new Vector3(14,0,-16)};
    public float TagElapsed=>Mathf.Clamp(TagDuration-RaceRemaining,0,TagDuration);
    int TagZonePair=>Mathf.FloorToInt(TagElapsed/15f)%2;
    public float TagZoneTime=>15f-TagElapsed%15f;
    public bool TagFrenzy=>Racing&&PartyMode==2&&!RaceFinished&&RaceCountdown<=0&&TagElapsed>=20f&&TagElapsed%20f<5f;
    public float TagEventTime=>TagFrenzy?5f-TagElapsed%20f:20f-TagElapsed%20f;
    public bool MyTagGhost=>net!=null&&standings.Exists(r=>(ulong)r.id==net.LocalClientId&&r.infected);
    bool OnTagZone(Vector3 pos){for(int i=TagZonePair*2;i<TagZonePair*2+2;i++){Vector3 d=pos-(TagCenter+tagZoneOffsets[i]);if(Mathf.Abs(d.y)<1.5f&&Mathf.Abs(d.x)<2f&&Mathf.Abs(d.z)<2f)return true;}return false;}
    public float TagMoveFactor(Vector3 pos,bool ghost){return net==null?1f:TagMoveFactor(pos,ghost,net.LocalClientId);}
    float TagMoveFactor(Vector3 pos,bool ghost,ulong id){
        if(!Racing||PartyMode!=2||RaceCountdown>0||RaceFinished)return 1f;
        if(ghost){tagBoostUntil.Remove(id);return TagFrenzy?1.36f:1.08f;}
        float now=Time.realtimeSinceStartup;
        if(OnTagZone(pos)&&(!tagBoostReady.TryGetValue(id,out float readyAt)||now>=readyAt)){tagBoostUntil[id]=now+2.5f;tagBoostReady[id]=now+7f;}
        return tagBoostUntil.TryGetValue(id,out float until)&&now<until?1.40f:1f;
    }
    public bool MyTagBoost=>Racing&&PartyMode==2&&!MyTagGhost&&net!=null&&tagBoostUntil.TryGetValue(net.LocalClientId,out float until)&&Time.realtimeSinceStartup<until;
    void ClearTagZones(){for(int i=0;i<tagZones.Length;i++)tagZones[i]=null;tagBoostUntil.Clear();tagBoostReady.Clear();}
    void UpdateTagZones(){if(!Racing||PartyMode!=2)return;for(int i=0;i<tagZones.Length;i++)if(tagZones[i]!=null){bool visible=i/2==TagZonePair;if(tagZones[i].activeSelf!=visible)tagZones[i].SetActive(visible);}}
    void BuildTagZones(){
        ClearTagZones();var mat=SquishArt.Mat("Runner speed zone",new Color(.20f,.95f,.65f),.35f,null,true);
        for(int i=0;i<4;i++){
            var zone=SquishArt.Round("Runner boost "+i,raceRoot,TagCenter+tagZoneOffsets[i]+Vector3.up*.025f,new Vector3(4,.05f,4),.025f,mat,false);
            SquishWorld.WorldWord(zone.transform,"BOOST",new Vector3(0,.9f,0),.65f,new Color(.08f,.28f,.23f));tagZones[i]=zone;zone.SetActive(i<2);
        }
    }
    public bool MySurvivalOut {get{return PartyMode==1&&LocalRaceFinished;}}
    public string MyPartyRole {get{return PartyRole(net!=null?net.LocalClientId:ulong.MaxValue);}}
    string PartyRole(ulong id){var row=standings.Find(r=>(ulong)r.id==id);if(PartyMode==3)return HideRole(row);return row==null?"準備中":row.firstGhost?"鬼 · 獵捕者":row.escaped?"成功逃脫":row.finished?"已被抓 · 觀戰中":"逃跑者 · 鑰匙 "+row.step+" / "+EscapeKeyCount;}
    List<int> PartyHiddenSnapshot(){var list=new List<int>(missing.Keys);foreach(int i in permanentBroken)if(!list.Contains(i))list.Add(i);return list;}
    Vector3 PartySpawn(int slot){
        slot=Mathf.Clamp(slot,0,5);if(PartyMode==3)return HideSpawn(slot);
        if(PartyMode==1)return SurvivalCenter+new Vector3((slot%3-1)*4.6f,.12f,(slot/3==0?-2.3f:2.3f));
        return EscapeSpawn(slot);
    }
    Vector3 WatchPoint(int slot){return WatchCenter+new Vector3((slot%3-1)*1.5f,.12f,(slot/3-.5f)*1.6f);}
    void BuildPartyArena(int seed){
        if(PartyMode==3){BuildHideArena(seed);return;}
        var rng=new System.Random(seed);
        if(PartyMode==1){
            // 5 x 5 x 3, wide tiles with independent break timers, no regeneration.
            var types=new[]{SquishKind.CrispyEgg,SquishKind.CrispyWatermelon,SquishKind.CrispyToast};
            for(int layer=0;layer<3;layer++)for(int z=0;z<5;z++)for(int x=0;x<5;x++){
                var p=SurvivalCenter+new Vector3((x-2)*2.3f,-6f*layer,(z-2)*2.3f);
                var tile=SquishPad.Create(raceRoot,types[(layer+x+z+rng.Next(3))%3],p,racePads.Count);tile.RaceTile=true;racePads.Add(tile);
            }
            SquishArt.Round("Spectator terrace",raceRoot,WatchCenter-Vector3.up*.35f,new Vector3(8,.7f,7),.2f,SquishWorld.mint,true);
            SquishWorld.WorldWord(raceRoot,"WATCH",WatchCenter+new Vector3(0,2.8f,2.5f),1.3f,Color.white);
            return;
        }
        BuildEscapeArena(seed);BuildTagZones();
    }
    void ChooseFirstGhost(){var ids=new List<ulong>(raceActors.Keys);ids.RemoveAll(id=>raceActors[id].finished);if(ids.Count==0)return;ulong hunter=ids[UnityEngine.Random.Range(0,ids.Count)];var row=raceActors[hunter];row.infected=row.firstGhost=true;row.roleSince=raceStarts+2f;PartyTeleport(hunter,EscapeHunterSpawn);}
    void PartyTeleport(ulong id,Vector3 pos){
        if(id==net.LocalClientId){game.Player.ApplyPrank(0,Vector3.zero,0);game.Player.Teleport(pos);}
        else if(bots.TryGetValue(id,out var bot)){bot.motor.enabled=false;bot.motor.transform.position=pos;bot.motor.enabled=true;bot.vy=0;bot.impulse=Vector3.zero;bot.effect=0;peers[id].pose.pos=pos;}
        else if(peers.TryGetValue(id,out var peer)){peer.pose.pos=pos;Send(id,new Packet{op="partyTeleport",text=raceToken,pos=pos});}
    }
    void EliminateParty(ulong id,RaceRow row,float now){if(row.finished)return;row.finished=true;row.finish=Mathf.Max(0,now-raceStarts);row.falls++;PartyTeleport(id,WatchPoint(row.slot));}
    void SyncPartyLocal(){if((PartyMode!=1&&PartyMode!=2)||net==null)return;var row=standings.Find(r=>(ulong)r.id==net.LocalClientId);if(row!=null&&row.finished&&!row.escaped&&!raceFinished){Vector3 watch=PartyMode==2?EscapeWatch(row.slot):WatchPoint(row.slot);if(Vector3.Distance(game.Player.transform.position,watch)>2f){game.Player.ApplyPrank(0,Vector3.zero,0);game.Player.Teleport(watch);}}}
    public string PartyRowText(RaceRow r){if(PartyMode==3)return r.firstGhost?"尋找者":r.infected?"協助尋找":r.finished?"已被找到":"躲藏中";if(PartyMode==1)return r.finished?"淘汰 "+r.finish.ToString("0")+"s":"存活 · 第 "+(3-r.step)+" 層";return r.firstGhost?"獵捕者":r.escaped?"成功逃脫":r.finished?"已被抓":"鑰匙 "+r.step+" / "+EscapeKeyCount;}
    public float PartyRowBar(RaceRow r){if(PartyMode==3)return HideIsSeeker(r)?Mathf.Clamp01(r.catches/5f):r.finished?0f:1f;return PartyMode==1?(r.finished?0f:(3-r.step)/3f):r.firstGhost?Mathf.Clamp01(r.catches/5f):r.finished&&!r.escaped?0f:(float)r.step/EscapeKeyCount;}
    void SortParty(){
        standings.Sort((a,b)=>{
            int c;
            if(PartyMode==1){if(a.finished!=b.finished)return a.finished?1:-1;if(a.finished){c=b.finish.CompareTo(a.finish);if(c!=0)return c;}else{c=b.score.CompareTo(a.score);if(c!=0)return c;c=b.checkpoint.CompareTo(a.checkpoint);if(c!=0)return c;}}
            else {return CompareEscape(a,b);}
            return a.slot.CompareTo(b.slot);
        });for(int i=0;i<standings.Count;i++)standings[i].rank=i+1;
    }
    void TickParty(float now){
        int alive=0;
        if(PartyMode==1){
            foreach(var kv in raceActors){var row=kv.Value;if(row.finished)continue;Vector3 p=ActorPos(kv.Key);
                if(p.y<8f||Mathf.Abs(p.x-SurvivalCenter.x)>8.5f||Mathf.Abs(p.z-SurvivalCenter.z)>8.5f){EliminateParty(kv.Key,row,now);continue;}
                alive++;row.step=p.y>=27f?0:p.y>=21f?1:2;row.score=3-row.step;
                if(ActorGrounded(kv.Key))for(int i=0;i<racePads.Count;i++){if(!ShouldBreakRacePad(i))continue;var tile=racePads[i];if(FootOn(tile.GetComponent<Collider>(),p)){HostTouch(kv.Key,i,.5f,kv.Key==net.LocalClientId);break;}}
            }
            UpdateStandings();if(alive<=1||now>=raceEnds){FinishRace(now);return;}
        }else{TickEscape(now);return;}
        if(now>=raceStateAt){raceStateAt=now+.25f;BroadcastRaceState();}
    }
    void TickPartyBot(ulong id,Bot bot,RaceRow row,Peer peer,float now){
        Vector3 pos=bot.motor.transform.position;float dt=Mathf.Min(Time.deltaTime,.05f);if(dt<=0)return;
        Vector3 dir=Vector3.zero;int effect=now<bot.until?bot.effect:0;bool jump=false;
        if(PartyMode==1){
            if(now>=bot.nextThink||Vector3.Distance(pos,bot.goal)<.6f){bot.nextThink=now+UnityEngine.Random.Range(.45f,.85f);float best=float.NegativeInfinity;bot.goal=pos;
                foreach(var tile in racePads){if(!tile.gameObject.activeSelf||pendingBreaks.ContainsKey(tile.index)||Mathf.Abs(tile.Top-pos.y)>1.3f)continue;Vector3 d=tile.transform.position-pos;d.y=0;float distance=d.magnitude;if(distance<.75f||distance>4.1f)continue;float value=UnityEngine.Random.value*2f-distance*.22f;if(value>best){best=value;bot.goal=tile.transform.position;}}
            }
            dir=bot.goal-pos;dir.y=0;jump=dir.magnitude>1.5f;dir=dir.magnitude>.3f?dir.normalized:Vector3.zero;
            if(now>bot.prankAt&&AllowPranks){bot.prankAt=now+UnityEngine.Random.Range(8f,15f);int tool=row.raceTool;if(tool==10)HostUse(id,tool,(long)id,-1);else if(tool==3){for(int i=0;i<racePads.Count;i++)if(racePads[i].gameObject.activeSelf&&Vector3.Distance(pos,racePads[i].transform.position)<3){HostUse(id,tool,-1,i);break;}}else if(tool==1){foreach(var target in ActorIds())if(target!=id&&CanTarget(target,pos,8)){for(int i=0;i<racePads.Count;i++)if(racePads[i].gameObject.activeSelf&&OnPad(ActorPos(target),racePads[i].transform.position)){HostPrank(id,peer,i);break;}break;}}else foreach(var target in ActorIds())if(target!=id&&CanTarget(target,pos,5)){HostUse(id,tool,(long)target,-1);break;}}
        }else{if(now>=bot.nextThink){bot.nextThink=now+.22f;bot.goal=pos+EscapeBotDirection(id,row,pos,now)*2f;}dir=bot.goal-pos;dir.y=0;dir=dir.magnitude>.15f?dir.normalized:Vector3.zero;}
        if(effect==5)dir=Vector3.zero;if(effect==7)dir=-dir;
        if(bot.motor.isGrounded&&bot.vy<0)bot.vy=-2f;if(bot.motor.isGrounded&&jump&&effect!=5)bot.vy=7.8f;
        bot.vy+=(effect==4?-3.2f:-20.6f)*dt;if(effect==4)bot.vy=Mathf.Max(-1.8f,bot.vy);bot.impulse=Vector3.MoveTowards(bot.impulse,Vector3.zero,dt*8);
        float speed=PartyMode==1?4.1f+(id%3)*.18f:row.infected?5.7f:5.8f;if(PartyMode==2)speed*=TagMoveFactor(pos,row.infected,id);if(effect==3)speed*=.4f;if(effect==5)speed=0;
        var flags=bot.motor.Move((dir*speed+bot.impulse+Vector3.up*bot.vy)*dt);if((flags&CollisionFlags.Below)!=0&&bot.vy<0)bot.vy=-2;
        peer.pose.pos=bot.motor.transform.position;peer.pose.grounded=bot.motor.isGrounded;if(dir.sqrMagnitude>.01f)peer.pose.yaw=Quaternion.LookRotation(dir).eulerAngles.y;peer.pose.effect=effect;peer.pose.shield=Shielded(id);peer.pose.flag=false;peer.avatar.RemotePose(peer.pose.pos,peer.pose.yaw,false,dir.magnitude);
    }

    const int EscapeKeyCount=4;
    const int EscapeFullMask=(1<<EscapeKeyCount)-1;
    int previousEscapeTheme=-1,escapeTheme;
    readonly Vector3[] escapeKeys=new Vector3[EscapeKeyCount];
    readonly GameObject[] escapeKeyVisuals=new GameObject[EscapeKeyCount];
    readonly bool[] escapeBlocked=new bool[35];
    GameObject escapeGateLight;
    Vector3 EscapeHunterSpawn=>TagCenter+new Vector3(0,.12f,0);
    Vector3 EscapeExit=>EscapeNode(34);
    Vector3 EscapeWatch(int slot)=>TagCenter+new Vector3((slot-2.5f)*1.6f,9.12f,-25f);
    Vector3 EscapeNode(int i)=>TagCenter+new Vector3((i%7-3)*7f,.12f,(i/7-2)*8f);
    Vector3 EscapeSpawn(int slot)=>EscapeNode(Mathf.Clamp(slot,0,5));
    public string EscapeMapName=>new[]{"糖霜甜點城","星光森林","彩虹糖工廠"}[escapeTheme];
    RaceRow EscapeMe=>net==null?null:standings.Find(r=>(ulong)r.id==net.LocalClientId);
    public int MyEscapeKeys=>EscapeMe==null?0:EscapeMe.step;
    public bool MyEscapeCaught=>EscapeMe!=null&&EscapeMe.finished&&!EscapeMe.escaped;
    public string EscapeObjective=>MyEscapeCaught?"你已被抓到，正在觀戰":MyTagGhost?"阻止逃跑者收集鑰匙與逃脫":MyEscapeKeys==EscapeKeyCount?"大門已解鎖！快前往 EXIT":"收集 4 把金色鑰匙，再前往 EXIT";
    void ClearEscape(){for(int i=0;i<EscapeKeyCount;i++)escapeKeyVisuals[i]=null;escapeGateLight=null;}
    void BuildEscapeArena(int seed){
        ClearEscape();escapeTheme=seed%3;Array.Clear(escapeBlocked,0,escapeBlocked.Length);
        Material ground=escapeTheme==0?SquishWorld.cream:escapeTheme==1?SquishWorld.grass:SquishWorld.sky;
        SquishArt.Round("Escape floor",raceRoot,TagCenter-Vector3.up*.4f,new Vector3(50,.8f,40),.4f,ground,true);
        for(int side=0;side<4;side++){bool x=side<2;float sign=side%2==0?-1:1;SquishArt.Round("Boundary",raceRoot,TagCenter+new Vector3(x?sign*25:0,2.2f,x?0:sign*20),new Vector3(x?.7f:50,4.4f,x?40:.7f),.18f,escapeTheme==1?SquishWorld.leaf:SquishWorld.violet,true);}
        int[][] blocked={new[]{8,10,12,22,24,26},new[]{9,11,15,19,23,25},new[]{8,11,12,15,19,22,25}};
        foreach(int i in blocked[escapeTheme]){escapeBlocked[i]=true;Vector3 pos=EscapeNode(i)-Vector3.up*.12f;
            if(escapeTheme==0){SquishArt.Round("Cookie house",raceRoot,pos+Vector3.up*1.8f,new Vector3(4.6f,3.6f,5f),.24f,SquishWorld.wood,true);SquishArt.Round("Sugar roof",raceRoot,pos+Vector3.up*3.75f,new Vector3(5.1f,.65f,5.5f),.28f,SquishWorld.pink,false);for(int k=0;k<3;k++)SquishArt.Ball("Candy buttons",raceRoot,pos+new Vector3(k*1.3f-1.3f,2,-2.56f),Vector3.one*.55f,SquishWorld.cream);}
            else if(escapeTheme==1){SquishArt.Round("Grove trunk",raceRoot,pos+Vector3.up*1.5f,new Vector3(3.5f,3,3.5f),.35f,SquishWorld.wood,true);SquishArt.Ball("Tree canopy",raceRoot,pos+Vector3.up*3.5f,new Vector3(5.6f,3.5f,5.6f),SquishWorld.leaf);}
            else {SquishArt.Round("Candy machine",raceRoot,pos+Vector3.up*1.8f,new Vector3(4.5f,3.6f,5f),.36f,i%2==0?SquishWorld.violet:SquishWorld.coral,true);SquishArt.Round("Machine light",raceRoot,pos+new Vector3(0,2.8f,-2.54f),new Vector3(3,.6f,.12f),.05f,SquishWorld.glow,false);}
        }
        // Same four locations for everyone, independent per-runner collection state.
        int[][] locations={new[]{7,13,21,30},new[]{7,13,21,32},new[]{7,13,23,31}};
        var goldMat=SquishArt.Mat("Key gold",new Color(1f,.73f,.16f),.65f,null,true);
        for(int i=0;i<EscapeKeyCount;i++){escapeKeys[i]=EscapeNode(locations[escapeTheme][i]);var root=new GameObject("Key "+(i+1));root.transform.SetParent(raceRoot,false);root.transform.localPosition=escapeKeys[i];escapeKeyVisuals[i]=root;
            SquishArt.Ball("Key head",root.transform,new Vector3(0,1.45f,0),new Vector3(.85f,.85f,.34f),goldMat);SquishArt.Round("Key stem",root.transform,new Vector3(0,.85f,0),new Vector3(.22f,.9f,.25f),.06f,goldMat);SquishArt.Round("Key tooth",root.transform,new Vector3(.24f,.52f,0),new Vector3(.45f,.2f,.24f),.04f,goldMat);SquishWorld.WorldWord(root.transform,"KEY "+(i+1),new Vector3(0,2.45f,0),.7f,Color.white);
        }
        Vector3 e=EscapeExit-Vector3.up*.12f;for(int sign=-1;sign<=1;sign+=2)SquishArt.Round("Exit pillar",raceRoot,e+new Vector3(sign*1.85f,2,0),new Vector3(.65f,4,.65f),.22f,SquishWorld.pink,true);
        SquishArt.Round("Exit arch",raceRoot,e+Vector3.up*4,new Vector3(4.35f,.65f,.75f),.25f,SquishWorld.pink,true);
        escapeGateLight=SquishArt.Round("Exit indicator",raceRoot,e+Vector3.up*.04f,new Vector3(3.3f,.08f,3.3f),.035f,SquishWorld.coral,false);
        SquishWorld.WorldWord(raceRoot,"EXIT",e+Vector3.up*4.9f,1.2f,Color.white);
        SquishArt.Round("Spectator deck",raceRoot,TagCenter+new Vector3(0,8.6f,-25),new Vector3(12,.8f,6),.2f,SquishWorld.mint,true);
    }
    void UpdateEscapeVisuals(){if(!Racing||PartyMode!=2)return;var me=EscapeMe;if(me==null)return;
        for(int i=0;i<EscapeKeyCount;i++)if(escapeKeyVisuals[i]!=null){bool show=!me.firstGhost&&!me.finished&&(me.keyMask&(1<<i))==0;if(escapeKeyVisuals[i].activeSelf!=show)escapeKeyVisuals[i].SetActive(show);if(show)escapeKeyVisuals[i].transform.rotation=Quaternion.Euler(0,Time.time*60,0);}
        if(escapeGateLight!=null)escapeGateLight.GetComponent<Renderer>().sharedMaterial=me.keyMask==EscapeFullMask&&!me.firstGhost?SquishWorld.mint:SquishWorld.coral;
    }
    bool EscapeClear(Vector3 from,Vector3 to){Vector3 delta=to-from;float length=delta.magnitude;if(length<.05f)return true;foreach(var hit in Physics.RaycastAll(from+Vector3.up*.7f,delta/length,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider.transform.IsChildOf(raceRoot))return false;return true;}
    int CompareEscape(RaceRow a,RaceRow b){if(a.escaped!=b.escaped)return a.escaped?-1:1;if(a.escaped)return a.finish.CompareTo(b.finish);
        bool winner=false;foreach(var r in raceActors.Values)if(r.escaped){winner=true;break;}
        if(raceFinished&&!winner&&a.firstGhost!=b.firstGhost)return a.firstGhost?-1:1;
        if(a.firstGhost!=b.firstGhost)return a.firstGhost?1:-1;
        if(a.finished!=b.finished)return a.finished?1:-1;int c=b.step.CompareTo(a.step);if(c!=0)return c;c=b.score.CompareTo(a.score);return c!=0?c:a.slot.CompareTo(b.slot);}
    void TickEscape(float now){
        ulong hunter=ulong.MaxValue;foreach(var kv in raceActors)if(kv.Value.firstGhost){hunter=kv.Key;break;}
        if(hunter==ulong.MaxValue){ChooseFirstGhost();foreach(var kv in raceActors)if(kv.Value.firstGhost){hunter=kv.Key;break;}}
        foreach(var kv in raceActors){var row=kv.Value;if(row.finished)continue;var pos=ActorPos(kv.Key);if(pos.y<8f||Mathf.Abs(pos.x-TagCenter.x)>25f||Mathf.Abs(pos.z-TagCenter.z)>20f)PartyTeleport(kv.Key,row.firstGhost?EscapeHunterSpawn:EscapeSpawn(row.slot));}
        int active=0;Vector3 h=hunter==ulong.MaxValue?Vector3.one*999:ActorPos(hunter);
        // Resolve contact before collecting or finishing: caught players cannot win.
        foreach(var kv in raceActors){var r=kv.Value;if(r.firstGhost||r.finished)continue;Vector3 pos=ActorPos(kv.Key);
            if(hunter!=ulong.MaxValue&&now>=raceActors[hunter].roleSince&&Vector3.Distance(h,pos)<1.35f&&EscapeClear(h,pos)){r.finished=true;r.finish=now-raceStarts;raceActors[hunter].catches++;PartyTeleport(kv.Key,EscapeWatch(r.slot));Notice(kv.Key,"被獵捕者抓到了！本場淘汰，請觀戰。");continue;}
            active++;
            for(int i=0;i<EscapeKeyCount;i++)if((r.keyMask&(1<<i))==0&&Vector3.Distance(pos,escapeKeys[i])<1.55f&&EscapeClear(pos,escapeKeys[i])){r.keyMask|=1<<i;r.step++;Notice(kv.Key,r.step==EscapeKeyCount?"鑰匙集齊！快去 EXIT 大門！":"獲得鑰匙 "+r.step+" / "+EscapeKeyCount);}
            r.score=r.step+(r.step==EscapeKeyCount?1f/(1f+Vector3.Distance(pos,EscapeExit)):0f);
        }
        // Same host tick ties are resolved by distance to the exit, then assigned slot.
        RaceRow winnerRow=null;float best=float.MaxValue;
        foreach(var kv in raceActors){var r=kv.Value;if(r.firstGhost||r.finished||r.keyMask!=EscapeFullMask)continue;Vector3 pos=ActorPos(kv.Key);float d=Vector3.Distance(pos,EscapeExit);if(d<1.55f&&EscapeClear(pos,EscapeExit)&&(d<best||(Mathf.Approximately(d,best)&&winnerRow!=null&&r.slot<winnerRow.slot))){best=d;winnerRow=r;}}
        if(winnerRow!=null){winnerRow.escaped=true;winnerRow.finished=true;winnerRow.finish=now-raceStarts;FinishRace(now);return;}
        UpdateStandings();if(active==0||now>=raceEnds){FinishRace(now);return;}
        if(now>=raceStateAt){raceStateAt=now+.2f;BroadcastRaceState();}
    }
    bool EscapeNavClear(Vector3 from,Vector3 to){Vector3 delta=to-from;delta.y=0;float length=delta.magnitude;if(length<.05f)return true;foreach(var hit in Physics.SphereCastAll(from+Vector3.up*.8f,.42f,delta/length,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider.transform.IsChildOf(raceRoot))return false;return true;}
    Vector3 EscapePathDirection(Vector3 pos,Vector3 target){
        Vector3 delta=target-pos;delta.y=0;if(delta.magnitude<.25f)return Vector3.zero;if(EscapeNavClear(pos,target))return delta.normalized;
        // Reverse Dijkstra over open waypoints. Choose a visible waypoint that decreases route cost;
        // do not turn back towards the closest node every frame while crossing an edge.
        float[] cost=new float[35];bool[] visited=new bool[35];for(int i=0;i<35;i++)cost[i]=float.PositiveInfinity;
        for(int i=0;i<35;i++)if(!escapeBlocked[i]&&EscapeNavClear(EscapeNode(i),target))cost[i]=Vector3.Distance(EscapeNode(i),target);
        for(int pass=0;pass<35;pass++){int n=-1;float min=float.PositiveInfinity;for(int i=0;i<35;i++)if(!visited[i]&&cost[i]<min){min=cost[i];n=i;}if(n<0)break;visited[n]=true;int x=n%7,z=n/7;int[] adjacent={x>0?n-1:-1,x<6?n+1:-1,z>0?n-7:-1,z<4?n+7:-1};foreach(int k in adjacent)if(k>=0&&!escapeBlocked[k])cost[k]=Mathf.Min(cost[k],min+Vector3.Distance(EscapeNode(k),EscapeNode(n)));}
        int best=-1;float total=float.PositiveInfinity;for(int i=0;i<35;i++)if(!escapeBlocked[i]&&!float.IsInfinity(cost[i])){float d=Vector3.Distance(pos,EscapeNode(i));if(d<.6f||d>19f||d+cost[i]>=total||!EscapeNavClear(pos,EscapeNode(i)))continue;best=i;total=d+cost[i];}
        if(best<0)return delta.normalized;delta=EscapeNode(best)-pos;delta.y=0;return delta.normalized;
    }
    Vector3 EscapeBotDirection(ulong id,RaceRow row,Vector3 pos,float now){
        Vector3 target=EscapeExit;float best=float.MaxValue;Vector3 hunter=Vector3.one*999;
        foreach(var kv in raceActors){if(kv.Value.firstGhost)hunter=ActorPos(kv.Key);if(row.firstGhost&&!kv.Value.firstGhost&&!kv.Value.finished){float d=Vector3.Distance(pos,ActorPos(kv.Key));if(d<best){best=d;target=ActorPos(kv.Key);}}}
        if(!row.firstGhost&&row.keyMask!=EscapeFullMask){for(int i=0;i<EscapeKeyCount;i++)if((row.keyMask&(1<<i))==0){float d=Vector3.Distance(pos,escapeKeys[i])+Mathf.Max(0,9-Vector3.Distance(hunter,escapeKeys[i]))*1.8f;if(d<best){best=d;target=escapeKeys[i];}}}
        if(!row.firstGhost&&Vector3.Distance(pos,hunter)<3.5f){float safety=float.MinValue;for(int i=0;i<35;i++)if(!escapeBlocked[i]){Vector3 n=EscapeNode(i);float d=Vector3.Distance(pos,n);if(d<2f||d>12f||!EscapeClear(pos,n))continue;float score=Vector3.Distance(n,hunter)-d*.25f;if(score>safety){safety=score;target=n;}}}
        return EscapePathDirection(pos,target);
    }
}
