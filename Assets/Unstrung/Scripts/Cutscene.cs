using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// A little stage manager. A scene is a coroutine: `yield return .5f` waits, `yield return Say(..)` lets someone speak,
    /// `yield return null` is one frame. Black bars close in, the vitals step aside, and Bead waits. Escape runs a scene to its end at once.
    public class Cutscene
    {
        readonly Game g; readonly Stack<IEnumerator> co = new Stack<IEnumerator>(); float wait, bars; Action after; bool begun; public bool On => co.Count > 0; public bool Skipping { get; private set; }
        /// A boss's entrance borrows the bars without running a script.
        public bool Framed; public float dt { get; private set; } = 1 / 60f; Bead bead => g.bead; public Cutscene(Game g) { this.g = g; }

        public void Play(IEnumerator script, Action then = null) { if (On) { Skip(); } co.Clear(); co.Push(script); wait = 0; after = then; begun = true; g.cutscene = "scene"; bead.Halt(); GameInput.Eat(); }
        public void Stop() { co.Clear(); after = null; begun = false; Framed = false; bars = 0; bead.auto = 0; bead.asleep = false; g.hud.Caption(null, null); g.hud.Bars(0); if (g.cutscene == "scene") g.cutscene = null; }
        public void Skip() { if (!On) return; Skipping = true; dt = 1 / 20f; for (int i = 0; i < 20000 && On; i++) Advance(); Skipping = false; dt = 1 / 60f; if (On) co.Clear(); End(); }
        void End() { if (!begun) return; begun = false; bead.auto = 0; bead.asleep = false; g.hud.Caption(null, null); g.cam.focus = null; g.cam.slow = 0; if (g.cutscene == "scene") g.cutscene = null; GameInput.Eat(); var a = after; after = null; a?.Invoke(); }
        public void Update(float d)
        {
            bars = Mathf.MoveTowards(bars, On || Framed ? 1 : 0, d * 2.4f); g.hud.Bars(Mathf.SmoothStep(0, 1, bars)); if (!On) return; dt = d; if (GameInput.Take(GameInput.B.Pause)) { Skip(); return; } if (wait > 0) { wait -= d; return; } Advance(); if (!On) End();
        }
        void Advance()
        {
            for (int guard = 0; guard < 60 && co.Count > 0; guard++)
            {
                var top = co.Peek(); if (!top.MoveNext()) { if (co.Count > 0 && co.Peek() == top) co.Pop(); continue; }
                switch (top.Current) { case IEnumerator sub: co.Push(sub); continue; case float f: if (!Skipping) { wait = f; return; } continue; case int n: if (!Skipping) { wait = n; return; } continue; default: return; }
            }
        }

        // ================================================================= words for scripts
        /// Someone speaks, or (with no name) the tale does. Goes on by itself after a while, or at a press.
        public IEnumerator Say(string who, string words, float extra = 0)
        {
            if (Skipping) yield break; g.hud.Caption(who, words); if (!string.IsNullOrEmpty(who)) g.snd.Play("talk", 1, .9f + who.Length % 5 * .09f); GameInput.Take(GameInput.B.Confirm); float len = 1.5f + words.Length * .052f + extra, t = 0;
            while (t < len) { t += dt; if (t > .35f && (GameInput.Take(GameInput.B.Confirm) | GameInput.Take(GameInput.B.Attack))) break; yield return null; } g.hud.Caption(null, null); yield return .28f;
        }
        /// Look over at a place (pixels), taking `time` about it.
        public IEnumerator Look(float x, float y, float zoom = 1, float time = 1.2f)
        {
            var a = g.cam.focus ?? new Vector2(g.cam.pos.x * U.T, -g.cam.pos.y * U.T); float z = g.cam.focus != null ? g.cam.focusZoom : 1; g.cam.slow = .12f; for (float t = 0; t < time; t += dt) { float k = Mathf.SmoothStep(0, 1, t / time); g.cam.focus = Vector2.Lerp(a, new Vector2(x, y), k); g.cam.focusZoom = Mathf.Lerp(z, zoom, k); yield return null; } g.cam.focus = new Vector2(x, y); g.cam.focusZoom = zoom;
        }
        public IEnumerator Home(float time = .8f) { yield return Look(bead.cx, bead.cy - 20, 1, time); g.cam.focus = null; g.cam.slow = 0; }
        /// Bead rolls to a place along the floor by itself.
        public IEnumerator Roll(float x, float pace = .55f)
        {
            if (Skipping) { bead.m.b.x = x - 12; bead.m.vx = 0; yield break; } for (float t = 0; t < 4 && Mathf.Abs(bead.cx - x) > 8; t += dt) { bead.auto = bead.cx < x ? pace : -pace; yield return null; } bead.auto = 0;
        }
        /// Slide anything from where it is to a place, by its centre.
        public IEnumerator Move(Ent e, float x, float y, float time, Func<float, float> ease = null)
        {
            float x0 = e.cx, y0 = e.cy; for (float t = 0; t < time; t += dt) { float k = t / time; k = ease != null ? ease(k) : Mathf.SmoothStep(0, 1, k); e.b.x = Mathf.Lerp(x0, x, k) - e.b.w / 2; e.b.y = Mathf.Lerp(y0, y, k) - e.b.h / 2; yield return null; } e.b.x = x - e.b.w / 2; e.b.y = y - e.b.h / 2;
        }
        /// Do something every frame for a while: `f` gets 0 to 1.
        public IEnumerator During(float time, Action<float> f) { for (float t = 0; t < time; t += dt) { f(t / time); yield return null; } f(1); }
    }

    /// A painted puppet with no mind of its own, for scenes. Place it by its feet, in pixels.
    public class Puppet : Ent
    {
        public readonly Rig rig; public float face = -1, rot, scale; public Action<float> also; float last;
        public Puppet(Game g, string id, float x, float feet, int order, float scale = 1, Color? tint = null) : base(g, x - 10, feet - 20, 20, 20, id) { rig = new Rig(tr, id, order, scale); this.scale = scale; if (tint != null) rig.Tint(tint.Value); last = x; }
        public void Glow(float r) => Lit(r, null, .9f, Vector2.zero);
        public override void Render(float a, float dt) { base.Render(a, dt); rig.walk += Mathf.Abs(cx - last) * .05f; rig.going = Mathf.Abs(cx - last) > .05f ? 1 : 0; last = cx; tr.localScale = new Vector3(-face, 1, 1); tr.localRotation = Quaternion.Euler(0, 0, rot); rig.Pose(dt); also?.Invoke(dt); }
    }
}
