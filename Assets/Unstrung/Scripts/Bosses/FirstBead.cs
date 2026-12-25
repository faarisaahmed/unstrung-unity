using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// The bead the Weaver made before the Strand: too bright and too round to stay on any thread. It made itself a body of pins and light, with six arms
    /// for the six Great Beads it remembers, and waits in a hall where it has heard
    /// nothing but its own voice coming back. It fights the way a bell rings: every strike is a CALL, and its Echo, a pale memory of it that
    /// goes where it went a beat ago, ANSWERS. First only its dash and its bells are answered, then everything; in the dark at the end the
    /// Echo answers from the other side of you. Beating it is Ending C.
    /// Until Bead comes it is what it was: one plain pearl on the floor, Bead's own size. It never roars. It puts its body on out of its own light and pins, stands pins as tall
    /// as posts through the floor, takes the hall away; and when it is nearly beaten it lays all of that down again, and there are two beads in the dark.
    [BossId("firstbead")]
    public class FirstBead : Boss
    {
        const string A = "boss/firstbead."; const float R = 54, D1 = .6f, D3 = .62f, MidY = 2.1875f; static readonly Color Ghost = Palette.Css("#b8c4ff"), Light = Palette.Css("#fff4d2"), Gold = Palette.Css("#ffd873"), Pink = Palette.Css("#ffc8f0"), Haze = Palette.Css("#d8dcff"), Dark = Palette.Css("#070420");

        // ---- how it holds itself: each value eases toward its target
        readonly Doll doll; readonly Doll[] voices = new Doll[4]; float ext = 1, extT = 1, open, openT, flare, flareT, eyes, eyesT, spin, spinV, charge, dark, darkT, coil, dawnK; int strike;                                         // strike: 1 a dash, 2 a roll or a pound
        class Sat { public int i; public float x, y, fx, fy, grow = 1, flash; public bool gone, free; public SpriteRenderer r; } readonly List<Sat> sats = new List<Sat>();

        // ---- the Echo
        struct Beat { public float x, y, ax, spin; public int s, f; public string pose; } readonly List<Beat> hist = new List<Beat>(); float axis; Vector2 ghostAt, ghostWas; bool ghostOn; int ghostHit; Beat ghostIs;
        struct Map { public bool echo, mir; public float a; public float X(float x) => mir ? 2 * a - x : x; public float V(float v) => mir ? -v : v; public Box B(Box r) => mir ? new Box(2 * a - r.x - r.w, r.y, r.w, r.h) : r; }
        class Late { public float t; public Action fn; } readonly List<Late> late = new List<Late>();
        class Peal { public float x, y, r, gap, gw, life = 3.4f; public bool echo; public LineRenderer l, l2; } readonly List<Peal> peals = new List<Peal>(); const float PealV = 250;
        class Gate { public float x, t, max; public bool echo; public SpriteRenderer r; } readonly List<Gate> gates = new List<Gate>();
        class Whip { public Box r; public bool up, echo; public int dir; public float t, ox, oy; public LineRenderer[] l; } readonly List<Whip> whips = new List<Whip>(); const float WhipT = .3f;
        class Voice { public float x, y, tx, ty, flash; public bool real; } List<Voice> chorus; float chorusDmg;
        bool dawned; float live, guideHop; const float ColW = 128;

        readonly SpriteRenderer[] pillars; readonly SpriteRenderer night, warm, warmB, warmG, sunrise, calm; readonly LineRenderer coilL; readonly LineRenderer[] tails = new LineRenderer[3]; readonly List<Vector3> trail = new List<Vector3>(); readonly List<GameObject> own = new List<GameObject>(); readonly Light2D lamp; bool molt; float blink = 2, renderA;

        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float HoverY => Max(arena.y + 100, GY - 240); float FloorCy => GY - h / 2; float ClampX(float X, float m = 60) => Clamp(X, L0 + m, L1 - m); float Delay => phase >= 3 ? D3 : D1; int Side => bead.cx < cx ? 1 : -1;

        public FirstBead(Game g, Marker m) : base(g, m, new BossCfg { id = "firstbead", music = "boss_firstbead", w = 108, h = 140, air = true, noPhysics = true, glints = 0, phases = new[] { .68f, .34f }, introTime = 2, staged = true, meet = 8, stagger = 110, staggerWindow = 3, staggerTime = 1.5f, warn = Palette.Css("#ffecbe") })
        {
            if (dead) return; y = Fl(cx) - h / 2; py = y; home = cx; axis = cx; trigger = new Box(cx - 430, arena.y, 860, arena.h);
            for (int i = 0; i < 6; i++) sats.Add(new Sat { i = i, r = Own("shot/firstbead_bead" + i, Art.Actor + 3) }); doll = new Doll(rig) { ground = -GY / 32 }; doll.Take("sleep", true); for (int i = 0; i < 4; i++) { var n = Kit.Node("voice", g.actors); own.Add(n.gameObject); voices[i] = new Doll(new Rig(n, "boss/firstbead", Art.Actor - 2)) { ground = -GY / 32, node = n, pale = true }; n.gameObject.SetActive(false); }
            night = Own("fx/white", -7, false); night.color = Dark.A(0); sunrise = Own("fx/soft", -6, false); warm = Own("fx/soft", -6, false); warmB = Own("fx/soft", -6, false); warmG = Own("fx/soft", -6, false); foreach (var s in new[] { sunrise, warm, warmB, warmG }) s.color = Color.clear;
            pillars = new SpriteRenderer[Mathf.CeilToInt(arena.w / ColW) * 2 + 2]; for (int i = 0; i < pillars.Length; i++) { pillars[i] = Own(A + "pillar", Art.Actor + 7, false); pillars[i].enabled = false; } calm = Own(A + "pillar", Art.Actor - 3, false); calm.enabled = false;
            coilL = Line("yarn", .3f, Art.Actor + 5); coilL.positionCount = 44; coilL.enabled = false; for (int i = 0; i < 3; i++) { tails[i] = Line("yarn", .34f, Art.Actor - 1); tails[i].enabled = false; }
            me = new Pip(this, Art.Actor + 8, "pip"); shade = new Pip(this, Art.Actor - 2, "pipecho"); guide = new Pip(this, Art.Actor + 9, "wisp"); for (int i = 0; i < 6; i++) { strings[i] = Line("yarn", .13f, Art.Actor + 7); strings[i].enabled = false; } lamp = Art.Lamp(tr, Light, .5f, 7, Vector2.up * MidY); UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
        }
        SpriteRenderer Own(string art, int order, bool lit = true) { var s = Art.Put(g.actors, art, order, U.W(cx, cy), 1, 0, lit); own.Add(s.gameObject); return s; }
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        LineRenderer Line(string n, float W, int order)
        {
            var t = Art.Tex(A + n); t.wrapModeU = TextureWrapMode.Repeat; if (!mats.TryGetValue(n, out var m) || !m || m.mainTexture != t) mats[n] = m = new Material(Art.Unlit) { mainTexture = t };
            var l = Art.Thread(g.actors, W, order); l.sharedMaterial = m; l.widthMultiplier = W; l.textureScale = new Vector2(t.height / (float)t.width / W, 1); own.Add(l.gameObject); return l;
        }
        void Kill(Component c) { if (!c) return; own.Remove(c.gameObject); Kit.Kill(c.gameObject); }
        public override void Gone() { foreach (var o in own) if (o) Kit.Kill(o); own.Clear(); peals.Clear(); gates.Clear(); whips.Clear(); foreach (var q in posts) room.dyn.Remove(q.solid); posts.Clear(); }

        // ================================================================= every frame
        public override void Step(float dt)
        {
            if (small > 0 && mode == "dying" && dieT > 2.05f) rig = null; base.Step(dt); if (dead) return; Pearls(dt); float k = 1 - Mathf.Exp(-dt * 12); ext += (extT - ext) * k; open += (openT - open) * k; flare += (flareT - flare) * k; eyes += (eyesT - eyes) * Min(1, dt * 6); dark += (darkT - dark) * Min(1, dt * 1.5f); spin += spinV * dt; if (spinV == 0) spin = 0;
            if (stunned && doll.pose != "open") Take("open"); doll.Step(dt, mode == "dormant" ? 3 : strike != 0 ? 24 : 12); foreach (var v in voices) if (v.on) v.Step(dt, 16);
            foreach (var s in sats) { s.flash -= dt; if (s.gone) continue; s.grow = Min(1, s.grow + dt * 1.6f); if (s.free) { s.x += (s.fx - s.x) * Min(1, dt * 9); s.y += (s.fy - s.y) * Min(1, dt * 9); } else { var q = doll.Palm(s.i); s.x = q.x; s.y = q.y; } }
            for (int i = whips.Count - 1; i >= 0; i--) if ((whips[i].t += dt) > WhipT) { foreach (var l in whips[i].l) Kill(l); whips.RemoveAt(i); } if (live > 0) live -= dt; if (mode == "dying" && small > 0) { dawnK = Min(1, dawnK + dt * .6f); float X = Ground(bead.cx + (cx < bead.cx ? -31 : 31)), nx = Lerp(cx, X, U.Damp(3.2f, dt)); SetAt(nx, Fl(nx)); me.lid = dieT < 1.35f ? 1 : Mathf.Clamp01(1 - (dieT - 1.35f) / .35f); } else if (mode == "dying") { dawnK = Min(1, dawnK + dt * .6f); float k2 = U.Damp(1.8f, dt); x += (Clamp(bead.cx + (cx < bead.cx ? -118 : 118), L0 + w / 2, L1 - w / 2) - cx) * k2; y += (GY - 122 - cy) * k2; }
        }
        protected override void Think(float dt)
        {
            hist.Add(new Beat { x = cx, y = cy, s = strike, ax = axis, spin = spin, f = facing, pose = small > 0 ? "pip" : doll.pose }); if (hist.Count > 90) hist.RemoveAt(0); for (int i = 0; i < late.Count; i++) { var q = late[i]; if ((q.t -= dt) > 0) continue; late.RemoveAt(i--); q.fn(); }
            for (int i = peals.Count - 1; i >= 0; i--) { var q = peals[i]; q.r += PealV * dt; if ((q.life -= dt) <= 0) { Kill(q.l); Kill(q.l2); peals.RemoveAt(i); } } for (int i = gates.Count - 1; i >= 0; i--) if ((gates[i].t -= dt) <= 0) { Kill(gates[i].r); gates.RemoveAt(i); }
            if (chorus != null) foreach (var v in chorus) { v.x += (v.tx - v.x) * Min(1, dt * 7); v.y += (v.ty - v.y) * Min(1, dt * 7); v.flash -= dt; } if (strike != 0) { trail.Insert(0, new Vector3(cx, cy, 0)); if (trail.Count > 17) trail.RemoveAt(17); } else if (trail.Count > 0) { trail.RemoveAt(trail.Count - 1); if (trail.Count > 0) trail.RemoveAt(trail.Count - 1); }
            if (strike != 0 && small > 0) hits.Add(new Box(cx - 15, cy - 15, 30, 30)); else if (strike == 1) hits.Add(new Box(cx - 58, cy - 26, 116, 60)); ghostWas = ghostAt; bool had = ghostOn; if (ghostOn = Memory(out var e)) { ghostIs = e; ghostAt = new Vector2(e.x, e.y); ghostHit = e.s != 0 && phase >= e.s ? e.s : 0; if (!had) ghostWas = ghostAt; if (ghostHit > 0) hits.Add(e.pose == "pip" ? new Box(e.x - 14, e.y - 14, 28, 28) : e.pose == "dive" ? new Box(e.x - 62, e.y - 32, 124, 64) : Round(e.x, e.y)); } else ghostHit = 0;
            Tend(dt);
            // a peal strikes wherever it crosses Bead, except in its gap
            foreach (var q in peals) { float dx = bead.cx - q.x, dy = bead.cy - q.y, d = Hypot(dx, dy); if (Abs(d - q.r) > 18) continue; float a = Atan2(dy, dx); if (Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, q.gap * Mathf.Rad2Deg)) * Mathf.Deg2Rad < q.gw / 2) continue; hits.Add(new Box(bead.cx - 2, bead.cy - 2, 4, 4)); }
            if (small == 0 && Rnd() < .3f) fx.Spark(cx + Rand(-50, 50), cy + Rand(-50, 50), 1, phase >= 3 ? Color.white : Gold, 60, -1.57f, .8f, .08f, .8f);
        }
        static Box Round(float X, float Y) => new Box(X - R * .8f, Y - R * .8f, R * 1.6f, R * 1.6f); 
        /// Mask, breast and hips, and the silk below them; in a roll, the wheel. Arms, halo and rays are only light and pins.
        protected override IEnumerable<Box> Shape() { if (small > 0) { yield return new Box(cx - 26, cy - 32, 52, 52); yield break; } if (doll == null || rig == null) { yield return Round(cx, cy); yield break; } if (doll.pose == "wheel") { yield return Round(cx, cy); yield break; } yield return Lump("mask", 0, .42f, 36, 44); foreach (var q in Limb("torso_g", 0, .5f, 0, -1.05f, 17)) yield return q; foreach (var q in Limb("skirt_g", 0, -.3f, 0, -1.9f, 19)) if (q.y + 8 < GY) yield return q; }
        protected override bool Solid => strike != 0 && !stunned;
        /// Where it was a beat ago, or that place seen in a mirror stood on Bead.
        bool Memory(out Beat e) { e = default; if (hist.Count < 2) return false; e = hist[(int)Max(0, hist.Count - 1 - Mathf.Round(Delay / speedMul * 60))]; if (phase >= 3) { e.x = 2 * e.ax - e.x; e.f = -e.f; } e.x = Clamp(e.x, L0 + R, L1 - R); return true; }
        /// Do it now; from `from` on the Echo does it again a beat later, in the same place or, in the dark, from the other side. `mark` chalks the answer.
        void Answer(Action<Map> fn, int from = 2, Action<Map, float> mark = null) { fn?.Invoke(default); if (phase < from) return; var M = new Map { echo = true, mir = phase >= 3, a = axis }; mark?.Invoke(M, Delay); if (fn != null) late.Add(new Late { t = Delay / speedMul, fn = () => fn(M) }); }

        // ================================================================= waking, changing, going out
        void Take(string p) => doll.Take(p);
        protected override void Idle(float dt) { extT = .3f; eyesT = 0; bodyA = ringK = 0; me.face = 0; SetAt(home, Fl(home)); if (Rnd() < .06f) fx.Spark(cx + Rand(-16, 16), cy - 10, 1, Light, 26, -1.57f, .5f, .06f, 1.4f); }
        protected override void OnStart()
        {
            doll.Take("sleep", true); bodyA = ringK = 0; from0 = cx; if (Met) { foreach (var a in g.GetComponentsInChildren<AudioSource>()) if (a.clip && a.clip.name == "roar_firstbead") a.Stop(); me.face = me.lid = 1; return; }   // it does not roar, not even the second time
            me.face = me.lid = 0; near = bead.cx + (cx > bead.cx ? 58 : -58); near = Clamp(near, L0 + 30, L1 - 30); Mood("#7a74cc", .5f, .8f);
        }
        float home, from0, near; int pinned;
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float a) => t > a && t - dt <= a; float K(float a, float len) => Ease(Mathf.Clamp01((t - a) / len)); void Ring(float a, float len) { ringK = Mathf.Clamp01((t - a) / len); int n = (int)(ringK * 16); if (n > pinned) { pinned = n; Sfx("tick", .9f, .9f + n * .035f); } }
            if (Met)
            {
                if (t < .35f) SetAt(from0, Fl(from0) - Sin(t / .35f * PI) * 34); else SetAt(from0, Lerp(Fl(from0), HoverY, K(.35f, .75f))); Ring(.6f, .7f); bodyA = Mathf.Clamp01((t - 1.05f) / .35f); if (At(.02f)) Sfx("jump", .7f, 1.2f); if (At(1.05f)) Open(); if (At(1.75f)) { Take("rest"); flareT = 0; extT = 1; } return;
            }
            float X = Lerp(from0, near, K(1, 1.7f)); int s = near > bead.cx ? 1 : -1; me.side = facing = -s;
            if (t < 4.9f)
            {   // it comes to have a look at Bead. They are the same size
                float hop = t > 3.45f && t < 3.87f ? Sin((t - 3.45f) / .42f * PI) * 44 : 0; SetAt(X, Fl(X) - hop); foreach (float q in new[] { 1.35f, 1.7f, 2.05f, 2.4f }) if (At(q)) Sfx("tick", .8f, .6f); if (At(2.95f)) Sfx("tick", 1, 1.2f); me.face = t > 2.9f ? 1 : 0; me.lid = Mathf.Clamp01((t - 2.95f) / .14f); if (At(3.45f)) Sfx("jump", .8f, 1.25f); if (At(3.87f)) { me.Squeeze(); Sfx("land", .6f, 1.3f); }
                if (At(4.15f) && bead.m.grounded) { bead.m.vy = -300; bead.Impulse(.76f, 1.28f); Sfx("jump"); } if (At(4)) fx.Text((X + bead.cx) / 2, GY - 78, "I was here before the thread.", Light, 12); g.cam.focus = new Vector2((X + bead.cx) / 2, GY - 96); g.cam.focusZoom = .52f; return;
            }
            float up = K(4.9f, 1.3f), hx = Clamp(near + s * 150, L0 + 120, L1 - 120); SetAt(Lerp(near, hx, up), Lerp(Fl(near), HoverY, up)); if (At(4.9f)) Sfx("bell", .5f, 1.5f); if (Rnd() < .5f && t < 6.2f) fx.Spark(cx + Rand(-10, 10), cy + 12, 1, Light, 50, 1.57f, .5f, .08f, 1); Ring(5.45f, 1.15f); bodyA = Mathf.Clamp01((t - 6.4f) / .5f);
            if (At(6.4f)) { Open(); g.hud.BossTitle(name_, info.S("epithet")); g.snd.Music(cfg.music); Mood("#d9d4ff", .95f, 1.2f); } if (At(7.05f)) { Take("bow"); flareT = 0; extT = .7f; eyesT = .4f; Sfx("rustle", .7f, .8f); } if (At(7.75f)) { Take("rest"); extT = eyesT = 1; }
            g.cam.focus = new Vector2(Lerp((near + bead.cx) / 2, (cx * 2 + bead.cx) / 3, up), Lerp(GY - 96, GY - 215, up)); g.cam.focusZoom = Lerp(.52f, .95f, up); if (t > 7.85f) g.cam.focus = null;
        }
        void Open() { Take("sun"); eyesT = 1; extT = 1.2f; flareT = 1; me.face = 0; fx.Ring(cx, cy, 30, 420, 1.1f, Light); fx.Bits(cx, cy, 16, Gold, 260, 0, TAU, .16f, .9f); Sfx("bell", .9f, .75f); }

        // ================================================================= the pearl it was, the pins, the holes
        static float Ease(float k) => k * k * (3 - 2 * k);
        void SetAt(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        /// A plain bead with plain eyes and, at the very end, the crown it would not put down; or the bare ring its echo is; or the flame that shows the way. No two of them can be mistaken for each other.
        class Pip
        {
            readonly Transform node, faceT, crownT; readonly SpriteRenderer ball, glow; readonly SpriteRenderer[] eye = new SpriteRenderer[2], lids = new SpriteRenderer[2], pins = new SpriteRenderer[12]; readonly bool bead, flame; float px, sq = 1, vq, blink = 2, age; public float x, y, a, face = 1, lid = 1, side = -1, roll, hurt, big = 1, crown;
            public Pip(FirstBead b, int o, string art)
            {
                bead = art == "pip"; flame = art == "wisp"; node = Kit.Node("pip", b.g.actors); b.own.Add(node.gameObject); glow = Art.Put(node, "fx/soft", o - 2, Vector2.zero, 1.7f, 0, false); ball = Art.Put(node, A + art, o, Vector2.zero, 1, 0, false); faceT = Kit.Node("face", node); crownT = Kit.Node("crown", node); for (int i = 0; i < 2; i++) { eye[i] = Art.Put(faceT, "bead/eye", o + 1, Vector2.zero, 1, 0, false); lids[i] = Art.Put(faceT, "bead/lid", o + 1, Vector2.zero, 1, 0, false); }
                if (bead) for (int i = 0; i < 12; i++) pins[i] = Art.Put(crownT, A + (i % 2 == 0 ? "pin_g" : "pinb_g"), o - 1, Vector2.zero, 1, 0, false); node.gameObject.SetActive(false);
            }
            public void Squeeze(float k = 5) => vq -= k;
            public void Draw(float dt)
            {
                bool on = a > .02f; if (node.gameObject.activeSelf != on) { node.gameObject.SetActive(on); px = x; } if (!on) return; age += dt; float dx = x - px; px = x; if (Mathf.Abs(dx) < 90) roll -= dx / 13.8f * 57.3f; vq += ((1 - sq) * 320 - vq * 15) * Mathf.Min(dt, .03f); sq += vq * Mathf.Min(dt, .03f); sq = Mathf.Clamp(sq, .6f, 1.4f); hurt -= dt; if ((blink -= dt) < -.11f) blink = U.Rand(1.8f, 4.5f);
                node.position = U.W(x, y - 14 * (big - 1)); node.localScale = new Vector3((2 - sq) * big, sq * big, 1); ball.color = (hurt > 0 ? new Color(1, .62f, .5f) : Color.white).A(a);
                if (flame) { ball.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(-dx * 9, -26, 26) + Mathf.Sin(age * 7) * 5); ball.transform.localScale = new Vector3(1 + .07f * Mathf.Sin(age * 13), 1 + .1f * Mathf.Sin(age * 17), 1); } else ball.transform.localRotation = Quaternion.Euler(0, 0, roll);
                glow.transform.localScale = Vector3.one * (1.7f + 2.6f * crown); glow.color = (flame ? new Color(1, .8f, .4f) : bead ? new Color(1, .93f, .74f) : new Color(.56f, .64f, 1)).A((.34f + .22f * crown) * a); bool shut = lid < .2f || blink < 0; for (int i = 0; i < 2; i++) { var at = new Vector3(side * .085f + (i * 2 - 1) * .1f, 0, 0); eye[i].transform.localPosition = lids[i].transform.localPosition = at; eye[i].transform.localScale = new Vector3(1, Mathf.Clamp01(lid), 1); eye[i].enabled = bead && !shut && face > .1f; lids[i].enabled = bead && shut && face > .1f; eye[i].color = lids[i].color = Color.white.A(a * face); }
                if (bead) for (int i = 0; i < 12; i++) { float k = Mathf.Clamp01(crown * 13 - i), q = i * 30 + age * 40; pins[i].enabled = k > 0; if (k <= 0) continue; var d = new Vector2(Mathf.Cos((q + 90) * Mathf.Deg2Rad), Mathf.Sin((q + 90) * Mathf.Deg2Rad)); pins[i].transform.localPosition = d * (.56f + (1 - k) * (1 - k) * 5); pins[i].transform.localRotation = Quaternion.Euler(0, 0, q); pins[i].transform.localScale = Vector3.one * .5f; pins[i].color = Color.white.A(k * a); }
            }
        }
        readonly Pip me, shade, guide; float bodyA, ringK; bool falls; int small;   // small: 1 laying its body down, 2 only a bead
        class Post { public DynSolid solid; public SpriteRenderer r; public float x, top, k, wait; } readonly List<Post> posts = new List<Post>(); readonly List<(float x, float w)> pits = new List<(float x, float w)>(); float calmA, calmX;
        /// The height of a bead rolling at X: it hops the holes.
        float Fl(float X) { float Y = GY - 14; foreach (var q in pits) { float d = Abs(X - q.x), hw = q.w / 2 + 28; if (d < hw) Y -= 64 * (1 - d * d / (hw * hw)); } return Y; }
        /// The nearest place that is not over a hole.
        float Ground(float X) { X = ClampX(X, 34); foreach (var q in pits) if (Abs(X - q.x) < q.w / 2 + 20) X = q.x + (X < q.x ? -1 : 1) * (q.w / 2 + 24); return X; }
        /// In the dark the floor still shows where it ends: a line of light along each piece of it.
        readonly List<LineRenderer> edge = new List<LineRenderer>();
        void Edge() { float a = L0; for (int i = 0; i <= pits.Count; i++) { float b = i < pits.Count ? pits[i].x - pits[i].w / 2 : L1; var l = Line("yarn", .15f, 4); l.positionCount = 2; l.SetPosition(0, U.W(a, GY + 1)); l.SetPosition(1, U.W(b, GY + 1)); l.startColor = l.endColor = Light.A(.6f); edge.Add(l); if (i < pits.Count) a = pits[i].x + pits[i].w / 2; } }
        void Pearls(float dt)
        {
            foreach (var q in posts) { if ((q.wait -= dt) > 0) continue; if (q.k == 0) { Sfx("tangleHit", .8f, .6f); fx.Dust(q.x, GY, 12, look.dust, 200); Shake(4, .25f); } q.k = Min(1, q.k + dt * 1.7f); q.solid.active = q.k >= 1 && mode != "dying"; if (q.k < 1 && Rnd() < .4f) fx.Dust(q.x, GY, 2, look.dust, 150); }
        }
        /// Its pins, as tall as posts. They come up through the floor, and the ledges of the hall are gone.
        void Plant()
        {
            if (posts.Count > 0) return; for (int ty = Tile(arena.y); ty < FloorTy; ty++) for (int tx = Tile(L0); tx <= Tile(L1 - 1); tx++) if (room.In(tx, ty) && room.g[tx, ty] == '=') { int n = 0; while (room.In(tx + n, ty) && room.g[tx + n, ty] == '=') { fx.Bits((tx + n) * 32 + 16, ty * 32 + 8, 4, Gold, 200, 0, TAU, .2f, 1); n++; } Carve(tx, ty, n, 1, ' '); }
            for (int i = 0; i < 5; i++) { float X = Mathf.Round((L0 + arena.w * (.1f + .2f * i)) / 32) * 32, top = GY - (i % 2 == 0 ? 132 : 226); var q = new Post { x = X, top = top, wait = .12f + Abs(i - 2) * .16f, solid = new DynSolid { oneway = true, active = false, box = new Box(X - 36, top, 72, 12) }, r = Own(A + "post", -5) }; q.r.enabled = false; room.dyn.Add(q.solid); posts.Add(q); }
        }

        protected override void OnInterrupt()
        {
            late.Clear(); foreach (var q in garden) { Kill(q.r); Kill(q.lit); } garden.Clear(); caught = pull = 0; if (g.cam.focus != null && mode == "fight" && small == 0) g.cam.focus = null; strike = 0; charge = spinV = coil = 0; chorus = null; flareT = openT = 0; calmA = 0; guide.a = 0; extT = 1; eyesT = 1; if (mode == "fight" && small == 0) { bodyA = ringK = 1; falls = false; } Take("rest"); foreach (var s in sats) { s.free = false; if (s.gone) { s.gone = false; s.grow = 0; } } darkT = phase >= 3 ? .97f : 0; noStagger = small > 0; molt = false; if (mode == "fight") hittable = true;
        }
        protected override void OnRecover() { openT = 0; Take("rest"); }
        protected override void OnPhase(int n) { Interrupt(Shift(n)); Chain("dawn"); }
        void Silence() { foreach (var q in peals) { Kill(q.l); Kill(q.l2); } peals.Clear(); foreach (var q in gates) Kill(q.r); gates.Clear(); foreach (var q in garden) { Kill(q.r); Kill(q.lit); } garden.Clear(); foreach (var e in g.ents) if (e is Shot s && !s.friendly) s.dead = true; }
        IEnumerator Shift(int n)
        {
            noStagger = molt = true; hittable = false; Silence(); Take("bell"); extT = 1.1f; flareT = 1; yield return Glide(L0 + arena.w / 2, HoverY, .7f); FacePlayer(); Take("sun"); extT = 1.5f; Sfx("bell", 1.1f, n == 2 ? .7f : .5f); fx.Ring(cx, cy, 40, 560, 1.2f, Light); speedMul *= 1.05f; molt = false;
            fx.Text(cx, cy - 165, n == 2 ? "Good. Now everything twice." : "Now without the hall.", Light, 15); fx.Bits(cx, cy, 30, n == 2 ? Haze : Light, 380, 0, TAU, .24f, 1);
            if (n == 2) { Mood("#b4b8f4", .8f, 1.2f); Wide(1.1f); Plant(); yield return 1.6f; }
            else
            {
                Plant(); darkT = .97f; Mood("#c9c4ff", .86f, 1.2f); Wide(1.14f); foreach (int i in new[] { 1, 3 }) Warn(posts[i].x - 80, GY - 14, 160, 30, 1); yield return 1; foreach (int i in new[] { 1, 3 }) { int tx = Tile(posts[i].x) - 2; Carve(tx - 1, FloorTy, 6, 1, ' '); Carve(tx - 1, FloorTy + 1, 6, 1, '^'); pits.Add(((tx + 2) * 32, 192)); } Edge(); Sfx("rockBreak", .8f, .8f); Shake(5, .3f); yield return .5f;
            }
            flareT = 0; extT = 1; Take("rest"); hist.Clear(); hittable = true; noStagger = false; yield return .3f;
        }
        protected override void OnDeath() { OnInterrupt(); Silence(); darkT = 0; hittable = false; hist.Clear(); ghostOn = false; pits.Clear(); foreach (var l in edge) Kill(l); edge.Clear(); if (small > 0) { small = 2; bodyA = ringK = 0; me.face = me.lid = 1; } else { eyesT = 0; extT = 1.6f; flareT = 1; Take("gift"); FacePlayer(); } fx.Text(cx, cy - (small > 0 ? 50 : 165), "Good. It is your turn now.", Light, 16); Sfx("bell", 1.2f, .7f); }
        protected override void OnFinish() { fx.Ring(cx, cy, 30, 700, 1.6f, Light); own.Remove(sunrise.gameObject); g.Add(new Morning(g, sunrise, echo)); g.Ending("C"); }
        /// The light it leaves behind: the first morning the deep world has had. It stays until the tale is told, or fades from a dream.
        class Morning : Ent { readonly SpriteRenderer s; readonly bool brief; public Morning(Game g, SpriteRenderer s, bool brief) : base(g, 0, 0, 1, 1, "morning") { this.s = s; this.brief = brief; } public override void Step(float dt) { if (brief && s) { s.color = s.color.A(s.color.a - dt * .5f); if (s.color.a <= 0) dead = true; } } public override void Gone() { if (s) Kit.Kill(s.gameObject); } }
        protected override void OnHurt(float dmg, string src) { me.hurt = .09f; me.Squeeze(4); if (small > 0) return; if (phase >= 3 && hp > 0 && hp / maxHp <= .13f && mode == "fight") { Interrupt(Last()); return; } if (chorus != null && mode == "fight" && !stunned && (chorusDmg += dmg) >= 40) Interrupt(Found()); }
        /// The true voice was picked out: the echoes shatter and it reels.
        IEnumerator Found() { fx.Text(cx, cy - 165, "There you are.", Light, 13); Sfx("crystalBreak"); for (int i = 1; i < 4; i++) fx.Bits(shown[i].x, shown[i].y, 16, Haze, 260); yield return Staggered(); } readonly Vector2[] shown = new Vector2[4];

        // ================================================================= choosing
        protected override IEnumerable<Attack> Attacks()
        {
            if (small > 0) { yield return new Attack("rush", () => On(Rush()), 2.4f); yield return new Attack("hops", () => On(Hops()), 2.4f); yield return new Attack("ring", () => On(Whirl()), 2); yield return new Attack("needles", () => On(Needles()), 1.7f); yield break; }
            float d = DistX(); yield return new Attack("lash", () => On(Lash()), d < 300 ? 3.2f : .8f); yield return new Attack("dash", () => On(Dash()), 2); yield return new Attack("volley", () => On(Volley()), d > 260 ? 2.4f : 1.2f); yield return new Attack("peal", () => On(Toll()), 1.8f); yield return new Attack("pound", () => On(Pound()), 2);
            yield return new Attack("snare", () => On(Snare()), 1.9f); yield return new Attack("garden", () => On(Garden()), 1.9f); yield return new Attack("comet", () => On(Comet()), 2.2f, () => phase >= 2); yield return new Attack("chorus", () => On(Chorus()), 1.6f, () => phase >= 2); yield return new Attack("dawn", () => On(Dawn()), 1.1f, () => phase >= 2);
        }
        IEnumerator On(IEnumerator move) { axis = bead.cx; eyesT = 1; yield return move; }
        IEnumerator Glide(float X, float Y, float t = .5f, string ease = "inout", float low = 70) => GlideTo(Clamp(X, L0 + w / 2 + 8, L1 - w / 2 - 8) - w / 2, Clamp(Y, arena.y + h / 2, GY - low) - h / 2, t, ease);
        /// Waiting in the air: a slow rise and fall.
        IEnumerator Hover(float t) { for (float u = 0; u < t; u += F) { y = Clamp(y + Cos(anim * 4.4f) * 1.1f, arena.y, GY - h * .72f); yield return null; } }
        IEnumerator Rest(float t) { openT = 1; extT = .5f; Take("open"); yield return t * .7f; openT = 0; extT = 1; Take("rest"); yield return .15f; }

        // ---- 1. Bonk Lash: Bead's own whip, spun from light instead of thread. Low along the floor, then high over the top
        IEnumerator Lash()
        {
            Take("wind"); yield return Glide(bead.cx + Side * 175, GY - 106, .45f, "out"); FacePlayer(); int f = facing; extT = 1.15f; tele = .45f; coil = 1; Sfx("rustle"); var r1 = new Box(f > 0 ? cx + 20 : cx - 290, GY - 62, 270, 62); Warn(r1.x, r1.y, r1.w, r1.h, .45f); yield return Hover(.45f);
            Take("low"); coil = 0; Answer(M => { var q = M.B(r1); Zone(q.x, q.y, q.w, q.h, .14f); Crack(q, false, M, (int)M.V(f)); fx.Spark(q.cx, GY - 6, 8, M.echo ? Ghost : Gold, 260, -1.57f, 1.4f); }, 2, (M, d) => { var q = M.B(r1); Warn(q.x, q.y, q.w, q.h, d, Ghost); }); yield return .2f;
            FacePlayer(); int f2 = facing; var r2 = new Box(f2 > 0 ? cx : cx - 190, GY - 330, 190, 268); float w2 = phase >= 2 ? .8f : .42f; Take("crouch"); flareT = 1; tele = w2; coil = 1; Warn(r2.x, r2.y, r2.w, r2.h, w2); yield return Hover(w2);
            Take("high"); flareT = 0; coil = 0; Zone(r2.x, r2.y, r2.w, r2.h, .14f); Crack(r2, true, default, f2); Shake(4, .15f); if (phase >= 2 && bead.cy < GY - 90) { yield return .2f; Chain("pound"); yield break; }
            yield return .2f; yield return Rest(.75f);
        }
        void Crack(Box r, bool up, Map M, int dir) { var q = new Whip { r = r, up = up, echo = M.echo, dir = dir, ox = small > 0 ? M.X(cx) : M.X(doll.Hand(up ? 0 : 1).x), oy = small > 0 ? cy : doll.Hand(up ? 0 : 1).y, l = new LineRenderer[3] }; for (int i = 0; i < 3; i++) { q.l[i] = Line("yarn", .42f - i * .08f, Art.Actor + 6 - i); q.l[i].positionCount = 22; } whips.Add(q); Sfx("whip", M.echo ? .7f : 1, M.echo ? 1.15f : 1); }

        // ---- 2. Pebble Dash: down a lane, and the Echo goes down it again
        IEnumerator Dash()
        {
            for (int i = 0, n = phase >= 2 ? 2 : 1; i < n; i++)
            {
                int side = Side; axis = bead.cx; float ly = bead.m.grounded ? GY - 48 : Clamp(bead.cy, arena.y + 90, GY - 48), x1 = ClampX(bead.cx - side * 400, w); Take("rest"); yield return Glide(ClampX(bead.cx + side * 400, w), ly - 42, i > 0 ? .4f : .55f, "out", 48); Take("aim");
                int dir = x1 < cx ? -1 : 1; facing = dir; var lane = new Box(Min(cx, x1) - 46, ly - 46, Abs(x1 - cx) + 92, 92); Warn(lane.x, lane.y, lane.w, lane.h, .55f); extT = .7f; tele = .55f; Sfx("charge"); yield return .4f; Take("dive"); yield return Glide(cx, ly, .15f, "in", 48);
                float reach = Abs(axis - cx) / 1350 + .06f; Answer(null, 1, (M, d) => { var q = M.B(lane); Warn(q.x, q.y, q.w, q.h, d + reach, Ghost); }); Sfx("dash"); strike = 1;
                for (int k = 0; k < 240; k++) { x += dir * 1350 * F; if ((cx - x1) * dir >= 0 || x < L0 + 8 || x + w > L1 - 8) break; yield return null; }
                x = Clamp(x, L0 + 8, L1 - w - 8); strike = 0; extT = 1; Take("rest"); Sfx("land"); fx.Spark(cx + dir * R, cy, 10, Light, 280); yield return .25f;
            }
            yield return Glide(cx, GY - 90, .3f, "out"); yield return Rest(.7f);
        }

        // ---- 3. Struck Beads: the six it remembers, three and three. Bonk one back and it rings home
        IEnumerator Volley()
        {
            FacePlayer(); yield return Glide(bead.cx + Side * 300, GY - 230, .5f, "out"); FacePlayer(); Take("offer"); flareT = 1; tele = .5f; Sfx("charge"); float a0 = Atan2(bead.cy - cy, bead.cx - cx); var ready = sats.FindAll(s => !s.gone); ready.Sort((p, q) => Fan[p.i].CompareTo(Fan[q.i]));
            for (int i = 0; i < ready.Count; i++) { var s = ready[i]; float a = a0 + facing * (i - (ready.Count - 1) / 2f) * .42f; s.free = true; s.fx = cx + Cos(a) * 80; s.fy = cy - 4 + Sin(a) * 80; s.flash = .5f; } yield return Hover(.5f); flareT = 0;
            for (int i = 0; i < ready.Count; i++)
            {
                var s = ready[i]; s.flash = .4f; var q = WarnLine(s.x, s.y, bead.cx, bead.cy, 22, .36f); Vector2 aim = Vector2.right; for (float t = 0; t < .36f; t += F) { if (t < .22f) aim = new Vector2(bead.cx - s.x, bead.cy - s.y).normalized; q.a = new Vector2(s.x, s.y); q.b = q.a + aim * 520; y += Cos(anim * 4.4f) * 1.1f; yield return null; }
                float ox = s.x, oy = s.y; var v = aim * 640; int n = s.i; Answer(M => { var o = (Struck)g.Add(new Struck(g, M.X(ox), oy, M.V(v.x), v.y, n, this)); if (M.echo) foreach (var r in o.tr.GetComponentsInChildren<SpriteRenderer>()) r.color = Ghost.A(r.color.a); Sfx("shard", .8f, M.echo ? 1.15f : 1); }, 2, (M, d) => WarnLine(M.X(ox), oy, M.X(ox + v.x * 1.1f), oy + v.y * 1.1f, 18, d, Ghost));
                s.gone = true; s.free = false; fx.Spark(ox, oy, 6, Light, 200); if (i == 2) yield return .4f;
            }
            yield return .2f; foreach (var s in sats) { s.gone = s.free = false; s.grow = 0; } yield return Rest(.9f);
        }
        /// Which hand holds which place in the fan, from the top down, so that no arms cross.
        static readonly int[] Fan = { 1, 3, 5, 0, 2, 4 };
        class Struck : Shot
        {
            readonly FirstBead from; bool back; public Struck(Game g, float x, float y, float vx, float vy, int n, FirstBead from) : base(g, x, y, vx, vy, new Opt { art = "shot/firstbead_bead" + n, r = 10, life = 3, parry = true, tint = Light }) { this.from = from; }
            public override bool OnBonk(float dmg, int dir) { bool r = base.OnBonk(dmg, dir); if (r && friendly && !back) { back = true; damage = 28; life = 2.2f; o.ignoreWalls = true; g.snd.Play("bell"); } return r; }
            public override void Step(float dt) { if (back && !from.dead) { float a = Atan2(from.cy - cy, from.cx - cx), k = Min(1, dt * 7); vx += (Cos(a) * 980 - vx) * k; vy += (Sin(a) * 980 - vy) * k; } base.Step(dt); }
        }

        // ---- 4. Peal: it tolls. Each ring of pearls has one gap, and the gap comes down on the lit spot
        IEnumerator Toll()
        {
            yield return Glide(bead.cx + Rand(-140, 140), GY - 290, .6f); FacePlayer(); int tolls = phase == 2 ? 4 : 3; float gap = phase >= 2 ? 1.2f : 1.35f, gx = bead.cx;
            for (int k = 0; k < tolls; k++)
            {
                if (phase >= 3) axis = gx = bead.cx; else gx = ClampX(k == 0 ? bead.cx + Rand(-50, 50) : gx + Pick(-1, 1) * Rand(120, 170), 80); float ox = cx, oy = cy, gy = GY - 16, at = gx; Take("bell"); flareT = 1; tele = .45f; Sfx("charge");
                float arrive = .45f / speedMul + Max(0, Hypot(gx - ox, gy - oy) - R) / PealV; Open(at, arrive + .1f, false); Answer(null, 1, (M, d) => Open(M.X(at), arrive + d / speedMul + .1f, true)); yield return .45f; flareT = 0; Take("sun");
                Answer(M => Ring(M.X(ox), oy, M.X(at), gy, M.echo), 1); Shake(2, .2f); Squash(1.12f, .9f); if (k < tolls - 1) yield return Glide(bead.cx + (cx < bead.cx ? 1 : -1) * Rand(110, 210), GY - Rand(262, 312), gap - .45f); else yield return gap - .45f;
            }
            yield return .4f; Take("rest"); yield return Glide(cx, GY - 170, .4f); yield return Rest(.8f);
        }
        void Open(float X, float t, bool echo) { var c = echo ? Ghost : Gold; var q = new Gate { x = X, t = t, max = t, echo = echo, r = Own(A + "gate", Art.Actor - 1, false) }; q.r.color = c.A(0); gates.Add(q); }
        void Ring(float ox, float oy, float gx, float gy, bool echo)
        {
            float d = Hypot(gx - ox, gy - oy); var q = new Peal { x = ox, y = oy, r = R, gap = Atan2(gy - oy, gx - ox), gw = Clamp(140 / Max(1, d), .28f, 1.3f), echo = echo, l = Line("strand", .74f, Art.Actor + 6), l2 = Line("strand", .74f, Art.Actor + 6) }; q.l.positionCount = q.l2.positionCount = 80; q.l2.enabled = false; q.l.startColor = q.l.endColor = q.l2.startColor = q.l2.endColor = echo ? Ghost : Palette.Css("#fff0c8"); peals.Add(q); Sfx("bell", echo ? .7f : 1, echo ? 1.12f : 1); fx.Ring(ox, oy, R, R + 60, .35f, echo ? Ghost : Light);
        }

        // ---- 5. Lead Pound: over you, straight down, and up again off the floor
        IEnumerator Pound()
        {
            for (int i = 0, n = phase >= 2 ? 3 : 2; i < n; i++)
            {
                axis = bead.cx; Take("rise"); yield return Glide(bead.cx, Max(arena.y + 70, GY - 312), i > 0 ? .34f : .5f, "out"); Take("spear"); extT = .55f; tele = .5f; Sfx("poundStart"); var q = Warn(cx - 70, GY - 52, 140, 52, .5f);
                for (float t = 0; t < .5f; t += F) { if (t < .32f) x = Clamp(x + Clamp(bead.cx - cx, -7, 7), L0 + 8, L1 - w - 8); q.box.x = cx - 70; yield return null; }
                strike = 2; while (y + h < GY) { y = Min(GY - h, y + 1500 * F); yield return null; } strike = 0; extT = 1; doll.Take("land"); Squash(1.12f, .9f); var r = new Box(cx - 70, GY - 52, 140, 52); float X0 = cx;
                Answer(M => { var b = M.B(r); float X = M.X(X0); Zone(b.x, b.y, b.w, b.h, .14f); Sfx("pound", M.echo ? .7f : 1); Shake(M.echo ? 6 : 11, .3f); foreach (int s in new[] { -1, 1 }) Fire(X + s * 60, GY - 9, s * 330, 0, new Opt { art = "shot/firstbead_mote", r = 7, life = .55f, tint = M.echo ? Ghost : Gold }); fx.Dust(X, GY, 12, look.dust, 220); fx.Spark(X, GY, 14, M.echo ? Ghost : Gold, 400, -1.57f, 2.4f); fx.Ring(X, GY - 4, 10, 120, .35f, M.echo ? Ghost : Light); }, 2, (M, d) => { var b = M.B(r); Warn(b.x, b.y, b.w, b.h, d, Ghost); });
                yield return .2f;
            }
            yield return Rest(1.1f); yield return Glide(cx, HoverY, .5f);
        }

        // ---- 6. Comet Roll: along the floor in a blaze; hop over it twice, then mind the splinters
        IEnumerator Comet()
        {
            int side = Side; float x1 = ClampX(bead.cx - side * 440, w); yield return Glide(ClampX(bead.cx + side * 420, w), GY - 58, .6f, "in", 58); Take("wheel"); int dir = x1 < cx ? -1 : 1; facing = dir; var lane = new Box(Min(cx, x1) - 50, GY - 100, Abs(x1 - cx) + 100, 100); Warn(lane.x, lane.y, lane.w, lane.h, .8f, Pink); Sfx("cometCharge"); extT = .12f;
            for (float t = 0; t < .8f; t += F) { charge = t / .8f; spinV = dir * 30 * charge; tele = .2f; if (Rnd() < .6f) fx.Spark(cx - dir * 20, GY - 4, 2, Pink, 340, dir > 0 ? -2.7f : -.45f, .7f); yield return null; }
            float reach = Abs(axis - cx) / 1150 + .06f; Answer(null, 2, (M, d) => { var q = M.B(lane); Warn(q.x, q.y, q.w, q.h, d + reach, Ghost); }); Sfx("comet"); strike = 2; charge = 1;
            for (int k = 0; k < 240; k++) { x += dir * 1150 * F; if ((cx - x1) * dir >= 0 || x < L0 + 4 || x + w > L1 - 4) break; fx.Spark(cx - dir * R * .6f, GY - Rand(4, 60), 1, Pink, 260, dir > 0 ? -2.8f : -.35f, .8f, .14f, .45f); yield return null; }
            x = Clamp(x, L0 + 4, L1 - w - 4); strike = 0; charge = spinV = 0; extT = 1; Take("high"); Sfx("crystalBreak"); Shake(9, .35f); fx.Bits(cx + dir * 40, cy, 14, Pink, 340); const float Gv = 1300, Tm = .85f; float px = bead.cx;
            foreach (int s in new[] { -1, 0, 1 }) { float X = ClampX(px + s * 170, 40); WarnFloor(X - 24, 48, Tm * speedMul, 24, Pink); var v = ArcVel(cx, cy - 30, X, GY - 10, Tm, Gv); Fire(cx, cy - 30, v.x, v.y, new Opt { gravity = Gv, art = "shot/firstbead_shard", r = 9, life = 2, noScale = true, pogo = "break", tint = Pink }).tr.localScale = Vector3.one * 1.5f; }
            yield return Glide(cx, GY - 90, .25f, "out"); yield return Rest(.8f); yield return Glide(cx, HoverY, .5f);
        }

        // ---- 7. Chorus: four voices. The true one calls and the echoes answer; then the echoes, and the true one last
        IEnumerator Chorus()
        {
            float px = bead.cx; int ri = UnityEngine.Random.Range(0, 4); var vs = new List<Voice>(); for (int i = 0; i < 4; i++) vs.Add(new Voice { x = cx, y = cy, tx = ClampX(px + new[] { -340, -125, 125, 340 }[i], 90), ty = Max(arena.y + 70, GY - (i is 0 or 3 ? 215 : 300)), real = i == ri });
            chorus = vs; chorusDmg = 0; Sfx("phase"); tele = .6f; yield return Glide(vs[ri].tx, vs[ri].ty, .6f); var real = vs[ri]; var rest = vs.FindAll(v => !v.real);
            for (int rd = 0; rd < 2; rd++)
            {
                var order = new List<Voice>(rest); if (rd == 0) order.Insert(0, real); else { order.Reverse(); order.Add(real); }
                foreach (var v in order)
                {
                    v.flash = .42f; if (v.real) { flareT = 1; FacePlayer(); Take("point"); } float X = v.real ? cx : v.x, Y = v.real ? cy : v.y; Vector2 aim = Vector2.down; var q = WarnLine(X, Y, bead.cx, bead.cy, 18, .42f, v.real ? (Color?)null : Ghost); for (float t = 0; t < .42f; t += F) { if (t < .28f) { aim = new Vector2(bead.cx - X, bead.cy - Y).normalized; q.b = q.a + aim * 560; } yield return null; }
                    Fire(X, Y, aim.x * 720, aim.y * 720, new Opt { art = v.real ? "shot/firstbead_shard" : "shot/firstbead_ghost", r = 9, life = 2.2f, tint = v.real ? Pink : Ghost }).tr.localScale = Vector3.one * 1.5f; Sfx(v.real ? "bell" : "shard", .9f); flareT = 0; yield return phase >= 3 ? .05f : .1f; if (v.real) Take("rest");
                }
                yield return .35f;
            }
            foreach (var v in rest) { v.tx = cx; v.ty = cy; } yield return .35f; chorus = null; yield return Rest(.6f);
        }

        // ---- 8. First Light: everything burns but the ground round one small bead, and the small bead goes for a walk. Go with it, and hop when it hops
        IEnumerator Dawn()
        {
            noStagger = true; yield return Glide(bead.cx, Max(arena.y + 110, GY - 306), .7f); if (!dawned) { fx.Text(cx, cy - 165, "Stay beside the small one.", Light, 16); dawned = true; } Take("bell"); extT = 1.5f; flareT = 1; tele = .9f; Sfx("bell", .8f, .6f); if (phase >= 3) darkT = .9f; float HW = phase >= 3 ? 82 : 96, gx = Ground(bead.cx + Pick(-1, 1) * 60), fall = cy, sp = 0, hold = 0, hop = 1; int gd = gx < bead.cx ? -1 : 1; if (gx < L0 + 300) gd = 1; if (gx > L1 - 300) gd = -1;
            guide.lid = guide.face = 1; guide.side = gd; calmX = gx; for (float t = 0; t < .55f; t += F) { float k = t / .55f; guide.a = Min(1, k * 4); guide.x = Lerp(cx, gx, k); guide.y = Lerp(fall, Fl(gx), k * k); yield return null; } guide.Squeeze(); Sfx("land", .6f, 1.4f); fx.Ring(gx, GY - 14, 8, 70, .4f, Light); yield return Hover(.3f); for (float t = 0; t < 1.6f && Abs(bead.cx - gx) > 70; t += F) { calmA = Min(1, calmA + F * 4); guide.side = bead.cx < gx ? -1 : 1; if (t % .5f < F) { guide.Squeeze(); Sfx("tick", .5f, 1.5f); } yield return null; } guide.side = gd; Take("sun");   // it waits for whoever is late
            void Walk() { hold -= F; hop += F * 2.4f; sp = Lerp(sp, hold > 0 ? 0 : phase >= 3 ? 205 : 180, .14f); gx += gd * sp * F; if (gx < L0 + 90 || gx > L1 - 90) { gd = -gd; hold = .2f; gx = Clamp(gx, L0 + 90, L1 - 90); } guide.x = gx; float lift = hop < 1 ? Sin(hop * PI) * 30 : 0; guide.y = Fl(gx) - lift; guideHop = GY - 14 - guide.y; guide.side = gd; calmX = gx; x = Lerp(x, ClampX(gx - gd * 150, w) - w / 2, .035f); y = Clamp(y + Cos(anim * 1.3f) * 1.3f, arena.y + 40, GY - 300); FacePlayer(); }   // it goes along overhead
            Box Left() => new Box(L0, arena.y, Max(1, gx - HW - L0), GY - arena.y); Box Right() => new Box(gx + HW, arena.y, Max(1, L1 - gx - HW), GY - arena.y);
            for (int i = 0, n = phase >= 3 ? 6 : 4; i < n; i++)
            {
                if (i > 0) { hold = .22f; hop = 0; if (Rnd() < .5f && (gd > 0 ? gx > L0 + 320 : gx < L1 - 320)) gd = -gd; if (gx < L0 + 190) gd = 1; if (gx > L1 - 190) gd = -1; guide.side = gd; } float W = i == 0 ? 1.15f : .95f; var a = Warn(L0, arena.y, 10, 10, W); var b = Warn(L0, arena.y, 10, 10, W); tele = W; Sfx("warn", .7f); for (float t = 0; t < W; t += F) { Walk(); a.box = Left(); b.box = Right(); calmA = Min(1, calmA + F * 4); yield return null; }
                live = .42f; Sfx("howl", .7f, 1.2f); Shake(5, .25f); g.hud.Flash(Light.A(.16f), .2f); for (float t = 0; t < .34f; t += F) { Walk(); hits.Add(Left()); hits.Add(Right()); yield return null; }
            }
            calmA = 0; flareT = 0; darkT = phase >= 3 ? .97f : 0; float gy = guide.y; for (float t = 0; t < .3f; t += F) { guide.a = 1 - t / .3f; guide.y = gy - 60 * t; yield return null; } guide.a = 0; Take("spear"); extT = 1; yield return Glide(Ground(cx), FloorCy, .45f, "in"); Take("land"); Sfx("slam", .8f); Shake(6, .3f); fx.Dust(cx, GY, 14, look.dust, 240); Squash(1.12f, .9f); noStagger = false; yield return .2f; yield return Rest(1.7f); yield return Glide(cx, HoverY, .6f);
        }

        // ---- 9. The Snare: six threads and a loop of light, let down round Bead. Out of the loop before it draws shut; whoever is still in it is strung up
        class Loop { public float x, y, r, r0, k, fade = 1; public bool echo, shut; public LineRenderer l, l2; } readonly List<Loop> loops = new List<Loop>(); readonly LineRenderer[] strings = new LineRenderer[6]; float caught, pull; const float LoopR = 82;
        Loop Cast(float X, float Y, bool echo) { var q = new Loop { x = X, y = Y, r = 250, r0 = 250, echo = echo, l = Line("yarn", .2f, Art.Actor + 7), l2 = Line("yarn", .11f, Art.Actor + 7) }; q.l.positionCount = q.l2.positionCount = 60; loops.Add(q); return q; }
        IEnumerator Snare()
        {
            yield return Glide(bead.cx + Side * 170, HoverY - 10, .5f, "out"); FacePlayer(); int casts = phase >= 2 ? 3 : 2; bool got = false;
            for (int i = 0; i < casts && !got; i++)
            {
                axis = bead.cx; Take("bell"); flareT = .7f; pull = 1; Sfx("rustle", 1, .8f); var q = Cast(bead.cx, bead.cy, false); const float T1 = .34f, T2 = .56f; tele = T1 + T2;
                for (float t = 0; t < T1; t += F) { q.k = t / T1; q.x = Lerp(q.x, bead.cx, .3f); q.y = Lerp(q.y, Min(bead.cy, GY - 40), .3f); q.r = Lerp(250, LoopR + 22, Ease(q.k)); Hang(); yield return null; }
                var ring = WarnCircle(q.x, q.y, LoopR, T2); float X0 = q.x, Y0 = q.y; Answer(null, 2, (M, d) => { var e = Cast(M.X(X0), Y0, true); e.r = LoopR + 22; e.k = 1; WarnCircle(e.x, e.y, LoopR, d + T2, Ghost); late.Add(new Late { t = (d + T2) / speedMul, fn = () => Draw_(e) }); });
                for (float t = 0; t < T2; t += F) { q.k = 1; q.r = LoopR + 22 - 22 * (t / T2) + Sin(t * 40) * 1.5f; Hang(); yield return null; } got = Draw_(q); Take("sun"); flareT = 0; if (!got) { yield return .3f; got = caught > 0; }
            }
            if (!got && phase >= 2) { for (float t = 0; t < Delay + .3f && caught <= 0; t += F) { Hang(); yield return null; } got = caught > 0; } if (got) yield return StrungUp(); pull = 0; flareT = 0; Take("rest"); yield return Rest(got ? .5f : .95f);
        }
        void Hang() => y = Clamp(y + Cos(anim * 4.4f) * .8f, arena.y, GY - h * .72f);
        /// It draws shut. Was Bead in it?
        bool Draw_(Loop q) { q.shut = true; Sfx("whip", q.echo ? .7f : 1, .8f); Sfx("bell", .5f, q.echo ? 1.6f : 1.4f); fx.Ring(q.x, q.y, LoopR, 12, .22f, q.echo ? Ghost : Light); fx.Spark(q.x, q.y, 10, q.echo ? Ghost : Gold, 260); Shake(3, .15f); if (caught > 0 || bead.invuln > 0 || bead.dead || g.god || mode != "fight" || Hypot(bead.cx - q.x, bead.cy - q.y) > LoopR - 4) return false; caught = 1; return true; }
        /// Six threads, one for each hand. They lift Bead up before its face, each of them sings once, and then they are let go all together.
        IEnumerator StrungUp()
        {
            Silence(); late.Clear(); Take("gift"); extT = 1.5f; flareT = 1; Mood("#a9a4ff", .5f, .3f); Vector2 a = new Vector2(bead.cx, bead.cy), b = new Vector2(Clamp(cx + facing * 128, L0 + 50, L1 - 50), Min(cy + 10, GY - 150)); g.HitStop(.08f); Sfx("snag"); int note = 0; g.cam.focusZoom = .8f;
            void Hold(Vector2 p) { bead.stun = .12f; bead.invuln = Max(bead.invuln, .05f); bead.m.b.x = p.x - bead.m.b.w / 2; bead.m.b.y = p.y - bead.m.b.h / 2; bead.m.vx = bead.m.vy = 0; bead.m.grounded = false; g.cam.focus = (p + new Vector2(cx, cy)) / 2; }
            for (float t = 0; t < 1.5f; t += F) { caught = 1; float k = Ease(Mathf.Clamp01(t / .5f)); Hold(Vector2.Lerp(a, b, k) + new Vector2(Sin(t * 5) * 3, Sin(t * 3.3f) * 4)); int n = t < .55f ? 0 : 1 + (int)((t - .55f) / .13f); if (n > note && note < 6) { note = n; plucked = note - 1; pluckT = .3f; Sfx("bell", .55f, .7f + note * .14f); fx.Ring(bead.cx, bead.cy, 14, 60 + note * 9, .35f, note % 2 == 0 ? Gold : Light); } yield return null; }
            caught = 0; pull = 0; Take("sun"); extT = 1.7f; Unmood(.6f); if (phase >= 2) Mood(phase >= 3 ? "#c9c4ff" : "#b4b8f4", .82f, .8f); g.cam.focus = null; bead.stun = 0; bead.invuln = 0; Sfx("unravel", 1, 1.2f); Sfx("bell", 1, .5f); fx.Ring(bead.cx, bead.cy, 10, 380, .7f, Light); fx.Bits(bead.cx, bead.cy, 24, Light, 420); if (bead.Hurt(2, cx)) bead.m.vy = -220; g.SlowMo(.35f, .35f); extT = 1; yield return .2f;
        }
        int plucked; float pluckT;
        void Threads(float dt)
        {
            pluckT -= dt; for (int i = loops.Count - 1; i >= 0; i--)
            {
                var q = loops[i]; if (q.shut) { q.r = Mathf.MoveTowards(q.r, 10, dt * 620); q.fade -= dt * 3.2f; } if (q.fade <= 0 || mode != "fight" || stunned) { Kill(q.l); Kill(q.l2); loops.RemoveAt(i); continue; } var c = q.echo ? Ghost : Light; for (int j = 0; j < 60; j++) { float u = j / 59f, a_ = u * TAU + anim * 2.4f; float w = 1 + .05f * Sin(u * TAU * 5 + anim * 9); q.l.SetPosition(j, U.W(q.x + Cos(a_) * q.r * w, Min(GY - 2, q.y + Sin(a_) * q.r * w))); float r2 = q.r * (1.13f + .07f * Sin(u * TAU * 3 - anim * 7)); q.l2.SetPosition(j, U.W(q.x + Cos(-a_) * r2, Min(GY + 1, q.y + Sin(-a_) * r2))); } q.l.startColor = q.l.endColor = c.A(q.fade * Mathf.Clamp01(q.k * 2)); q.l2.startColor = q.l2.endColor = (q.echo ? Ghost : Gold).A(q.fade * .7f * Mathf.Clamp01(q.k * 2));
            }
            Loop own = loops.Find(q => !q.echo); bool up = mode == "fight" && !stunned && bodyA > .5f && (caught > 0 || own != null); for (int i = 0; i < 6; i++)
            {
                var l = strings[i]; l.enabled = up; if (!up) continue; l.positionCount = 24; Vector3 a_ = doll.PalmW(i), b_; float fade = 1; if (caught > 0) { float q = i * 60 + anim * 50; b_ = U.W(bead.cx + Cos(q * Mathf.Deg2Rad) * 15, bead.cy + Sin(q * Mathf.Deg2Rad) * 15); } else { float q = i / 6f * TAU + anim * 2.4f; b_ = U.W(own.x + Cos(q) * own.r, Min(GY - 2, own.y + Sin(q) * own.r)); fade = own.fade * Mathf.Clamp01(own.k * 2); }
                float slack = caught > 0 ? .06f : .5f, hum = caught > 0 && plucked == i && pluckT > 0 ? pluckT * 1.4f : 0; var nrm = (b_ - a_); nrm = new Vector3(-nrm.y, nrm.x).normalized; for (int j = 0; j < 24; j++) { float u = j / 23f; l.SetPosition(j, Vector3.Lerp(a_, b_, u) + Vector3.down * (slack * 4 * u * (1 - u)) + nrm * (Mathf.Sin(u * PI) * Mathf.Sin(anim * 90) * hum)); } l.startColor = Gold.A(fade); l.endColor = Light.A(fade);
            }
        }

        // ---- 10. The Garden: it sews the floor full of pins, and they flower. First a wave running out from it (jump), then every other bed, then the ones between, then all of them at once (jump)
        class Flower { public float x, wait, t; public bool echo; public SpriteRenderer r, lit; } readonly List<Flower> garden = new List<Flower>(); const float Bed = 118, Up0 = .07f, Up1 = .3f; bool Firm(float X) => X > L0 + 12 && X < L1 - 12 && !pits.Exists(q => Abs(X - q.x) < q.w / 2 + 14);
        void Sow(float X, float wait, bool echo = false) { if (!Firm(X)) return; var r = Own(A + "bloom", Art.Actor + 4, false); r.transform.position = U.W(X, GY + 2); r.transform.localScale = Vector3.zero; var lit = Own("fx/soft", Art.Actor + 3, false); lit.transform.position = U.W(X, GY - 34); lit.color = Color.clear; garden.Add(new Flower { x = X, wait = wait / speedMul, echo = echo, r = r, lit = lit }); }
        void Tend(float dt)
        {
            for (int i = garden.Count - 1; i >= 0; i--) { var q = garden[i]; if ((q.wait -= dt) > 0) continue; if (q.t == 0) { fx.Spark(q.x, GY - 6, 2, q.echo ? Ghost : Gold, 240, -1.57f, 1); if (i % 3 == 0) Sfx("shard", .35f, 1.2f + .4f * Rnd()); } q.t += dt; if (q.t > Up0 && q.t < Up1) hits.Add(new Box(q.x - 21, GY - 62, 42, 62)); if (q.t > .75f) { Kill(q.r); Kill(q.lit); garden.RemoveAt(i); } }
        }
        void Flowers()
        {
            foreach (var q in garden) { float up = q.wait > 0 ? .1f + .1f * Mathf.Clamp01(1 - q.wait / .5f) + .02f * Sin(anim * 30 + q.x) : q.t < .1f ? Mathf.Lerp(.2f, 1.14f, q.t / .1f) : q.t < Up1 ? Mathf.Lerp(1.14f, 1, (q.t - .1f) / .1f) : Mathf.Lerp(1, 0, (q.t - Up1) / .4f), sw = Sin(anim * 5 + q.x * .02f) * 3; q.r.transform.localScale = new Vector3(Mathf.Min(1, .35f + up * .7f) * 1.3f, up * 1.4f, 1); q.r.transform.localRotation = Quaternion.Euler(0, 0, sw); q.r.color = (q.echo ? new Color(.74f, .8f, 1) : Color.white).A(q.wait > 0 ? .75f : q.t > Up1 ? Mathf.Clamp01(1 - (q.t - Up1) / .4f) : 1); float gl = q.wait > 0 ? .16f * Mathf.Clamp01(1 - q.wait) : Mathf.Clamp01(1 - q.t / .6f) * .8f; q.lit.transform.localScale = new Vector3(2.2f, 2.2f + gl * 3, 1); q.lit.color = (q.echo ? Ghost : Gold).A(gl); }
        }
        IEnumerator Garden()
        {
            yield return Glide(Clamp(bead.cx + Side * 260, L0 + 150, L1 - 150), GY - 215, .55f, "out"); FacePlayer(); Take("crouch"); flareT = 1; coil = 1; tele = .8f; Sfx("charge"); const float V = 440; float X0 = cx, far = Max(cx - L0, L1 - cx); foreach (int s in new[] { -1, 1 }) for (float d = s < 0 ? 0 : 52; d < far; d += 52) Sow(X0 + s * d, .8f + d / V); WarnFloor(L0, arena.w, .8f, 20); yield return .8f; coil = 0; Take("high"); Sfx("whip", 1, .7f); Shake(4, .3f); yield return Clamp(Abs(bead.cx - X0) / V, .3f, .9f) + .35f;
            int odd = Mathf.FloorToInt((bead.cx - L0) / Bed) % 2; for (int k = 0, n = phase >= 2 ? 3 : 2; k < n; k++)
            {   // the bed Bead stands on goes first
                float lead = k == 0 ? .82f : .68f; Take(k % 2 == 0 ? "offer" : "point"); tele = lead; Sfx("rustle", .8f, 1.1f); for (int c = (odd + k) % 2; L0 + c * Bed < L1; c += 2) { float a = L0 + c * Bed; Warn(a + 8, GY - 58, Mathf.Min(Bed, L1 - a) - 16, 58, lead, k % 2 == 1 ? Ghost : (Color?)null); for (int j = 0; j < 3; j++) Sow(a + Bed * (.2f + .3f * j), lead, k % 2 == 1); } yield return lead + .16f;
            }
            Take("bell"); flareT = 1; tele = .85f; Sfx("charge", 1, 1.2f); WarnFloor(L0, arena.w, .85f, 62); for (float X = L0 + 26; X < L1; X += 46) Sow(X, .85f, false); yield return .85f; flareT = 0; Take("sun"); Shake(8, .35f); Sfx("bell", .8f, .8f); yield return .5f; Take("rest"); yield return Rest(1.05f); yield return Glide(cx, HoverY, .5f);
        }

        // ================================================================= the last act: it lays its body down, and is a bead. It fights the way Bead does: rolls, hops, a ring of light for a whip. No music
        IEnumerator Last() { chorus = null; small = 1; return Fold(); }
        IEnumerator Fold()
        {
            noStagger = true; hittable = false; Silence(); g.snd.Music(null); yield return Glide(Ground(bead.cx + Side * 140), HoverY, .6f); Take("gift"); flareT = 0; eyesT = .4f; extT = .6f; Mood("#b9b6ff", .84f, 1.4f); fx.Text(cx, cy - 165, "Now only us.", Light, 15); falls = true; int n = 16; for (float t = 0; t < .95f; t += F) { ringK = 1 - t / .95f; int m = (int)(ringK * 16); if (m < n) { n = m; Sfx("tick", .9f, .7f + m * .03f); } yield return null; } ringK = 0;
            me.face = 1; me.lid = 0; for (float t = 0; t < .6f; t += F) { bodyA = 1 - t / .6f; if (Rnd() < .7f) fx.Bits(cx + Rand(-50, 50), cy + Rand(-60, 100), 1, Gold, 60, 1.57f, 1, .2f, 1.1f); yield return null; } bodyA = 0; small = 2; hist.Clear(); ghostOn = false; float v = 0, Y = cy; int b = 0; g.cam.focusZoom = .62f; while (b < 3) { g.cam.focus = new Vector2(Lerp(cx, bead.cx, .3f), GY - 110); v += 1500 * F; Y += v * F; if (Y > Fl(cx)) { Y = Fl(cx); v *= -.46f; b++; me.Squeeze(6 - b); Sfx("land", .9f - b * .2f, 1.3f); fx.Dust(cx, GY, 4, look.dust, 80); } SetAt(cx, Y); yield return null; }
            FacePlayer(); me.side = facing; yield return .3f; me.lid = 1; Sfx("tick", 1, 1.2f); yield return .35f;
            // its crown comes back to it, pin by pin; so that nobody has to ask which of the two is the old one
            n = 0; for (float t = 0; t < .8f; t += F) { g.cam.focus = new Vector2(Lerp(cx, bead.cx, .3f), GY - 110); float k = t / .8f; me.crown = k; me.big = 1 + .4f * Ease(k); int m = (int)(k * 12); if (m > n) { n = m; Sfx("tick", .9f, .8f + m * .05f); } yield return null; } me.crown = 1; me.big = 1.4f; fx.Ring(cx, cy, 14, 260, .8f, Light); fx.Bits(cx, cy, 14, Gold, 260); Sfx("bell", 1, .9f); Shake(5, .3f); yield return .3f; g.cam.focus = null; hist.Clear(); hittable = true;
        }
        IEnumerator Sit(float t) { me.lid = .55f; me.Squeeze(3); yield return t * .68f; me.lid = 1; }
        IEnumerator Leap(float X, float Y1, float height, float time) { float X0 = cx, Y0 = cy; me.Squeeze(-6); for (float t = F; ; t += F) { float k = Min(1, t / time), low = Lerp(Y0, Y1, k); SetAt(Lerp(X0, X, k), low - 4 * height * k * (1 - k)); if (k >= 1) break; yield return null; } }
        /// It winds itself up on the spot, and goes. Three times.
        IEnumerator Rush()
        {
            for (int i = 0; i < 3; i++)
            {
                axis = bead.cx; int d = bead.cx > cx ? 1 : -1; float x0 = cx, x1 = Ground(bead.cx + d * 240); if (Abs(x1 - x0) < 190) { d = cx > L0 + arena.w / 2 ? -1 : 1; x1 = Ground(x0 + d * 420); } d = x1 > x0 ? 1 : -1; facing = d; me.side = d; bool gap = false; foreach (var q in pits) gap |= q.x > Min(x0, x1) && q.x < Max(x0, x1); float H = gap ? 96 : 40; var lane = new Box(Min(x0, x1) - 16, GY - H, Abs(x1 - x0) + 32, H); Warn(lane.x, lane.y, lane.w, lane.h, .42f); tele = .42f; Sfx("rustle", .8f, 1.3f);
                for (float t = 0; t < .42f; t += F) { me.roll -= d * 24; SetAt(x0 - d * 12 * Sin(t / .42f * PI * .5f), Fl(x0)); if (Rnd() < .5f) fx.Spark(cx - d * 12, GY - 4, 1, Light, 200, d > 0 ? -2.7f : -.45f, .6f); yield return null; }
                float reach = Abs(axis - cx) / 1050 + .06f; Answer(null, 1, (M, w8) => { var q = M.B(lane); Warn(q.x, q.y, q.w, q.h, w8 + reach, Ghost); }); Sfx("dash", 1, 1.1f); strike = 1; while ((x1 - cx) * d > 0) { float nx = cx + d * 1050 * F; if ((x1 - nx) * d < 0) nx = x1; SetAt(nx, Fl(nx)); yield return null; } strike = 0; me.Squeeze(); fx.Dust(cx, GY, 5, look.dust, 120); yield return .26f;
            }
            yield return Sit(1.15f);
        }
        /// Hops, each one down on the place where Bead was.
        IEnumerator Hops()
        {
            for (int i = 0; i < 3; i++)
            {
                axis = bead.cx; float X = Ground(bead.cx); FacePlayer(); me.side = facing; var r = new Box(X - 46, GY - 44, 92, 44); Warn(r.x, r.y, r.w, r.h, .74f); tele = .3f; me.Squeeze(7); yield return .3f; Sfx("jump", 1, 1.15f); yield return Leap(X, Fl(X), 190, .3f); strike = 2; yield return null; strike = 0; me.Squeeze(8);
                Answer(M => { var b = M.B(r); Zone(b.x, b.y, b.w, b.h, .12f); Sfx("land", 1.2f, 1.1f); fx.Dust(b.cx, GY, 8, look.dust, 180); fx.Ring(b.cx, GY - 6, 8, 90, .3f, M.echo ? Ghost : Light); foreach (int s in new[] { -1, 1 }) Fire(b.cx + s * 40, GY - 9, s * 330, 0, new Opt { art = "shot/firstbead_mote", r = 7, life = .5f, tint = M.echo ? Ghost : Gold }); }, 2, (M, w8) => { var b = M.B(r); Warn(b.x, b.y, b.w, b.h, w8, Ghost); }); yield return .16f;
            }
            yield return Sit(1.15f);
        }
        /// Up beside Bead, and a whip of light to both sides. It is Bead's own swing.
        IEnumerator Whirl()
        {
            for (int i = 0; i < 2; i++)
            {
                axis = bead.cx; int d = bead.cx > cx ? 1 : -1; float X = Ground(bead.cx - d * 92); Sfx("jump", .8f, 1.2f); yield return Leap(X, Fl(X), 50, .28f); FacePlayer(); me.side = facing; var r = new Box(cx - 168, GY - 66, 336, 66); Warn(r.x, r.y, r.w, r.h, .44f); tele = .44f; Sfx("rustle"); for (float t = 0; t < .44f; t += F) { me.roll += 16; yield return null; }
                Answer(M => { var b = M.B(r); Zone(b.x, b.y, b.w, b.h, .13f); Crack(new Box(b.cx - 168, b.y, 168, b.h), false, M, -1); Crack(new Box(b.cx, b.y, 168, b.h), false, M, 1); }, 2, (M, w8) => { var b = M.B(r); Warn(b.x, b.y, b.w, b.h, w8, Ghost); }); me.Squeeze(-7); yield return .24f;
            }
            yield return Sit(1.1f);
        }
        /// High over Bead: five splinters, one after the other.
        IEnumerator Needles()
        {
            float X = ClampX(bead.cx + Pick(-1, 1) * 150, 60), Y0 = cy; Sfx("jump", 1, 1.1f); yield return Leap(X, GY - 236, 40, .36f); FacePlayer(); me.side = facing; tele = .5f; for (int i = 0; i < 5; i++) { float W = i == 0 ? .46f : .36f; var q = WarnLine(cx, cy, bead.cx, bead.cy, 16, W); Vector2 aim = Vector2.down; for (float t = 0; t < W; t += F) { if (t < W * .62f) { aim = new Vector2(bead.cx - cx, bead.cy - cy).normalized; q.a = new Vector2(cx, cy); q.b = q.a + aim * 520; } SetAt(cx + Cos(anim * 5) * .8f, cy + Sin(anim * 5) * .8f); yield return null; } Fire(cx, cy, aim.x * 760, aim.y * 760, new Opt { art = "shot/firstbead_shard", r = 9, life = 1.6f, tint = Light }).tr.localScale = Vector3.one * 1.3f; me.Squeeze(4); Sfx("shard", .9f, 1.1f); }
            float Z = Ground(cx); yield return Leap(Z, Fl(Z), 16, .32f); Sfx("land", .8f, 1.2f); yield return Sit(1.25f);
        }

        // ================================================================= the puppet
        public override void Render(float a, float dt) { renderA = a; base.Render(a, dt); }
        /// The pearl, its echo and its guide; the pins. Everything that is not the figure.
        void Small(float dt)
        {
            me.a = Mathf.Clamp01((1 - bodyA) * 1.6f); me.x = cx; me.y = cy; if (mode == "fight" && small == 2 && strike == 0) me.side = bead.cx < cx ? -1 : 1; me.Draw(dt); guide.Draw(dt); foreach (var q in posts) { q.r.enabled = q.k > 0; float k = q.k < 1 ? 1 - Mathf.Pow(1 - q.k, 3) : 1; q.r.transform.position = U.W(q.x, q.top + (1 - k) * (GY - q.top + 70) + (mode == "dying" ? dieT * dieT * 90 : 0)); }
            var ga = Vector2.Lerp(ghostWas, ghostAt, renderA); bool pip = ghostOn && mode == "fight" && ghostIs.pose == "pip"; shade.x = ga.x; shade.y = ga.y; shade.side = ghostIs.f == 0 ? -1 : ghostIs.f; shade.a = pip ? Mathf.Clamp01((Hypot(ga.x - cx, ga.y - cy) - 8) / 30) * (ghostHit > 0 ? .9f : .6f) : 0; shade.Draw(dt);
        }
        protected override void Draw(float dt)
        {
            if (doll == null) return; Small(dt); Threads(dt); Flowers(); if (rig == null) return; bool fight = mode == "fight", dying = mode == "dying"; float t = anim; var c = Vector3.up * MidY; float bob = fight && strike == 0 && !stunned ? Sin(t * 1.6f) * 3 / 32 : 0; rig.root.localPosition = c + Vector3.up * bob; var mid = rig.root.position;
            blink -= dt; if (blink < -.12f) blink = U.Rand(1.6f, 5); if (!molt) doll.form = "gdw"[Mathf.Clamp(phase, 1, 3) - 1]; doll.crack = dying ? 3 : phase; bool shut = stunned || eyes < .25f; doll.lid = shut ? 0 : blink < 0 ? .15f : Mathf.Lerp(eyes, .5f, open); doll.look = Clamp((cy - bead.cy) / 260, -1, 1); doll.ext = ext * (1 + (tele > 0 ? .08f : 0)); doll.flare = flare; doll.glow = (mode == "dormant" ? .1f : .3f + flare * .45f + (phase >= 3 ? .2f : 0)) * (1 - open * .6f); doll.spin = -spin * 57.3f * (rig.root.lossyScale.x < 0 ? -1 : 1); doll.tint = chorus != null ? new Color(.84f, .87f, 1) : Color.Lerp(Color.white, new Color(.86f, .8f, .88f), open); doll.flash = flashT > 0; doll.bodyA = bodyA; doll.ring = ringK; doll.falls = falls;
            foreach (var s in sats) { doll.reach[s.i] = s.free ? U.W(s.x, s.y) : (Vector3?)null; doll.holds[s.i] = !s.gone; } doll.Draw(dt); if (lamp) { lamp.intensity = (.85f + flare * .6f + (phase >= 3 ? .3f : 0)) * (1 - open * .5f); lamp.color = charge > 0 ? Pink : Light; }

            // ---- the six, in its hands
            foreach (var s in sats) { s.r.enabled = !s.gone && s.grow > .08f && bodyA > .02f; if (!s.r.enabled) continue; s.r.transform.position = s.free ? U.W(s.x, s.y) : doll.PalmW(s.i); s.r.transform.localScale = Vector3.one * .8f * s.grow * (1 + (s.flash > 0 ? .25f + .12f * Sin(t * 40) : 0)); s.r.sortingOrder = s.free ? Art.Actor + 3 : Art.Actor + 2; s.r.color = dying ? Color.white.A((1 - dieT / 2.4f) * bodyA) : Color.white.A(bodyA); }
            // ---- the Echo, and the other voices: the same figure, in chalk
            var ga = Vector2.Lerp(ghostWas, ghostAt, renderA); float gd = Hypot(ga.x - cx, ga.y - cy); void Pale(int i, float X, float Y, float a, string pose, int f, float sp) { var v = voices[i]; bool on = a > .02f; if (on != v.on) { v.on = on; v.node.gameObject.SetActive(on); if (on) { v.fresh = true; v.Take(pose, true); } } if (!on) return; v.Take(pose); v.node.position = U.W(X, Y); v.node.localScale = new Vector3(-f, 1, 1); v.form = 'g'; v.lid = 1; v.crack = 1; v.ext = pose == "wheel" ? .12f : 1; v.glow = 0; v.spin = -sp * 57.3f * -f; v.tint = new Color(.62f, .7f, 1, a); v.Draw(dt); shown[i] = new Vector2(X, Y); }
            Pale(0, ga.x, ga.y, fight && ghostOn && chorus == null && ghostIs.pose != "pip" ? Mathf.Clamp01((gd - 8) / 40) * (ghostHit > 0 ? .85f : phase >= 3 ? .6f : .4f) : 0, ghostIs.pose is null or "pip" ? "rest" : ghostIs.pose, ghostIs.f == 0 ? -1 : ghostIs.f, ghostIs.spin); int gi = 1; if (chorus != null) foreach (var v in chorus) if (!v.real && gi < 4) Pale(gi++, v.x, v.y, v.flash > 0 ? .9f : .62f, v.flash > 0 ? "point" : "rest", bead.cx < v.x ? -1 : 1, 0); for (; gi < 4; gi++) Pale(gi, 0, 0, 0, "rest", -1, 0);
            // ---- yarn spun from light: coiling before a lash, trailing after a roll
            coilL.enabled = coil > 0 && fight && small == 0; if (coilL.enabled) { float k = Mathf.Clamp01(1 - tele / .5f); var loop = (doll.PalmW(0) + doll.PalmW(3)) / 2 + Vector3.up * .3f; for (int i = 0; i < 44; i++) { float u = i / 43f, a = u * TAU * 1.9f + t * 13 * -facing, r = Mathf.Lerp(1.7f, 1.15f, k) * (.75f + .25f * u); coilL.SetPosition(i, loop + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .5f, 0)); } coilL.startColor = Gold.A(.2f); coilL.endColor = Light; }
            for (int i = 0; i < 3; i++) { var l = tails[i]; l.enabled = trail.Count > 2; if (!l.enabled) continue; l.positionCount = trail.Count; for (int k = 0; k < trail.Count; k++) { var p = trail[k]; float u = k / 16f; bool down = strike == 2 && charge <= 0; float s = (i - 1) * (small > 0 ? 9 : 34) * (1 - u * .5f) + Mathf.Sin(t * 26 + k * .8f + i * 2) * (small > 0 ? 2 : 7) * u; l.SetPosition(k, U.W(p.x + (down ? s : 0), p.y + (down ? 0 : s))); } l.startColor = (charge > 0 ? Pink : Light); l.endColor = l.startColor.A(0); }
            foreach (var q in whips)
            {
                float k = q.t / WhipT, reach = Mathf.Clamp01(k * 3.2f), fade = Mathf.Clamp01((1 - k) * 2.4f); for (int i = 0; i < 3; i++) { var l = q.l[i]; l.startColor = l.endColor = (q.echo ? Ghost : i == 0 ? Light : Gold).A(fade * (q.echo ? .85f : 1)); for (int j = 0; j < 22; j++)
                    {
                        float u = j / 21f * reach, X, Y; if (!q.up) { X = Mathf.Lerp(q.ox, q.dir > 0 ? q.r.x + q.r.w : q.r.x, u); float yy = q.r.y + q.r.h * (.3f + i * .24f) + Mathf.Sin(u * 9 + k * 14 + i * 2) * 10 * u; Y = Mathf.Lerp(q.oy, yy, Mathf.SmoothStep(0, 1, u * 4)); }
                        else { X = Mathf.Lerp(q.ox, q.dir > 0 ? q.r.x + q.r.w : q.r.x, u); float yy = q.r.y + q.r.h - q.r.h * Mathf.Sin(PI * (.2f + .7f * u)) * (.8f + i * .08f) + Mathf.Sin(u * 8 + k * 12 + i) * 6; Y = Mathf.Lerp(q.oy, yy, Mathf.SmoothStep(0, 1, u * 4)); } l.SetPosition(j, U.W(X, Y));
                    } }
            }
            // ---- rings of pearls and the places they spare
            foreach (var q in peals)
            {   // what would lie under the floor is left out
                float r = q.r + PealV * renderA / 60 * (Game.Hold ? 0 : 1), a0 = q.gap + q.gw / 2, a1 = q.gap - q.gw / 2 + TAU, dp = (GY - q.y) / r; void Arc(LineRenderer l, float from, float to) { l.enabled = to - from > .02f; if (l.enabled) for (int i = 0; i < 80; i++) { float a = Mathf.Lerp(from, to, i / 79f); l.SetPosition(i, U.W(q.x + Mathf.Cos(a) * r, q.y + Mathf.Sin(a) * r)); } }
                if (dp >= 1) { Arc(q.l, a0, a1); q.l2.enabled = false; continue; } float th = Mathf.Asin(Mathf.Clamp(dp, -1, 1)), b0 = th, b1 = PI - th; if (a0 > b0 && a0 < b1) a0 = b1; b0 += TAU; b1 += TAU; if (a1 > b0 && a1 < b1) a1 = b0; if (a1 >= b1) { Arc(q.l, a0, b0); Arc(q.l2, b1, a1); } else if (a0 <= th) { Arc(q.l, a0, th); Arc(q.l2, PI - th, a1); } else { Arc(q.l, a0, a1); q.l2.enabled = false; }
            }
            foreach (var q in gates) { float k = 1 - q.t / q.max; q.r.transform.position = U.W(q.x, GY); q.r.transform.localScale = new Vector3(1, .75f + .25f * k + .04f * Sin(t * 9), 1); q.r.color = (q.echo ? Ghost : Gold).A(Mathf.Clamp01(k * 8) * (.45f + .55f * k)); }
            // ---- night, the morning in it, and the end
            var cam = g.cam.cam.transform.position; night.enabled = dark > .01f; if (night.enabled) { night.transform.position = new Vector3(cam.x, cam.y, 0); night.transform.localScale = new Vector3(60, 40, 1); night.color = Dark.A(dark * .95f); } warm.transform.position = mid; warm.transform.localScale = Vector3.one * (small == 2 ? 7 : 11); warm.color = Gold.A(dark * (small == 2 ? .22f : .16f)); warmB.transform.position = U.W(bead.cx, bead.cy); warmB.transform.localScale = Vector3.one * 5; warmB.color = Light.A(dark * .12f); warmG.transform.position = U.W(ga.x, ga.y); warmG.transform.localScale = Vector3.one * 5; warmG.color = Ghost.A(ghostOn ? dark * .16f : 0);
            for (int i = 0; i < pillars.Length; i++)
            {   // the light, standing in rows away from the quiet place
                int n = i / 2, sd = i % 2 == 0 ? -1 : 1; float hw = phase >= 3 ? 82 : 96, X = calmX + sd * (hw + ColW * (n + .5f)), k = live / .42f; bool on = live > 0 && X > L0 - ColW * .4f && X < L1 + ColW * .4f; pillars[i].enabled = on; if (!on) continue; pillars[i].transform.position = U.W(X, (arena.y + GY) / 2); pillars[i].transform.localScale = new Vector3((ColW - 8) / 32 / 4 * (.6f + .5f * Mathf.Min(1, (1 - k) * 8)), (GY - arena.y) / 32 / 16, 1); pillars[i].color = Color.white.A(Mathf.Clamp01(k * 2.2f));
            }
            calm.enabled = calmA > 0 && fight; if (calm.enabled) { calm.transform.position = U.W(calmX, (arena.y + GY) / 2); calm.transform.localScale = new Vector3((phase >= 3 ? 164 : 192) / 32f / 4, (GY - arena.y) / 32 / 16, 1); calm.color = new Color(.45f, .62f, 1, .36f * calmA); }
            sunrise.transform.position = mid; sunrise.transform.localScale = Vector3.one * (12 + dawnK * 60); sunrise.color = Palette.Css("#ffd9a0").A(dawnK * .75f);
        }

        // ================================================================= cloth and limbs: a painted length bent along a line of points
        class Cloth
        {
            public readonly Vector3[] p; public readonly float len; readonly float wid; readonly Mesh mesh; readonly MeshRenderer r; readonly Vector3[] v; readonly Color[] col; readonly Transform on; string art; static readonly Dictionary<string, Material> flat = new Dictionary<string, Material>(); bool flash;
            public Cloth(Transform on, string art, int n, int order)
            {
                this.on = on; p = new Vector3[n]; v = new Vector3[n * 3]; col = new Color[n * 3]; var uv = new Vector2[n * 3]; var tri = new int[(n - 1) * 12]; var sp = Art.Get(art); len = sp.rect.height / sp.pixelsPerUnit; wid = sp.rect.width / sp.pixelsPerUnit; for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) uv[i * 3 + k] = new Vector2(k * .5f, 1 - i / (n - 1f));
                for (int i = 0, q = 0; i < n - 1; i++) for (int k = 0; k < 2; k++) { int a = i * 3 + k; tri[q++] = a; tri[q++] = a + 1; tri[q++] = a + 3; tri[q++] = a + 1; tri[q++] = a + 4; tri[q++] = a + 3; } mesh = new Mesh { name = art }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri; r = Art.Mesh(on, mesh, Art.TexMat(art), order, "cloth"); this.art = art;
            }
            static Material Flat(string a) { if (flat.TryGetValue(a, out var m) && m && m.mainTexture) return m; return flat[a] = new Material(Art.Flash) { mainTexture = Art.Tex(a) }; }
            public void Wear(string a, bool hit) { if (a == art && hit == flash) return; art = a; flash = hit; r.sharedMaterial = hit ? Flat(a) : Art.TexMat(a); }
            /// Points are in the world; the mesh lives in the figure, so it is mirrored and squashed with it.
            public void Draw(Color c, float wide = 1)
            {
                int n = p.Length; for (int i = 0; i < n; i++) { Vector3 a = on.InverseTransformPoint(p[Mathf.Max(0, i - 1)]), b = on.InverseTransformPoint(p[Mathf.Min(n - 1, i + 1)]), m = on.InverseTransformPoint(p[i]), d = (b - a).normalized; var s = new Vector3(-d.y, d.x) * wid * .5f * wide; m.z = 0; v[i * 3] = m - s; v[i * 3 + 1] = m; v[i * 3 + 2] = m + s; col[i * 3] = col[i * 3 + 1] = col[i * 3 + 2] = c; }
                mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
            }
        }

        // ================================================================= the figure, which its Echo wears too. It faces left; angles are degrees, 0 to the right, 90 up
        class Doll
        {
            // tilt, bow of the head, halo x y size, how far the rays fan, how they curl, reach of the arms | upper and lower arm of 0 1 2 (before it) and 3 4 5 (behind) | the six hands
            static float[] P(float tilt, float bow, float hx, float hy, float hr, float fan, float curl, float len, params float[] a) { var l = new List<float> { tilt, bow, hx, hy, hr, fan, curl, len }; l.AddRange(a); return l.ToArray(); }
            static readonly Dictionary<string, float[]> Poses = new Dictionary<string, float[]> {
                ["rest"] = P(-5, 6, .16f, 1.62f, 1, 1, 1, 1, 158, 108, 200, 150, 232, 264, 26, 70, -22, 24, -62, -108, 80, 130, 250, 95, 40, -95), ["sun"] = P(0, 0, 0, 1.62f, 1.15f, 2.3f, .3f, 1, 142, 128, 180, 178, 216, 228, 38, 52, 0, 2, -36, -48, 115, 178, 240, 65, 2, -60),
                ["sleep"] = P(0, 24, 0, 1.5f, .85f, .35f, .2f, 1, 222, 338, 232, 322, 240, 300, -42, -158, -52, -142, -60, -120, 350, 340, 310, -170, -160, -130), ["open"] = P(12, 20, .05f, 1.5f, .95f, .9f, 1, 1, 214, 262, 230, 268, 244, 262, -34, -84, -50, -88, -66, -92, 286, 280, 270, -100, -96, -96),
                ["wind"] = P(-15, -6, .1f, 1.6f, 1, 1.1f, -.4f, 1, 128, 66, 222, 140, 238, 170, 34, 72, 8, 48, -22, 18, 40, 110, 140, 90, 70, 40), ["low"] = P(24, -14, .1f, 1.6f, 1, 1.2f, 1.5f, 1, 190, 176, 206, 190, 222, 200, 112, 158, -14, 12, -40, -12, 172, 186, 196, 170, 30, 10),
                ["crouch"] = P(16, 4, .1f, 1.55f, .95f, 1.3f, 1, 1, 226, 214, 242, 228, 252, 240, -20, -62, -34, -72, -52, -84, 200, 214, 226, -70, -80, -90), ["high"] = P(-12, -8, .1f, 1.6f, 1.1f, 1.4f, 1, 1, 122, 98, 146, 112, 172, 124, 72, 98, 40, 78, 0, 48, 92, 106, 118, 102, 84, 56),
                ["bell"] = P(0, 12, 0, 1.62f, .9f, .45f, .3f, 1, 128, 62, 172, 96, 214, 318, 52, 118, 8, 84, -34, -138, 70, 88, 330, 110, 92, -150), ["rise"] = P(0, -10, 0, 1.6f, 1, .7f, .4f, 1, 150, 116, 186, 150, 220, 196, 30, 64, -6, 30, -40, -16, 100, 130, 180, 80, 50, 0),
                ["spear"] = P(0, 14, 0, 1.5f, .8f, .1f, .1f, 1, 118, 98, 128, 100, 140, 104, 62, 82, 52, 80, 40, 76, 96, 98, 100, 84, 82, 80), ["land"] = P(14, 12, .05f, 1.5f, 1, 2.2f, .6f, 1, 196, 236, 216, 240, 236, 250, -10, -52, -32, -60, -52, -72, 230, 236, 246, -50, -60, -72),
                ["aim"] = P(38, -26, .05f, 1.5f, .9f, .6f, .8f, 1, 236, 296, 250, 300, 262, 300, -40, -76, -56, -84, -70, -92, 300, 304, 304, -80, -86, -92), ["dive"] = P(80, -46, -.1f, 1.2f, .62f, .3f, .12f, 1, 290, 268, 276, 262, 264, 262, -78, -90, -84, -92, -92, -92, 268, 262, 262, -90, -92, -92),
                ["wheel"] = P(0, 0, 0, 0, 1.52f, .15f, .1f, .58f, 150, 150, 210, 210, 270, 270, 90, 90, 30, 30, -30, -30, 150, 210, 270, 90, 30, -30), ["offer"] = P(8, -4, .1f, 1.62f, 1.05f, 1.2f, .8f, 1, 160, 170, 184, 184, 214, 204, 100, 150, 20, 40, -40, -20, 160, 184, 200, 150, 40, -10),
                ["point"] = P(14, -8, .1f, 1.62f, 1.05f, 1.1f, 1.2f, 1, 150, 112, 192, 188, 226, 244, 34, 70, -20, 18, -56, -92, 90, 188, 240, 88, 36, -90), ["bow"] = P(34, 30, .1f, 1.55f, 1.05f, 1.3f, .9f, 1, 232, 262, 214, 232, 196, 206, -36, -70, -20, -44, -4, -20, 262, 236, 208, -72, -46, -22), ["gift"] = P(16, 14, .08f, 1.6f, 1.2f, 1.5f, .7f, 1, 186, 172, 204, 190, 226, 212, 20, 52, -14, 14, -44, -28, 164, 184, 204, 70, 26, -10) };
            // the rays: which cloth, where on the hip, its angle, its curl, its length
            static readonly (string n, float x, float a, float c, float L)[] Robe = { ("dusk_", .2f, 16, 34, 4.6f), ("dusk_", -.18f, -8, 6, 4.2f), ("dusk_", .02f, 4, 22, 4.9f), ("ray_", .24f, 26, 42, 4.4f), ("ray_", -.24f, -16, -6, 3.9f), ("silk_", .14f, 12, 30, 5), ("silk_", -.12f, -6, 10, 4.7f), ("ray_", .07f, 6, 24, 5.1f), ("ray_", -.07f, -2, 14, 5.3f) };
            static readonly string[] Kinds = { "g", "d", "w" };

            public readonly Rig rig; readonly Transform root; readonly Transform[] part = new Transform[38]; readonly SpriteRenderer[] ink = new SpriteRenderer[38]; readonly Cloth[] arm = new Cloth[6], robe = new Cloth[9]; readonly float[] now = new float[26]; float[] to; readonly Vector3[] palm = new Vector3[6], wrist = new Vector3[6]; readonly bool ready; float age = U.Rand(0, 9), at; char worn = 'g';
            public float bodyA = 1, ring = 1; public bool falls; public string pose; public Transform node; public bool on, pale, flash, fresh = true; public float ground, ext = 1, flare, lid = 1, look, glow, spin; public int crack = 1; public char form = 'g'; public Color tint = Color.white; public readonly Vector3?[] reach = new Vector3?[6]; public readonly bool[] holds = new bool[6];
            public Doll(Rig r)
            {
                rig = r; if (r == null || r.root.childCount < 38) return; root = r.root; for (int k = 0; k < 38; k++) { part[k] = root.GetChild(k); ink[k] = part[k].GetComponent<SpriteRenderer>(); ink[k].sortingOrder = k * 10; } for (int i = 0; i < 9; i++) robe[i] = new Cloth(root, A + Robe[i].n + "g", 19, 201 + i); for (int i = 0; i < 6; i++) arm[i] = new Cloth(root, A + "arm_g", 15, HandK(i) * 10 + 5); ready = true; to = Poses["rest"]; Take("rest", true);
            }
            static int HandK(int i) => i > 2 ? 18 + 5 - i : 26 + 2 - i;
            public void Take(string p, bool snap = false) { pose = p; to = Poses[p]; if (snap) Array.Copy(to, now, 26); }
            public void Step(float dt, float rate) { float k = 1 - Mathf.Exp(-dt * rate); for (int i = 0; i < 26; i++) now[i] += (to[i] - now[i]) * k; }
            public Vector3 PalmW(int i) => palm[i]; public Vector2 Palm(int i) => new Vector2(palm[i].x * 32, -palm[i].y * 32); public Vector2 Hand(int i) => new Vector2(wrist[i].x * 32, -wrist[i].y * 32);
            static Vector2 Dir(float deg) { deg *= Mathf.Deg2Rad; return new Vector2(Mathf.Cos(deg), Mathf.Sin(deg)); }
            void Put(int k, Vector2 p, float deg, float X = 1, float Y = 1) { var t = part[k]; t.localPosition = p; t.localRotation = Quaternion.Euler(0, 0, deg); t.localScale = new Vector3(X, Y, 1); }
            void Show(int k, bool vis, float a = 1) { var r = ink[k]; if (r.enabled != vis) r.enabled = vis; if (vis) r.color = new Color(tint.r, tint.g, tint.b, tint.a * a * (k is >= 1 and <= 17 ? 1 : bodyA)); }
            void Dress(char f)
            {
                worn = f; void Set(int k, string n) => ink[k].sprite = Art.Get(A + n + f); Set(1, "hoop_"); for (int k = 0; k < 16; k++) Set(2 + k, k % 2 == 0 ? "pin_" : "pinb_"); Set(21, "collar_"); Set(22, "skirt_"); Set(23, "torso_"); Set(24, "heart_"); Set(29, "cap_"); Set(30, "cap_");
            }
            public void Draw(float dt)
            {
                if (!ready) return; age += dt; float t = age; if (form != worn) Dress(form); float tl = now[0] + spin + Mathf.Sin(t * .9f) * 1.2f, gy = root.InverseTransformPoint(new Vector3(0, ground)).y; Vector2 At(float X, float Y) { var d = Dir(tl); return new Vector2(X * d.x - Y * d.y, X * d.y + Y * d.x); }
                // ---- the halo keeps its own balance, a little behind every movement
                var hp = At(now[2], now[3]) + new Vector2(0, Mathf.Sin(t * 1.3f) * .05f); float hr = now[4] * (1 + flare * .06f), turn = pose == "wheel" ? spin : t * 5; at = Mathf.LerpAngle(at, turn, 1); Put(0, At(0, .6f), t * 4, .8f + flare * .25f, .8f + flare * .25f); Show(0, glow > .01f, glow); Put(1, hp, at, hr, hr); Show(1, true, Mathf.Clamp01(ring * 2.2f - 1.2f)); float push = Mathf.Max(0, ext - 1) * .5f;
                for (int i = 0; i < 16; i++) { float a = i * 22.5f + 6 + at, e = Mathf.Clamp(ext, .1f, 1); var d = Dir(a + 90); float pk = ring >= 1 ? 1 : Mathf.Clamp01(ring * 17 - (i * 7 % 16)); var off = pk >= 1 ? Vector2.zero : falls ? new Vector2(d.x * .5f, -1) * (1 - pk) * (1 - pk) * 9 : d * (1 - pk) * (1 - pk) * 7; Put(2 + i, hp + d * 1.1f * hr + off, a, Mathf.Lerp(.6f, 1, e), e + push + (form == 'w' ? .05f * Mathf.Sin(t * 13 + i * 2.3f) : 0)); Show(2 + i, ext > .12f && pk > 0, Mathf.Clamp01(pk * 3)); }
                // ---- arms
                for (int i = 0; i < 6; i++)
                {
                    bool back = i > 2; int k = i % 3, s = back ? 1 : -1; var sh = At(s * (.36f - k * .04f), .36f - k * .27f); float sway = Mathf.Sin(t * 1.4f + i * 1.1f) * 3 * (pose is "wheel" or "dive" ? 0 : 1), a = now[8 + i * 2] + tl + sway, b = now[9 + i * 2] + tl + sway * 1.6f, hd = now[20 + i] + tl + sway * 2, L1 = .98f * now[7], L2 = .97f * now[7];
                    if (reach[i] is Vector3 want) { Vector2 q = root.InverseTransformPoint(want); var dv = q - sh; float full = dv.magnitude, d = Mathf.Clamp(full - .36f, .5f, 1.92f), an = Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg, c = Mathf.Acos(Mathf.Clamp((L1 * L1 + d * d - L2 * L2) / (2 * L1 * d), -1, 1)) * Mathf.Rad2Deg * (dv.x < 0 ? 1 : -1); a = an + c; var e0 = Dir(a) * L1; var r0 = Dir(an) * d - e0; b = Mathf.Atan2(r0.y, r0.x) * Mathf.Rad2Deg; hd = an; }
                    var e = sh + Dir(a) * L1; var w = e + Dir(b) * L2; float lo = gy + (holds[i] ? .5f : .22f); if (w.y < lo && pose != "wheel") { w.y = lo; if (e.y < gy + .3f) e.y = gy + .3f; } const float Q = .32f; Vector2 p1 = Vector2.Lerp(sh, e, 1 - Q), p2 = Vector2.Lerp(e, w, Q); var c_ = arm[i]; for (int j = 0; j < 15; j++) { Vector2 q; if (j < 4) q = Vector2.Lerp(sh, p1, j / 4f); else if (j < 11) { float u = (j - 4) / 6f; q = p1 * (1 - u) * (1 - u) + e * 2 * u * (1 - u) + p2 * u * u; } else q = Vector2.Lerp(p2, w, (j - 10) / 4f); c_.p[j] = root.TransformPoint(q); }
                    c_.Wear(A + "arm_" + form, flash); c_.Draw(tint.A(tint.a * bodyA), back ? -1 : 1); int hk = HandK(i); Put(hk, w, hd, 1, s); ink[hk].sprite = Art.Get(A + (holds[i] ? "hold_" : "hand_") + form); Show(hk, true); var hd_ = Dir(hd); wrist[i] = root.TransformPoint(w); palm[i] = root.TransformPoint(w + hd_ * .34f + new Vector2(-hd_.y, hd_.x) * .17f * s);
                }
                // ---- the robe: each ray leans where the body leans and is late for everything
                float tuck = pose == "wheel" ? 1 : 0; for (int i = 0; i < 9; i++)
                {
                    var q = Robe[i]; var c = robe[i]; int n = c.p.Length; float seg = q.L * (1 - tuck * .45f) / (n - 1), fan = now[5], cu = now[6]; Vector2 prev = tuck > 0 ? Vector2.zero : At(q.x, -1); if (fresh) c.p[0] = root.TransformPoint(prev); Vector3 wp = root.TransformPoint(prev); c.p[0] = wp; float lay = ground + .05f + i * .035f, sd = root.TransformVector(Dir(-90 + tl * .5f + q.a * Mathf.Max(1, fan) + q.c * Mathf.Max(.4f, cu) * .5f)).x < 0 ? -1 : 1; for (int j = 1; j < n; j++)
                    {
                        float u = j / (n - 1f), ang = -90 + (tuck > 0 ? 0 : tl) + q.a * fan + q.c * cu * Mathf.Pow(u, 1.4f) + Mathf.Sin(u * 5 - t * 1.7f + i * 1.3f) * (4 + 5 * u); Vector3 d = root.TransformVector(Dir(ang)); d.z = 0; d = d.normalized * seg; if (tuck > 0) d *= .25f; Vector3 aim = c.p[j - 1] + d; if (fresh) c.p[j] = aim; else c.p[j] = Vector3.Lerp(c.p[j], aim, 1 - Mathf.Exp(-dt * Mathf.Lerp(30, 7, u) * (tuck > 0 ? .5f : 1)));
                        var v = c.p[j] - c.p[j - 1]; float m = v.magnitude; if (m > 1e-4f) c.p[j] = c.p[j - 1] + v / m * Mathf.Clamp(m, seg * .9f, seg * 1.12f); if (c.p[j].y < lay) { float dy = Mathf.Min(seg, Mathf.Max(0, c.p[j - 1].y - lay)); c.p[j] = new Vector3(c.p[j - 1].x + sd * Mathf.Sqrt(seg * seg - dy * dy), c.p[j - 1].y - dy, 0); } c.p[j].z = 0;
                    } for (int z = 0; z < 2; z++) for (int j = 1; j < n - 1; j++) c.p[j] = Vector3.Lerp(c.p[j], (c.p[j - 1] + c.p[j + 1]) / 2, .45f); c.Wear(A + q.n + form, flash); c.Draw(tint.A(tint.a * bodyA));
                } fresh = false;
                // ---- the body, and the mask, which bows but never frowns
                var hip = At(0, -.86f); float room = Mathf.Clamp((hip.y - gy) / 2.5f, .3f, 1) * (1 - tuck * .62f), br = 1 + Mathf.Sin(t * 1.6f) * .012f; Put(21, At(-.02f, .66f), tl + now[1] * .5f); Put(22, hip, tl * (room < .8f && tuck == 0 ? .4f : 1) + 4 * now[6], 1 + (1 - room) * .35f * (1 - tuck), room); Put(23, Vector2.zero, tl, br, 1); Put(24, At(-.03f, .12f), tl, 1 + flare * .12f, 1 + flare * .12f); Put(25, At(-.03f, .12f), tl); Put(29, At(-.38f, .42f), tl, -1); Put(30, At(.38f, .42f), tl);
                for (int k = 21; k <= 24; k++) Show(k, true); Show(25, crack > 1, .8f + .2f * Mathf.Sin(t * 6)); Show(29, true); Show(30, true); var m_ = At(-.05f, .76f); float mr = tl + now[1] - look * 5; for (int k = 31; k < 38; k++) Put(k, m_, mr); bool shut = lid < .12f; float bl = Mathf.Max(.15f, lid), up = -.4f * (1 - bl); for (int k = 34; k <= 36; k++) { Put(k, m_ + Dir(mr - 90) * up, mr, 1, bl); }
                Show(31, true); Show(32, crack == 2, .85f + .15f * Mathf.Sin(t * 5)); Show(33, crack > 2, .8f + .2f * Mathf.Sin(t * 9)); Show(34, !shut); Show(35, !shut && crack < 3); Show(36, !shut && crack > 2); Show(37, shut);
            }
        }
    }
}
