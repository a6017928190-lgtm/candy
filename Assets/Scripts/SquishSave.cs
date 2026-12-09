using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SquishPlacedData
{
    public int type;
    public float x, y, z, yaw;
    public SquishPlacedData() { }
    public SquishPlacedData(int type, Vector3 position, float yaw = 0f)
    {
        this.type = type; this.yaw = yaw;
        x = position.x;
        y = position.y;
        z = position.z;
    }
    public Vector3 Position { get { return new Vector3(x, y, z); } }
}

[Serializable]
public class SquishWallData
{
    public int floor, side, color;
    public float width, height, thickness;
    public SquishWallData() {}
    public SquishWallData(int f,int s,int c){floor=f;side=s;color=c;}
}

[Serializable]
public class SquishSave
{
    public int coins = 330;
    public int raceCount;
    public bool personalEconomyMigrated;
    public List<string> raceTitles = new List<string>();
    public List<string> raceClaims = new List<string>();
    public List<int> raceCollection = new List<int>();
    public int[] stock = new int[] { 3, 1, 0, 0, 0, 0, 0, 0, 0, 0 };
    public int outfit = 0;
    public float bestTime = 0;
    public int clears = 0;
    public int checkpointFloor = 0;
    public List<SquishWallData> walls = new List<SquishWallData>();
    public List<int> collectedStars = new List<int>();
    public List<SquishPlacedData> pads = new List<SquishPlacedData>();

    [NonSerialized] public string SaveKey = "SquishyParadise_Solo_v1";
    public static SquishSave Load(string key = "SquishyParadise_Solo_v1")
    {
        SquishSave data = null;
        try
        {
            string value = PlayerPrefs.GetString(key, "");
            if (!string.IsNullOrEmpty(value)) data = JsonUtility.FromJson<SquishSave>(value);
        }
        catch (Exception ex) { Debug.LogWarning("Save read failed: " + ex.Message); }
        if (data == null) data = NewGame();
        if(data.stock == null) data.stock = new int[] { 3,1,0,0,0,0,0,0,0,0 };
        if(data.stock.Length != SquishPad.Names.Length) Array.Resize(ref data.stock,SquishPad.Names.Length);
        if (data.pads == null || data.pads.Count == 0) data.pads = StarterPads();
        if(data.raceTitles==null)data.raceTitles=new List<string>();
        if(data.raceClaims==null)data.raceClaims=new List<string>();
        if(data.raceCollection==null)data.raceCollection=new List<int>();
        if(data.walls==null)data.walls=new List<SquishWallData>();
        if(data.collectedStars==null)data.collectedStars=new List<int>();
        data.walls.RemoveAll(w=>w==null || w.floor<1 || w.floor>data.pads.Count || (w.side!=1 && w.side!=-1));
        data.collectedStars.RemoveAll(f=>f<1 || f>data.pads.Count || f%3!=0);
        data.coins = Mathf.Clamp(data.coins, 0, 999999999);
        data.checkpointFloor = Mathf.Clamp(data.checkpointFloor,0,data.pads.Count)/10*10;
        data.SaveKey=key;
        return data;
    }
    public static SquishSave NewGame()
    {
        SquishSave data = new SquishSave();
        data.pads = StarterPads();
        Array.Resize(ref data.stock,SquishPad.Names.Length);
        return data;
    }
    private static List<SquishPlacedData> StarterPads()
    {
        return new List<SquishPlacedData>
        {
            new SquishPlacedData(0, new Vector3(0f, 0.78f, 12.5f)),
            new SquishPlacedData(1, new Vector3(0.9f, 2.03f, 15.0f)),
            new SquishPlacedData(0, new Vector3(-0.55f, 3.28f, 17.4f))
        };
    }
    public void Save()
    {
        if(string.IsNullOrEmpty(SaveKey))return;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
    public static void Clear()
    {
        PlayerPrefs.DeleteKey("SquishyParadise_Solo_v1");
        PlayerPrefs.Save();
    }
}
