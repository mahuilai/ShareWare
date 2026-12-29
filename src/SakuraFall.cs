using UnityEngine;

public sealed partial class ShareWare {
 GameObject sakuraGo;
 ParticleSystem sakuraPs;
 Texture2D sakuraTex;
 Material sakuraMat;
 int sakuraCachedTheme = -1;

 static Texture2D BuildSakuraPetalTexture() {
   const int n = 128;
   var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
   var px = new Color32[n * n];
   for (int y = 0; y < n; y++) {
     for (int x = 0; x < n; x++) {
       // 精致樱花单瓣造型：底部尖、上部圆润且带经典樱花心形微缺口
       float u = (x + .5f) / n * 2f - 1f;
       float v = (y + .5f) / n * 2f - 1f;
       float widthAtV = Mathf.Lerp(.18f, .72f, Mathf.SmoothStep(-1f, .45f, v)) * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((v - .1f) * .95f, 2f)));
       // 顶部中轴经典 V 型小缺口
       float notch = v > .36f ? Mathf.Exp(-u * u * 34f) * (v - .36f) * 1.45f : 0f;
       float shape = widthAtV - Mathf.Abs(u) - notch * .55f;
       float tipCut = Mathf.Clamp01((.92f - v - notch * .55f) * 6f) * Mathf.Clamp01((v + .92f) * 6f);
       float alpha = Mathf.Clamp01(shape * 9f) * tipCut;
       if (alpha <= .005f) { px[y * n + x] = new Color32(255, 255, 255, 0); continue; }
       // 花瓣根部偏深樱粉，边缘渐变为柔和透亮粉白，带细微中脉高光
       float centerGlow = Mathf.Exp(-u * u * 16f) * Mathf.Clamp01((.6f - v) * .8f);
       float rim = Mathf.Clamp01(1f - shape * 2.2f);
       float r = 1f;
       float g = Mathf.Clamp01(.66f + .26f * rim + .14f * centerGlow);
       float b = Mathf.Clamp01(.82f + .16f * rim + .10f * centerGlow);
       px[y * n + x] = new Color(r, g, b, alpha * .92f);
     }
   }
   tex.SetPixels32(px);
   tex.Apply(false, true);
   return tex;
 }

 void EnsureSakuraSystem() {
   if (!sakuraGo) {
     sakuraGo = new GameObject("ShareWare.SakuraFall");
     DontDestroyOnLoad(sakuraGo);
     sakuraPs = sakuraGo.AddComponent<ParticleSystem>();
     var main = sakuraPs.main;
     main.loop = true;
     main.playOnAwake = true;
     main.simulationSpace = ParticleSystemSimulationSpace.World;
     main.maxParticles = 320;
     main.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 7.6f);
     main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 48f);
     main.startSize = new ParticleSystem.MinMaxCurve(9f, 21f);
     main.startRotation3D = true;
     main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
     main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
     main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
     main.gravityModifier = 0f;

     var emission = sakuraPs.emission;
     emission.enabled = true;
     emission.rateOverTime = 46f;

     var shape = sakuraPs.shape;
     shape.enabled = true;
     shape.shapeType = ParticleSystemShapeType.Box;
     // SSJJ 厘米世界尺度：环绕相机 18m × 8m × 18m 飘落体积，类似原版圣诞游乐场空间飘雪
     shape.scale = new Vector3(1800f, 750f, 1800f);

     var vel = sakuraPs.velocityOverLifetime;
     vel.enabled = true;
     vel.space = ParticleSystemSimulationSpace.World;
     vel.x = new ParticleSystem.MinMaxCurve(-55f, 35f);
     vel.y = new ParticleSystem.MinMaxCurve(-135f, -68f);
     vel.z = new ParticleSystem.MinMaxCurve(-35f, 55f);

     var rot = sakuraPs.rotationOverLifetime;
     rot.enabled = true;
     rot.separateAxes = true;
     rot.x = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);
     rot.y = new ParticleSystem.MinMaxCurve(-2.8f, 2.8f);
     rot.z = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);

     var noise = sakuraPs.noise;
     noise.enabled = true;
     noise.strength = 48f;
     noise.frequency = 0.52f;
     noise.scrollSpeed = 0.35f;
     noise.octaveCount = 2;

     var col = sakuraPs.colorOverLifetime;
     col.enabled = true;
     var grad = new Gradient();
     grad.SetKeys(
       new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.95f, .14f), new GradientAlphaKey(.88f, .78f), new GradientAlphaKey(0f, 1f) }
     );
     col.color = grad;

     var psr = sakuraGo.GetComponent<ParticleSystemRenderer>();
     var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended")
       ?? Shader.Find("Particles/Alpha Blended")
       ?? Shader.Find("Sprites/Default");
     sakuraTex = BuildSakuraPetalTexture();
     sakuraMat = new Material(shader) { mainTexture = sakuraTex };
     psr.sharedMaterial = sakuraMat;
     psr.renderMode = ParticleSystemRenderMode.Billboard;
     psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
     psr.receiveShadows = false;
     sakuraCachedTheme = -1;
   }

   int t = Mathf.Clamp(Fx.Theme, 0, themeAccents.Length - 1);
   if (sakuraCachedTheme != t && sakuraPs != null) {
     sakuraCachedTheme = t;
     Color primary = t == 0 ? new Color(1f, .72f, .86f, 1f) : Color.Lerp(Color.white, themeAccents[t], .52f);
     Color secondary = t == 0 ? new Color(1f, .92f, .97f, 1f) : Color.Lerp(Color.white, themeHots[t], .35f);
     var main = sakuraPs.main;
     main.startColor = new ParticleSystem.MinMaxGradient(primary, secondary);
   }
 }

 void SakuraUpdate() {
   var cam = ActiveCam();
   bool active = inBattle && !open && Fx.Sakura && cam != null;
   if (!active) {
     if (sakuraGo && sakuraGo.activeSelf) sakuraGo.SetActive(false);
     return;
   }
   EnsureSakuraSystem();
   if (!sakuraGo.activeSelf) {
     sakuraGo.SetActive(true);
     if (sakuraPs && !sakuraPs.isPlaying) sakuraPs.Play();
   }
   // 锚定在相机前方与上方，随玩家 825u/s 飞驰形成真实 3D 穿行樱花雨
   Vector3 fwd = cam.transform.forward;
   fwd.y = 0f;
   if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();
   sakuraGo.transform.position = cam.transform.position + fwd * 320f + Vector3.up * 340f;
   var em = sakuraPs.emission;
   em.rateOverTime = 26f + intensity * 42f;
 }

 void DisposeSakura() {
   if (sakuraGo) { Destroy(sakuraGo); sakuraGo = null; sakuraPs = null; }
   if (sakuraMat) { Destroy(sakuraMat); sakuraMat = null; }
   if (sakuraTex) { Destroy(sakuraTex); sakuraTex = null; }
 }
}
