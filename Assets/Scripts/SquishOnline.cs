using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

// V2.0 private-room prototype: Relay transports NGO custom messages. Only the host mutates the shared tower.
// Local movement and guest economy are client-side in this friends-only prototype, not anti-cheat hardened.
public partial class SquishOnline : MonoBehaviour
{
    [Serializable] class BreakState {public int index;public float remaining;}
    [Serializable] class TreeState {public Vector3 pos;public int hits;public float remaining;}
    [Serializable] class Packet {
        public string op, name, text;
        public long id;
        public int kind, index, outfit, hits, reward;
        public float yaw, remaining;
        public bool flag, prank, build, bot, shield, grounded;
        public int tool, effect;
        public Vector3 pos;
        public List<SquishPlacedData> pads;
        public List<SquishWallData> walls;
        public List<int> hidden;
        public List<TreeState> trees;
        public List<RaceRow> racers;
        public List<BreakState> breaking;
        public int seed;
    }
    class Peer {public Packet pose;public SquishPlayer avatar;public TextMesh label;public float nextBuild,nextPrank,nextTree; public bool bot;}
    readonly Dictionary<ulong,Peer> peers=new Dictionary<ulong,Peer>();
    readonly Dictionary<int,float> missing=new Dictionary<int,float>();
    readonly Dictionary<int,float> pendingBreaks=new Dictionary<int,float>();
    SquishyGame game;
    NetworkManager net;
    bool ready, roomEntered, disconnected, helloSent, pendingBuild;
    float deadline, nextPose, pendingUntil, hostPrankAt;
    int pendingKind, requestSerial, pendingSerial;
    float clientPrankAt;
    public float PrankCooldown {get{return Mathf.Max(0,(IsHost?hostPrankAt:clientPrankAt)-Time.realtimeSinceStartup);}}
    public bool Busy {get;private set;}
    public bool Active {get{return roomEntered&&ready&&net!=null&&net.IsListening;}}
    public bool IsHost {get{return net!=null&&net.IsHost;}}
    public bool AllowPranks {get;private set;}
    public bool AllowBuild {get;private set;}
    public string Code {get;private set;}="";
    public string Status {get;private set;}="跨網路房間 · 需先連結 Unity Cloud";
    public string Nickname {get;private set;}="玩家";
    public int Count {get{return Active?peers.Count+1:0;}}
    public int HumanCount {get{int n=Active?1:0;foreach(var v in peers.Values)if(!v.bot)n++;return n;}}
    const string Channel="squish.v210.packet";
    public void Setup(SquishyGame g){game=g;ResetStatus();}
    public bool CloudLinked {get{return !string.IsNullOrWhiteSpace(Application.cloudProjectId);}}
    public void ResetStatus(){if(!Busy)Status=CloudLinked?"Unity Cloud 已有專案 ID · 可嘗試連線":"尚未連結 Unity Cloud · 請使用原本的雲端專案";}
    public async void Connect(bool host,string code,string nickname,bool pranks,bool build)
    {
        if(Busy||Active)return;
        if(!CloudLinked){
#if UNITY_EDITOR
            Status="此版本尚未連結 Cloud。停止 Play，選擇原本的雲端專案後再試。";
#else
            Status="此 EXE 打包時未連結 Cloud。請向製作者取得重新打包的版本。";
#endif
            Debug.LogWarning("Relay: missing Application.cloudProjectId. Link the Unity project before connecting or building.");
            return;
        }
        Busy=true;Status="正在登入 Unity Cloud…";Nickname=CleanName(nickname);Code="";
        AllowPranks=pranks;AllowBuild=build;
        try {
            if(UnityServices.State!=ServicesInitializationState.Initialized)await UnityServices.InitializeAsync();
            if(!AuthenticationService.Instance.IsSignedIn)await AuthenticationService.Instance.SignInAnonymouslyAsync();
            if(this==null)return;
            Status=host?"正在建立 Relay 房間…":"正在尋找房號…";
            var obj=new GameObject("Squishy Online - Unity Relay");
            var transport=obj.AddComponent<UnityTransport>();
            net=obj.AddComponent<NetworkManager>();
            net.NetworkConfig=new NetworkConfig{NetworkTransport=transport,EnableSceneManagement=false,ConnectionApproval=false,TickRate=30,PlayerPrefab=null};
            net.OnClientDisconnectCallback+=OnDisconnect;
            if(host){
                var allocation=await RelayService.Instance.CreateAllocationAsync(5);
                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation,"dtls"));
                string actual=await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                if(!net.StartHost())throw new Exception("StartHost 回傳失敗");
                Register();Code=actual;game.EnterRoom(true);roomEntered=true;ready=true;Busy=false;ResetExtras();FillBots();Status="房間已開啟";
            }else{
                code=(code??"").Trim().ToUpperInvariant();
                if(code.Length<4||code.Length>12)throw new Exception("請輸入完整 Relay 房號");
                var allocation=await RelayService.Instance.JoinAllocationAsync(code);
                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation,"dtls"));
                if(!net.StartClient())throw new Exception("StartClient 回傳失敗");
                Register();Code=code;deadline=Time.realtimeSinceStartup+30f;Status="已找到房間，等待同步…";
            }
        }catch(Exception ex){if(this!=null){Debug.LogWarning("Relay: "+ex);StopRoom();Status="連線失敗："+ex.GetBaseException().Message;}}
    }
    void Register(){net.CustomMessagingManager.RegisterNamedMessageHandler(Channel,Receive);}
    static string CleanName(string n){n=(n??"").Trim();if(n.Length==0)n="玩家";if(n.Length>16)n=n.Substring(0,16);return n.Replace("<","").Replace(">","").Replace("\n"," ").Replace("\r"," ");}
    void Send(ulong to,Packet p,bool pose=false){
        if(net==null||!net.IsListening)return;
        string json=JsonUtility.ToJson(p);if(json.Length>24000)return;
        using(var w=new FastBufferWriter(json.Length*2+16,Allocator.Temp)){
            w.WriteValueSafe(json);
            net.CustomMessagingManager.SendNamedMessage(Channel,to,w,pose?NetworkDelivery.UnreliableSequenced:NetworkDelivery.ReliableFragmentedSequenced);
        }
    }
    void Broadcast(Packet p,bool pose=false,ulong except=ulong.MaxValue){
        if(!IsHost)return;
        foreach(ulong id in net.ConnectedClientsIds)if(id!=NetworkManager.ServerClientId&&id!=except)Send(id,p,pose);
    }
    Packet LocalPose(){return new Packet{op="pose",id=(long)net.LocalClientId,name=Nickname,pos=game.Player.transform.position,yaw=game.Player.FacingYaw,outfit=game.Data.outfit,flag=game.Player.Chopping,grounded=game.Player.GroundedNow,tool=Equipped,shield=LocalShield,effect=game.Player.VisualEffect};}
    Packet World(bool initial){
        var p=new Packet{op="world",pads=game.Data.pads,walls=game.Data.walls,prank=AllowPranks,build=AllowBuild,hidden=Racing?new List<int>():new List<int>(missing.Keys),flag=initial};
        if(initial){p.trees=new List<TreeState>();foreach(var t in SquishTree.All())if(t!=null&&t.Hits>0)p.trees.Add(new TreeState{pos=t.transform.position,hits=t.Hits,remaining=t.Remaining});}
        return p;
    }
    public void BroadcastWorld(){if(Active&&IsHost)Broadcast(World(false));}
    void OnDisconnect(ulong id){
        if(net==null)return;
        if(IsHost&&id!=net.LocalClientId){completedModes.Remove(id);RemoveRaceActor(id);RemovePeer(id);Broadcast(new Packet{op="left",id=(long)id});FillBots();}
        else disconnected=true;
    }
    void RemovePeer(ulong id){if(peers.TryGetValue(id,out var peer)){if(peer.avatar!=null){peer.avatar.gameObject.SetActive(false);Destroy(peer.avatar.gameObject);}peers.Remove(id);bots.Remove(id);kits.Remove(id);}}
    void StopRoom(){
        EndRaceLocal();previousRaceSlots.Clear();completedModes.Clear();
        Busy=false;ready=false;helloSent=false;pendingBuild=false;disconnected=false;missing.Clear();pendingBreaks.Clear();ClearExtras();hostPrankAt=0;clientPrankAt=0;
        foreach(var peer in peers.Values)if(peer.avatar!=null)Destroy(peer.avatar.gameObject);peers.Clear();
        if(net!=null){var n=net;net=null;n.OnClientDisconnectCallback-=OnDisconnect;if(n.IsListening)n.Shutdown();Destroy(n.gameObject);}
        if(roomEntered){roomEntered=false;game.ExitRoom();}
        Code="";
    }
    public void Leave(){StopRoom();Status="已離開房間";}
    void OnDestroy(){ClearHideRecon();if(net!=null){net.OnClientDisconnectCallback-=OnDisconnect;if(net.IsListening)net.Shutdown();}}
    void Update(){
        if(disconnected){StopRoom();Status="連線已中斷或房主已離開";return;}
        if(net==null)return;
        float now=Time.realtimeSinceStartup;
        if(Busy&&!IsHost&&net.IsListening){
            if(net.IsConnectedClient&&!helloSent){helloSent=true;Send(NetworkManager.ServerClientId,new Packet{op="hello",name=Nickname,pos=game.Player.Spawn,outfit=game.Data.outfit});}
            if(now>deadline){StopRoom();Status="連線逾時，請確認房主仍在線";return;}
        }
        if(!Active)return;
        TickRace(now);
        TickExtras(now);
        if(pendingBuild&&now>pendingUntil){pendingBuild=false;game.SetMessage("建造回應逾時，請重新確認庫存與平台。",3);}
        if(now>=nextPose){nextPose=now+.1f;var p=LocalPose();if(IsHost)Broadcast(p,true);else Send(NetworkManager.ServerClientId,p,true);}
        foreach(var peer in peers.Values)if(peer.avatar!=null&&peer.pose!=null){if(!(IsHost&&peer.bot))peer.avatar.RemotePose(peer.pose.pos,peer.pose.yaw,peer.pose.flag);peer.avatar.SetHeld(peer.pose.tool);peer.avatar.SetRemoteEffect(peer.pose.effect,peer.pose.shield);peer.avatar.SetRaceGhost(Racing&&PartyMode<2);}
        SyncHideVisuals();TickHideRecon(now);UpdateTagZones();UpdateEscapeVisuals();
        if(IsHost){
            if(Racing)ApplyRaceActorCollision(true);
            var collapse=new List<int>();foreach(var kv in pendingBreaks)if(now>=kv.Value)collapse.Add(kv.Key);
            foreach(int i in collapse){pendingBreaks.Remove(i);if(!missing.ContainsKey(i)){if(PartyMode==1)permanentBroken.Add(i);else missing[i]=now+4.0f;SetActivePadHidden(i,true);Broadcast(new Packet{op="hide",index=i,flag=true,kind=1});}}
            var restore=new List<int>();foreach(var kv in missing)if(now>=kv.Value)restore.Add(kv.Key);
            foreach(int i in restore){missing.Remove(i);SetActivePadHidden(i,false);Broadcast(new Packet{op="hide",index=i,flag=false});}
        }
    }
    static bool Finite(Vector3 p){return !float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z)&&Mathf.Abs(p.x)<250&&Mathf.Abs(p.z)<300&&Mathf.Abs(p.y)<220;}
    void Pose(ulong id,Packet p){
        if(id==net.LocalClientId||!Finite(p.pos)||float.IsNaN(p.yaw)||float.IsInfinity(p.yaw))return;
        if(!peers.TryGetValue(id,out var peer)){
            peer=new Peer();peers[id]=peer;
            var obj=new GameObject("Friend "+id);obj.transform.position=p.pos;
            peer.avatar=obj.AddComponent<SquishPlayer>();peer.avatar.Setup(Mathf.Clamp(p.outfit,0,2),true);
            var label=new GameObject("Nickname");label.transform.SetParent(obj.transform,false);label.transform.localPosition=new Vector3(0,2.65f,0);
            peer.label=label.AddComponent<TextMesh>();peer.label.fontSize=54;peer.label.characterSize=.065f;peer.label.anchor=TextAnchor.MiddleCenter;peer.label.color=Color.white;peer.label.gameObject.SetActive(false);
        }
        if(peer.pose==null||peer.pose.outfit!=p.outfit)peer.avatar.ApplyOutfit(Mathf.Clamp(p.outfit,0,2));
        peer.pose=p;peer.bot=p.bot;peer.label.text=CleanName(p.name);
    }
    void Receive(ulong sender,FastBufferReader r){
        try{
            r.ReadValueSafe(out string json);if(json.Length>24000)return;
            var p=JsonUtility.FromJson<Packet>(json);if(p==null)return;
            if(IsHost){
                if(sender==net.LocalClientId)return;
                if(p.op=="hello"){
                    if(Racing&&PartyMode!=0&&!peers.ContainsKey(sender)){net.DisconnectClient(sender);return;}
                    if(!peers.ContainsKey(sender)){MakeBotSpace();p.bot=false;p.tool=0;p.shield=false;p.effect=0;p.id=(long)sender;p.name=CleanName(p.name);p.pos=game.Player.Spawn;p.op="pose";Pose(sender,p);}
                    Send(sender,World(true));foreach(var trap in traps.Values)Send(sender,new Packet{op="trap",index=trap.id,pos=trap.pos});Send(sender,LocalPose());foreach(var kv in peers)if(kv.Key!=sender&&kv.Value.pose!=null)Send(sender,kv.Value.pose);
                    Broadcast(peers[sender].pose,false,sender);FillBots();if(Racing)JoinRunningRace(sender);return;
                }
                if(!peers.TryGetValue(sender,out var peer))return;
                switch(p.op){
                    case "pose": p.id=(long)sender;p.name=peer.pose.name;p.bot=false;p.tool=Racing&&raceActors.TryGetValue(sender,out var racer)?racer.raceTool:Mathf.Clamp(p.tool,0,10);p.shield=Shielded(sender);if(Finite(p.pos)&&!float.IsNaN(p.yaw)&&!float.IsInfinity(p.yaw)){Pose(sender,p);Broadcast(p,true,sender);}break;
                    case "hideSkill": case "hideSweep": case "hideCheck": case "hideChange": case "hideTaunt": case "hidePick": if(p.text==raceToken)HostHideAction(sender,p.op,p.id);break;
                    case "touch": if(p.flag==Racing)HostTouch(sender,p.index,p.remaining);break;
                    case "build": HostBuild(sender,peer,p);break;
                    case "tree": if(!Racing)HostTree(sender,peer,p.pos);break;
                    case "prank": HostPrank(sender,peer,p.index);break;
                    case "tool": HostUse(sender,p.kind,p.id,p.index);break;
                    case "buyTool": if(!Racing)HostBuy(sender,p.kind);break;
                }
                return;
            }
            if(sender!=NetworkManager.ServerClientId)return;
            switch(p.op){
                case "world":
                    if(!roomEntered){game.EnterRoom(false);roomEntered=true;}
                    game.ApplyRoomWorld(p.pads,p.walls,!ready||p.flag);AllowPranks=p.prank;AllowBuild=p.build;
                    for(int i=0;i<game.Pads.Count;i++)game.SetPadHidden(i,p.hidden!=null&&p.hidden.Contains(i));
                    if(p.trees!=null)foreach(var t in p.trees){var tree=SquishTree.FindAt(t.pos);if(tree!=null)tree.ApplyHit(t.hits,false,t.remaining);}
                    if(!ready){ResetExtras();ready=true;Busy=false;Status="已加入房間";game.ShowPlaying();}break;
                case "pose": if(roomEntered)Pose((ulong)p.id,p);break;
                case "left": RemovePeer((ulong)p.id);break;
                case "ack": if(pendingBuild&&p.index==pendingSerial){pendingBuild=false;if(p.flag)game.RoomBuildAccepted(pendingKind);else game.SetMessage("房主拒絕建造："+p.text,3);}break;
                case "treeState": {var t=SquishTree.FindAt(p.pos);if(t!=null)t.ApplyHit(p.hits,true,p.remaining);if((ulong)p.id==net.LocalClientId){game.Player.PlayChop(p.pos);if(p.reward>0)game.EarnWoodCoins(p.reward);}}break;
                case "hideHint": if(IsHideSeek&&p.text==raceToken)ReceiveHideHint(p);break;
                case "hideCooldown": if(IsHideSeek&&p.text==raceToken)hideLocalActionAt=Time.realtimeSinceStartup+p.remaining;break;
                case "hideSound": if(IsHideSeek&&p.text==raceToken)PlayHideSound(p.pos);break;
                case "partyTeleport": if(Racing&&p.text==raceToken){game.Player.ApplyPrank(0,Vector3.zero,0);game.Player.Teleport(p.pos);}break;
                case "hide": SetActivePadHidden(p.index,p.flag);if(p.flag&&p.kind!=1)game.SetMessage("有人移走了第 "+(p.index+1)+" 塊捏捏！5 秒後恢復。",2.8f);break;
                case "note": game.SetMessage(p.text,3);break;
                case "prankAck": clientPrankAt=Time.realtimeSinceStartup+8;break;
                case "effect": ApplyLocalEffect(p.kind,p.pos,p.remaining);break;
                case "toolCd": SetCooldown(p.kind,p.remaining);break;
                case "toolBought": CompleteBuy(p.kind);break;
                case "toolRejected": buyPending=false;break;
                case "raceStart": ReceiveRaceStart(p);break;
                case "raceState": ReceiveRaceState(p);break;
                case "raceEnd": ReceiveRaceEnd(p);break;
                case "raceExit": if(Racing&&p.text==raceToken)EndRaceLocal();break;
                case "raceCrack": if(Racing&&p.text==raceToken)ApplyRaceBreakWarning(p.index,p.remaining);break;
                case "touchFx": if(p.flag==Racing)PlayRemoteTouch(p.index,p.remaining);break;
                case "trap": ShowTrap(p.index,p.pos);break;
                case "trapGone": RemoveTrapVisual(p.index);break;
            }
        }catch(Exception e){Debug.LogWarning("Squishy network message: "+e.Message);}
    }
    public void RequestBuild(int kind,Vector3 pos,float yaw){
        if(!Active||IsHost)return;
        if(!AllowBuild){game.SetMessage("房主目前只開放參觀。",3);return;}
        if(pendingBuild){game.SetMessage("等待房主確認上一塊建材…",1.5f);return;}
        pendingBuild=true;pendingKind=kind;pendingSerial=++requestSerial;pendingUntil=Time.realtimeSinceStartup+10;
        Send(NetworkManager.ServerClientId,new Packet{op="build",kind=kind,pos=pos,yaw=yaw,index=pendingSerial});
    }
    void HostBuild(ulong sender,Peer peer,Packet p){
        float now=Time.realtimeSinceStartup;
        bool ok=!Racing&&AllowBuild&&now>=peer.nextBuild&&Finite(p.pos)&&game.AcceptGuestPad(p.kind,p.pos,p.yaw);
        peer.nextBuild=now+.25f;
        if(ok)BroadcastWorld();Send(sender,new Packet{op="ack",index=p.index,flag=ok,text=ok?"":"建造權限、重疊或範圍限制"});
    }
    public void RequestTree(Vector3 pos){if(!Active)return;if(IsHost)HostTree(net.LocalClientId,null,pos);else Send(NetworkManager.ServerClientId,new Packet{op="tree",pos=pos});}
    void HostTree(ulong id,Peer peer,Vector3 pos){
        Vector3 player=peer==null?game.Player.transform.position:peer.pose.pos;
        if(!Finite(pos)||Vector3.Distance(player,pos)>3.3f)return;
        float now=Time.realtimeSinceStartup;if(peer!=null){if(now<peer.nextTree)return;peer.nextTree=now+.4f;}
        var tree=SquishTree.FindAt(pos);if(tree==null||!tree.TryHit())return;
        int reward=tree.Hits==3?tree.Reward:0;
        if(peer==null){game.Player.PlayChop(pos);if(reward>0)game.EarnWoodCoins(reward);}
        else if(peer.bot&&bots.TryGetValue(id,out var bot)){bot.chopUntil=now+.45f;bot.coins+=reward;}
        Broadcast(new Packet{op="treeState",id=(long)id,pos=pos,hits=tree.Hits,remaining=tree.Remaining,reward=reward});
    }
    public void PrankAtCursor(){
        if(Racing&&RaceTool!=1)return;
        if(!Active||!AllowPranks){game.SetMessage("房主尚未開放惡作劇。",2);return;}
        if(PrankCooldown>0){game.SetMessage("惡作劇冷卻："+PrankCooldown.ToString("0.0")+" 秒",2);return;}
        if(Camera.main==null||SquishGUI.PointerOverHud(game))return;
        var pad=CursorPad(Camera.main);if(pad==null)return;
        if(IsHost)HostPrank(net.LocalClientId,null,pad.index);else Send(NetworkManager.ServerClientId,new Packet{op="prank",index=pad.index});
    }
    void Notice(ulong id,string t){if(bots.ContainsKey(id))return;if(id==net.LocalClientId)game.SetMessage(t,3);else Send(id,new Packet{op="note",text=t});}
    void HostPrank(ulong id,Peer peer,int i){
        float now=Time.realtimeSinceStartup;float next=peer==null?hostPrankAt:peer.nextPrank;
        if(!RaceToolAllowed(id,1)||RaceActorLocked(id)||!AllowPranks||now<next||InSafeArea(ActorPos(id))){Notice(id,"惡作劇冷卻中，或房主未開放。");return;}
        if(i<0||i>=ActionPads.Count||(!Racing&&(i==0||(i+1)%10==0))||!ActionPads[i].gameObject.activeSelf||missing.ContainsKey(i)||(Racing&&pendingBreaks.ContainsKey(i))){Notice(id,"安全平台不能移走，或平台正在恢復。");return;}
        Vector3 p=ActionPads[i].transform.position;Vector3 actor=peer==null?game.Player.transform.position:peer.pose.pos;
        if(Vector3.Distance(p,actor)>8f){Notice(id,"靠近目標捏捏（8 公尺內）。");return;}
        bool occupied=false;
        if(peer!=null&&!Shielded(net.LocalClientId)&&!InSafeArea(game.Player.transform.position))occupied=OnPad(game.Player.transform.position,p);
        foreach(var kv in peers)if(kv.Key!=id&&kv.Value.pose!=null&&!Shielded(kv.Key)&&!InSafeArea(kv.Value.pose.pos)&&OnPad(kv.Value.pose.pos,p)){occupied=true;break;}
        foreach(var kv in peers)if(kv.Key!=id&&kv.Value.pose!=null&&Shielded(kv.Key)&&OnPad(kv.Value.pose.pos,p)){Notice(id,"防護泡泡保護了這塊平台。");return;}
        if(peer!=null&&Shielded(net.LocalClientId)&&OnPad(game.Player.transform.position,p)){Notice(id,"防護泡泡保護了這塊平台。");return;}
        if(!occupied){Notice(id,"要選朋友腳下的捏捏才可以！");return;}
        if(peer==null)hostPrankAt=now+8;else {peer.nextPrank=now+8;if(!peer.bot)Send(id,new Packet{op="prankAck"});}
        RecordPrank(id);missing[i]=now+5;SetActivePadHidden(i,true);Broadcast(new Packet{op="hide",index=i,flag=true});Notice(id,"捏捏偷走了！5 秒恢復 · CD 8 秒");
    }
    static bool OnPad(Vector3 player,Vector3 pad){Vector3 d=player-pad;return Mathf.Abs(d.x)<1.65f&&Mathf.Abs(d.z)<1.65f&&d.y>-.4f&&d.y<1.1f;}
    public void TogglePranks(){if(!Active||!IsHost)return;AllowPranks=!AllowPranks;if(!AllowPranks)ClearPrankEffects();BroadcastWorld();}
    public void ToggleBuild(){if(!Active||!IsHost)return;AllowBuild=!AllowBuild;BroadcastWorld();}
}
