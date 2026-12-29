using UnityEngine;
public sealed partial class ShareWare{
 LineRenderer band;
 Material filament;
 Vector3 orb;
 static readonly int watts=Shader.PropertyToID("_SharePower");
 static readonly int emitter=Shader.PropertyToID("_ShareEmitter");
 static readonly int sphere=Shader.PropertyToID("_ShareOrb");
 void LightsOff(){Shader.SetGlobalVector(watts,Vector4.zero);if(band)band.enabled=false;}
 void Emit(){
   if(!Fx.Pink||intensity<=0){LightsOff();return;}
   if(!band){
     var child=new GameObject("Neon band");child.transform.SetParent(plane.transform,false);band=child.AddComponent<LineRenderer>();
     filament=new Material(Shader.Find("Sprites/Default")??aura.shader);
     band.sharedMaterial=filament;band.useWorldSpace=false;band.loop=true;band.positionCount=96;
     band.receiveShadows=false;band.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     for(int i=0;i<96;i++){
       float a=i*Mathf.PI/48;
       band.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
     }
   }
   float t=Time.unscaledTime,burst=Mathf.Clamp01(1-(t-pulse)*2.5f);
   float lift=18+7*Mathf.Sin(t*3)+burst*32;
   Vector3 center=plane.transform.position;
   band.enabled=true;band.widthMultiplier=2.2f+burst*3;
   band.startColor=band.endColor=new Color(1,.34f,.78f,intensity);
   // A local-space ring moves as one with the player. Update height in local centimetre scale.
   band.transform.localPosition=Vector3.up*(lift/liveRadius);
   float angle=t*1.94f;
   orb=center+new Vector3(Mathf.Cos(angle)*liveRadius,55+Mathf.Sin(t*3)*20,Mathf.Sin(angle)*liveRadius);
   Shader.SetGlobalVector(emitter,new Vector4(center.x,center.y,center.z,liveRadius)*.01f);
   Shader.SetGlobalVector(sphere,new Vector4(orb.x,orb.y,orb.z,9)*.01f);
   Shader.SetGlobalVector(watts,new Vector4(intensity,burst,lift*.01f,0));
 }
 void OrbLight(){
   var cam=Camera.main;
   if(!band||!band.enabled||!cam||!plane.activeSelf)return;
   Vector3 px=cam.WorldToScreenPoint(orb);
   if(px.z<45)return;
   float x=px.x,y=Screen.height-px.y,r=Mathf.Clamp(Screen.height*10/px.z,12,Screen.height*.09f);
   if(Mathf.Abs(x-Screen.width*.5f)<45&&Mathf.Abs(y-Screen.height*.5f)<45)return;
   Light(new Rect(x-3*r,y-3*r,6*r,6*r),.9f,glow);
   Light(new Rect(x-r,y-r,2*r,2*r),1,glow);
   Light(new Rect(x-4*r,y-r*.12f,8*r,.24f*r),1,glow);
 }
}

