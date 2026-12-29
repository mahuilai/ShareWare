using UnityEngine;

public sealed partial class ShareWare {
 Texture2D glow, halo;
 GameObject corona, innerCorona;
 Material neon;
 int cachedTheme = -1;
 float intensity => Mathf.Clamp(Fx.Glow, 0, 100) * .01f;

 void EnsureLightMaps() {
   int t = Mathf.Clamp(Fx.Theme, 0, themeAccents.Length - 1);
   if (cachedTheme == t && glow && halo) return;
   if (glow) Destroy(glow);
   if (halo) Destroy(halo);
   glow = LightMap(false, t);
   halo = LightMap(true, t);
   if (neon) neon.mainTexture = halo;
   cachedTheme = t;
 }

 Texture2D LightMap(bool ring, int themeIdx) {
   int n = ring ? 512 : 128;
   var map = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
   var px = new Color32[n * n];
   Color baseCol = themeAuras[themeIdx];
   Color hotCol = themeHots[themeIdx];
   for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
     float u = 2 * (x + .5f) / n - 1, v = 2 * (y + .5f) / n - 1, r = Mathf.Sqrt(u * u + v * v);
     float d = Mathf.Abs(r - .84f);
     float a = ring
       ? Mathf.Exp(-d * 18) * .72f + Mathf.Exp(-d * 195) + .72f * Mathf.Exp(-Mathf.Abs(r - .79f) * 170) + .38f * Mathf.Exp(-Mathf.Abs(r - .66f) * 140)
       : Mathf.Exp(-r * r * 4.6f) * .54f + Mathf.Exp(-r * r * 58) * .60f;
     a *= Mathf.Clamp01((1 - r) * 12);
     float hotMix = Mathf.Pow(Mathf.Clamp01(a), 2.7f);
     Color c = Color.Lerp(baseCol, hotCol, hotMix);
     c.a = Mathf.Clamp01(a);
     px[y * n + x] = c;
   }
   map.SetPixels32(px); map.Apply(false, true); return map;
 }

 void Corona() {
   EnsureLightMaps();
   if (!corona) {
     neon = new Material(Shader.Find("Sprites/Default") ?? aura.shader); neon.mainTexture = halo;
     corona = new GameObject("ShareWare.Neon"); corona.transform.SetParent(plane.transform, false);
     corona.AddComponent<MeshFilter>().sharedMesh = plane.GetComponent<MeshFilter>().sharedMesh;
     var renderer = corona.AddComponent<MeshRenderer>();
     renderer.sharedMaterial = neon;
     renderer.receiveShadows = false;
     renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
     corona.transform.localScale = Vector3.one / .84f;
     corona.transform.localPosition = Vector3.up * .005f;

     // 双层反向旋转内环法阵
     innerCorona = new GameObject("ShareWare.NeonInner"); innerCorona.transform.SetParent(plane.transform, false);
     innerCorona.AddComponent<MeshFilter>().sharedMesh = plane.GetComponent<MeshFilter>().sharedMesh;
     var r2 = innerCorona.AddComponent<MeshRenderer>();
     r2.sharedMaterial = neon;
     r2.receiveShadows = false;
     r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
     innerCorona.transform.localScale = Vector3.one * .74f;
     innerCorona.transform.localPosition = Vector3.up * .012f;
   }
   bool on = Fx.Pink && intensity > 0;
   corona.SetActive(on);
   if (innerCorona) {
     innerCorona.SetActive(on);
     float t = Time.unscaledTime;
     float breathe = .72f + .04f * Mathf.Sin(t * 3.4f);
     innerCorona.transform.localScale = Vector3.one * breathe;
     innerCorona.transform.localRotation = Quaternion.Euler(0, -t * 78f, 0);
   }
   neon.color = new Color(1, 1, 1, Mathf.Clamp01(intensity * 1.12f));
 }

 void Light(Rect r, float a, Texture tex) {
   GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, Mathf.Clamp01(a * intensity)), 0, 0);
 }

 void Bloom() {
   if (!Fx.Pink || intensity <= 0) return;
   EnsureLightMaps();
   float t = Time.unscaledTime, dt = t - pulse, burst = Mathf.Clamp01(1 - dt / .72f), w = Screen.width, h = Screen.height;
   float breath = .60f + .12f * Mathf.Sin(3 * t) + burst * .55f;
   Color spark = ThemeHot(); spark.a = intensity;
   for (int i = 0; i < 2; i++) {
     float x = i * w;
     Light(new Rect(x - w * .38f, h * (.12f + .08f * Mathf.Sin(t * 1.6f + i * 3)), w * .76f, h * 1.26f), breath, glow);
     Light(new Rect(x - w * .28f, h * .70f, w * .56f, h * .62f), .92f, glow);
   }
   if (burst > 0) {
     // 拔刀斩双层全息扩散冲击波
     float d = (.22f + dt * 1.85f) * h;
     float d2 = (.14f + dt * 1.15f) * h;
     Light(new Rect((w - d) / 2, (h - d) / 2, d, d), burst, halo);
     Light(new Rect((w - d2) / 2, (h - d2) / 2, d2, d2), burst * .75f, halo);
     Light(new Rect(w * .08f, h * .53f, w * .84f, h * .085f), burst * .85f, glow);
   }
   for (int i = 0; i < 58; i++) {
     float a = i * 2.39996f + t * .28f;
     float r = burst > 0 ? .06f + dt * (.45f + i % 7 * .07f) : .34f + .23f * Mathf.Sin(i * 71.8f + t * .45f);
     float x = w * (.5f + r * Mathf.Cos(a)), y = h * (.5f + r * Mathf.Sin(a));
     float size = (.0022f + .0032f * Mathf.Abs(Mathf.Sin(i + t * 2.2f))) * h * (1 + burst);
     Light(new Rect(x - 6 * size, y - 6 * size, 12 * size, 12 * size), .85f, glow);
     Box(x - size * .5f, y - size * .5f, size, size, spark, 1);
     if (i % 5 == 0) {
       Light(new Rect(x - 10 * size, y - size, 20 * size, size * 2), .95f, glow);
       Light(new Rect(x - size, y - 5 * size, size * 2, 10 * size), .95f, glow);
     }
   }
 }
}
