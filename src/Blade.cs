using System;
using UnityEngine;
using SSJJUserCmd;
using System.IO;
using System.Reflection;

public sealed partial class ShareWare {
 static class Fx {
   public static bool Quick = false, Fury = false, Ring = true, Pink = true, Rainbow = true, Island = false, MeleeHud = true;
   public static bool ArrayList = true, HoloHud = true, HoloLyrics = true, Sakura = true;
   public static KeyCode Bag1 = KeyCode.Alpha1, Bag2 = KeyCode.Alpha2, Bag3 = KeyCode.Alpha3, Bag4 = KeyCode.Alpha4, Bag5 = KeyCode.Alpha5;
   public static int Volume = 25, Glow = 90, Theme = 0;
 }
 string media => Path.Combine(Path.GetDirectoryName(Info.Location), "Media");

 void Settings(bool write) {
   string path = file + ".FX";
   var fs = typeof(Fx).GetFields();
   if (write) {
     File.WriteAllLines(path, Array.ConvertAll(fs, f => f.Name + "=" + f.GetValue(null)));
     return;
   }
   if (!File.Exists(path)) return;
   foreach (var line in File.ReadAllLines(path)) {
     var kv = line.Split('='); if (kv.Length != 2) continue;
     var f = typeof(Fx).GetField(kv[0]); if (f == null) continue;
     if (f.FieldType == typeof(KeyCode) && Enum.TryParse(kv[1], out KeyCode k)) f.SetValue(null, k);
     if (f.FieldType == typeof(bool) && bool.TryParse(kv[1], out bool flag)) f.SetValue(null, flag);
     if (f.FieldType == typeof(int) && int.TryParse(kv[1], out int n)) {
       int max = f.Name == "Theme" ? 3 : 100;
       f.SetValue(null, Mathf.Clamp(n, 0, max));
     }
   }
 }

 int prevState = -1, prevBag = -1;
 int pendingBag; float bagUntil, stanceAt, bladeAt, pulse = -5, liveRadius;
 string note; float noteUntil;
 void Toast(string s) { note = s; noteUntil = Time.unscaledTime + 1.6f; }

 void Extras() {
   MusicUpdate();
   if (!inBattle || open || IsKzCursorActive() || !Application.isFocused || !Fx.Quick) { pendingBag = 0; return; }
   int i = Input.GetKeyDown(Fx.Bag1) ? 1 : Input.GetKeyDown(Fx.Bag2) ? 2 : Input.GetKeyDown(Fx.Bag3) ? 3 : Input.GetKeyDown(Fx.Bag4) ? 4 : Input.GetKeyDown(Fx.Bag5) ? 5 : 0;
   if (i > 0) { pendingBag = i; bagUntil = Time.unscaledTime + .2f; }
 }

 static void Bag(UserCmd __0, PlayerEntity __1) {
   if (!self || self.pendingBag == 0 || self.open || !self.inBattle) return;
   int n = self.pendingBag; self.pendingBag = 0;
   if (Time.unscaledTime > self.bagUntil || __1 == null || __1.IsDead() || !__1.IsCanChangeBag()) {
     self.Toast("当前不可切换背包"); return;
   }
   if (__1.hasBasicInfo && __1.basicInfo.Current.CurrentBagId == n) {
     self.Toast("已在背包 " + n); return;
   }
   Contexts.sharedInstance.userCommand.input.Bag = n;
   self.Toast("切换背包  " + n);
   self.Logger.LogInfo("Bag input " + n);
 }

