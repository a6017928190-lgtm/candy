using System.Collections.Generic;
using UnityEngine;

public class SquishTree : MonoBehaviour
{
    private static readonly List<SquishTree> trees=new List<SquishTree>();
    private Transform crown;
    private BoxCollider trunkCollider;
    private int hits;
    public int Reward { get; private set; } = 60;
    private float nextHit, fellAt=-100f;
    private bool fallen;
    public string Hint { get { return fallen ? "樹木再生中 · "+Mathf.CeilToInt(Mathf.Max(0,12f-(Time.time-fellAt)))+" 秒" : "左鍵點樹 / E  砍樹  "+hits+" / 3  ·  砍倒 +"+Reward+" 金幣"; } }
    void OnEnable(){trees.Add(this);}
    void OnDisable(){trees.Remove(this);}
    public void Setup(Transform movingTree, BoxCollider solid,int reward=60){crown=movingTree;trunkCollider=solid;Reward=reward;}
    public static SquishTree FindNearby(Vector3 pos)
    {
        SquishTree best=null;float dist=2.85f;
        foreach(SquishTree t in trees)
        {
            if(t==null || Mathf.Abs(pos.y-t.transform.position.y)>1.4f)continue;
            float d=Vector3.Distance(pos,t.transform.position);
            if(d<dist){dist=d;best=t;}
        }
        return best;
    }
    public static SquishTree FindAt(Vector3 p){foreach(var t in trees)if(t!=null&&Vector3.Distance(t.transform.position,p)<.12f)return t;return null;}
    public static List<SquishTree> All(){return new List<SquishTree>(trees);}
    public int Hits {get{return hits;}}
    public float Remaining {get{return fallen?Mathf.Max(0,12f-(Time.time-fellAt)):0;}}
    public void Chop(SquishyGame game)
    {
        if(game.Player==null||!game.Player.IsGrounded||Vector3.Distance(game.Player.transform.position,transform.position)>2.85f)return;
        if(game.Online.Active){game.Online.RequestTree(transform.position);return;}
        if(!TryHit())return;
        game.Player.PlayChop(transform.position);
        if(hits==3)game.EarnWoodCoins(Reward);else game.SetMessage("砍樹進度 "+hits+" / 3",1.1f);
    }
    public bool TryHit(){if(fallen||Time.time<nextHit)return false;ApplyHit(hits+1,true,12);return true;}
    public void ApplyHit(int count,bool effects,float remaining){
        hits=Mathf.Clamp(count,0,3);nextHit=Time.time+.48f;
        fallen=hits==3;fellAt=Time.time-(12f-Mathf.Clamp(remaining,0,12));
        if(trunkCollider!=null)trunkCollider.enabled=!fallen;
        if(crown!=null&&!fallen){crown.gameObject.SetActive(true);crown.localRotation=Quaternion.identity;}
        if(effects){SquishSfx.PlayChop(fallen);StartCoroutine(WoodChips(fallen));}
    }
    private System.Collections.IEnumerator WoodChips(bool final)
    {
        int count=final?12:5;
        Transform[] chips=new Transform[count]; Vector3[] directions=new Vector3[count];
        for(int i=0;i<count;i++)
        {
            chips[i]=SquishArt.Round("Wood chip",transform,new Vector3(0,1.1f,0),new Vector3(.12f,.08f,.18f),.025f,SquishWorld.wood).transform;
            float a=i*2.399f;directions[i]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(1.3f+i%3*.4f);
        }
        for(float age=0;age<.55f;age+=Time.deltaTime)
        {
            for(int i=0;i<count;i++)if(chips[i]!=null){chips[i].localPosition=new Vector3(0,1.1f,0)+directions[i]*age+Vector3.up*(age*2.4f-6f*age*age);chips[i].localRotation=Quaternion.Euler(age*450,i*25,age*300);}
            yield return null;
        }
        foreach(var chip in chips)if(chip!=null)Destroy(chip.gameObject);
    }
    void Update()
    {
        if(crown==null)return;
        if(fallen)
        {
            float age=Time.time-fellAt;
            crown.localRotation=Quaternion.Euler(0,0,-Mathf.SmoothStep(0,87,Mathf.Clamp01(age/.65f)));
            crown.gameObject.SetActive(age<.95f);
            if(age>=12f)
            {
                fallen=false;hits=0;crown.localRotation=Quaternion.identity;crown.gameObject.SetActive(true);trunkCollider.enabled=true;
            }
        }
        else
        {
            float shake=Mathf.Clamp01((nextHit-Time.time)/.48f);
            crown.localRotation=Quaternion.Euler(0,0,Mathf.Sin(shake*18)*5*shake);
        }
    }
}
