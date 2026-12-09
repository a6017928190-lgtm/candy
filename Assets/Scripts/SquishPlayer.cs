using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

/// <summary>Third person player with one CharacterController.Move call per frame.</summary>
public class SquishPlayer : MonoBehaviour
{
    private CharacterController motor;
    private Transform figure, leftArm, rightArm, leftLeg, rightLeg, body;
    private Material outfitMat, hairMat, skinMat, shoeMat;
    private Camera followCamera;
    private float ySpeed, bounceNext;
    private Vector3 impulseNext;
    private float yaw=0, pitch=22f, followDist=8.3f;
    private Vector3 lastMove;
    private Vector3 buildPan;
    private float buildDist=12.5f;
    private bool wasBuilding, wasWallMode;
    private bool leftOrbit;
    private bool tagMouseLook;
    private void ReleaseTagCursor(){if(!tagMouseLook)return;tagMouseLook=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    void OnDisable(){ReleaseTagCursor();}
    void OnApplicationFocus(bool focused){if(!focused)ReleaseTagCursor();}
    private bool touchingGround;
    private float steps;
    private float chopUntil;
    private Transform axe, heldRoot;
    private int heldIndex=-1;
    private float effectUntil, shieldUntil;
    private int effectKind;
    private Vector3 prankImpulse;
    private GameObject effectVisual, balloonVisual;
    // Visual only: keep colliders/target positions unchanged. One material per remote avatar.
    private Material raceGhostMaterial;
    private readonly Dictionary<Renderer,Material[]> ghostOriginal=new Dictionary<Renderer,Material[]>();
    public void SetRaceGhost(bool ghost){
        if(!ghost){foreach(var kv in ghostOriginal)if(kv.Key!=null)kv.Key.sharedMaterials=kv.Value;ghostOriginal.Clear();return;}
        if(raceGhostMaterial==null){
            Shader shader=Shader.Find("Standard");if(shader==null)return;
            raceGhostMaterial=new Material(shader){name="Race translucent white rival"};
            raceGhostMaterial.color=new Color(1f,1f,1f,.22f);
            raceGhostMaterial.SetFloat("_Mode",2);raceGhostMaterial.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);raceGhostMaterial.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);raceGhostMaterial.SetInt("_ZWrite",0);
            raceGhostMaterial.DisableKeyword("_ALPHATEST_ON");raceGhostMaterial.EnableKeyword("_ALPHABLEND_ON");raceGhostMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");raceGhostMaterial.renderQueue=3000;
        }
        if(figure==null)return;
        var dead=new List<Renderer>();foreach(var kv in ghostOriginal)if(kv.Key==null)dead.Add(kv.Key);foreach(var r in dead)ghostOriginal.Remove(r);
        foreach(var r in GetComponentsInChildren<MeshRenderer>(true)){
            if(ghostOriginal.ContainsKey(r))continue;var mats=r.sharedMaterials;ghostOriginal[r]=mats;
            var ghostMats=new Material[mats.Length];for(int i=0;i<mats.Length;i++)ghostMats[i]=raceGhostMaterial;r.sharedMaterials=ghostMats;
        }
    }
    void OnDestroy(){ReleaseTagCursor();if(raceGhostMaterial!=null)Destroy(raceGhostMaterial);}

    private GameObject hideToy;
    private int hideKind=-1;
    public static void MakeHideToy(Transform parent,int kind){
        if(kind>=100){SquishHideProps.Make(parent,kind);return;}
        var model=new GameObject("Matching squishy model").transform;model.SetParent(parent,false);model.localPosition=Vector3.up*.22f;model.localScale=Vector3.one*.65f;
        SquishShapes.Make((SquishKind)kind,model);
    }
    public bool HideDisguiseRay(Ray ray,out float distance){return SquishOnline.HideModelRay(hideToy==null?null:hideToy.transform,ray,out distance);}
    public void SetHideDisguise(int kind){
        if(kind==hideKind)return;hideKind=kind;
        if(hideToy!=null){hideToy.SetActive(false);Destroy(hideToy);hideToy=null;}
        if(figure!=null)figure.gameObject.SetActive(kind<0);
        if(kind>=0){hideToy=new GameObject("Prop disguise");hideToy.transform.SetParent(transform,false);MakeHideToy(hideToy.transform,kind);}
    }
    public int VisualEffect {get{return Time.realtimeSinceStartup<effectUntil?effectKind:0;}}
    public Vector3 Spawn = new Vector3(0, .2f, -2.0f);
    public float VelocityY { get { return ySpeed; } }
    public bool IsGrounded { get { return touchingGround; } }
    public bool GroundedNow {get{return motor!=null&&motor.enabled&&motor.isGrounded;}}

    public float FacingYaw {get{return figure==null?0:figure.eulerAngles.y;}}
    public bool Chopping {get{return Time.time<chopUntil;}}
    public void Setup(int outfit, bool remote=false)
    {
        if(!remote){
        motor=gameObject.AddComponent<CharacterController>();
        motor.height=1.87f; motor.radius=.36f; motor.center=new Vector3(0,.935f,0);
        motor.stepOffset=.28f;motor.slopeLimit=48;
        motor.skinWidth=.05f;
        }
        figure=new GameObject("ANIMATED CHIBI AVATAR").transform;
        figure.SetParent(transform,false);
        skinMat=SquishArt.Mat("Warm skin",new Color(1f,.85f,.72f),.19f);
        hairMat=SquishArt.Mat("Cocoa hair",new Color(.33f,.26f,.32f),.2f);
        shoeMat=SquishArt.Mat("Soft ivory sneakers",new Color(1f,.97f,.88f),.35f);
        outfitMat=SquishArt.Mat("Outfit",new Color(.90f,.63f,.74f),.4f);
        body=SquishArt.Round("Hoodie silhouette",figure,new Vector3(0,1.08f,0),new Vector3(.83f,.81f,.60f),.24f,outfitMat).transform;
        SquishArt.Ball("Head",figure,new Vector3(0,1.86f,0),new Vector3(.85f,.86f,.77f),skinMat);
        SquishArt.Ball("Soft fringe",figure,new Vector3(0,2.13f,.03f),new Vector3(.88f,.35f,.78f),hairMat);
        SquishArt.Ball("Hair side left",figure,new Vector3(-.4f,1.92f,.06f),new Vector3(.26f,.5f,.49f),hairMat);
        SquishArt.Ball("Hair side right",figure,new Vector3(.4f,1.92f,.06f),new Vector3(.26f,.5f,.49f),hairMat);
        Material eyeMat=SquishArt.Mat("Cocoa eyes",new Color(.22f,.27f,.35f),.28f);
        SquishArt.Ball("Eye left",figure,new Vector3(-.17f,1.87f,.365f),new Vector3(.09f,.13f,.05f),eyeMat);
        SquishArt.Ball("Eye right",figure,new Vector3(.17f,1.87f,.365f),new Vector3(.09f,.13f,.05f),eyeMat);
        Material blush=SquishArt.Mat("Cheeks",new Color(1f,.53f,.65f),.3f);
        SquishArt.Ball("Cheek left",figure,new Vector3(-.30f,1.74f,.35f),new Vector3(.19f,.075f,.055f),blush);
        SquishArt.Ball("Cheek right",figure,new Vector3(.30f,1.74f,.35f),new Vector3(.19f,.075f,.055f),blush);
        leftArm=CreateLimb("Left sleeve",figure,new Vector3(-.49f,1.30f,0),outfitMat,false);
        rightArm=CreateLimb("Right sleeve",figure,new Vector3(.49f,1.30f,0),outfitMat,false);
        axe=new GameObject("Woodcutting axe").transform;axe.SetParent(rightArm,false);axe.localPosition=new Vector3(0,-.50f,.13f);
        SquishArt.Round("Axe handle",axe,new Vector3(0,-.16f,.05f),new Vector3(.09f,.56f,.09f),.04f,SquishWorld.wood);
        SquishArt.Round("Axe head",axe,new Vector3(.11f,-.40f,.05f),new Vector3(.37f,.24f,.13f),.05f,SquishWorld.sky);
        axe.gameObject.SetActive(false);
        heldRoot=new GameObject("Held tool").transform;heldRoot.SetParent(rightArm,false);heldRoot.localPosition=new Vector3(.10f,-.51f,.20f);
        leftLeg=CreateLimb("Left trouser leg",figure,new Vector3(-.22f,.75f,0),outfitMat,true);
        rightLeg=CreateLimb("Right trouser leg",figure,new Vector3(.22f,.75f,0),outfitMat,true);
        SquishArt.Round("Tiny cardigan pocket",body,new Vector3(0,-.15f,.30f),new Vector3(.31f,.26f,.06f),.035f,shoeMat);
        // Character lives in the same third-person world as the tower.
        if(remote){ApplyOutfit(outfit);return;}
        GameObject cameraObj=new GameObject("Smooth third-person camera");
        followCamera=cameraObj.AddComponent<Camera>();
        followCamera.tag="MainCamera";
        followCamera.clearFlags=CameraClearFlags.SolidColor;
        followCamera.backgroundColor=new Color(.50f,.69f,.85f); // Refreshed from saved lighting mode below.
        followCamera.cullingMask &= ~(1<<30);
        followCamera.allowMSAA=true;followCamera.allowHDR=true;followCamera.fieldOfView=62;followCamera.nearClipPlane=.12f;followCamera.farClipPlane=500;
        cameraObj.AddComponent<AudioListener>();
        SquishWorld.RefreshCameraColor();
        ApplyOutfit(outfit);
        Teleport(Spawn);
    }
    public void RemotePose(Vector3 target,float direction,bool chopping,float movement=-1f)
    {
        float dist=Vector3.Distance(transform.position,target);
        transform.position=dist>8f?target:Vector3.Lerp(transform.position,target,Time.deltaTime*15f);
        figure.rotation=Quaternion.Slerp(figure.rotation,Quaternion.Euler(0,direction,0),Time.deltaTime*15f);
        float blend=movement>=0?Mathf.Clamp01(movement):Mathf.Clamp01(dist*2f);steps+=Time.deltaTime*12*blend;float swing=Mathf.Sin(steps)*35*blend;
        leftLeg.localRotation=Quaternion.Euler(swing,0,0);rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
        leftArm.localRotation=Quaternion.Euler(-swing*.8f,0,0);rightArm.localRotation=Quaternion.Euler(chopping?-65:heldIndex>0?-28:swing*.8f,0,heldIndex>0?-14:0);axe.gameObject.SetActive(chopping||(heldIndex==0&&(SquishyGame.Instance==null||SquishyGame.Instance.Online==null||SquishyGame.Instance.Online.PartyMode<2)));
    }
    private Transform CreateLimb(string name,Transform parent,Vector3 anchor,Material m,bool leg)
    {
        Transform pivot=new GameObject(name+" pivot").transform;
        pivot.SetParent(parent,false);pivot.localPosition=anchor;
        SquishArt.Round(name,pivot,new Vector3(0,leg?-.26f:-.23f,0),new Vector3(leg?.27f:.24f,leg?.57f:.51f,.27f),.12f,m);
        if(leg)
            SquishArt.Round("Sneaker",pivot,new Vector3(0,-.55f,.11f),new Vector3(.35f,.20f,.53f),.09f,shoeMat);
        else
            SquishArt.Ball("Little hand",pivot,new Vector3(0,-.51f,0),new Vector3(.21f,.22f,.21f),skinMat);
        return pivot;
    }
    public void ChopClickedTree(SquishyGame game)
    {
        if(followCamera==null || SquishGUI.PointerOverHud(game))return;
        Ray ray=followCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if(!Physics.Raycast(ray,out hit,100f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))return;
        SquishTree tree=hit.collider.GetComponentInParent<SquishTree>();
        if(tree==null)return;
        if(Vector3.Distance(transform.position,tree.transform.position)>2.85f){game.SetMessage("走近這棵樹再用左鍵砍伐。",2f);return;}
        tree.Chop(game);
    }
    public void ApplyOutfit(int index)
    {
        index=Mathf.Abs(index)%3;
        if(index==0){outfitMat.color=new Color(.94f,.59f,.72f);hairMat.color=new Color(.34f,.28f,.33f);}
        if(index==1){outfitMat.color=new Color(.48f,.77f,.93f);hairMat.color=new Color(.26f,.25f,.37f);}
        if(index==2){outfitMat.color=new Color(.65f,.65f,.94f);hairMat.color=new Color(.56f,.34f,.27f);}
    }
    public void PlayChop(Vector3 target)
    {
        chopUntil=Time.time+.42f;
        Vector3 facing=target-transform.position;facing.y=0;
        if(facing.sqrMagnitude>.01f)figure.rotation=Quaternion.LookRotation(facing);
    }
    public void QueueBounce(float velocity,Vector3 impulse)
    {
        bounceNext=Mathf.Max(bounceNext,velocity);
        impulseNext=impulse;
    }
    public void FaceRaceForward(){yaw=0;pitch=22f;if(figure!=null)figure.rotation=Quaternion.identity;}
    public void Teleport(Vector3 pos)
    {
        if(motor!=null) motor.enabled=false;
        transform.position=pos;
        if(motor!=null) motor.enabled=true;
        ySpeed=-1;bounceNext=0;impulseNext=Vector3.zero;prankImpulse=Vector3.zero;lastMove=Vector3.zero;touchingGround=false;
    }
    void Update()
    {
        if (motor==null || SquishyGame.Instance==null) return;
        if(!SquishyGame.Instance.CanMove&&!SquishyGame.Instance.Online.Active){ lastMove=Vector3.zero; return; }
        bool enabledMove=SquishyGame.Instance.CanMove;
        float h=enabledMove?Input.GetAxisRaw("Horizontal"):0;
        float v=enabledMove?Input.GetAxisRaw("Vertical"):0;
        Vector3 input=new Vector3(h,0,v);
        if(input.sqrMagnitude>1)input.Normalize();
        int status=VisualEffect;
        if(status==7)input=-input;
        if(status==5)input=Vector3.zero;
        Vector3 heading=Quaternion.Euler(0,yaw,0)*input;
        bool running=enabledMove && (Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
        float speed=running?7.4f:5.1f;var online=SquishyGame.Instance.Online;if(online!=null&&online.Racing&&online.PartyMode==2)speed*=online.TagMoveFactor(transform.position,online.MyTagGhost);if(status==5)speed=0;if(status==3)speed*=.35f;
        lastMove=Vector3.MoveTowards(lastMove,heading*speed,Time.deltaTime*24f);
        touchingGround=motor.isGrounded;
        if (touchingGround && ySpeed<0) ySpeed=-2.3f;
        if (enabledMove && status!=5 && touchingGround && Input.GetKeyDown(KeyCode.Space)) ySpeed=8.2f;
        ySpeed+=(status==4?-3.2f:-20.6f)*Time.deltaTime;
        if(status==4)ySpeed=Mathf.Max(ySpeed,-1.8f);
        prankImpulse=Vector3.MoveTowards(prankImpulse,Vector3.zero,Time.deltaTime*8f);
        CollisionFlags collision=motor.Move((lastMove+prankImpulse+Vector3.up*ySpeed)*Time.deltaTime);
        if((collision&CollisionFlags.Below)!=0 && ySpeed<0)ySpeed=-2.3f;
        if(bounceNext>0)
        {
            ySpeed=bounceNext; bounceNext=0;
            if(impulseNext.sqrMagnitude>.01f) lastMove+=impulseNext;
            impulseNext=Vector3.zero;
        }
        if(figure!=null)
        {
            if(heading.sqrMagnitude>.05f) figure.rotation=Quaternion.Slerp(figure.rotation,Quaternion.LookRotation(heading,Vector3.up),Time.deltaTime*13f);
            float moveBlend=Mathf.Clamp01(lastMove.magnitude/5f);
            steps+=Time.deltaTime*(running?12f:8f)*moveBlend;
            float swing=Mathf.Sin(steps)*35f*moveBlend;
            leftLeg.localRotation=Quaternion.Euler(swing,0,0);
            rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
            leftArm.localRotation=Quaternion.Euler(-swing*.8f,0,0);
            rightArm.localRotation=Quaternion.Euler(swing*.8f,0,0);
            bool chopping=Time.time<chopUntil;
            if(axe!=null)axe.gameObject.SetActive(chopping||(heldIndex==0&&(SquishyGame.Instance.Online==null||SquishyGame.Instance.Online.PartyMode<2)));
            if(heldIndex>0&&!chopping)rightArm.localRotation=Quaternion.Euler(-28,0,-14);
            SetRemoteEffect(VisualEffect,Time.realtimeSinceStartup<shieldUntil);
            if(chopping)rightArm.localRotation=Quaternion.Euler(-25-100*Mathf.Sin((chopUntil-Time.time)/.42f*Mathf.PI),0,0);
            float jumping=touchingGround?0f:.20f;
            body.localPosition=new Vector3(0,1.08f+Mathf.Sin(steps*2)*.027f*moveBlend+jumping,0);
        }
        if (transform.position.y<-8)SquishyGame.Instance.FellOffIsland();
    }
    void LateUpdate()
    {
        if(followCamera==null)return;
        bool constructing=SquishyGame.Instance!=null && SquishyGame.Instance.Screen==SquishyScreen.Building;
        bool canOrbit=SquishyGame.Instance!=null && (SquishyGame.Instance.CanMove || constructing || (SquishyGame.Instance.IsRacing&&(SquishyGame.Instance.Online.MySurvivalOut||(SquishyGame.Instance.Online.PartyMode==2&&SquishyGame.Instance.Online.MyEscapeCaught)||(SquishyGame.Instance.Online.IsHideSeek&&SquishyGame.Instance.Online.HideAmFound))));
        if(constructing&&!wasBuilding){buildPan=Vector3.zero;buildDist=12.5f;}
        wasBuilding=constructing;
        bool wallMode=constructing&&SquishyGame.Instance.WallMode;
        if(wallMode&&!wasWallMode){buildPan=Vector3.zero;buildDist=18f;pitch=24f;yaw=SquishyGame.Instance.WallSide<0?-48f:48f;}
        wasWallMode=wallMode;
        if(Input.GetMouseButtonDown(0))leftOrbit=constructing&&!SquishGUI.PointerOverHud(SquishyGame.Instance)&&!Input.GetKey(KeyCode.LeftAlt)&&!Input.GetKey(KeyCode.RightAlt)&&!Input.GetKey(KeyCode.LeftShift)&&!Input.GetKey(KeyCode.RightShift);
        if(Input.GetMouseButtonUp(0)||!constructing)leftOrbit=false;
        // In tag only, free mouse-look while playing; release on Esc, results, or loss of focus.
        var g=SquishyGame.Instance;
        bool wantTagLook=g!=null&&g.IsRacing&&g.Online.PartyMode==2&&g.CanMove&&Application.isFocused;
        if(wantTagLook){if(!tagMouseLook|| (Cursor.lockState!=CursorLockMode.Locked&&Input.GetMouseButtonDown(0))){tagMouseLook=true;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}}
        else ReleaseTagCursor();
        if (canOrbit)
        {
            if((tagMouseLook&&Cursor.lockState==CursorLockMode.Locked)||Input.GetMouseButton(1)||(constructing&&leftOrbit&&Input.GetMouseButton(0)))
            {
                yaw+=Input.GetAxis("Mouse X")*3.5f;
                pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2.2f,5,75);
            }
            float wheel=Input.GetAxis("Mouse ScrollWheel");
            if(Mathf.Abs(wheel)>.01f)
            {if(constructing)buildDist=Mathf.Clamp(buildDist-wheel*6f,5f,40f);else followDist=Mathf.Clamp(followDist-wheel*4f,3.5f,20f);}
            if(constructing&&Input.GetMouseButton(2))
            {
                Quaternion q=Quaternion.Euler(0,yaw,0);
                buildPan+=q*new Vector3(-Input.GetAxis("Mouse X")*.35f,0,-Input.GetAxis("Mouse Y")*.35f);
                buildPan=Vector3.ClampMagnitude(buildPan,18f);
            }
            if(constructing&&Input.GetKeyDown(KeyCode.C)){buildPan=Vector3.zero;yaw=0;pitch=27f;buildDist=12.5f;}
        }
        Vector3 target=transform.position+Vector3.up*1.4f;
        if(constructing)target=SquishyGame.Instance.TowerCameraTarget+buildPan;
        Quaternion orbit=Quaternion.Euler(pitch,yaw,0);
        Vector3 desired=target+orbit*new Vector3(0,0,constructing?-buildDist:-followDist);
        if(!constructing){Vector3 ray=desired-target;float distance=ray.magnitude;if(distance>.01f){float limit=distance;foreach(var h in Physics.SphereCastAll(target,.20f,ray.normalized,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){if(h.collider.transform.IsChildOf(transform)||h.collider.GetComponentInParent<SquishPlayer>()!=null)continue;limit=Mathf.Min(limit,Mathf.Max(.7f,h.distance-.18f));}desired=target+ray.normalized*limit;}}
        followCamera.transform.position=Vector3.Lerp(followCamera.transform.position,desired,Mathf.Clamp01(Time.deltaTime*8f));
        followCamera.transform.rotation=Quaternion.Slerp(followCamera.transform.rotation,Quaternion.LookRotation(target-followCamera.transform.position),Mathf.Clamp01(Time.deltaTime*12f));
    }
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if(motor==null)return;
        if(hit.normal.y < .42f || ySpeed> .01f) return;
        SquishPad tile=hit.collider.GetComponent<SquishPad>();
        if(tile!=null)
        {
            // Landing strength is measured before the fall is reset to grounded speed.
            float impact = Mathf.Clamp01((-ySpeed - 1f)/9f);
            tile.Land(this, impact);
        }
    }
    public void SetHeld(int tool){
        if(heldRoot==null||heldIndex==tool)return;
        heldIndex=tool;
        for(int i=heldRoot.childCount-1;i>=0;i--){var child=heldRoot.GetChild(i).gameObject;child.SetActive(false);Destroy(child);}
        if(tool>0)SquishPrankArt.Make(tool,heldRoot);
        if(axe!=null)axe.gameObject.SetActive(Chopping||(tool==0&&(SquishyGame.Instance==null||SquishyGame.Instance.Online==null||SquishyGame.Instance.Online.PartyMode<2)));
    }
    public void ApplyPrank(int kind,Vector3 v,float seconds){
        if(kind==8){Teleport(v);return;}
        if(kind==10){shieldUntil=Time.realtimeSinceStartup+seconds;return;}
        if(kind==0){effectUntil=shieldUntil=0;prankImpulse=Vector3.zero;SetRemoteEffect(0,false);return;}
        effectKind=kind;effectUntil=Time.realtimeSinceStartup+seconds;
        if(kind==2||kind==3||kind==9){prankImpulse=v;ySpeed=kind==3?1.3f:4.4f;}
        if(kind==4)ySpeed=7.4f;
    }
    public void SetRemoteEffect(int kind,bool shield){
        if(figure==null)return;
        figure.localScale=Vector3.Lerp(figure.localScale,kind==6?Vector3.one*.60f:Vector3.one,Time.deltaTime*9f);
        if(effectVisual==null){
            Material m=SquishArt.Mat("Bubble shimmer",new Color(.38f,.85f,.94f,.22f),.6f);
            m.SetFloat("_Mode",3);m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);m.SetInt("_ZWrite",0);m.DisableKeyword("_ALPHATEST_ON");m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=3000;
            effectVisual=SquishArt.Ball("Protection bubble",transform,new Vector3(0,1.15f,0),new Vector3(2.0f,2.7f,2.0f),m);effectVisual.SetActive(false);
        }
        effectVisual.SetActive(shield||kind==5);
        if(kind==4&&balloonVisual==null){balloonVisual=new GameObject("Floating balloon effect");balloonVisual.transform.SetParent(transform,false);balloonVisual.transform.localPosition=new Vector3(0,2.5f,0);SquishPrankArt.Make(4,balloonVisual.transform);}
        if(balloonVisual!=null)balloonVisual.SetActive(kind==4);
    }
}
