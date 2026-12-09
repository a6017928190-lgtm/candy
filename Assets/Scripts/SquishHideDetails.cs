using UnityEngine;

// Distinct themed scenery. All new geometry is deterministic on every peer.
public partial class SquishOnline {
    void HideDecor(string name,float x,float y,float z,float a,float b,float c,Material mat,float radius=.06f){SquishArt.Round(name,raceRoot,HideCenter+new Vector3(x,y,z),new Vector3(a,b,c),radius,mat,false);}
    void HideRoof(string name,float x,float y,float z,Material mat,float angle,float width,float length){var o=SquishArt.Round(name,raceRoot,HideCenter+new Vector3(x,y,z),new Vector3(width,.25f,length),.1f,mat,false);o.transform.localRotation=Quaternion.Euler(0,0,angle);}
    void BuildHideDetails(Material wall,Material trim,Material ground){
        var cream=SquishHideProps.ColorMat("Recon vanilla trim",new Color(.98f,.93f,.84f));var wood=SquishHideProps.ColorMat("Recon warm timber",new Color(.46f,.29f,.19f));var blue=SquishHideProps.ColorMat("Recon pale blue glass",new Color(.48f,.72f,.79f));var bronze=SquishHideProps.ColorMat("Recon brass",new Color(.77f,.57f,.24f));
        // Detailed shop fronts and window frames, all outside traversal lanes.
        foreach(int z in new[]{-12,12}){for(int n=0;n<3;n++){float zz=z-3+n*3;HideDecor("Shop glazed pane",34.68f,2.03f,zz,.12f,1.3f,2.2f,blue);HideDecor("Window sill",34.56f,1.35f,zz,.34f,.16f,2.45f,trim);HideDecor("Window mullion",34.59f,2.03f,zz,.16f,1.35f,.10f,cream);}
            for(int n=0;n<10;n++)HideDecor("Awning scallop",24.7f,3.02f,z-4.5f+n,.35f,.4f,.95f,n%2==0?trim:wall,.15f);
            HideDecor("Shop signage backing",25,3.55f,z,.24f,.65f,4.4f,wood);SquishWorld.WorldWord(raceRoot,hideTheme==0?"COOKIE SHOP":hideTheme==1?"BAKERY":hideTheme==2?"TRAIL SHOP":hideTheme==3?"TICKET BOOTH":"WINTER GIFTS",HideCenter+new Vector3(25,4f,z),.42f,Color.white);
        }
        // Plaza paving, low planter beds and lamps define districts without more perimeter walls.
        foreach(int side in new[]{-1,1})foreach(int i in new[]{-10,10}){float z=side*26;HideDecor("Stone planter",i,.24f,z,2.4f,.48f,2.4f,trim,.2f);for(int j=0;j<5;j++){float a=j*1.2566f;SquishArt.Ball("Planter blossom",raceRoot,HideCenter+new Vector3(i+Mathf.Cos(a)*.65f,.64f,z+Mathf.Sin(a)*.65f),new Vector3(.52f,.56f,.52f),j%2==0?SquishWorld.pink:cream);}}
        for(int i=0;i<8;i++){float x=-28+i*8;HideDecor("Paving inset",x,.089f,-3.2f,2.8f,.035f,.55f,trim);HideDecor("Paving inset",x,.089f,3.2f,2.8f,.035f,.55f,trim);}
        foreach(int z in new[]{-21,21})foreach(int x in new[]{-27,24}){SquishArt.Tube("Garden lamp post",raceRoot,HideCenter+new Vector3(x,1.55f,z),.10f,3.1f,wood);SquishArt.Ball("Garden lamp globe",raceRoot,HideCenter+new Vector3(x,3.22f,z),new Vector3(.58f,.68f,.58f),cream);HideDecor("Lamp cap",x,3.6f,z,.64f,.15f,.64f,wood);}
        if(hideTheme==0){
            for(int side=-1;side<=1;side+=2){for(int i=0;i<8;i++){float z=-7+i*2;SquishArt.Ball("Icing roof bead",raceRoot,HideCenter+new Vector3(-7+side*9.5f,3.85f,z),new Vector3(.62f,.42f,.72f),cream);}
                for(int i=0;i<4;i++)HideDecor("Gingerbread icing stripes",-7+side*9.35f,1.05f+i*.55f,0,.10f,.09f,13.5f,cream);}
            foreach(int x in new[]{-15,1})foreach(int z in new[]{-8,8}){for(int j=0;j<7;j++)HideDecor("Candy striped corner",x,.22f+j*.46f,z,.5f,.46f,.5f,j%2==0?cream:SquishWorld.pink,.09f);}
        }else if(hideTheme==1){
            foreach(int z in new[]{-5,5}){SquishArt.Tube("Cafe table foot",raceRoot,HideCenter+new Vector3(19,.52f,z),.13f,1.04f,wood);SquishArt.Tube("Cafe table top",raceRoot,HideCenter+new Vector3(19,1.06f,z),1.05f,.15f,cream);SquishArt.Tube("Parasol pole",raceRoot,HideCenter+new Vector3(19,2.05f,z),.075f,2.2f,wood);SquishArt.Ball("Parasol canopy",raceRoot,HideCenter+new Vector3(19,3.2f,z),new Vector3(3.6f,.72f,3.6f),SquishWorld.pink);}
            for(int i=0;i<5;i++)HideDecor("Bakery display shelf",-13,.45f+i*.38f,3,1.2f,.13f,3.0f,trim);
        }else if(hideTheme==2){
            foreach(int x in new[]{-37,-30})foreach(int z in new[]{-7,7}){SquishArt.Tube("Tall forest pine trunk",raceRoot,HideCenter+new Vector3(x,1.4f,z),.22f,2.8f,wood);for(int i=0;i<3;i++)SquishArt.Ball("Pine foliage tier",raceRoot,HideCenter+new Vector3(x,2.1f+i*.85f,z),new Vector3(3.7f-i*.85f,1.7f,3.7f-i*.85f),ground);}
            for(int i=0;i<8;i++)HideDecor("Wooden boardwalk planks",-29,.08f,-15+i*2.3f,3.0f,.08f,2.12f,trim);
            HideRoof("Pavilion timber eaves",-13,4.1f,0,wood,18,3.5f,17);HideRoof("Pavilion timber eaves",-1,4.1f,0,wood,-18,3.5f,17);
        }else if(hideTheme==3){
            SquishArt.Tube("Carousel center",raceRoot,HideCenter+new Vector3(0,1.85f,26),.40f,3.7f,bronze);SquishArt.Tube("Carousel platform",raceRoot,HideCenter+new Vector3(0,.10f,26),4.5f,.20f,trim);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;float x=Mathf.Cos(a)*4,z=26+Mathf.Sin(a)*4;SquishArt.Tube("Carousel brass pole",raceRoot,HideCenter+new Vector3(x,1.75f,z),.07f,3.5f,bronze);SquishArt.Ball("Carousel roof candy",raceRoot,HideCenter+new Vector3(x,3.8f,z),new Vector3(.62f,.65f,.62f),i%2==0?SquishWorld.pink:cream);}
            SquishArt.Ball("Carousel crown",raceRoot,HideCenter+new Vector3(0,4.25f,26),new Vector3(6.5f,1.6f,6.5f),SquishWorld.violet);
        }else {
            // Snow market: contrasting timber and snowy roofs; open interiors remain navigable.
            for(int side=-1;side<=1;side+=2){HideRoof("Snow market roof",-7+side*7.8f,4.3f,0,wall,-side*24,3.8f,17.3f);HideRoof("Snow cap",-7+side*7.8f,4.52f,0,cream,-side*24,3.9f,17.4f);}
            foreach(int x in new[]{-35,-26,26,35})foreach(int z in new[]{-31,31}){SquishArt.Tube("Winter tree trunk",raceRoot,HideCenter+new Vector3(x,.8f,z),.20f,1.6f,wood);for(int i=0;i<3;i++){SquishArt.Ball("Winter fir",raceRoot,HideCenter+new Vector3(x,1.5f+i*.8f,z),new Vector3(3.6f-i*.85f,1.45f,3.6f-i*.85f),ground);SquishArt.Ball("Snow cap",raceRoot,HideCenter+new Vector3(x,1.85f+i*.8f,z),new Vector3(3.3f-i*.85f,.80f,3.3f-i*.85f),cream);}}
            foreach(int x in new[]{-8,8}){SquishArt.Ball("Snow sculpture base",raceRoot,HideCenter+new Vector3(x,.8f,26),new Vector3(1.8f,1.8f,1.8f),cream);SquishArt.Ball("Snow sculpture head",raceRoot,HideCenter+new Vector3(x,2f,26),new Vector3(1.15f,1.15f,1.15f),cream);HideDecor("Snow sculpture hat",x,2.65f,26,1.25f,.45f,1.25f,wall);}
        }
    }
}