 void Blade(UserCmd c, PlayerEntity p, float t) {
   liveRadius = 0;
   if (!b[6] || !p.hasCurrentWeapon || !p.hasFpos || c.Weapon != 0 || c.BagId != 0) { slot = 0; return; }
   int weapon = p.currentWeapon.Weapon;
   if (prevBag != p.basicInfo.Current.CurrentBagId) {
     prevBag = p.basicInfo.Current.CurrentBagId;
     Logger.LogInfo("Active bag " + prevBag + " weapon " + p.GetCurrentWeaponName());
   }
   string wname = p.GetCurrentWeaponName() ?? p.basicInfo.Current.CurrentWeaponName ?? "";
   bool dkl = wname.StartsWith("mikaduki_sword_dkl", StringComparison.OrdinalIgnoreCase);
   var w = Contexts.sharedInstance.weapon.currentWeaponEntity;
   float reach = dkl ? Mathf.Max(230f, 140f + (w != null && w.hasPower ? w.power.Power : 0) * .1f) : range;
   liveRadius = Mathf.Min(range, reach);
   if (!dkl && slot != 0 && t >= returnAt) { if (weapon == 3 && b[8]) c.Weapon = slot; slot = 0; return; }
   if (c.IsAttackOn || c.IsSecondaryAttackOn || c.IsDemolitionOn) return;
   if (dkl && weapon == 3) {
     int anim = p.hasViewAnim ? p.viewAnim.ViewAnimInfo?.StateId ?? 0 : 0;
     if (anim != prevState) { if (anim == 69) pulse = t; prevState = anim; Logger.LogInfo("Blade anim " + anim + " slot " + weapon); }
     bool sheathed = anim == 39 || anim == 47 || (p.hasTorseAnim && p.torseAnim.SpecialMode);
     if (anim == 69) {
       if (b[8] && w != null && w.hasSpecial && (w.special.EffectLevel & 8192) != 0 && w.special.Level > 0 && p.viewAnim.RemainTime < 400 && t >= stanceAt) {
         int offset = p.GetClientTime() - w.special.Level;
         if (offset >= 0 && offset <= 65) { c.Buttons |= 2048; stanceAt = t + .32f; }
       }
       return;
     }
     if (anim == 36 || anim == 37 || anim == 46 || anim == 47 || anim == 70 || anim == 17) return;
     if (!sheathed && b[8]) {
       if (t >= stanceAt && t >= bladeAt) { c.Buttons |= 2048; stanceAt = t + .5f; Logger.LogInfo("Blade sheath " + anim); }
       return;
     }
   }
   if (t < next || t < bladeAt || (b[9] && grounded)) return;
   var origin = Pos(p); Vector3 aim = default; float best = liveRadius * liveRadius; bool found = false;
   foreach (PlayerEntity q in Contexts.sharedInstance.player.GetEntities()) {
     if (q == p || q.isMyPlayer || q.isPrediction || !q.hasBasicInfo || !q.hasFpos || q.IsDead() || q.GetTeam() == p.GetTeam()) continue;
     Vector3 delta = Pos(q) - origin;
     if (delta.sqrMagnitude > best) continue;
     float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
     if (!Fx.Fury && Mathf.Abs(Mathf.DeltaAngle(c.CameraYaw * .01f, angle)) > 45) continue;
     found = true; aim = delta; best = delta.sqrMagnitude;
   }
   if (!found) return;
   if (weapon == 1 || weapon == 2) {
     if (slot == 0) { slot = weapon; returnAt = t + 1.6f; c.Weapon = 3; next = t + .42f; }
   } else if (weapon == 3) {
     if (Fx.Fury) {
       var input = Contexts.sharedInstance.userCommand.input;
       float yaw = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
       float pitch = Mathf.Clamp(Mathf.Atan2(aim.z, Mathf.Sqrt(aim.x * aim.x + aim.y * aim.y)) * Mathf.Rad2Deg, -80, 80);
       float a = (yaw - c.CameraYaw * .01f) * Mathf.Deg2Rad;
       float f = c.MoveForward, r = c.MoveRight;
       c.MoveForward = f * Mathf.Cos(a) - r * Mathf.Sin(a); c.MoveRight = f * Mathf.Sin(a) + r * Mathf.Cos(a);
       input.Yaw = yaw; input.Pitch = pitch; c.CameraYaw = (short)(yaw * 100); c.CameraPitch = (short)(pitch * 100);
     }
     if (dkl) Logger.LogInfo("Draw request " + Mathf.Sqrt(best));
     c.Buttons |= !dkl && b[7] ? 512 : 64; pulse = t; bladeAt = t + .32f;
     if (!dkl) { returnAt = t + (b[7] ? .88f : .55f); next = returnAt + .23f; }
   }
 }

