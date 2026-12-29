using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using BepInEx;
using HarmonyLib;
using SSJJUserCmd;
using Assets.Sources.Systems.UserCommand;

[BepInPlugin("local.ssjj.shareware", "ShareWare", "4.0.0")]
public sealed partial class ShareWare : BaseUnityPlugin {
 static ShareWare self;
 Harmony hooks;
 string expectedServer;
 bool open, armed, held, waiting, ready, offline, inBattle, wasInBattle, hasKzSuite;
 float poll, lobbyPoll, speed, peak, airTime, lastAir, takeoff, gain, travel, started, frame, range = 220, next, returnAt;
 int chain, record, slot, side = 1, page = 3, escCloseFrame = -10;
 PlayerEntity localPlayer;
 bool grounded, wasGround, jump, visible, cachedLobbyActive;
 CursorLockMode locked;
 KeyCode key = KeyCode.Space;
 PropertyInfo kzOverlayCursorProp;
 readonly string[] labels = {
   "连跳辅助", "八向空中加速", "松键续跳向前", "鼠标转向优先", "空中收腿", "点按切换",
   "幻锋", "重刀优先", "自动收刀", "仅在空中出刀",
   "水平速度", "速度曲线", "最高速度", "腾空计时", "连跳计数", "单跳增速",
   "按键回显", "中心点", "帧率", "本轮秒表", "累计路程", "最长连跳", "落地闪光", "速度变色"
 };
 bool[] b = new bool[24];
 float[] history = new float[64];
 int head;
 string file;

 static Camera ActiveCam() {
#if EXTENDED
   return Vape.Entity.PlayerUpdate.MainCamera ?? Camera.main;
#else
   return Camera.main;
#endif
 }

 bool IsKzCursorActive() {
   if (kzOverlayCursorProp == null) return false;
   try { return (bool)kzOverlayCursorProp.GetValue(null, null); } catch { return false; }
 }

 bool ComputeInBattle() {
   if (!offline || cachedLobbyActive) return false;
   try {
     var ctx = Contexts.sharedInstance;
     if (ctx == null || ctx.player == null) return false;
     return ctx.player.myPlayerEntity != null;
   } catch { return false; }
 }

 void Awake() {
   string data = Environment.GetEnvironmentVariable("SHAREWARE_OFFLINE_DATA");
   expectedServer = Environment.GetEnvironmentVariable("SHAREWARE_OFFLINE_SERVER");
   if (string.IsNullOrWhiteSpace(data) || string.IsNullOrWhiteSpace(expectedServer) ||
       !File.Exists(expectedServer) ||
       !string.Equals(Path.GetFullPath(data).TrimEnd('\\', '/'), Path.GetFullPath(Application.dataPath), StringComparison.OrdinalIgnoreCase)) {
     Logger.LogWarning("Offline paths missing or mismatched. ShareWare disabled.");
     enabled = false;
     return;
   }
   expectedServer = Path.GetFullPath(expectedServer);
   Camera.onPreCull += Lens; Camera.onPostRender += ResetLens;
   self = this;
   file = Path.Combine(Paths.ConfigPath, "ShareWare.txt");
   hasKzSuite = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("local.ssjj.kz");
   try {
     var bridgeType = AccessTools.TypeByName("SSJJ.KzSuite.Core.KzInputBridge");
     if (bridgeType != null) kzOverlayCursorProp = bridgeType.GetProperty("OverlayWantsCursor", BindingFlags.Public | BindingFlags.Static);
   } catch { }
   Load();
   started = Time.unscaledTime;
   hooks = new Harmony("local.ssjj.shareware");
   hooks.Patch(AccessTools.Method(typeof(ComputeUserCommandSystem), "MakeCommand"), postfix: new HarmonyMethod(typeof(ShareWare), "Command"));
   hooks.Patch(AccessTools.Method(typeof(ComputeUserCommandSystem), "ComputeRotate"), prefix: new HarmonyMethod(typeof(ShareWare), "Rotate"));
   hooks.Patch(AccessTools.Method(typeof(MouseLockSystem), "Execute"), prefix: new HarmonyMethod(typeof(ShareWare), "Mouse"));
   hooks.Patch(AccessTools.Method(typeof(ComputeUserCommandSystem), "ChangeBag"), prefix: new HarmonyMethod(typeof(ShareWare), "Bag"));
   var kb = AccessTools.Method(AccessTools.TypeByName("Assets.Sources.Systems.UserCommand.KeyboardEventSystem"), "OnKeyDown");
   if (kb != null) hooks.Patch(kb, prefix: new HarmonyMethod(typeof(ShareWare), "KeyboardGuard"));
#if EXTENDED
   var flash = AccessTools.Method(typeof(Assets.Sources.Ui.Model.Common.FlashExplosionModel), "SetData");
   if (flash != null) hooks.Patch(flash, prefix: new HarmonyMethod(typeof(ShareWare), "Flash"));
#endif
   Logger.LogInfo("ShareWare 4.0.0 ready (F12 menu, Alt+[/]/P music, 3D Holo + SakuraFall)");
 }

