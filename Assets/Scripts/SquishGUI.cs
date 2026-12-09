using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Resolution-independent Traditional Chinese game UI.</summary>
public static class SquishGUI
{
    static Font font;
    static Dictionary<string, GUIStyle> boxStyles = new Dictionary<string, GUIStyle>();
    static Dictionary<string, GUIStyle> buttonStyles = new Dictionary<string, GUIStyle>();
    static GUIStyle textStyle;
    static float k = 1f;
    static int shopPage, buildPage;
    static bool collectionOpen;
    static readonly Color ink = new Color(.20f,.22f,.34f);
    static readonly Color violet = new Color(.45f,.37f,.70f);
    static readonly Color pink = new Color(.98f,.47f,.65f);
    static readonly Color mint = new Color(.33f,.72f,.64f);
    static readonly Color gold = new Color(1f,.73f,.32f);
    static readonly Color white = new Color(1f,.99f,.97f);
    static readonly Color muted = new Color(.63f,.62f,.72f);

    static void Init()
    {
        if (font != null) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        font = Resources.Load<Font>("Fonts/NotoSansCJKtc-Regular");
#else
        try
        {
            string[] installed = Font.GetOSInstalledFontNames();
            string[] preferences = { "Microsoft JhengHei", "Microsoft YaHei", "Noto Sans CJK TC", "Noto Sans CJK SC", "PingFang TC", "Arial Unicode MS", "SimHei" };
            string chosen = null;
            for(int i=0;i<preferences.Length && chosen==null;i++)
                for(int j=0;j<installed.Length;j++)
                    if(installed[j].IndexOf(preferences[i],StringComparison.OrdinalIgnoreCase)>=0){chosen=installed[j];break;}
            if(chosen!=null)font=Font.CreateDynamicFontFromOSFont(chosen,28);
        }
        catch(Exception ex) { Debug.LogWarning("Chinese font discovery: "+ex.Message); }
#endif
        if(font==null)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textStyle=new GUIStyle(GUI.skin.label) { font=font,alignment=TextAnchor.MiddleLeft,wordWrap=true };
    }
    static Texture2D RoundTexture(Color color)
    {
        const int s=64;
        Texture2D tex=new Texture2D(s,s,TextureFormat.RGBA32,false);
        tex.name="Rounded UI background";
        tex.filterMode=FilterMode.Bilinear;
        Color[] px=new Color[s*s];
        float r=17f;
        for(int y=0;y<s;y++)for(int x=0;x<s;x++)
        {
            float cx=Mathf.Clamp(x+0.5f,r,s-r),cy=Mathf.Clamp(y+0.5f,r,s-r);
            float d=Mathf.Sqrt((x+0.5f-cx)*(x+0.5f-cx)+(y+0.5f-cy)*(y+0.5f-cy));
            float a=1-Mathf.Clamp01((d-r+.7f)/1.6f);
            px[y*s+x]=new Color(color.r,color.g,color.b,color.a*a);
        }
        tex.SetPixels(px);tex.Apply();return tex;
    }
    static string Key(Color c)
    {
        return ColorUtility.ToHtmlStringRGBA(c);
    }
    static GUIStyle CardStyle(Color bg)
    {
        string key=Key(bg);GUIStyle style;
        if(boxStyles.TryGetValue(key,out style))return style;
        style=new GUIStyle(GUI.skin.box);
        style.normal.background=RoundTexture(bg);
        style.border=new RectOffset(18,18,18,18);
        style.padding=new RectOffset(14,14,12,12);
        boxStyles[key]=style;return style;
    }
    static GUIStyle BtnStyle(Color bg)
    {
        string key=Key(bg);GUIStyle style;
        if(buttonStyles.TryGetValue(key,out style))return style;
        style=new GUIStyle(GUI.skin.button);
        style.font=font;style.fontSize=23;style.fontStyle=FontStyle.Bold;
        style.alignment=TextAnchor.MiddleCenter;
        style.border=new RectOffset(18,18,18,18);
        style.normal.background=RoundTexture(bg);
        style.hover.background=RoundTexture(Color.Lerp(bg,Color.white,.13f));
        style.active.background=RoundTexture(Color.Lerp(bg,Color.black,.09f));
        style.normal.textColor=Color.white;
        style.hover.textColor=Color.white;
        style.active.textColor=Color.white;
        style.padding=new RectOffset(10,10,6,6);
        buttonStyles[key]=style;return style;
    }
    static void Card(float x,float y,float w,float h,Color col)
    { GUI.Box(new Rect(x,y,w,h),GUIContent.none,CardStyle(col)); }
    static bool Button(float x,float y,float w,float h,string txt,Color bg,int size=23)
    {
        GUIStyle b=BtnStyle(bg);
        int old=b.fontSize;b.fontSize=size;
        bool clicked=GUI.Button(new Rect(x,y,w,h),txt,b);
        b.fontSize=old;return clicked;
    }
    static void Label(float x,float y,float w,float h,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false)
    {
        GUIStyle s=new GUIStyle(textStyle);
        s.fontSize=size;s.normal.textColor=color;s.alignment=align;
        s.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        GUI.Label(new Rect(x,y,w,h),value,s);
    }
    static void Scrim(float opacity=.58f)
    {
        Color old=GUI.color;GUI.color=new Color(.14f,.15f,.25f,opacity);
        GUI.DrawTexture(new Rect(0,0,1600,900),Texture2D.whiteTexture);
        GUI.color=old;
    }
    static void TopBar(SquishyGame g)
    {
        Card(28,22,398,86,Color.white);
        Label(49,27,354,39,"✦ 一觸即碎",29,Color.black,TextAnchor.MiddleLeft,true);
        Label(52,65,348,25,g.Online.Active ? "多人房間  "+g.Online.Code+"  ·  "+g.Online.Count+" 人 · 真人 "+g.Online.HumanCount+" / AI "+(g.Online.Count-g.Online.HumanCount) : "TOUCH TO CRACK  ·  單人模式",17,Color.black);
        Card(1040,22,531,86,new Color(1f,.99f,.97f,.95f));
        Label(1058,35,248,45,"🪙  "+g.Data.coins.ToString("N0"),29,ink,TextAnchor.MiddleLeft,true);
        Label(1310,33,244,30,"砍樹賺取金幣",19,mint,TextAnchor.MiddleRight,true);
        Label(1310,67,244,26,"已建造  "+g.Pads.Count+"  塊",19,violet,TextAnchor.MiddleRight,true);
    }
    static void BaseHud(SquishyGame g)
    {
        TopBar(g);
        if(g.Screen!=SquishyScreen.Playing)return;
        if(g.IsRacing){RaceHud(g);return;}
        Card(26,177,245,274,new Color(1f,1f,1f,.94f));
        Label(41,190,215,37,"世界指引",23,ink,TextAnchor.MiddleCenter,true);
        Label(43,230,211,64,g.Online.Active&&g.Online.AllowPranks?(g.Online.PrankCooldown>0?"惡作劇冷卻\n"+g.Online.PrankCooldown.ToString("0.0")+" 秒":"指向朋友腳下平台\n按 T 暫時偷走"):"每十層有商店與樹林\n左鍵砍樹／E 購物",19,ink,TextAnchor.MiddleCenter);
        if(Button(41,300,215,58,"建造高塔  [B]",mint,20))g.OpenBuild();
        if(Button(41,370,215,58,"暫停遊戲  [Esc]",new Color(.41f,.52f,.68f),19))g.ShowMenu();
        if(g.Online.Active){Hotbar(g);Card(26,463,245,264,white);if(g.Online.IsHost){if(Button(39,474,219,42,"惡作劇大賽",pink,19))g.Online.StartRace();if(Button(39,523,219,42,"捏捏地板生存戰",mint,18))g.Online.StartParty(1);if(Button(39,572,219,42,"鑰匙逃脫戰",violet,19))g.Online.StartParty(2);if(Button(39,621,219,42,"百變偽裝（躲貓貓）",pink,18))g.Online.StartParty(3);}else Label(40,474,217,133,"房主可開啟四種大賽",18,ink,TextAnchor.MiddleCenter);if(Button(39,670,219,42,"收藏圖鑑",violet,18))collectionOpen=!collectionOpen;}
        else if(Button(39,474,219,48,"收藏圖鑑",violet,20))collectionOpen=!collectionOpen;
        if(!g.Online.Active)
        {Card(350,728,900,65,new Color(.24f,.29f,.43f,.92f));Label(366,737,868,46,g.InteractionHint,23,white,TextAnchor.MiddleCenter,true);}

        Card(1050,469,516,205,new Color(1f,.99f,.97f,.92f));
        Label(1073,480,476,34,"★ 我的捏捏高塔",25,ink,TextAnchor.MiddleLeft,true);
        Label(1075,515,466,34,"已建造 "+g.Pads.Count+" 塊  ·  通關 "+g.Data.clears+" 次",20,violet);
        string timer=g.IsRunning?("挑戰計時 " + g.RunSeconds.ToString("0.0") +" 秒 · 已踩 "+(g.HighestStage+1)+" 塊"):("最佳成績 "+(g.Data.bestTime>0?g.Data.bestTime.ToString("0.0")+" 秒":"尚未通關"));
        Label(1075,548,470,30,timer,18,ink);
        Label(1075,579,471,32,(g.CheckpointFloor>0?"R 回第 "+g.CheckpointFloor+" 層":"R 回基地")+" / Home 回地面",16,muted);
        Label(1075,609,466,26,"★ 探索星星 "+g.StarCount+" / 20 · 已蓋種類 "+g.CollectedKinds+" / "+SquishPad.Names.Length,18,violet);
        Label(1075,638,466,29,g.NextGoal,17,ink);
    }
    public static bool PointerOverHud(SquishyGame g){if(g==null)return true;float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);if(scale<=0)return true;Vector2 raw=Input.mousePosition;Vector2 pt=new Vector2((raw.x-(Screen.width-1600f*scale)*.5f)/scale,(Screen.height-raw.y-(Screen.height-900f*scale)*.5f)/scale);if(g.Screen==SquishyScreen.Building)return new Rect(988,125,582,731).Contains(pt)||new Rect(25,125,310,510).Contains(pt)||new Rect(330,527,327,280).Contains(pt)||new Rect(28,22,398,86).Contains(pt)||new Rect(1040,22,531,86).Contains(pt);if(g.Screen!=SquishyScreen.Playing)return true;if(collectionOpen)return true;if(g.IsRacing)return g.Online.RaceToolIntro||g.Online.HideChoiceOpen||(g.Online.IsHideSeek&&g.Online.HideAmSeeker&&new Rect(22,230,350,305).Contains(pt))||new Rect(28,22,398,86).Contains(pt)||new Rect(1040,22,531,86).Contains(pt)||new Rect(1180,130,390,g.Online.IsHideSeek?682:410).Contains(pt)||new Rect(505,710,590,135).Contains(pt)||new Rect(460,150,680,500).Contains(pt)&&g.Online.RaceFinished;return new Rect(26,463,245,264).Contains(pt)||new Rect(28,22,398,86).Contains(pt)||new Rect(1040,22,531,86).Contains(pt)||new Rect(26,177,245,274).Contains(pt)||new Rect(1050,469,516,205).Contains(pt)||new Rect(350,728,900,65).Contains(pt)||new Rect(350,811,900,66).Contains(pt)||(g.Online.Active&&new Rect(250,690,1100,120).Contains(pt));}
    static void Toast(SquishyGame g)
    {
        if(Time.time>g.MessageUntil||string.IsNullOrEmpty(g.Message))return;
        Card(350,811,900,66,new Color(.24f,.29f,.43f,.88f));
        Label(370,823,858,39,g.Message,21,white,TextAnchor.MiddleCenter,true);
    }
    static void OverlayHeader(string title,string subtitle,float x,float y,float w)
    {
        Label(x+32,y+22,w-110,48,title,35,ink,TextAnchor.MiddleLeft,true);
        Label(x+33,y+72,w-75,30,subtitle,19,muted);
    }
    static bool CloseButton(SquishyGame g,float x,float y)
    { if(Button(x,y,57,52,"×",pink,30)){g.CloseOverlay();return true;}return false; }

    static Texture2D menuArt;
    static Texture2D[] itemIcons;
    static string roomInput="", nickInput="玩家";
    static bool roomPranks=true,roomBuild=true;
    static void MenuBackdrop()
    {
        Card(0,0,1600,900,new Color(.91f,.88f,.98f));
        Card(70,70,310,120,new Color(.96f,.91f,.98f));
        Card(1240,674,300,130,new Color(.96f,.92f,.99f));
        Card(430,37,740,826,new Color(1f,.99f,.98f));
        if(menuArt==null)menuArt=Resources.Load<Texture2D>("UI/MenuFriends");
        if(menuArt!=null)GUI.DrawTexture(new Rect(505,224,590,228),menuArt,ScaleMode.ScaleToFit,true);
        Label(460,70,680,85,"一觸即碎",65,new Color(.38f,.29f,.57f),TextAnchor.MiddleCenter,true);
        Label(460,151,680,36,"TOUCH TO CRACK",25,violet,TextAnchor.MiddleCenter,true);
        Label(460,190,680,34,"自由建造 × 碎裂互動 × 多人派對",21,muted,TextAnchor.MiddleCenter);
    }
    static void Welcome(SquishyGame g)
    {
        MenuBackdrop();
        if(Button(515,465,570,88,"單人遊戲  ▸",new Color(.27f,.56f,.48f),32))g.ShowPlaying();
        if(Button(515,566,570,88,"創建多人房間",new Color(.76f,.37f,.52f),30)){g.Online.ResetStatus();g.ShowRoomMenu(true);}
        if(Button(515,667,570,88,"輸入房號加入",violet,30)){roomInput="";g.Online.ResetStatus();g.ShowRoomMenu(false);}
        Label(465,773,670,58,g.Online.Status,20,muted,TextAnchor.MiddleCenter);
    }
    static void RoomMenu(SquishyGame g,bool create)
    {
        MenuBackdrop();
        Label(505,445,590,52,create?"創建多人房間":"加入好友的房間",32,ink,TextAnchor.MiddleCenter,true);
        GUIStyle field=new GUIStyle(GUI.skin.textField);field.font=font;field.fontSize=24;field.alignment=TextAnchor.MiddleCenter;
        Label(525,498,130,40,"暱稱",20,ink,TextAnchor.MiddleCenter);
        bool enabled=GUI.enabled;GUI.enabled=!g.Online.Busy;
        nickInput=GUI.TextField(new Rect(665,498,410,44),nickInput,16,field);
        if(create){
            if(Button(525,551,270,53,roomPranks?"惡作劇：開啟":"惡作劇：關閉",roomPranks?pink:violet,21))roomPranks=!roomPranks;
            if(Button(805,551,270,53,roomBuild?"訪客可建造":"訪客只參觀",roomBuild?mint:violet,21))roomBuild=!roomBuild;
        }else{
            Label(525,550,135,48,"房號",21,ink,TextAnchor.MiddleCenter);
            string v=GUI.TextField(new Rect(665,550,410,50),roomInput,12,field);roomInput=System.Text.RegularExpressions.Regex.Replace(v.ToUpperInvariant(),"[^A-Z0-9]","");
        }
        if(Button(525,618,550,62,g.Online.Busy?"連線中…":create?"建立線上房間（6 人含 AI）":"加入房間",mint,24))g.Online.Connect(create,roomInput,nickInput,roomPranks,roomBuild);
        if(Button(525,760,550,62,"返回主選單",violet,23))g.ShowWelcome();
        GUI.enabled=enabled;
#if UNITY_EDITOR
        if(!g.Online.CloudLinked&&!g.Online.Busy){
            Label(510,684,580,31,"尚未連結本版本 · 請選擇原本的 Cloud 專案",17,ink,TextAnchor.MiddleCenter);
            if(Button(585,717,430,34,"停止遊戲並開啟 Cloud 設定",violet,17)){
                UnityEditor.SessionState.SetBool("Squish.OpenCloudAfterPlay",true);
                UnityEditor.EditorApplication.isPlaying=false;
            }
        }else
#endif
        Label(510,686,580,69,g.Online.Status,18,ink,TextAnchor.MiddleCenter);
    }
    static void ItemIcon(int id,Rect area)
    {
        if(itemIcons==null)itemIcons=new Texture2D[SquishPad.Names.Length];
        if(itemIcons[id]==null&&SquishThumbnails.Images!=null)itemIcons[id]=SquishThumbnails.Images[id];
        if(itemIcons[id]==null)itemIcons[id]=Resources.Load<Texture2D>("UI/Item"+id);
        if(itemIcons[id]!=null)GUI.DrawTexture(area,itemIcons[id],ScaleMode.ScaleToFit,true);
    }
    private static void Shop(SquishyGame g)
    {
        Scrim(.35f);
        Card(210,55,1180,790,new Color(1f,.99f,.97f,.985f));
        OverlayHeader("軟軟選物店",(g.ShopFloor==0?"地面商店":"第 "+g.ShopFloor+" 層商店")+" · 金幣 "+g.Data.coins.ToString("N0"),210,55,1180);
        if(CloseButton(g,1307,75))return;
        if(Button(1005,118,157,43,"上一頁",violet,18))shopPage=0;
        if(Button(1175,118,157,43,"下一頁",violet,18))shopPage=1;
        for(int i=shopPage*10;i<Mathf.Min((shopPage+1)*10,SquishPad.Names.Length);i++)
        {
            int n=i-shopPage*10; int row=n/2,col=n%2;
            float x=237+col*564, y=177+row*121;
            Card(x,y,548,113,new Color(.95f,.93f,.99f,.98f));
            ItemIcon(i,new Rect(x+8,y+14,73,78));
            Label(x+84,y+7,300,33,SquishPad.Names[i],23,ink,TextAnchor.MiddleLeft,true);
            Label(x+84,y+39,300,27,SquishPad.Descriptions[i],17,ink);
            Label(x+84,y+71,240,27,"庫存 "+g.Data.stock[i]+" 個",18,violet,TextAnchor.MiddleLeft,true);
            if(i>=15){Label(x+365,y+30,171,60,"競賽限定",20,violet,TextAnchor.MiddleCenter,true);continue;}
            if(Button(x+365,y+32,171,58,g.CanBuy(i)?SquishPad.Prices[i]+" 金幣":"第 "+SquishyGame.UnlockFloor(i)+" 層解鎖",g.CanBuy(i)&&g.Data.coins>=SquishPad.Prices[i]?violet:new Color(.47f,.49f,.56f),18))g.Buy(i);
        }
        string status=Time.time<g.MessageUntil?g.Message:"砍樹、完成競賽可獲得金幣。";
        Label(238,788,1120,39,status,19,ink,TextAnchor.MiddleCenter,true);
    }
    private static void Workshop(SquishyGame g)
    {
        Scrim();
        Card(365,139,870,635,new Color(1f,.99f,.97f,.985f));
        OverlayHeader("🍮 捏捏工坊","休息一下，捏壓軟綿綿的玩具，聽聽舒壓聲。",365,139,870);
        if(CloseButton(g,1152,159))return;
        Card(489,269,623,293,new Color(.97f,.88f,.93f,.96f));
        Label(570,275,457,75,"꒰  軟 軟  ꒱",48,pink,TextAnchor.MiddleCenter,true);
        Label(548,359,505,45,"自由試捏 · 不消耗金幣",26,ink,TextAnchor.MiddleCenter,true);
        Label(564,413,474,49,"讓小玩具慢慢回彈～",22,muted,TextAnchor.MiddleCenter);
        if(g.WorkCooldownRemaining>0)
        {
            Label(599,486,397,42,"回彈中... "+g.WorkCooldownRemaining.ToString("0.0")+" 秒",23,violet,TextAnchor.MiddleCenter,true);
        }
        else if(Button(537,487,528,63,"✦  捏一下！",pink,30))g.Squeeze();
        if(Button(565,628,465,68,"離開工坊，回到自由世界",mint,23))g.CloseOverlay();
        Label(495,713,617,29,"每 0.55 秒可捏一次；這不是線上付費或真實貨幣。",17,muted,TextAnchor.MiddleCenter);
    }
    private static void Build(SquishyGame g)
    {
        // Narrow right side panel deliberately leaves the 3D tower visible for visual placement.
        Card(988,125,582,731,new Color(1f,.99f,.97f,.98f));
        OverlayHeader("🏗  我的捏捏高塔","地板／大型牆壁 · 拖曳旋轉鏡頭",988,125,582);
        if(CloseButton(g,1494,144))return;
        if(Button(1008,227,172,57,"自由建造",!g.WallMode&&g.IsFreeBuild?pink:new Color(.64f,.66f,.75f),19))g.SwitchBuildMode(true);
        if(Button(1186,227,172,57,"自動加蓋",!g.WallMode&&!g.IsFreeBuild?mint:new Color(.64f,.66f,.75f),19))g.SwitchBuildMode(false);
        if(Button(1364,227,180,57,"大型牆壁",g.WallMode?pink:violet,19))g.OpenWalls();
        if(g.WallMode){WallPanel(g);return;}
        Label(1015,304,260,30,"選擇捏捏樂地板",19,ink,TextAnchor.MiddleLeft,true);
        if(Button(1275,298,125,40,"上一頁",violet,17))buildPage=0;
        if(Button(1410,298,125,40,"下一頁",violet,17))buildPage=1;
        for(int i=buildPage*10;i<Mathf.Min((buildPage+1)*10,SquishPad.Names.Length);i++)
        {
            int n=i-buildPage*10;float x=1008+(n%2)*268, y=345+(n/2)*70;
            Color bg=(g.SelectedKind==i)?violet:new Color(.45f,.49f,.59f);
            if(Button(x,y,260,62,"       "+SquishPad.Names[i]+"\n       庫存 "+g.Data.stock[i]+" 個",bg,18))g.Select(i);
            ItemIcon(i,new Rect(x+6,y+5,54,52));
        }
        Card(1011,719,527,117,new Color(.93f,.90f,1f,.98f));
        if(g.IsFreeBuild)
        {
            Label(1023,725,500,29,g.CanPlacePreview?(g.PreviewFar?"可放置 · 距離較遠，注意跳不過去":"可放置 · G 放置") : "不可放置 · 庫存不足／重疊／超出範圍",18,g.CanPlacePreview?mint:pink,TextAnchor.MiddleCenter,true);
            if(Button(1025,760,499,61,"放置這塊捏捏樂地板",pink,22))g.PlaceOne(true);
        }
        else
        {
            Label(1019,725,508,27,"自動鋪設可跳躍的高塔路線",18,ink,TextAnchor.MiddleCenter,true);
            if(Button(1023,758,246,65,"＋1 層",mint,23))g.PlaceOne(false);
            if(Button(1277,758,247,65,"＋3 層",violet,23))g.BuildAutoThree();
        }
        // Free mode extra directional controls allow mouse-only building.
        if(g.IsFreeBuild)
        {
            Card(25,125,310,505,new Color(1f,.99f,.97f,.94f));
            Label(39,137,281,39,"自由放置工具",24,ink,TextAnchor.MiddleCenter,true);
            Label(39,180,281,30,"起點：第 "+(g.BuildAnchor+1)+" 塊平台",19,ink,TextAnchor.MiddleCenter,true);
            if(Button(39,215,130,44,"上一塊",violet,19))g.ChangeAnchor(-1);
            if(Button(179,215,130,44,"下一塊",violet,19))g.ChangeAnchor(1);
            Label(39,267,281,29,"高度差 "+g.BuildHeight.ToString("0.00"),19,ink,TextAnchor.MiddleCenter,true);
            if(Button(39,300,130,44,"降低",mint,19))g.ChangeHeight(-.25f);
            if(Button(179,300,130,44,"升高",pink,19))g.ChangeHeight(.25f);
            Label(39,350,281,28,"旋轉 "+g.BuildYaw.ToString("0")+"°",19,ink,TextAnchor.MiddleCenter,true);
            if(Button(39,382,130,44,"↶ 15°",violet,19))g.RotatePreview(-15);
            if(Button(179,382,130,44,"↷ 15°",violet,19))g.RotatePreview(15);
            Label(40,436,277,177,"Alt＋左鍵：選取已有平台\nShift＋左鍵：移動預覽\n方向鍵：依視角移動\nPgUp/PgDn：高度\nQ/E：旋轉・G：放置\n右鍵拖曳：旋轉視角",19,ink);
            if(Button(405,665,76,65,"←",violet,25))g.ShiftPreview(-.5f,0);
            if(Button(488,665,76,65,"→",violet,25))g.ShiftPreview(.5f,0);
            if(Button(446,593,76,65,"↑",pink,25))g.ShiftPreview(0,.5f);
            if(Button(446,736,76,65,"↓",mint,25))g.ShiftPreview(0,-.5f);
            Card(330,527,327,51,new Color(.19f,.24f,.36f,.84f));
            Label(337,535,313,33,"方向鍵：依鏡頭方向移動",18,white,TextAnchor.MiddleCenter,true);
        }
    }
    private static void WallPanel(SquishyGame g)
    {
        Label(1015,298,510,44,"大型彩色牆壁 · 35 金幣 / 面",24,ink,TextAnchor.MiddleCenter,true);
        if(Button(1013,350,100,46,"− 樓層",violet,19))g.ChangeWallFloor(-1);
        Label(1120,350,304,46,"第 "+g.WallFloor+" / "+g.Pads.Count+" 層",24,ink,TextAnchor.MiddleCenter,true);
        if(Button(1430,350,111,46,"＋ 樓層",violet,19))g.ChangeWallFloor(1);
        if(Button(1013,408,260,54,"左側牆壁",g.WallSide<0?pink:violet,20))g.SetWallSide(-1);
        if(Button(1281,408,260,54,"右側牆壁",g.WallSide>0?pink:violet,20))g.SetWallSide(1);
        for(int i=0;i<SquishyGame.WallColorNames.Length;i++){float x=1013+(i%2)*267,y=475+(i/2)*46;string name=SquishyGame.WallColorNames[i];if(!g.WallColorUnlocked(i))name+=" · "+(i==5?"3 星":"8 星");if(Button(x,y,260,41,name,g.WallColor==i?pink:g.WallColorUnlocked(i)?violet:new Color(.49f,.51f,.58f),17))g.SetWallColor(i);}
        Label(1012,654,530,25,"寬 "+g.WallWidth+" ・高 "+g.WallHeight+" ・厚 "+g.WallThickness.ToString("0.0"),18,ink,TextAnchor.MiddleCenter,true);
        float wx=GUI.HorizontalSlider(new Rect(1018,683,160,26),g.WallWidth,8,40);float hy=GUI.HorizontalSlider(new Rect(1194,683,160,26),g.WallHeight,6,30);float th=GUI.HorizontalSlider(new Rect(1370,683,160,26),g.WallThickness,.5f,2f);
        if(Mathf.Abs(wx-g.WallWidth)>.001f||Mathf.Abs(hy-g.WallHeight)>.001f||Mathf.Abs(th-g.WallThickness)>.001f)g.ResizeWall(wx,hy,th);
        if(g.HasWall){if(Button(1013,719,528,62,"拆除這面牆（退回 35 金幣）",violet,22))g.RemoveWall();}
        else if(Button(1013,719,528,62,"放置大型牆壁 [G]",pink,24))g.PlaceWall();
        Label(1016,790,520,40,"裝飾大牆不阻擋補給站或跑酷路線",17,muted,TextAnchor.MiddleCenter);
        Card(290,745,630,58,new Color(.19f,.24f,.36f,.84f));Label(302,752,606,43,"拖曳空白處轉動視角 · C 重設鏡頭",21,white,TextAnchor.MiddleCenter,true);
        if(Time.time<g.MessageUntil)Label(290,812,630,48,g.Message,21,white,TextAnchor.MiddleCenter,true);
    }
    private static void Pause(SquishyGame g)
    {
        Scrim(.57f);
        Card(518,95,575,729,new Color(1f,.99f,.97f,.985f));
        Label(555,121,503,65,"⏸  休息一下",40,ink,TextAnchor.MiddleCenter,true);
        Label(559,185,498,47,"高塔還在這裡等你，不會消失。",22,muted,TextAnchor.MiddleCenter);
        if(Button(595,253,419,66,"▶  繼續遊玩",pink,26))g.CloseOverlay();
        if(Button(595,331,419,63,"🏠  返回補給站",mint,24)){g.TeleportToCheckpoint();g.CloseOverlay();}
        if(Button(595,409,419,63,"👕  更換角色配色",violet,22))g.NextOutfit();
        if(Button(595,487,419,63,"☀  畫面亮度："+SquishWorld.LightingName,new Color(.38f,.55f,.68f),22))SquishWorld.NextLighting();
        if(Button(595,565,419,63,"🎧  捏捏音效："+SquishSfx.VolumeLabel,new Color(.48f,.65f,.63f),22))SquishSfx.NextVolume();
        if(Button(595,638,419,54,g.Online.Active?"離開房間 / 返回主選單":"返回主選單",violet,22))g.ShowWelcome();
        if(g.Online.Active){
            if(Button(595,702,419,50,"複製房號："+g.Online.Code,violet,22))GUIUtility.systemCopyBuffer=g.Online.Code;
            if(g.Online.IsHost){
                if(Button(595,759,202,48,g.Online.AllowPranks?"惡作劇：開":"惡作劇：關",pink,19))g.Online.TogglePranks();
                if(Button(808,759,206,48,g.Online.AllowBuild?"訪客建造：開":"訪客建造：關",mint,19))g.Online.ToggleBuild();
            }
        }else if(Button(595,702,419,65,"清除存檔（需再次確認）",new Color(.62f,.63f,.68f),19))g.AskReset();
    }
    private static void Victory(SquishyGame g)
    {
        Scrim(.54f);
        Card(410,177,774,543,new Color(1f,.99f,.97f,.985f));
        Label(439,214,714,82,"🏆  高塔挑戰完成！",42,pink,TextAnchor.MiddleCenter,true);
        Label(468,306,658,56,"成功踩遍所有捏捏平台",28,ink,TextAnchor.MiddleCenter,true);
        Label(489,365,618,49,"這次用時 "+g.RunSeconds.ToString("0.0")+" 秒",28,violet,TextAnchor.MiddleCenter,true);
        Label(482,421,625,33,"最佳紀錄 "+g.Data.bestTime.ToString("0.0")+" 秒  ·  通關 "+g.Data.clears+" 次",21,ink,TextAnchor.MiddleCenter);
        Label(480,473,626,45,"已記錄通關成績！繼續建造，或走到補給站。",22,muted,TextAnchor.MiddleCenter);
        if(Button(503,570,588,80,"✨  留在頂端，繼續建造",mint,26))
        {
            g.CloseOverlay();
        }
    }
    private static void ResetConfirm(SquishyGame g)
    {
        Scrim(.64f);
        Card(469,240,661,402,new Color(1f,.99f,.97f,.99f));
        Label(494,272,620,62,"真的要重設進度嗎？",37,ink,TextAnchor.MiddleCenter,true);
        Label(514,356,567,88,"金幣、庫存、已建造高塔和最佳紀錄\n都會恢復初始值，這個操作無法復原。",22,muted,TextAnchor.MiddleCenter);
        if(Button(503,515,278,70,"保留進度",mint,23))g.CloseOverlay();
        if(Button(791,515,290,70,"確定全部重設",pink,23))g.ClearProgress();
    }
    public static void Draw(SquishyGame g)
    {
        Init();
        Matrix4x4 original=GUI.matrix;
        float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        // Correct for wide Game view windows without distorting the HUD.
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600f*scale)*.5f,(Screen.height-900f*scale)*.5f,0),Quaternion.identity,new Vector3(scale,scale,1));
        GUI.depth=0;
        if(g.Screen==SquishyScreen.Playing&&g.Online.Active){if(g.IsRacing&&!g.Online.RaceToolIntro&&!g.Online.RaceFinished)BreakingLabels(g,scale);Names(g,scale);}
        if(!g.IsMainMenu)BaseHud(g);
        switch(g.Screen)
        {
            case SquishyScreen.Welcome: Welcome(g);break;
            case SquishyScreen.CreateRoom: RoomMenu(g,true);break;
            case SquishyScreen.JoinRoom: RoomMenu(g,false);break;
            case SquishyScreen.Shop: Shop(g);break;
            case SquishyScreen.PrankShop: PrankShop(g);break;
            case SquishyScreen.Workshop: Workshop(g);break;
            case SquishyScreen.Building: Build(g);break;
            case SquishyScreen.Paused: Pause(g);break;
            case SquishyScreen.Victory: Victory(g);break;
            case SquishyScreen.ResetConfirm: ResetConfirm(g);break;
        }
        if(g.Screen==SquishyScreen.Playing||g.Screen==SquishyScreen.Building&&!g.WallMode)Toast(g);
        if(collectionOpen&&g.Screen==SquishyScreen.Playing&&!g.IsRacing)Collection(g);else if(g.Screen!=SquishyScreen.Playing)collectionOpen=false;else if(g.IsMainMenu||g.IsRacing)collectionOpen=false;
        GUI.matrix=original;
    }
    static void Names(SquishyGame g,float scale){
        if(Camera.main==null||scale<=0)return;
        g.Online.DrawNames((p,n,bot,tool)=>{
            Vector3 sp=Camera.main.WorldToScreenPoint(p);if(sp.z<.1f||sp.z>45f)return;
            float x=(sp.x-(Screen.width-1600f*scale)*.5f)/scale;
            float y=(Screen.height-sp.y-(Screen.height-900f*scale)*.5f)/scale;
            if(x<70||x>1530||y<35||y>850)return;
            if(g.IsRacing&&g.Online.PartyMode!=2){int sep=tool.IndexOf(" · ",StringComparison.Ordinal);if(sep>=0){string rank=tool.Substring(0,sep);tool=tool.Substring(sep+3);Card(x-82,y-59,164,27,rank.Contains("第 1 名")?new Color(1f,.83f,.39f):rank.Contains("第 2 名")?new Color(.85f,.88f,.92f):rank.Contains("第 3 名")?new Color(.86f,.65f,.46f):new Color(.94f,.90f,.98f));Label(x-80,y-59,160,27,rank,19,ink,TextAnchor.MiddleCenter,true);}}
            Card(x-100,y-28,200,55,new Color(1f,.99f,.98f,.92f));
            Label(x-95,y-28,190,30,n,20,bot?new Color(.75f,.15f,.20f):new Color(.08f,.52f,.24f),TextAnchor.MiddleCenter,true);
            Label(x-95,y+1,190,23,tool,15,g.Online.PartyMode==2?(tool.StartsWith("鬼")?new Color(.80f,.20f,.26f):new Color(.10f,.52f,.40f)):ink,TextAnchor.MiddleCenter,true);
        });
    }
    static void Hotbar(SquishyGame g){
        Card(250,694,1100,100,new Color(.16f,.19f,.30f,.92f));
        for(int i=0;i<11;i++){
            float x=260+i*98;float cd=g.Online.Cooldown(i);string key=i==10?"點選":i==9?"0":(i+1).ToString();
            string stock=i<2?"∞":g.Online.Stock(i).ToString();
            string line=cd>0?cd.ToString("0.0")+"s":stock;
            Color c=g.Online.Equipped==i?new Color(.35f,.63f,.53f):new Color(.38f,.34f,.54f);
            if(Button(x,707,92,72,key+"\n"+SquishPrankArt.Names[i]+"\n"+line,c,15))g.Online.Equip(i);
        }
        Label(265,789,1070,25,g.InteractionHint+" · 1–0 / 點選道具 · 左鍵使用",17,white,TextAnchor.MiddleCenter,true);
    }
    static void PrankShop(SquishyGame g){
        Scrim(.35f);Card(220,54,1160,790,new Color(1f,.99f,.97f,.985f));
        OverlayHeader("惡作劇專賣店","金幣 "+g.Data.coins+" · 安全區禁止攻擊 · 買入後裝備使用",220,54,1160);
        if(CloseButton(g,1300,76))return;
        for(int i=2;i<=10;i++){
            int index=i-2;float x=250+(index%3)*370,y=175+(index/3)*195;
            Card(x,y,350,178,new Color(.94f,.91f,.98f));
            Label(x+15,y+9,320,36,SquishPrankArt.Names[i],25,ink,TextAnchor.MiddleCenter,true);
            Label(x+12,y+50,326,46,SquishPrankArt.Description[i],18,ink,TextAnchor.MiddleCenter);
            Label(x+15,y+94,320,26,"庫存 "+g.Online.Stock(i)+" · CD "+SquishPrankArt.Cooldowns[i]+" 秒",17,violet,TextAnchor.MiddleCenter);
            if(Button(x+65,y+125,220,41,SquishPrankArt.Prices[i]+" 金幣",g.Data.coins>=SquishPrankArt.Prices[i]?mint:muted,19))g.Online.BuyTool(i);
        }
        Label(250,779,1100,40,Time.time<g.MessageUntil?g.Message:"捏捏神偷免費，其他道具每次使用消耗 1 個。",19,ink,TextAnchor.MiddleCenter,true);
    }

    static void FlatRaceBar(Rect r,float progress,Color fill){Color old=GUI.color;GUI.color=new Color(.87f,.84f,.94f);GUI.DrawTexture(r,Texture2D.whiteTexture);r.width*=Mathf.Clamp01(progress);GUI.color=fill;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    static readonly string[] raceToolHow={"", "瞄準對手腳下的地板，按左鍵或 T。", "將滑鼠移到附近對手身上，按左鍵擊飛。", "瞄準前方地板，按左鍵放置香蕉皮。", "瞄準附近對手，按左鍵讓對方飄起。", "瞄準附近對手，按左鍵凍結對方。", "瞄準附近對手，按左鍵縮小對方。", "瞄準附近對手，按左鍵反轉對方方向。", "瞄準附近對手，按左鍵交換位置。", "瞄準附近對手或在自己附近按左鍵引爆。", "按左鍵為自己開啟防護泡泡。"};
    static void BreakingLabels(SquishyGame g,float scale){
        var cam=Camera.main;if(cam==null||scale<=0)return;
        g.Online.DrawBreakingPads((pos,sec)=>{Vector3 sp=cam.WorldToScreenPoint(pos);if(sp.z<.1f||sp.z>18f)return;
            float x=(sp.x-(Screen.width-1600f*scale)*.5f)/scale;float y=(Screen.height-sp.y-(Screen.height-900f*scale)*.5f)/scale;
            if(x<50||x>1550||y<110||y>780)return;
            Card(x-48,y-18,96,34,new Color(.63f,.26f,.30f,.94f));Label(x-48,y-18,96,34,"碎裂 "+sec.ToString("0.0"),17,white,TextAnchor.MiddleCenter,true);
        });
    }
    static void RaceToolIcon(int tool,Rect rect){var icons=SquishThumbnails.ToolImages;if(icons!=null&&tool>=1&&tool<icons.Length&&icons[tool]!=null)GUI.DrawTexture(rect,icons[tool],ScaleMode.ScaleToFit,true);else Label(rect.x,rect.y,rect.width,rect.height,"✦",52,violet,TextAnchor.MiddleCenter,true);}
    static void RaceAbility(SquishyGame g){
        int tool=Mathf.Clamp(g.Online.RaceTool,1,10);float cd=g.Online.Cooldown(tool);
        Card(505,710,590,105,new Color(.16f,.19f,.30f,.94f));
        Card(517,720,84,84,new Color(.93f,.88f,.99f));RaceToolIcon(tool,new Rect(521,724,76,76));
        Label(619,718,454,40,"專屬道具 · "+SquishPrankArt.Names[tool],24,white,TextAnchor.MiddleLeft,true);
        Label(619,760,454,35,g.Online.PartyMode==1&&g.Online.MySurvivalOut?"已淘汰 · 觀戰中":!g.Online.AllowPranks?"本房間已關閉惡作劇":cd>0?"冷卻中 "+cd.ToString("0.0")+" 秒":"左鍵使用 · 已就緒",20,cd>0?new Color(1f,.79f,.48f):new Color(.65f,.95f,.82f),TextAnchor.MiddleLeft,true);
        Label(505,821,590,29,g.Online.PartyMode==1?"WASD / Space · 3 秒碎裂不再生 · 掉出底層淘汰":"WASD 移動 · Space 跳躍 · 脆皮踩破倒數 3 秒",16,white,TextAnchor.MiddleCenter,true);
    }
    static void RaceIntroCard(SquishyGame g){
        float left=g.Online.RaceCountdown;int tool=Mathf.Clamp(g.Online.RaceTool,1,10);
        float elapsed=10f-left;float reveal=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.6f));
        Scrim(.60f);float y=120+(1-reveal)*90;
        Card(485,y,630,650,new Color(1f,.99f,.97f));Card(505,y+20,590,86,new Color(.87f,.82f,.97f));
        Label(520,y+26,560,67,g.Online.PartyMode==1?"生存戰 · 專屬道具":"本場專屬惡作劇",33,violet,TextAnchor.MiddleCenter,true);
        Card(650,y+125,300,245,new Color(.96f,.90f,.96f));
        RaceToolIcon(tool,new Rect(680,y+130,240,230));
        Label(510,y+378,580,58,SquishPrankArt.Names[tool],42,ink,TextAnchor.MiddleCenter,true);
        Label(525,y+439,550,54,SquishPrankArt.Description[tool]+" · CD "+SquishPrankArt.Cooldowns[tool]+" 秒",23,violet,TextAnchor.MiddleCenter,true);
        Label(540,y+496,520,66,raceToolHow[tool],23,ink,TextAnchor.MiddleCenter);
        Label(530,y+563,540,40,g.Online.PartyMode==1?"三層地板 · 踩後 3 秒永久碎裂 · 最後存活獲勝":g.Online.AllowPranks?"本場只使用這一種道具，冷卻後可再使用":"本房間惡作劇已關閉",19,ink,TextAnchor.MiddleCenter);
        FlatRaceBar(new Rect(540,y+607,520,9),left/10f,mint);
        Label(540,y+618,520,28,"比賽開始倒數  "+Mathf.CeilToInt(left)+" 秒",22,violet,TextAnchor.MiddleCenter,true);
    }
    static void GameRulesCard(SquishyGame g){
        var o=g.Online; int mode=o.PartyMode;
        float left=Mathf.Clamp(o.RaceCountdown-10f,0f,10f);
        string[] headings={"01  跑到終點", "01  保持移動", "01  注意你的身分", "01  變身與偽裝"};
        string[] first={"沿著捏捏賽道前進，最先抵達終點的人獲勝。", "三層捏捏地板，踩到後 3 秒碎裂，本場不再恢復。", "一人為獵捕者，其他人各自收集 4 把鑰匙，鑰匙不會被他人搶走。", "一名尋找者、五名躲藏者。30 秒內躲藏者偽裝，尋找者記憶原始地圖。"};
        string[] second={"每人隨機一種道具，滑鼠左鍵使用，冷卻後可再用。", "掉到下一層仍可繼續，掉出最底層則淘汰。最後存活者獲勝。", "綠色加速區幫助逃跑；獵捕者定時爆發。被抓即淘汰，不能再收集鑰匙。", "搜尋滿 60 秒，躲藏者三選一變身並換藏身處。尋找者左鍵或 E 檢查，1–4 使用搜尋技能。"};
        string[] third={"100 秒內抵達終點；脆皮地板踩後 3 秒消失，稍後恢復。", "120 秒生存挑戰；善用專屬道具干擾對手。", "120 秒內集齊鑰匙並到 EXIT，最快逃脫者獲得稀有脆皮捏捏；無人逃脫則獵捕者獲勝。", "150 秒搜尋；躲到最後獲勝。被找到後協助搜尋；找齊所有人則初始尋找者勝。"};
        Scrim(.66f);Card(360,95,880,710,white);
        Card(380,115,840,110,new Color(.89f,.84f,.97f));
        Label(400,124,800,55,o.PartyTitle,40,ink,TextAnchor.MiddleCenter,true);
        Label(400,180,800,32,"遊戲玩法  ·  6 人含 AI",23,ink,TextAnchor.MiddleCenter);
        string[] titles={headings[mode],"02  遊戲技巧","03  獲勝條件與時間"};
        string[] bodies={first[mode],second[mode],third[mode]};
        for(int i=0;i<3;i++){float y=245+i*125;Card(390,y,820,112,new Color(.95f,.92f,.98f));Label(415,y+8,770,30,titles[i],24,ink,TextAnchor.MiddleLeft,true);Label(415,y+40,770,65,bodies[i],23,Color.black);}
        Label(400,630,800,48,mode==3?"WASD 移動 / 右鍵視角 / 左鍵或 E 檢查 / Q 變身 / F 挑釁":mode==2?"WASD 移動 / Shift 衝刺 / 滑鼠直接轉視角 / Esc 選單":"WASD 移動  /  Space 跳躍  /  Shift 衝刺",24,Color.black,TextAnchor.MiddleCenter,true);
        Label(400,682,800,38,(mode>=2?"即將顯示本場身分":"即將揭曉本場專屬道具")+"  ·  "+Mathf.CeilToInt(left)+" 秒",24,violet,TextAnchor.MiddleCenter,true);
        FlatRaceBar(new Rect(410,735,780,10),left/10f,mint);
        Label(400,755,800,30,"閱讀期間所有玩家暫停移動，比賽計時尚未開始",18,Color.black,TextAnchor.MiddleCenter);
    }
    static void QuickRoundCard(SquishyGame g){
        var o=g.Online;Scrim(.32f);Card(510,265,580,330,white);
        Label(530,280,540,42,"下一局 · "+o.PartyTitle,28,ink,TextAnchor.MiddleCenter,true);
        if(o.PartyMode<2){int tool=Mathf.Clamp(o.RaceTool,1,10);RaceToolIcon(tool,new Rect(550,347,105,105));Label(665,340,400,45,SquishPrankArt.Names[tool],30,violet,TextAnchor.MiddleLeft,true);Label(665,386,390,68,raceToolHow[tool],19,ink,TextAnchor.MiddleLeft);}
        else {Label(530,345,540,60,o.MyPartyRole,30,violet,TextAnchor.MiddleCenter,true);if(o.IsHideSeek||o.PartyMode==2)Label(530,409,540,35,o.IsHideSeek?o.HideMapName:o.EscapeMapName,22,ink,TextAnchor.MiddleCenter);}
        Label(530,472,540,65,"開始倒數  "+Mathf.CeilToInt(o.RaceCountdown),37,ink,TextAnchor.MiddleCenter,true);FlatRaceBar(new Rect(550,557,500,8),o.RaceCountdown/3f,mint);
    }
    static void RaceHud(SquishyGame g){
        var online=g.Online;float rankY=online.IsHideSeek?402:130;Card(1180,rankY,390,410,white);
        Label(1196,rankY+13,358,35,online.PartyTitle,25,ink,TextAnchor.MiddleCenter,true);
        Label(1196,rankY+55,358,35,online.RaceFinished?"比賽結束":online.RaceCountdown>0?"準備 "+Mathf.CeilToInt(online.RaceCountdown):online.IsHideSeek?(online.HidePreparing?"躲藏倒數 "+Mathf.CeilToInt(online.HideTime)+" 秒":"搜尋倒數 "+Mathf.CeilToInt(online.RaceRemaining)+" 秒"):"剩餘 "+Mathf.CeilToInt(online.RaceRemaining)+" 秒 · 第 "+online.MyRank+" 名",24,violet,TextAnchor.MiddleCenter,true);
        for(int i=0;i<online.Standings.Count&&i<6;i++){var r=online.Standings[i];float y=rankY+100+i*47;Label(1197,y,200,24,r.rank+". "+r.name+(r.bot?" [AI]":""),18,r.bot?new Color(.75f,.15f,.20f):new Color(.08f,.52f,.24f),TextAnchor.MiddleLeft,true);Label(1399,y,151,24,online.PartyMode!=0?online.PartyRowText(r):r.finished?"完成 "+r.finish.ToString("0.0")+"秒":r.step+" / 20",16,ink,TextAnchor.MiddleRight);FlatRaceBar(new Rect(1203,y+27,344,5),online.PartyMode!=0?online.PartyRowBar(r):r.finished?1f:Mathf.Clamp01(r.score/20f),r.rank==1?gold:mint);Label(1203,y+32,344,15,online.PartyMode==3?(r.firstGhost?"找到 "+r.catches+" 人":""):online.PartyMode==2?"抓到 "+r.catches+" 人":"惡作劇 "+r.pranks,12,muted,TextAnchor.MiddleRight);}
        if(online.IsHideSeek){HideMapHud(g);HideHud(g);}
        else if(online.PartyMode==2){Card(505,710,590,105,new Color(.16f,.19f,.30f,.94f));Label(520,720,560,40,online.MyPartyRole+" · "+online.EscapeMapName,25,white,TextAnchor.MiddleCenter,true);Label(520,763,560,35,online.EscapeObjective,19,white,TextAnchor.MiddleCenter);
            if(!online.RaceToolIntro&&!online.RaceFinished){Card(480,115,640,82,new Color(.16f,.19f,.30f,.94f));Label(492,122,616,35,online.TagFrenzy?"追捕爆發！鬼加速 · 剩 "+Mathf.CeilToInt(online.TagEventTime)+" 秒":"下次追捕爆發  "+Mathf.CeilToInt(online.TagEventTime)+" 秒",23,online.TagFrenzy?new Color(1f,.65f,.55f):white,TextAnchor.MiddleCenter,true);Label(492,158,616,30,(online.MyTagBoost?"逃跑加速中！  ·  ":"綠色加速區（2.5 秒加速） · ")+Mathf.CeilToInt(online.TagZoneTime)+" 秒換位",18,new Color(.65f,.95f,.82f),TextAnchor.MiddleCenter);}
}
        else RaceAbility(g);
        if(online.RaceToolIntro){if(online.QuickRound)QuickRoundCard(g);else if(online.RaceCountdown>10f)GameRulesCard(g);else if(online.IsHideSeek)HideRoleCard(g);else if(online.PartyMode==2){Scrim(.6f);Card(485,180,630,470,white);Label(510,215,580,65,"捏捏鑰匙逃脫戰",40,violet,TextAnchor.MiddleCenter,true);Label(510,300,580,65,online.MyPartyRole,32,ink,TextAnchor.MiddleCenter,true);Label(530,386,540,115,"各自收集 4 把鑰匙，再前往 EXIT。\n被抓即淘汰；最快逃脫者獲得收藏品。\n本場："+online.EscapeMapName+" · 120 秒",23,ink,TextAnchor.MiddleCenter);Label(510,550,580,60,"開始倒數 "+Mathf.CeilToInt(online.RaceCountdown)+" 秒",28,violet,TextAnchor.MiddleCenter,true);}else RaceIntroCard(g); }
        if(online.RaceFinished){Card(450,150,680,500,white);Label(470,162,640,52,"比賽結算 · 已保存個人獎勵",32,violet,TextAnchor.MiddleCenter,true);for(int i=0;i<online.Standings.Count&&i<6;i++){var r=online.Standings[i];Label(473,229+i*49,632,46,r.rank+". "+r.name+"   "+(r.bot?"AI  ·  ":r.coins+" 金幣   ")+(r.item>=0&&r.item<SquishPad.Names.Length?SquishPad.Names[r.item]:"—"),21,r.bot?new Color(.75f,.15f,.20f):ink,TextAnchor.MiddleLeft,true);}Label(475,535,630,37,online.IsHost?"選擇再玩一場或返回自由世界 · 本場獎勵已結算":"等待房主選擇再玩一場或返回自由世界 · Esc 可離房",18,ink,TextAnchor.MiddleCenter);if(online.IsHost){if(Button(478,582,308,50,"再玩一場  ↻",pink,22))online.ReplayParty();if(Button(800,582,308,50,"返回紓壓世界",mint,22))online.ExitRace();}}
    }
    static void HideHud(SquishyGame g){
        var o=g.Online;
        Card(505,710,590,112,new Color(.16f,.19f,.30f,.96f));
        Label(520,717,560,36,o.MyPartyRole+" · "+o.HideMapName,25,white,TextAnchor.MiddleCenter,true);
        string tip=o.HideAmFound?"已被找到，請等待其他玩家。":o.HideAmSeeker?(o.HideActionCooldown>0?"檢查冷卻 "+o.HideActionCooldown.ToString("0.0")+" 秒":"左鍵檢查 · E 近距離檢查"):(o.HidePreparing?"找一個自然的位置 · Q 換造型":o.HideMustMove?"換藏身處！還需移動約 "+o.HideMoveDistance.ToString("0.0")+" 公尺":"F 發出捏捏聲 · 搜尋滿 60 秒變身");
        Label(520,755,560,34,tip,20,white,TextAnchor.MiddleCenter);
        Label(520,787,560,25,"WASD 移動 · 右鍵視角 · 小地圖追蹤 · Esc 暫停",16,white,TextAnchor.MiddleCenter);
        if(o.HideChoiceOpen)HideChoiceCard(g);
        if(o.HideAmSeeker&&!o.HidePreparing&&!o.RaceToolIntro&&!o.RaceFinished){
            Card(22,230,350,305,white);Label(37,239,320,36,"搜尋技能 · 1–4",25,ink,TextAnchor.MiddleCenter,true);
            string[] skills={"1 雷達 · 附近人數","2 足跡 · 舊位置","3 聲音探測","4 區域線索"};
            for(int i=0;i<4;i++){float cd=o.HideSkillCooldown(i);if(Button(36,282+i*49,322,42,skills[i]+(cd>0?"  "+Mathf.CeilToInt(cd)+"s":""),cd>0?muted:mint,18)&&cd<=0)o.UseHideSkill(i);}
            Label(36,482,322,24,"E 近距離檢查（3.2m）",18,ink,TextAnchor.MiddleCenter,true);Label(36,506,322,23,o.HideProximityText,16,violet,TextAnchor.MiddleCenter,true);
            if(!string.IsNullOrEmpty(o.HideHintText)){Card(410,112,750,72,white);Label(425,118,720,60,o.HideHintText,22,ink,TextAnchor.MiddleCenter,true);}
        }
        if(o.HideAmSeeker&&o.HidePreparing&&!o.RaceToolIntro&&!o.RaceFinished){
            Card(0,0,1600,900,new Color(.91f,.87f,.98f));Card(200,38,1200,824,white);
            Label(230,53,1140,57,"地圖記憶 · 搜捕前觀察",39,violet,TextAnchor.MiddleCenter,true);
            Label(230,111,1140,40,"這是躲藏前的固定場景。記住物品擺放，稍後找出不同之處。",24,ink,TextAnchor.MiddleCenter);
            string[] tabs={"全區俯視","中央主題屋","東側商店","北側廣場","南側庭院"};
            for(int i=0;i<5;i++)if(Button(245+i*224,160,214,44,tabs[i],i==o.HidePhotoPage?mint:violet,22))o.HidePhotoSelect(i);
            Card(240,219,1120,532,new Color(.80f,.86f,.89f));
            if(o.HidePhoto!=null)GUI.DrawTexture(new Rect(250,229,1100,512),o.HidePhoto,ScaleMode.ScaleToFit,false);
            else Label(250,229,1100,512,"正在建立地圖參考畫面",27,ink,TextAnchor.MiddleCenter);
            Label(250,756,1100,48,"躲藏倒數 "+Mathf.CeilToInt(o.HideTime)+" 秒 · 時間到自動進入場景",28,ink,TextAnchor.MiddleCenter,true);
            FlatRaceBar(new Rect(300,820,1000,12),o.HideTime/SquishOnline.HidePrepSeconds,mint);
        }
    }

    static Texture2D hideMapDot;
    static void HideDrawDot(float x,float y,float radius,Color color){
        if(hideMapDot==null){hideMapDot=new Texture2D(32,32,TextureFormat.RGBA32,false);hideMapDot.name="Map circle";hideMapDot.filterMode=FilterMode.Bilinear;var pixels=new Color[32*32];for(int j=0;j<32;j++)for(int i=0;i<32;i++){float d=Vector2.Distance(new Vector2(i+.5f,j+.5f),new Vector2(16,16));pixels[j*32+i]=new Color(1,1,1,Mathf.Clamp01(16-d));}hideMapDot.SetPixels(pixels);hideMapDot.Apply();}
        var old=GUI.color;GUI.color=color;GUI.DrawTexture(new Rect(x-radius,y-radius,radius*2,radius*2),hideMapDot);GUI.color=old;
    }
    static void HideMapHud(SquishyGame g){
        var o=g.Online;Card(1180,130,390,260,white);Label(1195,137,360,31,"地圖 · N ↑",22,ink,TextAnchor.MiddleCenter,true);
        Rect map=new Rect(1260,170,230,186.19f);
        if(o.HideMiniMap!=null){
            GUI.DrawTexture(map,o.HideMiniMap,ScaleMode.StretchToFill,false);
            if(o.HideMapHintVisible){Vector2 uv=o.HideMapHintUV;float x=uv.x*map.width,y=uv.y*map.height;GUI.BeginGroup(map);HideDrawDot(x,y,21,new Color(1f,.76f,.13f,.40f));HideDrawDot(x,y,4,new Color(.95f,.59f,.05f));GUI.EndGroup();}
            foreach(var uv in o.HideHunterMapPoints()){float x=map.x+uv.x*map.width,y=map.y+uv.y*map.height;HideDrawDot(x,y,6,Color.white);HideDrawDot(x,y,4,new Color(.86f,.14f,.20f));}
            Vector2 me=o.HideMapUV;float mx=map.x+me.x*map.width,my=map.y+me.y*map.height;HideDrawDot(mx,my,8,Color.white);HideDrawDot(mx,my,5,new Color(.08f,.68f,.25f));
        }
        Label(1190,356,170,26,"● 自己 · "+o.HideCurrentDistrict,15,new Color(.08f,.52f,.24f),TextAnchor.MiddleCenter,true);
        Label(1361,356,94,26,"● 搜捕者",15,new Color(.78f,.15f,.20f),TextAnchor.MiddleCenter,true);
        if(o.HideAmSeeker)Label(1455,356,108,26,"● 線索區",15,new Color(.65f,.40f,.04f),TextAnchor.MiddleCenter,true);
    }
    static void HidePropIcon(int kind,Rect area){if(kind>=100){if(SquishThumbnails.HideImages!=null&&SquishThumbnails.HideImages.TryGetValue(kind,out var image)&&image!=null)GUI.DrawTexture(area,image,ScaleMode.ScaleToFit,true);}else if(kind>=0&&kind<SquishPad.Names.Length)ItemIcon(kind,area);}
    static void HideChoiceCard(SquishyGame g){
        var o=g.Online;Scrim(.45f);Card(310,155,980,575,white);
        Label(335,172,930,65,"變身事件！選擇你的新造型",38,ink,TextAnchor.MiddleCenter,true);
        Label(335,245,930,42,"尋找者仍在搜尋 · 選完後請換藏身處",23,violet,TextAnchor.MiddleCenter);
        for(int i=0;i<3;i++){float x=338+i*310;int k=o.HideOption(i);Card(x,302,294,296,new Color(.95f,.92f,.98f));HidePropIcon(k,new Rect(x+45,309,204,173));Label(x+7,486,280,45,SquishHideProps.Name(k),27,ink,TextAnchor.MiddleCenter,true);if(Button(x+24,545,246,42,"選擇變身",i==0?mint:i==1?pink:violet,22))o.PickHideOption(i);}
        Label(335,611,930,49,"剩餘 "+Mathf.CeilToInt(o.HideChoiceTime)+" 秒 · 逾時自動選擇",25,ink,TextAnchor.MiddleCenter,true);
        FlatRaceBar(new Rect(375,680,850,10),o.HideChoiceTime/10f,mint);
    }
    static void HideRoleCard(SquishyGame g){
        var o=g.Online;Scrim(.67f);Card(470,120,660,660,white);
        Label(495,140,610,55,"本場地圖 · "+o.HideMapName,32,violet,TextAnchor.MiddleCenter,true);
        Label(495,220,610,70,o.HideAmSeeker?"你是尋找者":"你是躲藏者",43,ink,TextAnchor.MiddleCenter,true);
        if(!o.HideAmSeeker){if(o.HideShapeIndex>=0)HidePropIcon(o.HideShapeIndex,new Rect(690,292,220,175));Label(495,475,610,48,o.HideMyShape,27,violet,TextAnchor.MiddleCenter,true);}
        else Label(495,320,610,145,"先看 30 秒無玩家的地圖參考畫面，再進場搜尋。\n找到可疑物品時靠近並按滑鼠左鍵。",27,ink,TextAnchor.MiddleCenter);
        Label(500,535,600,100,o.HideAmSeeker?"點錯物品冷卻 0.8 秒；E 近距離檢查。\n1–4 使用技能，小地圖黃色區域提供線索。":"準備時 Q 切換造型，藏在相同物品旁。\n搜尋滿 60 秒必須三選一變身。",23,ink,TextAnchor.MiddleCenter);
        Label(500,660,600,50,"開始倒數 "+Mathf.CeilToInt(o.RaceCountdown)+" 秒",29,violet,TextAnchor.MiddleCenter,true);
        FlatRaceBar(new Rect(520,733,560,10),o.RaceCountdown/10f,mint);
    }
    static void Collection(SquishyGame g){
        Scrim(.45f);Card(430,105,740,655,white);Label(460,120,680,54,"我的永久競賽收藏",32,violet,TextAnchor.MiddleCenter,true);
        if(Button(1080,120,70,45,"X",pink,20)){collectionOpen=false;return;}
        var personal=g.Personal;Label(460,180,680,38,"完成比賽 "+personal.raceCount+" 場 · 每十場保證至少稀有",21,ink,TextAnchor.MiddleCenter);
        for(int i=15;i<SquishPad.Names.Length;i++){int n=i-15;float x=460+(n%2)*345,y=242+(n/2)*188;Card(x,y,330,170,new Color(.95f,.92f,.98f));ItemIcon(i,new Rect(x+8,y+12,112,112));Label(x+124,y+20,195,50,SquishPad.Names[i],22,violet,TextAnchor.MiddleLeft,true);Label(x+124,y+72,195,42,personal.raceCollection.Contains(i)?"已收藏 · 庫存 "+personal.stock[i]:"尚未解鎖",20,ink);}
        Label(470,625,660,32,"稱號："+(personal.raceTitles.Count>0?string.Join(" / ",personal.raceTitles):"尚未解鎖"),17,violet,TextAnchor.MiddleCenter);
        Label(470,660,660,55,"收藏紀錄永久保留；實體捏捏放置時會消耗庫存。\n存於目前裝置，不是雲端帳號存檔。",18,ink,TextAnchor.MiddleCenter);
    }
}
