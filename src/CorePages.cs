using UnityEngine;

public sealed partial class ShareWare {
#if EXTENDED
 bool ManualGlide => Vape.Cfg.Config.Airglide;
#else
 const bool ManualGlide = false;
 System.Reflection.FieldInfo binding;
 readonly string[] coreTabs = { "身法连跳", "幻锋", "快捷背包", "训练仪表", "音乐与光效", "本地配置" };
 readonly int[] ids = { 3, 2, 10, 7, 11, 9 };

 void Nav(Texture tex) {
   Color ac = ThemeAccent();
   Box(0, 0, 920, 740, new Color(.008f, .013f, .024f, .32f), 32);
   Box(1, 1, 199, 738, Tint(.048f), 31);
   GUI.DrawTexture(new Rect(0, 0, 920, 740), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(.2f), 1, 32);
   L(26, 22, "S", 34, ac, true); L(62, 34, "SHAREWARE", 17, white, true);
   for (int i = 0; i < ids.Length; i++) {
     int y = 110 + i * 60;
     if (page == ids[i]) {
       Box(12, y, 176, 46, new Color(ac.r, ac.g, ac.b, .18f), 12);
       L(230, 30, "离线训练    /    " + coreTabs[i], 18, white, true);
     }
     L(28, y + 10, "0" + (i + 1), 14, page == ids[i] ? ac : muted, true);
     L(64, y + 10, coreTabs[i], 16, page == ids[i] ? white : muted, page == ids[i]);
     if (Hit(12, y, 176, 46)) { page = ids[i]; waiting = false; binding = null; }
   }
   Box(20, 658, 160, 1, Tint(.13f));
   L(25, 678, "F12 / Esc 关闭", 13, muted);
   L(137, 678, "保存", 14, ac); if (Hit(128, 672, 54, 40)) { Save(); Toast("配置已保存"); }
   L(230, 683, "SHAREWARE   /   4.0 · HOLO RAIN", 12, muted, true);
   L(744, 683, tex && glass ? "DUAL KAWASE" : "DARK", 12, muted, true);
 }

 void ResetExtras() {
   Fx.Quick = Fx.Fury = Fx.Ring = Fx.Pink = Fx.Rainbow = Fx.Island = Fx.MeleeHud = Fx.ArrayList = Fx.HoloHud = Fx.HoloLyrics = Fx.Sakura = false;
 }

 void Pages() {
   switch (page) {
     case 10:
       Options(226, 105, "快捷切换", "Quick|一键切背包", "Bag1|背包 1", "Bag2|背包 2", "Bag3|背包 3", "Bag4|背包 4", "Bag5|背包 5");
       L(578, 151, "按键直接提交原版换包请求（自动跳过当前包）。", 14, white);
       L(578, 191, "切包完成后自动切回近战槽位 3。", 14, muted);
       L(578, 225, "退格键清空绑定，Esc 取消。", 14, muted); break;
     case 11: MusicMenu(); break;
   }
 }

 void Options(int x, int y, string title, params string[] items) {
   Color ac = ThemeAccent();
   L(x + 6, y, title, 13, muted, true); y += 31;
   Box(x, y, 322, items.Length * 45, Tint(.068f), 16);
   foreach (string item in items) {
     var parts = item.Split('|'); var f = typeof(Fx).GetField(parts[0]);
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
#endif
}
