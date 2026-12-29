using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using UnityEngine;
using Assets.Scripts.Input;
using Vape.Feature;
using Vape.Feature.Overlay;
using Vape.Feature.Precision;
using Vape.Entity;
using Vape.Engine;
using C=Vape.Cfg.Config;
namespace Vape.Features {public static class Menu{public static bool IsOpen=>ShareWare.MenuVisible;}}
public sealed partial class ShareWare {
 public static bool MenuVisible=>self&&self.open;
 GameObject modules;
 InputCollector collector;
 IDeviceInput original;
 MouseSimulator device;
 static readonly FieldInfo inputField=typeof(InputCollector).GetField("_input",BindingFlags.NonPublic|BindingFlags.Instance);
 static readonly FieldInfo[] fields=typeof(C).GetFields(BindingFlags.Static|BindingFlags.Public);
 static bool Flash()=>!self||!self.offline||!C.AntiFlash;
 object Perspective(){
   if(!offline||!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue("local.ssjj.kz",out var info)||!info.Instance)return null;
   return HarmonyLib.AccessTools.Field(info.Instance.GetType(),"_perspective")?.GetValue(info.Instance);
 }
 string cameraNotice="";
 void ToggleView(string mode){
   var target=Perspective();
   var method=target?.GetType().GetMethod("ToggleDirectMode");
   if(method==null){cameraNotice="KZ 镜头未就绪";return;}
   var arg=Enum.Parse(method.GetParameters()[0].ParameterType,mode);
   method.Invoke(target,new[]{arg});cameraNotice="";
 }
 string profile="Default";
 string ProfileFile=>file+"."+profile;
 void ResetExtras(){
   foreach(var f in fields)if(f.FieldType==typeof(bool)&&!f.IsLiteral&&!f.IsInitOnly)f.SetValue(null,false);
   C.BlinkMoveKey=KeyCode.None;C.SoftAimFov=15;C.SoftAimVisCheck=true;C.SoftAimSmoothOn=true;
   C.HardAimKey=KeyCode.Mouse1;C.AngleFixKey=KeyCode.V;
 }
 void SaveExtras(){
   using(var output=new StreamWriter(ProfileFile))foreach(var f in fields)
     if(f.FieldType.IsValueType)output.WriteLine(f.Name+"="+Convert.ToString(f.GetValue(null),CultureInfo.InvariantCulture));
 }
 void ReadExtras(){
   ResetExtras();
   if(!File.Exists(ProfileFile))return;
   foreach(var line in File.ReadAllLines(ProfileFile)){
     var kv=line.Split('=');if(kv.Length!=2)continue;
     var f=typeof(C).GetField(kv[0],BindingFlags.Static|BindingFlags.Public);
     if(f==null||f.IsLiteral||f.IsInitOnly||!f.FieldType.IsValueType)continue;
     try{f.SetValue(null,f.FieldType.IsEnum?Enum.Parse(f.FieldType,kv[1]):Convert.ChangeType(kv[1],f.FieldType,CultureInfo.InvariantCulture));}catch(FormatException){}catch(ArgumentException){}catch(OverflowException){}
   }
 }
 void DeviceOff(){
   if(collector&&device!=null&&inputField.GetValue(collector)==device)collector.SetDeviceInput(original);
   collector=null;device=null;
 }
 void SyncModules(){
   bool active=inBattle&&Application.isFocused&&!open;
   if(active&&!modules&&InputCollector.Instance){
     modules=new GameObject("ShareWare.Local");DontDestroyOnLoad(modules);
     modules.SetActive(false);
     foreach(var t in new Type[]{typeof(PlayerUpdate),typeof(EspMaster),typeof(Trace),typeof(C4Timer),typeof(Vape.Feature.Automation.WindSpiritRecall),typeof(BoundingBox3D),typeof(ModelGlow),typeof(MiniMap),typeof(Crosshair),typeof(ObserverPanel),typeof(VelocityRing),typeof(KeyHud),typeof(DamageDisplay),typeof(ItemESP),typeof(ItemOutline),typeof(MoveEntityESP),typeof(SceneBuffESP),typeof(PhysxModelDisplay),typeof(SoftAim),typeof(AutoFire),typeof(RecoilStrip),typeof(AngleFix),typeof(CrouchAssist),typeof(InstantSniper),typeof(CsgoHud)})
       modules.AddComponent(t);
     Logger.LogInfo("Local modules loaded");
   }
   if(modules&&modules.activeSelf!=active)modules.SetActive(active);
   if(!active||!(C.SoftAim||C.AutoFire||C.CrouchAssist||C.InstantSniper)||collector!=InputCollector.Instance)DeviceOff();
   if(active&&modules&&!collector&&InputCollector.Instance&&inputField!=null&&(C.SoftAim||C.AutoFire||C.CrouchAssist||C.InstantSniper)){
     collector=InputCollector.Instance;original=(IDeviceInput)inputField.GetValue(collector);
     if(original!=null){device=new MouseSimulator();collector.SetDeviceInput(device);}else collector=null;
   }
 }
 void LocalCommand(SSJJUserCmd.UserCmd c){
   if(C.GhostStep)c.Buttons&=~15;
   if(C.BlockSecondary)c.Buttons&=~512;
   if(C.HardAim&&(!C.HardAimOnKey||Input.GetKey(C.HardAimKey))&&PlayerUpdate.LocalEntity!=null){
     float yaw=c.CameraYaw*.01f,pitch=c.CameraPitch*.01f;
     if(HardAim.RunHardAim(PlayerUpdate.EntityList,PlayerUpdate.LocalEntity,ref yaw,ref pitch)){
       c.CameraYaw=(short)(yaw*100);c.CameraPitch=(short)(pitch*100);
     }
   }
 }
}



