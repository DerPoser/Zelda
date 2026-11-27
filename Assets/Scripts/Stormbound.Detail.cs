using System.Collections.Generic;
using UnityEngine;

public sealed partial class Stormbound {
    Transform plateA, plateB;
    bool aPressed, bPressed;
    Vector3 checkpoint = new Vector3(0,0,-20);
    int checkpointStage;
    float thunderAt, flashUntil;
    Light moonLight;
    AudioClip thunder;
    readonly List<Transform> flames = new List<Transform>();
    readonly Color bronze = new Color(.55f,.35f,.16f);
    readonly Color teal = new Color(.12f,.43f,.46f);

    void DressWorld() {
        // Cutaway interiors keep the camera unobstructed.
        for(int i=0;i<7;i++) {
            Box("House floorboard seam",0,.085f,-23.5f+i,7.5f,.012f,.035f,darkStone);
            Box("House beam",-3.7f,1.25f,-23+i,.17f,2.5f,.16f,darkStone);
            Box("House beam",3.7f,1.25f,-23+i,.17f,2.5f,.16f,darkStone);
        }
        Box("Woven rug",0,.095f,-20,2.8f,.025f,3.5f,new Color(.34f,.20f,.31f));
        Box("Rug inset",0,.112f,-20,2.35f,.015f,3.0f,new Color(.47f,.31f,.28f));
        for(int s=-1;s<=1;s+=2) {
            for(int i=0;i<12;i++) {
                float z=-14+i*1.12f;
                var rock=Shape("Weathered path stone",PrimitiveType.Sphere,new Vector3(s*(1.8f+(float)rng.NextDouble()*.25f),.07f,z),new Vector3(.45f,.24f,.65f),stone);
                rock.transform.rotation=Quaternion.Euler(0,rng.Next(360),0);
            }
            for(int z=0;z<=32;z+=8) {
                for(int i=0;i<8;i++) {
                    float angle=i*Mathf.PI/4;
                    Box("Tower crenel",s*8+Mathf.Cos(angle)*.78f,3.75f,z+Mathf.Sin(angle)*.78f,.36f,.55f,.36f,stone);
                }
            }
            for(int z=5;z<=23;z+=6) {
                Box("Banner pole",s*7.55f,2.14f,z,.14f,.14f,1.35f,bronze);
                Box("Woven banner",s*7.48f,1.45f,z,.08f,1.35f,.86f,teal);
                Box("Banner trim",s*7.42f,.86f,z,.08f,.14f,.86f,gold);
            }
        }
        for(int i=0;i<6;i++) {
            float z=2+i*4.5f;
            Box("Central carpet",0,.035f,z,1.8f,.022f,3.9f,new Color(.31f,.14f,.22f));
            for(int s=-1;s<=1;s+=2) Box("Carpet border",s*.86f,.052f,z,.08f,.015f,3.9f,bronze);
        }
        for(int s=-1;s<=1;s+=2) {
            for(int i=0;i<3;i++) {
                float z=16.6f+i*2.8f;
                var pot=Shape("Ceramic urn",PrimitiveType.Cylinder,new Vector3(s*6.25f,.45f,z),new Vector3(.66f,.45f,.66f),bronze,true);
                Shape("Urn shoulder",PrimitiveType.Sphere,new Vector3(s*6.25f,.68f,z),new Vector3(.85f,.55f,.85f),bronze);
                Shape("Urn rim",PrimitiveType.Cylinder,new Vector3(s*6.25f,.97f,z),new Vector3(.42f,.08f,.42f),darkStone);
            }
        }
        plateA=PressurePlate(-3,17);
        plateB=PressurePlate(3,22);
        Box("Exit plinth",0,.07f,31.8f,2.2f,.13f,1.3f,bronze);
        foreach(var t in FindObjectsOfType<Transform>()) if(t.name=="Flame") flames.Add(t);
    }
    Transform PressurePlate(float x,float z) {
        Box("Rune socket",x,.07f,z,1.35f,.12f,1.35f,darkStone);
        var o=Box("Rune pressure plate",x,.15f,z,1.12f,.12f,1.12f,bronze);
        Box("Rune line",0,.54f,0,.12f,.12f,.78f,gold,false,o.transform);
        Box("Rune line",0,.54f,0,.78f,.12f,.12f,gold,false,o.transform);
        return o.transform;
    }
    void UpdatePlates() {
        if(!gate||powered)return;
        if(!aPressed && FlatDistance(hero.position,plateA.position)<.8f) {
            aPressed=true;plateA.position-=Vector3.up*.06f;Play(chime);Tell("Erste Rune aktiviert.");
        }
        if(!bPressed && FlatDistance(hero.position,plateB.position)<.8f) {
            bPressed=true;plateB.position-=Vector3.up*.06f;Play(chime);Tell("Zweite Rune aktiviert.");
        }
    }
    static float FlatDistance(Vector3 a,Vector3 b) {a.y=b.y=0;return Vector3.Distance(a,b);}
    void SetCheckpoint(int stage,Vector3 point) {
        if(stage<=checkpointStage)return;
        checkpointStage=stage;checkpoint=point;hp=6;Tell("Kontrollpunkt erreicht. Lebensenergie wiederhergestellt.");
    }
    void Respawn() {
        controller.enabled=false;hero.position=checkpoint;controller.enabled=true;
        hp=6;hurtAt=Time.time;attackAt=-10;ResetCombatAfterDeath();
        foreach(var e in enemies) if(e.hp>0) {e.root.position=e.home;e.hp=2;}
        if(!powered) {
            if(aPressed)plateA.position+=Vector3.up*.06f;
            if(bPressed)plateB.position+=Vector3.up*.06f;
            aPressed=bPressed=false;
        }
        Tell("Zurück am Kontrollpunkt.");
    }
    void AnimatePerson(Transform root,bool walking,bool attacking) {
        float cycle=Time.time*10f;
        foreach(var limb in root.GetComponentsInChildren<AdventureLimb>(true)) {
            float angle=walking?Mathf.Sin(cycle+limb.phase)*limb.amplitude:0;
            if(attacking&&limb.weapon) angle=-55+110*Mathf.Clamp01((Time.time-attackAt)/.27f);
            limb.transform.localRotation=limb.rest*Quaternion.Euler(limb.weapon?0:angle,limb.weapon?angle:0,0);
        }
    }
    void StormEffects() {
        if(moonLight) {
            if(Time.time>=thunderAt) {
                thunderAt=Time.time+8+(float)rng.NextDouble()*14;
                if(hero.position.z<0) {flashUntil=Time.time+.22f;Play(thunder);}
            }
            moonLight.intensity=Time.time<flashUntil?2.8f:.95f;
        }
        for(int i=0;i<flames.Count;i++) {
            float pulse=1+.15f*Mathf.Sin(Time.time*9+i);
            flames[i].localScale=new Vector3(.28f*pulse,.45f/pulse,.28f*pulse);
        }
    }
    void MarkLimb(Transform t,float phase,float amplitude,bool weapon=false) {
        var limb=t.gameObject.AddComponent<AdventureLimb>();limb.phase=phase;limb.amplitude=amplitude;limb.weapon=weapon;limb.rest=t.localRotation;
    }
}
