using UnityEngine;

public sealed partial class ShareWare {
 LineRenderer band;
 Material filament;
 Vector3 orb, orbSat1, orbSat2;
 static readonly int watts = Shader.PropertyToID("_SharePower");
 static readonly int emitter = Shader.PropertyToID("_ShareEmitter");
 static readonly int sphere = Shader.PropertyToID("_ShareOrb");

 void LightsOff() { Shader.SetGlobalVector(watts, Vector4.zero); if (band) band.enabled = false; }

 void Emit() {
   if (!Fx.Pink || intensity <= 0) { LightsOff(); return; }
   if (!band) {
     var child = new GameObject("Neon band"); child.transform.SetParent(plane.transform, false);
     band = child.AddComponent<LineRenderer>();
     filament = new Material(Shader.Find("Sprites/Default") ?? aura.shader);
     band.sharedMaterial = filament; band.useWorldSpace = false; band.loop = true; band.positionCount = 96;
     band.receiveShadows = false; band.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
     for (int i = 0; i < 96; i++) {
       float a = i * Mathf.PI / 48;
       band.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
     }
   }
   float t = Time.unscaledTime, burst = Mathf.Clamp01(1 - (t - pulse) * 2.4f);
   float lift = 18 + 8 * Mathf.Sin(t * 3.1f) + burst * 36;
   Vector3 center = plane.transform.position;
   band.enabled = true; band.widthMultiplier = 2.6f + burst * 3.6f;
   Color bc = ThemeAccent(); bc.a = intensity;
   band.startColor = band.endColor = bc;
   band.transform.localPosition = Vector3.up * (lift / liveRadius);

   float angle = t * 1.94f;
   orb = center + new Vector3(Mathf.Cos(angle) * liveRadius, 55 + Mathf.Sin(t * 3) * 22, Mathf.Sin(angle) * liveRadius);
   // 双反向交错高速环绕卫星光球
   float a1 = -t * 2.65f + 1.1f, a2 = t * 3.15f + 3.9f;
   orbSat1 = center + new Vector3(Mathf.Cos(a1) * liveRadius * .76f, 82 + Mathf.Cos(t * 3.7f) * 26, Mathf.Sin(a1) * liveRadius * .76f);
   orbSat2 = center + new Vector3(Mathf.Cos(a2) * liveRadius * .92f, 36 + Mathf.Sin(t * 4.2f) * 18, Mathf.Sin(a2) * liveRadius * .92f);

   Shader.SetGlobalVector(emitter, new Vector4(center.x, center.y, center.z, liveRadius) * .01f);
   Shader.SetGlobalVector(sphere, new Vector4(orb.x, orb.y, orb.z, 10.5f) * .01f);
   Shader.SetGlobalVector(watts, new Vector4(intensity * 1.15f, burst, lift * .01f, Fx.Theme));
 }

 void DrawOrbFlare(Camera cam, Vector3 pos, float sizeScale, float alphaMul) {
   Vector3 px = cam.WorldToScreenPoint(pos);
   if (px.z < 45) return;
   float x = px.x, y = Screen.height - px.y;
   float r = Mathf.Clamp(Screen.height * 10.5f * sizeScale / px.z, 10, Screen.height * .095f);
   if (Mathf.Abs(x - Screen.width * .5f) < 42 && Mathf.Abs(y - Screen.height * .5f) < 42) return;
   Light(new Rect(x - 3 * r, y - 3 * r, 6 * r, 6 * r), .9f * alphaMul, glow);
   Light(new Rect(x - r, y - r, 2 * r, 2 * r), 1f * alphaMul, glow);
   Light(new Rect(x - 4.4f * r, y - r * .11f, 8.8f * r, .22f * r), 1f * alphaMul, glow);
 }

 void OrbLight() {
   var cam = ActiveCam();
   if (!band || !band.enabled || !cam || !plane || !plane.activeSelf) return;
   EnsureLightMaps();
   DrawOrbFlare(cam, orb, 1.05f, 1.0f);
   DrawOrbFlare(cam, orbSat1, .68f, .78f);
   DrawOrbFlare(cam, orbSat2, .56f, .68f);
 }
}
