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
        bool dawned; int dawns, safe = -1; float safeK, live; const float ColW = 128;

        readonly SpriteRenderer[] pillars; readonly SpriteRenderer night, warm, warmB, warmG, sunrise, calm; readonly LineRenderer coilL; readonly LineRenderer[] tails = new LineRenderer[3]; readonly List<Vector3> trail = new List<Vector3>(); readonly List<GameObject> own = new List<GameObject>(); readonly Light2D lamp; bool molt; float blink = 2, renderA;

        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float HoverY => Max(arena.y + 100, GY - 240); float FloorCy => GY - h / 2; float ClampX(float X, float m = 60) => Clamp(X, L0 + m, L1 - m); float Delay => phase >= 3 ? D3 : D1; int Side => bead.cx < cx ? 1 : -1;

        public FirstBead(Game g, Marker m) : base(g, m, new BossCfg { id = "firstbead", music = "boss_firstbead", w = 108, h = 140, air = true, noPhysics = true, glints = 0, phases = new[] { .68f, .34f }, introTime = 3.4f, stagger = 110, staggerWindow = 3, staggerTime = 1.5f, warn = Palette.Css("#ffecbe") })
        {
            if (dead) return; y = HoverY - h / 2; py = y; axis = cx; trigger = new Box(cx - 430, arena.y, 860, arena.h);
            for (int i = 0; i < 6; i++) sats.Add(new Sat { i = i, r = Own("shot/firstbead_bead" + i, Art.Actor + 3) }); doll = new Doll(rig) { ground = -GY / 32 }; doll.Take("sleep", true); for (int i = 0; i < 4; i++) { var n = Kit.Node("voice", g.actors); own.Add(n.gameObject); voices[i] = new Doll(new Rig(n, "boss/firstbead", Art.Actor - 2)) { ground = -GY / 32, node = n, pale = true }; n.gameObject.SetActive(false); }
            night = Own("fx/white", -7, false); night.color = Dark.A(0); sunrise = Own("fx/soft", -6, false); warm = Own("fx/soft", -6, false); warmB = Own("fx/soft", -6, false); warmG = Own("fx/soft", -6, false); foreach (var s in new[] { sunrise, warm, warmB, warmG }) s.color = Color.clear;
            pillars = new SpriteRenderer[Mathf.FloorToInt(arena.w / ColW)]; for (int i = 0; i < pillars.Length; i++) { pillars[i] = Own(A + "pillar", Art.Actor + 7, false); pillars[i].enabled = false; } calm = Own(A + "pillar", Art.Actor - 3, false); calm.enabled = false;
            coilL = Line("yarn", .3f, Art.Actor + 5); coilL.positionCount = 44; coilL.enabled = false; for (int i = 0; i < 3; i++) { tails[i] = Line("yarn", .34f, Art.Actor - 1); tails[i].enabled = false; }
            lamp = Art.Lamp(tr, Light, .5f, 7, Vector2.up * MidY); UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
        }
        SpriteRenderer Own(string art, int order, bool lit = true) { var s = Art.Put(g.actors, art, order, U.W(cx, cy), 1, 0, lit); own.Add(s.gameObject); return s; }
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        LineRenderer Line(string n, float W, int order)
        {
            var t = Art.Tex(A + n); t.wrapModeU = TextureWrapMode.Repeat; if (!mats.TryGetValue(n, out var m) || !m || m.mainTexture != t) mats[n] = m = new Material(Art.Unlit) { mainTexture = t };
            var l = Art.Thread(g.actors, W, order); l.sharedMaterial = m; l.widthMultiplier = W; l.textureScale = new Vector2(t.height / (float)t.width / W, 1); own.Add(l.gameObject); return l;
        }
        void Kill(Component c) { if (!c) return; own.Remove(c.gameObject); Kit.Kill(c.gameObject); }
        public override void Gone() { foreach (var o in own) if (o) Kit.Kill(o); own.Clear(); peals.Clear(); gates.Clear(); whips.Clear(); }

        // ================================================================= every frame
        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = 1 - Mathf.Exp(-dt * 12); ext += (extT - ext) * k; open += (openT - open) * k; flare += (flareT - flare) * k; eyes += (eyesT - eyes) * Min(1, dt * 6); dark += (darkT - dark) * Min(1, dt * 1.5f); spin += spinV * dt; if (spinV == 0) spin = 0;
            if (stunned && doll.pose != "open") Take("open"); doll.Step(dt, mode == "dormant" ? 3 : strike != 0 ? 24 : 12); foreach (var v in voices) if (v.on) v.Step(dt, 16);
            foreach (var s in sats) { s.flash -= dt; if (s.gone) continue; s.grow = Min(1, s.grow + dt * 1.6f); if (s.free) { s.x += (s.fx - s.x) * Min(1, dt * 9); s.y += (s.fy - s.y) * Min(1, dt * 9); } else { var q = doll.Palm(s.i); s.x = q.x; s.y = q.y; } }
            for (int i = whips.Count - 1; i >= 0; i--) if ((whips[i].t += dt) > WhipT) { foreach (var l in whips[i].l) Kill(l); whips.RemoveAt(i); } if (live > 0) live -= dt; if (mode == "dying") { dawnK = Min(1, dawnK + dt * .6f); float k2 = U.Damp(1.8f, dt); x += (Clamp(bead.cx + (cx < bead.cx ? -118 : 118), L0 + w / 2, L1 - w / 2) - cx) * k2; y += (GY - 122 - cy) * k2; }
        }
        protected override void Think(float dt)
        {
            hist.Add(new Beat { x = cx, y = cy, s = strike, ax = axis, spin = spin, f = facing, pose = doll.pose }); if (hist.Count > 90) hist.RemoveAt(0); for (int i = 0; i < late.Count; i++) { var q = late[i]; if ((q.t -= dt) > 0) continue; late.RemoveAt(i--); q.fn(); }
            for (int i = peals.Count - 1; i >= 0; i--) { var q = peals[i]; q.r += PealV * dt; if ((q.life -= dt) <= 0) { Kill(q.l); Kill(q.l2); peals.RemoveAt(i); } } for (int i = gates.Count - 1; i >= 0; i--) if ((gates[i].t -= dt) <= 0) { Kill(gates[i].r); gates.RemoveAt(i); }
            if (chorus != null) foreach (var v in chorus) { v.x += (v.tx - v.x) * Min(1, dt * 7); v.y += (v.ty - v.y) * Min(1, dt * 7); v.flash -= dt; } if (strike != 0) { trail.Insert(0, new Vector3(cx, cy, 0)); if (trail.Count > 17) trail.RemoveAt(17); } else if (trail.Count > 0) { trail.RemoveAt(trail.Count - 1); if (trail.Count > 0) trail.RemoveAt(trail.Count - 1); }
            if (strike == 1) hits.Add(new Box(cx - 58, cy - 26, 116, 60)); ghostWas = ghostAt; bool had = ghostOn; if (ghostOn = Memory(out var e)) { ghostIs = e; ghostAt = new Vector2(e.x, e.y); ghostHit = e.s != 0 && phase >= e.s ? e.s : 0; if (!had) ghostWas = ghostAt; if (ghostHit > 0) hits.Add(e.pose == "dive" ? new Box(e.x - 62, e.y - 32, 124, 64) : Round(e.x, e.y)); } else ghostHit = 0;
            // a peal strikes wherever it crosses Bead, except in its gap
            foreach (var q in peals) { float dx = bead.cx - q.x, dy = bead.cy - q.y, d = Hypot(dx, dy); if (Abs(d - q.r) > 18) continue; float a = Atan2(dy, dx); if (Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, q.gap * Mathf.Rad2Deg)) * Mathf.Deg2Rad < q.gw / 2) continue; hits.Add(new Box(bead.cx - 2, bead.cy - 2, 4, 4)); }
            if (Rnd() < .3f) fx.Spark(cx + Rand(-50, 50), cy + Rand(-50, 50), 1, phase >= 3 ? Color.white : Gold, 60, -1.57f, .8f, .08f, .8f);
        }
        static Box Round(float X, float Y) => new Box(X - R * .8f, Y - R * .8f, R * 1.6f, R * 1.6f); 
        /// Mask, breast and hips, and the silk below them; in a roll, the wheel. Arms, halo and rays are only light and pins.
        protected override IEnumerable<Box> Shape() { if (doll == null || rig == null) { yield return Round(cx, cy); yield break; } if (doll.pose == "wheel") { yield return Round(cx, cy); yield break; } yield return Lump("mask", 0, .42f, 36, 44); foreach (var q in Limb("torso_g", 0, .5f, 0, -1.05f, 17)) yield return q; foreach (var q in Limb("skirt_g", 0, -.3f, 0, -1.9f, 19)) if (q.y + 8 < GY) yield return q; }
        protected override bool Solid => !stunned && openT < .5f;
        /// Where it was a beat ago, or that place seen in a mirror stood on Bead.
        bool Memory(out Beat e) { e = default; if (hist.Count < 2) return false; e = hist[(int)Max(0, hist.Count - 1 - Mathf.Round(Delay / speedMul * 60))]; if (phase >= 3) { e.x = 2 * e.ax - e.x; e.f = -e.f; } e.x = Clamp(e.x, L0 + R, L1 - R); return true; }
        /// Do it now; from `from` on the Echo does it again a beat later, in the same place or, in the dark, from the other side. `mark` chalks the answer.
        void Answer(Action<Map> fn, int from = 2, Action<Map, float> mark = null) { fn?.Invoke(default); if (phase < from) return; var M = new Map { echo = true, mir = phase >= 3, a = axis }; mark?.Invoke(M, Delay); if (fn != null) late.Add(new Late { t = Delay / speedMul, fn = () => fn(M) }); }

        // ================================================================= waking, changing, going out
        void Take(string p) => doll.Take(p);
        protected override void Idle(float dt) { extT = .3f; eyesT = 0; y = HoverY - h / 2 + Sin(anim * 1.2f) * 5; }
        protected override void OnStart() => fx.Text(cx, cy - 165, "Little bead. I was round before anything was strung.", Light, 14);
        int rung; protected override void IntroUpdate(float dt, float t)
        {
            eyesT = t > 1.3f ? 1 : 0; extT = t > 1.2f ? 1.2f : .3f; if (t > .6f && doll.pose == "sleep") Take("bell"); if (rung == 0 && t > 1.6f) { rung = 1; Take("sun"); flareT = 1; fx.Ring(cx, cy, 40, 460, 1, Light); Shake(5, .6f); Sfx("bell"); g.cam.Punch(.5f); } if (rung == 1 && t > 2.4f) { rung = 2; Take("rest"); extT = 1; flareT = 0; fx.Ring(cx, cy, 40, 380, .9f, Ghost); Sfx("bell", .8f, 1.12f); }
        }
        protected override void OnInterrupt()
        {
            late.Clear(); strike = 0; charge = spinV = coil = 0; chorus = null; safe = -1; flareT = openT = 0; extT = 1; eyesT = 1; Take("rest"); foreach (var s in sats) { s.free = false; if (s.gone) { s.gone = false; s.grow = 0; } } darkT = phase >= 3 ? .85f : 0; noStagger = molt = false; if (mode == "fight") hittable = true;
        }
        protected override void OnRecover() { openT = 0; Take("rest"); }
        protected override void OnPhase(int n) { Interrupt(Shift(n)); if (n == 3) Chain("dawn"); }
        void Silence() { foreach (var q in peals) { Kill(q.l); Kill(q.l2); } peals.Clear(); foreach (var q in gates) Kill(q.r); gates.Clear(); foreach (var e in g.ents) if (e is Shot s && !s.friendly) s.dead = true; }
        IEnumerator Shift(int n)
        {
            noStagger = molt = true; hittable = false; Silence(); Take("bell"); extT = 1.1f; flareT = 1; yield return Glide(bead.cx + Side * 220, HoverY, .7f); FacePlayer(); Take("sun"); extT = 1.5f;
            Sfx("bossRoar"); Shake(8, 1); fx.Ring(cx, cy, 40, 560, 1.2f, Light); g.cam.Punch(.8f); fx.Text(cx, cy - 165, n == 2 ? "You roll as I once rolled. Listen: I answer myself." : "Come, then. Back before the light was made.", Light, 15); speedMul *= 1.05f; Squash(1.2f, .84f);
            molt = false; if (n == 2) { fx.Bits(cx, cy, 30, Haze, 380, 0, TAU, .24f, 1); Sfx("glassHit"); } else { darkT = .85f; g.hud.Flash(Dark.A(.8f), .6f); fx.Bits(cx, cy, 34, Light, 420, 0, TAU, .24f, 1); Sfx("crystalBreak"); }
            yield return 1.3f; flareT = 0; extT = 1; Take("rest"); hist.Clear(); hittable = true; noStagger = false; yield return .3f;
        }
        protected override void OnDeath() { OnInterrupt(); Silence(); darkT = 0; eyesT = 0; extT = 1.6f; flareT = 1; Take("gift"); FacePlayer(); hittable = false; hist.Clear(); ghostOn = false; fx.Text(cx, cy - 165, "…how bright you are.", Light, 16); Sfx("bell", 1.2f, .7f); }
        protected override void OnFinish() { fx.Ring(cx, cy, 30, 700, 1.6f, Light); own.Remove(sunrise.gameObject); g.Add(new Morning(g, sunrise, echo)); g.Ending("C"); }
        /// The light it leaves behind: the first morning the deep world has had. It stays until the tale is told, or fades from a dream.
        class Morning : Ent { readonly SpriteRenderer s; readonly bool brief; public Morning(Game g, SpriteRenderer s, bool brief) : base(g, 0, 0, 1, 1, "morning") { this.s = s; this.brief = brief; } public override void Step(float dt) { if (brief && s) { s.color = s.color.A(s.color.a - dt * .5f); if (s.color.a <= 0) dead = true; } } public override void Gone() { if (s) Kit.Kill(s.gameObject); } }
        protected override void OnHurt(float dmg, string src) { if (chorus != null && mode == "fight" && !stunned && (chorusDmg += dmg) >= 40) Interrupt(Found()); }
        /// The true voice was picked out: the echoes shatter and it reels.
        IEnumerator Found() { fx.Text(cx, cy - 165, "There you are.", Light, 13); Sfx("crystalBreak"); for (int i = 1; i < 4; i++) fx.Bits(shown[i].x, shown[i].y, 16, Haze, 260); yield return Staggered(); } readonly Vector2[] shown = new Vector2[4];

        // ================================================================= choosing
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("lash", () => On(Lash()), d < 300 ? 3.2f : .8f); yield return new Attack("dash", () => On(Dash()), 2); yield return new Attack("volley", () => On(Volley()), d > 260 ? 2.4f : 1.2f); yield return new Attack("peal", () => On(Toll()), 1.8f); yield return new Attack("pound", () => On(Pound()), 2);
            yield return new Attack("comet", () => On(Comet()), 2.2f, () => phase >= 2); yield return new Attack("chorus", () => On(Chorus()), 1.6f, () => phase >= 2); yield return new Attack("dawn", () => On(Dawn()), .9f, () => phase >= 3);
        }
        IEnumerator On(IEnumerator move) { axis = bead.cx; eyesT = 1; yield return move; }
        IEnumerator Glide(float X, float Y, float t = .5f, string ease = "inout", float low = 70) => GlideTo(Clamp(X, L0 + w / 2 + 8, L1 - w / 2 - 8) - w / 2, Clamp(Y, arena.y + h / 2, GY - low) - h / 2, t, ease);
        IEnumerator Rest(float t) { openT = 1; extT = .5f; Take("open"); yield return t; openT = 0; extT = 1; Take("rest"); yield return .15f; }

        // ---- 1. Bonk Lash: Bead's own whip, spun from light instead of thread. Low along the floor, then high over the top
        IEnumerator Lash()
        {
            Take("wind"); yield return Glide(bead.cx + Side * 175, GY - 106, .45f, "out"); FacePlayer(); int f = facing; extT = 1.15f; tele = .45f; coil = 1; Sfx("rustle"); var r1 = new Box(f > 0 ? cx + 20 : cx - 290, GY - 62, 270, 62); Warn(r1.x, r1.y, r1.w, r1.h, .45f); yield return .45f;
            Take("low"); coil = 0; Answer(M => { var q = M.B(r1); Zone(q.x, q.y, q.w, q.h, .14f); Crack(q, false, M, (int)M.V(f)); fx.Spark(q.cx, GY - 6, 8, M.echo ? Ghost : Gold, 260, -1.57f, 1.4f); }, 2, (M, d) => { var q = M.B(r1); Warn(q.x, q.y, q.w, q.h, d, Ghost); }); yield return .2f;
            FacePlayer(); int f2 = facing; var r2 = new Box(f2 > 0 ? cx : cx - 190, GY - 330, 190, 268); float w2 = phase >= 2 ? .8f : .42f; Take("crouch"); flareT = 1; tele = w2; coil = 1; Warn(r2.x, r2.y, r2.w, r2.h, w2); yield return w2;
            Take("high"); flareT = 0; coil = 0; Zone(r2.x, r2.y, r2.w, r2.h, .14f); Crack(r2, true, default, f2); Shake(4, .15f); if (phase >= 2 && bead.cy < GY - 90) { yield return .2f; Chain("pound"); yield break; }
            yield return .2f; yield return Rest(.75f);
        }
        void Crack(Box r, bool up, Map M, int dir) { var q = new Whip { r = r, up = up, echo = M.echo, dir = dir, ox = M.X(doll.Hand(up ? 0 : 1).x), oy = doll.Hand(up ? 0 : 1).y, l = new LineRenderer[3] }; for (int i = 0; i < 3; i++) { q.l[i] = Line("yarn", .42f - i * .08f, Art.Actor + 6 - i); q.l[i].positionCount = 22; } whips.Add(q); Sfx("whip", M.echo ? .7f : 1, M.echo ? 1.15f : 1); }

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
            for (int i = 0; i < ready.Count; i++) { var s = ready[i]; float a = a0 + facing * (i - (ready.Count - 1) / 2f) * .42f; s.free = true; s.fx = cx + Cos(a) * 80; s.fy = cy - 4 + Sin(a) * 80; s.flash = .5f; } yield return .5f; flareT = 0;
            for (int i = 0; i < ready.Count; i++)
            {
                var s = ready[i]; s.flash = .4f; var q = WarnLine(s.x, s.y, bead.cx, bead.cy, 22, .36f); Vector2 aim = Vector2.right; for (float t = 0; t < .36f; t += F) { if (t < .22f) aim = new Vector2(bead.cx - s.x, bead.cy - s.y).normalized; q.a = new Vector2(s.x, s.y); q.b = q.a + aim * 520; yield return null; }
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
                Answer(M => Ring(M.X(ox), oy, M.X(at), gy, M.echo), 1); Shake(4, .25f); Squash(1.12f, .9f); yield return gap - .45f;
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

        // ---- 8. First Light: the dawn it was waiting for, in every column of the hall but one, and that one moves
        IEnumerator Dawn()
        {
            noStagger = true; int n = pillars.Length; float x0 = L0 + (arena.w - n * ColW) / 2; int Col(float X) => (int)Clamp(Mathf.Floor((X - x0) / ColW), 0, n - 1); yield return Glide(bead.cx, Max(arena.y + 110, GY - 306), .8f); if (!dawned) { fx.Text(cx, cy - 165, "Before the Strand there was only this. The first light.", Light, 15); dawned = true; }
            Take("bell"); extT = 1.5f; flareT = 1; tele = .8f; Sfx("charge"); Shake(5, 1.2f); darkT = .35f; yield return .8f; Take("sun"); int at = Col(bead.cx); var shifts = dawns++ > 0 ? new[] { 1, 2, 2 } : new[] { 1, 2, 1, 2 };
            foreach (int s in shifts)
            {
                int dir = Pick(-1, 1); if (at + dir * s < 1 || at + dir * s > n - 2) dir = -dir; at = (int)Clamp(at + dir * s, 1, n - 2); safe = at; safeK = 0; for (int i = 0; i < n; i++) if (i != at) Warn(x0 + i * ColW + 6, arena.y, ColW - 12, GY - arena.y, 1.05f); Sfx("warn"); for (float t = 0; t < 1.05f; t += F) { safeK = t / 1.05f; yield return null; }
                for (int i = 0; i < n; i++) { pillars[i].enabled = i != at; pillars[i].transform.localPosition = U.W(x0 + (i + .5f) * ColW, (arena.y + GY) / 2); if (i != at) Zone(x0 + i * ColW + 6, arena.y, ColW - 12, GY - arena.y, .35f); } live = .42f; safe = -1; Sfx("howl"); Shake(8, .3f); g.hud.Flash(Light.A(.22f), .2f); yield return .42f;
            }
            flareT = 0; darkT = .85f; Take("spear"); extT = 1; yield return Glide(cx, FloorCy, .45f, "in"); Take("land"); Sfx("slam"); Shake(9, .4f); fx.Dust(cx, GY, 14, look.dust, 240); Squash(1.12f, .9f); noStagger = false; yield return .2f; yield return Rest(1.7f); yield return Glide(cx, HoverY, .6f);
        }

        // ================================================================= the puppet
        public override void Render(float a, float dt) { renderA = a; base.Render(a, dt); }
        protected override void Draw(float dt)
        {
            if (rig == null || doll == null) return; bool fight = mode == "fight", dying = mode == "dying"; float t = anim; var c = Vector3.up * MidY; float bob = fight && strike == 0 && !stunned ? Sin(t * 1.6f) * 3 / 32 : 0; rig.root.localPosition = c + Vector3.up * bob; var mid = rig.root.position;
            blink -= dt; if (blink < -.12f) blink = U.Rand(1.6f, 5); if (!molt) doll.form = "gdw"[Mathf.Clamp(phase, 1, 3) - 1]; doll.crack = dying ? 3 : phase; bool shut = stunned || eyes < .25f; doll.lid = shut ? 0 : blink < 0 ? .15f : Mathf.Lerp(eyes, .5f, open); doll.look = Clamp((cy - bead.cy) / 260, -1, 1); doll.ext = ext * (1 + (tele > 0 ? .08f : 0)); doll.flare = flare; doll.glow = (mode == "dormant" ? .1f : .3f + flare * .45f + (phase >= 3 ? .2f : 0)) * (1 - open * .6f); doll.spin = -spin * 57.3f * (rig.root.lossyScale.x < 0 ? -1 : 1); doll.tint = chorus != null ? new Color(.84f, .87f, 1) : Color.Lerp(Color.white, new Color(.86f, .8f, .88f), open); doll.flash = flashT > 0;
            foreach (var s in sats) { doll.reach[s.i] = s.free ? U.W(s.x, s.y) : (Vector3?)null; doll.holds[s.i] = !s.gone; } doll.Draw(dt); if (lamp) { lamp.intensity = (.85f + flare * .6f + (phase >= 3 ? .3f : 0)) * (1 - open * .5f); lamp.color = charge > 0 ? Pink : Light; }

            // ---- the six, in its hands
            foreach (var s in sats) { s.r.enabled = !s.gone && s.grow > .08f; if (!s.r.enabled) continue; s.r.transform.position = s.free ? U.W(s.x, s.y) : doll.PalmW(s.i); s.r.transform.localScale = Vector3.one * .8f * s.grow * (1 + (s.flash > 0 ? .25f + .12f * Sin(t * 40) : 0)); s.r.sortingOrder = s.free ? Art.Actor + 3 : Art.Actor + 2; s.r.color = dying ? Color.white.A(1 - dieT / 2.4f) : Color.white; }
            // ---- the Echo, and the other voices: the same figure, in chalk
            var ga = Vector2.Lerp(ghostWas, ghostAt, renderA); float gd = Hypot(ga.x - cx, ga.y - cy); void Pale(int i, float X, float Y, float a, string pose, int f, float sp) { var v = voices[i]; bool on = a > .02f; if (on != v.on) { v.on = on; v.node.gameObject.SetActive(on); if (on) { v.fresh = true; v.Take(pose, true); } } if (!on) return; v.Take(pose); v.node.position = U.W(X, Y); v.node.localScale = new Vector3(-f, 1, 1); v.form = 'g'; v.lid = 1; v.crack = 1; v.ext = pose == "wheel" ? .12f : 1; v.glow = 0; v.spin = -sp * 57.3f * -f; v.tint = new Color(.62f, .7f, 1, a); v.Draw(dt); shown[i] = new Vector2(X, Y); }
            Pale(0, ga.x, ga.y, fight && ghostOn && chorus == null ? Mathf.Clamp01((gd - 8) / 40) * (ghostHit > 0 ? .85f : phase >= 3 ? .6f : .4f) : 0, ghostIs.pose ?? "rest", ghostIs.f == 0 ? -1 : ghostIs.f, ghostIs.spin); int gi = 1; if (chorus != null) foreach (var v in chorus) if (!v.real && gi < 4) Pale(gi++, v.x, v.y, v.flash > 0 ? .9f : .62f, v.flash > 0 ? "point" : "rest", bead.cx < v.x ? -1 : 1, 0); for (; gi < 4; gi++) Pale(gi, 0, 0, 0, "rest", -1, 0);
            // ---- yarn spun from light: coiling before a lash, trailing after a roll
            coilL.enabled = coil > 0 && fight; if (coilL.enabled) { float k = Mathf.Clamp01(1 - tele / .5f); var loop = (doll.PalmW(0) + doll.PalmW(3)) / 2 + Vector3.up * .3f; for (int i = 0; i < 44; i++) { float u = i / 43f, a = u * TAU * 1.9f + t * 13 * -facing, r = Mathf.Lerp(1.7f, 1.15f, k) * (.75f + .25f * u); coilL.SetPosition(i, loop + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .5f, 0)); } coilL.startColor = Gold.A(.2f); coilL.endColor = Light; }
            for (int i = 0; i < 3; i++) { var l = tails[i]; l.enabled = trail.Count > 2; if (!l.enabled) continue; l.positionCount = trail.Count; for (int k = 0; k < trail.Count; k++) { var p = trail[k]; float u = k / 16f; bool down = strike == 2 && charge <= 0; float s = (i - 1) * 34 * (1 - u * .5f) + Mathf.Sin(t * 26 + k * .8f + i * 2) * 7 * u; l.SetPosition(k, U.W(p.x + (down ? s : 0), p.y + (down ? 0 : s))); } l.startColor = (charge > 0 ? Pink : Light); l.endColor = l.startColor.A(0); }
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
            var cam = g.cam.cam.transform.position; night.enabled = dark > .01f; if (night.enabled) { night.transform.position = new Vector3(cam.x, cam.y, 0); night.transform.localScale = new Vector3(60, 40, 1); night.color = Dark.A(dark * .95f); } warm.transform.position = mid; warm.transform.localScale = Vector3.one * 11; warm.color = Gold.A(dark * .16f); warmB.transform.position = U.W(bead.cx, bead.cy); warmB.transform.localScale = Vector3.one * 5; warmB.color = Light.A(dark * .12f); warmG.transform.position = U.W(ga.x, ga.y); warmG.transform.localScale = Vector3.one * 5; warmG.color = Ghost.A(ghostOn ? dark * .16f : 0);
            for (int i = 0; i < pillars.Length; i++) if (pillars[i].enabled) { float k = live / .42f; if (live <= 0) { pillars[i].enabled = false; continue; } pillars[i].transform.localScale = new Vector3((ColW - 12) / 32 / 4 * (.6f + .5f * Mathf.Min(1, (1 - k) * 8)), (GY - arena.y) / 32 / 16, 1); pillars[i].color = Color.white.A(Mathf.Clamp01(k * 2.2f)); }
            calm.enabled = safe >= 0 && fight; if (calm.enabled) { float X = L0 + (arena.w - pillars.Length * ColW) / 2 + (safe + .5f) * ColW; calm.transform.position = U.W(X, (arena.y + GY) / 2); calm.transform.localScale = new Vector3(ColW / 32 / 4, (GY - arena.y) / 32 / 16, 1); calm.color = new Color(.45f, .62f, 1, .2f + .2f * safeK); }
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
                ["point"] = P(14, -8, .1f, 1.62f, 1.05f, 1.1f, 1.2f, 1, 150, 112, 192, 188, 226, 244, 34, 70, -20, 18, -56, -92, 90, 188, 240, 88, 36, -90), ["gift"] = P(16, 14, .08f, 1.6f, 1.2f, 1.5f, .7f, 1, 186, 172, 204, 190, 226, 212, 20, 52, -14, 14, -44, -28, 164, 184, 204, 70, 26, -10) };
            // the rays: which cloth, where on the hip, its angle, its curl, its length
            static readonly (string n, float x, float a, float c, float L)[] Robe = { ("dusk_", .2f, 16, 34, 4.6f), ("dusk_", -.18f, -8, 6, 4.2f), ("dusk_", .02f, 4, 22, 4.9f), ("ray_", .24f, 26, 42, 4.4f), ("ray_", -.24f, -16, -6, 3.9f), ("silk_", .14f, 12, 30, 5), ("silk_", -.12f, -6, 10, 4.7f), ("ray_", .07f, 6, 24, 5.1f), ("ray_", -.07f, -2, 14, 5.3f) };
            static readonly string[] Kinds = { "g", "d", "w" };

            public readonly Rig rig; readonly Transform root; readonly Transform[] part = new Transform[38]; readonly SpriteRenderer[] ink = new SpriteRenderer[38]; readonly Cloth[] arm = new Cloth[6], robe = new Cloth[9]; readonly float[] now = new float[26]; float[] to; readonly Vector3[] palm = new Vector3[6], wrist = new Vector3[6]; readonly bool ready; float age = U.Rand(0, 9), at; char worn = 'g';
            public string pose; public Transform node; public bool on, pale, flash, fresh = true; public float ground, ext = 1, flare, lid = 1, look, glow, spin; public int crack = 1; public char form = 'g'; public Color tint = Color.white; public readonly Vector3?[] reach = new Vector3?[6]; public readonly bool[] holds = new bool[6];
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
            void Show(int k, bool vis, float a = 1) { var r = ink[k]; if (r.enabled != vis) r.enabled = vis; if (vis) r.color = new Color(tint.r, tint.g, tint.b, tint.a * a); }
            void Dress(char f)
            {
                worn = f; void Set(int k, string n) => ink[k].sprite = Art.Get(A + n + f); Set(1, "hoop_"); for (int k = 0; k < 16; k++) Set(2 + k, k % 2 == 0 ? "pin_" : "pinb_"); Set(21, "collar_"); Set(22, "skirt_"); Set(23, "torso_"); Set(24, "heart_"); Set(29, "cap_"); Set(30, "cap_");
            }
            public void Draw(float dt)
            {
                if (!ready) return; age += dt; float t = age; if (form != worn) Dress(form); float tl = now[0] + spin + Mathf.Sin(t * .9f) * 1.2f, gy = root.InverseTransformPoint(new Vector3(0, ground)).y; Vector2 At(float X, float Y) { var d = Dir(tl); return new Vector2(X * d.x - Y * d.y, X * d.y + Y * d.x); }
                // ---- the halo keeps its own balance, a little behind every movement
                var hp = At(now[2], now[3]) + new Vector2(0, Mathf.Sin(t * 1.3f) * .05f); float hr = now[4] * (1 + flare * .06f), turn = pose == "wheel" ? spin : t * 5; at = Mathf.LerpAngle(at, turn, 1); Put(0, At(0, .6f), t * 4, .8f + flare * .25f, .8f + flare * .25f); Show(0, glow > .01f, glow); Put(1, hp, at, hr, hr); Show(1, true); float push = Mathf.Max(0, ext - 1) * .5f;
                for (int i = 0; i < 16; i++) { float a = i * 22.5f + 6 + at, e = Mathf.Clamp(ext, .1f, 1); var d = Dir(a + 90); Put(2 + i, hp + d * 1.1f * hr, a, Mathf.Lerp(.6f, 1, e), e + push + (form == 'w' ? .05f * Mathf.Sin(t * 13 + i * 2.3f) : 0)); Show(2 + i, ext > .12f); }
                // ---- arms
                for (int i = 0; i < 6; i++)
                {
                    bool back = i > 2; int k = i % 3, s = back ? 1 : -1; var sh = At(s * (.36f - k * .04f), .36f - k * .27f); float sway = Mathf.Sin(t * 1.4f + i * 1.1f) * 3 * (pose is "wheel" or "dive" ? 0 : 1), a = now[8 + i * 2] + tl + sway, b = now[9 + i * 2] + tl + sway * 1.6f, hd = now[20 + i] + tl + sway * 2, L1 = .98f * now[7], L2 = .97f * now[7];
                    if (reach[i] is Vector3 want) { Vector2 q = root.InverseTransformPoint(want); var dv = q - sh; float full = dv.magnitude, d = Mathf.Clamp(full - .36f, .5f, 1.92f), an = Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg, c = Mathf.Acos(Mathf.Clamp((L1 * L1 + d * d - L2 * L2) / (2 * L1 * d), -1, 1)) * Mathf.Rad2Deg * (dv.x < 0 ? 1 : -1); a = an + c; var e0 = Dir(a) * L1; var r0 = Dir(an) * d - e0; b = Mathf.Atan2(r0.y, r0.x) * Mathf.Rad2Deg; hd = an; }
                    var e = sh + Dir(a) * L1; var w = e + Dir(b) * L2; float lo = gy + (holds[i] ? .5f : .22f); if (w.y < lo && pose != "wheel") { w.y = lo; if (e.y < gy + .3f) e.y = gy + .3f; } const float Q = .32f; Vector2 p1 = Vector2.Lerp(sh, e, 1 - Q), p2 = Vector2.Lerp(e, w, Q); var c_ = arm[i]; for (int j = 0; j < 15; j++) { Vector2 q; if (j < 4) q = Vector2.Lerp(sh, p1, j / 4f); else if (j < 11) { float u = (j - 4) / 6f; q = p1 * (1 - u) * (1 - u) + e * 2 * u * (1 - u) + p2 * u * u; } else q = Vector2.Lerp(p2, w, (j - 10) / 4f); c_.p[j] = root.TransformPoint(q); }
                    c_.Wear(A + "arm_" + form, flash); c_.Draw(tint, back ? -1 : 1); int hk = HandK(i); Put(hk, w, hd, 1, s); ink[hk].sprite = Art.Get(A + (holds[i] ? "hold_" : "hand_") + form); Show(hk, true); var hd_ = Dir(hd); wrist[i] = root.TransformPoint(w); palm[i] = root.TransformPoint(w + hd_ * .34f + new Vector2(-hd_.y, hd_.x) * .17f * s);
                }
                // ---- the robe: each ray leans where the body leans and is late for everything
                float tuck = pose == "wheel" ? 1 : 0; for (int i = 0; i < 9; i++)
                {
                    var q = Robe[i]; var c = robe[i]; int n = c.p.Length; float seg = q.L * (1 - tuck * .45f) / (n - 1), fan = now[5], cu = now[6]; Vector2 prev = tuck > 0 ? Vector2.zero : At(q.x, -1); if (fresh) c.p[0] = root.TransformPoint(prev); Vector3 wp = root.TransformPoint(prev); c.p[0] = wp; float lay = ground + .05f + i * .035f, sd = root.TransformVector(Dir(-90 + tl * .5f + q.a * Mathf.Max(1, fan) + q.c * Mathf.Max(.4f, cu) * .5f)).x < 0 ? -1 : 1; for (int j = 1; j < n; j++)
                    {
                        float u = j / (n - 1f), ang = -90 + (tuck > 0 ? 0 : tl) + q.a * fan + q.c * cu * Mathf.Pow(u, 1.4f) + Mathf.Sin(u * 5 - t * 1.7f + i * 1.3f) * (4 + 5 * u); Vector3 d = root.TransformVector(Dir(ang)); d.z = 0; d = d.normalized * seg; if (tuck > 0) d *= .25f; Vector3 aim = c.p[j - 1] + d; if (fresh) c.p[j] = aim; else c.p[j] = Vector3.Lerp(c.p[j], aim, 1 - Mathf.Exp(-dt * Mathf.Lerp(30, 7, u) * (tuck > 0 ? .5f : 1)));
                        var v = c.p[j] - c.p[j - 1]; float m = v.magnitude; if (m > 1e-4f) c.p[j] = c.p[j - 1] + v / m * Mathf.Clamp(m, seg * .9f, seg * 1.12f); if (c.p[j].y < lay) { float dy = Mathf.Min(seg, Mathf.Max(0, c.p[j - 1].y - lay)); c.p[j] = new Vector3(c.p[j - 1].x + sd * Mathf.Sqrt(seg * seg - dy * dy), c.p[j - 1].y - dy, 0); } c.p[j].z = 0;
                    } for (int z = 0; z < 2; z++) for (int j = 1; j < n - 1; j++) c.p[j] = Vector3.Lerp(c.p[j], (c.p[j - 1] + c.p[j + 1]) / 2, .45f); c.Wear(A + q.n + form, flash); c.Draw(tint);
                } fresh = false;
                // ---- the body, and the mask, which bows but never frowns
                var hip = At(0, -.86f); float room = Mathf.Clamp((hip.y - gy) / 2.5f, .3f, 1) * (1 - tuck * .62f), br = 1 + Mathf.Sin(t * 1.6f) * .012f; Put(21, At(-.02f, .66f), tl + now[1] * .5f); Put(22, hip, tl * (room < .8f && tuck == 0 ? .4f : 1) + 4 * now[6], 1 + (1 - room) * .35f * (1 - tuck), room); Put(23, Vector2.zero, tl, br, 1); Put(24, At(-.03f, .12f), tl, 1 + flare * .12f, 1 + flare * .12f); Put(25, At(-.03f, .12f), tl); Put(29, At(-.38f, .42f), tl, -1); Put(30, At(.38f, .42f), tl);
                for (int k = 21; k <= 24; k++) Show(k, true); Show(25, crack > 1, .8f + .2f * Mathf.Sin(t * 6)); Show(29, true); Show(30, true); var m_ = At(-.05f, .76f); float mr = tl + now[1] - look * 5; for (int k = 31; k < 38; k++) Put(k, m_, mr); bool shut = lid < .12f; float bl = Mathf.Max(.15f, lid), up = -.4f * (1 - bl); for (int k = 34; k <= 36; k++) { Put(k, m_ + Dir(mr - 90) * up, mr, 1, bl); }
                Show(31, true); Show(32, crack == 2, .85f + .15f * Mathf.Sin(t * 5)); Show(33, crack > 2, .8f + .2f * Mathf.Sin(t * 9)); Show(34, !shut); Show(35, !shut && crack < 3); Show(36, !shut && crack > 2); Show(37, shut);
            }
        }
    }
}