 void Load() {
   Settings(false);
#if EXTENDED
   ReadExtras();
#endif
   if (!File.Exists(file)) return;
   var lines = File.ReadAllLines(file);
   if (lines.Length != 3 || lines[0].Length != b.Length) return;
   for (int i = 0; i < b.Length; i++) b[i] = lines[0][i] == '1';
   if (Enum.TryParse(lines[1], out KeyCode k)) key = k;
   if (int.TryParse(lines[2], out int r)) range = Mathf.Clamp(r, 80, 350);
 }

 void Save() {
   Settings(true);
#if EXTENDED
   SaveExtras();
#endif
   File.WriteAllLines(file, new[] { new string(Array.ConvertAll(b, x => x ? '1' : '0')), key.ToString(), ((int)range).ToString() });
 }

 Camera lens; float previousFov = 90;
 void Lens(Camera cam) {
#if EXTENDED
   if (!inBattle || !Vape.Cfg.Config.LensCustom || cam != ActiveCam() || lens) return;
   lens = cam; previousFov = cam.fieldOfView; cam.fieldOfView = Mathf.Clamp(Vape.Cfg.Config.LensFov, 30, 150);
#endif
 }
 void ResetLens(Camera cam) { if (lens && cam == lens) { cam.fieldOfView = previousFov; lens = null; } }

 void OnDestroy() {
   Camera.onPreCull -= Lens; Camera.onPostRender -= ResetLens; ResetLens(lens);
   if (self == this) {
     if (open) Show(false);
     DisposeFx(); DisposeHoloHud(); DisposeSakura(); DisposeEdgeGlow();
#if EXTENDED
     DeviceOff(); if (modules) Destroy(modules);
#endif
     if (glass) Destroy(glass); if (mask) Destroy(mask);
     hooks?.UnpatchSelf();
     self = null;
   }
 }

 static void Rotate(UserCmd __0) { if (self && self.open) __0.AxisX = __0.AxisY = 0; }
 static bool Mouse() => !self || !self.open;
 static bool KeyboardGuard() => !self || (!self.open && Time.frameCount > self.escCloseFrame + 2);

 void Show(bool value) {
   if (value && (!inBattle || IsKzCursorActive())) return;
   open = value; armed = waiting = held = false;
   if (open) { locked = Cursor.lockState; visible = Cursor.visible; }
   else {
     if (!IsKzCursorActive()) { Cursor.lockState = locked; Cursor.visible = visible; }
     Save();
   }
   Logger.LogInfo("ShareWare menu " + open + " blur=" + Shader.GetGlobalFloat("_BattleHudBlurReady") + " local=" + offline + " battle=" + inBattle);
 }

 void LateUpdate() {
   AuraUpdate();
   SakuraUpdate();
   HoloUpdate();
   if (open && inBattle) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
 }

