using UnityEngine;

// Render the actual unbroken toy, not an unrelated illustration. Cache thumbnails for the session.
public static class SquishThumbnails
{
    public static Texture2D[] Images {get;private set;}
    public static Texture2D[] ToolImages {get;private set;}
    public static System.Collections.Generic.Dictionary<int,Texture2D> HideImages {get;private set;}
    public static void Generate(){
        if(Images!=null)return;
        Images=new Texture2D[SquishPad.Names.Length];
        GameObject stage=new GameObject("Temporary isolated toy thumbnail studio");
        stage.transform.position=new Vector3(0,-1000,0);
        var cameraObject=new GameObject("Thumbnail camera");cameraObject.transform.SetParent(stage.transform,false);
        Camera cam=cameraObject.AddComponent<Camera>();cam.enabled=false;cam.orthographic=true;cam.orthographicSize=2.03f;cam.aspect=1;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(0,0,0,0);cam.cullingMask=1<<30;cam.nearClipPlane=.1f;cam.farClipPlane=20;cam.allowHDR=false;cam.allowMSAA=false;
        // Nearly overhead so the face and silhouette correspond to the shop's cute illustrated style.
        cameraObject.transform.localPosition=new Vector3(0,5.8f,-2.7f);cameraObject.transform.localRotation=Quaternion.LookRotation(-cameraObject.transform.localPosition,Vector3.up);
        GameObject lamp=new GameObject("Thumbnail fill");lamp.transform.SetParent(stage.transform,false);lamp.transform.localRotation=Quaternion.Euler(55,-30,0);Light light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=.45f;light.cullingMask=1<<30;light.shadows=LightShadows.None;
        RenderTexture rt=new RenderTexture(192,192,24,RenderTextureFormat.ARGB32);rt.Create();cam.targetTexture=rt;
        RenderTexture prior=RenderTexture.active;
        try{
            for(int i=0;i<Images.Length;i++){
                GameObject toy=new GameObject("Preview "+i);toy.transform.SetParent(stage.transform,false);
                SquishShapes.Make((SquishKind)i,toy.transform);
                foreach(Transform t in toy.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                cam.Render();RenderTexture.active=rt;
                Texture2D image=new Texture2D(192,192,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,192,192),0,0);image.Apply();image.name="Actual toy thumbnail "+i;Images[i]=image;
                toy.SetActive(false);Object.Destroy(toy);
            }
            ToolImages=new Texture2D[11];
            cam.orthographicSize=.76f;
            cameraObject.transform.localPosition=new Vector3(1.7f,1.6f,3f);
            cameraObject.transform.localRotation=Quaternion.LookRotation(new Vector3(0,.24f,0)-cameraObject.transform.localPosition,Vector3.up);
            for(int i=1;i<ToolImages.Length;i++){
                GameObject toy=new GameObject("Tool card preview "+i);toy.transform.SetParent(stage.transform,false);
                SquishPrankArt.Make(i,toy.transform);
                foreach(Transform t in toy.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                cam.Render();RenderTexture.active=rt;
                Texture2D image=new Texture2D(192,192,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,192,192),0,0);image.Apply();ToolImages[i]=image;
                toy.SetActive(false);Object.Destroy(toy);
            }
            HideImages=new System.Collections.Generic.Dictionary<int,Texture2D>();
            cam.orthographicSize=1.65f;cameraObject.transform.localPosition=new Vector3(3f,3f,-4.5f);cameraObject.transform.localRotation=Quaternion.LookRotation(new Vector3(0,.85f,0)-cameraObject.transform.localPosition,Vector3.up);
            foreach(int kind in SquishHideProps.CustomKinds){
                GameObject toy=new GameObject("Hide prop preview "+kind);toy.transform.SetParent(stage.transform,false);SquishPlayer.MakeHideToy(toy.transform,kind);
                foreach(Transform t in toy.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                cam.Render();RenderTexture.active=rt;var image=new Texture2D(192,192,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,192,192),0,0);image.Apply();HideImages[kind]=image;
                toy.SetActive(false);Object.Destroy(toy);
            }
        }catch(System.Exception e){Debug.LogWarning("Toy thumbnails: "+e.Message);}
        finally{RenderTexture.active=prior;cam.targetTexture=null;rt.Release();Object.Destroy(rt);stage.SetActive(false);Object.Destroy(stage);}
    }
}
