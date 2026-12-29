using UnityEngine;
using C = Vape.Cfg.Config;
using Vape.Feature;
using System.Collections.Generic;

public sealed partial class ShareWare {
 System.Reflection.FieldInfo binding;
 string[] tabs = { "瞄准设置", "射击控制", "幻锋", "身法连跳", "玩家标记", "场景物品", "界面与视角", "训练仪表", "角色外观", "本地配置", "快捷背包", "音乐与光效" };
 int[] rows = { 98, 139, 180, 221, 296, 337, 378, 419, 496, 537, 578, 619 };

 void Nav(Texture tex) {
   Color ac = ThemeAccent();
   Box(0, 0, 920, 740, new Color(.008f, .013f, .024f, .32f), 32);
   Box(1, 1, 199, 738, Tint(.048f), 31);
   GUI.DrawTexture(new Rect(0, 0, 920, 740), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(.2f), 1, 32);
   L(26, 18, "S", 34, ac, true); L(62, 30, "SHAREWARE", 17, white, true);
   L(25, 75, "CONTROL", 11, muted, true); L(25, 267, "VISUALS", 11, muted, true); L(25, 466, "LIBRARY", 11, muted, true);
   for (int i = 0; i < tabs.Length; i++) {
     int y = rows[i];
     if (page == i || new Rect(11, y, 178, 40).Contains(Event.current.mousePosition))
       Box(11, y, 178, 40, page == i ? new Color(ac.r, ac.g, ac.b, .18f) : Tint(.07f), 10);
     L(26, y + 7, new[] { "◎", "＋", "◇", "↗", "◉", "▤", "◈", "≋", "♙", "▣", "B", "♪" }[i], 17, page == i ? ac : muted, true);
     L(62, y + 7, tabs[i], 15, page == i ? white : muted, page == i);
     if (Hit(11, y, 178, 40)) { page = i; waiting = false; binding = null; }
   }
   Box(20, 658, 160, 1, Tint(.13f)); L(25, 678, "F12 / Esc 关闭", 13, muted);
   L(137, 678, "保存", 14, ac); if (Hit(128, 672, 54, 40)) { Save(); Toast("配置已保存"); }
   L(230, 28, "离线训练    /    " + tabs[page], 17, white, true);
   L(564, 30, "扩展配置    " + profile + "   ›", 14, white);
   if (Hit(560, 22, 180, 40)) { Save(); profile = profile == "Default" ? "Practice" : "Default"; ReadExtras(); }
   Box(808, 39, 7, 7, inBattle ? ac : muted, 4); L(825, 30, inBattle ? "局内" : "等待", 14, muted);
   Box(226, 78, 664, 1, Tint(.1f));
   L(230, 683, "SHAREWARE   /   4.0 · HOLO RAIN", 12, muted, true);
   L(744, 683, tex && glass ? "DUAL KAWASE" : "DARK", 12, muted, true);
 }

 void Options(int x, int y, string title, params string[] items) {
   Color ac = ThemeAccent();
   L(x + 6, y, title, 13, muted, true); y += 31;
   Box(x, y, 322, items.Length * 45, Tint(.068f), 16);
   foreach (string item in items) {
     var parts = item.Split('|'); var f = typeof(Fx).GetField(parts[0]) ?? typeof(C).GetField(parts[0]);
     if (f == null) throw new System.MissingFieldException(parts[0]);
     if (item != items[0]) Box(x + 16, y, 290, 1, Tint(.07f));
     if (new Rect(x, y, 322, 45).Contains(Event.current.mousePosition)) Box(x + 2, y + 2, 318, 41, Tint(.07f), 11);
     var value = f.GetValue(null);
     L(x + 16, y + 10, parts[1], 15, white);
     if (value is bool flag) {
       if (Hit(x, y, 322, 45)) f.SetValue(null, !flag);
       Box(x + 263, y + 12, 40, 22, flag ? new Color(ac.r, ac.g, ac.b, .72f) : new Color(0, 0, 0, .7f), 11);
       Box(x + (flag ? 283 : 265), y + 14, 18, 18, flag ? white : muted, 9);
     } else if (value is KeyCode) {
       L(x + 192, y + 10, binding == f ? "等待按键" : value.ToString(), 14, ac);
       if (Hit(x, y, 322, 45)) { binding = f; waiting = true; }
     } else {
       float n = System.Convert.ToSingle(value);
       float v = GUI.HorizontalSlider(new Rect(x + 135, y + 15, 106, 20), n, int.Parse(parts[2]), int.Parse(parts[3]));
       if (v != n) f.SetValue(null, value is int ? (object)Mathf.RoundToInt(v) : v);
       L(x + 254, y + 11, n.ToString(value is int ? "0" : "0.0"), 13, ac);
     }
     y += 45;
   }
 }

