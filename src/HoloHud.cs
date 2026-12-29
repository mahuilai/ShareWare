using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ShareWare {
 // Apple Vision Pro × 《全境封锁》 大圆角半透明毛玻璃 3D 全息悬浮 HUD：
 // - 真正使用 UI/SsjjBattleFrostedGlass (Dual Kawase 实时屏幕模糊) + 9-Slice 大圆角精灵，通透炫酷零死黑；
 // - 贴近相机安全内距 (27cm < 玩家胶囊半径)，绝不穿墙、完全避让中央瞄准视野；
 // - 右下角 3D 倾斜全息战术翼板（物理弹簧惯性 + 玻璃流光扫光 + 超大圆润空速表 + 药丸徽章 + HP/神器双胶囊条 + 16 柱圆角 FFT 频谱）
 // - 顶部 3D 空间全息毛玻璃悬浮灵动岛歌词（带圆角专辑封面 + 发光立体歌词 + 14 柱 FFT 律动，开启时自动取代 2D 框消除重复！）
 // - 全境封锁敌方 3D 全息锁定框（圆润四角括号 + 距离/血量 + 拔刀范围脉冲锁定）
 GameObject holoRoot, holoWingGo, holoLyricGo;
 Canvas holoWingCanvas, holoLyricCanvas;
 Font holoFont;
 Texture2D holoCardTex, holoRimTex, holoPillTex, holoScanTex, holoSweepTex, holoHaloTex, holoShockTex, holoCometTex;
 Sprite holoCardSprite, holoRimSprite, holoPillSprite, holoScanSprite, holoSweepSprite, holoHaloSprite, holoShockSprite, holoCometSprite;
 Material holoGlassMat;

 // 右下 3D 全息战术翼板元素（放大 + 高能边缘光污染 + 扩散/游走动态光波）
 Image holoWingBg, holoWingRim, holoWingGlow, holoWingGlowOuter, holoWingScan, holoWingSweep;
 Image holoWingWave1, holoWingWave2, holoWingCometTop, holoWingCometBot;
 Image holoDotImg, holoModePillBg, holoPeakPillBg, holoChainPillBg;
 Image holoHpFill, holoSpdFill, holoMeleeFill;
 Text holoHeaderTxt, holoModePillTxt, holoSpdValTxt, holoSpdUnitTxt, holoPeakTxt, holoChainTxt;
 Text holoHpTxt, holoMeleeTitleTxt, holoMeleeStatusTxt;
 Image[] holoEqBars;

 // 上方 3D 空间毛玻璃全息悬浮歌词灵动岛元素（放大 + 高能边缘光污染 + 扩散/游走动态光波）
 Image holoLyricBg, holoLyricRim, holoLyricGlow, holoLyricGlowOuter, holoLyricScan, holoLyricSweep, holoLyricProgFill;
 Image holoLyricWave1, holoLyricWave2, holoLyricCometTop, holoLyricCometBot;
 RawImage holoLyricCover;
 Image holoLyricCoverFrame;
 Text holoLyricTrackTxt, holoLyricClockTxt, holoLyricMainTxt, holoLyricNextTxt;
 Outline holoLyricMainGlow;
 Image[] holoLyricEqBars;

 Vector3 holoLocalSway;
 Vector3 holoLastCamPos;
 Quaternion holoLagRot = Quaternion.identity;
 bool holoAnchored;
 int holoLastTheme = -1;
 float holoSmoothSpd, holoSmoothHp = 100f, holoSmoothMelee = 0f;

 Font ResolveHoloFont() {
   if (holoFont) return holoFont;
   try {
     holoFont = Font.CreateDynamicFontFromOSFont(
       new[] { "Microsoft YaHei UI", "Segoe UI", "Microsoft YaHei", "SimHei", "Arial" }, 32);
   } catch { }
   if (!holoFont) holoFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
   return holoFont;
 }

 // 程序化高清 9-Slice 大圆角矩形贴图（填充 / 发光描边 / 全圆角药丸）
 static Texture2D BuildRoundedRectTex(int size, float radius, bool outlineOnly, float borderPx, float glowPx) {
   var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
   var px = new Color32[size * size];
   float half = size * .5f;
   float inset = glowPx + 1.5f;
   float bx = half - inset - radius;
   float by = half - inset - radius;
   for (int y = 0; y < size; y++) {
     for (int x = 0; x < size; x++) {
       float dx = Mathf.Max(0f, Mathf.Abs(x + .5f - half) - bx);
       float dy = Mathf.Max(0f, Mathf.Abs(y + .5f - half) - by);
       float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius; // <0 内部, >0 外部
       float a;
       if (!outlineOnly) {
         a = Mathf.Clamp01(.5f - dist * .85f);
       } else {
         float rim = Mathf.Clamp01(1f - Mathf.Abs(dist) / Mathf.Max(1f, borderPx));
         float outerGlow = glowPx > .5f ? Mathf.Exp(-Mathf.Max(0f, dist) * (3.2f / glowPx)) * .48f * Mathf.Clamp01((glowPx - dist) / glowPx) : 0f;
         float innerSheen = dist < 0f ? Mathf.Exp(dist * .16f) * .18f : 0f;
         a = Mathf.Clamp01(Mathf.Max(rim, outerGlow + innerSheen));
       }
       px[y * size + x] = new Color(1f, 1f, 1f, a);
     }
   }
   tex.SetPixels32(px);
   tex.Apply(false, true);
   return tex;
 }

 static Texture2D BuildSweepTex() {
   const int w = 128, h = 16;
   var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
   var px = new Color32[w * h];
   for (int y = 0; y < h; y++) {
     for (int x = 0; x < w; x++) {
       float u = (x + .5f) / w;
       float d = Mathf.Abs(u - .5f) * 2f;
       float a = Mathf.Exp(-d * d * 9f) * .22f;
       px[y * w + x] = new Color(1f, 1f, 1f, a);
     }
   }
   tex.SetPixels32(px);
   tex.Apply(false, true);
   return tex;
 }

 static Texture2D BuildHoloHaloTex(int size, float radius, float spread, bool shockRing) {
   var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
   var px = new Color32[size * size];
   float half = size * .5f;
   float bx = half - spread - radius;
   float by = half - spread - radius;
   for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) {
     float dx = Mathf.Max(0f, Mathf.Abs(x + .5f - half) - bx);
     float dy = Mathf.Max(0f, Mathf.Abs(y + .5f - half) - by);
     float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
     float a;
     if (shockRing) {
       float core = Mathf.Exp(-(dist * dist) / 5.5f);
       float tail = dist < 0f ? Mathf.Exp(dist * .22f) * .38f : Mathf.Exp(-dist * .36f) * .28f;
       a = Mathf.Clamp01(core * .98f + tail);
     } else {
       a = dist > 0f
         ? (Mathf.Exp(-dist * (1.85f / spread)) * .88f + Mathf.Exp(-dist * (5.0f / spread)) * .58f) * Mathf.Clamp01((spread - dist) / spread)
         : Mathf.Exp(dist * .14f) * .42f;
     }
     px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
   }
   tex.SetPixels32(px); tex.Apply(false, true); return tex;
 }

 static Texture2D BuildHoloCometTex() {
   const int w = 128, h = 24;
   var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
   var px = new Color32[w * h];
   for (int y = 0; y < h; y++) {
     float vy = ((y + .5f) / h) * 2f - 1f;
     float gy = Mathf.Exp(-vy * vy * 4.2f);
     for (int x = 0; x < w; x++) {
       float vx = ((x + .5f) / w) * 2f - 1f;
       float gx = Mathf.Exp(-vx * vx * 4.6f);
       px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(gx * gy));
     }
   }
   tex.SetPixels32(px); tex.Apply(false, true); return tex;
 }

 void EnsureHoloSpritesAndGlass() {
   if (!holoCardSprite) {
     holoCardTex = BuildRoundedRectTex(256, 52f, outlineOnly: false, borderPx: 0f, glowPx: 2f);
     holoCardSprite = Sprite.Create(holoCardTex, new Rect(0, 0, 256, 256), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(64, 64, 64, 64));

     holoRimTex = BuildRoundedRectTex(256, 52f, outlineOnly: true, borderPx: 3.0f, glowPx: 18f);
     holoRimSprite = Sprite.Create(holoRimTex, new Rect(0, 0, 256, 256), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(74, 74, 74, 74));

     holoHaloTex = BuildHoloHaloTex(256, 42f, 44f, shockRing: false);
     holoHaloSprite = Sprite.Create(holoHaloTex, new Rect(0, 0, 256, 256), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(90, 90, 90, 90));

     holoShockTex = BuildHoloHaloTex(256, 46f, 22f, shockRing: true);
     holoShockSprite = Sprite.Create(holoShockTex, new Rect(0, 0, 256, 256), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(74, 74, 74, 74));

     holoCometTex = BuildHoloCometTex();
     holoCometSprite = Sprite.Create(holoCometTex, new Rect(0, 0, 128, 24), new Vector2(.5f, .5f));

     holoPillTex = BuildRoundedRectTex(64, 28f, outlineOnly: false, borderPx: 0f, glowPx: 1f);
     holoPillSprite = Sprite.Create(holoPillTex, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(30, 30, 30, 30));

     holoScanTex = BuildScanlineTexture();
     holoScanSprite = Sprite.Create(holoScanTex, new Rect(0, 0, 4, 64), new Vector2(.5f, .5f));

     holoSweepTex = BuildSweepTex();
     holoSweepSprite = Sprite.Create(holoSweepTex, new Rect(0, 0, 128, 16), new Vector2(.5f, .5f));
   }

   if (!holoGlassMat && Shader.GetGlobalFloat("_BattleHudBlurReady") > .5f) {
     var shader = Shader.Find("UI/SsjjBattleFrostedGlass");
     if (!shader) foreach (var sh in Resources.FindObjectsOfTypeAll<Shader>()) if (sh.name == "UI/SsjjBattleFrostedGlass") { shader = sh; break; }
     if (shader) {
       holoGlassMat = new Material(shader);
       holoGlassMat.SetColor("_Color", new Color(.045f, .068f, .108f, .38f));
       holoGlassMat.SetFloat("_BlurStrength", .95f);
       holoGlassMat.SetFloat("_GrainStrength", .014f);
       holoGlassMat.SetFloat("_SheenStrength", .18f);
       holoGlassMat.SetFloat("_Desaturate", .16f);
       if (holoWingBg) holoWingBg.material = holoGlassMat;
       if (holoLyricBg) holoLyricBg.material = holoGlassMat;
       Logger.LogInfo("HoloHud 3D Frosted Glass shader bound: " + shader.name);
     }
   }
 }

 Texture2D BuildScanlineTexture() {
   if (holoScanTex) return holoScanTex;
   const int w = 4, h = 64;
   holoScanTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
   var px = new Color32[w * h];
   for (int y = 0; y < h; y++) {
     bool line = (y % 4) == 0;
     byte a = (byte)(line ? 24 : 3);
     for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, a);
   }
   holoScanTex.SetPixels32(px);
   holoScanTex.Apply(false, true);
   return holoScanTex;
 }

 static Image MakeUiImg(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color col, Sprite sprite = null, Image.Type imgType = Image.Type.Sliced) {
   var go = new GameObject(name);
   go.transform.SetParent(parent, false);
   var rt = go.AddComponent<RectTransform>();
   rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
   rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
   var img = go.AddComponent<Image>();
   img.color = col;
   if (sprite != null) { img.sprite = sprite; img.type = imgType; }
   img.raycastTarget = false;
   return img;
 }

 Text MakeUiText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, int size, TextAnchor align, FontStyle style, Color col) {
   var go = new GameObject(name);
   go.transform.SetParent(parent, false);
   var rt = go.AddComponent<RectTransform>();
   rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
   rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
   var txt = go.AddComponent<Text>();
   txt.font = ResolveHoloFont();
   txt.fontSize = size;
   txt.alignment = align;
   txt.fontStyle = style;
   txt.color = col;
   txt.horizontalOverflow = HorizontalWrapMode.Overflow;
   txt.verticalOverflow = VerticalWrapMode.Overflow;
   txt.raycastTarget = false;
   var sh = go.AddComponent<Shadow>();
   sh.effectColor = new Color(0f, 0f, 0f, .68f);
   sh.effectDistance = new Vector2(1.2f, -1.2f);
   return txt;
 }

 void EnsureHoloHud() {
   EnsureHoloSpritesAndGlass();
   if (holoRoot) return;
   holoRoot = new GameObject("ShareWare.HoloRoot");
   DontDestroyOnLoad(holoRoot);

   Color ac = ThemeAccent();
   Color hot = ThemeHot();

   // =========================================================================
   // 1) 右下角《全境封锁》大圆角半透明毛玻璃 3D 全息战术翼板 (448 x 292 px)
   // =========================================================================
   holoWingGo = new GameObject("ShareWare.HoloWing");
   holoWingGo.transform.SetParent(holoRoot.transform, false);
   holoWingCanvas = holoWingGo.AddComponent<Canvas>();
   holoWingCanvas.renderMode = RenderMode.WorldSpace;
   holoWingCanvas.sortingOrder = 520;
   var wRt = holoWingGo.GetComponent<RectTransform>();
   wRt.sizeDelta = new Vector2(448f, 292f);
   wRt.localScale = Vector3.one * 0.0246f;

   // 高能多层 3D 边缘光污染外溢 + 双重向外扩散动态能量光波环
   holoWingGlowOuter = MakeUiImg(wRt, "GlowOuter", Vector2.zero, Vector2.one, new Vector2(-48, -48), new Vector2(48, 48), new Color(ac.r, ac.g, ac.b, .72f), holoHaloSprite, Image.Type.Sliced);
   holoWingGlow = MakeUiImg(wRt, "Glow", Vector2.zero, Vector2.one, new Vector2(-22, -22), new Vector2(22, 22), new Color(hot.r, hot.g, hot.b, .76f), holoHaloSprite, Image.Type.Sliced);
   holoWingWave1 = MakeUiImg(wRt, "Wave1", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(ac.r, ac.g, ac.b, .85f), holoShockSprite, Image.Type.Sliced);
   holoWingWave2 = MakeUiImg(wRt, "Wave2", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(hot.r, hot.g, hot.b, .85f), holoShockSprite, Image.Type.Sliced);
   // 核心 Dual Kawase 实时模糊毛玻璃大圆角底板
   holoWingBg = MakeUiImg(wRt, "GlassBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(.08f, .12f, .19f, .54f), holoCardSprite, Image.Type.Sliced);
   if (holoGlassMat) holoWingBg.material = holoGlassMat;

   // 精细玻璃遮罩裁剪区（让扫描线与流光扫光完美服帖大圆角！）
   var clipGo = new GameObject("Clip");
   clipGo.transform.SetParent(wRt, false);
   var clipRt = clipGo.AddComponent<RectTransform>();
   clipRt.anchorMin = Vector2.zero; clipRt.anchorMax = Vector2.one;
   clipRt.offsetMin = new Vector2(3, 3); clipRt.offsetMax = new Vector2(-3, -3);
   clipGo.AddComponent<RectMask2D>();

   holoWingScan = MakeUiImg(clipRt, "Scan", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, .18f), holoScanSprite, Image.Type.Tiled);
   holoWingSweep = MakeUiImg(clipRt, "Sweep", new Vector2(0, 0), new Vector2(0, 1), new Vector2(-140, 0), new Vector2(0, 0), new Color(hot.r, hot.g, hot.b, .42f), holoSweepSprite, Image.Type.Simple);

   // 精致高光圆角描边 + 顶/底边动态游走能量光波彗星
   holoWingRim = MakeUiImg(wRt, "Rim", Vector2.zero, Vector2.one, new Vector2(-3, -3), new Vector2(3, 3), new Color(ac.r, ac.g, ac.b, .96f), holoRimSprite, Image.Type.Sliced);
   holoWingCometTop = MakeUiImg(wRt, "CometTop", new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -10), new Vector2(210, 12), new Color(hot.r, hot.g, hot.b, .95f), holoCometSprite, Image.Type.Simple);
   holoWingCometBot = MakeUiImg(wRt, "CometBot", new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, -12), new Vector2(210, 10), new Color(ac.r, ac.g, ac.b, .92f), holoCometSprite, Image.Type.Simple);

   // 顶部标题胶囊行
   holoDotImg = MakeUiImg(wRt, "PulseDot", new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -32), new Vector2(32, -22), hot, holoPillSprite, Image.Type.Sliced);
   holoHeaderTxt = MakeUiText(wRt, "Hdr", new Vector2(0, 1), new Vector2(0.65f, 1), new Vector2(40, -39), new Vector2(0, -14), 14, TextAnchor.MiddleLeft, FontStyle.Bold, new Color(.94f, .96f, 1f, .92f));
   holoHeaderTxt.text = "ISAC  ·  HOLO GLASS";

   holoModePillBg = MakeUiImg(wRt, "ModePill", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-124, -38), new Vector2(-18, -16), new Color(ac.r, ac.g, ac.b, .24f), holoPillSprite, Image.Type.Sliced);
   holoModePillTxt = MakeUiText(holoModePillBg.transform, "ModeTxt", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 12, TextAnchor.MiddleCenter, FontStyle.Bold, hot);
   holoModePillTxt.text = "AIR · 8-WAY";

   // 主视觉区：大号圆润空速 + 右侧双毛玻璃药丸（峰值 / 连跳）
   holoSpdValTxt = MakeUiText(wRt, "SpdVal", new Vector2(0, 1), new Vector2(0.45f, 1), new Vector2(22, -112), new Vector2(0, -44), 56, TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
   holoSpdUnitTxt = MakeUiText(wRt, "SpdUnit", new Vector2(0, 1), new Vector2(0.45f, 1), new Vector2(158, -104), new Vector2(220, -76), 14, TextAnchor.MiddleLeft, FontStyle.Bold, ac);
   holoSpdUnitTxt.text = "u/s";

   holoPeakPillBg = MakeUiImg(wRt, "PeakPill", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-170, -76), new Vector2(-18, -50), new Color(1f, 1f, 1f, .09f), holoPillSprite, Image.Type.Sliced);
   holoPeakTxt = MakeUiText(holoPeakPillBg.transform, "PeakTxt", Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0), 13, TextAnchor.MiddleCenter, FontStyle.Bold, new Color(.90f, .94f, 1f));

   holoChainPillBg = MakeUiImg(wRt, "ChainPill", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-170, -108), new Vector2(-18, -82), new Color(ac.r, ac.g, ac.b, .18f), holoPillSprite, Image.Type.Sliced);
   holoChainTxt = MakeUiText(holoChainPillBg.transform, "ChainTxt", Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0), 13, TextAnchor.MiddleCenter, FontStyle.Bold, hot);

   // 空速大圆角胶囊条
   MakeUiImg(wRt, "SpdTrack", new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -126), new Vector2(-22, -117), new Color(1, 1, 1, .14f), holoPillSprite, Image.Type.Sliced);
   holoSpdFill = MakeUiImg(wRt, "SpdFill", new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -126), new Vector2(36, -117), ac, holoPillSprite, Image.Type.Sliced);

   // HP / 护甲圆角胶囊条
   holoHpTxt = MakeUiText(wRt, "HpTxt", new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -156), new Vector2(-22, -134), 14, TextAnchor.MiddleLeft, FontStyle.Bold, new Color(.92f, .98f, .96f));
   MakeUiImg(wRt, "HpTrack", new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -168), new Vector2(-22, -159), new Color(1, 1, 1, .14f), holoPillSprite, Image.Type.Sliced);
   holoHpFill = MakeUiImg(wRt, "HpFill", new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -168), new Vector2(36, -159), new Color(.22f, .95f, .68f, .96f), holoPillSprite, Image.Type.Sliced);

   // 神器近战状态圆角胶囊条
   holoMeleeTitleTxt = MakeUiText(wRt, "MeleeT", new Vector2(0, 1), new Vector2(0.40f, 1), new Vector2(22, -200), new Vector2(0, -176), 15, TextAnchor.MiddleLeft, FontStyle.Bold, hot);
   holoMeleeStatusTxt = MakeUiText(wRt, "MeleeS", new Vector2(0.35f, 1), new Vector2(1, 1), new Vector2(0, -200), new Vector2(-22, -176), 13, TextAnchor.MiddleRight, FontStyle.Normal, Color.white);
   MakeUiImg(wRt, "MTrack", new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -212), new Vector2(-22, -203), new Color(1, 1, 1, .14f), holoPillSprite, Image.Type.Sliced);
   holoMeleeFill = MakeUiImg(wRt, "MFill", new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -212), new Vector2(36, -203), ac, holoPillSprite, Image.Type.Sliced);

   // 底部 16 柱大圆角胶囊实时 FFT 频谱律动
   holoEqBars = new Image[16];
   for (int i = 0; i < holoEqBars.Length; i++) {
     float bx = 24f + i * 25.2f;
     holoEqBars[i] = MakeUiImg(wRt, "Eq" + i, new Vector2(0, 0), new Vector2(0, 0), new Vector2(bx, 18f), new Vector2(bx + 15f, 26f), ac, holoPillSprite, Image.Type.Sliced);
   }

   // =========================================================================
   // 2) 顶部 3D 空间大圆角毛玻璃全息悬浮歌词灵动岛 (690 x 136 px)
   // =========================================================================
   holoLyricGo = new GameObject("ShareWare.HoloLyrics");
   holoLyricGo.transform.SetParent(holoRoot.transform, false);
   holoLyricCanvas = holoLyricGo.AddComponent<Canvas>();
   holoLyricCanvas.renderMode = RenderMode.WorldSpace;
   holoLyricCanvas.sortingOrder = 521;
   var lRt = holoLyricGo.GetComponent<RectTransform>();
   lRt.sizeDelta = new Vector2(690f, 136f);
   lRt.localScale = Vector3.one * 0.0240f;

   holoLyricGlowOuter = MakeUiImg(lRt, "LGlowOuter", Vector2.zero, Vector2.one, new Vector2(-46, -42), new Vector2(46, 42), new Color(ac.r, ac.g, ac.b, .70f), holoHaloSprite, Image.Type.Sliced);
   holoLyricGlow = MakeUiImg(lRt, "LGlow", Vector2.zero, Vector2.one, new Vector2(-20, -18), new Vector2(20, 18), new Color(hot.r, hot.g, hot.b, .74f), holoHaloSprite, Image.Type.Sliced);
   holoLyricWave1 = MakeUiImg(lRt, "LWave1", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(ac.r, ac.g, ac.b, .84f), holoShockSprite, Image.Type.Sliced);
   holoLyricWave2 = MakeUiImg(lRt, "LWave2", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(hot.r, hot.g, hot.b, .84f), holoShockSprite, Image.Type.Sliced);
   holoLyricBg = MakeUiImg(lRt, "LGlassBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(.07f, .11f, .18f, .46f), holoCardSprite, Image.Type.Sliced);
   if (holoGlassMat) holoLyricBg.material = holoGlassMat;

   var lClip = new GameObject("LClip");
   lClip.transform.SetParent(lRt, false);
   var lClipRt = lClip.AddComponent<RectTransform>();
   lClipRt.anchorMin = Vector2.zero; lClipRt.anchorMax = Vector2.one;
   lClipRt.offsetMin = new Vector2(3, 3); lClipRt.offsetMax = new Vector2(-3, -3);
   lClip.AddComponent<RectMask2D>();
   holoLyricScan = MakeUiImg(lClipRt, "LScan", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1, 1, 1, .14f), holoScanSprite, Image.Type.Tiled);
   holoLyricSweep = MakeUiImg(lClipRt, "LSweep", new Vector2(0, 0), new Vector2(0, 1), new Vector2(-160, 0), new Vector2(0, 0), new Color(hot.r, hot.g, hot.b, .36f), holoSweepSprite, Image.Type.Simple);

   holoLyricRim = MakeUiImg(lRt, "LRim", Vector2.zero, Vector2.one, new Vector2(-3, -3), new Vector2(3, 3), new Color(ac.r, ac.g, ac.b, .95f), holoRimSprite, Image.Type.Sliced);
   holoLyricCometTop = MakeUiImg(lRt, "LCometTop", new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -10), new Vector2(280, 12), new Color(hot.r, hot.g, hot.b, .94f), holoCometSprite, Image.Type.Simple);
   holoLyricCometBot = MakeUiImg(lRt, "LCometBot", new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, -12), new Vector2(280, 10), new Color(ac.r, ac.g, ac.b, .90f), holoCometSprite, Image.Type.Simple);

   // 左侧圆角发光专辑封面框
   holoLyricCoverFrame = MakeUiImg(lRt, "LCoverFrame", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, -46), new Vector2(110, 46), new Color(ac.r, ac.g, ac.b, .48f), holoCardSprite, Image.Type.Sliced);
   var covGo = new GameObject("LCover");
   covGo.transform.SetParent(lRt, false);
   var covRt = covGo.AddComponent<RectTransform>();
   covRt.anchorMin = new Vector2(0, 0.5f); covRt.anchorMax = new Vector2(0, 0.5f);
   covRt.offsetMin = new Vector2(22, -42); covRt.offsetMax = new Vector2(106, 42);
   holoLyricCover = covGo.AddComponent<RawImage>();
   holoLyricCover.raycastTarget = false;

   holoLyricTrackTxt = MakeUiText(lRt, "LTrk", new Vector2(0, 1), new Vector2(1, 1), new Vector2(126, -38), new Vector2(-220, -14), 16, TextAnchor.MiddleLeft, FontStyle.Bold, new Color(.94f, .96f, 1f, .94f));
   holoLyricClockTxt = MakeUiText(lRt, "LClk", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-220, -38), new Vector2(-128, -14), 13, TextAnchor.MiddleRight, FontStyle.Normal, muted);

   // 右上 12 柱圆角迷你实时 FFT 律动波
   holoLyricEqBars = new Image[12];
   for (int i = 0; i < holoLyricEqBars.Length; i++) {
     float bx = -114f + i * 8f;
     holoLyricEqBars[i] = MakeUiImg(lRt, "LEq" + i, new Vector2(1, 1), new Vector2(1, 1), new Vector2(bx, -36f), new Vector2(bx + 5f, -28f), ac, holoPillSprite, Image.Type.Sliced);
   }

   // 圆角胶囊播放进度条
   MakeUiImg(lRt, "LProgTrack", new Vector2(0, 1), new Vector2(1, 1), new Vector2(126, -50), new Vector2(-22, -44), new Color(1, 1, 1, .16f), holoPillSprite, Image.Type.Sliced);
   holoLyricProgFill = MakeUiImg(lRt, "LProgFill", new Vector2(0, 1), new Vector2(0, 1), new Vector2(126, -50), new Vector2(138, -44), ac, holoPillSprite, Image.Type.Sliced);

   // 发光大号立体全息悬浮主歌词 + 下一句预告
   holoLyricMainTxt = MakeUiText(lRt, "LMain", new Vector2(0, 1), new Vector2(1, 1), new Vector2(126, -96), new Vector2(-22, -54), 26, TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
   holoLyricMainGlow = holoLyricMainTxt.gameObject.AddComponent<Outline>();
   holoLyricMainGlow.effectColor = new Color(ac.r, ac.g, ac.b, .48f);
   holoLyricMainGlow.effectDistance = new Vector2(1.2f, -1.2f);
   holoLyricNextTxt = MakeUiText(lRt, "LNext", new Vector2(0, 0), new Vector2(1, 0), new Vector2(126, 14), new Vector2(-22, 42), 16, TextAnchor.MiddleLeft, FontStyle.Normal, hot);
 }

 void HoloUpdate() {
   var cam = ActiveCam();
   bool wantWing = inBattle && !open && Fx.HoloHud && cam != null;
   bool wantLyric = inBattle && !open && Fx.HoloLyrics && Fx.Island && cam != null && audioOut && audioOut.clip;
   if (!wantWing && !wantLyric) {
     if (holoRoot && holoRoot.activeSelf) holoRoot.SetActive(false);
     holoAnchored = false;
     return;
   }
   EnsureHoloHud();
   if (!holoRoot.activeSelf) holoRoot.SetActive(true);
   if (holoWingCanvas.worldCamera != cam) holoWingCanvas.worldCamera = cam;
   if (holoLyricCanvas.worldCamera != cam) holoLyricCanvas.worldCamera = cam;

   float dt = Mathf.Clamp(Time.unscaledDeltaTime, .001f, .05f);
   Vector3 camPos = cam.transform.position;
   Quaternion camRot = cam.transform.rotation;
   if (!holoAnchored) {
     holoLastCamPos = camPos;
     holoLagRot = camRot;
     holoLocalSway = Vector3.zero;
     holoAnchored = true;
     Logger.LogInfo($"HoloHud 3D Frosted Glass anchored (cam={cam.name}, fov={cam.fieldOfView:F1}, glassMat={(holoGlassMat != null)}, wing={wantWing}, lyric={wantLyric})");
   } else {
     // 绝对不滞后世界位置（825u/s 甚至 2200u/s 冲刺也永不掉到脑后！），只保留限幅物理惯性微晃 + 视角旋转弹性延迟
     Vector3 worldVel = (camPos - holoLastCamPos) / dt;
     holoLastCamPos = camPos;
     Vector3 localVel = Quaternion.Inverse(camRot) * worldVel;
     Vector3 targetSway = new Vector3(
       Mathf.Clamp(-localVel.x * 0.0020f, -1.6f, 1.6f),
       Mathf.Clamp(-localVel.y * 0.0022f, -1.3f, 1.3f),
       Mathf.Clamp(-localVel.z * 0.0012f, -1.2f, 1.2f));
     holoLocalSway = Vector3.Lerp(holoLocalSway, targetSway, 1f - Mathf.Exp(-12f * dt));

     holoLagRot = Quaternion.Slerp(holoLagRot, camRot, 1f - Mathf.Exp(-18f * dt));
     float ang = Quaternion.Angle(camRot, holoLagRot);
     if (ang > 7.5f) holoLagRot = Quaternion.RotateTowards(camRot, holoLagRot, 7.5f);
   }

   Color ac = ThemeAccent();
   Color hot = ThemeHot();
   float t = Time.unscaledTime;
   float bob = Mathf.Sin(t * 2.1f) * .18f;

   if (holoLastTheme != Fx.Theme) {
     holoLastTheme = Fx.Theme;
     holoWingGlow.color = new Color(ac.r, ac.g, ac.b, .34f);
     holoWingRim.color = new Color(ac.r, ac.g, ac.b, .86f);
     holoWingSweep.color = new Color(hot.r, hot.g, hot.b, .36f);
     holoDotImg.color = hot;
     holoModePillBg.color = new Color(ac.r, ac.g, ac.b, .24f);
     holoModePillTxt.color = hot;
     holoSpdUnitTxt.color = ac;
     holoChainPillBg.color = new Color(ac.r, ac.g, ac.b, .18f);
     holoChainTxt.color = hot;
     holoSpdFill.color = ac;
     holoMeleeTitleTxt.color = hot;
     holoMeleeFill.color = ac;

     holoLyricGlow.color = new Color(ac.r, ac.g, ac.b, .32f);
     holoLyricRim.color = new Color(ac.r, ac.g, ac.b, .82f);
     holoLyricSweep.color = new Color(hot.r, hot.g, hot.b, .30f);
     holoLyricCoverFrame.color = new Color(ac.r, ac.g, ac.b, .48f);
     holoLyricProgFill.color = ac;
     holoLyricMainGlow.effectColor = new Color(ac.r, ac.g, ac.b, .48f);
     holoLyricNextTxt.color = hot;
   }

   // 流光高光带 + 高能边缘动态光污染与扩散/游走能量光波
   float sweepPhase = Mathf.Repeat(t * .36f, 1f);
   float breath = .80f + .20f * Mathf.Sin(t * 3.6f);
   float glowScale = Mathf.Clamp(.75f + intensity * .75f, .60f, 1.55f);
   Color dynGlow = Fx.Rainbow ? Color.HSVToRGB(Mathf.Repeat(t * .26f, 1f), .60f, 1f) : ac;
   Color dynHot  = Fx.Rainbow ? Color.HSVToRGB(Mathf.Repeat(t * .26f + .16f, 1f), .45f, 1f) : hot;

   void Animate3dEdgeWaves(Image outerG, Image innerG, Image w1, Image w2, Image cTop, Image cBot, Image rim, float cardW, float phaseOff) {
     outerG.color = new Color(dynGlow.r, dynGlow.g, dynGlow.b, Mathf.Clamp01(.66f * glowScale * breath));
     innerG.color = new Color(dynHot.r, dynHot.g, dynHot.b, Mathf.Clamp01(.72f * glowScale * breath));
     rim.color = new Color(Color.Lerp(ac, dynHot, .45f).r, Color.Lerp(ac, dynHot, .45f).g, Color.Lerp(ac, dynHot, .45f).b, .96f);

     // 双重错峰 3D 扩散光波环
     for (int wi = 0; wi < 2; wi++) {
       var wImg = wi == 0 ? w1 : w2;
       float p = Mathf.Repeat(t * .68f + phaseOff + wi * .5f, 1f);
       float exp = Mathf.Lerp(2f, 44f, p);
       wImg.rectTransform.offsetMin = new Vector2(-exp, -exp);
       wImg.rectTransform.offsetMax = new Vector2(exp, exp);
       Color wc = Fx.Rainbow
         ? Color.HSVToRGB(Mathf.Repeat(t * .42f + phaseOff + wi * .35f, 1f), .65f, 1f)
         : Color.Lerp(ac, hot, 1f - p);
       wc.a = Mathf.Clamp01(Mathf.Pow(1f - p, 1.35f) * Mathf.Clamp01(p * 6f) * .92f * glowScale);
       wImg.color = wc;
     }

     // 顶边与底边相向游走的 3D 霓虹光波彗星
     float cometW = cardW * .42f;
     float u1 = Mathf.Repeat(t * .58f + phaseOff, 1f);
     float u2 = 1f - Mathf.Repeat(t * .58f + phaseOff + .35f, 1f);
     float x1 = Mathf.Lerp(28f, cardW - cometW - 28f, u1);
     float x2 = Mathf.Lerp(28f, cardW - cometW - 28f, u2);
     cTop.rectTransform.offsetMin = new Vector2(x1, -11f);
     cTop.rectTransform.offsetMax = new Vector2(x1 + cometW, 13f);
     cTop.color = new Color(dynHot.r, dynHot.g, dynHot.b, Mathf.Clamp01(.92f * glowScale));
     cBot.rectTransform.offsetMin = new Vector2(x2, -13f);
     cBot.rectTransform.offsetMax = new Vector2(x2 + cometW, 11f);
     cBot.color = new Color(dynGlow.r, dynGlow.g, dynGlow.b, Mathf.Clamp01(.88f * glowScale));
   }

   // 1. 更新右下角放大版大圆角半透明毛玻璃 3D 全息战术翼板（零位置滞后 + 高能 3D 动态边缘光波）
   holoWingGo.SetActive(wantWing);
   if (wantWing) {
     Vector3 wingPos = camPos + holoLagRot * (new Vector3(16.1f, -4.4f + bob, 27.5f) + holoLocalSway);
     Quaternion wingRot = holoLagRot * Quaternion.Euler(4.5f, -19.5f, 1.0f);
     holoWingGo.transform.position = wingPos;
     holoWingGo.transform.rotation = wingRot;
     Animate3dEdgeWaves(holoWingGlowOuter, holoWingGlow, holoWingWave1, holoWingWave2, holoWingCometTop, holoWingCometBot, holoWingRim, 448f, 0.12f);

     float sx = Mathf.Lerp(-160f, 580f, sweepPhase);
     holoWingSweep.rectTransform.offsetMin = new Vector2(sx, 0f);
     holoWingSweep.rectTransform.offsetMax = new Vector2(sx + 140f, 0f);
     holoDotImg.color = new Color(hot.r, hot.g, hot.b, breath);

     holoSmoothSpd = Mathf.Lerp(holoSmoothSpd, speed, 1f - Mathf.Exp(-16f * dt));
     holoSpdValTxt.text = $"{holoSmoothSpd:F0}";
     holoSpdValTxt.color = holoSmoothSpd > 740f ? hot : (holoSmoothSpd > 460f ? Color.white : new Color(.86f, .93f, 1f));
     holoModePillTxt.text = grounded ? (b[0] ? "BHOP READY" : "GROUND") : "AIR · 8-WAY";
     holoPeakTxt.text = $"峰值  {peak:F0} u/s";
     holoChainTxt.text = $"连跳  ×{chain}   最佳 {record}";
     float spdRatio = Mathf.Clamp01(holoSmoothSpd / 825f);
     holoSpdFill.rectTransform.offsetMax = new Vector2(22f + Mathf.Max(14f, 404f * spdRatio), -117f);

     int hp = 100, arm = 100;
     var p = Contexts.sharedInstance?.player?.myPlayerEntity;
     if (p != null && p.hasBasicInfo) {
       hp = Mathf.RoundToInt(p.basicInfo.Current.Hp);
       arm = Mathf.RoundToInt(p.basicInfo.Current.Zhuangjia);
     }
     holoSmoothHp = Mathf.Lerp(holoSmoothHp, hp, 1f - Mathf.Exp(-14f * dt));
     holoHpTxt.text = $"HP  {hp}    ·    AC  {arm}    ·    {(b[6] ? "幻锋 AUTO" : "手动")}";
     holoHpFill.rectTransform.offsetMax = new Vector2(22f + Mathf.Max(14f, 404f * Mathf.Clamp01(holoSmoothHp / 100f)), -159f);
     holoHpFill.color = hp > 40 ? new Color(.22f, .95f, .68f, .95f) : new Color(1f, .30f, .46f, .95f);

     GetLiveMeleeInfo(out string mTitle, out string mStatus, out float mFill);
     holoMeleeTitleTxt.text = string.IsNullOrEmpty(mTitle) ? "近战待命" : mTitle;
     holoMeleeStatusTxt.text = string.IsNullOrEmpty(mStatus) ? "原版八向连跳" : mStatus;
     float targetFill = mFill < 0f ? spdRatio : mFill;
     holoSmoothMelee = Mathf.Lerp(holoSmoothMelee, targetFill, 1f - Mathf.Exp(-14f * dt));
     holoMeleeFill.rectTransform.offsetMax = new Vector2(22f + Mathf.Max(14f, 404f * Mathf.Clamp01(holoSmoothMelee)), -203f);

     for (int i = 0; i < holoEqBars.Length; i++) {
       float amp = fftSmooth != null && i < fftSmooth.Length ? fftSmooth[i] : .15f;
       float bh = Mathf.Clamp(8f + amp * 46f, 8f, 54f);
       var rt = holoEqBars[i].rectTransform;
       rt.offsetMax = new Vector2(rt.offsetMax.x, 18f + bh);
       holoEqBars[i].color = Color.Lerp(ac, hot, Mathf.Clamp01(amp * 1.35f));
     }
   }

   // 2. 更新顶部放大版 3D 空间大圆角毛玻璃全息悬浮灵动岛（高能 3D 动态边缘光波）
   holoLyricGo.SetActive(wantLyric);
   if (wantLyric) {
     float ct = audioOut.time, len = Mathf.Max(1f, audioOut.clip.length);
     int idx = lines.FindLastIndex(l => l.Key <= ct);
     Vector3 lyricPos = camPos + holoLagRot * (new Vector3(0f, 9.5f + Mathf.Cos(t * 1.7f) * .14f, 29.5f) + holoLocalSway * .7f);
     Quaternion lyricRot = holoLagRot * Quaternion.Euler(9.2f, 0f, 0f);
     holoLyricGo.transform.position = lyricPos;
     holoLyricGo.transform.rotation = lyricRot;
     Animate3dEdgeWaves(holoLyricGlowOuter, holoLyricGlow, holoLyricWave1, holoLyricWave2, holoLyricCometTop, holoLyricCometBot, holoLyricRim, 690f, 0.56f);

     float lsx = Mathf.Lerp(-180f, 860f, sweepPhase);
     holoLyricSweep.rectTransform.offsetMin = new Vector2(lsx, 0f);
     holoLyricSweep.rectTransform.offsetMax = new Vector2(lsx + 160f, 0f);

     if (cover && holoLyricCover.texture != cover) holoLyricCover.texture = cover;
     string trk = (songs != null && song >= 0 && song < songs.Length) ? songs[song] : "LOCAL AUDIO";
     holoLyricTrackTxt.text = trk;
     holoLyricClockTxt.text = Clock(ct) + " / " + Clock(len);
     holoLyricMainTxt.text = idx >= 0 ? lines[idx].Value : trk;
     holoLyricNextTxt.text = (idx + 1 < lines.Count) ? lines[idx + 1].Value : "";

     float frac = Mathf.Clamp01(ct / len);
     holoLyricProgFill.rectTransform.offsetMax = new Vector2(126f + Mathf.Max(12f, 542f * frac), -44f);

     for (int i = 0; i < holoLyricEqBars.Length; i++) {
       float amp = fftSmooth != null && i < fftSmooth.Length ? fftSmooth[i] : .15f;
       float bh = Mathf.Clamp(5f + amp * 20f, 5f, 25f);
       var rt = holoLyricEqBars[i].rectTransform;
       rt.offsetMax = new Vector2(rt.offsetMax.x, -36f + bh);
       holoLyricEqBars[i].color = Color.Lerp(ac, hot, Mathf.Clamp01(amp * 1.3f));
     }
   }
 }

 void DrawHoloTargets() {
   if (!Fx.HoloHud || !inBattle || open) return;
   var cam = ActiveCam();
   var ctx = Contexts.sharedInstance;
   if (!cam || ctx == null || ctx.player == null) return;
   var me = ctx.player.myPlayerEntity;
   if (me == null || me.IsDead() || !me.hasFpos || !me.hasBasicInfo) return;

   Vector3 myOrigin = Pos(me);
   Color ac = ThemeAccent();
   Color hot = ThemeHot();
   float pulseWave = .75f + .25f * Mathf.Sin(Time.unscaledTime * 8f);

   foreach (PlayerEntity q in ctx.player.GetEntities()) {
     if (q == me || q.isMyPlayer || q.isPrediction || !q.hasBasicInfo || !q.hasFpos || q.IsDead() || q.GetTeam() == me.GetTeam()) continue;
     Vector3 qPos = Pos(q);
     float dist = (qPos - myOrigin).magnitude;
     if (dist > 1800f || dist < 10f) continue;

     Vector3 worldChest = SSJJMath.VectorCoordConverter.SsjjToUnity(qPos + new Vector3(0f, 0f, 115f));
     Vector3 sp = cam.WorldToScreenPoint(worldChest);
     if (sp.z < 20f) continue;

     float sx = sp.x, sy = Screen.height - sp.y;
     if (sx < -60 || sx > Screen.width + 60 || sy < -60 || sy > Screen.height + 60) continue;

     bool inStrike = liveRadius > 0 && dist <= liveRadius + 18f;
     float boxS = Mathf.Clamp(Screen.height * 66f / sp.z, 26f, 94f);
     float half = boxS * .5f;
     float arm = Mathf.Max(8f, boxS * .26f);
     Color col = inStrike ? new Color(hot.r, hot.g, hot.b, pulseWave) : new Color(ac.r, ac.g, ac.b, .76f);

     // 圆润全境封锁四角锁定括号 + 边缘光污染脉冲
     DrawEdgePollution(new Rect(sx - half, sy - half, boxS, boxS), col, dist * 0.002f, inStrike ? 1.25f : 0.72f);
     Box(sx - half, sy - half, arm, 3f, col, 2); Box(sx - half, sy - half, 3f, arm, col, 2);
     Box(sx + half - arm, sy - half, arm, 3f, col, 2); Box(sx + half - 3f, sy - half, 3f, arm, col, 2);
     Box(sx - half, sy + half - 3f, arm, 3f, col, 2); Box(sx - half, sy + half - arm, 3f, arm, col, 2);
     Box(sx + half - arm, sy + half - 3f, arm, 3f, col, 2); Box(sx + half - 3f, sy + half - arm, 3f, arm, col, 2);

     int hp = Mathf.RoundToInt(q.basicInfo.Current.Hp);
     Box(sx - half, sy - half - 9f, boxS, 4f, new Color(0, 0, 0, .52f), 2);
     Box(sx - half, sy - half - 9f, boxS * Mathf.Clamp01(hp / 100f), 4f, inStrike ? hot : new Color(.24f, .95f, .68f, .94f), 2);
     string tag = inStrike ? $"◈ 拔刀锁定 · {dist:F0}u" : $"{dist:F0}u";
     Short(sx - half, sy + half + 4f, 128f, tag, 11, inStrike ? hot : white);
   }
 }

 void DisposeHoloHud() {
   if (holoRoot) { Destroy(holoRoot); holoRoot = null; holoWingGo = null; holoLyricGo = null; }
   if (holoGlassMat) { Destroy(holoGlassMat); holoGlassMat = null; }
   if (holoCardTex) { Destroy(holoCardTex); holoCardTex = null; }
   if (holoRimTex) { Destroy(holoRimTex); holoRimTex = null; }
   if (holoHaloTex) { Destroy(holoHaloTex); holoHaloTex = null; }
   if (holoShockTex) { Destroy(holoShockTex); holoShockTex = null; }
   if (holoCometTex) { Destroy(holoCometTex); holoCometTex = null; }
   if (holoPillTex) { Destroy(holoPillTex); holoPillTex = null; }
   if (holoScanTex) { Destroy(holoScanTex); holoScanTex = null; }
   if (holoSweepTex) { Destroy(holoSweepTex); holoSweepTex = null; }
 }
}
