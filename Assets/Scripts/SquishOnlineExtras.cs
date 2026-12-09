using Unity.Netcode;
using System.Collections.Generic;
using UnityEngine;

public partial class SquishOnline {
    class Kit {public int[] stock=new int[11];public float[] until=new float[11];public float shield;}
    class Bot {public CharacterController motor;public int coins=330, stock=2, phase, nextPad, checkpoint;public float nextThink,chopUntil,vy,until,prankAt,shopAt,routeDeadline;public int effect;public Vector3 impulse;public Vector3 goal;public SquishTree tree;}
    class Trap {public int id;public ulong owner;public Vector3 pos;public float until;}
    readonly Dictionary<ulong,Kit> kits=new Dictionary<ulong,Kit>();
    readonly Dictionary<ulong,Bot> bots=new Dictionary<ulong,Bot>();
    readonly Dictionary<int,Trap> traps=new Dictionary<int,Trap>();
    readonly Dictionary<int,GameObject> trapVisuals=new Dictionary<int,GameObject>();
    readonly int[] localStock=new int[11];readonly float[] localCd=new float[11];
    int trapSerial;float botPoseAt,localShieldUntil,buyUntil; bool buyPending;
    public int Equipped{get;private set;}
    public bool LocalShield{get{return Time.realtimeSinceStartup<localShieldUntil;}}
    public Vector3 BaseKiosk{get{return new Vector3(-7.5f,0,-2.7f);}}
    public static Vector3 KioskPosition(SquishStation s){return s.transform.position+new Vector3(3.9f,0,2.15f);}
    public bool NearPrankShop{get{return game!=null&&game.Player!=null&&NearKiosk(game.Player.transform.position);}}
    public int Stock(int i){return Racing?(i==RaceTool?999:0):i<2?999:localStock[i];}
    public float Cooldown(int i){return i==1?PrankCooldown:Mathf.Max(0,localCd[i]-Time.realtimeSinceStartup);}
    public void Equip(int i){if(Racing&&RaceTool>0)i=RaceTool;Equipped=Mathf.Clamp(i,0,10);game.Player.SetHeld(Equipped);}
    Kit GetKit(ulong id){if(!kits.TryGetValue(id,out var k)){k=new Kit();kits[id]=k;}return k;}
    void ResetExtras(){System.Array.Clear(localStock,0,11);System.Array.Clear(localCd,0,11);localShieldUntil=0;buyPending=false;Equip(0);}
    void ClearExtras(){foreach(var o in trapVisuals.Values)if(o!=null)Destroy(o);trapVisuals.Clear();traps.Clear();bots.Clear();kits.Clear();ResetExtras();if(game!=null&&game.Player!=null){game.Player.ApplyPrank(0,Vector3.zero,0);game.Player.SetHeld(-1);}}
    bool NearKiosk(Vector3 pos){if(Vector3.Distance(pos,BaseKiosk)<2.6f)return true;foreach(var s in game.Stations)if(s!=null&&Vector3.Distance(pos,KioskPosition(s))<2.6f)return true;return false;}
    bool InSafeArea(Vector3 pos){if(Racing)return RaceSafe(pos);if(Vector3.Distance(pos,game.Player.Spawn)<4f||Vector3.Distance(pos,SquishWorld.ShopEntrance)<4f)return true;foreach(var s in game.Stations)if(s!=null&&s.Contains(pos))return true;return NearKiosk(pos);}
    Vector3 ActorPos(ulong id){return id==net.LocalClientId?game.Player.transform.position:peers.TryGetValue(id,out var p)&&p.pose!=null?p.pose.pos:new Vector3(999,999,999);}
    bool Shielded(ulong id){return kits.TryGetValue(id,out var k)&&k.shield>Time.realtimeSinceStartup;}
    public void BuyTool(int i){if(!Active||!NearPrankShop||buyPending||i<2||i>10)return;if(game.Data.coins<SquishPrankArt.Prices[i]){game.SetMessage("金幣不足。",2);return;}if(IsHost)HostBuy(net.LocalClientId,i);else{buyPending=true;buyUntil=Time.realtimeSinceStartup+5;Send(NetworkManager.ServerClientId,new Packet{op="buyTool",kind=i});}}
    void HostBuy(ulong id,int i){if(i<2||i>10||!NearKiosk(ActorPos(id))||(id==net.LocalClientId&&game.Data.coins<SquishPrankArt.Prices[i])){if(id!=net.LocalClientId)Send(id,new Packet{op="toolRejected"});return;}var k=GetKit(id);if(k.stock[i]>=99){if(id!=net.LocalClientId)Send(id,new Packet{op="toolRejected"});return;}k.stock[i]++;if(id==net.LocalClientId)CompleteBuy(i);else Send(id,new Packet{op="toolBought",kind=i});}
    void CompleteBuy(int i){buyPending=false;if(i<2||i>10)return;game.Data.coins=Mathf.Max(0,game.Data.coins-SquishPrankArt.Prices[i]);game.Data.Save();localStock[i]++;SquishSfx.PlayBuy();game.SetMessage("買到了「"+SquishPrankArt.Names[i]+"」！",2);}
    void SetCooldown(int i,float seconds){if(i<2||i>10)return;localCd[i]=Time.realtimeSinceStartup+seconds;if(!Racing)localStock[i]=Mathf.Max(0,localStock[i]-1);}
    SquishPad CursorPad(Camera cam){
        if(cam==null)return null;
        float nearest=101f;SquishPad result=null;
        foreach(var hit in Physics.RaycastAll(cam.ScreenPointToRay(Input.mousePosition),100f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            if(hit.collider.GetComponentInParent<SquishPlayer>()!=null||hit.distance>=nearest)continue;
            nearest=hit.distance;result=hit.collider.GetComponentInParent<SquishPad>();
        }
        return result!=null&&result.RaceTile==Racing?result:null;
    }
    public void UseAtCursor(){if(!Active||RaceFrozen||PartyMode>=2||SquishGUI.PointerOverHud(game))return;if(Equipped==1){PrankAtCursor();return;}if(Equipped<2||!AllowPranks)return;if(Stock(Equipped)<=0||Cooldown(Equipped)>0){game.SetMessage("道具不足或冷卻中。",2);return;}
        ulong target=ulong.MaxValue;int padIndex=-1;var cam=Camera.main;if(cam==null)return;
        if(Equipped!=10){float best=75f*Mathf.Max(1,Screen.height/900f);foreach(var kv in peers){if(kv.Value.avatar==null)continue;Vector3 sp=cam.WorldToScreenPoint(kv.Value.avatar.transform.position+Vector3.up*1.25f);if(sp.z<=0)continue;float dist=Vector2.Distance(Input.mousePosition,sp);if(dist<best){best=dist;target=kv.Key;}}
            var pad=CursorPad(cam);if(pad!=null)padIndex=pad.index;
        }else target=net.LocalClientId;
        if(IsHost)HostUse(net.LocalClientId,Equipped,(long)target,padIndex);else Send(NetworkManager.ServerClientId,new Packet{op="tool",kind=Equipped,id=(long)target,index=padIndex});
    }
    void HostUse(ulong actor,int kind,long rawTarget,int padIndex){
        if(!RaceToolAllowed(actor,kind)||RaceActorLocked(actor)||!AllowPranks||kind<2||kind>10)return;float now=Time.realtimeSinceStartup;var kit=GetKit(actor);bool bot=bots.ContainsKey(actor);
        if(kit.until[kind]>now||(!Racing&&!bot&&kit.stock[kind]<=0)){Notice(actor,"道具不足或冷卻中。");return;}
        Vector3 a=ActorPos(actor);ulong target=unchecked((ulong)rawTarget);Vector3 b=ActorPos(target);bool ok=false;
        if(kind==10){kit.shield=now+10;Deliver(actor,10,Vector3.zero,10);ok=true;}
        else if(InSafeArea(a)){Notice(actor,"安全區不能惡作劇。");return;}
        else if(kind==3){if(padIndex>=0&&padIndex<ActionPads.Count&&(Racing||(padIndex+1)%10!=0)&&ActionPads[padIndex].gameObject.activeSelf&&!missing.ContainsKey(padIndex)){Vector3 p=ActionPads[padIndex].transform.position;if(!InSafeArea(p)&&Vector3.Distance(a,p)<8){int id=++trapSerial;traps[id]=new Trap{id=id,owner=actor,pos=p,until=now+18};ShowTrap(id,p);Broadcast(new Packet{op="trap",index=id,pos=p});ok=true;}}}
        else if(kind==9){Vector3 center=(target!=ulong.MaxValue&&Vector3.Distance(a,b)<8)?b:a;foreach(var id in ActorIds()){if(id==actor||!CanTarget(id,center,3.4f))continue;Vector3 dir=ActorPos(id)-center;dir.y=0;if(dir.sqrMagnitude<.01f)dir=Vector3.forward;Deliver(id,9,dir.normalized*10f,1.5f);ok=true;}}
        else if(target!=actor&&CanTarget(target,a,8f)){
            Vector3 dir=b-a;dir.y=0;if(dir.sqrMagnitude<.01f)dir=Vector3.forward;
            if(kind==8){Deliver(actor,8,b,0);Deliver(target,8,a,0);}
            else Deliver(target,kind,kind==2?dir.normalized*12f:Vector3.zero,kind==2?1.5f:kind==4?3.5f:kind==5?2f:kind==6?8f:3f);
            ok=true;
        }
        if(!ok){Notice(actor,"請瞄準 8 公尺內、非安全區的目標或平台。");return;}
        if(kind!=10)RecordPrank(actor);kit.until[kind]=now+SquishPrankArt.Cooldowns[kind];if(!bot){if(!Racing)kit.stock[kind]--;if(actor==net.LocalClientId)SetCooldown(kind,SquishPrankArt.Cooldowns[kind]);else Send(actor,new Packet{op="toolCd",kind=kind,remaining=SquishPrankArt.Cooldowns[kind]});}Notice(actor,"使用了 "+SquishPrankArt.Names[kind]+"！");
    }
    List<ulong> ActorIds(){var ids=new List<ulong>(peers.Keys);ids.Add(net.LocalClientId);return ids;}
    bool CanTarget(ulong id,Vector3 from,float range){return (id==net.LocalClientId||peers.ContainsKey(id))&&!RaceActorFinished(id)&&!Shielded(id)&&!InSafeArea(ActorPos(id))&&Vector3.Distance(from,ActorPos(id))<=range;}
    void Deliver(ulong id,int kind,Vector3 pos,float seconds){if(bots.TryGetValue(id,out var bot)){if(kind==8){bot.motor.enabled=false;bot.motor.transform.position=pos;bot.motor.enabled=true;bot.vy=0;peers[id].pose.pos=pos;return;}if(kind==10)return;if(kind==0){bot.effect=0;bot.until=0;bot.impulse=Vector3.zero;return;}bot.effect=kind;bot.until=Time.realtimeSinceStartup+seconds;if(kind==2||kind==3||kind==9){bot.impulse=pos;bot.vy=kind==3?1.5f:4.4f;}if(kind==4)bot.vy=7.4f;return;}if(id==net.LocalClientId)ApplyLocalEffect(kind,pos,seconds);else Send(id,new Packet{op="effect",kind=kind,pos=pos,remaining=seconds});}
    void ApplyLocalEffect(int kind,Vector3 pos,float sec){game.Player.ApplyPrank(kind,pos,sec);if(kind==10)localShieldUntil=Time.realtimeSinceStartup+sec;if(kind==0)localShieldUntil=0;else game.SetMessage("受到道具效果："+SquishPrankArt.Names[Mathf.Clamp(kind,0,10)],2);}
    void ShowTrap(int id,Vector3 pos){if(trapVisuals.ContainsKey(id))return;var o=new GameObject("Banana trap");o.transform.position=pos+Vector3.up*.13f;SquishPrankArt.Make(3,o.transform);o.transform.localScale=Vector3.one*1.8f;trapVisuals[id]=o;}
    void RemoveTrapVisual(int id){if(trapVisuals.TryGetValue(id,out var o)){Destroy(o);trapVisuals.Remove(id);}}
    void ClearPrankEffects(){foreach(var id in ActorIds()){GetKit(id).shield=0;Deliver(id,0,Vector3.zero,0);}foreach(var i in new List<int>(traps.Keys)){RemoveTrapVisual(i);Broadcast(new Packet{op="trapGone",index=i});}traps.Clear();foreach(var i in new List<int>(missing.Keys)){SetActivePadHidden(i,false);Broadcast(new Packet{op="hide",index=i,flag=false});}missing.Clear();}
    void MakeBotSpace(){if(peers.Count<5)return;foreach(var id in new List<ulong>(bots.Keys)){RemoveRaceActor(id);RemovePeer(id);Broadcast(new Packet{op="left",id=(long)id});break;}}
    void FillBots(){if(!IsHost||!Active||(Racing&&PartyMode!=0))return;string[] names={"布丁","麻糬","小桃","奶糖","小雲"};for(int i=0;i<5&&peers.Count<5;i++){
        ulong id=1000000UL+(ulong)i;if(peers.ContainsKey(id))continue;
        Vector3 p=game.Player.Spawn+new Vector3((i-2)*1.4f,0,2f);var packet=new Packet{op="pose",id=(long)id,name=names[i],bot=true,outfit=i%3,pos=p,tool=0};Pose(id,packet);
        var c=peers[id].avatar.gameObject.AddComponent<CharacterController>();c.height=1.87f;c.radius=.32f;c.center=new Vector3(0,.935f,0);c.stepOffset=.25f;
        bots[id]=new Bot{motor=c,goal=p,nextThink=Time.realtimeSinceStartup+i*.4f};if(Racing)AddRaceActor(id);Broadcast(packet);
    }}
    void TickExtras(float now){if(buyPending&&now>buyUntil)buyPending=false;if(!IsHost)return;
        foreach(var id in new List<ulong>(bots.Keys)){if(Racing)TickRaceBot(id,bots[id],now);else TickBot(id,bots[id],now);}
        foreach(var id in new List<int>(traps.Keys)){var t=traps[id];bool remove=now>=t.until;foreach(var a in ActorIds()){if(remove||a==t.owner||!CanTarget(a,t.pos,1.1f))continue;Deliver(a,3,(ActorPos(a)-t.pos+Vector3.forward*.2f).normalized*7f,2);remove=true;break;}if(remove){traps.Remove(id);RemoveTrapVisual(id);Broadcast(new Packet{op="trapGone",index=id});}}
        if(now>=botPoseAt){botPoseAt=now+.18f;foreach(var id in bots.Keys)Broadcast(peers[id].pose);}
    }
    void TickBot(ulong id,Bot bot,float now){
        if(!peers.TryGetValue(id,out var peer)||bot.motor==null)return;var tr=bot.motor.transform;Vector3 pos=tr.position;float dt=Mathf.Min(Time.deltaTime,.05f);if(dt<=0)return;
        if(pos.y< -8){Vector3 spawn=game.Player.Spawn;foreach(var station in game.Stations)if(station.Floor==bot.checkpoint)spawn=station.Spawn;bot.motor.enabled=false;tr.position=spawn;bot.motor.enabled=true;bot.vy=0;bot.phase=0;bot.nextPad=bot.checkpoint;bot.nextThink=now;bot.effect=0;bot.impulse=Vector3.zero;pos=spawn;}
        foreach(var st in game.Stations)if(st.Contains(pos))bot.checkpoint=Mathf.Max(bot.checkpoint,st.Floor);
        if(now>=bot.nextThink){bot.nextThink=now+1.1f;int personality=(int)(id-1000000UL);if(bot.phase==0){if(bot.coins>=150){bot.phase=1;bot.goal=SquishWorld.ShopEntrance;}else{bot.tree=null;float best=999;foreach(var t in SquishTree.All()){if(t==null||t.Hits>=3||Mathf.Abs(t.transform.position.y-pos.y)>1.4f)continue;float d=Vector3.Distance(pos,t.transform.position);if(d<best){best=d;bot.tree=t;}}if(bot.tree!=null){Vector3 away=pos-bot.tree.transform.position;away.y=0;bot.goal=bot.tree.transform.position+(away.sqrMagnitude>.01f?away.normalized:Vector3.forward)*1.7f;}else bot.phase=1;}}
            if(bot.phase==1){Vector3 shop=SquishWorld.ShopEntrance;foreach(var st in game.Stations)if(st.Floor==bot.checkpoint)shop=st.Entrance;bot.goal=shop;if(Vector3.Distance(pos,shop)<2.8f){if(bot.coins>=65&&bot.stock<5){bot.coins-=65;bot.stock++;}bot.phase=2;bot.routeDeadline=now+25;bot.nextPad=Mathf.Clamp(bot.checkpoint,0,game.Pads.Count-1);}}
            if(bot.phase==2&&now>bot.routeDeadline){bot.phase=0;bot.goal=pos;bot.nextThink=now+1;}
            if(bot.phase==2&&bot.nextPad>=game.Pads.Count){if(AllowBuild&&bot.stock>0&&game.Pads.Count<SquishyGame.MaxFloors){var last=game.Pads[game.Pads.Count-1];Vector3 dest=last.transform.position+new Vector3((personality%3-1)*.9f,1.25f,2.5f);if(game.AcceptGuestPad(personality%4,dest,0)){bot.stock--;BroadcastWorld();}}if(bot.nextPad>=game.Pads.Count){bot.phase=0;bot.nextThink=now+2;}}
            if(AllowPranks&&now>bot.prankAt&&personality%2==0&&!InSafeArea(pos)){bot.prankAt=now+UnityEngine.Random.Range(18f,30f);foreach(var target in ActorIds()){if(target==id||!CanTarget(target,pos,6))continue;int tool=personality==2?2:4;peer.pose.tool=tool;HostUse(id,tool,(long)target,-1);break;}}
        }
        if(bot.phase==0&&bot.tree!=null&&Vector3.Distance(pos,bot.tree.transform.position)<2.85f&&now>bot.chopUntil){peer.pose.tool=0;HostTree(id,peer,bot.tree.transform.position);if(bot.tree.Hits>=3){bot.tree=null;bot.nextThink=now;}}
        if(bot.phase==2&&bot.nextPad<game.Pads.Count){var pad=game.Pads[bot.nextPad];bot.goal=pad.transform.position;if(!pad.gameObject.activeSelf){bot.nextThink=now;bot.goal=pos;}else if(Mathf.Abs(pos.y-pad.Top)<.55f&&Vector2.Distance(new Vector2(pos.x,pos.z),new Vector2(bot.goal.x,bot.goal.z))<.75f){HostTouch(id,pad.index,.5f);bot.nextPad++;bot.routeDeadline=now+25;bot.nextThink=now;}}
        Vector3 move=bot.goal-pos;float dy=move.y;move.y=0;float distance=move.magnitude;Vector3 dir=distance>.25f?move.normalized:Vector3.zero;
        int effect=now<bot.until?bot.effect:0;if(effect==7)dir=-dir;if(effect==5)dir=Vector3.zero;float speed=effect==3?1.3f:3.8f;
        if(bot.motor.isGrounded&&bot.vy<0)bot.vy=-2;if(bot.phase==2&&bot.motor.isGrounded&&distance<4.3f&&dy>.3f&&dy<3.5f&&effect!=5)bot.vy=8.3f;
        bot.vy+=(effect==4?-3.2f:-20.6f)*dt;if(effect==4)bot.vy=Mathf.Max(-1.8f,bot.vy);bot.impulse=Vector3.MoveTowards(bot.impulse,Vector3.zero,dt*8);
        CollisionFlags flags=bot.motor.Move((dir*speed+bot.impulse+Vector3.up*bot.vy)*dt);if((flags&CollisionFlags.Below)!=0&&bot.vy<0)bot.vy=-2;
        peer.pose.pos=tr.position;if(dir.sqrMagnitude>.01f)peer.pose.yaw=Quaternion.LookRotation(dir).eulerAngles.y;peer.pose.flag=now<bot.chopUntil;peer.pose.effect=effect;peer.pose.shield=Shielded(id);peer.avatar.RemotePose(tr.position,peer.pose.yaw,peer.pose.flag,dir.magnitude);if(peer.pose.flag)peer.pose.tool=0;
    }
    public void DrawNames(System.Action<Vector3,string,bool,string> draw){if(!Active||IsHideSeek)return;foreach(var p in peers.Values){if((Racing&&PartyMode!=2)||p.avatar==null||p.pose==null)continue;if(Racing&&PartyMode==2&&!EscapeClear(game.Player.transform.position,p.avatar.transform.position))continue;draw(p.avatar.transform.position+Vector3.up*2.75f,p.pose.name+(p.bot?" [AI]":""),p.bot,PartyMode==2?PartyRole((ulong)p.pose.id):RankLabel((ulong)p.pose.id)+SquishPrankArt.Names[Mathf.Clamp(p.pose.tool,0,10)]);}draw(game.Player.transform.position+Vector3.up*2.75f,Nickname,false,PartyMode==2?PartyRole(net.LocalClientId):RankLabel(net.LocalClientId)+SquishPrankArt.Names[Equipped]);}
}
