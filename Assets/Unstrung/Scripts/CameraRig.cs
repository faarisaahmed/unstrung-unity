using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// Follows Bead on the play plane, leads movement, kicks and shakes on impact, and owns the lens (post).
    public class CameraRig
    {
        public readonly Camera cam; public const float ViewH = 13.2f;
        public Vector2 pos; Vector2 vel, kick, kickV; float look, trauma, zoom = 1, zoomTo = 1, punch, roll; public Vector2? focus, foe; public float focusZoom = 1, slow;
        readonly Volume vol; readonly Vignette vig; readonly ChromaticAberration chroma; readonly ColorAdjustments grade; public float hurt; public static bool Shake = true;
        public float HalfH => ViewH * zoom / 2; public float HalfW => HalfH * cam.aspect;

        public CameraRig(Transform parent)
        {
            var g = Kit.Node("camera", parent).gameObject; g.tag = "MainCamera"; cam = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); cam.orthographic = true; cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowHDR = true;
            var d = g.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.renderShadows = false;
            vol = Kit.Node("volume", parent).gameObject.AddComponent<Volume>(); vol.isGlobal = true; var p = vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = p.Add<Tonemapping>(true); tm.mode.value = TonemappingMode.Neutral;
            var b = p.Add<Bloom>(true); b.intensity.value = .5f; b.threshold.value = .92f; b.scatter.value = .68f; b.highQualityFiltering.value = true;
            vig = p.Add<Vignette>(true); vig.intensity.value = .27f; vig.smoothness.value = .55f; vig.color.value = Palette.Ink;
            grade = p.Add<ColorAdjustments>(true); grade.saturation.value = 6; grade.contrast.value = 8; grade.postExposure.value = .08f; grade.colorFilter.value = Color.white; grade.hueShift.value = 0;
            chroma = p.Add<ChromaticAberration>(true); chroma.intensity.value = 0; var fg = p.Add<FilmGrain>(true); fg.type.value = FilmGrainLookup.Thin1; fg.intensity.value = .18f;
        }
        public void AddTrauma(float t) { trauma = Mathf.Min(1, trauma + t); GameInput.Knock(t); }
        public void Kick(float x, float y) { kickV += new Vector2(x, -y); }
        public void Punch(float a) => punch = Mathf.Max(punch, a);
        public void SetZoom(float z, bool now) { zoomTo = z; if (now) zoom = z; }

        Vector2 Clamp(Vector2 p, Room r)
        {
            float hw = HalfW, hh = HalfH;
            p.x = r.w <= hw * 2 ? r.w / 2f : Mathf.Clamp(p.x, hw, r.w - hw); p.y = r.h <= hh * 2 ? -r.h / 2f : Mathf.Clamp(p.y, -r.h + hh, -hh); return p;
        }
        public void Snap(Vector2 px, Room r) { look = 0; vel = Vector2.zero; zoom = zoomTo; pos = Clamp(new Vector2(px.x / U.T, -px.y / U.T + .6f), r); }
        public void Update(float dt, Vector2 px, int facing, Vector2 v, float peek, Room r)
        {
            zoom = Mathf.Lerp(zoom, focus != null ? focusZoom * zoomTo : zoomTo, U.Damp(2.6f, dt));
            look = Mathf.Lerp(look, facing * 1.7f + Mathf.Clamp(v.x / 236, -1.6f, 1.6f) * .9f, U.Damp(2.4f, dt));
            float lead = v.y > 400 ? -Mathf.Min(3.2f, (v.y - 400) / 120) : 0;
            var to = focus != null ? new Vector2(focus.Value.x / U.T, -focus.Value.y / U.T) : new Vector2(px.x / U.T + look, -px.y / U.T + .75f + lead - peek * 3.4f);
            // in a fight the frame leans toward the boss, but never so far that Bead slips out of it
            if (focus == null && foe is Vector2 e) { var b = new Vector2(px.x / U.T, -px.y / U.T); to = new Vector2(Mathf.Clamp(Mathf.Lerp(b.x, e.x / U.T, .42f), b.x - HalfW + 3.5f, b.x + HalfW - 3.5f), Mathf.Clamp(Mathf.Lerp(b.y, -e.y / U.T, .42f), b.y - HalfH + 2.2f, b.y + HalfH - 2.6f)); }
            to = Clamp(to, r); pos.x = Mathf.SmoothDamp(pos.x, to.x, ref vel.x, .21f + slow, 999, dt); pos.y = Mathf.SmoothDamp(pos.y, to.y, ref vel.y, (v.y > 400 ? .11f : .22f) + slow, 999, dt); pos = Clamp(pos, r);
            kickV += (-kick * 520 - kickV * 30) * dt; kick += kickV * dt; trauma = Mathf.Max(0, trauma - dt * 1.7f); punch = Mathf.Lerp(punch, 0, U.Damp(9, dt)); hurt = Mathf.MoveTowards(hurt, 0, dt * 1.6f);
            float s = Shake ? trauma * trauma : 0, t = Time.unscaledTime * 26; var off = new Vector2(Mathf.PerlinNoise(t, 0) - .5f, Mathf.PerlinNoise(0, t) - .5f) * s * 1.5f; roll = (Mathf.PerlinNoise(t, 9) - .5f) * s * 3.4f;
cam.orthographicSize = HalfH * (1 - punch * .05f);
            var c = pos + off + (Shake ? kick : Vector2.zero); cam.transform.localPosition = new Vector3(c.x, c.y, -20); cam.transform.localRotation = Quaternion.Euler(0, 0, roll);
            vig.intensity.value = .27f + hurt * .22f; vig.color.value = Color.Lerp(Palette.Ink, Palette.Red.X(.5f), hurt); chroma.intensity.value = hurt * .15f; grade.saturation.value = 6 - hurt * 40;
        }
        public void Tint(Color c, float exposure) { grade.colorFilter.value = c; grade.postExposure.value = exposure; }
    }
}
