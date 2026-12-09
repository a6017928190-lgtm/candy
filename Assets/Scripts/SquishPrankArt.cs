using UnityEngine;

// Shared, original low-poly props; actual meshes attached to each avatar's hand.
public static class SquishPrankArt {
    public static readonly string[] Names={"斧頭","捏捏神偷","超級拳套","香蕉皮","氣球升天","冰凍魔法","縮小魔法","方向錯亂","位置交換","果凍炸彈","防護泡泡"};
    public static readonly int[] Prices={0,0,60,30,80,120,90,150,200,100,80};
    public static readonly float[] Cooldowns={0,8,10,12,15,12,15,20,25,15,25};
    public static readonly string[] Description={"左鍵砍樹","腳下平台消失 5 秒","把附近好友擊飛","放置滑倒陷阱","升空再慢慢下降","暫時凍結 2 秒","變成小小人 8 秒","反轉方向 3 秒","交換兩人位置","範圍果凍擊飛","抵擋惡作劇 10 秒"};
    public static void Make(int tool,Transform p){
        if(tool==1){
            SquishArt.Ball("Golden palm",p,new Vector3(.02f,.08f,0),new Vector3(.34f,.38f,.19f),SquishWorld.yellow);
            for(int i=0;i<4;i++)SquishArt.Round("Finger",p,new Vector3(-.12f+i*.083f,.29f+(i==1?.04f:0),0),new Vector3(.08f,.27f,.095f),.035f,SquishWorld.yellow);
            SquishArt.Ball("Thumb",p,new Vector3(-.18f,.09f,0),new Vector3(.18f,.25f,.13f),SquishWorld.yellow).transform.localRotation=Quaternion.Euler(0,0,-35);
        }else if(tool==2){SquishArt.Ball("Boxing glove",p,new Vector3(0,.12f,.1f),new Vector3(.48f,.52f,.43f),SquishWorld.coral);SquishArt.Ball("Thumb",p,new Vector3(-.19f,.04f,.15f),new Vector3(.19f,.27f,.24f),SquishWorld.coral);SquishArt.Round("Glove cuff",p,new Vector3(0,-.16f,.1f),new Vector3(.34f,.19f,.34f),.07f,SquishWorld.cream);}
        else if(tool==3){for(int i=0;i<3;i++){var peel=SquishArt.Ball("Banana peel",p,new Vector3((i-1)*.12f,-.07f,.1f),new Vector3(.17f,.48f,.13f),SquishWorld.yellow);peel.transform.localRotation=Quaternion.Euler(0,i*60,(i-1)*50);}SquishArt.Round("Stem",p,new Vector3(0,.24f,.1f),new Vector3(.09f,.13f,.09f),.025f,SquishWorld.wood);}
        else if(tool==4){SquishArt.Round("String",p,new Vector3(0,.35f,0),new Vector3(.025f,.66f,.025f),.01f,SquishWorld.cream);SquishArt.Ball("Balloon",p,new Vector3(0,.83f,0),new Vector3(.48f,.64f,.47f),SquishWorld.pink);}
        else if(tool==5){var cube=SquishArt.Round("Ice crystal",p,Vector3.up*.13f,Vector3.one*.38f,.04f,SquishWorld.sky);cube.transform.localRotation=Quaternion.Euler(25,30,25);}
        else if(tool==6){SquishArt.Round("Mushroom stem",p,Vector3.zero,new Vector3(.18f,.29f,.18f),.065f,SquishWorld.cream);SquishArt.Ball("Mushroom cap",p,Vector3.up*.2f,new Vector3(.44f,.25f,.44f),SquishWorld.coral);SquishArt.Ball("Dot",p,new Vector3(.07f,.30f,.05f),Vector3.one*.10f,SquishWorld.cream);}
        else if(tool==7||tool==8){SquishArt.Round("Magic card",p,Vector3.up*.11f,new Vector3(.34f,.42f,.075f),.045f,tool==7?SquishWorld.violet:SquishWorld.mint);for(int i=0;i<2;i++)SquishArt.Round("Arrow",p,new Vector3(0,.07f+i*.13f,.05f),new Vector3(.24f,.045f,.03f),.015f,SquishWorld.cream);}
        else if(tool==9){SquishArt.Ball("Jelly bomb",p,Vector3.up*.12f,Vector3.one*.43f,SquishWorld.mint);SquishArt.Round("Fuse",p,Vector3.up*.37f,new Vector3(.07f,.17f,.07f),.02f,SquishWorld.wood);}
        else if(tool==10){SquishArt.Ball("Bubble orb",p,Vector3.up*.15f,Vector3.one*.40f,SquishWorld.sky);SquishArt.Ball("Highlight",p,new Vector3(-.10f,.25f,.14f),Vector3.one*.10f,SquishWorld.cream);}
    }
    public static void Kiosk(Transform parent,Vector3 pos){
        var root=new GameObject("PRANK SHOP - physical kiosk").transform;root.SetParent(parent,false);root.position=pos+Vector3.back*1.3f;
        SquishArt.Round("Counter",root,new Vector3(0,.55f,0),new Vector3(3.1f,1.1f,.85f),.13f,SquishWorld.violet,true);
        SquishArt.Round("Counter top",root,new Vector3(0,1.13f,0),new Vector3(3.3f,.18f,1.05f),.07f,SquishWorld.cream);
        for(int i=-1;i<=1;i+=2)SquishArt.Round("Canopy pole",root,new Vector3(i*1.45f,1.9f,-.3f),new Vector3(.14f,1.9f,.14f),.05f,SquishWorld.wood);
        SquishArt.Round("Canopy",root,new Vector3(0,2.95f,0),new Vector3(3.7f,.36f,1.65f),.15f,SquishWorld.pink);
        SquishWorld.WorldWord(root,"PRANK SHOP",new Vector3(0,2.95f,.85f),1.45f,SquishWorld.dark.color);
        for(int i=0;i<4;i++){var o=new GameObject("Display prop").transform;o.SetParent(root,false);o.localPosition=new Vector3(-1.05f+i*.7f,1.35f,0);Make(i+2,o);}
    }
}
