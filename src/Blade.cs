using System;
using UnityEngine;
using SSJJUserCmd;
using System.IO;
using System.Reflection;
public sealed partial class ShareWare{
 static class Fx{
   public static bool Quick=false,Fury=false,Ring=true,Pink=true,Rainbow=true,Island=false;
   public static KeyCode Bag1=KeyCode.Alpha1,Bag2=KeyCode.Alpha2,Bag3=KeyCode.Alpha3,Bag4=KeyCode.Alpha4,Bag5=KeyCode.Alpha5;
   public static int Volume=25,Glow=90;
 }
 string media=>Path.Combine(Path.GetDirectoryName(Info.Location),"Media");
 void Settings(bool write){
   string path=file+".FX";
   var fs=typeof(Fx).GetFields();
   if(write){File.WriteAllLines(path,Array.ConvertAll(fs,f=>f.Name+"="+f.GetValue(null)));return;}
   if(!File.Exists(path))return;
   foreach(var line in File.ReadAllLines(path)){
     var kv=line.Split('=');if(kv.Length!=2)continue;
     var f=typeof(Fx).GetField(kv[0]);if(f==null)continue;
     if(f.FieldType==typeof(KeyCode)&&Enum.TryParse(kv[1],out KeyCode k))f.SetValue(null,k);
     if(f.FieldType==typeof(bool)&&bool.TryParse(kv[1],out bool flag))f.SetValue(null,flag);
     if(f.FieldType==typeof(int)&&int.TryParse(kv[1],out int n))f.SetValue(null,Mathf.Clamp(n,0,100));
   }
 }
 int prevState=-1, prevBag=-1;
 int pendingBag;float bagUntil,stanceAt,bladeAt,pulse=-5,liveRadius;
 string note;float noteUntil;
 void Toast(string s){note=s;noteUntil=Time.unscaledTime+1.5f;}
 void Extras(){
   MusicUpdate();
   if(!offline||open||!Application.isFocused||!Fx.Quick){pendingBag=0;return;}
   int i=Input.GetKeyDown(Fx.Bag1)?1:Input.GetKeyDown(Fx.Bag2)?2:Input.GetKeyDown(Fx.Bag3)?3:Input.GetKeyDown(Fx.Bag4)?4:Input.GetKeyDown(Fx.Bag5)?5:0;
   if(i>0){pendingBag=i;bagUntil=Time.unscaledTime+.2f;}
 }
 static void Bag(UserCmd __0,PlayerEntity __1){
   if(!self||self.pendingBag==0||self.open||!self.offline)return;
   int n=self.pendingBag;self.pendingBag=0;
   if(Time.unscaledTime>self.bagUntil||__1==null||__1.IsDead()||!__1.IsCanChangeBag()){self.Toast("当前不可切换背包");return;}
   Contexts.sharedInstance.userCommand.input.Bag=n;
   self.Toast("申请切换背包  "+n);self.Logger.LogInfo("Bag input "+n);
 }
 void Blade(UserCmd c,PlayerEntity p,float t){
   liveRadius=0;
   if(!b[6]||!p.hasCurrentWeapon||!p.hasFpos||c.Weapon!=0||c.BagId!=0){slot=0;return;}
   int weapon=p.currentWeapon.Weapon;
   if(prevBag!=p.basicInfo.Current.CurrentBagId){prevBag=p.basicInfo.Current.CurrentBagId;Logger.LogInfo("Active bag "+prevBag+" weapon "+p.GetCurrentWeaponName());}
   bool dkl=(p.GetCurrentWeaponName()??"").StartsWith("mikaduki_sword_dkl",StringComparison.OrdinalIgnoreCase)||(p.basicInfo.Current.CurrentWeaponName??"").StartsWith("mikaduki_sword_dkl",StringComparison.OrdinalIgnoreCase);
   var w=Contexts.sharedInstance.weapon.currentWeaponEntity;
   float reach=dkl?Mathf.Max(230,140+(w!=null&&w.hasPower?w.power.Power:0)*.1f):range;
   liveRadius=Mathf.Min(range,reach);
   if(!dkl&&slot!=0&&t>=returnAt){if(weapon==3&&b[8])c.Weapon=slot;slot=0;return;}
   if(c.IsAttackOn||c.IsSecondaryAttackOn||c.IsDemolitionOn)return;
   if(dkl&&weapon==3){
     int anim=p.hasViewAnim?p.viewAnim.ViewAnimInfo?.StateId??0:0;
     if(anim!=prevState){if(anim==69)pulse=t;prevState=anim;Logger.LogInfo("Blade anim "+anim+" slot "+weapon);}
     bool sheathed=anim==39||anim==47||p.hasTorseAnim&&p.torseAnim.SpecialMode;
     if(anim==69){
       if(b[8]&&w!=null&&w.hasSpecial&&(w.special.EffectLevel&8192)!=0&&w.special.Level>0&&p.viewAnim.RemainTime<400&&t>=stanceAt){
         int offset=p.GetClientTime()-w.special.Level;
         if(offset>=-20&&offset<=75){c.Buttons|=2048;stanceAt=t+.32f;}
       }
       return;
     }
     if(anim==36||anim==37||anim==46||anim==47||anim==70||anim==17)return;
     if(!sheathed&&b[8]){
       if(t>=stanceAt&&t>=bladeAt){c.Buttons|=2048;stanceAt=t+.5f;Logger.LogInfo("Blade sheath "+anim);}
       return;
     }
   }
   if(t<next||t<bladeAt||b[9]&&grounded)return;
   var origin=Pos(p);Vector3 aim=default;float best=liveRadius*liveRadius;bool found=false;
   foreach(PlayerEntity q in Contexts.sharedInstance.player.GetEntities()){
     if(q==p||q.isMyPlayer||q.isPrediction||!q.hasBasicInfo||!q.hasFpos||q.IsDead()||q.GetTeam()==p.GetTeam())continue;
     Vector3 delta=Pos(q)-origin;
     if(delta.sqrMagnitude>best)continue;
     float angle=Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg;
     if(!Fx.Fury&&Mathf.Abs(Mathf.DeltaAngle(c.CameraYaw*.01f,angle))>45)continue;
     found=true;aim=delta;best=delta.sqrMagnitude;
   }
   if(!found)return;
   if(weapon==1||weapon==2){
     if(slot==0){slot=weapon;returnAt=t+1.6f;c.Weapon=3;next=t+.42f;}
   }else if(weapon==3){
     if(Fx.Fury){
       var input=Contexts.sharedInstance.userCommand.input;
       float yaw=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
       float pitch=Mathf.Clamp(Mathf.Atan2(aim.z,Mathf.Sqrt(aim.x*aim.x+aim.y*aim.y))*Mathf.Rad2Deg,-80,80);
       float a=(yaw-c.CameraYaw*.01f)*Mathf.Deg2Rad;
       float f=c.MoveForward,r=c.MoveRight;
       c.MoveForward=f*Mathf.Cos(a)-r*Mathf.Sin(a);c.MoveRight=f*Mathf.Sin(a)+r*Mathf.Cos(a);
       input.Yaw=yaw;input.Pitch=pitch;c.CameraYaw=(short)(yaw*100);c.CameraPitch=(short)(pitch*100);
     }
     if(dkl)Logger.LogInfo("Draw request "+Mathf.Sqrt(best));
     c.Buttons|=!dkl&&b[7]?512:64;pulse=t;bladeAt=t+.32f;
     if(!dkl){returnAt=t+(b[7]?.88f:.55f);next=returnAt+.23f;}
   }
 }
}


