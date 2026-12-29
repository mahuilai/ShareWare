using UnityEngine;
using UnityEngine.Networking;
using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public sealed partial class ShareWare {
 AudioSource audioOut; Texture2D cover, seal; Material aura; GameObject plane;
 string[] songs; int song, requestId; bool paused, loading;
 readonly List<KeyValuePair<float, string>> lines = new List<KeyValuePair<float, string>>();
 readonly float[] fftRaw = new float[64];
 readonly float[] fftSmooth = new float[16];

 static readonly string[] themeNames = { "樱粉", "极光青", "赛博紫", "翡翠绿" };
 static readonly Color[] themeAccents = {
   new Color(1f, .44f, .74f),
   new Color(.24f, .88f, 1f),
   new Color(.68f, .42f, 1f),
   new Color(.22f, .92f, .64f)
 };
 static readonly Color[] themeHots = {
   new Color(1f, .76f, .92f),
   new Color(.72f, .96f, 1f),
   new Color(.88f, .74f, 1f),
   new Color(.70f, 1f, .86f)
 };
 static readonly Color[] themeAuras = {
   new Color(1f, .08f, .51f),
   new Color(.06f, .78f, 1f),
   new Color(.54f, .16f, 1f),
   new Color(.08f, .82f, .48f)
 };
 static Color ThemeAccent() => themeAccents[Mathf.Clamp(Fx.Theme, 0, themeAccents.Length - 1)];
 static Color ThemeHot() => themeHots[Mathf.Clamp(Fx.Theme, 0, themeHots.Length - 1)];
 static Color ThemeAura() => themeAuras[Mathf.Clamp(Fx.Theme, 0, themeAuras.Length - 1)];

 static string CleanText(string raw) {
   if (string.IsNullOrEmpty(raw)) return "";
   string s = raw.Replace("\\u0026", "&").Replace("、、u0026", " & ").Replace("u0026", "&").Replace("\\&", "&").Replace("£º", "：").Replace("£¬", "，");
   bool hasCjk = false, hasHighLatin = false;
   for (int i = 0; i < s.Length; i++) {
     char ch = s[i];
     if (ch >= 0x4E00 && ch <= 0x9FFF) { hasCjk = true; break; }
     if (ch >= 0xA0 && ch <= 0xFF) hasHighLatin = true;
   }
   if (!hasCjk && hasHighLatin) {
     try {
       byte[] bytes = Encoding.GetEncoding(28591).GetBytes(s);
       string fixedStr = Encoding.GetEncoding(936).GetString(bytes);
       if (!string.IsNullOrEmpty(fixedStr) && fixedStr.IndexOf('\uFFFD') < 0) s = fixedStr;
     } catch { }
   }
   return Regex.Replace(s.Trim(), @"\s{2,}", " ");
 }

 void Index() {
   if (songs != null) return;
   var path = Path.Combine(media, "index.txt");
   songs = File.Exists(path) ? Array.ConvertAll(File.ReadAllLines(path, Encoding.UTF8), CleanText) : new string[0];
 }

 void Play(int i) {
   Index(); if (songs.Length == 0) return;
   if (!audioOut) {
     audioOut = gameObject.AddComponent<AudioSource>();
     audioOut.playOnAwake = false; audioOut.spatialBlend = 0; audioOut.ignoreListenerPause = true;
   }
   audioOut.Stop(); paused = false; loading = true; song = (i + songs.Length) % songs.Length;
   StartCoroutine(LoadSong(++requestId, Path.Combine(media, song.ToString())));
 }

 IEnumerator LoadSong(int id, string path) {
   using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(path + ".ogg").AbsoluteUri, AudioType.OGGVORBIS)) {
     yield return req.SendWebRequest();
     if (id != requestId) yield break;
     loading = false;
     if (!string.IsNullOrEmpty(req.error)) { Logger.LogWarning(req.error); paused = true; yield break; }
     var clip = DownloadHandlerAudioClip.GetContent(req);
     if (!clip) { paused = true; yield break; }
     if (audioOut.clip) Destroy(audioOut.clip);
     audioOut.clip = clip; audioOut.volume = Fx.Volume * .01f;
     if (!cover) cover = new Texture2D(2, 2);
     string jpg = path + ".jpg";
     if (File.Exists(jpg)) cover.LoadImage(File.ReadAllBytes(jpg));
     lines.Clear();
     string lrcPath = path + ".lrc";
     if (File.Exists(lrcPath)) {
       foreach (var rawLine in File.ReadAllLines(lrcPath, Encoding.UTF8)) {
         string lyric = CleanText(Regex.Replace(rawLine, @"\[[^\]]+\]", ""));
         if (lyric.Length == 0) continue;
         foreach (Match m in Regex.Matches(rawLine, @"\[(\d+):(\d+(?:\.\d+)?)\]"))
           lines.Add(new KeyValuePair<float, string>(int.Parse(m.Groups[1].Value) * 60 + float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), lyric));
       }
     }
     lines.Sort((a, b) => a.Key.CompareTo(b.Key));
     audioOut.Play();
     Logger.LogInfo("Island track " + song + " (" + songs[song] + ") cues " + lines.Count);
   }
 }

 void SampleAudioSpectrum() {
   float dt = Mathf.Clamp(Time.unscaledDeltaTime, .001f, .05f);
   float decay = 1f - Mathf.Exp(-14f * dt);
   if (audioOut && audioOut.isPlaying && !paused) {
     try { audioOut.GetSpectrumData(fftRaw, 0, FFTWindow.BlackmanHarris); } catch { }
     for (int i = 0; i < fftSmooth.Length; i++) {
       // 对数感分布：低频 1-2 bin，高频取多 bin 平均并放大
       int b0 = Mathf.Min(60, i * 2 + 1);
       float v = (fftRaw[b0] + fftRaw[b0 + 1] * .85f) * (3.6f + i * .75f);
       float target = Mathf.Clamp01(Mathf.Pow(v, .62f));
       fftSmooth[i] = target > fftSmooth[i] ? Mathf.Lerp(fftSmooth[i], target, .65f) : Mathf.Lerp(fftSmooth[i], target, decay);
     }
   } else {
     float t = Time.unscaledTime;
     for (int i = 0; i < fftSmooth.Length; i++) {
       float idle = .10f + .08f * Mathf.Abs(Mathf.Sin(t * 2.2f + i * .45f));
       fftSmooth[i] = Mathf.Lerp(fftSmooth[i], idle, decay);
     }
   }
 }

 void MusicUpdate() {
   if (inBattle && !open && Application.isFocused && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))) {
     if (Input.GetKeyDown(KeyCode.LeftBracket)) { Fx.Island = true; Play(song - 1); Toast("上一首 · " + (songs != null && songs.Length > 0 ? songs[song] : "")); }
     else if (Input.GetKeyDown(KeyCode.RightBracket)) { Fx.Island = true; Play(song + 1); Toast("下一首 · " + (songs != null && songs.Length > 0 ? songs[song] : "")); }
     else if (Input.GetKeyDown(KeyCode.P)) {
       if (!Fx.Island) { Fx.Island = true; Play(song); Toast("灵动岛 · 播放"); }
       else if (audioOut && !loading) { paused = !paused; if (paused) audioOut.Pause(); else audioOut.UnPause(); Toast(paused ? "灵动岛 · 暂停" : "灵动岛 · 继续"); }
     }
   }

   if (!Fx.Island || !inBattle) {
     if (audioOut) {
       requestId++; loading = false; audioOut.Stop();
       if (audioOut.clip) Destroy(audioOut.clip);
       Destroy(audioOut); audioOut = null;
     }
     SampleAudioSpectrum();
     return;
   }
   if (!audioOut) { Play(song); return; }
   audioOut.volume = Fx.Volume * .01f;
   if (!loading && !paused && !audioOut.isPlaying && audioOut.clip) Play(song + 1);
   SampleAudioSpectrum();
 }

 void MusicMenu() {
   Index();
   Options(226, 92, "雨夜音乐与全息视觉",
     "Island|毛玻璃歌词灵动岛",
     "HoloLyrics|3D 空间全息悬浮歌词",
     "HoloHud|全境封锁 3D 全息 HUD",
     "ArrayList|水影端毛玻璃功能列表",
     "Sakura|3D 空间相机樱花飘落",
     "Volume|播放音量|0|100",
     "Glow|雨夜光污染强度|0|100");

   // 4 主题切换条
   L(232, 444, "霓虹主题色   /   THEME", 12, muted, true);
   for (int t = 0; t < themeNames.Length; t++) {
     float tx = 226 + t * 82;
     bool active = Fx.Theme == t;
     Color ac = themeAccents[t];
     Box(tx, 468, 76, 28, active ? new Color(ac.r, ac.g, ac.b, .34f) : Tint(.08f), 8);
     if (active) Box(tx + 8, 494, 60, 2, ac, 1);
     Short(tx + 12, 472, 60, themeNames[t], 13, active ? white : muted);
     if (Hit(tx, 468, 76, 28)) { Fx.Theme = t; Toast("主题已切换 · " + themeNames[t]); }
   }

   // 媒体控制行（上一首 / 暂停 / 下一首）
   float cy = 508;
   Box(226, cy, 98, 36, Tint(.10f), 10); Short(250, cy + 7, 60, "上一首", 14, white);
   if (Hit(226, cy, 98, 36)) { Fx.Island = true; Play(song - 1); }

   Box(332, cy, 110, 36, new Color(ThemeAccent().r, ThemeAccent().g, ThemeAccent().b, .24f), 10);
   Short(358, cy + 7, 70, paused ? "继续" : "暂停", 14, white);
   if (Hit(332, cy, 110, 36)) {
     if (!Fx.Island) { Fx.Island = true; Play(song); }
     else if (audioOut && !loading) { paused = !paused; if (paused) audioOut.Pause(); else audioOut.UnPause(); }
   }

   Box(450, cy, 98, 36, Tint(.10f), 10); Short(474, cy + 7, 60, "下一首", 14, white);
   if (Hit(450, cy, 98, 36)) { Fx.Island = true; Play(song + 1); }

   if (cover) GUI.DrawTexture(new Rect(226, 554, 92, 92), cover);
   L(330, 560, "热键  Alt + [ / ] 切歌 · Alt + P 暂停", 12, ThemeAccent(), true);
   L(330, 584, "主题联动：法阵 / 樱花 / 全息 HUD / 水反", 12, muted);
   L(330, 608, "彩虹字体 & 霓虹粒子请在「幻锋」页微调", 12, muted);

   L(574, 94, "本地歌单   /   " + songs.Length, 14, muted, true);
   Color accent = ThemeAccent();
   for (int i = 0; i < songs.Length && i < 11; i++) {
     int y = 126 + i * 46;
     Box(568, y, 322, 42, i == song ? new Color(accent.r, accent.g, accent.b, .24f) : Tint(.07f), 10);
     Short(582, y + 9, 294, songs[i], 14, i == song ? accent : white);
     if (Hit(568, y, 322, 42)) { Fx.Island = true; Play(i); }
   }
 }

 void Short(float x, float y, float width, string s, int size, Color color) {
   text.fontSize = size; text.fontStyle = FontStyle.Normal; text.normal.textColor = color; text.clipping = TextClipping.Clip;
   GUI.Label(new Rect(x, y, width, size + 10), s, text);
 }

 string Clock(float sec) => ((int)sec / 60) + ":" + ((int)sec % 60).ToString("00");

 void Island() {
   // 当 3D 空间毛玻璃全息悬浮歌词灵动岛激活时自动隐藏 2D 框，避免上方重叠双份歌词！
   if (!Fx.Island || Fx.HoloLyrics || !inBattle || !audioOut || !audioOut.clip || !cover) return;
   float t = audioOut.time, len = audioOut.clip.length;
   int i = lines.FindLastIndex(l => l.Key <= t);
   // 2D 回退版放大毛玻璃灵动岛 + 高能动态边缘光污染光波 + 12 柱实时音频 FFT 律动频谱
   float w = 560f, h = 112f;
   float x = Screen.width * .5f - w * .5f, y = 58f;
   Color accent = ThemeAccent();
   Color hot = ThemeHot();
   FrostedPanel(new Rect(x, y, w, h), new Color(.030f, .046f, .078f, .46f), accent, 22f, leftBar: false, phaseOffset: 0.15f, glowStrength: 1.40f);

   Box(x + 14, y + 15, 80, 80, new Color(accent.r, accent.g, accent.b, .48f), 10);
   GUI.DrawTexture(new Rect(x + 16, y + 17, 76, 76), cover);

   Short(x + 106, y + 10, 290, songs[song], 16, white);
   Short(x + 400, y + 12, 82, Clock(t) + " / " + Clock(len), 13, muted);

   for (int bIdx = 0; bIdx < 12; bIdx++) {
     float amp = fftSmooth[bIdx];
     float bh = Mathf.Clamp(4f + amp * 22f, 4f, 24f);
     Box(x + 484 + bIdx * 5f, y + 32 - bh, 3f, bh, Color.Lerp(accent, hot, amp), 1.5f);
   }

   Box(x + 106, y + 40, 434, 4, Tint(.22f), 2);
   Box(x + 106, y + 40, 434 * t / Mathf.Max(1, len), 4, accent, 2);
   if (i >= 0) Short(x + 106, y + 50, 436, lines[i].Value, 17, white);
   if (i + 1 < lines.Count) Short(x + 106, y + 76, 436, lines[i + 1].Value, 13, hot);
 }

 void AuraUpdate() {
   var p = localPlayer;
   if (!inBattle || open || !Fx.Ring || !b[6] || liveRadius <= 0 || p == null || !p.hasFpos || p.IsDead()) {
     LightsOff();
     if (plane) plane.SetActive(false);
     return;
   }
   if (!plane) {
     var shader = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Particles/Additive") ?? Shader.Find("Sprites/Default");
     if (!shader) return;
     string ringPath = Path.Combine(media, "ring.png");
     if (File.Exists(ringPath)) { seal = new Texture2D(2, 2); seal.LoadImage(File.ReadAllBytes(ringPath)); } else { seal = LightMap(true, Mathf.Clamp(Fx.Theme, 0, themeAccents.Length - 1)); }
     aura = new Material(shader); aura.mainTexture = seal;
     plane = new GameObject("ShareWare.Radius"); DontDestroyOnLoad(plane);
     var mesh = new Mesh();
     mesh.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
     mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
     mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
     mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
     plane.AddComponent<MeshFilter>().sharedMesh = mesh;
     var renderer = plane.AddComponent<MeshRenderer>();
     renderer.sharedMaterial = aura;
     renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
     renderer.receiveShadows = false;
   }
   plane.SetActive(true); Corona();
   plane.transform.position = SSJJMath.VectorCoordConverter.SsjjToUnity(Pos(p)) + Vector3.up * 3;
   plane.transform.localScale = Vector3.one * liveRadius;
   plane.transform.rotation = Quaternion.Euler(0, Time.unscaledTime * 35, 0);
   Emit();
   Color c = Fx.Pink ? ThemeAura() : blue;
   c.a = .48f + .38f * Mathf.Clamp01(1 - (Time.unscaledTime - pulse) * 3);
   aura.SetColor(aura.HasProperty("_TintColor") ? "_TintColor" : "_Color", c);
 }

 void Effects() {
   Bloom();
   if (Fx.Pink) OrbLight();
   DrawHoloTargets();
   Island();
   DrawMeleeTacticalHud();
   DrawArrayList();
   float t = Time.unscaledTime;
   if (t < noteUntil) {
     float nw = 304f, nx = Screen.width * .5f - nw * .5f, ny = Screen.height * .72f;
     FrostedPanel(new Rect(nx, ny, nw, 40f), new Color(.032f, .048f, .080f, .64f), ThemeHot(), 14f, leftBar: true, phaseOffset: 0.6f, glowStrength: 1.40f);
     Short(nx + 20, ny + 7, nw - 36, note, 16, ThemeHot());
   }
 }

 void DisposeFx() {
   LightsOff();
   if (filament) Destroy(filament);
   if (innerCorona) { Destroy(innerCorona); innerCorona = null; }
   requestId++;
   if (audioOut) { audioOut.Stop(); if (audioOut.clip) Destroy(audioOut.clip); Destroy(audioOut); audioOut = null; }
   if (plane) { Destroy(plane.GetComponent<MeshFilter>().sharedMesh); Destroy(plane); }
   if (glow) Destroy(glow); if (halo) Destroy(halo); if (neon) Destroy(neon);
   if (seal) Destroy(seal); if (aura) Destroy(aura); if (cover) Destroy(cover);
 }
}
