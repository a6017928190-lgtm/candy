using System.Collections.Generic;
using UnityEngine;

public enum SquishyScreen { Welcome, Playing, Shop, Workshop, Building, Paused, Victory, ResetConfirm, CreateRoom, JoinRoom, PrankShop }

/// <summary>
/// Squishy Paradise v1: real single-player vertical slice (shop / build / jump / earn / save).
/// World is bootstrapped into any scene when Play begins. No networking or external plugins.
/// </summary>
public class SquishyGame : MonoBehaviour
{
    public static SquishyGame Instance { get; private set; }
    public SquishSave Data { get; private set; }
    public SquishOnline Online {get;private set;}
    private SquishSave soloBeforeRoom;
    public SquishPlayer Player { get; private set; }
    public readonly List<SquishPad> Pads = new List<SquishPad>();
    public readonly List<SquishStation> Stations = new List<SquishStation>();
    public const int MaxFloors=60;
    public int ShopFloor { get { if(Player==null)return -1; Vector3 pos=Player.transform.position;
        if(Vector3.Distance(pos,SquishWorld.ShopEntrance)<3.2f)return 0;
        foreach(var s in Stations)if(s!=null && Vector3.Distance(pos,s.Entrance)<3.2f)return s.Floor;
        return -1; } }
    public int CheckpointFloor { get { return Data.checkpointFloor; } }
    private static readonly int[] UnlockFloors={0,0,0,0,30,50,10,20,30,20,10,40,40,50,10};
    public static int UnlockFloor(int type) { return UnlockFloors[Mathf.Clamp(type,0,UnlockFloors.Length-1)]; }
    public bool CanBuy(int type) { return type<15 && ShopFloor>=UnlockFloor(type); }
    public SquishSave Personal {get{return soloBeforeRoom??Data;}}
    public bool IsRacing {get{return Online!=null&&Online.Racing;}}
    public float WallWidth=24f, WallHeight=18f, WallThickness=1f;
    public void ResizeWall(float w,float h,float t){WallWidth=Mathf.Clamp(w,8,40);WallHeight=Mathf.Clamp(h,6,30);WallThickness=Mathf.Clamp(t,.5f,2f);if(wallGhost!=null){Destroy(wallGhost.gameObject);wallGhost=null;}UpdateGhost();}
    public SquishStation CurrentStation { get { if(Player!=null)foreach(var s in Stations)if(s!=null&&s.Contains(Player.transform.position))return s; return null; } }
    public SquishyScreen Screen = SquishyScreen.Welcome;
    public bool CanMove { get { return Screen == SquishyScreen.Playing && (Online==null||!Online.RaceFrozen); } }
    public bool IsFreeBuild = true;
    public bool WallMode { get; private set; }
    public int WallFloor { get; private set; } = 1;
    public int WallSide { get; private set; } = -1;
    public int WallColor { get; private set; }
    public static readonly string[] WallColorNames={"草莓粉","天空藍","奶油黃","薄荷綠","薰衣草紫","星光金","夢幻虹"};
    private readonly Dictionary<int,GameObject> wallObjects=new Dictionary<int,GameObject>();
    private readonly Dictionary<int,GameObject> starObjects=new Dictionary<int,GameObject>();
    private Transform wallGhost;
    private Material[] wallMats;
    public int StarCount {get{return Data.collectedStars.Count;}}
    public int CollectedKinds {get{var kinds=new HashSet<int>();foreach(var pad in Data.pads)kinds.Add(pad.type);return kinds.Count;}}
    public string NextGoal {get{if(StarCount<3)return "探索星星 "+StarCount+" / 3：解鎖星光金牆";if(Data.checkpointFloor<10)return "抵達第 10 層補給站";if(StarCount<8)return "探索星星 "+StarCount+" / 8：解鎖夢幻虹牆";if(CollectedKinds<SquishPad.Names.Length)return "收集地板造型 "+CollectedKinds+" / "+SquishPad.Names.Length;return "圖鑑完成！挑戰第 60 層";}}
    public int SelectedKind = 0;
    public string Message { get; private set; }
    public float MessageUntil { get; private set; }
    public float WorkCooldownRemaining { get { return Mathf.Max(0f, nextSquish - Time.time); } }
    public SquishTree NearbyTree { get; private set; }
    public bool NearShop { get { return ShopFloor>=0; } }
    public bool NearWorkshop { get { return Player != null && Vector3.Distance(Player.transform.position, new Vector3(12,0,-9.1f)) < 4f; } }
    public string InteractionHint { get {
        if(Online!=null&&Online.Active&&Online.NearPrankShop)return "E / P  惡作劇專賣店";
        if(NearbyTree != null && (Player.transform.position-NearbyTree.transform.position).sqrMagnitude<4f) return NearbyTree.Hint;
        if(NearShop) return "E  進入捏捏商店 · "+(ShopFloor==0?"地面基地":"第 "+ShopFloor+" 層補給站");
        if(NearbyTree != null) return NearbyTree.Hint;
        if(NearWorkshop) return "E  試捏玩具（不產生金幣）";
        return "右鍵拖曳視角 · 左鍵點樹砍伐 · 商店按 E";
    } }
    public float RunSeconds { get { return runSeconds; } }
    public int HighestStage { get { return highestStage; } }
    public bool IsRunning { get { return runActive; } }
    public float NextY { get { return Pads.Count == 0 ? .8f : Pads[Pads.Count-1].Top + 1.25f; } }
    public Vector3 TowerCameraTarget { get { return Pads.Count == 0 ? new Vector3(0,2,13) : (WallMode?Vector3.Lerp(Pads[Mathf.Clamp(WallFloor-1,0,Pads.Count-1)].transform.position+Vector3.up*2f,WallPosition(WallFloor,WallSide),.5f):(IsFreeBuild?Vector3.Lerp(AnchorPosition,GetNextPosition(true),.5f):Pads[Pads.Count - 1].transform.position) + Vector3.up * 1.3f); } }

