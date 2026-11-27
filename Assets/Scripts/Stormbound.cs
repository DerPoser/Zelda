using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class Stormbound : MonoBehaviour {
    class Enemy {
        public Transform root;
        public Vector3 home;
        public int hp = 2;
        public float hitAt;
        public Renderer body;
    }
    readonly List<Enemy> enemies = new List<Enemy>();
    readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
    readonly List<GameObject> lamps = new List<GameObject>();
    CharacterController controller;
    Transform hero, sword, cameraRig, rain, prisoner;
    GameObject entrance, keyGate, cellGate, chestLid, switchLever;
    Camera cam;
    AudioSource audioSource;
    AudioClip swing, hit, chime, rainLoop;
    Vector3 facing = Vector3.forward;
    int hp = 6;
    bool key, gate, powered, rescued, won;
    float attackAt = -10f, hurtAt = -10f, noticeUntil;
    string notice = "";
    System.Random rng = new System.Random(427);
    readonly Color stone = new Color(.28f,.34f,.37f);
    readonly Color darkStone = new Color(.14f,.18f,.22f);
    readonly Color wood = new Color(.30f,.18f,.10f);
    readonly Color gold = new Color(.95f,.66f,.22f);
    readonly Color grass = new Color(.15f,.29f,.23f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap() {
        if (FindObjectOfType<Stormbound>() == null) new GameObject("Stormbound").AddComponent<Stormbound>();
    }

    Material Mat(Color c) {
        if (mats.TryGetValue(c, out var m)) return m;
        var template = Resources.Load<Material>("AdventureStandard");
        m = template ? new Material(template) : new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", .15f);
        mats[c] = m;
        return m;
    }
    GameObject Shape(string name, PrimitiveType type, Vector3 p, Vector3 scale, Color color, bool solid = false, Transform parent = null) {
        var o = GameObject.CreatePrimitive(type);
        o.name = name;
        if (parent) o.transform.SetParent(parent, false);
        o.transform.localPosition = p;
        o.transform.localScale = scale;
        o.GetComponent<Renderer>().sharedMaterial = Mat(color);
        if (!solid) { var c = o.GetComponent<Collider>(); if (c) c.enabled = false; }
        return o;
    }
    GameObject Box(string n,float x,float y,float z,float sx,float sy,float sz,Color c,bool solid=false,Transform parent=null) =>
        Shape(n,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(sx,sy,sz),c,solid,parent);
    void Wall(float x,float z,float sx,float sz,Color c) {
        Box("Masonry",x,1.25f,z,sx,2.5f,sz,c,true);
        Box("Cornice",x,2.52f,z,sx+.12f,.14f,sz+.12f,darkStone);
        int count = Mathf.Max(1,Mathf.RoundToInt(Mathf.Max(sx,sz)/1.4f));
        for(int i=0;i<count;i++) {
            float t=(i+.5f)/count-.5f;
            Box("Stone joint",x+(sx>sz?t*sx:0),1.8f,z+(sz>=sx?t*sz:0),sx>sz?.045f:sx+.02f,.8f,sz>=sx?.045f:sz+.02f,darkStone);
        }
    }
    void CrossWall(float z,float halfWidth,Color color) {
        float width=halfWidth-1.35f;
        Wall(-(halfWidth+1.35f)/2,z,width,.55f,color);
        Wall((halfWidth+1.35f)/2,z,width,.55f,color);
    }
    void Torch(float x,float z) {
        Box("Sconce",x,.95f,z,.18f,1.9f,.18f,wood);
        Shape("Flame",PrimitiveType.Sphere,new Vector3(x,2,z),new Vector3(.28f,.45f,.28f),gold);
        var o = new GameObject("Lantern glow"); o.transform.position=new Vector3(x,2,z);
        var l=o.AddComponent<Light>(); l.type=LightType.Point;l.color=new Color(1,.61f,.24f);l.intensity=2.1f;l.range=7;
        lamps.Add(o);
    }
    void Tree(float x,float z,float s) {
        Shape("Trunk",PrimitiveType.Cylinder,new Vector3(x,s,z),new Vector3(.48f*s,s,.48f*s),wood,true);
        for(int i=0;i<3;i++) Shape("Crown",PrimitiveType.Sphere,new Vector3(x,2*s+i*.42f*s,z),Vector3.one*(2.1f*s-i*.35f*s),new Color(.09f,.23f+i*.025f,.17f));
    }
    void Floor(float x,float z,float width,float depth,Color c) {
        Box("Ground",x,-.22f,z,width,.44f,depth,c,true);
        for(float xx=x-width/2+1;xx<x+width/2;xx+=2)
            for(float zz=z-depth/2+1;zz<z+depth/2;zz+=2) {
                var k=rng.Next(5)*.014f;
                Box("Paving",xx,.012f,zz,1.94f,.022f,1.94f,c+new Color(k,k,k,0));
            }
    }
    void BuildWorld() {
        RenderSettings.ambientLight=new Color(.38f,.43f,.56f);
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.075f,.10f,.15f);
        RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.027f;
        var moon=new GameObject("Moonlight");moon.transform.rotation=Quaternion.Euler(48,-35,0);
        var light=moon.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(.62f,.75f,1);light.intensity=.95f;light.shadows=LightShadows.Soft;moonLight=light;
        Floor(0,-13.5f,28,27,grass);
        Floor(0,16,16,32,stone);
        Floor(0,33,16,2,stone);
        Wall(-14,-12,.5f,30,darkStone);Wall(14,-12,.5f,30,darkStone);Wall(0,-27,28,.5f,darkStone);
        for(int i=0;i<10;i++) {float z=-25+i*2.5f;Tree(-11,z,.9f+(float)rng.NextDouble()*.25f);Tree(11,z,1.05f);}
        Box("Rain-worn path",0,.025f,-8,3,.04f,16,new Color(.30f,.34f,.32f));
        // Roofless cutaway house, with visible doorway.
        Box("House floor",0,.04f,-20,8,.08f,8,wood,true);
        Wall(-4,-20,.5f,8,wood);Wall(4,-20,.5f,8,wood);Wall(0,-24,8,.5f,wood);
        CrossWall(-16,4,wood);
        Box("Bed",-2,.45f,-22,1.6f,.85f,2.5f,wood,true);
        Box("Blanket",-2,.92f,-22,1.5f,.18f,2.2f,new Color(.35f,.19f,.43f));
        Box("Pillow",-2,1.02f,-22.75f,1.35f,.18f,.6f,Color.white);
        Box("Table",2,.7f,-22,1.7f,1.4f,1.4f,wood,true);Torch(3,-23);
        for(int i=0;i<6;i++) {Box("Fence post",-5+i*2,.45f,-12,.18f,.9f,.18f,wood);}
        // Fortress walls and towers.
        Wall(-8,17,.65f,34,darkStone);Wall(8,17,.65f,34,darkStone);Wall(0,34,16,.5f,darkStone);
        Wall(-11,0,6,.55f,darkStone);Wall(11,0,6,.55f,darkStone);
        CrossWall(0,8,darkStone);CrossWall(14,8,darkStone);CrossWall(24,8,darkStone);
        Wall(-4,32,5,.6f,darkStone);Wall(4,32,5,.6f,darkStone);
        for(int side=-1;side<=1;side+=2) {
            for(int z=0;z<=32;z+=8) {
                Shape("Tower",PrimitiveType.Cylinder,new Vector3(side*8,1.65f,z),new Vector3(1.8f,1.65f,1.8f),stone,true);
                Shape("Tower cap",PrimitiveType.Cylinder,new Vector3(side*8,3.45f,z),new Vector3(2,.18f,2),darkStone);
            }
            for(int z=3;z<30;z+=6) Torch(side*6.9f,z);
        }
        entrance=Box("Entrance arch lintel",0,2.75f,0,2.9f,.45f,.7f,stone);
        keyGate=Box("Locked iron gate",0,1.25f,14,2.65f,2.5f,.4f,darkStone,true);
        cellGate=Box("Cell gate",0,1.25f,24,2.65f,2.5f,.4f,darkStone,true);
        for(int i=-2;i<=2;i++) {
            Box("Gate brass bar",i*.48f,0,-.56f,.07f,.94f,.1f,gold,false,keyGate.transform);
            Box("Cell iron bar",i*.48f,0,-.56f,.07f,.94f,.1f,stone,false,cellGate.transform);
        }
        Box("Chest",5,.36f,9,1.25f,.72f,.8f,wood,true);
        chestLid=Box("Chest lid",5,.79f,9,1.32f,.22f,.85f,gold);
        Box("Switch pedestal",-5,.5f,20,.9f,1,.9f,stone,true);
        switchLever=Box("Switch lever",-5,1.15f,20,.16f,.65f,.16f,gold);
        for(int i=0;i<4;i++) {Box("Pillar",i%2==0?-4:4,1.2f,4+(i/2)*4,.8f,2.4f,.8f,stone,true);}
        SpawnEnemy(-3,5);SpawnEnemy(3,7);SpawnEnemy(2,18);SpawnEnemy(-2,21);
        prisoner=Person("Captive",new Vector3(0,0,28),new Color(.55f,.29f,.61f),false);
        Box("Exit marker",0,.04f,32,2.6f,.07f,1.7f,gold);
    }
    Transform Person(string name,Vector3 pos,Color c,bool armed) {
        var root=new GameObject(name).transform;root.position=pos;
        Shape("Coat",PrimitiveType.Capsule,new Vector3(0,.85f,0),new Vector3(.66f,.62f,.5f),c,false,root);
        Shape("Head",PrimitiveType.Sphere,new Vector3(0,1.51f,0),Vector3.one*.42f,new Color(.73f,.56f,.40f),false,root);
        Shape("Hair / cap",PrimitiveType.Sphere,new Vector3(0,1.67f,-.03f),new Vector3(.46f,.20f,.46f),darkStone,false,root);
        Box("Belt",0,.65f,0,.67f,.12f,.52f,wood,false,root);
        Box("Buckle",0,.65f,.28f,.16f,.14f,.055f,gold,false,root);
        for(int s=-1;s<=1;s+=2) {
            Box("Eye",s*.087f,1.54f,.196f,.043f,.047f,.025f,darkStone,false,root);
            var leg=new GameObject("Leg pivot").transform;leg.SetParent(root,false);leg.localPosition=new Vector3(s*.2f,.58f,0);
            Box("Trouser",0,-.16f,0,.21f,.34f,.21f,wood,false,leg);
            Box("Boot",0,-.42f,.045f,.24f,.32f,.39f,darkStone,false,leg);
            MarkLimb(leg,s<0?0:Mathf.PI,24);
            var arm=new GameObject("Arm pivot").transform;arm.SetParent(root,false);arm.localPosition=new Vector3(s*.37f,1.15f,0);
            Shape("Sleeve",PrimitiveType.Capsule,new Vector3(s*.035f,-.23f,0),new Vector3(.21f,.29f,.21f),c,false,arm);
            Shape("Glove",PrimitiveType.Sphere,new Vector3(s*.04f,-.49f,0),Vector3.one*.18f,wood,false,arm);
            MarkLimb(arm,s<0?Mathf.PI:0,16);
        }
        if(armed) {
            var pivot=new GameObject("Weapon pivot").transform;pivot.SetParent(root,false);pivot.localPosition=new Vector3(.48f,.80f,0);
            Box("Hilt",0,0,.13f,.11f,.11f,.28f,wood,false,pivot);
            Box("Guard",0,0,.28f,.31f,.09f,.10f,gold,false,pivot);
            Box("Blade",0,0,.65f,.12f,.06f,.68f,new Color(.8f,.85f,.9f),false,pivot);
            Box("Blade ridge",0,.037f,.65f,.035f,.018f,.66f,Color.white,false,pivot);
            var tip=Box("Blade tip",0,0,1.02f,.085f,.055f,.085f,new Color(.8f,.85f,.9f),false,pivot);tip.transform.localRotation=Quaternion.Euler(0,45,0);
            MarkLimb(pivot,0,4,true);
            Box("Shield",-.49f,.89f,.20f,.40f,.56f,.12f,bronze,false,root);
            Shape("Shield boss",PrimitiveType.Sphere,new Vector3(-.49f,.89f,.28f),new Vector3(.18f,.18f,.10f),gold,false,root);
        }
        return root;
    }
    void SpawnEnemy(float x,float z) {
        var p=new Vector3(x,0,z);
        var t=Person("Watchman",p,new Color(.57f,.23f,.20f),true);
        enemies.Add(new Enemy{root=t,home=p,body=t.Find("Coat").GetComponent<Renderer>()});
    }
    AudioClip Tone(string n,float duration,float start,float end,float volume,bool noise=false) {
        int count=(int)(22050*duration);var samples=new float[count];double phase=0;
        var random=new System.Random(12);
        for(int i=0;i<count;i++){float t=i/(float)count;phase+=2*Math.PI*Mathf.Lerp(start,end,t)/22050;float env=noise?1:Mathf.Sin(t*Mathf.PI)*(1-t);samples[i]=(noise?(float)(random.NextDouble()*2-1): (float)Math.Sin(phase))*env*volume;}
        var clip=AudioClip.Create(n,count,1,22050,false);clip.SetData(samples,0);return clip;
    }
    void Start() {
        BuildWorld();DressWorld();AddCombatContent();
        hero=Person("Lantern keeper",new Vector3(0,0,-20),new Color(.15f,.46f,.48f),true);
        sword=hero.Find("Weapon pivot");ArtPass();
        controller=hero.gameObject.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.34f;controller.center=new Vector3(0,.9f,0);controller.stepOffset=.25f;
        cam=Camera.main;
        if(!cam){var o=new GameObject("Adventure camera");o.tag="MainCamera";cam=o.AddComponent<Camera>();o.AddComponent<AudioListener>();}
        cameraRig=cam.transform;cam.orthographic=true;cam.orthographicSize=8.7f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;
        cameraRig.position=hero.position+new Vector3(0,13,-11);cameraRig.rotation=Quaternion.Euler(50,0,0);
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;
        swing=Tone("Swing",.13f,420,120,.25f);hit=Tone("Hit",.16f,150,55,.4f);chime=Tone("Chime",.45f,520,960,.25f);
        thunder=Tone("Thunder",1.5f,75,25,.22f);
        thunderAt=Time.time+6;
        rainLoop=Tone("Rain",3,0,0,.035f,true);audioSource.clip=rainLoop;audioSource.loop=true;audioSource.Play();
        var emitter=new GameObject("Rain");rain=emitter.transform;
        var ps=emitter.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=.9f;main.startSpeed=14;main.startSize=.035f;main.startColor=new Color(.67f,.8f,1,.5f);main.maxParticles=1800;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=ps.emission;emission.rateOverTime=650;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(24,24,1);
        rain.rotation=Quaternion.Euler(90,0,0);rain.position=hero.position+Vector3.up*9;
        var pr=ps.GetComponent<ParticleSystemRenderer>();pr.renderMode=ParticleSystemRenderMode.Stretch;pr.lengthScale=3;pr.velocityScale=.15f;
        var rainTemplate=Resources.Load<Material>("AdventureRain");var rm=rainTemplate?new Material(rainTemplate):new Material(Shader.Find("Sprites/Default"));pr.sharedMaterial=rm;ps.Play();
        PreparePresentation();Tell("Eine Nachricht aus der Festung. Folge dem Weg durch den Regen.");
    }
    void Tell(string s){notice=s;noticeUntil=Time.time+5;}
    float Dist(Transform t)=>Vector3.Distance(hero.position,t.position);
    void Play(AudioClip c){if(c)audioSource.PlayOneShot(c);}
    bool FirstRoomClear(){foreach(var e in enemies)if(e.home.z<14&&e.hp>0)return false;return true;}
    bool SecondRoomClear(){foreach(var e in enemies)if(e.home.z>14&&e.hp>0)return false;return true;}
    void Interact(){
        Vector3 p=hero.position;
        if(Vector3.Distance(p,new Vector3(5,0,9))<2.1f&&!key){
            if(!FirstRoomClear()){Tell("Besiege zuerst die Wächter.");return;}
            key=true;chestLid.transform.Rotate(45,0,0);chestLid.transform.position+=Vector3.up*.25f;Play(chime);Tell("Du hast den Messingschlüssel gefunden.");return;
        }
        if(Vector3.Distance(p,new Vector3(0,0,14))<2.5f&&!gate){
            if(!key){Tell("Das Tor braucht einen Schlüssel.");return;}
            gate=true;keyGate.SetActive(false);Play(chime);SetCheckpoint(2,new Vector3(0,0,15.5f));return;
        }
        if(Vector3.Distance(p,new Vector3(-5,0,20))<2.2f&&!powered){
            if(!SecondRoomClear()){Tell("Die Wachen versperren den Mechanismus.");return;}
            if(!aPressed||!bPressed){Tell("Aktiviere zuerst beide Runenplatten.");return;}
            powered=true;switchLever.transform.Rotate(0,0,55);cellGate.SetActive(false);Play(chime);SetCheckpoint(3,new Vector3(0,0,25.5f));return;
        }
        if(!rescued&&powered&&Dist(prisoner)<2.2f){if(!bossDefeated){Tell("Besiege zuerst den Eisenwächter.");return;}rescued=true;Play(chime);Tell("Gefangene befreit. Erreiche den Ausgang im Norden.");return;}
        Tell("Hier gibt es nichts zu benutzen.");
    }
    void Attack(){
        if(blocking||Time.time<dashUntil||Time.time-attackAt<.48f)return;attackAt=Time.time;Play(swing);HitExtras();
        foreach(var e in enemies){
            if(e.hp<=0)continue;
            Vector3 delta=e.root.position-hero.position;delta.y=0;
            if(delta.magnitude<2.0f&&Vector3.Dot(facing,delta.normalized)>.05f){
                e.hp--;Play(hit);
                if(e.hp<=0){e.root.gameObject.SetActive(false);SpawnLoot(e.root.position,false);}
                else {e.hitAt=Time.time+.3f;e.body.sharedMaterial=Mat(Color.white);}
            }
        }
    }
    void Update(){
        if(!hero)return;
        if(MenuStopsGameplay())return;
        if(won){if(Input.GetKeyDown(KeyCode.R))SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);return;}
        if(hp<=0){if(Input.GetKeyDown(KeyCode.R))Respawn();return;}
        float dt=Time.deltaTime;
        var d=new Vector3((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),0,(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
        if(d.sqrMagnitude>.01f){d.Normalize();facing=d;hero.rotation=Quaternion.Slerp(hero.rotation,Quaternion.LookRotation(d),dt*18);}
        Vector3 motion=CombatInput(d);
        controller.Move((motion*5.0f+Vector3.down*8)*dt);
        if(Input.GetKeyDown(KeyCode.Space)||Input.GetMouseButtonDown(0))Attack();
        if(Input.GetKeyDown(KeyCode.E))Interact();
        AnimatePerson(hero,d.sqrMagnitude>.01f,Time.time-attackAt<.27f);
        if(hero.position.z>1 && hero.position.z<13 && Mathf.Abs(hero.position.x)<7)SetCheckpoint(1,new Vector3(0,0,1.5f));
        UpdatePlates();StormEffects();TickExtras(dt);TickArt();
        foreach(var e in enemies){
            if(e.hp<=0)continue;
            if(Time.time>=e.hitAt)e.body.sharedMaterial=Mat(new Color(.57f,.23f,.20f));
            Vector3 delta=hero.position-e.root.position;delta.y=0;
            bool sameRoom=(e.home.z<14&&hero.position.z>1&&hero.position.z<13.3f)||(e.home.z>14&&hero.position.z>14.7f&&hero.position.z<23.3f);
            AnimatePerson(e.root,sameRoom&&delta.magnitude>1.15f&&delta.magnitude<7,false);
            if(!sameRoom||delta.magnitude>7)continue;
            e.root.rotation=Quaternion.LookRotation(delta.sqrMagnitude>.01f?delta:Vector3.forward);
            if(delta.magnitude>1.15f) {
                Vector3 step=delta.normalized*2.1f*dt;
                if(!Physics.SphereCast(e.root.position+Vector3.up*.6f,.28f,step.normalized,out var obstacle,step.magnitude+.14f))e.root.position+=step;
            } else if(Time.time-hurtAt>1.2f){Damage(1,e.root.position);}
        }
        if(hero.position.y < -5)Respawn();
        if(rescued&&hero.position.z>31.1f&&Mathf.Abs(hero.position.x)<2.2f){won=true;Play(chime);}
        rain.position=hero.position+Vector3.up*9;
        for(int i=0;i<lamps.Count;i++)lamps[i].GetComponent<Light>().intensity=1.8f+.25f*Mathf.Sin(Time.time*7+i);
    }
    void OnDestroy(){Time.timeScale=1;ReleaseArt();foreach(var clip in new[]{swing,hit,chime,rainLoop,thunder,musicClip})if(clip)Destroy(clip);}
    void LateUpdate(){if(hero&&cameraRig)cameraRig.position=Vector3.Lerp(cameraRig.position,hero.position+new Vector3(0,13,-11),1-Mathf.Exp(-6*Time.deltaTime));}
    string Objective()=>checkpointStage==0?"Verlasse das Haus und erreiche die Festung.":!key?"Besiege die Wächter und öffne die Truhe.":!gate?"Öffne das innere Tor mit E.":!powered?"Besiege die Wachen, aktiviere beide Runen und den Hebel ("+((aPressed?1:0)+(bPressed?1:0))+"/2).":!bossDefeated?"Besiege den Eisenwächter.":!rescued?"Befreie die Gefangene mit E.":"Erreiche den goldenen Ausgang.";
    void OnGUI(){
        if(!hero)return;
        if(titleOpen||pauseOpen){DrawMenu();return;}
        GUI.Box(new Rect(14,14,Mathf.Min(560,Screen.width-28),96),"");
        var label=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true};
        GUI.Label(new Rect(26,22,500,25),"STORMBOUND  |  LP "+hp+" / 6  |  Schlüssel: "+(key?"1":"0")+"  |  Tränke: "+potions,label);
        GUI.Label(new Rect(26,49,Mathf.Min(520,Screen.width-50),48),Objective(),label);
        if(Time.time<noticeUntil)GUI.Box(new Rect(14,Screen.height-92,Screen.width-28,44),notice);
        GUI.Label(new Rect(16,Screen.height-50,Screen.width-30,40),"WASD: Bewegung | Leertaste: Angriff | E: Interaktion\nShift: Schild | Strg: Ausweichen | Q: Heilung | Tab: Inventar");
        DrawExtraHUD();
        if(hp<=0||won){GUI.Box(new Rect(Screen.width/2-180,Screen.height/2-55,360,110),(won?"MISSION ABGESCHLOSSEN":"DU BIST GEFALLEN")+"\n\nR: Fortsetzen / Neustart");}
    }
}