 int[] selected = new int[3];
 void Picker(int i, int y, string title, List<string> list, System.Action<string> put) {
   L(232, y, title, 13, muted, true);
   if (list.Count == 0) { L(232, y + 32, "资源未加载", 14, muted); return; }
   int n = selected[i] % list.Count;
   Box(226, y + 30, 322, 46, Tint(.08f), 12);
   L(240, y + 40, "‹", 16, ThemeAccent()); L(270, y + 40, list[n], 13, white); L(517, y + 40, "›", 16, ThemeAccent());
   if (Hit(226, y + 30, 44, 46)) selected[i] = (n + list.Count - 1) % list.Count;
   if (Hit(504, y + 30, 44, 46)) selected[i] = (n + 1) % list.Count;
   ActionButton(568, y + 31, "应用    " + (n + 1) + " / " + list.Count, () => put(list[n]));
 }

 void Pages() {
   switch (page) {
     case 10:
       Options(226, 105, "快捷切换", "Quick|一键切背包", "Bag1|背包 1", "Bag2|背包 2", "Bag3|背包 3", "Bag4|背包 4", "Bag5|背包 5");
       L(578, 151, "按键直接提交原版换包请求（自动跳过当前包）。", 14, white);
       L(578, 191, "切包完成后自动切回近战槽位 3。", 14, muted);
       L(578, 225, "退格键清空绑定，Esc 取消。", 14, muted); break;
     case 11: MusicMenu(); break;
     case 0:
       Options(226, 104, "柔性瞄准", "SoftAim|启用", "SoftAimKey|激活键", "SoftAimVisCheck|可见性检查", "SoftAimFovDraw|视野圈", "SoftAimLine|目标连线", "SoftAimSmoothOn|平滑转向");
       Options(226, 430, "目标设置", "SoftAimFov|视野角度|1|180", "SoftAimSmooth|平滑度|1|30", "SoftAimBone|骨骼编号|0|21");
       Options(568, 104, "直接瞄准", "HardAim|启用", "HardAimOnKey|仅按键触发", "HardAimKey|激活键");
       Options(568, 303, "角度修正", "AngleFix|角度修正", "AngleFixRandom|随机角度", "AngleFixKey|切换键");
       Options(568, 504, "瞄准反馈", "Reticle|自定义准星", "HitNumbers|伤害数字"); break;
     case 1:
       Options(226, 104, "射击", "AutoFire|自动射击", "AutoFireNoScope|狙击枪需开镜", "AutoFireDelay|延迟激活", "AutoFireHold|持续时间|0|10");
       Options(568, 104, "武器", "RecoilStrip|后坐力控制", "RecoilSmooth|平滑恢复", "BlockSecondary|屏蔽右键", "ConePredict|散布预测", "InstantSniper|瞬狙", "InstantSniperKey|瞬狙按键", "ShotPath|弹道轨迹");
       break;
     case 4:
       Options(226, 104, "玩家信息", "EspMaster|玩家标记总开关", "EspName|名称", "EspHealthBar|生命条", "EspHealth|生命值", "EspDist|距离", "EspWeapon|武器", "EspBomb|炸弹携带者", "EspYaw|水平朝向", "EspPitch|俯仰角");
       Options(568, 104, "轮廓", "EspBox|包围框", "EspBoxStyle|边框样式|0|1", "EspBones|骨骼", "EspSnap|指示线", "EspCube|立体框", "ModelGlow|模型描边");
       Options(568, 435, "战斗反馈", "HitNumbers|伤害数字", "ShotPath|弹道轨迹", "ObserverPanel|观战列表"); break;
     case 5:
       Options(226, 104, "物品", "LootTags|掉落物名称", "LootGlow|掉落物描边", "ProjectileTags|投掷物", "FieldTags|场景效果", "PathAssist|风灵召回路径", "AntiFlash|抑制闪光效果", "BombClock|炸弹计时");
       Options(568, 104, "场景碰撞", "PhysxModel|显示碰撞模型", "PhysxBlackMap|黑色背景", "PhysxModelDistance|显示距离|30|250");
       ActionButton(568, 300, "解除帧率限制", WorldSettings.UnlockFrameRate);
       ActionButton(568, 355, "使用最低画质", WorldSettings.SetLowestQuality); break;
     case 6:
       Options(226, 104, "界面", "CsgoHud|CS 风格 HUD", "MiniMap|雷达", "VelocityRing|速度环", "KeyHud|按键面板", "Reticle|准星", "StateStrip|状态栏");
       Card(568, 105, "训练显示", 16, 3); Card(568, 323, "动态反馈", 22, 2);
       Options(226, 439, "镜头", "LensCustom|自定义视角", "LensFov|视野角度|30|150", "BlinkMoveKey|自由视角键");
       ActionButton(568, 468, "第三人称    F5", () => ToggleView("ThirdPerson"));
       ActionButton(568, 521, "自由视角    滚轮调速", () => ToggleView("FreeCam"));
       L(576, 580, cameraNotice, 13, muted); break;
     case 8:
       SkinChanger.Initialize();
       Picker(0, 112, "角色", SkinChanger.CharacterNames, SkinChanger.ChangeCharacter);
       Picker(1, 226, "背饰", SkinChanger.BackAccessoryNames, SkinChanger.ChangeBackAccessory);
       Picker(2, 340, "武器", SkinChanger.WeaponNames, SkinChanger.ChangeWeapon);
       L(230, 469, "本地预览，重生后可能被原版刷新。", 14, muted); break;
   }
 }
}