    private Transform towerRoot, ghost;
    private int ghostKind=-1;
    private MaterialPropertyBlock ghostBlock;
    private float offsetX, offsetZ, offsetY=1.25f, previewYaw, nextSquish;
    public int BuildAnchor {get;private set;}
    public float BuildHeight {get{return offsetY;}}
    public float BuildYaw {get{return previewYaw;}}
    private Vector3 AnchorPosition {get{return Pads[Mathf.Clamp(BuildAnchor,0,Pads.Count-1)].transform.position;}}
    private bool runActive;
    private float runSeconds, lastVictoryTime = -99f;
    private int highestStage = -1;
    private readonly HashSet<int> visitedPads=new HashSet<int>();
    private float toyPulse;
    private float startTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartGame()
    {
        if (Object.FindFirstObjectByType<SquishyGame>() != null) return;
        GameObject go = new GameObject("SQUISHY PARADISE - Game Manager");
        go.AddComponent<SquishyGame>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Application.targetFrameRate = 60;
        QualitySettings.antiAliasing=4;QualitySettings.lodBias=1.5f;QualitySettings.shadowCascades=4;QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowDistance=70f;QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
        Data = SquishSave.Load();
        Transform stage = new GameObject("SQUISHY SKY ISLAND - ENVIRONMENT").transform;
        SquishWorld.Build(stage);
        towerRoot = new GameObject("YOUR PERSONAL SQUISHY TOWER").transform;
        RebuildTiles();
        GameObject avatar = new GameObject("PLAYER - W A S D / SPACE");
        Player = avatar.AddComponent<SquishPlayer>();
        Player.Setup(Data.outfit);
        SquishThumbnails.Generate();
        if(Data.checkpointFloor>0)TeleportToCheckpoint();
        new GameObject("SOFT FEEDBACK SOUNDS").AddComponent<SquishSfx>();
        SetMessage("歡迎來到《一觸即碎》！走近樹木用滑鼠左鍵砍樹賺金幣，再走到商店購物。", 7f);
        startTime = Time.time;
        Online=gameObject.AddComponent<SquishOnline>();
        Online.Setup(this);
        SquishPrankArt.Kiosk(stage,Online.BaseKiosk);
    }

