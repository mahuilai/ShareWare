using System.Collections.Generic;
using UnityEngine;

public sealed partial class ShareWare {
 static Color white = Color.white, muted = new Color(.69f, .72f, .8f), blue = new Color(.61f, .76f, 1);
 static Color Tint(float a) => new Color(.84f, .88f, 1, a);
 GUIStyle text;
 readonly GUIContent measureContent = new GUIContent();
 Vector2 offset;

 void Box(float x, float y, float w, float h, Color c, float radius = 0) {
   GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);
 }
 void L(float x, float y, string s, int size, Color color, bool bold = false) {
   text.fontSize = size; text.normal.textColor = color; text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
   GUI.Label(new Rect(x, y, 300, size + 10), s, text);
 }
 bool Hit(float x, float y, float w, float h) => GUI.Button(new Rect(x, y, w, h), GUIContent.none, GUIStyle.none);

 // 统一 Dual Kawase 模糊毛玻璃面板 + 全面板高能动态边缘光污染 & 扩散/游走光波
 void FrostedPanel(Rect area, Color tint, Color accent, float radius = 12f, bool leftBar = false, bool rightBar = false, float phaseOffset = 0f, float glowStrength = 1.25f) {
   // 1. 高能多层边缘光污染漫射 + 双重向外扩散动态光波环
   DrawEdgePollution(area, accent, phaseOffset, glowStrength);

   // 2. Dual Kawase 实时屏幕背景模糊 + 半透明深邃毛玻璃底板
   EnsureGlass();
   if (glass && Shader.GetGlobalFloat("_BattleHudBlurReady") > .5f)
     Graphics.DrawTexture(area, mask, new Rect(0, 0, 1, 1), 0, 0, 0, 0, new Color(.036f, .058f, .090f, .52f), glass);
   Box(area.x, area.y, area.width, area.height, tint, radius);

   // 3. 高亮结晶细边 + 边缘动态游走光波彗星
   Color hot = Color.Lerp(accent, white, .50f);
   GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(hot.r, hot.g, hot.b, .72f), 1.4f, radius);
   DrawEdgeCometWaves(area, accent, radius, phaseOffset);

   // 4. 发光主侧边能量条（自带高能内芯）
   if (leftBar) {
     Box(area.x + 1.5f, area.y + 4f, 4f, Mathf.Max(4, area.height - 8f), new Color(accent.r, accent.g, accent.b, .98f), 2);
     Box(area.x + 2.5f, area.y + 6f, 1.8f, Mathf.Max(4, area.height - 12f), new Color(1f, 1f, 1f, .78f), 1);
   }
   if (rightBar) {
     Box(area.x + area.width - 5.5f, area.y + 3f, 4f, Mathf.Max(4, area.height - 6f), new Color(accent.r, accent.g, accent.b, .98f), 2);
     Box(area.x + area.width - 4.3f, area.y + 5f, 1.8f, Mathf.Max(4, area.height - 10f), new Color(1f, 1f, 1f, .78f), 1);
   }
 }

 // 高能边缘光污染漫射 + 向外扩散动态光波环 + 沿边流动能量光波彗星
 Texture2D edgeGlowTex, edgeWaveRingTex, edgeCometHTex;
 void EnsureEdgeGlow() {
   if (edgeGlowTex) return;
   const int w = 256, h = 96;
   const float spread = 24f, r = 14f;
   edgeGlowTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
   edgeWaveRingTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
   var pxGlow = new Color32[w * h];
   var pxRing = new Color32[w * h];
   float hx = w * .5f - spread - r;
   float hy = h * .5f - spread - r;
   for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
     float dx = Mathf.Max(0f, Mathf.Abs(x + .5f - w * .5f) - hx);
     float dy = Mathf.Max(0f, Mathf.Abs(y + .5f - h * .5f) - hy);
     float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
     // 宽幅高能霓虹光污染曲线：强外溢漫射 + 紧贴边缘炽热光核
     float g = d > 0f
       ? (Mathf.Exp(-d * (1.75f / spread)) * .86f + Mathf.Exp(-d * (5.2f / spread)) * .62f) * Mathf.Clamp01((spread - d) / spread)
       : Mathf.Exp(d * .22f) * .48f;
     pxGlow[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(g));

     // 锐利向外扩散的动态能量光波环（薄亮环 + 柔美拖尾）
     float ringCore = Mathf.Exp(-(d * d) / 4.2f);
     float ringTail = d < 0f ? Mathf.Exp(d * .35f) * .42f : Mathf.Exp(-d * .55f) * .28f;
     pxRing[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(ringCore * .96f + ringTail));
   }
   edgeGlowTex.SetPixels32(pxGlow); edgeGlowTex.Apply(false, true);
   edgeWaveRingTex.SetPixels32(pxRing); edgeWaveRingTex.Apply(false, true);

   // 横向流动光波彗星贴图（亮白核心 + 霓虹渐变能量光尾）
   const int cw = 128, ch = 16;
   edgeCometHTex = new Texture2D(cw, ch, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
   var pxC = new Color32[cw * ch];
   for (int y = 0; y < ch; y++) {
     float vy = ((y + .5f) / ch) * 2f - 1f;
     float gy = Mathf.Exp(-vy * vy * 4.5f);
     for (int x = 0; x < cw; x++) {
       float vx = ((x + .5f) / cw) * 2f - 1f;
       float gx = Mathf.Exp(-vx * vx * 4.8f);
       pxC[y * cw + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(gx * gy));
     }
   }
   edgeCometHTex.SetPixels32(pxC); edgeCometHTex.Apply(false, true);
 }

 void DrawEdgePollution(Rect area, Color glowCol, float phaseOffset = 0f, float strength = 1.25f) {
   EnsureEdgeGlow();
   float t = Time.unscaledTime;
   float mul = Mathf.Clamp(strength * (.76f + intensity * .75f), .60f, 1.75f);
   float breathe = .84f + .16f * Mathf.Sin(t * 3.6f + phaseOffset * 6.28f);
   Color hot = Color.Lerp(glowCol, white, .46f);

   // 1. 三层高能边缘霓虹光污染（广域氛围洗光 + 饱和中层霓虹晕 + 贴边炽热光核）
   GUI.DrawTexture(new Rect(area.x - 28f, area.y - 22f, area.width + 56f, area.height + 44f),
     edgeGlowTex, ScaleMode.StretchToFill, true, 0, new Color(glowCol.r, glowCol.g, glowCol.b, Mathf.Clamp01(.58f * mul * breathe)), 0, 0);
   GUI.DrawTexture(new Rect(area.x - 16f, area.y - 13f, area.width + 32f, area.height + 26f),
     edgeGlowTex, ScaleMode.StretchToFill, true, 0, new Color(glowCol.r, glowCol.g, glowCol.b, Mathf.Clamp01(.76f * mul * breathe)), 0, 0);
   GUI.DrawTexture(new Rect(area.x - 7f, area.y - 6f, area.width + 14f, area.height + 12f),
     edgeGlowTex, ScaleMode.StretchToFill, true, 0, new Color(hot.r, hot.g, hot.b, Mathf.Clamp01(.72f * mul * breathe)), 0, 0);

   // 2. 双相错峰向外扩散的动态光波环（真实可见的光污染能量脉冲波向外辐射！）
   for (int wIdx = 0; wIdx < 2; wIdx++) {
     float p = Mathf.Repeat(t * 0.72f + phaseOffset + wIdx * 0.5f, 1f);
     float padX = Mathf.Lerp(2f, 26f, p);
     float padY = Mathf.Lerp(2f, 20f, p);
     float fade = Mathf.Pow(1f - p, 1.35f) * Mathf.Clamp01(p * 6f);
     Color wc = Fx.Rainbow
       ? Color.HSVToRGB(Mathf.Repeat(t * 0.52f + phaseOffset + wIdx * 0.35f, 1f), .62f, 1f)
       : Color.Lerp(glowCol, hot, 1f - p);
     wc.a = Mathf.Clamp01(fade * .86f * mul);
     GUI.DrawTexture(new Rect(area.x - padX, area.y - padY, area.width + padX * 2f, area.height + padY * 2f),
       edgeWaveRingTex, ScaleMode.StretchToFill, true, 0, wc, 0, 0);
   }
 }

 void DrawEdgeCometWaves(Rect area, Color glowCol, float radius, float phaseOffset) {
   EnsureEdgeGlow();
   float t = Time.unscaledTime;
   float mul = Mathf.Clamp(.75f + intensity * .70f, .60f, 1.55f);
   Color hot = Color.Lerp(glowCol, white, .62f);

   // 顶边与底边相向游走的动态霓虹光波彗星
   float span = Mathf.Max(20f, area.width - radius * 1.4f);
   float cometW = Mathf.Clamp(area.width * .42f, 44f, 148f);
   float uTop = Mathf.Repeat(t * 0.68f + phaseOffset, 1f);
   float uBot = 1f - Mathf.Repeat(t * 0.68f + phaseOffset + .35f, 1f);

   float topX = area.x + radius * .7f + uTop * span - cometW * .5f;
   float botX = area.x + radius * .7f + uBot * span - cometW * .5f;

   // 外溢光带 + 炽白光波核心（顶边）
   float cTopX = Mathf.Max(area.x + 2f, topX);
   float cTopW = Mathf.Min(area.x + area.width - 2f, topX + cometW) - cTopX;
   if (cTopW > 6f) {
     GUI.DrawTexture(new Rect(cTopX, area.y - 5f, cTopW, 12f), edgeCometHTex, ScaleMode.StretchToFill, true, 0,
       new Color(glowCol.r, glowCol.g, glowCol.b, Mathf.Clamp01(.82f * mul)), 0, 0);
     GUI.DrawTexture(new Rect(cTopX + cTopW * .18f, area.y - 2f, cTopW * .64f, 5.5f), edgeCometHTex, ScaleMode.StretchToFill, true, 0,
       new Color(hot.r, hot.g, hot.b, Mathf.Clamp01(.95f * mul)), 0, 0);
   }

   // 外溢光带 + 炽白光波核心（底边）
   float cBotX = Mathf.Max(area.x + 2f, botX);
   float cBotW = Mathf.Min(area.x + area.width - 2f, botX + cometW) - cBotX;
   if (cBotW > 6f) {
     GUI.DrawTexture(new Rect(cBotX, area.y + area.height - 7f, cBotW, 12f), edgeCometHTex, ScaleMode.StretchToFill, true, 0,
       new Color(glowCol.r, glowCol.g, glowCol.b, Mathf.Clamp01(.78f * mul)), 0, 0);
     GUI.DrawTexture(new Rect(cBotX + cBotW * .18f, area.y + area.height - 3.5f, cBotW * .64f, 5.5f), edgeCometHTex, ScaleMode.StretchToFill, true, 0,
       new Color(hot.r, hot.g, hot.b, Mathf.Clamp01(.92f * mul)), 0, 0);
   }
 }

 void DisposeEdgeGlow() {
   if (edgeGlowTex) { Destroy(edgeGlowTex); edgeGlowTex = null; }
   if (edgeWaveRingTex) { Destroy(edgeWaveRingTex); edgeWaveRingTex = null; }
   if (edgeCometHTex) { Destroy(edgeCometHTex); edgeCometHTex = null; }
 }

 // 我的世界水影端 (LiquidBounce / Vape) 右上角放大版毛玻璃模块功能列表 + 边缘高能动态光污染光波
 struct ArrayEntry { public string Name; public string Tag; public float NameW; public float TotalW; }
 readonly List<ArrayEntry> arrayListBuf = new List<ArrayEntry>(16);

 void DrawArrayList() {
   if (!Fx.ArrayList || !inBattle || open) return;
   arrayListBuf.Clear();
   text.fontSize = 16; text.fontStyle = FontStyle.Bold;

   void AddMod(string name, string tag) {
     measureContent.text = name;
     float nw = text.CalcSize(measureContent).x;
     float tw = 0f;
     if (!string.IsNullOrEmpty(tag)) {
       text.fontSize = 14; text.fontStyle = FontStyle.Normal;
       measureContent.text = " " + tag;
       tw = text.CalcSize(measureContent).x;
       text.fontSize = 16; text.fontStyle = FontStyle.Bold;
     }
     arrayListBuf.Add(new ArrayEntry { Name = name, Tag = tag, NameW = nw, TotalW = nw + tw + 30f });
   }

   if (b[0] && b[1]) AddMod("八向连跳", "原版");
   else if (b[0]) AddMod("连跳辅助", b[5] ? "TOGGLE" : "HOLD");
   if (b[6]) AddMod("自动幻锋", $"{range:F0}u · {(Fx.Fury ? "暴力" : "Lite")}");
   if (Fx.HoloHud) AddMod("全息悬浮", "Glass 3D");
   if (Fx.Sakura) AddMod("空间樱花", "3D Petal");
   if (Fx.Ring && Fx.Pink) AddMod("雨夜法阵", themeNames[Mathf.Clamp(Fx.Theme, 0, themeNames.Length - 1)]);
   if (Fx.MeleeHud) AddMod("神器状态条", "Glass");
   if (Fx.Island) AddMod("毛玻璃灵动岛", Fx.HoloLyrics ? "3D+FFT" : "FFT");
   if (Fx.Quick) AddMod("一键换包", "1-5");
#if EXTENDED
   if (Vape.Cfg.Config.EspMaster) AddMod("玩家透视", "ESP");
   if (Vape.Cfg.Config.SoftAim) AddMod("柔性瞄准", $"{Vape.Cfg.Config.SoftAimFov:F0}°");
   if (Vape.Cfg.Config.RecoilStrip) AddMod("后坐力抑制", Vape.Cfg.Config.RecoilSmooth ? "Smooth" : "Zero");
   if (Vape.Cfg.Config.AntiFlash) AddMod("防致盲", "ON");
#endif

   if (arrayListBuf.Count == 0) return;
   arrayListBuf.Sort((a, b) => b.TotalW.CompareTo(a.TotalW));

   float startY = 48f;
   float rowH = 33f;
   float t = Time.unscaledTime;
   Color ac = ThemeAccent();
   Color hot = ThemeHot();

   for (int i = 0; i < arrayListBuf.Count; i++) {
     var e = arrayListBuf[i];
     float rw = e.TotalW + 10f;
     float rx = Screen.width - 16f - rw;
     float ry = startY + i * (rowH + 7f);
     Color wave = Fx.Rainbow
       ? Color.HSVToRGB(Mathf.Repeat(t * 0.44f + i * 0.075f, 1f), .62f, 1f)
       : Color.Lerp(ac, hot, .5f + .5f * Mathf.Sin(t * 2.6f - i * .45f));

     Rect rowRect = new Rect(rx, ry, rw, rowH);
     FrostedPanel(rowRect, new Color(.026f, .042f, .072f, .46f), wave, 13f, leftBar: false, rightBar: true, phaseOffset: i * 0.14f, glowStrength: 1.35f);

     L(rx + 14f, ry + 3f, e.Name, 16, Color.Lerp(white, wave, .55f), true);
     if (!string.IsNullOrEmpty(e.Tag)) {
       L(rx + 14f + e.NameW + 7f, ry + 4f, e.Tag, 14, new Color(.92f, .95f, 1f, .92f), false);
     }
   }
 }

 void Card(int x, int y, string title, int first, int count) {
   L(x + 6, y, title, 13, muted, true);
   y += 32; Box(x, y, 322, count * 51, Tint(.073f), 17);
   Color ac = ThemeAccent();
   for (int i = first; i < first + count; i++, y += 51) {
     if (i != first) Box(x + 16, y, 290, 1, Tint(.065f));
     if (new Rect(x, y, 322, 51).Contains(Event.current.mousePosition)) Box(x + 2, y + 2, 318, 47, Tint(.06f), 12);
     if (Hit(x, y, 322, 51)) b[i] = !b[i];
     L(x + 19, y + 13, labels[i], 16, b[i] ? white : muted);
     Box(x + 260, y + 14, 43, 23, b[i] ? new Color(ac.r, ac.g, ac.b, .72f) : new Color(0, 0, 0, .7f), 12);
     Box(x + (b[i] ? 282 : 262), y + 16, 19, 19, b[i] ? white : muted, 10);
   }
 }

 void ActionButton(int x, int y, string title, System.Action action) {
   Box(x, y, 322, 44, Tint(new Rect(x, y, 322, 44).Contains(Event.current.mousePosition) ? .18f : .09f), 12);
   L(x + 17, y + 9, title, 15, white); L(x + 290, y + 8, "›", 19, ThemeAccent());
   if (Hit(x, y, 322, 44)) action();
 }

 Material glass; Texture2D mask;
 void EnsureGlass() {
   if (!glass && Shader.GetGlobalFloat("_BattleHudBlurReady") > .5f) {
     var shader = Shader.Find("UI/SsjjBattleFrostedGlass");
     if (!shader) foreach (var sh in Resources.FindObjectsOfTypeAll<Shader>()) if (sh.name == "UI/SsjjBattleFrostedGlass") { shader = sh; break; }
     if (shader) {
       glass = new Material(shader);
       glass.SetColor("_Color", new Color(.042f, .062f, .088f, .68f));
       glass.SetFloat("_BlurStrength", .90f); glass.SetFloat("_SheenStrength", .075f); glass.SetFloat("_Desaturate", .28f);
       mask = new Texture2D(920, 740, TextureFormat.RGBA32, false);
       var pixels = new Color32[920 * 740];
       for (int j = 0; j < 740; j++) for (int i = 0; i < 920; i++) {
         float dx = Mathf.Max(0, Mathf.Abs(i - 459.5f) - 428), dy = Mathf.Max(0, Mathf.Abs(j - 369.5f) - 338);
         pixels[j * 920 + i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(32.5f - Mathf.Sqrt(dx * dx + dy * dy))));
       }
       mask.SetPixels32(pixels); mask.Apply(false, true);
       Logger.LogInfo("Tab glass active " + shader.name);
     }
   }
 }

 void Glass() {
   var tex = Shader.GetGlobalFloat("_BattleHudBlurReady") > .5f ? Shader.GetGlobalTexture("_BattleHudBlurTex") : null;
   if (Event.current.type == EventType.Repaint) {
     EnsureGlass();
     if (glass && tex) Graphics.DrawTexture(new Rect(0, 0, 920, 740), mask, new Rect(0, 0, 1, 1), 0, 0, 0, 0, new Color(.042f, .068f, .102f, .54f), glass);
     else Box(0, 0, 920, 740, new Color(.042f, .068f, .102f, .97f), 32);
   }
   Color ac = ThemeAccent();
   Box(34, 1, 852, 1.5f, new Color(ac.r, ac.g, ac.b, .85f));
   Nav(tex);
   if (page == 3) {
#if EXTENDED
     Options(226, 537, "蹲跳", "CrouchAssist|蹲跳辅助", "CrouchAssistKey|触发键");
     Options(568, 537, "移动模式", "Airglide|手动起跳滑行", "GhostStep|幽灵步");
#endif
     Card(226, 107, "移动   /   BHOP", 0, 5); Card(568, 107, "激活方式", 5, 1);
     ActionButton(568, 204, waiting ? "按下新快捷键，Esc 取消" : "快捷键                         " + key, () => waiting = true);
     L(572, 263, b[5] ? "按一次启动，再按一次停止" : "按住快捷键启动，松开停止", 14, muted);
     Card(568, 316, "实时反馈", 10, 3);
     L(234, 423, "W A S D   /   原版八向输入", 15, ac, true);
     L(234, 459, "空中随方向键调整加速方向（原版手感）。", 14, white);
     L(234, 491, "开启转向优先后，鼠标控制左右摆动。", 14, muted);
   } else if (page == 2) {
     Card(226, 107, "近战   /   BLADE", 6, 4);
     L(575, 107, "拔刀距离    " + range + " u", 16, white);
     range = Mathf.Round(GUI.HorizontalSlider(new Rect(575, 158, 290, 24), range, 80, 350));
     Options(568, 193, "索敌与近战光效", "Fury|暴力拔刀", "MeleeHud|毛玻璃神器状态条", "Ring|显示攻击范围", "Pink|双环法阵与光污染", "Rainbow|水影彩虹流光字体");
     L(232, 416, Fx.Fury ? "暴力   /   转向圈内最近目标" : "Lite   /   正前方 90° 内出刀", 15, ac, true);
     L(232, 458, "幻锋使用 E 入鞘、左键拔刀，自动对齐连拔窗口。", 14, white);
     L(232, 493, "支持全境封锁 3D 全息锁定框与神器状态条。", 14, muted);
     L(232, 528, "实际半径取设定距离和当前刀距的较小值。", 14, muted);
   } else if (page == 7) {
     Card(226, 107, "速度   /   SPEED", 10, 6);
     Card(568, 107, "本轮   /   SESSION", 19, 3);
   } else if (page != 9) {
     Pages();
   } else {
     ActionButton(226, 114, "保存当前配置", Save);
     ActionButton(226, 171, "重新载入配置", Load);
     ActionButton(568, 114, "重置本轮统计", () => { record = chain = 0; peak = travel = 0; started = Time.unscaledTime; System.Array.Clear(history, 0, 64); });
     ActionButton(568, 171, "关闭所有功能", () => { System.Array.Clear(b, 0, b.Length); ResetExtras(); });
     L(232, 245, "关闭菜单时自动保存到 ShareWare.txt 与 .FX", 14, muted);
     L(232, 276, "现代大厅「创意工坊」修改的参数将在进局时自动热重载。", 13, ac);
   }
 }

 void OnGUI() {
   if (!inBattle) return;
   if (text == null) text = new GUIStyle(GUIStyle.none) { alignment = TextAnchor.MiddleLeft };
   GUI.depth = -11000;
   float x = Screen.width / 2f, y = Screen.height / 2f;
   if (open) {
     var original = GUI.matrix;
     float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1030f, Screen.height / 860f), .35f, 3.5f);
     GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
     x /= scale; y /= scale;
     var ev = Event.current;
     Rect r = new Rect(x - 460 + offset.x, y - 370 + offset.y, 920, 740);
     if (ev.type == EventType.MouseDrag && new Rect(r.x, r.y, 920, 78).Contains(ev.mousePosition)) {
       offset += ev.delta;
       offset.x = Mathf.Clamp(offset.x, -Mathf.Max(0, x - 460), Mathf.Max(0, x - 460));
       offset.y = Mathf.Clamp(offset.y, -Mathf.Max(0, y - 370), Mathf.Max(0, y - 370));
     }
     GUI.BeginGroup(r); Glass(); GUI.EndGroup(); GUI.matrix = original;
     if (ev.isMouse || ev.isKey) ev.Use();
     return;
   }
   if (Event.current.type != EventType.Repaint) return;
   Effects();
   Color ac = ThemeAccent();
   Color hot = ThemeHot();
   Color ink = b[23] && speed > 300 ? (speed > 700 ? hot : ac) : white;
   if (b[17]) Box(x - 2, y - 2, 4, 4, ac, 2);
   if (b[22] && Time.unscaledTime - landed < .16f) Box(x - 22, y + 25, 44, 2, hot);

   // 底部放大版 Dual Kawase 毛玻璃速度曲线 + 边缘动态光污染光波
   if (b[11]) {
     float gx = x - 156f, gy = Screen.height - 102f, gw = 312f, gh = 76f;
     FrostedPanel(new Rect(gx, gy, gw, gh), new Color(.026f, .042f, .072f, .46f), ac, 20f, phaseOffset: 0.42f, glowStrength: 1.35f);
     Box(gx + 18, gy + 15, gw - 36, 1.2f, new Color(ac.r, ac.g, ac.b, .42f));
     for (int i = 0; i < 64; i++) {
       float v = history[(i + head) & 63];
       float h = Mathf.Clamp(v * (52f / 860f), 3f, 54f);
       Color bar = v > 700 ? hot : (v > 360 ? ac : Tint(.62f));
       bar.a = .94f;
       Box(gx + 22f + i * 4.2f, gy + gh - 8f - h, 3.1f, h, bar, 1.5f);
     }
   }

   // 左侧放大版毛玻璃遥测胶囊 + 高能边缘动态光污染与扩散光波
   float row = hasKzSuite ? Screen.height * .135f : Screen.height * .19f;
   int rowIdx = 0;
   void Stat(string s) {
     Rect r = new Rect(18, row, 226, 31);
     Color glowC = Fx.Rainbow
       ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.44f + rowIdx * 0.085f, 1f), .62f, 1f)
       : ac;
     FrostedPanel(r, new Color(.026f, .042f, .072f, .46f), glowC, 14f, leftBar: true, phaseOffset: rowIdx * 0.13f, glowStrength: 1.35f);
     if (!Fx.Rainbow) {
       L(34, row + 2, s, 16, ink, true);
     } else {
       float cursor = 34;
       text.fontSize = 16; text.fontStyle = FontStyle.Bold;
       for (int i = 0; i < s.Length; i++) {
         string ch = s.Substring(i, 1);
         L(cursor, row + 2, ch, 16, Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 1.35f + i * .052f + row * .001f, 1), .58f, 1), true);
         measureContent.text = ch;
         cursor += text.CalcSize(measureContent).x;
       }
     }
     row += 37;
     rowIdx++;
   }
