using UnityEngine;

/// <summary>
/// Gentle, original ASMR-style toy sounds. Six platform materials, two slight variations
/// each, plus a separate hand-squeeze sound in the workshop.
/// The WAV assets are included in Assets/Resources/Audio (no network or plug-ins needed).
/// </summary>
public class SquishSfx : MonoBehaviour
{
    private static SquishSfx current;
    private const string VolumeKey = "SquishyParadise_ASMRVolume_v1";
    private static readonly float[] VolumeSteps = { .65f, 1f, .35f, 0f };
    private AudioSource[] voices;
    private AudioClip[,] padClips = new AudioClip[SquishPad.Names.Length, 2];
    private AudioClip[] squeezeClips = new AudioClip[2];
    private AudioClip buyClip;
    private AudioClip chopClip;
    private AudioClip timberClip;
    private AudioClip winClip;
    private int nextVoice;
    private float volume = .65f;

    public static string VolumeLabel
    {
        get
        {
            float v = current == null ? PlayerPrefs.GetFloat(VolumeKey, .65f) : current.volume;
            if(v < .02f) return "靜音";
            if(v < .5f) return "輕聲 35%";
            if(v < .9f) return "柔和 65%";
            return "清晰 100%";
        }
    }

    private void Awake()
    {
        if(current != null && current != this) { Destroy(gameObject); return; }
        current = this;
        volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .65f));
        voices = new AudioSource[5];
        for(int i=0;i<voices.Length;i++)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = false;
            s.spatialBlend = 0f; // Consistent volume when the camera is high above the tower.
            s.volume = volume;
            voices[i] = s;
        }
        string[] names = { "Mochi", "Pudding", "Jelly", "Marshmallow", "Bunny", "Slime", "CrispyToast", "CrispyFlower", "CrispyEgg", "CrispyWatermelon", "CrispyStrawberry", "CrispyStar", "CrispyCrystal", "CrispyRainbow", "CrispyPopsicle" };
        for(int k=0;k<names.Length;k++)
            for(int v=0;v<2;v++)
                padClips[k,v] = Resources.Load<AudioClip>("Audio/Squish_"+names[k]+"_"+(v+1));
        for(int v=0;v<2;v++)
            squeezeClips[v] = Resources.Load<AudioClip>("Audio/Squish_Workshop_"+(v+1));

        // Tiny UI cues remain generated in Unity, so everything is self-contained.
        chopClip=Resources.Load<AudioClip>("Audio/Tree_Chop");
        timberClip=Resources.Load<AudioClip>("Audio/Tree_Fall");
        buyClip = MakeCue("shop plink", .24f, 520f, 730f, false);
        winClip = MakeCue("tower completed", .84f, 460f, 690f, true);
        if(padClips[0,0] == null)
            Debug.LogWarning("Squishy ASMR sound files missing: check Assets/Resources/Audio.");
    }

    private static AudioClip MakeCue(string name,float seconds,float f0,float f1,bool win)
    {
        const int sampleRate = 22050;
        int count = Mathf.CeilToInt(sampleRate * seconds);
        AudioClip clip = AudioClip.Create(name,count,1,sampleRate,false);
        float[] buffer = new float[count];
        double phase = 0d;
        for(int i=0;i<count;i++)
        {
            float p = (float)i/count;
            float freq = Mathf.Lerp(f0,f1,p);
            if(win && p > .5f) freq *= 1.25f;
            phase += freq * 2.0 * Mathf.PI/sampleRate;
            float env = Mathf.Min(1f,p*65f)*Mathf.Pow(1f-p,2f);
            buffer[i] = Mathf.Sin((float)phase)*env*.27f;
        }
        clip.SetData(buffer,0);
        return clip;
    }

    private void OneShot(AudioClip clip, float gain, float pitchVariation)
    {
        if(clip == null || volume <= .005f) return;
        AudioSource s = voices[nextVoice++ % voices.Length];
        // Alternating voices lets two closely spaced landings overlap naturally.
        s.Stop();
        s.clip = clip;
        s.volume = Mathf.Clamp01(volume * gain);
        s.pitch = Random.Range(1f-pitchVariation, 1f+pitchVariation);
        s.Play();
    }

    public static void PlayLanding(SquishKind kind, float impact)
    {
        if(current == null) return;
        int k = Mathf.Clamp((int)SquishPad.BaseShape(kind),0,14);
        AudioClip clip = current.padClips[k,Random.Range(0,2)];
        float level = Mathf.Lerp(.52f,.85f,Mathf.Clamp01(impact));
        // Marshmallow stays particularly quiet, slime is a little more textured.
        if(kind == SquishKind.CloudMarshmallow) level *= .72f;
        current.OneShot(clip,level,.045f);
    }

    public static void PlaySqueeze()
    {
        if(current == null)return;
        current.OneShot(current.squeezeClips[Random.Range(0,2)],.88f,.045f);
    }

    public static void PlayChop(bool final)
    {
        if(current!=null) current.OneShot(final?current.timberClip:current.chopClip,.8f,.08f);
    }
    public static void PlayBuy()
    {
        if(current != null) current.OneShot(current.buyClip,.57f,.025f);
    }

    public static void PlayWin()
    {
        if(current != null) current.OneShot(current.winClip,.72f,.025f);
    }

    public static void NextVolume()
    {
        float existing = current == null ? PlayerPrefs.GetFloat(VolumeKey,.65f) : current.volume;
        int closest = 0;
        float diff = float.MaxValue;
        for(int i=0;i<VolumeSteps.Length;i++)
        {
            float d = Mathf.Abs(existing-VolumeSteps[i]);
            if(d<diff) { closest=i;diff=d; }
        }
        float value = VolumeSteps[(closest+1)%VolumeSteps.Length];
        if(current!=null)current.volume=value;
        PlayerPrefs.SetFloat(VolumeKey,value);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if(current == this) current = null;
    }
}