 void Update() {
   float now = Time.unscaledTime;
   if (now >= poll) {
     poll = now + 2f; offline = false;
     foreach (var p in System.Diagnostics.Process.GetProcessesByName("SSJJ-Server")) using (p) {
       try { offline |= p.MainModule.FileName.Equals(expectedServer, StringComparison.OrdinalIgnoreCase); } catch { }
     }
   }
   if (now >= lobbyPoll) {
     lobbyPoll = now + 0.4f;
     cachedLobbyActive = GameObject.Find("SSJJ_ModernLobbyRoot") != null;
   }
   inBattle = ComputeInBattle();
   if (inBattle && !wasInBattle) {
     Settings(false);
     started = now;
   } else if (!inBattle && wasInBattle) {
     if (open) Show(false);
     liveRadius = 0;
   }
   wasInBattle = inBattle;

#if EXTENDED
   if (inBattle && !open && Application.isFocused && Vape.Cfg.Config.BlinkMoveKey != KeyCode.None && Input.GetKeyDown(Vape.Cfg.Config.BlinkMoveKey))
     ToggleView("FreeCam");
#endif
   if (inBattle && Input.GetKeyDown(KeyCode.F12)) Show(!open);
   if (open && !waiting && Input.GetKeyDown(KeyCode.Escape)) { escCloseFrame = Time.frameCount; Show(false); }
   if (open && waiting && Input.anyKeyDown) foreach (KeyCode k in Enum.GetValues(typeof(KeyCode))) {
     if (k == KeyCode.F12 || !Input.GetKeyDown(k)) continue;
     if (k != KeyCode.Escape) {
       if (binding == null) key = k;
       else binding.SetValue(null, k == KeyCode.Backspace ? KeyCode.None : k);
     }
     binding = null; waiting = false; break;
   }
   ready = inBattle && !open && !IsKzCursorActive() && Application.isFocused && b[0];
   if (!ready) armed = false;
   else if (Input.GetKeyDown(key)) armed = !armed;
   held = ready && (b[5] ? armed : Input.GetKey(key));
   Extras();
#if EXTENDED
   SyncModules();
#endif
   frame = Mathf.Lerp(frame, Time.unscaledDeltaTime, .06f);
 }

 static void Command(UserCmd __0, PlayerEntity __1) {
   if (!self || !self.inBattle) return;
   try { self.Step(__0, __1); }
   catch (Exception e) {
     self.Logger.LogError(e);
     self.enabled = false; self.offline = false; self.inBattle = false;
     if (self.open) self.Show(false);
   }
 }

 static Vector3 Pos(PlayerEntity p) => p.GetCompenstatePos(p.fpos.Change.PosIndex);
 float landed = -5, prevYaw;
 void Step(UserCmd c, PlayerEntity p) {
   localPlayer = p;
   if (p == null || !p.hasMove || !p.hasBasicInfo || p.IsDead()) { liveRadius = 0; slot = chain = 0; armed = false; return; }
   if (open) { c.Buttons = 0; c.Weapon = 0; c.MoveForward = c.MoveRight = 0; return; }
   if (!Application.isFocused) return;
   if (Fx.Quick && c.BagId > 0) { c.Weapon = 3; slot = 0; Logger.LogInfo("Bag cmd " + c.BagId); return; }
#if EXTENDED
   LocalCommand(c);
#endif
   float t = Time.unscaledTime;
   var v = p.move.Velocity; speed = Mathf.Sqrt(v.x * v.x + v.y * v.y);
   peak = Mathf.Max(peak, speed); travel += speed * c.FrameInterval * .001f;
   history[head++ & 63] = speed;
   grounded = p.OnGround();
   if (grounded && !wasGround) { landed = t; gain = speed - takeoff; lastAir = t - airTime; }
   if (!grounded && wasGround) { takeoff = speed; airTime = t; if (v.z > 0) { chain++; record = Math.Max(record, chain); } }
   if (grounded && t - landed > .14f) chain = 0;
   wasGround = grounded;
   float yaw = c.CameraYaw * .01f, turn = Mathf.DeltaAngle(prevYaw, yaw); prevYaw = yaw;
   if (held) {
     jump = grounded && !jump && !ManualGlide;
     if (!ManualGlide) c.Buttons = jump ? c.Buttons | 32 : c.Buttons & ~32;
     if (!grounded && b[4] && v.z > 0) c.Buttons |= 128;
     if (b[2] && c.MoveForward == 0 && c.MoveRight == 0) c.MoveForward = 100;
     if (!grounded && b[1] && speed > 20 && (c.MoveForward != 0 || c.MoveRight != 0)) {
       float heading = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
       float target = yaw + Mathf.Atan2(-c.MoveRight, c.MoveForward) * Mathf.Rad2Deg;
       float diff = Mathf.DeltaAngle(heading, target);
       int dir = b[3] && Mathf.Abs(turn) > .15f ? Math.Sign(turn) : Math.Abs(diff) > 3 ? Math.Sign(diff) : (side = -side);
       float angle = (yaw - heading - dir * Mathf.Clamp(90 - Mathf.Asin(Mathf.Min(1, 30 / speed)) * Mathf.Rad2Deg, 20, 89)) * Mathf.Deg2Rad;
       c.MoveForward = 100 * Mathf.Cos(angle); c.MoveRight = 100 * Mathf.Sin(angle);
     }
   } else jump = false;
   Blade(c, p, t);
 }
}
