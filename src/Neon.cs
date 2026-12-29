using UnityEngine;
public sealed partial class ShareWare{
 Texture2D glow,halo;
 GameObject corona;
 Material neon;
 float intensity=>Mathf.Clamp(Fx.Glow,0,100)*.01f;
 Texture2D LightMap(bool ring){
   int n=ring?512:128;
   var map=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
   var px=new Color32[n*n];
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     float u=2*(x+.5f)/n-1,v=2*(y+.5f)/n-1,r=Mathf.Sqrt(u*u+v*v);
     float d=Mathf.Abs(r-.84f);
     float a=ring?Mathf.Exp(-d*19)*.66f+Mathf.Exp(-d*200)+.65f*Mathf.Exp(-Mathf.Abs(r-.792f)*180):Mathf.Exp(-r*r*5)*.49f+Mathf.Exp(-r*r*62)*.56f;
     a*=Mathf.Clamp01((1-r)*12);
     px[y*n+x]=new Color(1,.035f+.8f*Mathf.Pow(a,4),.57f+.38f*a,Mathf.Clamp01(a));
   }
   map.SetPixels32(px);map.Apply(false,true);return map;
 }
 void Corona(){
   if(!corona){
     if(!halo)halo=LightMap(true);
     neon=new Material(Shader.Find("Sprites/Default")??aura.shader);neon.mainTexture=halo;
     corona=new GameObject("ShareWare.Neon");corona.transform.SetParent(plane.transform,false);
     corona.AddComponent<MeshFilter>().sharedMesh=plane.GetComponent<MeshFilter>().sharedMesh;
     var renderer=corona.AddComponent<MeshRenderer>();renderer.sharedMaterial=neon;renderer.receiveShadows=false;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     corona.transform.localScale=Vector3.one/.84f;corona.transform.localPosition=Vector3.up*.005f;
   }
   corona.SetActive(Fx.Pink&&intensity>0);
   neon.color=new Color(1,1,1,intensity);
 }
 void Light(Rect r,float a,Texture tex){
   GUI.DrawTexture(r,tex,ScaleMode.StretchToFill,true,0,new Color(1,1,1,Mathf.Clamp01(a*intensity)),0,0);
 }
 void Bloom(){
   if(!Fx.Pink||intensity<=0)return;
   if(!glow)glow=LightMap(false);
   if(!halo)halo=LightMap(true);
   float t=Time.unscaledTime,dt=t-pulse,burst=Mathf.Clamp01(1-dt/.64f),w=Screen.width,h=Screen.height;
   float breath=.64f+.12f*Mathf.Sin(3*t)+burst*.5f;
   for(int i=0;i<2;i++){
     float x=i*w;
     Light(new Rect(x-w*.39f,h*(.12f+.09f*Mathf.Sin(t*1.6f+i*3)),w*.78f,h*1.28f),breath,glow);
     Light(new Rect(x-w*.27f,h*.70f,w*.54f,h*.61f),.95f,glow);
   }
   if(burst>0){
     float d=(.25f+dt*1.65f)*h;
     Light(new Rect((w-d)/2,(h-d)/2,d,d),burst,halo);
     Light(new Rect(w*.10f,h*.54f,w*.8f,h*.075f),burst*.84f,glow);
   }
   for(int i=0;i<66;i++){
     float a=i*2.39996f+t*.25f,r=burst>0?.06f+dt*(.43f+i%7*.07f):.32f+.24f*Mathf.Sin(i*71.8f+t*.42f);
     float x=w*(.5f+r*Mathf.Cos(a)),y=h*(.5f+r*Mathf.Sin(a));
     float size=(.0023f+.0035f*Mathf.Abs(Mathf.Sin(i+t*2)))*h*(1+burst);
     Light(new Rect(x-7*size,y-7*size,14*size,14*size),.86f,glow);
     Box(x-size*.5f,y-size*.5f,size,size,new Color(1,.8f,.93f,intensity),1);
     if(i%6==0){
       Light(new Rect(x-10*size,y-size,20*size,size*2),1,glow);
       Light(new Rect(x-size,y-5*size,size*2,10*size),1,glow);
     }
   }
 }
}

