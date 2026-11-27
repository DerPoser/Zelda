using System.Collections.Generic;
using UnityEngine;

public sealed partial class Stormbound {
    sealed class Loot {
        public Transform root;
        public Vector3 origin;
        public bool potion;
    }
    sealed class Breakable {
        public GameObject root;
        public bool potion;
    }
    readonly List<Loot> drops=new List<Loot>();
    readonly List<Breakable> breakables=new List<Breakable>();
    int coins, potions=1;
    bool blocking, inventory;
    float dashUntil=-1, dashReady, bossWindup, bossRecovery;
    Vector3 dashDirection, bossAim;
    Transform boss, bossMarker;
    int bossHp=8;
    bool bossActive, bossDefeated;
    Renderer bossBody;
    GameObject bossGate;
    static readonly Color crimson=new Color(.62f,.10f,.18f);

    void AddCombatContent() {
        // Separate breakable roots keep all decorative meshes and collision together.
        for(int i=0;i<6;i++){
            float x=i%2==0?-5.4f:5.4f;
            float z=2+(i/2)*3.2f;
            var root=new GameObject("Breakable supply crate");
            root.transform.position=new Vector3(x,0,z);
            Box("Crate",0,.43f,0,.86f,.86f,.86f,wood,true,root.transform);
            for(int s=-1;s<=1;s+=2) {
                Box("Metal strap",s*.31f,.44f,.445f,.09f,.80f,.035f,bronze,false,root.transform);
                Box("Metal strap",s*.31f,.44f,-.445f,.09f,.80f,.035f,bronze,false,root.transform);
            }
            breakables.Add(new Breakable{root=root,potion=i==0||i==4});
        }
        boss=Person("The Iron Warden",new Vector3(0,0,28.5f),crimson,true);
        boss.localScale=Vector3.one*1.45f;
        bossBody=boss.Find("Coat").GetComponent<Renderer>();
        Box("Iron crest",0,1.78f,0,.15f,.26f,.48f,bronze,false,boss);
        bossGate=Box("Warden exit barrier",0,1.15f,31.5f,2.7f,2.3f,.35f,darkStone,true);
        // Keep the captive away from the boss spawn and attack telegraph.
        prisoner.position=new Vector3(-4,0,29);
        bossMarker=Shape("Warden attack warning",PrimitiveType.Cylinder,new Vector3(0,.045f,28),new Vector3(5,.018f,5),crimson).transform;
        bossMarker.gameObject.SetActive(false);
        boss.gameObject.SetActive(false);
    }
    void SpawnLoot(Vector3 point,bool potion) {
        point.y=.48f;
        var root=new GameObject(potion?"Healing flask":"Amber shard").transform;root.position=point;
        if(potion) {
            Shape("Flask",PrimitiveType.Sphere,new Vector3(0,0,0),new Vector3(.32f,.43f,.32f),new Color(.84f,.18f,.31f),false,root);
            Box("Stopper",0,.23f,0,.15f,.13f,.15f,wood,false,root);
        } else {
            var gem=Box("Shard",0,0,0,.26f,.26f,.26f,gold,false,root);
            gem.transform.localRotation=Quaternion.Euler(45,0,45);
        }
        drops.Add(new Loot{root=root,origin=point,potion=potion});
    }
    bool InArc(Vector3 target,float range) {
        Vector3 d=target-hero.position;d.y=0;
        return d.magnitude<=range&&(d.sqrMagnitude<.01f||Vector3.Dot(facing,d.normalized)>.05f);
    }
    void HitExtras() {
        foreach(var b in breakables) {
            if(!b.root.activeSelf||!InArc(b.root.transform.position,2.1f))continue;
            b.root.SetActive(false);SpawnLoot(b.root.transform.position,b.potion);Play(hit);
        }
        if(!bossActive||bossDefeated||!InArc(boss.position,2.5f))return;
        // The boss is vulnerable only after a completed attack.
        if(Time.time>=bossRecovery){Tell("Warte auf die Angriffspause des Wächters.");return;}
        bossHp--;Play(hit);
        if(bossHp<=0){
            bossDefeated=true;bossActive=false;boss.gameObject.SetActive(false);
            bossMarker.gameObject.SetActive(false);bossGate.SetActive(false);
            SpawnLoot(boss.position,false);Play(chime);Tell("Der Eisenwächter ist besiegt. Befreie die Gefangene.");
        }
    }
    void Damage(int amount,Vector3 source) {
        if(Time.time-hurtAt<.75f||Time.time<dashUntil)return;
        Vector3 delta=source-hero.position;delta.y=0;
        if(blocking&&Vector3.Dot(facing,delta.normalized)>.25f){
            hurtAt=Time.time;Play(swing);Tell("Geblockt!");return;
        }
        hp=Mathf.Max(0,hp-amount);hurtAt=Time.time;Play(hit);Tell("Treffer!");
    }
    Vector3 CombatInput(Vector3 movement) {
        if(Input.GetKeyDown(KeyCode.Tab))inventory=!inventory;
        blocking=Input.GetMouseButton(1)||Input.GetKey(KeyCode.LeftShift);
        if(Input.GetKeyDown(KeyCode.Q)&&potions>0&&hp<6){
            potions--;hp=Mathf.Min(6,hp+3);Play(chime);Tell("Heiltrank benutzt.");
        }
        if(Input.GetKeyDown(KeyCode.LeftControl)&&Time.time>=dashReady&&!blocking){
            dashDirection=movement.sqrMagnitude>.01f?movement.normalized:facing;
            dashUntil=Time.time+.19f;dashReady=Time.time+.85f;
        }
        if(Time.time<dashUntil)return dashDirection*2.4f;
        return movement*(blocking?.48f:1f);
    }
    void TickExtras(float dt) {
        for(int i=drops.Count-1;i>=0;i--){
            var item=drops[i];
            item.root.position=item.origin+Vector3.up*Mathf.Sin(Time.time*3+i)*.12f;
            item.root.Rotate(0,dt*100,0);
            if(FlatDistance(hero.position,item.root.position)>.72f)continue;
            if(item.potion){potions++;Tell("Heiltrank gefunden.");}else{coins++;Tell("Bernsteinsplitter gefunden.");}
            Destroy(item.root.gameObject);drops.RemoveAt(i);Play(chime);
        }
        if(powered&&!bossDefeated&&!bossActive&&hero.position.z>25){
            bossActive=true;boss.gameObject.SetActive(true);bossRecovery=0;bossWindup=0;
            Tell("Der Eisenwächter! Weiche seiner roten Angriffszone aus.");
        }
        if(!bossActive)return;
        Vector3 delta=hero.position-boss.position;delta.y=0;
        if(delta.sqrMagnitude>.01f)boss.rotation=Quaternion.LookRotation(delta);
        if(bossWindup>0){
            if(Time.time>=bossWindup){
                if(FlatDistance(hero.position,bossAim)<2.5f)Damage(bossHp<=4?2:1,boss.position);
                bossWindup=0;bossRecovery=Time.time+(bossHp<=4?1.1f:1.55f);
                bossMarker.gameObject.SetActive(false);Play(hit);
            }
            return;
        }
        if(Time.time<bossRecovery){bossBody.sharedMaterial=Mat(new Color(.9f,.55f,.26f));return;}
        bossBody.sharedMaterial=Mat(crimson);
        if(delta.magnitude>2.2f){
            Vector3 step=delta.normalized*(bossHp<=4?3.0f:1.9f)*dt;
            Vector3 next=boss.position+step;
            next.x=Mathf.Clamp(next.x,-6,6);next.z=Mathf.Clamp(next.z,25.2f,30.3f);
            if(!Physics.SphereCast(boss.position+Vector3.up*.65f,.35f,step.normalized,out var obstacle,step.magnitude+.10f))boss.position=next;
            AnimatePerson(boss,true,false);
        }else{
            bossAim=boss.position+delta.normalized*1.5f;
            bossMarker.position=new Vector3(bossAim.x,.065f,bossAim.z);bossMarker.gameObject.SetActive(true);
            bossWindup=Time.time+(bossHp<=4?.55f:.9f);
            AnimatePerson(boss,false,false);
        }
    }
    void ResetCombatAfterDeath() {
        blocking=false;inventory=false;dashUntil=-1;dashReady=0;
        if(bossActive&&!bossDefeated){
            bossActive=false;boss.gameObject.SetActive(false);boss.position=new Vector3(0,0,28.5f);
            bossHp=8;bossWindup=0;bossRecovery=0;bossMarker.gameObject.SetActive(false);
        }
    }
    void Pixel(Rect rect,Color color){Color old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
    void MapDot(Rect r,Vector3 p,Color color,float size){
        float x=r.x+(p.x+14)/28*r.width;
        float y=r.y+(34-p.z)/61*r.height;
        Pixel(new Rect(x-size/2,y-size/2,size,size),color);
    }
    void DrawExtraHUD(){
        if(Screen.width>=760){
            Rect map=new Rect(Screen.width-156,30,126,240);
            Pixel(new Rect(map.x-8,map.y-14,map.width+16,map.height+36),new Color(.04f,.07f,.10f,.94f));
            Pixel(map,new Color(.10f,.20f,.18f));
            Pixel(new Rect(map.x+27,map.y,72,map.height*34/61),new Color(.29f,.32f,.35f));
            foreach(var e in enemies)if(e.hp>0)MapDot(map,e.root.position,crimson,5);
            if(!bossDefeated&&powered)MapDot(map,boss.position,crimson,8);
            MapDot(map,hero.position,Color.white,7);
            GUI.Label(new Rect(map.x,map.y+map.height+2,map.width,20),"N ↑   Festung");
        }
        if(bossActive){
            float w=Mathf.Min(Screen.width-40,370), x=(Screen.width-w)/2;
            GUI.Box(new Rect(x,115,w,52),"EISENWÄCHTER");
            Pixel(new Rect(x+10,145,w-20,12),new Color(.14f,.05f,.08f));
            Pixel(new Rect(x+10,145,(w-20)*bossHp/8f,12),crimson);
        }
        if(inventory){
            float w=Mathf.Min(340,Screen.width-24), x=(Screen.width-w)/2;
            GUI.Box(new Rect(x,Screen.height/2-75,w,150),"INVENTAR");
            GUI.Label(new Rect(x+20,Screen.height/2-40,w-40,95),"Schwert und Schild\nHeiltränke: "+potions+" (Q)\nBernsteinsplitter: "+coins+"\nMessingschlüssel: "+(key?"Ja":"Nein")+"\nTab: Schließen");
        }
    }
}