    private void RebuildTiles()
    {
        if (towerRoot == null) return;
        for (int i=towerRoot.childCount-1;i>=0;i--){ var old=towerRoot.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
        Pads.Clear();Stations.Clear();wallObjects.Clear();starObjects.Clear();
        for(int i=0;i<Data.pads.Count;i++)
        {
            SquishPlacedData p=Data.pads[i];
            Pads.Add(SquishPad.Create(towerRoot,(SquishKind)Mathf.Clamp(p.type,0,SquishPad.Names.Length-1),p.Position,i,p.yaw));
            AddFloorExtras(Pads[Pads.Count-1]);
        }
        foreach(var wall in Data.walls)CreateWall(wall);
        runActive=false;highestStage=-1;runSeconds=0;
    }

    void Update()
    {
        if (Data == null) return;
        SyncPersonalEconomy();
        if(IsRacing){RaceInput();return;}
        if(Screen==SquishyScreen.Playing && Player!=null && Player.IsGrounded)
        {
            var station=CurrentStation;
            if(station!=null && station.Floor>Data.checkpointFloor)
            { Data.checkpointFloor=station.Floor;Data.Save();SetMessage("抵達第 "+station.Floor+" 層補給站！重生點已儲存。",5f); }
        }
        NearbyTree = Player == null ? null : SquishTree.FindNearby(Player.transform.position);
        if(Screen==SquishyScreen.Playing && Player!=null)CollectNearbyStar();
        if(Screen==SquishyScreen.Shop && !NearShop) CloseOverlay();
        if(Screen==SquishyScreen.PrankShop&&!Online.NearPrankShop)CloseOverlay();
        if(runActive && Screen==SquishyScreen.Playing)runSeconds+=Time.deltaTime;
        if(toyPulse>0) toyPulse=Mathf.Max(0,toyPulse-Time.deltaTime*3.1f);
        if(SquishWorld.WorkshopToy != null)
        {
            float puff=1 + Mathf.Sin(Time.time*2.1f)*.024f;
            float squeezed=Mathf.Sin(toyPulse*Mathf.PI)*.28f;
            SquishWorld.WorkshopToy.localScale=new Vector3(2.1f*puff*(1+squeezed*.4f),1.75f*puff*(1-squeezed),2.1f*puff*(1+squeezed*.4f));
        }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(Screen==SquishyScreen.Playing) Screen=SquishyScreen.Paused;
            else if(Screen==SquishyScreen.CreateRoom || Screen==SquishyScreen.JoinRoom) ShowWelcome();
            else if(Screen!=SquishyScreen.Welcome) CloseOverlay();
        }
        if(Screen==SquishyScreen.Playing)
        {
            if(Input.GetMouseButtonDown(0)){if(Online.Active&&Online.Equipped!=0)Online.UseAtCursor();else Player.ChopClickedTree(this);}
            if(Online.Active){for(int i=0;i<10;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i)))Online.Equip(i==0?9:i-1);if(Input.GetKeyDown(KeyCode.P)&&Online.NearPrankShop)Screen=SquishyScreen.PrankShop;}
            if(Input.GetKeyDown(KeyCode.T)&&Online.Active)Online.PrankAtCursor();
            if(Input.GetKeyDown(KeyCode.B))OpenBuild();
            if(Input.GetKeyDown(KeyCode.E))
            {
                if(Online.Active&&Online.NearPrankShop)Screen=SquishyScreen.PrankShop;
                else if(NearbyTree!=null && (Player.transform.position-NearbyTree.transform.position).sqrMagnitude<4f) NearbyTree.Chop(this);
                else if(NearShop) ShowShop();
                else if(NearbyTree!=null) NearbyTree.Chop(this);
                else if(NearWorkshop) ShowWorkshop();
            }
            if(Input.GetKeyDown(KeyCode.R))TeleportToCheckpoint();
            if(Input.GetKeyDown(KeyCode.Home))TeleportToBase();
            if(Input.GetKeyDown(KeyCode.V))NextOutfit();
        }
        if(Screen==SquishyScreen.Building)
        {
            if(WallMode){if(Input.GetKeyDown(KeyCode.G))PlaceWall();}
            else {
            if(Input.GetKeyDown(KeyCode.LeftArrow))ShiftPreview(-.5f,0);
            if(Input.GetKeyDown(KeyCode.RightArrow))ShiftPreview(.5f,0);
            if(Input.GetKeyDown(KeyCode.UpArrow))ShiftPreview(0,.5f);
            if(Input.GetKeyDown(KeyCode.DownArrow))ShiftPreview(0,-.5f);
            if(IsFreeBuild){
                if(Input.GetKeyDown(KeyCode.PageUp))ChangeHeight(.25f);
                if(Input.GetKeyDown(KeyCode.PageDown))ChangeHeight(-.25f);
                if(Input.GetKeyDown(KeyCode.Q))RotatePreview(-15f);
                if(Input.GetKeyDown(KeyCode.E))RotatePreview(15f);
                if(Input.GetMouseButtonDown(0)&&!SquishGUI.PointerOverHud(this)){
                    Camera cam=Camera.main;
                    if(cam!=null){Ray ray=cam.ScreenPointToRay(Input.mousePosition);
                        if(Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt)){
                            if(Physics.Raycast(ray,out RaycastHit hit,300f)){var pad=hit.collider.GetComponent<SquishPad>();if(pad!=null&&pad.index>=0)SetAnchor(pad.index);}
                        } else if(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)){
                            Plane plane=new Plane(Vector3.up,AnchorPosition+Vector3.up*offsetY);
                            if(plane.Raycast(ray,out float distance)){Vector3 t=ray.GetPoint(distance)-AnchorPosition;offsetX=Mathf.Clamp(t.x,-12,12);offsetZ=Mathf.Clamp(t.z,-12,12);}
                        }
                    }
                }
            }
            if(Input.GetKeyDown(KeyCode.G))PlaceOne(IsFreeBuild);
            }
        }
        UpdateGhost();
    }

    public void ShowPlaying()
    {
        if(Online!=null&&Online.Busy&&!Online.IsHost)return;
        Screen=SquishyScreen.Playing;
        SetMessage("WASD 移動 · Space 跳躍 · Shift 衝刺 · B 建造 · 左鍵砍樹 · E 商店 · Esc 暫停",7);
    }
    public void OpenBuild()
    {
        if(IsRacing)return;
        Screen=SquishyScreen.Building;
        WallMode=false; WallFloor=Pads.Count; BuildAnchor=Mathf.Max(0,Pads.Count-1);
        ResetBuildOffset();
        SetMessage("自由建造：Alt＋左鍵選起點，Shift＋左鍵移到指定位置，Q/E 旋轉，G 放置。",6);
    }
    public void CloseOverlay()
    {
        Screen=SquishyScreen.Playing;
        if(ghost!=null)ghost.gameObject.SetActive(false);
        if(wallGhost!=null)wallGhost.gameObject.SetActive(false);
    }
    public void ShowShop() { if(NearShop) Screen=SquishyScreen.Shop; }
    public void ShowWorkshop() { if(NearWorkshop) Screen=SquishyScreen.Workshop; }
    public void ShowMenu() { Screen=SquishyScreen.Paused; }
    public void ShowWelcome() { if(Online!=null&&Online.Busy)return; if(Online!=null&&Online.Active)Online.Leave(); Data.Save(); Screen=SquishyScreen.Welcome; }
    public void ShowRoomMenu(bool create) { if(Online.Busy)return; Screen=create?SquishyScreen.CreateRoom:SquishyScreen.JoinRoom; }
    public bool IsMainMenu { get { return Screen==SquishyScreen.Welcome || Screen==SquishyScreen.CreateRoom || Screen==SquishyScreen.JoinRoom; } }
    public void AskReset() { if(Online.Active){SetMessage("多人房間不可重設單人存檔。",3);return;} Screen=SquishyScreen.ResetConfirm; }
    public void Buy(int type)
    {
        if(!NearShop || Screen!=SquishyScreen.Shop) return;
        type=Mathf.Clamp(type,0,SquishPad.Names.Length-1);
        if(!CanBuy(type)){SetMessage("在第 "+UnlockFloor(type)+" 層以上的商店解鎖！",3f);return;}
        int price=SquishPad.Prices[type];
        if(Data.coins<price) { SetMessage("金幣不足！到樹林砍樹賺取金幣。",4);return; }
        Data.coins-=price;Data.stock[type]++;
        SquishSfx.PlayBuy();
        SelectedKind=type;Data.Save();
        SetMessage("買到了「"+SquishPad.Names[type]+"」！可到建造模式放置。",3.5f);
    }
    public void Squeeze()
    {
        if(!NearWorkshop || Screen!=SquishyScreen.Workshop) return;
        if (Time.time<nextSquish) { SetMessage("捏捏樂回彈中，再等一下～",.9f);return; }
        nextSquish=Time.time+.55f;
        toyPulse=1.0f;Data.Save();
        SquishSfx.PlaySqueeze();
        SetMessage("捏一下！軟綿綿～（純紓壓）",1.5f);
    }
    public void SwitchBuildMode(bool free)
    {
        WallMode=false;IsFreeBuild=free;BuildAnchor=Mathf.Max(0,Pads.Count-1);ResetBuildOffset();
    }
    public void Select(int kind) { SelectedKind=Mathf.Clamp(kind,0,SquishPad.Names.Length-1);UpdateGhost(); }
    public void SetAnchor(int index){BuildAnchor=Mathf.Clamp(index,0,Pads.Count-1);ResetBuildOffset();}
    public void ChangeAnchor(int delta){SetAnchor(BuildAnchor+delta);}
    public void ChangeHeight(float delta){offsetY=Mathf.Clamp(offsetY+delta,-2f,4f);UpdateGhost();}
    public void RotatePreview(float delta){previewYaw=Mathf.Repeat(previewYaw+delta,360);UpdateGhost();}
    public void ShiftPreview(float dx,float dz)
    {
        if(!IsFreeBuild)return;
        Camera cam=Camera.main;Vector3 right=Vector3.right,forward=Vector3.forward;
        if(cam!=null){right=cam.transform.right;right.y=0;right.Normalize();forward=Vector3.Cross(right,Vector3.up);}
        Vector3 d=right*dx+forward*dz;
        offsetX=Mathf.Clamp(offsetX+d.x,-12f,12f);offsetZ=Mathf.Clamp(offsetZ+d.z,-12f,12f);UpdateGhost();
    }
    private void ResetBuildOffset(){offsetX=0;offsetZ=2.65f;offsetY=1.25f;previewYaw=0;UpdateGhost();}
    private bool IsSpaceFree(Vector3 target){
        if(Mathf.Abs(target.x)>90||Mathf.Abs(target.z)>150||target.y<.65f||target.y>150)return false;
        foreach(var pad in Pads){Vector3 d=target-pad.transform.position;if(Mathf.Abs(d.y)<.90f&&new Vector2(d.x,d.z).magnitude<2.85f)return false;}
        foreach(var station in Stations){Vector3 d=target-station.transform.position;if(Mathf.Abs(d.y)<1.0f&&Mathf.Abs(d.x)<7.7f&&Mathf.Abs(d.z)<7.4f)return false;}
        return true;
    }
    private Vector3 GetNextPosition(bool free){
        if(free)return AnchorPosition+new Vector3(offsetX,offsetY,offsetZ);
        Vector3 end=Pads[Pads.Count-1].transform.position;
        Vector3 heading=Vector3.forward;
        if(Pads.Count>1){Vector3 d=end-Pads[Pads.Count-2].transform.position;d.y=0;if(d.sqrMagnitude>.1f)heading=d.normalized;}
        // Continue in the current direction, then turn around obstructions as needed.
        foreach(float angle in new float[]{0,45,-45,90,-90,135,-135,180}){
            Vector3 candidate=end+Quaternion.Euler(0,angle,0)*heading*2.85f+Vector3.up*1.25f;
            if(IsSpaceFree(candidate))return candidate;
        }
        return end;
    }
    public bool CanPlacePreview {get{return Pads.Count>0&&Pads.Count<MaxFloors&&Data.stock[SelectedKind]>0&&IsSpaceFree(GetNextPosition(true));}}
    public bool PreviewFar {get{Vector3 d=GetNextPosition(true)-AnchorPosition;return new Vector2(d.x,d.z).magnitude>3.85f||d.y>1.55f;}}
    public void PlaceOne(bool free){
        if(Pads.Count>=MaxFloors){SetMessage("目前最多 60 塊平台。",3);return;}
        if(Data.stock[SelectedKind]<=0){SetMessage("庫存不足，先到商店購買！",3);return;}
        Vector3 target=GetNextPosition(free);
        if(!IsSpaceFree(target)||(!free&&target==Pads[Pads.Count-1].transform.position)){SetMessage("位置重疊或超出建造區域，請移動預覽。",3);return;}
        float yaw=free?previewYaw:0;
        if(Online.Active && !Online.IsHost){Online.RequestBuild(SelectedKind,target,yaw);return;}
        SpendPad(SelectedKind);
        Data.pads.Add(new SquishPlacedData(SelectedKind,target,yaw));
        runActive=false;highestStage=-1;runSeconds=0;visitedPads.Clear();
        SquishPad pad=SquishPad.Create(towerRoot,(SquishKind)SelectedKind,target,Pads.Count,yaw);
        Pads.Add(pad);AddFloorExtras(pad);Data.Save();BuildAnchor=Pads.Count-1;ResetBuildOffset();
        SetMessage("建造成功！第 "+Pads.Count+" 塊 · "+SquishPad.Names[SelectedKind],3);
        if(Online.Active)Online.BroadcastWorld();
    }
    private void AddFloorExtras(SquishPad pad)
    {
        if((pad.index+1)%10==0){var station=SquishStation.Create(towerRoot,pad);Stations.Add(station);SquishPrankArt.Kiosk(station.transform,SquishOnline.KioskPosition(station));}
        if((pad.index+1)%3==0&&!Data.collectedStars.Contains(pad.index+1))CreateStar(pad);
    }
    const int WallPrice=35;
    public void OpenWalls(){WallMode=true;WallFloor=Mathf.Clamp(WallFloor,1,Pads.Count);UpdateGhost();}
    public void ChangeWallFloor(int delta){WallFloor=Mathf.Clamp(WallFloor+delta,1,Pads.Count);UpdateGhost();}
    public void SetWallSide(int side){WallSide=side<0?-1:1;UpdateGhost();}
    public bool WallColorUnlocked(int c){return c<5||(c==5&&StarCount>=3)||(c==6&&StarCount>=8);}
    public void SetWallColor(int c){if(!WallColorUnlocked(c)){SetMessage("先收集星星，解鎖這款牆壁！",3);return;}WallColor=Mathf.Clamp(c,0,6);UpdateGhost();}
    private int WallKey(int floor,int side){return floor*2+(side>0?1:0);}
    public bool HasWall {get{return wallObjects.ContainsKey(WallKey(WallFloor,WallSide));}}
    private Vector3 WallPosition(int floor,int side){Vector3 pos=Pads[Mathf.Clamp(floor-1,0,Pads.Count-1)].transform.position;return new Vector3(pos.x+side*9.8f,pos.y+WallHeight*.5f,pos.z);}
    // Wall panels are intentionally non-colliding: the bridge at each supply station must stay open,
    // including stations not built yet. Decorative walls never count as a floor or a jump platform.
    private Material WallMat(int c){if(wallMats==null)wallMats=new[]{SquishWorld.pink,SquishWorld.sky,SquishWorld.yellow,SquishWorld.mint,SquishWorld.violet,SquishArt.Mat("Star gold",new Color(.88f,.68f,.26f),.3f),SquishArt.Mat("Dream rainbow",new Color(.65f,.55f,.88f),.36f)};return wallMats[Mathf.Clamp(c,0,6)];}
    private void CreateWall(SquishWallData wall){int key=WallKey(wall.floor,wall.side);if(wallObjects.ContainsKey(key))return;GameObject obj=SquishArt.Round("Custom wall floor "+wall.floor,towerRoot,WallPosition(wall.floor,wall.side)+Vector3.up*((wall.height>0?wall.height:18f)-WallHeight)*.5f,new Vector3(wall.thickness>0?wall.thickness:1f,wall.height>0?wall.height:18f,wall.width>0?wall.width:24f),.12f,WallMat(wall.color));wallObjects[key]=obj;
        if(wall.color==6){for(int i=0;i<5;i++)SquishArt.Round("Rainbow stripe",obj.transform,new Vector3(0,((i+.5f)/5f-.5f)*(wall.height>0?wall.height:18f),0),new Vector3((wall.thickness>0?wall.thickness:1f)+.02f,(wall.height>0?wall.height:18f)/5f-.02f,(wall.width>0?wall.width:24f)-.02f),.04f,WallMat(i));}
    }
    public void PlaceWall(){if(Online.Active&&!Online.IsHost){SetMessage("目前牆壁由房主編輯。",3);return;}if(Screen!=SquishyScreen.Building||!WallMode)return; if(HasWall){SetMessage("這側已有牆壁，先拆除即可更換。",3);return;}if(!WallColorUnlocked(WallColor)||Data.coins<WallPrice){SetMessage("尚未解鎖或金幣不足，建牆需要 35 金幣。",3);return;}var wall=new SquishWallData(WallFloor,WallSide,WallColor){width=WallWidth,height=WallHeight,thickness=WallThickness};Data.coins-=WallPrice;Data.walls.Add(wall);CreateWall(wall);Data.Save();SetMessage("大型牆壁已放置！",3);UpdateGhost();if(Online.Active)Online.BroadcastWorld();}
    public void RemoveWall(){if(Online.Active&&!Online.IsHost){SetMessage("目前牆壁由房主編輯。",3);return;}if(!WallMode||!HasWall)return;int key=WallKey(WallFloor,WallSide);var obj=wallObjects[key];obj.SetActive(false);Destroy(obj);wallObjects.Remove(key);Data.walls.RemoveAll(w=>WallKey(w.floor,w.side)==key);Data.coins=Mathf.Min(999999999,Data.coins+WallPrice);Data.Save();SetMessage("已拆除牆壁，退回 35 金幣。",3);UpdateGhost();if(Online.Active)Online.BroadcastWorld();}
    private void UpdateWallGhost(){bool visible=Screen==SquishyScreen.Building&&WallMode&&Pads.Count>0&&!HasWall;if(!visible){if(wallGhost!=null)wallGhost.gameObject.SetActive(false);return;}if(wallGhost==null){wallGhost=SquishArt.Round("Wall preview",null,Vector3.zero,new Vector3(WallThickness,WallHeight,WallWidth),.12f,WallMat(WallColor)).transform;}wallGhost.gameObject.SetActive(true);wallGhost.position=WallPosition(WallFloor,WallSide);wallGhost.GetComponent<MeshRenderer>().sharedMaterial=WallMat(WallColor);}
    private void CreateStar(SquishPad pad){int floor=pad.index+1;var obj=new GameObject("Exploration star "+floor);obj.transform.SetParent(towerRoot,false);obj.transform.position=pad.transform.position+new Vector3(.68f,.95f,0);var m=WallMat(5);for(int i=0;i<5;i++){float a=i*72f*Mathf.Deg2Rad;var tip=SquishArt.Ball("Star point",obj.transform,new Vector3(Mathf.Sin(a)*.20f,Mathf.Cos(a)*.20f,0),new Vector3(.19f,.38f,.17f),m);tip.transform.localRotation=Quaternion.Euler(0,0,-i*72f);}SquishArt.Ball("Star centre",obj.transform,Vector3.zero,Vector3.one*.34f,m);var spin=obj.AddComponent<SquishSpin>();spin.axis=Vector3.up;spin.speed=55;starObjects[floor]=obj;}
    private void CollectNearbyStar(){int found=-1;Vector3 pos=Player.transform.position+Vector3.up*.9f;foreach(var kv in starObjects){if(kv.Value!=null&&Vector3.Distance(pos,kv.Value.transform.position)<1.15f){found=kv.Key;break;}}if(found<0)return;Destroy(starObjects[found]);starObjects.Remove(found);if(!Data.collectedStars.Contains(found)){Data.collectedStars.Add(found);Data.Save();SquishSfx.PlayBuy();SetMessage(StarCount==3?"收集 3 顆星星！解鎖星光金牆":StarCount==8?"收集 8 顆星星！解鎖夢幻虹牆":"探索星星 +1 · 累計 "+StarCount,3);}}
    public void BuildAutoThree()
    {
        if(Online.Active&&!Online.IsHost){PlaceOne(false);return;}
        int n=0;
        for(int i=0;i<3;i++)
        {
            if(Data.stock[SelectedKind]<=0 || Pads.Count>=MaxFloors)break;
            int before=Pads.Count;PlaceOne(false);if(Pads.Count==before)break;n++;
        }
        if(n==0)SetMessage("庫存不足，先去商店購買捏捏樂！",3);
        else SetMessage("自動建造完成：+"+n+" 層",3);
    }
    private void UpdateGhost()
    {
        UpdateWallGhost();
        if(Screen!=SquishyScreen.Building || WallMode || !IsFreeBuild || Pads.Count==0)
        {
            if(ghost!=null)ghost.gameObject.SetActive(false);
            return;
        }
        if(ghost==null || ghostKind!=SelectedKind)
        {
            if(ghost!=null){ghost.gameObject.SetActive(false);Destroy(ghost.gameObject);}
            ghost=SquishPad.Create(null,(SquishKind)SelectedKind,Vector3.zero,0).transform;
            ghost.name="BUILD PREVIEW - "+SquishPad.Names[SelectedKind]; ghostKind=SelectedKind;
            foreach(var c in ghost.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var b in ghost.GetComponentsInChildren<MonoBehaviour>(true))b.enabled=false;
            // Duplicate only preview materials, never alter the shared in-world materials.
            foreach(var r in ghost.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                Material m=new Material(r.sharedMaterial);r.sharedMaterial=m;
                if(m.HasProperty("_Mode")) { m.SetFloat("_Mode",3);m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);m.SetInt("_ZWrite",0);m.DisableKeyword("_ALPHATEST_ON");m.DisableKeyword("_ALPHABLEND_ON");m.EnableKeyword("_ALPHAPREMULTIPLY_ON");m.renderQueue=3000; }
                Color c=m.color;c.a=.68f;m.color=c;
            }
        }
        ghost.gameObject.SetActive(true);
        ghost.position=GetNextPosition(true);
        ghost.rotation=Quaternion.Euler(0,previewYaw,0);
        bool valid=CanPlacePreview;
        if(ghostBlock==null)ghostBlock=new MaterialPropertyBlock();
        foreach(var r in ghost.GetComponentsInChildren<Renderer>(false))
        {
            Color c=r.sharedMaterial.color;if(!valid)c=Color.Lerp(c,new Color(1,.18f,.28f,.68f),.68f);
            ghostBlock.Clear();ghostBlock.SetColor("_Color",c);r.SetPropertyBlock(ghostBlock);
        }

    }
    public void PadLanded(SquishPad tile)
    {
        if(IsRacing||tile.RaceTile)return;
        if(Time.time-lastVictoryTime<1.5f)return;
        if(!runActive)
        {
            if(tile.index!=0)return;
            runActive=true;runSeconds=0;highestStage=-1;visitedPads.Clear();
            SetMessage("高塔挑戰開始！踩遍所有捏捏平台即可通關，不必依照建造順序！",2.5f);
        }
        visitedPads.Add(tile.index);highestStage=visitedPads.Count-1;
        if(Pads.Count>=4 && visitedPads.Count==Pads.Count)
        {
            RunCompleted();
        }
    }
    private void RunCompleted()
    {
        runActive=false;
        lastVictoryTime=Time.time;
        SquishSfx.PlayWin();
        if(Data.bestTime<=0||runSeconds<Data.bestTime)Data.bestTime=runSeconds;
        Data.clears++;
        Data.Save();
        SetMessage("通關成功！已記錄時間與通關次數。",6);
        Screen=SquishyScreen.Victory;
    }
    public void FellOffIsland()
    {
        if(IsRacing){Online.RespawnRace();return;}
        TeleportToCheckpoint();
        SetMessage("掉進雲海了！已回到最高解鎖的補給站／基地。",3.4f);
    }
    public void TeleportToCheckpoint()
    {
        if(IsRacing){Online.RespawnRace();return;}
        foreach(var station in Stations)
            if(station!=null && station.Floor==Data.checkpointFloor && Player!=null)
            {Player.Teleport(station.Spawn);runActive=false;highestStage=-1;runSeconds=0;return;}
        TeleportToBase();
    }
    public void TeleportToBase()
    {
        if(IsRacing){Online.RespawnRace();return;}
        if(Player!=null)Player.Teleport(Player.Spawn);
        runActive=false;highestStage=-1;runSeconds=0;
    }
    public void EarnWoodCoins(int amount)
    {
        Data.coins=Mathf.Min(999999999,Data.coins+amount);
        Data.Save();
        SetMessage("砍倒樹木！ +"+amount+" 金幣",2.8f);
    }
    public void NextOutfit()
    {
        Data.outfit=(Data.outfit+1)%3;
        Player.ApplyOutfit(Data.outfit);Data.Save();
        SetMessage("已更換造型："+(Data.outfit==0?"草莓粉":Data.outfit==1?"天空藍":"藍莓紫"),2.2f);
    }
    public void ClearProgress()
    {
        if(Online.Active)return;
        SquishSave.Clear();Data=SquishSave.NewGame();Data.Save();RebuildTiles();
        Player.ApplyOutfit(Data.outfit);TeleportToBase();
        Screen=SquishyScreen.Playing;
        SetMessage("已重設單人進度，重新出發吧！",4);
    }
    public void EnterRoom(bool host)
    {
        soloBeforeRoom=Data;soloBeforeRoom.Save();
        Data=host?SquishSave.Load("SquishyParadise_RoomHost_v2"):SquishSave.NewGame();
        if(!host)Data.SaveKey="";
        // One-time migration from the old separate host wallet; keep the larger balance, never sum.
        if(host&&!Personal.personalEconomyMigrated){Personal.coins=Mathf.Max(Personal.coins,Data.coins);for(int i=0;i<Data.stock.Length;i++)Personal.stock[i]=Mathf.Max(Personal.stock[i],Data.stock[i]);Personal.personalEconomyMigrated=true;Personal.Save();}
        Data.coins=Personal.coins;Data.stock=(int[])Personal.stock.Clone();
        ResetRoomWorld();
        if(host)ShowPlaying();
    }
    public void ExitRoom()
    {
        if(soloBeforeRoom==null)return;
        SyncPersonalEconomy();Data.Save();Data=soloBeforeRoom;soloBeforeRoom=null;
        ResetRoomWorld();Screen=SquishyScreen.Welcome;
    }
    private void ResetRoomWorld(){
        if(ghost!=null)ghost.gameObject.SetActive(false);if(wallGhost!=null)wallGhost.gameObject.SetActive(false);
        RebuildTiles();foreach(var tree in SquishTree.All())tree.ApplyHit(0,false,0);
        Player.ApplyOutfit(Data.outfit);TeleportToBase();visitedPads.Clear();BuildAnchor=Pads.Count-1;
    }
    public bool AcceptGuestPad(int type, Vector3 pos,float yaw)
    {
        if(type<0||type>=SquishPad.Names.Length||Pads.Count>=MaxFloors||!IsSpaceFree(pos))return false;
        if(float.IsNaN(yaw)||float.IsInfinity(yaw)||float.IsNaN(pos.x)||float.IsNaN(pos.y)||float.IsNaN(pos.z)||float.IsInfinity(pos.x)||float.IsInfinity(pos.y)||float.IsInfinity(pos.z))return false;
        bool near=false;foreach(var pad in Pads)if(Vector3.Distance(pos,pad.transform.position)<13f){near=true;break;}if(!near)return false;
        Data.pads.Add(new SquishPlacedData(type,pos,yaw));
        Pads.Add(SquishPad.Create(towerRoot,(SquishKind)type,pos,Pads.Count,yaw));AddFloorExtras(Pads[Pads.Count-1]);
        runActive=false;visitedPads.Clear();Data.Save();return true;
    }
    public void ApplyRoomWorld(List<SquishPlacedData> pads,List<SquishWallData> walls,bool first)
    {
        if(pads==null||pads.Count<1||pads.Count>MaxFloors||walls==null)return;
        if(first||pads.Count<Pads.Count){Data.pads=pads;Data.walls=walls;Data.checkpointFloor=0;Data.collectedStars.Clear();RebuildTiles();TeleportToBase();}
        else {
            for(int i=Pads.Count;i<pads.Count;i++){var p=pads[i];Data.pads.Add(p);Pads.Add(SquishPad.Create(towerRoot,(SquishKind)p.type,p.Position,i,p.yaw));AddFloorExtras(Pads[i]);}
            foreach(var obj in wallObjects.Values){obj.SetActive(false);Destroy(obj);}wallObjects.Clear();Data.walls=walls;foreach(var w in walls)CreateWall(w);
        }
        if(Screen==SquishyScreen.Building)UpdateGhost();runActive=false;visitedPads.Clear();
    }
    public void RoomBuildAccepted(int type){if(type>=0&&type<Data.stock.Length)SpendPad(type);BuildAnchor=Pads.Count-1;ResetBuildOffset();SetMessage("合作建造成功！",3);}
    public void SetPadHidden(int index,bool hidden){if(index>=0&&index<Pads.Count)Pads[index].gameObject.SetActive(!hidden);}
    public void SetMessage(string value,float seconds)
    {
        Message=value;MessageUntil=Time.time+seconds;
    }
    void OnGUI()
    {
        if(Instance==this && Data!=null) SquishGUI.Draw(this);
    }

    void SyncPersonalEconomy(){if(soloBeforeRoom==null||Data==null)return;bool changed=Personal.coins!=Data.coins;for(int i=0;i<Data.stock.Length;i++)if(Personal.stock[i]!=Data.stock[i]){changed=true;break;}if(changed){Personal.coins=Data.coins;Personal.stock=(int[])Data.stock.Clone();Personal.Save();}}
    void SpendPad(int type){if(type<0||type>=Data.stock.Length)return;Data.stock[type]=Mathf.Max(0,Data.stock[type]-1);SyncPersonalEconomy();}
    public int ClaimRace(string token,int rank,int item,int coins,string title){
        if(string.IsNullOrEmpty(token)||rank<1||rank>6||item< -1||item>=SquishPad.Names.Length||coins<0||coins>500)return item;
        SyncPersonalEconomy();var personal=Personal;if(personal.raceClaims.Contains(token))return item;personal.raceClaims.Add(token);personal.raceCount++;if(!string.IsNullOrEmpty(title)&&!personal.raceTitles.Contains(title))personal.raceTitles.Add(title);
        if(item>=0&&personal.raceCount%10==0&&item<15)item=15;
        if(item>=0&&!personal.raceCollection.Contains(item))personal.raceCollection.Add(item);
        personal.coins=Mathf.Min(999999999,personal.coins+coins);if(item>=0)personal.stock[item]++;personal.Save();
        if(Data!=personal){Data.coins=Mathf.Min(999999999,Data.coins+coins);if(item>=0)Data.stock[item]++;Data.Save();}
        SetMessage("第 "+rank+" 名！ +"+coins+" 金幣 · "+(item>=0?SquishPad.Names[item]+" 已永久收藏":"本場未獲得收藏品"),8);return item;
    }
    void RaceInput(){
        if(Input.GetKeyDown(KeyCode.Escape)){if(Screen==SquishyScreen.Playing)Screen=SquishyScreen.Paused;else CloseOverlay();}
        if(Screen!=SquishyScreen.Playing||Online.RaceFrozen)return;
        if(Online.IsHideSeek){Online.HideInput();return;}
        if(Input.GetMouseButtonDown(0))Online.UseAtCursor();
        if(Input.GetKeyDown(KeyCode.T)&&Online.RaceTool==1)Online.PrankAtCursor();
        if(Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.Home)||Player.transform.position.y<4)Online.RespawnRace();
    }
}