#if EXTENDED
   if (Vape.Cfg.Config.StateStrip) Stat((held ? "BHOP  " : "") + (b[6] ? "BLADE  " : "") + "HOLO 4.0");
#endif
   if (b[10]) Stat($"速度  {speed:F0} u/s");
   if (b[12]) Stat($"峰值  {peak:F0} u/s");
   if (b[13]) Stat($"腾空  {(grounded ? lastAir : Time.unscaledTime - airTime):F2} s");
   if (b[14]) Stat("连跳  " + chain);
   if (b[15]) Stat($"增速  {gain:+0;-0;0} u/s");
   if (b[16]) Stat((Input.GetKey(KeyCode.W) ? "W " : "- ") + (Input.GetKey(KeyCode.A) ? "A " : "- ") + (Input.GetKey(KeyCode.S) ? "S " : "- ") + (Input.GetKey(KeyCode.D) ? "D " : "- ") + (Input.GetKey(KeyCode.Space) ? " JUMP" : ""));
   if (b[18]) Stat($"{1 / Mathf.Max(frame, .001f):F0} FPS");
   if (b[19]) Stat($"计时  {Time.unscaledTime - started:F1} s");
   if (b[20]) Stat($"路程  {travel:F0} u");
   if (b[21]) Stat("最佳连跳  " + record);
 }
}