 void GetLiveMeleeInfo(out string title, out string status, out float fill) {
   title = ""; status = ""; fill = -1f;
   var ctx = Contexts.sharedInstance;
   if (ctx == null || ctx.player == null) return;
   var p = ctx.player.myPlayerEntity;
   if (p == null || p.IsDead() || !p.hasCurrentWeapon || p.currentWeapon.Weapon != 3) return;
   string wn = (p.GetCurrentWeaponName() ?? (p.hasBasicInfo ? p.basicInfo.Current.CurrentWeaponName : "") ?? "").ToLowerInvariant();
   if (wn.Length == 0) return;
   var w = ctx.weapon != null ? ctx.weapon.currentWeaponEntity : null;
   int anim = p.hasViewAnim && p.viewAnim.ViewAnimInfo != null ? p.viewAnim.ViewAnimInfo.StateId : 0;
   bool special = (p.hasTorseAnim && p.torseAnim.SpecialMode) || (w != null && w.hasSpecial && w.special.SpecialMode);
   int pwr = w != null && w.hasPower ? w.power.Power : 0;
   int maxPwr = w != null && w.hasPower ? w.power.MaxPower : 0;

   if (wn.StartsWith("mikaduki_sword_dkl")) {
     title = "幻锋";
     int cap = maxPwr > 0 ? maxPwr : 1000;
     fill = Mathf.Clamp01(pwr / (float)cap);
     status = anim == 69 ? "连拔窗口 · [E] 收刀" : (special || anim == 39 || anim == 47 ? $"入鞘蓄能 {pwr}/{cap}" : "待机 · [E] 入鞘");
   } else if (wn.StartsWith("guqin_trans_sword")) {
     title = "广陵·贰";
     fill = speed > 950f ? Mathf.Clamp01(speed / 2200f) : (special ? 1f : .25f);
     status = speed > 950f ? $"剑影冲刺 {speed:F0}u/s" : (special ? "剑形态 · [右键] 突刺" : "琴形态 · [E] 切剑");
   } else if (wn == "block_umbrella") {
     title = "玄天";
     bool blk = anim == 63 || anim == 64;
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : (blk ? 1f : .2f);
     status = blk ? "开伞格挡 · 弹反充能" : "[右键] 开伞 / 突刺";
   } else if (wn == "sword_heaven_judge") {
     title = "仲裁巨剑";
     bool cnt = anim == 69 || anim == 70 || anim == 37;
     fill = cnt ? 1f : (special || anim == 63 || anim == 64 ? .75f : .25f);
     status = cnt ? "反击横扫 · 击飞!" : (special ? "格挡姿态" : "三连斩 · [V] 瞬挡");
   } else if (wn == "double_fangs_g") {
     title = "黄金毒牙";
     fill = Mathf.Clamp01(speed / 825f);
     status = $"满速身法 · {speed:F0} u/s";
   } else if (wn == "brave_dagger") { title = "耀光"; fill = special ? 1f : .35f; status = "[E] 发射刀刃"; }
   else if (wn == "light_with_shadow") { title = "含光承影"; fill = special ? 1f : .2f; status = special ? "剑气斩激活" : "[E] 剑气斩"; }
   else if (wn.StartsWith("awakening")) { title = "涤罪圣辉"; fill = special ? 1f : .2f; status = special ? "无敌换刀帧!" : "[E] 圣辉无敌"; }
   else if (wn == "double_blade") { title = "藏锋"; fill = .55f; status = "化劲 · 拼刀缴械"; }
   else if (wn == "gemini_blade") { title = "幽冥"; fill = special ? 1f : .4f; status = special ? "幽冥记账中" : "日月形态"; }
   else if (wn.StartsWith("nunchakus_legend")) { title = "瑶光"; fill = special ? 1f : .4f; status = special ? "星影破盾" : "[E] 星影满盾"; }
   else if (wn == "asura_blade") { title = "鬼刃修罗"; fill = .45f; status = "[R]/[E] 双技能"; }
   else if (wn == "jump_hammer") { title = "跳跳锤"; fill = speed > 820f ? 1f : .3f; status = "[右键] 冲刺减伤"; }
 }

