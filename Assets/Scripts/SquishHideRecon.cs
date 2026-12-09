using System.Collections.Generic;
using UnityEngine;

// Local immutable map photos; tracking uses existing synchronized positions, never a live camera.
public partial class SquishOnline {
    Camera hideReconCamera;
    readonly RenderTexture[] hidePhotos=new RenderTexture[5];
    int hidePhotoNext,hidePhotoPage;
    public int HidePhotoPage=>hidePhotoPage;
    public Texture HidePhoto=>hidePhotos[hidePhotoPage];
    public Texture HideMiniMap=>hidePhotos[0];
    public string HideCurrentDistrict=>game!=null&&game.Player!=null?HideDistrict(game.Player.transform.position):"";
    public Vector2 HideMapPoint(Vector3 p){Vector3 d=p-HideCenter;return new Vector2(Mathf.Clamp01((d.x+42f)/84f),Mathf.Clamp01((34f-d.z)/68f));}
    public Vector2 HideMapUV=>HideMapPoint(game.Player.transform.position);
    public List<Vector2> HideHunterMapPoints(){var dots=new List<Vector2>();if(!IsHideSeek||HidePreparing||RaceToolIntro||RaceFinished||net==null)return dots;foreach(var row in standings){ulong id=(ulong)row.id;if(id==net.LocalClientId||!HideIsSeeker(row)||row.finished)continue;Vector3 pos=ActorPos(id);if(!HideOutside(pos))dots.Add(HideMapPoint(pos));}return dots;}
    public void HidePhotoSelect(int i){hidePhotoPage=Mathf.Clamp(i,0,4);}
    Camera GetHideReconCamera(){
        if(hideReconCamera==null){var o=new GameObject("Local hide seek reference camera");hideReconCamera=o.AddComponent<Camera>();hideReconCamera.enabled=false;hideReconCamera.clearFlags=CameraClearFlags.SolidColor;hideReconCamera.backgroundColor=new Color(.68f,.79f,.86f);hideReconCamera.nearClipPlane=.1f;hideReconCamera.farClipPlane=150f;hideReconCamera.allowHDR=false;hideReconCamera.allowMSAA=false;}
        return hideReconCamera;
    }
    RenderTexture HideTexture(int w,int h){var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.filterMode=FilterMode.Bilinear;rt.Create();return rt;}
    void ReleaseHideTexture(RenderTexture t){if(t!=null){t.Release();Destroy(t);}}
    void ClearHideRecon(){if(hideReconCamera!=null){hideReconCamera.targetTexture=null;Destroy(hideReconCamera.gameObject);hideReconCamera=null;}for(int i=0;i<hidePhotos.Length;i++){ReleaseHideTexture(hidePhotos[i]);hidePhotos[i]=null;}hidePhotoNext=hidePhotoPage=0;}
    void CaptureHidePhoto(int i){
        // Only static arena geometry is visible. Player and AI objects are NOT children of raceRoot.
        var camera=GetHideReconCamera();var nodes=raceRoot.GetComponentsInChildren<Transform>(true);var layers=new int[nodes.Length];
        var texture=HideTexture(i==0?840:800,i==0?680:500);
        try {
            for(int j=0;j<nodes.Length;j++){layers[j]=nodes[j].gameObject.layer;nodes[j].gameObject.layer=29;}
            camera.cullingMask=1<<29;camera.targetTexture=texture;camera.aspect=(float)texture.width/texture.height;
            if(i==0){camera.orthographic=true;camera.orthographicSize=34f;camera.transform.SetPositionAndRotation(HideCenter+Vector3.up*90f,Quaternion.Euler(90,0,0));}
            else {camera.orthographic=true;camera.orthographicSize=15f;Vector3[] districts={new Vector3(-7,0,0),new Vector3(27,0,0),new Vector3(0,0,25),new Vector3(0,0,-25)};Vector3 target=HideCenter+districts[i-1];camera.transform.position=target+new Vector3(10,34,-26);camera.transform.rotation=Quaternion.LookRotation(target-camera.transform.position);}
            camera.Render();hidePhotos[i]=texture;
        } catch(System.Exception e){ReleaseHideTexture(texture);Debug.LogWarning("Hide map reference: "+e.Message);}
        finally {camera.targetTexture=null;for(int j=0;j<nodes.Length;j++)if(nodes[j]!=null)nodes[j].gameObject.layer=layers[j];}
    }
    void TickHideRecon(float now){
        if(!IsHideSeek||raceRoot==null)return;
        // One reference image per frame, before opening the search. Arena never contains avatars.
        if(hidePhotoNext<hidePhotos.Length){CaptureHidePhoto(hidePhotoNext++);}
        // Destroy the capture camera as soon as all static reference images are ready.
        if(hidePhotoNext>=hidePhotos.Length&&hideReconCamera!=null){hideReconCamera.targetTexture=null;Destroy(hideReconCamera.gameObject);hideReconCamera=null;}
    }
}
