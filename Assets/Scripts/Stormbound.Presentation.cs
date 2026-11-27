using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class Stormbound {
    bool titleOpen=true, pauseOpen, settingsOpen;
    AudioSource musicSource;
    AudioClip musicClip;
    float musicVolume=.35f, effectsVolume=.7f;
    bool shadowsEnabled=true;
    GUIStyle headingStyle, menuStyle;

    void PreparePresentation(){
        musicVolume=PlayerPrefs.GetFloat("Stormbound.Music",.35f);
        effectsVolume=PlayerPrefs.GetFloat("Stormbound.Effects",.7f);
        shadowsEnabled=PlayerPrefs.GetInt("Stormbound.Shadows",1)!=0;
        musicClip=ComposeMusic();
        musicSource=gameObject.AddComponent<AudioSource>();
        musicSource.clip=musicClip;musicSource.loop=true;musicSource.spatialBlend=0;
        ApplySettings();musicSource.Play();Time.timeScale=0;
    }
    AudioClip ComposeMusic(){
        const int rate=22050, bars=8;
        const float barSeconds=3f;
        int count=(int)(rate*bars*barSeconds);
        var data=new float[count];
        // Original ambient progression. No sampled or transcribed music.
        int[,] chords={{50,57,65},{46,53,62},{48,55,63},{45,52,60},{50,57,65},{43,50,58},{46,53,62},{45,52,64}};
        int[] motif={74,72,69,65,67,65,62,64};
        for(int i=0;i<count;i++){
            double time=i/(double)rate;
            int bar=(int)(time/barSeconds);
            double local=time-bar*barSeconds;
            double fade=Math.Min(1,Math.Min(local/.45,(barSeconds-local)/.45));
            double pad=0;
            for(int j=0;j<3;j++){
                double freq=440*Math.Pow(2,(chords[bar,j]-69)/12.0);
                pad+=Math.Sin(2*Math.PI*freq*time)+.17*Math.Sin(4*Math.PI*freq*time);
            }
            double mTime=local%1.5;
            double mFreq=440*Math.Pow(2,(motif[bar]-69)/12.0);
            double bell=(Math.Sin(2*Math.PI*mFreq*mTime)+.2*Math.Sin(2*Math.PI*mFreq*2.01*mTime))*Math.Exp(-3*mTime)*Math.Min(1,mTime/.035);
            data[i]=(float)(.043*pad*fade+.064*bell);
        }
        var clip=AudioClip.Create("Rain over Lantern Keep (original score)",count,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    void ApplySettings(){
        if(musicSource)musicSource.volume=musicVolume;
        if(audioSource)audioSource.volume=effectsVolume;
        if(moonLight)moonLight.shadows=shadowsEnabled?LightShadows.Soft:LightShadows.None;
    }
    void SaveSettings(){
        PlayerPrefs.SetFloat("Stormbound.Music",musicVolume);
        PlayerPrefs.SetFloat("Stormbound.Effects",effectsVolume);
        PlayerPrefs.SetInt("Stormbound.Shadows",shadowsEnabled?1:0);
        PlayerPrefs.Save();
    }
    bool MenuStopsGameplay(){
        if(Input.GetKeyDown(KeyCode.Escape)&&!titleOpen&&!won&&hp>0){
            if(settingsOpen)settingsOpen=false;
            else {pauseOpen=!pauseOpen;Time.timeScale=pauseOpen?0:1;}
            inventory=false;
        }
        return titleOpen||pauseOpen;
    }
    void DrawMenu(){
        if(!titleOpen&&!pauseOpen)return;
        if(headingStyle==null){
            headingStyle=new GUIStyle(GUI.skin.label){fontSize=30,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            headingStyle.normal.textColor=new Color(.95f,.78f,.40f);
            menuStyle=new GUIStyle(GUI.skin.button){fontSize=17};
        }
        Pixel(new Rect(0,0,Screen.width,Screen.height),new Color(.025f,.045f,.075f,.86f));
        float w=Mathf.Min(420,Screen.width-24),x=(Screen.width-w)/2,y=Mathf.Max(20,(Screen.height-340)/2);
        GUI.Label(new Rect(x,y,w,58),titleOpen?"STORMBOUND":"PAUSE",headingStyle);
        GUI.Label(new Rect(x,y+62,w,35),titleOpen?"THE LANTERN KEEP  |  Kapitel I":"Das Abenteuer ist angehalten.",new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=15});
        if(settingsOpen){
            GUI.Label(new Rect(x,y+108,w,24),"Musiklautstärke");
            musicVolume=GUI.HorizontalSlider(new Rect(x,y+137,w,20),musicVolume,0,1);
            GUI.Label(new Rect(x,y+165,w,24),"Effektlautstärke");
            effectsVolume=GUI.HorizontalSlider(new Rect(x,y+194,w,20),effectsVolume,0,1);
            shadowsEnabled=GUI.Toggle(new Rect(x,y+218,w,30),shadowsEnabled,"Dynamische Schatten");
            ApplySettings();
            if(GUI.Button(new Rect(x,y+260,w,42),"Speichern & zurück",menuStyle)){SaveSettings();settingsOpen=false;}
            return;
        }
        if(GUI.Button(new Rect(x,y+118,w,48),titleOpen?"Abenteuer beginnen":"Fortsetzen",menuStyle)){
            titleOpen=false;pauseOpen=false;Time.timeScale=1;Tell("Eine Nachricht aus der Festung. Folge dem Weg.");
        }
        if(GUI.Button(new Rect(x,y+180,w,44),"Einstellungen",menuStyle))settingsOpen=true;
        if(!titleOpen&&GUI.Button(new Rect(x,y+236,w,44),"Zum Titelbildschirm",menuStyle))SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if(titleOpen&&GUI.Button(new Rect(x,y+236,w,44),"Beenden",menuStyle)){
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}