 void DrawMeleeTacticalHud() {
   if (!Fx.MeleeHud || !inBattle || open) return;
   var ctx = Contexts.sharedInstance;
   if (ctx == null || ctx.player == null) return;
   var p = ctx.player.myPlayerEntity;
   if (p == null || p.IsDead() || !p.hasCurrentWeapon || p.currentWeapon.Weapon != 3) return;
   string wn = (p.GetCurrentWeaponName() ?? (p.hasBasicInfo ? p.basicInfo.Current.CurrentWeaponName : "") ?? "").ToLowerInvariant();
   if (wn.Length == 0) return;

   var w = ctx.weapon != null ? ctx.weapon.currentWeaponEntity : null;
   int anim = p.hasViewAnim && p.viewAnim.ViewAnimInfo != null ? p.viewAnim.ViewAnimInfo.StateId : 0;
   bool special = (p.hasTorseAnim && p.torseAnim.SpecialMode) || (w != null && w.hasSpecial && w.special.SpecialMode);
   int pwr = w != null && w.hasPower ? w.power.Power : 0;
   int maxPwr = w != null && w.hasPower ? w.power.MaxPower : 0;
   int eff = w != null && w.hasSpecial ? w.special.EffectLevel : 0;

   string title = null, status = "", sub = "";
   float fill = -1f, mark = -1f;
   Color accent = ThemeAccent();

   if (wn.StartsWith("mikaduki_sword_dkl")) {
     title = "幻锋";
     int cap = maxPwr > 0 ? maxPwr : 1000;
     float reach = 140f + Mathf.Max(0, pwr) * .1f;
     if (anim == 69 && w != null && w.hasPower && w.power.MaxPower2 > w.power.Power2 && w.hasSpecial && w.special.Level > 0) {
       int ct = p.GetClientTime();
       float span = Mathf.Max(1f, w.power.MaxPower2 - w.power.Power2);
       fill = Mathf.Clamp01((ct - w.power.Power2) / span);
       mark = Mathf.Clamp01((w.special.Level + 35 - w.power.Power2) / span);
       status = "连拔窗口 · [E] 极速收刀";
       accent = ThemeHot();
     } else if (special || anim == 39 || anim == 47 || anim == 36) {
       fill = Mathf.Clamp01(pwr / (float)cap);
       status = "入鞘蓄能 · 左键拔刀";
       sub = $"动能 {pwr}/{cap} · 刀距 {reach:F0}u";
     } else {
       fill = Mathf.Clamp01(pwr / (float)cap);
       status = "待机 · [E] 收刀入鞘";
       sub = $"动能 {pwr}/{cap}";
     }
   } else if (wn == "double_fangs_g") {
     title = "黄金毒牙";
     fill = Mathf.Clamp01(speed / 825f);
     status = speed > 740f ? "满速八向连跳中!" : "轻盈跑图 · 八向连跳";
     sub = $"当前空速 {speed:F0} / 825 u/s · 连续 {chain} 跳";
     if (speed > 740f) accent = ThemeHot();
   } else if (wn.StartsWith("guqin_trans_sword")) {
     title = "广陵·贰";
     if (speed > 950f) {
       status = $"剑影冲刺 · {speed:F0} u/s";
       fill = Mathf.Clamp01(speed / 2200f);
       accent = ThemeHot();
     } else if (special || anim == 39 || anim == 47 || anim == 46) {
       status = "剑形态 · [右键] 疾影突刺";
       fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : 1f;
     } else {
       status = "琴形态 · [E] 切换剑形态";
       fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : 0.25f;
     }
   } else if (wn == "block_umbrella") {
     title = "玄天";
     bool blocking = anim == 63 || anim == 64;
     status = blocking ? "开伞格挡中 · 弹反充能" : "待机 · [右键] 开伞 / 突刺";
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : (blocking ? 1f : 0f);
     if (blocking) accent = ThemeHot();
   } else if (wn == "sword_heaven_judge") {
     title = "仲裁巨剑";
     bool counter = anim == 69 || anim == 70 || anim == 37;
     bool blocking = anim == 63 || anim == 64 || special;
     status = counter ? "反击横扫 · 弹飞击退!" : (blocking ? "格挡姿态 · 蓄势反击" : "三连斩 · [V] 取消瞬挡");
     fill = counter ? 1f : (blocking ? 0.72f : (maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : 0f));
     if (counter) accent = ThemeHot();
   } else if (wn == "brave_dagger") {
     title = "耀光";
     status = special ? "刃光激活 · [E] 飞刃" : "[E] 发射刀刃";
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : (special ? 1f : 0.3f);
   } else if (wn == "light_with_shadow") {
     title = "含光承影";
     status = (eff & 64) != 0 || special ? "剑气斩激活 · 双[E] 消前摇" : "[E] 剑气斩状态";
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : (special ? 1f : 0f);
   } else if (wn.StartsWith("awakening")) {
     title = "涤罪圣辉";
     status = special ? "圣辉无敌帧 · 可瞬切背包" : "[E] 无敌换刀姿态";
     fill = special ? 1f : 0.2f;
     if (special) accent = ThemeHot();
   } else if (wn == "double_blade") {
     title = "藏锋";
     status = special ? "破招缴械就绪 · 卡前后摇" : "化劲护体 · 拼刀缴械";
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : 0.5f;
   } else if (wn == "gemini_blade") {
     title = "幽冥";
     bool sun = (eff & 32) != 0;
     status = (sun ? "日形态 · 回血刀光" : "月形态 · 远距免伤") + (special ? " · 记账中" : "");
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : (special ? 1f : 0.4f);
   } else if (wn.StartsWith("nunchakus_legend")) {
     title = "瑶光";
     status = special ? "星影破盾 · 不可格挡" : "双节棍 · [E] 星影满盾";
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : (special ? 1f : 0.4f);
   } else if (wn == "asura_blade") {
     title = "鬼刃修罗";
     status = special ? "修罗形态 · [R] 影袭突进" : "[R] / [E] 双主动技能";
     fill = maxPwr > 0 ? Mathf.Clamp01(pwr / (float)maxPwr) : 0.4f;
   } else if (wn == "jump_hammer") {
     title = "跳跳锤";
     status = speed > 820f ? "高伤冲刺减伤中" : "[右键] 极速冲刺 + 减伤";
     fill = speed > 820f ? 1f : 0.3f;
   } else {
     return;
   }

   // 当全境封锁 3D 全息翼板已开启时，日常状态已优雅集成于右下 3D 翼板中；
   // 仅在幻锋拔刀连拔关键窗口 (mark >= 0) 或 3D 翼板关闭时才弹出中下方放大版毛玻璃条 + 边缘动态光波
   if (Fx.HoloHud && mark < 0f) return;

   float wBox = 356f, hBox = sub.Length > 0 ? 74f : 60f;
   float bx = Screen.width * .5f - wBox * .5f;
   float by = Screen.height * .63f;
   FrostedPanel(new Rect(bx, by, wBox, hBox), new Color(.028f, .044f, .076f, .48f), accent, 18f, leftBar: true, phaseOffset: 0.25f, glowStrength: 1.40f);

   Short(bx + 18, by + 8, 102, title, 16, accent);
   Short(bx + 116, by + 9, wBox - 132, status, 14, white);

   if (fill >= 0f) {
     float barY = by + 36f;
     Box(bx + 18, barY, wBox - 36, 7f, Tint(.20f), 3);
     Box(bx + 18, barY, (wBox - 36) * Mathf.Clamp01(fill), 7f, accent, 3);
     if (mark >= 0f) {
       float mx = bx + 18 + (wBox - 36) * Mathf.Clamp01(mark);
       Box(mx - 7, barY - 3, 14, 13f, new Color(1f, .92f, .35f, .62f), 3);
       Box(mx - 1, barY - 4, 2, 15f, white, 1);
     }
   }
   if (sub.Length > 0) Short(bx + 18, by + 46, wBox - 36, sub, 12, new Color(.86f, .90f, .96f, .94f));
 }
}
