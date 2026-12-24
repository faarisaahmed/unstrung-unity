using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// The bead the Weaver made before the Strand: too bright and too round to stay on any thread, set aside in a hall where it has heard
    /// nothing but its own voice coming back. It fights the way a bell rings: every strike is a CALL, and its Echo, a pale memory of it that
    /// goes where it went a beat ago, ANSWERS. First only its dash and its bells are answered, then everything; in the dark at the end the
    /// Echo answers from the other side of you. Beating it is Ending C.
    [BossId("firstbead")]
    public class FirstBead : Boss
    {
        const string A = "boss/firstbead."; const float R = 54, D1 = .6f, D3 = .62f, MidY = 1.6875f; static readonly Color Ghost = Palette.Css("#b8c4ff"), Light = Palette.Css("#fff4d2"), Gold = Palette.Css("#ffd873"), Pink = Palette.Css("#ffc8f0"), Haze = Palette.Css("#d8dcff"), Dark = Palette.Css("#070420");

        // ---- how it holds itself: each value eases toward its target
        class Pose { public float ext, open, sq, lean, flare, eyes, tilt; } readonly Pose P = new Pose { ext = .25f, tilt = 1 }, T = new Pose { ext = .25f, tilt = 1 };
        float spin, spinV, charge, dark, darkT, orbit = .9f, coil, dawnK, rolled; int strike;                                         // strike: 1 a dash, 2 a roll or a pound
        class Sat { public int i; public float a, rad = 96, target = 96, x, y, fx, fy, grow = 1, flash; public bool gone, free; public SpriteRenderer r; } readonly List<Sat> sats = new List<Sat>();

        // ---- the Echo
        struct Beat { public float x, y, ax, sq; public int s; } readonly List<Beat> hist = new List<Beat>(); float axis; Vector2 ghostAt, ghostWas; bool ghostOn; int ghostHit;
        struct Map { public bool echo, mir; public float a; public float X(float x) => mir ? 2 * a - x : x; public float V(float v) => mir ? -v : v; public Box B(Box r) => mir ? new Box(2 * a - r.x - r.w, r.y, r.w, r.h) : r; }
        class Late { public float t; public Action fn; } readonly List<Late> late = new List<Late>();
        class Peal { public float x, y, r, gap, gw, life = 3.4f; public bool echo; public LineRenderer l, l2; } readonly List<Peal> peals = new List<Peal>(); const float PealV = 250;
        class Gate { public float x, t, max; public bool echo; public SpriteRenderer r; } readonly List<Gate> gates = new List<Gate>();
        class Whip { public Box r; public bool up, echo; public int dir; public float t, ox, oy; public LineRenderer[] l; } readonly List<Whip> whips = new List<Whip>(); const float WhipT = .3f;
        class Voice { public float x, y, tx, ty, flash; public bool real; } List<Voice> chorus; float chorusDmg;
        bool dawned; int dawns, safe = -1; float safeK, live; const float ColW = 128;

        readonly SpriteRenderer[] ghosts = new SpriteRenderer[4], pillars; readonly SpriteRenderer night, warm, warmB, warmG, sunrise, calm; readonly LineRenderer coilL; readonly LineRenderer[] tails = new LineRenderer[3]; readonly List<Vector3> trail = new List<Vector3>(); readonly List<GameObject> own = new List<GameObject>(); readonly Light2D lamp;
        readonly Dictionary<string, SpriteRenderer> part = new Dictionary<string, SpriteRenderer>(); readonly SpriteRenderer[] pins = new SpriteRenderer[12], petals = new SpriteRenderer[12]; int dressed; bool molt; float faceX, faceY, blink = 2, renderA, browA;

        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float HoverY => Max(arena.y + 100, GY - 240); float FloorCy => GY - h / 2; float ClampX(float X, float m = 60) => Clamp(X, L0 + m, L1 - m); float Delay => phase >= 3 ? D3 : D1; int Side => bead.cx < cx ? 1 : -1;

        public FirstBead(Game g, Marker m) : base(g, m, new BossCfg { id = "firstbead", music = "boss_firstbead", w = 108, h = 108, air = true, noPhysics = true, glints = 0, phases = new[] { .68f, .34f }, introTime = 3.4f, stagger = 110, staggerWindow = 3, staggerTime = 1.5f, warn = Palette.Css("#ffecbe") })
        {
            if (dead) return; faceTurns = false; y = HoverY - h / 2; py = y; axis = cx; trigger = new Box(cx - 430, arena.y, 860, arena.h);
            for (int i = 0; i < 6; i++) sats.Add(new Sat { i = i, a = i * TAU / 6, r = Own("shot/firstbead_bead" + i, Art.Actor + 3) }); for (int i = 0; i < 4; i++) { ghosts[i] = Own(A + "echo", Art.Actor - 2, false); ghosts[i].enabled = false; }
            night = Own("fx/white", -7, false); night.color = Dark.A(0); sunrise = Own("fx/soft", -6, false); warm = Own("fx/soft", -6, false); warmB = Own("fx/soft", -6, false); warmG = Own("fx/soft", -6, false); foreach (var s in new[] { sunrise, warm, warmB, warmG }) s.color = Color.clear;
            pillars = new SpriteRenderer[Mathf.FloorToInt(arena.w / ColW)]; for (int i = 0; i < pillars.Length; i++) { pillars[i] = Own(A + "pillar", Art.Actor + 7, false); pillars[i].enabled = false; } calm = Own(A + "pillar", Art.Actor - 3, false); calm.enabled = false;
            coilL = Line("yarn", .3f, Art.Actor + 5); coilL.positionCount = 44; coilL.enabled = false; for (int i = 0; i < 3; i++) { tails[i] = Line("yarn", .34f, Art.Actor - 1); tails[i].enabled = false; }
            lamp = Art.Lamp(tr, Light, .5f, 7, Vector2.up * MidY); if (rig == null) return; foreach (var s in rig.root.GetComponentsInChildren<SpriteRenderer>()) { string n = s.name.StartsWith(A) ? s.name.Substring(A.Length) : s.name; if (part.ContainsKey(n)) n += "2"; part[n] = s; }
            // some parts share a picture, so they come back in the order they were set: the second brow, the upper beam, the pins and petals
            int a = 0, b = 0; foreach (Transform t in rig.root) { var s = t.GetComponent<SpriteRenderer>(); if (!s) continue; if (t.name.Contains(".pin") && a < 12) pins[a++] = s; else if (t.name.Contains(".petal") && b < 12) petals[b++] = s; } UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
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
            base.Step(dt); if (dead) return; float k = 1 - Mathf.Exp(-dt * 12); P.ext += (T.ext - P.ext) * k; P.open += (T.open - P.open) * k; P.sq += (T.sq - P.sq) * k; P.lean += (T.lean - P.lean) * k; P.flare += (T.flare - P.flare) * k; P.eyes += (T.eyes - P.eyes) * Min(1, dt * 6); dark += (darkT - dark) * Min(1, dt * 1.5f); spin += spinV * dt; rolled += spinV * dt;
            float sp = mode == "fight" ? 1 : .4f; foreach (var s in sats)
            {
                s.flash -= dt; if (s.gone) continue; s.grow = Min(1, s.grow + dt * 1.6f); s.a += orbit * dt * sp; if (s.free) { s.x += (s.fx - s.x) * Min(1, dt * 9); s.y += (s.fy - s.y) * Min(1, dt * 9); continue; }
                s.rad += (s.target - s.rad) * Min(1, dt * 6); s.x = cx + Cos(s.a) * s.rad; s.y = cy + R * .6f + Sin(s.a) * s.rad * .28f;
            }
            for (int i = whips.Count - 1; i >= 0; i--) if ((whips[i].t += dt) > WhipT) { foreach (var l in whips[i].l) Kill(l); whips.RemoveAt(i); } if (live > 0) live -= dt; if (mode == "dying") { dawnK = Min(1, dawnK + dt * .6f); float k2 = U.Damp(1.8f, dt); x += (Clamp(bead.cx + (cx < bead.cx ? -118 : 118), L0 + w / 2, L1 - w / 2) - cx) * k2; y += (GY - 118 - cy) * k2; }
        }
        protected override void Think(float dt)
        {
            hist.Add(new Beat { x = cx, y = cy, s = strike, ax = axis, sq = P.sq }); if (hist.Count > 90) hist.RemoveAt(0); for (int i = 0; i < late.Count; i++) { var q = late[i]; if ((q.t -= dt) > 0) continue; late.RemoveAt(i--); q.fn(); }
            for (int i = peals.Count - 1; i >= 0; i--) { var q = peals[i]; q.r += PealV * dt; if ((q.life -= dt) <= 0) { Kill(q.l); Kill(q.l2); peals.RemoveAt(i); } } for (int i = gates.Count - 1; i >= 0; i--) if ((gates[i].t -= dt) <= 0) { Kill(gates[i].r); gates.RemoveAt(i); }
            if (chorus != null) foreach (var v in chorus) { v.x += (v.tx - v.x) * Min(1, dt * 7); v.y += (v.ty - v.y) * Min(1, dt * 7); v.flash -= dt; } if (strike != 0) { trail.Insert(0, new Vector3(cx, cy, 0)); if (trail.Count > 17) trail.RemoveAt(17); } else if (trail.Count > 0) { trail.RemoveAt(trail.Count - 1); if (trail.Count > 0) trail.RemoveAt(trail.Count - 1); }
            ghostWas = ghostAt; bool had = ghostOn; if (ghostOn = Memory(out var e)) { ghostAt = new Vector2(e.x, e.y); ghostHit = e.s != 0 && phase >= e.s ? e.s : 0; if (!had) ghostWas = ghostAt; if (ghostHit > 0) hits.Add(Round(e.x, e.y)); } else ghostHit = 0;
            // a peal strikes wherever it crosses Bead, except in its gap
            foreach (var q in peals) { float dx = bead.cx - q.x, dy = bead.cy - q.y, d = Hypot(dx, dy); if (Abs(d - q.r) > 18) continue; float a = Atan2(dy, dx); if (Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, q.gap * Mathf.Rad2Deg)) * Mathf.Deg2Rad < q.gw / 2) continue; hits.Add(new Box(bead.cx - 2, bead.cy - 2, 4, 4)); }
            if (Rnd() < .3f) fx.Spark(cx + Rand(-50, 50), cy + Rand(-50, 50), 1, phase >= 3 ? Color.white : Gold, 60, -1.57f, .8f, .08f, .8f);
        }
        static Box Round(float X, float Y) => new Box(X - R * .8f, Y - R * .8f, R * 1.6f, R * 1.6f); protected override Box BodyBox() => Round(cx, cy);
        /// Where it was a beat ago, or that place seen in a mirror stood on Bead.
        bool Memory(out Beat e) { e = default; if (hist.Count < 2) return false; e = hist[(int)Max(0, hist.Count - 1 - Mathf.Round(Delay / speedMul * 60))]; if (phase >= 3) e.x = 2 * e.ax - e.x; e.x = Clamp(e.x, L0 + R, L1 - R); return true; }
        /// Do it now; from `from` on the Echo does it again a beat later, in the same place or, in the dark, from the other side. `mark` chalks the answer.
        void Answer(Action<Map> fn, int from = 2, Action<Map, float> mark = null) { fn?.Invoke(default); if (phase < from) return; var M = new Map { echo = true, mir = phase >= 3, a = axis }; mark?.Invoke(M, Delay); if (fn != null) late.Add(new Late { t = Delay / speedMul, fn = () => fn(M) }); }

        // ================================================================= waking, changing, going out
        protected override void Idle(float dt) { T.ext = .25f; T.eyes = 0; y = HoverY - h / 2 + Sin(anim * 1.2f) * 5; }
        protected override void OnStart() => fx.Text(cx, cy - 130, "Little bead. I was round before anything was strung.", Light, 14);
        int rung; protected override void IntroUpdate(float dt, float t)
        {
            T.eyes = t > 1.6f ? 1 : 0; T.ext = t > 1.2f ? 1 : .25f; if (rung == 0 && t > 1.6f) { rung = 1; T.flare = 1; fx.Ring(cx, cy, 40, 460, 1, Light); Shake(5, .6f); Sfx("bell"); g.cam.Punch(.5f); } if (rung == 1 && t > 2.4f) { rung = 2; T.flare = 0; fx.Ring(cx, cy, 40, 380, .9f, Ghost); Sfx("bell", .8f, 1.12f); }
        }
        protected override void OnInterrupt()
        {
            late.Clear(); strike = 0; charge = spinV = coil = 0; chorus = null; safe = -1; T.sq = T.lean = T.flare = T.open = 0; T.ext = 1; T.eyes = 1; orbit = .9f; foreach (var s in sats) { s.free = false; if (s.gone) { s.gone = false; s.grow = s.rad = 0; } s.target = 96; } darkT = phase >= 3 ? .85f : 0; noStagger = molt = false; if (mode == "fight") hittable = true;
        }
        protected override void OnRecover() => T.open = 0;
        protected override void OnPhase(int n) { Interrupt(Shift(n)); if (n == 3) Chain("dawn"); }
        void Silence() { foreach (var q in peals) { Kill(q.l); Kill(q.l2); } peals.Clear(); foreach (var q in gates) Kill(q.r); gates.Clear(); foreach (var e in g.ents) if (e is Shot s && !s.friendly) s.dead = true; }
        IEnumerator Shift(int n)
        {
            noStagger = molt = true; hittable = false; Silence(); T.ext = 1.5f; T.flare = 1; yield return Glide(bead.cx + Side * 220, HoverY, .7f);
            Sfx("bossRoar"); Shake(8, 1); fx.Ring(cx, cy, 40, 560, 1.2f, Light); g.cam.Punch(.8f); fx.Text(cx, cy - 130, n == 2 ? "You roll as I once rolled. Listen: I answer myself." : "Come, then. Back before the light was made.", Light, 15); speedMul *= 1.05f; Squash(1.2f, .84f);
            molt = false; if (n == 2) { fx.Bits(cx, cy, 30, Haze, 380, 0, TAU, .24f, 1); Sfx("glassHit"); } else { darkT = .85f; g.hud.Flash(Dark.A(.8f), .6f); fx.Bits(cx, cy, 34, Light, 420, 0, TAU, .24f, 1); Sfx("crystalBreak"); }
            for (float t = 0; t < 1.3f; t += 1 / 60f) { orbit = .9f + Sin(t / 1.3f * PI) * 5; yield return null; } orbit = .9f; T.flare = 0; T.ext = 1; hist.Clear(); hittable = true; noStagger = false; yield return .3f;
        }
        protected override void OnDeath() { OnInterrupt(); Silence(); darkT = 0; T.eyes = 0; T.ext = 2; T.flare = 1; hittable = false; hist.Clear(); ghostOn = false; fx.Text(cx, cy - 130, "…how bright you are.", Light, 16); Sfx("bell", 1.2f, .7f); }
        protected override void OnFinish() { fx.Ring(cx, cy, 30, 700, 1.6f, Light); own.Remove(sunrise.gameObject); g.Add(new Morning(g, sunrise, echo)); g.Ending("C"); }
        /// The light it leaves behind: the first morning the deep world has had. It stays until the tale is told, or fades from a dream.
        class Morning : Ent { readonly SpriteRenderer s; readonly bool brief; public Morning(Game g, SpriteRenderer s, bool brief) : base(g, 0, 0, 1, 1, "morning") { this.s = s; this.brief = brief; } public override void Step(float dt) { if (brief && s) { s.color = s.color.A(s.color.a - dt * .5f); if (s.color.a <= 0) dead = true; } } public override void Gone() { if (s) Kit.Kill(s.gameObject); } }
        protected override void OnHurt(float dmg, string src) { if (chorus != null && mode == "fight" && !stunned && (chorusDmg += dmg) >= 40) Interrupt(Found()); }
        /// The true voice was picked out: the echoes shatter and it reels.
        IEnumerator Found() { fx.Text(cx, cy - 120, "There you are.", Light, 13); Sfx("crystalBreak"); for (int i = 1; i < 4; i++) fx.Bits(shown[i].x, shown[i].y, 16, Haze, 260); yield return Staggered(); } readonly Vector2[] shown = new Vector2[4];

        // ================================================================= choosing
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("lash", () => On(Lash()), d < 300 ? 3.2f : .8f); yield return new Attack("dash", () => On(Dash()), 2); yield return new Attack("volley", () => On(Volley()), d > 260 ? 2.4f : 1.2f); yield return new Attack("peal", () => On(Toll()), 1.8f); yield return new Attack("pound", () => On(Pound()), 2);
            yield return new Attack("comet", () => On(Comet()), 2.2f, () => phase >= 2); yield return new Attack("chorus", () => On(Chorus()), 1.6f, () => phase >= 2); yield return new Attack("dawn", () => On(Dawn()), .9f, () => phase >= 3);
        }
        IEnumerator On(IEnumerator move) { axis = bead.cx; T.eyes = 1; yield return move; }
        IEnumerator Glide(float X, float Y, float t = .5f, string ease = "inout") => GlideTo(Clamp(X, L0 + w / 2 + 8, L1 - w / 2 - 8) - w / 2, Clamp(Y, arena.y + h / 2, FloorCy) - h / 2, t, ease);
        IEnumerator Rest(float t) { T.open = 1; T.ext = .45f; yield return t; T.open = 0; T.ext = 1; yield return .15f; }

        // ---- 1. Bonk Lash: Bead's own whip, spun from light instead of thread. Low along the floor, then high over the top
        IEnumerator Lash()
        {
            yield return Glide(bead.cx + Side * 175, GY - 70, .45f, "out"); FacePlayer(); int f = facing; T.lean = -1; T.ext = 1.2f; tele = .45f; coil = 1; Sfx("rustle"); var r1 = new Box(f > 0 ? cx + 20 : cx - 290, GY - 62, 270, 62); Warn(r1.x, r1.y, r1.w, r1.h, .45f); yield return .45f;
            T.lean = 1; coil = 0; Answer(M => { var q = M.B(r1); Zone(q.x, q.y, q.w, q.h, .14f); Crack(q, false, M, (int)M.V(f)); fx.Spark(q.cx, GY - 6, 8, M.echo ? Ghost : Gold, 260, -1.57f, 1.4f); }, 2, (M, d) => { var q = M.B(r1); Warn(q.x, q.y, q.w, q.h, d, Ghost); }); yield return .2f;
            FacePlayer(); int f2 = facing; var r2 = new Box(f2 > 0 ? cx : cx - 190, GY - 330, 190, 268); float w2 = phase >= 2 ? .8f : .42f; T.lean = -1; T.flare = 1; tele = w2; coil = 1; Warn(r2.x, r2.y, r2.w, r2.h, w2); yield return w2;
            T.lean = .6f; T.flare = 0; coil = 0; Zone(r2.x, r2.y, r2.w, r2.h, .14f); Crack(r2, true, default, f2); Shake(4, .15f); if (phase >= 2 && bead.cy < GY - 90) { yield return .2f; T.lean = 0; Chain("pound"); yield break; }
            yield return .15f; T.lean = 0; yield return Rest(.75f);
        }
        void Crack(Box r, bool up, Map M, int dir) { var q = new Whip { r = r, up = up, echo = M.echo, dir = dir, ox = M.X(cx), oy = cy, l = new LineRenderer[3] }; for (int i = 0; i < 3; i++) { q.l[i] = Line("yarn", .42f - i * .08f, Art.Actor + 6 - i); q.l[i].positionCount = 22; } whips.Add(q); Sfx("whip", M.echo ? .7f : 1, M.echo ? 1.15f : 1); }

        // ---- 2. Pebble Dash: down a lane, and the Echo goes down it again
        IEnumerator Dash()
        {
            for (int i = 0, n = phase >= 2 ? 2 : 1; i < n; i++)
            {
                int side = Side; axis = bead.cx; float ly = bead.m.grounded ? GY - 48 : Clamp(bead.cy, arena.y + 90, GY - 48), x1 = ClampX(bead.cx - side * 400, w); yield return Glide(ClampX(bead.cx + side * 400, w), ly, i > 0 ? .4f : .55f, "out");
                int dir = x1 < cx ? -1 : 1; facing = dir; var lane = new Box(Min(cx, x1) - 46, cy - 46, Abs(x1 - cx) + 92, 92); Warn(lane.x, lane.y, lane.w, lane.h, .55f); T.sq = -.18f; T.ext = .7f; tele = .55f; Sfx("charge"); yield return .55f;
                float reach = Abs(axis - cx) / 1350 + .06f; Answer(null, 1, (M, d) => { var q = M.B(lane); Warn(q.x, q.y, q.w, q.h, d + reach, Ghost); }); Sfx("dash"); strike = 1; T.sq = .28f; spinV = dir * 18;
                for (int k = 0; k < 240; k++) { x += dir * 1350 * F; if ((cx - x1) * dir >= 0 || x < L0 + 8 || x + w > L1 - 8) break; yield return null; }
                x = Clamp(x, L0 + 8, L1 - w - 8); strike = 0; T.sq = -.1f; spinV = 0; Sfx("land"); fx.Spark(cx + dir * R, cy, 10, Light, 280); yield return .25f; T.sq = 0;
            }
            yield return .3f; yield return Rest(.7f);
        }

        // ---- 3. Struck Beads: the six it remembers, three and three. Bonk one back and it rings home
        IEnumerator Volley()
        {
            FacePlayer(); yield return Glide(bead.cx + Side * 300, GY - 230, .5f, "out"); T.flare = 1; tele = .5f; Sfx("charge"); float a0 = Atan2(bead.cy - cy, bead.cx - cx); var ready = sats.FindAll(s => !s.gone);
            for (int i = 0; i < ready.Count; i++) { var s = ready[i]; float a = a0 + (i - (ready.Count - 1) / 2f) * .42f; s.free = true; s.fx = cx + Cos(a) * 118; s.fy = cy + Sin(a) * 118; s.flash = .5f; } yield return .5f; T.flare = 0;
            for (int i = 0; i < ready.Count; i++)
            {
                var s = ready[i]; s.flash = .4f; var q = WarnLine(s.x, s.y, bead.cx, bead.cy, 22, .36f); Vector2 aim = Vector2.right; for (float t = 0; t < .36f; t += F) { if (t < .22f) aim = new Vector2(bead.cx - s.x, bead.cy - s.y).normalized; q.a = new Vector2(s.x, s.y); q.b = q.a + aim * 520; yield return null; }
                float ox = s.x, oy = s.y; var v = aim * 640; int n = s.i; Answer(M => { var o = (Struck)g.Add(new Struck(g, M.X(ox), oy, M.V(v.x), v.y, n, this)); if (M.echo) foreach (var r in o.tr.GetComponentsInChildren<SpriteRenderer>()) r.color = Ghost.A(r.color.a); Sfx("shard", .8f, M.echo ? 1.15f : 1); }, 2, (M, d) => WarnLine(M.X(ox), oy, M.X(ox + v.x * 1.1f), oy + v.y * 1.1f, 18, d, Ghost));
                s.gone = true; s.free = false; fx.Spark(ox, oy, 6, Light, 200); if (i == 2) yield return .4f;
            }
            yield return .2f; foreach (var s in sats) { s.gone = s.free = false; s.grow = s.rad = 0; s.target = 96; } yield return Rest(.9f);
        }
        class Struck : Shot
        {
            readonly FirstBead from; bool back; public Struck(Game g, float x, float y, float vx, float vy, int n, FirstBead from) : base(g, x, y, vx, vy, new Opt { art = "shot/firstbead_bead" + n, r = 10, life = 3, parry = true, tint = Light }) { this.from = from; }
            public override bool OnBonk(float dmg, int dir) { bool r = base.OnBonk(dmg, dir); if (r && friendly && !back) { back = true; damage = 28; life = 2.2f; o.ignoreWalls = true; g.snd.Play("bell"); } return r; }
            public override void Step(float dt) { if (back && !from.dead) { float a = Atan2(from.cy - cy, from.cx - cx), k = Min(1, dt * 7); vx += (Cos(a) * 980 - vx) * k; vy += (Sin(a) * 980 - vy) * k; } base.Step(dt); }
        }

        // ---- 4. Peal: it tolls. Each ring of pearls has one gap, and the gap comes down on the lit spot
        IEnumerator Toll()
        {
            yield return Glide(bead.cx + Rand(-140, 140), GY - 300, .6f); int tolls = phase == 2 ? 4 : 3; float gap = phase >= 2 ? 1.2f : 1.35f, gx = bead.cx;
            for (int k = 0; k < tolls; k++)
            {
                if (phase >= 3) axis = gx = bead.cx; else gx = ClampX(k == 0 ? bead.cx + Rand(-50, 50) : gx + Pick(-1, 1) * Rand(120, 170), 80); float ox = cx, oy = cy, gy = GY - 16, at = gx; T.flare = 1; tele = .45f; Sfx("charge");
                float arrive = .45f / speedMul + Max(0, Hypot(gx - ox, gy - oy) - R) / PealV; Open(at, arrive + .1f, false); Answer(null, 1, (M, d) => Open(M.X(at), arrive + d / speedMul + .1f, true)); yield return .45f; T.flare = 0;
                Answer(M => Ring(M.X(ox), oy, M.X(at), gy, M.echo), 1); Shake(4, .25f); Squash(1.12f, .9f); yield return gap - .45f;
            }
            yield return .4f; yield return Rest(.8f);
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
                axis = bead.cx; T.sq = .15f; yield return Glide(bead.cx, Max(arena.y + 70, GY - 370), i > 0 ? .34f : .5f, "out"); T.sq = -.15f; T.ext = .55f; tele = .5f; Sfx("poundStart"); var q = Warn(cx - 70, GY - 52, 140, 52, .5f);
                for (float t = 0; t < .5f; t += F) { if (t < .32f) x = Clamp(x + Clamp(bead.cx - cx, -7, 7), L0 + 8, L1 - w - 8); q.box.x = cx - 70; yield return null; }
                strike = 2; T.sq = .3f; while (y + h < GY) { y = Min(GY - h, y + 1500 * F); yield return null; } strike = 0; T.sq = -.35f; Squash(1.25f, .78f); var r = new Box(cx - 70, GY - 52, 140, 52); float X0 = cx;
                Answer(M => { var b = M.B(r); float X = M.X(X0); Zone(b.x, b.y, b.w, b.h, .14f); Sfx("pound", M.echo ? .7f : 1); Shake(M.echo ? 6 : 11, .3f); foreach (int s in new[] { -1, 1 }) Fire(X + s * 60, GY - 9, s * 330, 0, new Opt { art = "shot/firstbead_mote", r = 7, life = .55f, tint = M.echo ? Ghost : Gold }); fx.Dust(X, GY, 12, look.dust, 220); fx.Spark(X, GY, 14, M.echo ? Ghost : Gold, 400, -1.57f, 2.4f); fx.Ring(X, GY - 4, 10, 120, .35f, M.echo ? Ghost : Light); }, 2, (M, d) => { var b = M.B(r); Warn(b.x, b.y, b.w, b.h, d, Ghost); });
                yield return .14f; T.sq = 0;
            }
            yield return Rest(1.1f); yield return Glide(cx, HoverY, .5f);
        }

        // ---- 6. Comet Roll: along the floor in a blaze; hop over it twice, then mind the splinters
        IEnumerator Comet()
        {
            int side = Side; float x1 = ClampX(bead.cx - side * 440, w); yield return Glide(ClampX(bead.cx + side * 420, w), FloorCy, .6f, "in"); int dir = x1 < cx ? -1 : 1; facing = dir; var lane = new Box(Min(cx, x1) - 50, GY - 100, Abs(x1 - cx) + 100, 100); Warn(lane.x, lane.y, lane.w, lane.h, .8f, Pink); Sfx("cometCharge"); T.ext = .5f; T.sq = -.12f;
            for (float t = 0; t < .8f; t += F) { charge = t / .8f; spinV = dir * 30 * charge; tele = .2f; if (Rnd() < .6f) fx.Spark(cx - dir * 20, GY - 4, 2, Pink, 340, dir > 0 ? -2.7f : -.45f, .7f); yield return null; }
            float reach = Abs(axis - cx) / 1150 + .06f; Answer(null, 2, (M, d) => { var q = M.B(lane); Warn(q.x, q.y, q.w, q.h, d + reach, Ghost); }); Sfx("comet"); strike = 2; charge = 1; T.sq = .2f;
            for (int k = 0; k < 240; k++) { x += dir * 1150 * F; if ((cx - x1) * dir >= 0 || x < L0 + 4 || x + w > L1 - 4) break; fx.Spark(cx - dir * R * .6f, GY - Rand(4, 60), 1, Pink, 260, dir > 0 ? -2.8f : -.35f, .8f, .14f, .45f); yield return null; }
            x = Clamp(x, L0 + 4, L1 - w - 4); strike = 0; charge = spinV = 0; T.sq = -.25f; Sfx("crystalBreak"); Shake(9, .35f); fx.Bits(cx + dir * 40, cy, 14, Pink, 340); const float Gv = 1300, Tm = .85f; float px = bead.cx;
            foreach (int s in new[] { -1, 0, 1 }) { float X = ClampX(px + s * 170, 40); WarnFloor(X - 24, 48, Tm * speedMul, 24, Pink); var v = ArcVel(cx, cy - 30, X, GY - 10, Tm, Gv); Fire(cx, cy - 30, v.x, v.y, new Opt { gravity = Gv, art = "shot/firstbead_shard", r = 9, life = 2, noScale = true, pogo = "break", tint = Pink }).tr.localScale = Vector3.one * 1.5f; }
            yield return .2f; T.sq = 0; yield return Rest(.8f); yield return Glide(cx, HoverY, .5f);
        }

        // ---- 7. Chorus: four voices. The true one calls and the echoes answer; then the echoes, and the true one last
        IEnumerator Chorus()
        {
            float px = bead.cx; int ri = UnityEngine.Random.Range(0, 4); var vs = new List<Voice>(); for (int i = 0; i < 4; i++) vs.Add(new Voice { x = cx, y = cy, tx = ClampX(px + new[] { -340, -125, 125, 340 }[i], 90), ty = Max(arena.y + 70, GY - (i is 0 or 3 ? 230 : 330)), real = i == ri });
            chorus = vs; chorusDmg = 0; Sfx("phase"); tele = .6f; yield return Glide(vs[ri].tx, vs[ri].ty, .6f); var real = vs[ri]; var rest = vs.FindAll(v => !v.real);
            for (int rd = 0; rd < 2; rd++)
            {
                var order = new List<Voice>(rest); if (rd == 0) order.Insert(0, real); else { order.Reverse(); order.Add(real); }
                foreach (var v in order)
                {
                    v.flash = .42f; if (v.real) T.flare = 1; float X = v.real ? cx : v.x, Y = v.real ? cy : v.y; Vector2 aim = Vector2.down; var q = WarnLine(X, Y, bead.cx, bead.cy, 18, .42f, v.real ? (Color?)null : Ghost); for (float t = 0; t < .42f; t += F) { if (t < .28f) { aim = new Vector2(bead.cx - X, bead.cy - Y).normalized; q.b = q.a + aim * 560; } yield return null; }
                    Fire(X, Y, aim.x * 720, aim.y * 720, new Opt { art = v.real ? "shot/firstbead_shard" : "shot/firstbead_ghost", r = 9, life = 2.2f, tint = v.real ? Pink : Ghost }).tr.localScale = Vector3.one * 1.5f; Sfx(v.real ? "bell" : "shard", .9f); T.flare = 0; yield return phase >= 3 ? .05f : .1f;
                }
                yield return .35f;
            }
            foreach (var v in rest) { v.tx = cx; v.ty = cy; } yield return .35f; chorus = null; yield return Rest(.6f);
        }

        // ---- 8. First Light: the dawn it was waiting for, in every column of the hall but one, and that one moves
        IEnumerator Dawn()
        {
            noStagger = true; int n = pillars.Length; float x0 = L0 + (arena.w - n * ColW) / 2; int Col(float X) => (int)Clamp(Mathf.Floor((X - x0) / ColW), 0, n - 1); yield return Glide(bead.cx, Max(arena.y + 110, GY - 380), .8f); if (!dawned) { fx.Text(cx, cy - 130, "Before the Strand there was only this. The first light.", Light, 15); dawned = true; }
            T.ext = 1.6f; T.flare = 1; tele = .8f; Sfx("charge"); Shake(5, 1.2f); darkT = .35f; yield return .8f; int at = Col(bead.cx); var shifts = dawns++ > 0 ? new[] { 1, 2, 2 } : new[] { 1, 2, 1, 2 };
            foreach (int s in shifts)
            {
                int dir = Pick(-1, 1); if (at + dir * s < 1 || at + dir * s > n - 2) dir = -dir; at = (int)Clamp(at + dir * s, 1, n - 2); safe = at; safeK = 0; for (int i = 0; i < n; i++) if (i != at) Warn(x0 + i * ColW + 6, arena.y, ColW - 12, GY - arena.y, 1.05f); Sfx("warn"); for (float t = 0; t < 1.05f; t += F) { safeK = t / 1.05f; yield return null; }
                for (int i = 0; i < n; i++) { pillars[i].enabled = i != at; pillars[i].transform.localPosition = U.W(x0 + (i + .5f) * ColW, (arena.y + GY) / 2); if (i != at) Zone(x0 + i * ColW + 6, arena.y, ColW - 12, GY - arena.y, .35f); } live = .42f; safe = -1; Sfx("howl"); Shake(8, .3f); g.hud.Flash(Light.A(.22f), .2f); yield return .42f;
            }
            T.flare = 0; darkT = .85f; T.sq = .2f; yield return Glide(cx, FloorCy, .45f, "in"); Sfx("slam"); Shake(9, .4f); fx.Dust(cx, GY, 14, look.dust, 240); Squash(1.25f, .78f); T.sq = -.3f; noStagger = false; yield return .12f; T.sq = 0; yield return Rest(1.7f); yield return Glide(cx, HoverY, .6f);
        }

        // ================================================================= the puppet
        public override void Render(float a, float dt) { renderA = a; base.Render(a, dt); }
        void Dress()
        {
            int d = phase; dressed = d; for (int i = 0; i < 12; i++) { if (pins[i]) pins[i].sprite = Art.Get(A + "pin_" + (d >= 3 ? "w" : d == 2 && i % 2 == 1 ? "d" : "g")); if (petals[i]) petals[i].sprite = Art.Get(A + "petal_" + (d >= 3 ? "w" : d == 2 ? "d" : "g")); } if (part.TryGetValue("disc", out var s)) s.sprite = Art.Get(A + (d >= 3 ? "disc_w" : d == 2 ? "disc_d" : "disc"));
        }
        static Vector3 V(float a, float r) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
        protected override void Draw(float dt)
        {
            if (rig == null) return; bool fight = mode == "fight", dying = mode == "dying"; if (dressed != phase && !molt) Dress(); float open = P.open, t = anim; bool flat = strike == 1 || charge > 0;
            // ---- the whole of it: squashed, leaning, bobbing about its own middle
            var c = Vector3.up * MidY; float lift = mode == "dormant" ? 0 : Clamp(cy + 70 - GY, 0, 16) / 32, deep = (GY - cy) / 32 + lift; float qx = flat ? 1 + P.sq : 1 - P.sq * .8f, qy = flat ? 1 - P.sq * .8f : 1 + P.sq, bob = fight && strike == 0 && !stunned ? Sin(t * 1.6f) * 3 / 32 : 0; bob -= lift; var tilt = Quaternion.Euler(0, 0, -P.lean * 14 * facing + (stunned ? Sin(t * 5) * 5 : 0)); rig.root.localRotation = tilt; rig.root.localScale = new Vector3(qx, qy, 1); rig.root.localPosition = c + Vector3.down * bob - tilt * Vector3.Scale(c, new Vector3(qx, qy, 1));
            var veil = chorus != null ? new Color(.8f, .84f, 1) : Color.Lerp(Color.white, new Color(.84f, .78f, .86f), open); foreach (var s in part.Values) s.color = veil; void Al(string n, float a) { if (part.TryGetValue(n, out var s)) { s.enabled = a > .01f; s.color = s.color.A(Mathf.Clamp01(a)); } } Transform Tr(string n) => part.TryGetValue(n, out var s) ? s.transform : null;
            // ---- pins slide in and out of the gilt ring, and turn with it
            float ext = P.ext * (1 + (tele > 0 ? .1f : 0)) * (1 - open * .35f) + P.flare * .15f, rot = -t * .08f - spin * .12f; for (int i = 0; i < 12; i++)
            {
                float a = rot + PI / 2 - i * TAU / 12, dn = -Mathf.Sin(a), fl = phase >= 3 ? 1 + .06f * Sin(t * 13 + i * 2.3f) : 1, e = Min(1, ext); if (dn > .15f) e = Max(-.6f, Min(e, 1 - (4.2f - deep / dn) * .68f)); if (pins[i]) { var q = pins[i].transform; q.localPosition = c + V(a, (290 - (1 - e) * 235) / 160); q.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90); q.localScale = new Vector3(1, e < 1 ? 1 : (1 + Max(0, ext - 1) * .45f) * fl, 1); pins[i].color = veil; }
                a = -rot * .7f + PI / 2 - (i + .5f) * TAU / 12; dn = -Mathf.Sin(a); e = Min(1, ext); if (dn > .15f) e = Max(-.4f, Min(e, 1 - (3 - deep / dn) * 1.45f)); if (petals[i]) { var q = petals[i].transform; q.localPosition = c + V(a, (322 - (1 - e) * 110) / 160); q.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90); q.localScale = new Vector3(1, e < 1 ? 1 : (1 + Max(0, ext - 1) * .5f) * fl, 1); petals[i].color = veil; }
            }
            var o = Tr("disc"); if (o) o.localRotation = Quaternion.Euler(0, 0, rot * 57.3f); o = Tr("nacre"); if (o) o.localRotation = Quaternion.Euler(0, 0, -(t * .12f + rolled) * 57.3f); o = Tr("halo2"); if (o) { o.localRotation = Quaternion.Euler(0, 0, 50 + t * 17); } Al("halo2", phase >= 3 ? 1 : 0);
            o = Tr("rays.glow"); if (o) { o.localRotation = Quaternion.Euler(0, 0, t * 4); o.localScale = Vector3.one * (.9f + P.flare * .25f + .03f * Sin(t * 3)); } Al("rays.glow", (mode == "dormant" ? .12f : .3f + P.flare * .5f + (phase >= 3 ? .25f : 0)) * (1 - open * .6f)); o = Tr("down.glow2"); if (o) o.localScale = new Vector3(1, (.8f + P.flare * .5f) * (1 - open * .6f), 1); o = Tr("down.glow"); if (o) o.localScale = new Vector3(1, Clamp((deep - 1.4f) / 3.44f, .01f, (.8f + P.flare * .5f) * (1 - open * .6f)), 1); Al("down.glow2", .75f - open * .4f); Al("down.glow", .5f - open * .3f);
            Al("crack2.glow", phase >= 2 || dying ? .85f + .15f * Sin(t * 5) : 0); Al("crack3.glow", phase >= 3 || dying ? .8f + .2f * Sin(t * 9) : 0);
            // ---- the face slides round the pearl toward Bead
            float lk = U.Damp(7, dt); var to = stunned || mode == "dormant" || dying ? Vector2.zero : flat ? new Vector2(facing, 0) : new Vector2(Clamp((bead.cx - cx) / 130, -1, 1), Clamp((cy - bead.cy) / 220, -1, 1)); faceX += (to.x - faceX) * lk; faceY += (to.y - faceY) * lk; blink -= dt; if (blink < -.12f) blink = U.Rand(1.6f, 5); var off = new Vector3(faceX * .3f, faceY * .16f - open * .1f, 0); bool closed = !stunned && P.eyes < .25f; float lid = closed ? 0 : blink < 0 ? .15f : Mathf.Lerp(P.eyes, .55f, open);
            foreach (var n in new[] { "tears", "eyes", "iris.glow", "iris3.glow", "lids", "browR2", "browR", "shut", "dizzy" }) { o = Tr(n); if (o) o.localPosition += off; } Al("eyes", closed || stunned ? 0 : 1); Al("iris.glow", closed || stunned || phase >= 3 ? 0 : 1); Al("iris3.glow", closed || stunned || phase < 3 ? 0 : 1); Al("lids", closed || stunned ? 0 : 1); Al("shut", closed ? 1 : 0); Al("dizzy", stunned ? 1 : 0); Al("tears", closed && !dying ? 0 : 1);
            foreach (var n in new[] { "eyes", "iris.glow", "iris3.glow" }) { o = Tr(n); if (o) { o.localScale = new Vector3(1, Max(.12f, lid), 1); if (n != "eyes") o.localPosition += new Vector3(faceX * .07f, faceY * .1f, 0); } } o = Tr("lids"); if (o) o.localPosition += Vector3.down * (1 - lid) * .3f; browA += ((stunned ? -14 : open > .5f ? -8 : tele > 0 || strike != 0 ? 27 : 17) - browA) * U.Damp(10, dt); foreach (int s in new[] { -1, 1 }) { o = Tr(s < 0 ? "browR2" : "browR"); if (o) { o.localRotation = Quaternion.Euler(0, 0, s * browA); o.localPosition += Vector3.down * (Max(0, browA) * .004f + (1 - lid) * .12f); } } o = Tr("tears"); if (o) o.localScale = new Vector3(1, .9f + .14f * Sin(t * 2.4f), 1);
            if (lamp) { lamp.intensity = (.45f + P.flare * .5f + (phase >= 3 ? .3f : 0)) * (1 - open * .5f); lamp.color = charge > 0 ? Pink : Light; }

            // ---- the six, on their ring
            var mid = tr.position + c + Vector3.down * bob; foreach (var s in sats)
            {
                s.r.enabled = !s.gone && s.grow > .08f; if (!s.r.enabled) continue; s.r.transform.position = s.free ? U.W(s.x, s.y) : mid + new Vector3(Mathf.Cos(s.a) * s.rad, -(R * .6f + Mathf.Sin(s.a) * s.rad * .28f), 0) / 32; s.r.transform.localScale = Vector3.one * s.grow * (1 + (s.flash > 0 ? .25f + .12f * Sin(t * 40) : 0)); s.r.sortingOrder = s.free || Mathf.Sin(s.a) >= 0 ? Art.Actor + 3 : Art.Actor; s.r.color = dying ? Color.white.A(1 - dieT / 2.4f) : Color.white;
            }
            // ---- the Echo, and the other voices
            var ga = Vector2.Lerp(ghostWas, ghostAt, renderA); float gd = Hypot(ga.x - cx, ga.y - cy); void Pale(int i, float X, float Y, float a) { var s = ghosts[i]; s.enabled = a > .02f; if (!s.enabled) return; s.transform.position = U.W(X, Y); s.transform.localScale = Vector3.one * (.94f + .02f * Sin(t * 4 + i)); s.color = Color.white.A(a); shown[i] = new Vector2(X, Y); }
            Pale(0, ga.x, ga.y, fight && ghostOn && chorus == null ? Mathf.Clamp01((gd - 8) / 40) * (ghostHit > 0 ? .95f : phase >= 3 ? .55f : .36f) : 0); int gi = 1; if (chorus != null) foreach (var v in chorus) if (!v.real && gi < 4) Pale(gi++, v.x, v.y, v.flash > 0 ? .95f : .72f); for (; gi < 4; gi++) ghosts[gi].enabled = false;
            // ---- yarn spun from light: coiling before a lash, trailing after a roll
            coilL.enabled = coil > 0 && fight; if (coilL.enabled) { float k = Mathf.Clamp01(1 - tele / .5f); for (int i = 0; i < 44; i++) { float u = i / 43f, a = u * TAU * 1.9f + t * 13 * -facing, r = Mathf.Lerp(3.3f, 2.1f, k) * (.75f + .25f * u); coilL.SetPosition(i, mid + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .42f - .75f, 0)); } coilL.startColor = Gold.A(.2f); coilL.endColor = Light; }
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
            var cam = g.cam.cam.transform.position; night.enabled = dark > .01f; if (night.enabled) { night.transform.position = new Vector3(cam.x, cam.y, 0); night.transform.localScale = new Vector3(60, 40, 1); night.color = Dark.A(dark * .95f); } warm.transform.position = mid; warm.transform.localScale = Vector3.one * 7; warm.color = Gold.A(dark * .16f); warmB.transform.position = U.W(bead.cx, bead.cy); warmB.transform.localScale = Vector3.one * 5; warmB.color = Light.A(dark * .12f); warmG.transform.position = U.W(ga.x, ga.y); warmG.transform.localScale = Vector3.one * 5; warmG.color = Ghost.A(ghostOn ? dark * .16f : 0);
            for (int i = 0; i < pillars.Length; i++) if (pillars[i].enabled) { float k = live / .42f; if (live <= 0) { pillars[i].enabled = false; continue; } pillars[i].transform.localScale = new Vector3((ColW - 12) / 32 / 4 * (.6f + .5f * Mathf.Min(1, (1 - k) * 8)), (GY - arena.y) / 32 / 16, 1); pillars[i].color = Color.white.A(Mathf.Clamp01(k * 2.2f)); }
            calm.enabled = safe >= 0 && fight; if (calm.enabled) { float X = L0 + (arena.w - pillars.Length * ColW) / 2 + (safe + .5f) * ColW; calm.transform.position = U.W(X, (arena.y + GY) / 2); calm.transform.localScale = new Vector3(ColW / 32 / 4, (GY - arena.y) / 32 / 16, 1); calm.color = new Color(.45f, .62f, 1, .2f + .2f * safeK); }
            sunrise.transform.position = mid; sunrise.transform.localScale = Vector3.one * (12 + dawnK * 60); sunrise.color = Palette.Css("#ffd9a0").A(dawnK * .75f);
        }
    }
}
