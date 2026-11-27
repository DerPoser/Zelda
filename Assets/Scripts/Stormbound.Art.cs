using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class Stormbound {
    readonly Dictionary<string,Mesh> artMeshes=new Dictionary<string,Mesh>();
    readonly Dictionary<string,Texture2D> artTextures=new Dictionary<string,Texture2D>();
    readonly Dictionary<string,Material> surfaceMaterials=new Dictionary<string,Material>();
    readonly List<Transform> foliage=new List<Transform>();
    readonly List<Transform> puddles=new List<Transform>();

    // Ring-based original meshes, with shared UVs and caps. No external models.
    Mesh Rings(string id,int sides,float[] heights,float[] radii,float irregularity=0) {
        if(artMeshes.TryGetValue(id,out var cached))return cached;
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
        for(int j=0;j<heights.Length;j++)for(int i=0;i<=sides;i++){
            float a=2*Mathf.PI*(i%sides)/sides;
            float r=radii[j]*(1+irregularity*Mathf.Sin(a*3+j*1.9f));
            vertices.Add(new Vector3(Mathf.Cos(a)*r,heights[j],Mathf.Sin(a)*r));
            uv.Add(new Vector2(i/(float)sides,j/(float)(heights.Length-1)));
        }
        for(int j=0;j<heights.Length-1;j++)for(int i=0;i<sides;i++){
            int a=j*(sides+1)+i,b=a+sides+1;
            triangles.Add(a);triangles.Add(b);triangles.Add(a+1);
            triangles.Add(a+1);triangles.Add(b);triangles.Add(b+1);
        }
        int bottom=vertices.Count;vertices.Add(new Vector3(0,heights[0],0));uv.Add(new Vector2(.5f,0));
        int top=vertices.Count;vertices.Add(new Vector3(0,heights[heights.Length-1],0));uv.Add(new Vector2(.5f,1));
        int last=(heights.Length-1)*(sides+1);
        for(int i=0;i<sides;i++){
            triangles.Add(bottom);triangles.Add(i);triangles.Add(i+1);
            triangles.Add(top);triangles.Add(last+i+1);triangles.Add(last+i);
        }
        var mesh=new Mesh{name=id};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();artMeshes[id]=mesh;return mesh;
    }
    Mesh RockMesh()=>Rings("Weathered rock",9,new[]{-.48f,-.30f,.18f,.45f},new[]{.25f,.53f,.46f,.17f},.15f);
    Mesh CrownMesh()=>Rings("Layered pine crown",12,new[]{-.5f,-.32f,-.13f,.02f,.48f},new[]{.43f,.54f,.35f,.39f,.015f},.09f);
    Mesh UrnMesh()=>Rings("Wheel-thrown urn",16,new[]{-.5f,-.37f,-.1f,.22f,.42f,.49f},new[]{.25f,.43f,.51f,.44f,.24f,.30f},.015f);
    Mesh BladeMesh() {
        if(artMeshes.TryGetValue("Forged blade",out var cached))return cached;
        var v=new[]{new Vector3(-.5f,0,-.5f),new Vector3(0,.5f,-.5f),new Vector3(.5f,0,-.5f),new Vector3(0,-.5f,-.5f),
            new Vector3(-.38f,0,.28f),new Vector3(0,.35f,.28f),new Vector3(.38f,0,.28f),new Vector3(0,-.35f,.28f),new Vector3(0,0,.5f)};
        var t=new List<int>();
        for(int i=0;i<4;i++){int n=(i+1)%4;t.Add(i);t.Add(n);t.Add(i+4);t.Add(n);t.Add(n+4);t.Add(i+4);t.Add(i+4);t.Add(n+4);t.Add(8);}
        t.AddRange(new[]{0,2,1,0,3,2});
        for(int i=0;i<t.Count;i+=3){int swap=t[i+1];t[i+1]=t[i+2];t[i+2]=swap;}
        var mesh=new Mesh{name="Forged blade"};mesh.vertices=v;mesh.triangles=t.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();artMeshes["Forged blade"]=mesh;return mesh;
    }
    Texture2D SurfaceTexture(string kind) {
        if(artTextures.TryGetValue(kind,out var cached))return cached;
        const int n=64;var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        tex.name="Original "+kind;tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;
        var colors=new Color[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float noise=Mathf.PerlinNoise(x*.18f+3,y*.18f+7);
            float grain=Mathf.PerlinNoise(x*.04f+5,y*.38f);
            float f=.72f+noise*.28f;
            if(kind=="wood")f=.58f+.38f*grain+.04f*Mathf.Sin(y*.8f+x*.07f);
            if(kind=="stone")f=.68f+.24f*noise+.08f*Mathf.PerlinNoise(x*.6f,y*.6f);
            if(kind=="cloth")f=.82f+.10f*noise+.08f*((x+y)%2);
            if(kind=="grass")f=.63f+.34f*noise;
            colors[y*n+x]=new Color(f,f,f,1);
        }
        tex.SetPixels(colors);tex.Apply(true,false);artTextures[kind]=tex;return tex;
    }
    void Surface(GameObject o,string kind,float gloss) {
        var r=o.GetComponent<Renderer>();if(!r)return;
        var src=r.sharedMaterial;string id=kind+":"+src.color.ToString("F3")+":"+gloss;
        if(!surfaceMaterials.TryGetValue(id,out var material)){
            material=new Material(src);material.name=id;material.mainTexture=SurfaceTexture(kind);
            material.SetFloat("_Glossiness",gloss);
            surfaceMaterials[id]=material;
        }
        r.sharedMaterial=material;
    }
    void ReplaceMesh(GameObject o,Mesh mesh){var f=o.GetComponent<MeshFilter>();if(f)f.sharedMesh=mesh;}
    void ArtPass() {
        // Snapshot before adding new objects.
        foreach(var r in FindObjectsOfType<MeshRenderer>(true)){
            var o=r.gameObject;string n=o.name;
            if(n=="Crown"){ReplaceMesh(o,CrownMesh());foliage.Add(o.transform);Surface(o,"grass",.12f);}
            else if(n=="Weathered path stone"){ReplaceMesh(o,RockMesh());Surface(o,"stone",.45f);}
            else if(n=="Urn shoulder"){ReplaceMesh(o,UrnMesh());Surface(o,"stone",.25f);}
            else if(n=="Blade"){ReplaceMesh(o,BladeMesh());}
            else if(n=="Paving"&&o.transform.position.z<0)Surface(o,"grass",.17f);
            else if(n=="Paving"||n=="Masonry"||n=="Tower"||n=="Pillar")Surface(o,"stone",.38f);
            else if(n=="Ground"&&o.transform.position.z<0)Surface(o,"grass",.17f);
            else if(n=="Trunk"||n=="House floor"||n=="Crate"||n=="Chest"||n=="Table")Surface(o,"wood",.23f);
            else if(n.Contains("rug")||n.Contains("carpet")||n.Contains("banner")||n=="Blanket")Surface(o,"cloth",.08f);
        }
        // Decorative puddles: glossy surfaces, no collider; not planar reflections.
        for(int i=0;i<14;i++){
            float x=(i%2==0?-1:1)*(.55f+(float)rng.NextDouble()*1.5f),z=-14+i*.92f;
            var p=Shape("Rain puddle",PrimitiveType.Cylinder,new Vector3(x,.058f,z),new Vector3(.8f+(float)rng.NextDouble()*.8f,.006f,.5f+(float)rng.NextDouble()*.5f),new Color(.15f,.25f,.33f));
            Surface(p,"stone",.92f);puddles.Add(p.transform);
        }
        for(int i=0;i<70;i++){
            float x=(i%2==0?-1:1)*(3.3f+(float)rng.NextDouble()*6.5f);
            float z=-15+(float)rng.NextDouble()*14;
            for(int j=0;j<3;j++){
                var blade=Box("Wild grass",x+j*.1f,.15f,z,.055f,.32f,.045f,new Color(.13f,.32f,.24f));
                blade.transform.rotation=Quaternion.Euler(0,rng.Next(360),-20+j*20);
            }
        }
        // Three masonry arches with individual wedge-like blocks.
        foreach(float z in new[]{0f,14f,24f})for(int i=0;i<=10;i++){
            float a=i*Mathf.PI/10;
            var block=Box("Arch voussoir",Mathf.Cos(a)*1.45f,1.45f+Mathf.Sin(a)*1.35f,z,.43f,.42f,.72f,stone);
            block.transform.rotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
            Surface(block,"stone",.28f);
        }
    }
    void TickArt(){
        for(int i=0;i<foliage.Count;i++)foliage[i].localRotation=Quaternion.Euler(Mathf.Sin(Time.time*1.5f+i)*2.4f,0,Mathf.Cos(Time.time*1.1f+i)*2.2f);
    }
    void ReleaseArt(){
        foreach(var m in surfaceMaterials.Values)Destroy(m);
        foreach(var m in mats.Values)Destroy(m);
        foreach(var t in artTextures.Values)Destroy(t);
        foreach(var m in artMeshes.Values)Destroy(m);
    }
}
