using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The hollow at the middle of the Strand, which learned to want: a horned bead for a face, a long neck of thread, a cloak with nobody in it, and two arms made of needles.
    /// Drifting, the cloak hangs; when it strikes or closes, the whole length of it streams out along the way the head went, and only then does it bite.
    /// It hunts with its own length: rings Bead, cages Bead, copies Bead. Wherever it overreaches it knots, and then it can be struck.
    /// It came in through the place where the moon was. That hole stays, and opens with every phase: it takes the ledges, then the floor, and at the end it breathes in.
    /// And it has hold of Bead's own thread. The first time Bead can only be pulled. After that it is a tug of war, and Bead can win it.
    [BossId("hollowthread")]
    public class HollowThread : Boss
    {
        const float Gap = 16, Mid = .875f; const int Most = 46; static readonly Color Void = Palette.Css("#c9a4ff"), Ink = Palette.Css("#0a0614"), Pale = Palette.Css("#efe4ff"), Warm = Palette.Css("#ffe6a8");
        struct Past { public float x, y; public int f; public Box? atk; }
        readonly List<Vector2> path = new List<Vector2>(); readonly Vector2[] seg = new Vector2[Most]; readonly List<Past> hist = new List<Past>(); readonly List<Line> lines = new List<Line>();
        int nSeg = 36, count, crack; float hd = -PI / 2, knot, knotC, bindT, jaw, limp, limpC, open, orbit, shedGlow, maskFlash, split, eruptX, eruptT, eruptMax = 1, coilK; bool under, harmless, freeze, coilOn, zig, biting; float bite; const int Neck = 6; readonly Vector2[] bod = new Vector2[Most], hang = new Vector2[Most], was = new Vector2[Most]; float hangK = 1, side = -1, cast; Vector2 sho; Vector2 coilC, home, from0; float coilGap, coilW; const float CoilR = 185; Pits pits; Vector2 look2; readonly List<Vector2> shedAt = new List<Vector2>();

        public HollowThread(Game g, Marker m) : base(g, m, new BossCfg { id = "hollowthread", music = "boss_hollow", w = 56, h = 56, air = true, glints = 0, introTime = 2, staged = true, meet = 8.4f, stagger = 95, staggerWindow = 2.5f, staggerTime = 1.4f, warn = Void })
        {
            if (dead) return; noPhysics = true; faceTurns = false; if (!echo) trigger = new Box(-99, -99, 1, 1); home = new Vector2(cx, cy); look2 = home; for (int i = 0; i < 60; i++) path.Add(new Vector2(cx, cy + 240 - i * 4)); Rebuild(); sho = new Vector2(cx + 60, cy); for (int i = 0; i < Most; i++) hang[i] = was[i] = new Vector2(sho.x + (i - Neck) * 3, cy + (i - Neck) * 15); for (int i = 0; i < 6; i++) Hang(1 / 60f); if (rig != null) Collect(); if (room.look == "cradle") foreach (var q in g.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "cradle/moon") { sky = q; sky.color = sky.color.A(0); }
        }

        // ================================================================= the body follows the way the head went
        float G => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float MidX => arena.x + arena.w / 2; void SetC(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        void Rebuild()
        {
            float need = Gap, X = cx, Y = cy; int n = 0; for (int i = path.Count - 1; i >= 0 && n < nSeg; i--) { var q = path[i]; float d = Hypot(q.x - X, q.y - Y); while (d >= need && n < nSeg) { float k = need / d; X += (q.x - X) * k; Y += (q.y - Y) * k; seg[n++] = new Vector2(X, Y); d = Hypot(q.x - X, q.y - Y); need = Gap; } need -= d; X = q.x; Y = q.y; } while (n < nSeg) seg[n++] = new Vector2(X, Y);
        }
        /// Where the neck and the cloak are: hanging from the shoulders it carries behind its head, or streaming after the head along its path.
        void Hang(float dt)
        {
            bool along = under || freeze || coilOn || biting && limp < .3f && mode == "fight"; hangK = Mathf.MoveTowards(Lerp(hangK, along ? 0 : 1, U.Damp(along ? 15 : 5, dt)), along ? 0 : 1, dt * .4f); float dx = bead.cx - cx; if (mode is "idle") dx = -1; if (Abs(dx) > 30) side = Mathf.MoveTowards(side, dx < 0 ? -1 : 1, dt * 5);
            var to = new Vector2(cx - side * (52 + 22 * limp), cy - 6 - 26 * limp - (tele > 0 ? 12 : 0)); sho = Vector2.Lerp(sho, to, U.Damp(10, dt)); var far = sho - to; if (far.magnitude > 70) sho = to + far.normalized * 70; sho.y = Min(sho.y, G - 64); if (hangK < .06f) { for (int i = Neck; i < nSeg; i++) hang[i] = was[i] = seg[i]; sho = seg[Neck]; }
            Vector2 a = new Vector2(cx, cy - 6), b = new Vector2(cx - side * 6, cy - 58), c = new Vector2(sho.x + side * 6, sho.y - 52); for (int i = 0; i <= Neck; i++) { float u = (i + 1f) / (Neck + 1), v = 1 - u; hang[i] = v * v * v * a + 3 * v * v * u * b + 3 * v * u * u * c + u * u * u * sho; } was[Neck] = hang[Neck];
            for (int i = Neck + 1; i < nSeg; i++) { var h = hang[i]; var vel = (h - was[i]) * .8f; was[i] = h; h += vel + new Vector2(Sin(age * 1.3f - i * .22f) * 26, i < Neck + 8 ? 5600 : 4200) * dt * dt; var d = h - hang[i - 1]; float m = d.magnitude; h = hang[i - 1] + (m > .01f ? d / m : Vector2.up) * Gap; float lay = G - 20; if (h.y > lay) { h.y = lay; float dy = lay - hang[i - 1].y; h.x = hang[i - 1].x + (d.x * side > 4 ? side : -side) * Mathf.Sqrt(Max(0, Gap * Gap - dy * dy)); } hang[i] = h; }
            float k = hangK * hangK * (3 - 2 * hangK); for (int i = 0; i < nSeg; i++) bod[i] = Vector2.Lerp(seg[i], hang[i], k);
            var raw = bod[Neck + 1]; for (int i = Neck + 2; i < nSeg; i++) { Vector2 u = bod[i - 1] - bod[i - 2], d = bod[i] - raw; raw = bod[i]; float bend = Vector2.SignedAngle(u, d); if (Abs(bend) < 13 || u.sqrMagnitude < 1) { bod[i] = bod[i - 1] + d; if (!under && !freeze && bod[i].y > G - 20) bod[i].y = G - 20; continue; } bend = Clamp(bend, -13, 13) * Mathf.Deg2Rad; u.Normalize(); bod[i] = bod[i - 1] + new Vector2(u.x * Cos(bend) - u.y * Sin(bend), u.x * Sin(bend) + u.y * Cos(bend)) * Min(Gap, d.magnitude); if (!under && !freeze && bod[i].y > G - 20) bod[i].y = G - 20; }
        }
        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; if (mode is "intro" or "fight" or "dying") { look2 = Vector2.Lerp(look2, new Vector2(cx, Min(cy, G - 130)), U.Damp(3.2f, dt)); g.cam.foe = look2; }
            if (mode == "dying") { limp = 1; if (dieT > .5f) SetC(cx, Min(G - 60, cy + 90 * dt)); }
            var last = path[path.Count - 1]; if (!freeze && Hypot(last.x - cx, last.y - cy) > 3) { path.Add(new Vector2(cx, cy)); if (path.Count > 420) path.RemoveAt(0); } else if (under && !freeze && mode == "fight") { zig = !zig; path.Add(new Vector2(cx, cy + (zig ? 24 : 0))); if (path.Count > 420) path.RemoveAt(0); } Rebuild(); hist.Add(new Past { x = bead.cx, y = bead.cy, f = bead.m.facing, atk = bead.AttackBox() }); if (hist.Count > 200) hist.RemoveAt(0);
            Hang(dt); Hole(dt); cast = Max(0, cast - dt); jaw = Max(0, jaw - dt * 2); open = Max(0, open - dt); eruptT = Max(0, eruptT - dt * speedMul); maskFlash = Max(0, maskFlash - dt * 1.5f); limpC += (limp - limpC) * U.Damp(6, dt); knotC += (knot - knotC) * U.Damp(knot > 0 ? 14 : 7, dt);
        }
        protected override void Think(float dt)
        {
            if (lift > 0 && !bead.m.grounded && bead.m.mode == BeadMotor.Mode.Normal) { bead.m.vy -= BeadMotor.Gravity * .62f * lift * dt; if (bead.m.vy > 210) bead.m.vy = Lerp(bead.m.vy, 210, .2f); }   // the hole is breathing in: everything weighs less
            if (bindT <= 0) return; bindT -= dt; var b = bead.m; b.vx = Clamp(b.vx, -120, 120); if (b.vy < -420) b.vy = -420; if (b.mode is BeadMotor.Mode.Dash or BeadMotor.Mode.Comet) b.mode = BeadMotor.Mode.Normal;
        }
        protected override void Idle(float dt) { float a = anim * 1.1f; SetC(home.x + Cos(a) * 92, home.y + Sin(a * 2) * 40); hd = a + PI / 2; }
        protected override void OnStart()
        {
            home = new Vector2(cx, Max(cy, G - 285)); Wide(1.12f); from0 = HoleAt; if (Met) { holeTo = .5f; Day(.4f); bodyA = 0; faceA = big = eyeA[0] = eyeA[1] = 1; Take(170); Gather(HoleAt); return; }
            bead.Halt(); bead.m.Release(); beadAt = new Vector2(bead.cx, bead.cy); faceA = bodyA = eyeA[0] = eyeA[1] = 0; big = 2.15f; holeTo = .14f; Gather(HoleAt); Mood("#8f84dc", .34f, 1.1f);
        }
        /// All of it in one place, ready to pour out of there.
        void Gather(Vector2 at) { SetC(at.x, at.y); Jumped(); path.Clear(); for (int i = 0; i < 60; i++) path.Add(at); Rebuild(); sho = at; for (int i = 0; i < Most; i++) hang[i] = was[i] = bod[i] = at; foreach (var q in fronds) if (q != null) for (int j = 0; j < q.p.Length; j++) q.p[j] = U.W(at.x, at.y); for (int i = 0; i < 2; i++) palm[i] = at; }
        Vector2 beadAt; readonly float[] eyeA = { 1, 1 }; static readonly float[] Pulls = { 2.1f, 2.8f, 3.45f };
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float a) => t > a && t - dt <= a; var H = HoleAt; if (Met)
            {   // a thread of Bead's goes tight, snaps, and it is here
                if (t < .55f) { redK = Mathf.Clamp01(t / .35f); slack = 1 - redK; redTo = H; SetC(H.x, H.y); } if (At(.55f)) Snap(H); if (t > .55f) Pour(t - .55f, 1.45f); if (At(1.2f)) Cry(); return;
            }
            // what is wrong is that Bead's own thread starts to pull
            if (t < 7.1f)
            {
                SetC(H.x, H.y); if (Rnd() < .35f) { float a = Rnd() * TAU, r = Rand(120, 420); fx.Fluff(H.x + Cos(a) * r, H.y + Sin(a) * r, 1, Palette.Cotton.A(.8f), r * 1.1f, a + PI, .1f, .16f, .8f); } redTo = H; redK = Mathf.Clamp01((t - 1) / .9f); if (At(1)) Sfx("rustle", .9f, .6f); if (At(1.95f)) Sfx("hang", 1.2f, .6f); bead.Halt();
                slack = t < 1.7f ? 1 : t < 2.1f ? 1 - (t - 1.7f) / .4f : t < 3.9f ? .22f : 0; for (int i = 0; i < 3; i++) { float k = (t - Pulls[i]) / .38f; if (At(Pulls[i])) { beadAt.x = bead.cx; Sfx("whip", .7f, .55f); g.cam.Kick(H.x > bead.cx ? 3 : -3, 0); bead.Impulse(1.25f, .8f); fx.Dust(bead.cx, bead.cy + 10, 5, look.dust, 120); } if (k < 0 || k > 1) continue; slack = 0; float to = i == 2 ? H.x : Lerp(beadAt.x, H.x, i == 0 ? .34f : .55f); room.MoveX(ref bead.m.b, Lerp(beadAt.x, to, 1 - (1 - k) * (1 - k)) - bead.cx); }
                if (At(3.95f)) { beadAt = new Vector2(bead.cx, bead.cy); holeTo = 1.62f; Take(170); Sfx("whip", 1, .5f); Sfx("charge", .6f, .5f); Mood("#8a78e6", .3f, 1); } if (t > 3.95f) { float k = Ease(Mathf.Clamp01((t - 3.95f) / 1.15f)); bead.m.vx = bead.m.vy = 0; bead.m.b.x = Lerp(beadAt.x, H.x, k) - bead.m.b.w / 2 + Sin(t * 2.6f) * 5 * k; bead.m.b.y = Lerp(beadAt.y, H.y + 152, k) - bead.m.b.h / 2; if (Rnd() < .3f) fx.Bits(Rand(H.x - 500, H.x + 500), G - 6, 1, look.dust, 260, -1.57f, .5f, .16f, 1.2f); }
                if (At(5.2f)) Sfx("tick", 1.2f, .5f); if (At(5.6f)) Sfx("tick", 1.2f, .45f); eyeA[0] = Mathf.Clamp01((t - 5.2f) / .12f); eyeA[1] = Mathf.Clamp01((t - 5.6f) / .12f); faceA = Mathf.Clamp01((t - 5.8f) / .5f); if (At(5.9f)) Sfx("rustle", .7f, .5f); headTilt = 13 * Ease(Mathf.Clamp01((t - 6.05f) / .4f)); if (t > 6.6f) jaw = Mathf.Clamp01((t - 6.6f) / .35f);
                bool near = t > 3.9f; var see = near ? new Vector2(H.x, H.y + 44) : new Vector2(Lerp(bead.cx, H.x, .5f), G - 240); if (t > 5.8f) redTo = Vector2.Lerp(H, new Vector2(H.x + 26, H.y + 84), Mathf.Clamp01((t - 5.8f) / .5f)); g.cam.focus = see; g.cam.focusZoom = near ? .72f : 1.12f; return;
            }
            if (At(7.1f)) { jaw = 0; headTilt = 0; Snap(new Vector2(H.x + 20, H.y + 80)); bead.m.vy = -60; Reveal(null, .8f); Cry(); holeTo = .5f; Day(.3f); eyeA[0] = eyeA[1] = faceA = 1; }
            Pour(t - 7.1f, 1.3f); g.cam.focus = new Vector2(H.x, H.y + 150); g.cam.focusZoom = 1.02f; if (t > 8.25f) g.cam.focus = null;
        }
        /// Out of the hole in a widening turn, the whole length of it after the head.
        void Pour(float t, float T) { bodyA = 1; big = Lerp(big, 1, .12f); var H = HoleAt; float k = Mathf.Clamp01(t / T), a = PI / 2 + side * t * 4.4f, r = Mathf.Sqrt(k) * 250; SetC(H.x + Cos(a) * r * 1.35f, H.y + 40 * k + Sin(a) * r * .62f); ClampIn(); hd = a + side * PI / 2; if (Rnd() < .6f) fx.Bits(H.x, H.y, 1, Ink, 300, 0, TAU, .28f, .8f); jaw = Max(jaw, .7f * (1 - k)); }
        void Snap(Vector2 at) { redK = 0; redTo = null; Sfx("slash", 1.2f); Sfx("whip", 1.2f, 1.2f); for (float u = 0; u < 1; u += .09f) fx.Bits(Lerp(bead.cx, at.x, u), Lerp(bead.cy, at.y, u), 1, Palette.Red, 150); }
        void Cry() { Sfx("screech", 1.3f); if (Met) Sfx("bossRoar", 1, .7f); g.hud.Flash(Ink.A(.55f), .4f); Shake(10, .8f); g.cam.Punch(1); maskFlash = 1; fx.Ring(HoleAt.x, HoleAt.y, 30, 620, .9f, Void); }

        // ================================================================= the hole where the moon was, and what is strung from it
        /// A cord of its own that it has hung up in place of a ledge. up: which end goes back up to the hole (-1 left, 1 right, 0 both).
        class Span { public DynSolid solid; public LineRenderer l; public float x0, x1, y, k, twang; public int up; public bool on; public float fall; }
        class Stray { public LineRenderer l; public Vector2 from; public float ph, k, lean; public int phase; }
        SpriteRenderer hole, swirl; float holeK, holeTo, pulse, faceA = 1, bodyA = 1, big = 1, headTilt, redK, slack = 1, lift, liftC, strain; Vector2? redTo; LineRenderer red; readonly List<Span> spans = new List<Span>(); readonly List<Stray> strays = new List<Stray>(); bool torn_;
        Vector2 HoleAt => new Vector2(MidX, Max(arena.y + 150, G - 424));
        void Day(float sec = 1) { if (phase >= 3) Mood("#a48cff", .6f, sec); else if (phase == 2) Mood("#a893f0", .66f, sec); else Mood("#c3bcff", .86f, sec); }
        /// The ledges come apart, the threads of them go up into the hole, and three cords of its own are strung where they were.
        IEnumerator Restring()
        {
            if (torn_) yield break; torn_ = true; float W = arena.w; foreach (var (a, b, Y, up) in new[] { (L0, L0 + W * .33f, G - 150, 1), (MidX - W * .13f, MidX + W * .13f, G - 296, 0), (L1 - W * .33f, L1, G - 150, -1) }) { var q = new Span { x0 = a, x1 = b, y = Y, up = up, solid = new DynSolid { oneway = true, active = false, box = new Box(a, Y, b - a, 12) }, l = Art.Thread(stuff, .1f, Art.Deco + 3) }; q.l.sharedMaterial = RopeM; q.l.textureScale = new Vector2(.48f, 1); q.l.widthMultiplier = .4f; q.l.enabled = false; q.l.numCornerVertices = 3; room.dyn.Add(q.solid); spans.Add(q); }
            Take(9999); Sfx("unravel", 1.2f, .8f); yield return .35f; foreach (var q in spans) { q.on = true; q.twang = 1; Warn(q.x0, q.y - 5, q.x1 - q.x0, 12, .6f, Pale); Sfx("whip", .8f, .7f); yield return .14f; } yield return .35f;
        }
        /// The ledges within `r` px of the middle come undone and go up into the hole.
        void Take(float r)
        {
            for (int ty = Tile(arena.y); ty < FloorTy; ty++) for (int tx = Tile(arena.x); tx <= Tile(L1 - 1); tx++) if (room.In(tx, ty) && room.g[tx, ty] == '=' && Abs(tx * 32 + 16 - MidX) < r) { int n = 0; while (room.In(tx + n, ty) && room.g[tx + n, ty] == '=') { float X = (tx + n) * 32 + 16, Y = ty * 32 + 8, an = Atan2(HoleAt.y - Y, HoleAt.x - X); fx.Bits(X, Y, 4, look.dust, 620, an, .5f, .3f, 1); fx.Fluff(X, Y, 2, Palette.Cotton, 520, an, .4f, .3f, .9f); n++; } Carve(tx, ty, n, 1, ' '); }
        }
        void Hole(float dt)
        {
            holeK = Lerp(holeK, holeTo, U.Damp(holeTo > holeK ? 2.6f : 4, dt)); liftC = Lerp(liftC, lift, U.Damp(5, dt)); if (!sky && room.look == "cradle" && mode != "dying") foreach (var q in g.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "cradle/moon") { sky = q; sky.color = sky.color.A(0); }
            foreach (var q in spans) { if (q.on) q.k = Min(1, q.k + dt * 2.2f); q.solid.active = q.k >= 1 && mode != "dying"; if (mode == "dying" && dieT > .3f) { q.fall += dt; q.y += 1500 * q.fall * dt; q.l.startColor = q.l.endColor = Color.white.A(Mathf.Clamp01(1.3f - q.fall * 1.6f)); } q.twang = Max(0, q.twang - dt * 1.3f); if (bead.m.grounded && !bead.m.wasGrounded && Abs(bead.m.b.y + bead.m.b.h - q.y) < 3 && bead.cx > q.x0 && bead.cx < q.x1) q.twang = Max(q.twang, .55f); }
            if (mode == "dying") holeTo = 0; if (lift > 0 && Rnd() < .7f) { float X = Rand(L0, L1); fx.Bits(X, G - 4, 1, look.dust, 420, -1.57f, .3f, .2f, 1.3f); if (Rnd() < .4f) fx.Fluff(X, G - Rand(0, 200), 1, Palette.Cotton, 340, Atan2(HoleAt.y - G, HoleAt.x - X), .3f, .25f, 1.2f); }
        }
        void DrawHole(float dt)
        {
            var H = HoleAt; float beat = 1 + Sin(age * 1.7f) * .02f + pulse * (.08f + Sin(age * 9) * .03f) + maskFlash * .12f; hole.enabled = swirl.enabled = holeK > .02f; hole.transform.position = swirl.transform.position = U.W(H.x, H.y); hole.transform.localScale = Vector3.one * (holeK * beat); hole.transform.localRotation = Quaternion.Euler(0, 0, age * 5); swirl.transform.localScale = Vector3.one * (holeK * beat * .86f); swirl.transform.localRotation = Quaternion.Euler(0, 0, -age * (38 + 120 * liftC)); swirl.color = Color.white.A(.55f + .35f * liftC); float R = 330 / 100f * 32 * holeK;
            foreach (var q in strays)
            {
                q.k = Mathf.MoveTowards(q.k, mode != "dying" && phase >= q.phase && (mode == "fight" || Revealed) ? 1 : 0, dt * .8f); q.l.enabled = q.k > .02f; if (!q.l.enabled) continue; q.l.startColor = q.l.endColor = Color.Lerp(Palette.Css("#8f88c8"), Color.white, .3f + .5f * liftC).A(.85f); var end = H + (q.from - H).normalized * (R * .8f); var c = new Vector2(Lerp(q.from.x, H.x, .28f) + q.lean, Lerp(q.from.y, H.y, .66f)); for (int i = 0; i < 16; i++) { float u = i / 15f * q.k, v = 1 - u; var p = v * v * q.from + 2 * v * u * c + u * u * end; float w = Sin(u * 11 - age * (3 + 6 * liftC) + q.ph) * 7 * Sin(u * PI); q.l.SetPosition(i, U.W(p.x + w, p.y + w * .5f)); } }
            foreach (var q in spans)
            {
                q.l.enabled = q.k > .01f; if (!q.l.enabled) continue; const int N = 26; q.l.positionCount = N; float len = q.x1 - q.x0, upL = q.up == 0 ? .5f : .34f; for (int i = 0; i < N; i++)
                {   // the part that can be stood on is straight; past it the cord climbs to the hole
                    float u = i / (N - 1f), a = q.up <= 0 ? upL * .5f : 0, b = q.up >= 0 ? 1 - upL * .5f : 1; if (q.up == 0) { a = .25f; b = .75f; } else if (q.up < 0) { a = .34f; b = 1; } else { a = 0; b = .66f; } Vector2 p; if (u < a) { var from = H + new Vector2(q.x0 < H.x ? -.6f : .75f, .5f) * R; float k = u / a; p = Vector2.Lerp(from, new Vector2(q.x0, q.y), k) + new Vector2(0, Sin(k * PI) * 34); } else if (u > b) { var to = H + new Vector2(q.x1 > H.x ? .6f : -.75f, .5f) * R; float k = (u - b) / (1 - b); p = Vector2.Lerp(new Vector2(q.x1, q.y), to, k) + new Vector2(0, Sin(k * PI) * 34); } else { float k = (u - a) / (b - a); p = new Vector2(q.x0 + len * k, q.y + 5 + Sin(k * PI) * Sin(age * 34) * 7 * q.twang); }
                    float grow = q.k; if (grow < 1) p = Vector2.Lerp(H, p, 1 - (1 - grow) * (1 - grow)); q.l.SetPosition(i, U.W(p.x, p.y));
                }
            }
            red.enabled = redTo != null && redK > .01f; if (!red.enabled) return; var A = new Vector2(bead.cx, bead.cy - 4); var B = Vector2.Lerp(A, redTo.Value, Ease(redK)); var n = new Vector2(-(B - A).y, (B - A).x).normalized; float L = (B - A).magnitude; for (int i = 0; i < 24; i++) { float u = i / 23f; var p = Vector2.Lerp(A, B, u); p += n * (Sin(u * PI) * (Sin(u * 5 - age * 3.4f) * 26 * slack + Sin(age * 70 + u * 6) * 3.4f * strain)); p.y += Sin(u * PI) * slack * Min(130, L * .3f); red.SetPosition(i, U.W(p.x, p.y)); } red.widthMultiplier = .17f - .05f * strain; red.startColor = red.endColor = Color.Lerp(Color.white, new Color(1.9f, 1.5f, 1.4f), strain * (.5f + .5f * Sin(age * 24)));
        }

        protected override void OnInterrupt()
        {
            coilOn = freeze = harmless = noStagger = false; lift = pulse = strain = redK = 0; redTo = null; slack = 1; if (mode == "fight") Day(.6f); shedAt.Clear(); shedGlow = limp = bindT = eruptT = knot = 0; if (under) { under = false; SetC(cx, Min(cy, G - 90)); path.Add(new Vector2(cx, cy)); Jumped(); } if (mode == "fight") hittable = true; foreach (var s in lines) s.dead = true; lines.Clear(); if (silk != null) silk.Drop(); silk = null; if (eyeOn != null) { eyeOn = null; g.cam.focus = null; } foreach (var q in plumb) q.dead = true; plumb.Clear();
        }
        protected override void OnPhase(int n) => Interrupt(PhaseShift(n));

        // ================================================================= ways of moving
        void ClampIn(float m = 40) => SetC(Clamp(cx, L0 + m, L1 - m), Clamp(cy, arena.y + m, under ? G + 96 : G - 24));
        IEnumerator Steer(Func<Vector2> to, float speed, float turn, float T, float stop = 0)
        {
            biting = false; int n = Mathf.RoundToInt(T / speedMul * 60); for (int i = 0; i < n; i++) { var t = to(); float d = Mathf.DeltaAngle(hd * 57.29578f, Atan2(t.y - cy, t.x - cx) * 57.29578f) / 57.29578f; hd += Clamp(d, -turn / 60, turn / 60); float s = speed * speedMul / 60; SetC(cx + Cos(hd) * s, cy + Sin(hd) * s); ClampIn(); if (stop > 0 && Hypot(t.x - cx, t.y - cy) < stop) yield break; yield return null; }
        }
        IEnumerator Steer(float X, float Y, float speed, float turn, float T, float stop = 0) => Steer(() => new Vector2(X, Y), speed, turn, T, stop);
        IEnumerator Straight(float a, float speed, float T) { biting = true; hd = a; int n = Mathf.RoundToInt(T / speedMul * 60); float s = speed * speedMul / 60; for (int i = 0; i < n; i++) { SetC(cx + Cos(a) * s, cy + Sin(a) * s); ClampIn(30); yield return null; } }
        IEnumerator Prowl(float T, float r = 250) { orbit = Atan2(cy - bead.cy, cx - bead.cx); int dir = Rnd() < .5f ? -1 : 1; return Steer(() => { orbit += dir * 2.2f / 60; return new Vector2(bead.cx + Cos(orbit) * r, Min(G - 70, bead.cy - 60 + Sin(orbit) * r * .6f)); }, 520, 6, T); }
        IEnumerator Frames(float T, Action<float> f = null) { int n = Mathf.Max(1, Mathf.RoundToInt(T / speedMul * 60)); for (int i = 1; i <= n; i++) { f?.Invoke(i / (float)n); yield return null; } }
        static float Ease(float t) => t < .5f ? 2 * t * t : 1 - 2 * (1 - t) * (1 - t);
        /// Where to sag to: solid ground, if the floor has come undone.
        float RestX(float X) { X = Clamp(X, L0 + 80, L1 - 80); if (pits != null) foreach (var q in pits.at) if (X > q.x - 40 && X < q.y + 40) return X - q.x < q.y - X ? q.x - 70 : q.y + 70; return X; }
        /// The nearest place where there is cloth to come up through (not the doorway in the floor).
        float Dig(float X) { X = Clamp(X, L0 + 50, L1 - 50); bool Ok(float q) => q > L0 + 40 && q < L1 - 40 && room.AtPx(q - 40, G + 12) == '#' && room.AtPx(q + 40, G + 12) == '#' && room.AtPx(q, G + 70) == '#'; for (float d = 0; d < 260; d += 12) { if (Ok(X + d)) return X + d; if (Ok(X - d)) return X - d; } return X; }
        Vector2 End(float a, float d) => new Vector2(Clamp(cx + Cos(a) * d, L0 + 30, L1 - 30), Clamp(cy + Sin(a) * d, arena.y + 30, G - 24));
        void Shards(float X, float Y, int n, float speed, float ang = -1.57f, float spread = TAU) { fx.Bits(X, Y, n, Ink, speed, ang, spread, .34f, .8f); fx.Bits(X, Y, n / 3, Void, speed * .8f, ang, spread, .2f, .7f); }

        // ================================================================= choosing
        Attack A(string n, Func<IEnumerator> f, float w, Func<bool> c = null) => new Attack(n, () => { count++; return f(); }, w, c);
        protected override IEnumerable<Attack> Attacks()
        {
            bool due = count >= 4; float k = due ? 0 : 1; yield return new Attack("gasp", () => { count = 0; return Gasp(); }, due ? 1 : 0); yield return A("lash", () => Lash(), 3 * k); yield return A("coil", () => Coil(), 2.6f * k); yield return A("bind", Bind, 1.6f * k); yield return A("breach", Breach, 2.2f * k, () => phase < 3); yield return A("shed", Shed, 1.8f * k);
            yield return A("ribbons", Ribbons, (phase > 1 ? 2.8f : 2.2f) * k, () => phase < 3 && LastAttack != null); yield return A("taut", Taut, 2.2f * k, () => phase >= 2); yield return A("mirror", Mirror, 1.6f * k, () => phase >= 2 && !g.ents.Exists(e => e is Double && !e.dead)); yield return A("surge", Surge, 2.2f * k, () => phase >= 3); yield return new Attack("tug", Tug, 2.6f * k); yield return new Attack("inhale", Inhale, 2.8f * k, () => phase >= 3);
        }

        // ---------------------------------------------------------------- LASH: rears back, then strikes along the line it showed. It snags on itself after
        IEnumerator Lash(int times = 0)
        {
            if (times == 0) times = phase; yield return Prowl(.45f); var warns = new[] { .55f, .36f, .75f };   // quick, quick, wait for it
            for (int i = 0; i < times; i++)
            {
                float away = Atan2(cy - bead.cy, cx - bead.cx), warn = warns[i], aim = 0; tele = warn; Sfx("rustle"); var q = WarnLine(cx, cy, cx, cy, 44, warn); yield return Frames(warn, k => { jaw = 1; SetC(cx + Cos(away) * 90 / 60 / warn, cy + Sin(away) * 90 / 60 / warn); ClampIn(); if (k < .75f) aim = Atan2(bead.cy - cy, bead.cx - cx); hd = aim; q.a = new Vector2(cx, cy); q.b = End(aim, 486); });
                Sfx("whip", 1.2f); jaw = 1; yield return Straight(aim, 1350, .36f); Shake(3, .12f); if (cy > G - 60) fx.Dust(cx, G, 6, look.dust, 220); if (i < times - 1) yield return Steer(MidX, G - 300, 600, 7, .22f);
            }
            open = .6f; limp = .5f; yield return Frames(.6f, k => hd += Sin(k * 30) * .04f); limp = 0; yield return Steer(MidX, G - 300, 600, 7, .25f);
        }

        // ---------------------------------------------------------------- COIL: rings Bead with itself. Where head and tail do not meet there is a way out, marked in gold
        IEnumerator Coil(bool again = false)
        {
            const float r = CoilR; var c = coilC = new Vector2(Clamp(bead.cx, L0 + r + 50, L1 - r - 50), Clamp(bead.cy - 30, arena.y + r + 50, G - 70)); int dir = Rnd() < .5f ? 1 : -1; float frac = Min(.8f, nSeg * Gap / (TAU * r)); coilGap = Pick(PI, 0, -PI / 2, -PI * .25f, -PI * .75f); coilW = (1 - frac) * TAU; coilK = 0; coilOn = true;
            float aEnd = coilGap - dir * (1 - frac) * PI, lap = frac * TAU + .5f, a = aEnd - dir * lap; Vector2 At(float q) => new Vector2(c.x + Cos(q) * r, Min(c.y + Sin(q) * r, G - 24)); tele = .5f; jaw = 1; Sfx("rustle"); var from = At(a); yield return Steer(from.x, from.y, 1100, 12, .55f, 30);
            Sfx("whip"); biting = true; float step = 1300 * speedMul / 60 / r; for (int i = 0; i < 200 && dir * (aEnd - a) > 0; i++) { a += dir * step; var q = At(a); SetC(q.x, q.y); hd = a + dir * PI / 2; coilK = .35f * (1 - dir * (aEnd - a) / lap); yield return null; }
            float hold = phase >= 3 ? .42f : phase >= 2 ? .5f : .6f; tele = hold; Sfx("charge"); yield return Frames(hold, k => { hd = Atan2(c.y - cy, c.x - cx); jaw = 1; coilK = .35f + .65f * k; });
            coilOn = false; freeze = true; var snap = path.ToArray(); var h0 = new Vector2(cx, cy); Sfx("slam", 1.2f); yield return Frames(.32f, k => { float s = 1 - .86f * Ease(k); for (int i = 0; i < snap.Length && i < path.Count; i++) path[i] = c + (snap[i] - c) * s; SetC(c.x + (h0.x - c.x) * s, c.y + (h0.y - c.y) * s); }); freeze = false; Shake(8, .3f); g.HitStop(.05f); Shards(c.x, c.y, 18, 300); fx.Ring(c.x, c.y, 20, 140, .35f, Void);
            if (phase >= 3 && !again) { yield return .3f; Chain(() => Coil(true)); yield break; }   // whips loose and does it again
            limp = knot = 1; open = 1; yield return Frames(1, k => hd += .08f); limp = knot = 0; yield return Steer(cx, G - 320, 700, 6, .4f);   // knotted on itself
        }

        // ---------------------------------------------------------------- BIND: loops that cling. Caught, Bead can barely move, and it strikes
        /// A loop of its thread, thrown. It pays out a cord behind it and leaves rings of itself in the air.
        class Loop : Shot
        {
            readonly HollowThread o_; readonly LineRenderer cord; readonly SpriteRenderer[] echo = new SpriteRenderer[3]; readonly SpriteRenderer glow; readonly Vector2[] p = new Vector2[22]; readonly Vector2[] old = new Vector2[30]; int n;
            public Loop(HollowThread o, float X, float Y, float VX, float VY) : base(o.g, X, Y, VX, VY, new Opt { art = "shot/hollowthread_loop", r = 13, life = 3.2f, homing = 1.3f, ignoreWalls = true, tint = Color.white })
            {
                o_ = o; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(X, Y); cord = Art.Thread(g.actors, .1f, Art.Actor + 6); cord.sharedMaterial = PaleM; cord.textureScale = new Vector2(1.1f, 1); cord.widthMultiplier = .15f; cord.widthCurve = AnimationCurve.Linear(0, 1, 1, .15f); cord.positionCount = p.Length; for (int i = 0; i < 3; i++) { echo[i] = Art.Put(g.actors, "shot/hollowthread_loop", Art.Actor + 5, U.W(X, Y)); echo[i].color = Color.clear; } glow = Art.Put(tr, "fx/soft", Art.Actor + 4, default, 1.7f, 0, false); glow.color = Void.A(.4f);
            }
            public override void Gone() { base.Gone(); if (cord) Kit.Kill(cord.gameObject); foreach (var q in echo) if (q) Kit.Kill(q.gameObject); }
            public override void OnHitPlayer() { o_.bindT = 1.1f; g.snd.Play("tangleHit"); base.OnHitPlayer(); }
            public override void Render(float a, float dt)
            {
                base.Render(a, dt); float k = 1.4f + .12f * Sin(age * 13); tr.localScale = new Vector3(k, 2.8f - k, 1); tr.localRotation = Quaternion.Euler(0, 0, age * 260); p[0] = new Vector2(cx, cy); for (int i = 1; i < p.Length; i++) { var d = p[i] - p[i - 1]; float m = d.magnitude; p[i] = p[i - 1] + (m > 11 ? d / m * 11 : d); } for (int i = 0; i < p.Length; i++) { float u = i / (p.Length - 1f), w_ = Sin(i * .75f - age * 17) * 7 * Mathf.Min(1, i * .25f); var d = i > 0 ? (p[i] - p[i - 1]).normalized : Vector2.right; cord.SetPosition(i, U.W(p[i].x - d.y * w_, p[i].y + d.x * w_)); } cord.startColor = Color.white; cord.endColor = Void.A(0);
                if (dt > 0) { old[n % old.Length] = p[0]; n++; } for (int i = 0; i < 3; i++) { int b_ = (i + 1) * 7; if (n <= b_ + 1) continue; var q = old[(n - 1 - b_) % old.Length]; echo[i].transform.position = U.W(q.x, q.y); echo[i].transform.localRotation = Quaternion.Euler(0, 0, age * 260 - 30 * (i + 1)); echo[i].transform.localScale = Vector3.one * (1.4f + .35f * (i + 1)); echo[i].color = Void.A(.34f - .1f * i); }
            }
        }
        IEnumerator Bind()
        {
            yield return Prowl(.4f, 300); tele = .7f; Sfx("charge"); WarnCircle(cx, cy, 44, .7f); yield return Frames(.7f, k => jaw = 1); int n = phase >= 2 ? 4 : 3; for (int i = 0; i < n; i++) { float a = Atan2(bead.cy - cy, bead.cx - cx) + (i - (n - 1) / 2f) * .5f; jaw = 1; g.Add(new Loop(this, cx, cy, Cos(a) * 330, Sin(a) * 330)); cast = .3f; Sfx("throw"); yield return .12f; } yield return Prowl(.6f, 300); if (bindT > 0) yield return Lash(1); yield return .2f;
        }

        // ---------------------------------------------------------------- a stretch of thread or of undone floor: chalk first, then it is real
        class Line : Ent
        {
            readonly HollowThread o; readonly Vector2 a, b; readonly float warn, live, width; readonly bool floor; readonly string sfx; readonly LineRenderer l; float t; bool on;
            public Line(HollowThread o, Vector2 a, Vector2 b, float warn, float live, float width, bool floor, string sfx) : base(o.g, a.x, a.y, 1, 1, "line")
            {
                this.o = o; this.a = a; this.b = b; this.warn = warn; this.live = live; this.width = width; this.floor = floor; this.sfx = sfx; l = Art.Thread(tr, .1f, floor ? Art.Actor + 14 : Art.Actor + 1); l.sharedMaterial = floor ? UndoneM : CordM; l.textureScale = new Vector2(floor ? .39f : .78f, 1); l.positionCount = 12; l.enabled = false; o.lines.Add(this); if (floor) o.Warn(a.x, a.y - 9, b.x - a.x, 16, warn); else o.WarnLine(a.x, a.y, b.x, b.y, width + 8, warn);
            }
            public override bool Harmful => on; public override IEnumerable<Box> HitBoxes() { var p = new Vector2(g.bead.cx, g.bead.cy); var d = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, d) / Max(1, d.sqrMagnitude)); if ((p - a - d * k).magnitude < width * .5f + 7) yield return g.bead.Hurtbox; if (floor) yield return new Box(a.x, a.y - width / 2, b.x - a.x, width); }
            public override void Step(float dt) { if (o.dead || o.mode != "fight") { dead = true; return; } t += dt * o.speedMul; bool was = on; on = t >= warn && t < warn + live; if (on && !was && sfx != null) g.snd.Play(sfx); if (t > warn + live + .3f) { dead = true; o.lines.Remove(this); } if (on && floor && Rnd() < .06f) g.fx.Spark(Rand(a.x, b.x), a.y, 1, Void, 200, -1.57f, .5f, .13f, .5f); }
            public override void Render(float al, float dt)
            {
                l.enabled = t >= warn; if (!l.enabled) return; float born = Mathf.Clamp01((t - warn) / .08f), fade = Mathf.Clamp01(1 - (t - warn - live) / .3f), tw = Mathf.Clamp01(1 - (t - warn) * 2.4f); l.startColor = l.endColor = Color.white.A(fade); l.widthMultiplier = floor ? .72f * born * (.92f + .08f * Sin(age * 23)) : .42f * (.4f + .6f * fade); var d = b - a; var n = new Vector2(-d.y, d.x).normalized;
                for (int i = 0; i < 12; i++) { float u = i / 11f, s = floor ? 0 : Sin(u * PI) * (Sin(age * 60 + u * 9) * 14 * tw + Sin(age * 3 + u * 5) * 2 + (1 - fade) * 40); var p = a + d * (floor ? u : u * born) + n * s; l.SetPosition(i, U.W(p.x, p.y - (floor ? 5 : 0))); }
            }
        }
        void AddLine(float x0, float y0, float x1, float y1, float warn, float live, float width, bool floor, string sfx) => g.Add(new Line(this, new Vector2(x0, y0), new Vector2(x1, y1), warn, live, width, floor, sfx));

        // ---------------------------------------------------------------- BREACH: into the floor, which comes undone in bands; then up under Bead
        void Erupt(float X, float warn) { eruptX = X; eruptT = eruptMax = warn; Sfx("warn"); }
        IEnumerator Breach()
        {
            float dx = Dig(Clamp(bead.cx + (bead.cx < MidX ? 300 : -300), L0 + 80, L1 - 80)); yield return Steer(dx, G - 260, 700, 7, .6f, 30); tele = .4f; Sfx("charge"); Warn(cx - 30, cy, 60, G - cy, .4f); hd = PI / 2; yield return Frames(.4f, k => jaw = 1); under = true; hittable = false; yield return Straight(PI / 2, 1200, .45f); Shake(7, .3f); Sfx("rockBreak"); Shards(cx, G, 18, 300, -PI / 2, 2);
            float pc = bead.cx, off = Rand(0, 300); const float bw = .75f; bool first = true; for (float X = pc - 700 - off; X < pc + 700; X += 300) { float x0 = Max(L0, X), x1 = Min(L1, X + 170); if (x1 - x0 < 30) continue; AddLine(x0, G - 7, x1, G - 7, bw, phase >= 2 ? 2.1f : 1.2f, 14, true, first ? "laser" : null); first = false; } yield return bw + .2f;
            int n = phase >= 2 ? 2 : 1; for (int i = 0; i < n; i++)
            {
                float ex = Dig(bead.cx), warn = i == 0 ? .55f : .48f; Erupt(ex, warn); Warn(ex - 32, G - 420, 64, 420, warn); yield return warn; SetC(ex, G + 92); Jumped(); path.Add(new Vector2(ex, G + 200)); hittable = true; Sfx("burst", 1.2f); Shake(9, .4f); g.cam.Kick(0, -5); Shards(ex, G, 24, 420, -PI / 2, 1.2f); jaw = 1.4f; yield return Straight(-PI / 2, 1250, .42f); under = false;
                if (phase >= 2) for (int j = -2; j <= 2; j++) Barb(cx, cy, j * 140, -120 + Abs(j) * 40, 900); if (i < n - 1) { yield return .12f; hittable = false; under = true; yield return Straight(PI / 2, 1500, .42f); Shards(cx, G, 10, 260, -PI / 2, 2); }
            }
            open = .7f; limp = .6f; yield return Frames(.7f, k => hd = -PI / 2 + Sin(k * 12) * .3f); limp = 0; float a = hd + 1; yield return Steer(() => new Vector2(cx + Cos(a) * 200, G - 320), 600, 5, .4f);   // hangs there, spent
        }
        /// A barb of its hem. Falling, it draws a line of light after it; where it strikes, a small black flower opens and shuts.
        class Thorn : Shot
        {
            readonly HollowThread o; readonly LineRenderer streak; readonly float y0; public Thorn(HollowThread o, float X, float Y, float VX, float VY, float grav) : base(o.g, X, Y, VX, VY, new Opt { art = "shot/hollowthread_barb", r = 7, gravity = grav, life = 3, tint = Color.white }) { this.o = o; y0 = Y; streak = Art.Thread(tr, .1f, Art.Actor + 5); streak.sharedMaterial = Art.TexMat("fx/soft"); streak.sharedMaterial = Art.Unlit; streak.widthMultiplier = .13f; streak.widthCurve = AnimationCurve.Linear(0, 1, 1, 0); streak.positionCount = 2; }
            public override void Render(float a, float dt) { base.Render(a, dt); tr.localScale = Vector3.one * Mathf.Min(2.3f, .6f + age * 9); var v = new Vector2(vx, vy); float L = Mathf.Min(150, v.magnitude * .16f) * Mathf.Clamp01(age * 5); var d = v.sqrMagnitude > 1 ? v.normalized : Vector2.down; var q = tr.position; streak.SetPosition(0, q); streak.SetPosition(1, q - new Vector3(d.x, -d.y) * L / 32); streak.startColor = Pale.A(.75f); streak.endColor = Void.A(0); }
            public override void Gone() { base.Gone(); if (o.mode == "fight" && cy > o.G - 40 && age < 2.9f) g.Add(new Bloom(o, cx)); }
        }
        class Bloom : Ent
        {
            const int N = 7; readonly LineRenderer[] l = new LineRenderer[N]; readonly SpriteRenderer lit; readonly float X, Y; public Bloom(HollowThread o, float X) : base(o.g, X, o.G, 1, 1, "bloom") { this.X = X; Y = o.G; for (int i = 0; i < N; i++) { l[i] = Art.Thread(tr, .1f, Art.Actor + 6); l[i].sharedMaterial = CordM; l[i].widthMultiplier = .2f; l[i].widthCurve = new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.45f, 1), new Keyframe(1, .05f)); l[i].positionCount = 7; } lit = Art.Put(tr, "fx/soft", Art.Actor + 4, default, 1, 0, false); }
            public override void Step(float dt) { if (age > .62f) dead = true; }
            public override void Render(float a, float dt) { float k = Mathf.Clamp01(age / .13f), f = Mathf.Clamp01((.62f - age) / .34f); k = 1 - (1 - k) * (1 - k); lit.transform.position = U.W(X, Y - 10); lit.transform.localScale = Vector3.one * (1.2f + 1.6f * k); lit.color = Void.A(.2f * f); for (int i = 0; i < N; i++) { float an = -PI / 2 + (i - (N - 1) / 2f) * .42f, L = (34 + 9 * (i % 2)) * k; for (int j = 0; j < 7; j++) { float u = j / 6f, b_ = an + (i - (N - 1) / 2f) * .24f * u * u * (1 + 1.6f * (1 - f)); l[i].SetPosition(j, U.W(X + Cos(b_) * L * u, Y + 1 + Sin(b_) * L * u * (.35f + .65f * f))); } l[i].startColor = l[i].endColor = Color.white.A(f); } }
        }
        /// A hair of light from the hem to the floor: here is where the next one falls.
        class Plumb : Ent
        {
            readonly HollowThread o; readonly Vector2 p; readonly float T; readonly LineRenderer l; readonly SpriteRenderer drop; public Plumb(HollowThread o, Vector2 p, float T) : base(o.g, p.x, p.y, 1, 1, "plumb") { this.o = o; this.p = p; this.T = T / o.speedMul; l = Art.Thread(tr, .1f, Art.Actor - 2); l.sharedMaterial = PaleM; l.widthMultiplier = .055f; l.positionCount = 10; drop = Art.Put(tr, "fx/soft", Art.Actor + 3, default, .5f, 0, false); }
            public override void Step(float dt) { if (age > T || o.mode != "fight") dead = true; }
            public override void Render(float a, float dt) { float k = Mathf.Clamp01(age / (T * .55f)), Y = Lerp(p.y, o.G - 3, k * k); for (int j = 0; j < 10; j++) { float u = j / 9f; l.SetPosition(j, U.W(p.x + Sin(u * PI) * Sin(age * 60 + p.x) * 3, Lerp(p.y, Y, u))); } l.startColor = Color.white.A(.25f); l.endColor = Color.white.A(.85f); drop.transform.position = U.W(p.x, Y); drop.color = Pale.A(.8f); }
        }
        readonly List<Plumb> plumb = new List<Plumb>();
        void Barb(float X, float Y, float VX, float VY, float grav) { float k = Mathf.Sqrt(speedMul); g.Add(new Thorn(this, X, Y, VX * k, VY * k, grav)); }

        // ---------------------------------------------------------------- SHED: hangs overhead, its whole length lit, and drops barbs in a comb. Stand between them
        IEnumerator Shed()
        {
            int dir = bead.cx < MidX ? 1 : -1; float Y = Max(arena.y + 60, Min(bead.cy, G - 30) - 300), sx = Clamp(bead.cx - dir * 520, L0 + 40, L1 - 40), a = dir > 0 ? 0 : PI; yield return Steer(sx, Y, 900, 9, .8f, 40); yield return Straight(a, 1000, .95f); int combs = phase >= 2 ? 2 : 1, every = phase >= 2 ? 3 : 4;
            for (int c = 0; c < combs; c++)
            {
                if (c > 0) yield return Straight(a, 600, every * Gap / 2 / 600); Sfx("warn"); shedAt.Clear(); shedGlow = 1; var xs = new List<Vector2>(); for (int i = 4; i < nSeg; i += every) xs.Add(bod[i]); shedAt.AddRange(xs); plumb.Clear(); foreach (var s in xs) { var z = new Plumb(this, s, .5f); plumb.Add(z); g.Add(z); } foreach (var s in xs) Warn(s.x - 11, G - 26, 22, 26, 1.05f); tele = .5f; yield return .5f; foreach (var s in xs) Barb(s.x, s.y, 0, 280, 700); shedGlow = 0; shedAt.Clear(); Sfx("spit"); yield return .45f;
            }
            yield return .3f;
        }


        // ================================================================= its signature. It has no colour and no shape of its own, only the place where a thing used to be; so it unrolls some of that. Ribbons of nothing pour out of the hole and roll across the floor like a slow sea. Walk under the crests. What they touch is gone, for a moment, and so is everything else
        Silk silk; Vector2? eyeOn;
        IEnumerator Ribbons()
        {
            noStagger = true; var H = HoleAt; yield return Steer(H.x, H.y + 16, 950, 9, .7f, 30); tele = 1; pulse = 1; float was = holeTo; holeTo = Max(holeTo, .95f) + .25f; Sfx("howl", .8f, .6f); Sfx("rustle", 1.2f, .5f); Mood("#a08cff", .7f, .6f); int d = bead.cx < MidX ? 1 : -1; var s = silk = (Silk)g.Add(new Silk(this, bead.cx, d)); const float grow = 1.15f; float T = phase > 1 ? 5.6f : 4.8f;
            yield return Frames(grow, k => { s.k = k; hd = PI / 2; jaw = .7f; SetC(H.x + Sin(k * 9) * 6, H.y + 16); }); Sfx("whip", 1, .6f); Shake(3, .3f); s.live = true; float top = phase > 1 ? 158 : 132, turn = phase > 1 ? T * .42f : T * .5f, v = 0; int beat = 0;
            for (float t = 0; t < T && !s.caught; t += speedMul / 60)
            {   // it rolls one way, slows, and rolls back
                float want = t < turn - .35f ? d * top : t < turn + .35f ? 0 : t < T - .5f ? -d * top : 0; v = Mathf.MoveTowards(v, want, 420 * speedMul / 60); s.x += v * speedMul / 60; hd = PI / 2 + Sin(t * 2) * .2f; SetC(H.x + Sin(t * 1.7f) * 20, H.y + 16 + Cos(t * 2.3f) * 10); if ((int)(t / .8f) != beat) { beat = (int)(t / .8f); Sfx("rustle", .7f, .6f + .1f * (beat % 3)); } jaw = .4f; yield return null;
            }
            s.live = false; bool got = s.caught; pulse = 0; if (got) yield return Swallowed(s); else { Sfx("rustle", 1, .8f); Day(.6f); } holeTo = was; s.Drop(); silk = null; noStagger = false; if (got) { yield return .2f; yield break; } count++; yield return Steer(MidX, G - 260, 600, 7, .3f); yield return Lash(1);
        }
        /// There is nothing at all, and Bead in it, coming slowly unwound. Two lights open. Then the thread is pulled, and there is a world again.
        IEnumerator Swallowed(Silk s)
        {
            foreach (var e in g.ents) if (e is Shot z && !z.friendly) z.dead = true; Vector2 a = new Vector2(bead.cx, bead.cy), b = new Vector2(Clamp(a.x, L0 + 130, L1 - 130), G - 200); g.HitStop(.08f); Sfx("phase", 1.2f, .5f); Sfx("rustle", 1.2f, .5f); Mood("#050308", .05f, .35f); s.hold = b; int beat = 0;
            void Keep(Vector2 p) { bead.stun = .12f; bead.invuln = 1.25f; bead.m.b.x = p.x - bead.m.b.w / 2; bead.m.b.y = p.y - bead.m.b.h / 2; bead.m.vx = bead.m.vy = 0; bead.m.grounded = false; eyeOn = p + new Vector2(0, -52); g.cam.focus = eyeOn; g.cam.focusZoom = .86f; }
            const float T = 2.05f; for (float t = 0; t < T && !bead.dead; t += speedMul / 60)
            {
                Keep(Vector2.Lerp(a, b, Ease(Mathf.Clamp01(t / .6f))) + new Vector2(Sin(t * 2.2f) * 7, Sin(t * 1.7f) * 6)); s.dark = Mathf.Clamp01((t - .18f) / .34f); s.gaze = Mathf.Clamp01((t - .85f) / .22f); s.spool = Mathf.Clamp01((t - .3f) / 1.4f); s.taut = Mathf.Clamp01((t - 1.82f) / .2f); int q = t < .5f ? 0 : 1 + (int)((t - .5f) / .42f); if (q > beat && beat < 4) { beat = q; Sfx("bell", .7f, .42f - q * .03f); g.cam.Punch(.12f); } if (t > 1.8f && beat < 9) { beat = 9; Sfx("whip", 1.2f, 1.2f); } yield return null;
            }
            eyeOn = null; g.cam.focus = null; bead.stun = 0; bead.invuln = 0; s.Burst(); Day(.25f); g.hud.Flash(Pale.A(.55f), .4f); Shake(10, .4f); Sfx("slam", 1.1f, .7f); Sfx("unravel", 1.1f); fx.Ring(bead.cx, bead.cy, 16, 420, .6f, Void); Shards(bead.cx, bead.cy, 30, 460); if (bead.Hurt(2, HoleAt.x)) bead.m.vy = -200; g.SlowMo(.35f, .35f); yield return .3f;
        }

        class Silk : Ent
        {
            /// one ribbon: how high its middle runs, how far it swings, how long its waves are, how it drifts against the first, how wide it is
            class Band { public float mid, amp, len, rate, off, half, seen; public bool bites; public Mesh mesh; public Vector3[] v; public Vector2[] uv; public Color[] col; public LineRenderer[] hair; public Vector2[] p; public float[] hw; }
            const int N = 120; readonly HollowThread o; readonly Band[] bands; readonly Material mat; readonly float x0; float shift => cx - x0; public float k, dark, gaze, spool, taut; public bool live, caught; public Vector2? hold; float gone, wrap; bool burst; readonly SpriteRenderer veil, eyes, halo; readonly LineRenderer red; readonly Material glowM; readonly UnityEngine.Rendering.Universal.Light2D lampB; readonly float crest;
            public Silk(HollowThread o, float X, int d) : base(o.g, X - .5f, o.G, 1, 1, "silk")
            {
                this.o = o; x0 = cx; crest = Clamp(X + d * 70, o.L0 + 130, o.L1 - 130); mat = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/hollowthread.ribbon") }; if (mat.mainTexture) mat.mainTexture.wrapModeU = TextureWrapMode.Repeat; float L = o.phase > 1 ? 400 : 430;
                bands = new[] { new Band { mid = 94, amp = 94, len = L, rate = 1, half = 18, bites = true }, new Band { mid = 330, amp = 46, len = L * 1.31f, rate = -.7f, off = 90, half = 21, bites = true }, new Band { mid = 432, amp = 34, len = L * 1.7f, rate = .5f, off = 200, half = 13 } };
                int no = 0; foreach (var b_ in bands)
                {
                    b_.v = new Vector3[N * 2]; b_.uv = new Vector2[N * 2]; b_.col = new Color[N * 2]; b_.p = new Vector2[N]; b_.hw = new float[N]; var tri = new int[(N - 1) * 6]; for (int i = 0; i < N - 1; i++) { int a = i * 2, z = i * 6; tri[z] = a; tri[z + 1] = a + 2; tri[z + 2] = a + 1; tri[z + 3] = a + 1; tri[z + 4] = a + 2; tri[z + 5] = a + 3; } b_.mesh = new Mesh { vertices = b_.v }; b_.mesh.MarkDynamic(); b_.mesh.triangles = tri; Art.Mesh(tr, b_.mesh, mat, Art.Hero - 4 - no, "ribbon");
                    b_.hair = new LineRenderer[no == 0 ? 3 : 1]; for (int i = 0; i < b_.hair.Length; i++) { var l = b_.hair[i] = Art.Thread(tr, .1f, Art.Hero - 5 - no); l.sharedMaterial = PaleM; l.textureScale = new Vector2(1.4f, 1); l.widthMultiplier = .06f; l.positionCount = N / 2; } no++;
                }
                veil = Art.Put(tr, "fx/white", Art.Hero - 3, default, 1, 0, false); veil.color = Color.clear; halo = Art.Put(tr, "fx/soft", Art.Hero - 2, default, 7, 0, false); eyes = Art.Put(tr, "boss/hollowthread.gaze", Art.Hero - 2, default, 1, 0, false); halo.color = eyes.color = Color.clear; red = Art.Thread(tr, .095f, Art.Hero - 1); red.positionCount = 90; red.enabled = false; glowM = new Material(Art.Unlit) { mainTexture = red.sharedMaterial.mainTexture }; red.sharedMaterial = glowM; lampB = Art.Lamp(tr, new Color(1, .93f, .88f), 0, 5);
            }
            public override void Gone() { foreach (var b_ in bands) UnityEngine.Object.Destroy(b_.mesh); UnityEngine.Object.Destroy(mat); UnityEngine.Object.Destroy(glowM); }
            public void Drop() { live = false; if (gone <= 0) gone = .001f; } public void Burst() { burst = true; Drop(); }
            float High(Band b_, float X) => b_.mid + b_.amp * Cos((X - crest - b_.off - shift * b_.rate) / b_.len * TAU) * Mathf.Clamp01(.25f + .75f * k) + (b_.bites ? 0 : Sin(age * 1.3f + X * .004f) * 14);
            /// It lies like silk: here seen flat, there nearly edge on.
            float Wide(Band b_, float X) => b_.half * (.74f + .26f * Abs(Cos((X * .7f - shift * b_.rate) / b_.len * PI + age * .5f)));
            bool Touch(Box h) { foreach (var b_ in bands) { if (!b_.bites) continue; for (int i = -1; i <= 1; i++) { float X = h.cx + i * 7, Y = o.G - High(b_, X), sl = (High(b_, X + 2) - High(b_, X - 2)) / 4; if (Abs(h.cy - Y) < Wide(b_, X) * Mathf.Sqrt(1 + sl * sl) * .82f + h.h * .36f) return true; } } return false; }
            /// Told in short pieces, so that anything that asks can see where it is.
            public override bool Harmful => live && !caught; public override int Damage => 2; public override IEnumerable<Box> HitBoxes()
            {
                var hb = g.bead.Hurtbox; if (g.bead.invuln <= 0 && !g.god && !Touch(hb) && hb.Hits(new Box(hb.x, hb.y, hb.w, hb.h)) && Near(hb)) yield break; foreach (var b_ in bands) if (b_.bites) for (float X = hb.cx - 230; X <= hb.cx + 230; X += 23) { float Y = o.G - High(b_, X), w_ = Wide(b_, X) * .8f; yield return new Box(X - 11, Y - w_, 22, w_ * 2); }
            }
            /// True when the coarse pieces would touch Bead although the ribbon itself does not.
            bool Near(Box hb) { foreach (var b_ in bands) if (b_.bites) for (float X = hb.cx - 46; X <= hb.cx + 46; X += 23) { float Y = o.G - High(b_, X), w_ = Wide(b_, X) * .8f; if (new Box(X - 11, Y - w_, 22, w_ * 2).Hits(hb)) return true; } return false; }
            public override void Step(float dt)
            {
                if (o.dead || o.mode != "fight") Drop(); if (gone > 0 && (gone += dt) > .7f) { dead = true; return; } if (hold != null && !burst) wrap = Mathf.Min(1, wrap + dt * 2.6f); var b_ = g.bead; if (live && !caught && b_.invuln <= 0 && !b_.dead && !g.god && o.mode == "fight" && Touch(b_.Hurtbox)) { caught = true; live = false; b_.stun = .12f; b_.invuln = 1.25f; } if (live && Rnd() < .5f) { float X = Rand(o.L0, o.L1); g.fx.Bits(X, o.G - High(bands[0], X), 1, Rnd() < .5f ? Void : Ink, 60, -1.57f, 2, .2f, .9f); }
            }
            public override void Render(float al, float dt)
            {
                var H = o.HoleAt; float t = age, fade = gone > 0 ? Mathf.Clamp01(1 - gone / .5f) : 1; var B = new Vector2(g.bead.cx, g.bead.cy); int no = 0; foreach (var b_ in bands)
                {
                    float pull = gone > 0 && !burst ? Mathf.Clamp01(gone / .5f) : 0, e = Ease(wrap); for (int i = 0; i < N; i++)
                    {   // out of the hole both ways along its own wave; gathered round Bead when it has caught something; back into the hole at the end
                        float u = i / (N - 1f), X = Lerp(o.L0 - 60, o.L1 + 60, u), far = Abs(X - H.x) / (o.arena.w * .5f + 60), out_ = Mathf.Clamp01((k * 1.45f - far) / .45f) * (1 - pull); out_ = out_ * out_ * (3 - 2 * out_); var q = Vector2.Lerp(H + new Vector2((X - H.x) * .12f, Sin(u * 30 + no) * 20), new Vector2(X, o.G - High(b_, X)), out_); if (e > 0) { float a_ = u * TAU * 2.6f + t * 3.4f + no * 2, r = Lerp(330, 34, Mathf.Clamp01(wrap * 1.1f)) * (.55f + .75f * Abs(u - .5f) * 2); q = Vector2.Lerp(q, B + new Vector2(Cos(a_), Sin(a_) * .8f) * r, e); } if (burst) { var w_ = q - B; q += w_.normalized * gone * 900; } b_.p[i] = q; b_.hw[i] = Wide(b_, X) * (.3f + .7f * out_);
                    }
                    float run = 0; for (int i = 0; i < N; i++) { var d = b_.p[Mathf.Min(N - 1, i + 1)] - b_.p[Mathf.Max(0, i - 1)]; var n = d.sqrMagnitude > .01f ? new Vector2(-d.y, d.x).normalized : Vector2.up; if (i > 0) run += (b_.p[i] - b_.p[i - 1]).magnitude; var A = b_.p[i] - n * b_.hw[i]; var C = b_.p[i] + n * b_.hw[i]; if (hold == null) { A.y = Mathf.Min(A.y, o.G + 8); C.y = Mathf.Min(C.y, o.G + 8); } b_.v[i * 2] = U.W(A.x, A.y); b_.v[i * 2 + 1] = U.W(C.x, C.y); float ux = run / 150 + t * .22f * (no == 1 ? -1 : 1); b_.uv[i * 2] = new Vector2(ux, 1); b_.uv[i * 2 + 1] = new Vector2(ux, 0); float sheen = 1 + .5f * Sin(run * .02f - t * 4), a_ = fade * (no == 2 ? .55f : 1) * (live || hold != null ? 1 : gone > 0 ? 1 : .35f + .45f * k); var c = live || hold != null || gone > 0 ? new Color(sheen, sheen * .92f, sheen * 1.05f, a_) : new Color(1.5f, .8f, 1.1f, a_ * (.8f + .2f * Sin(t * 14))); if (no == 2) c = new Color(.6f, .55f, .8f, a_); b_.col[i * 2] = b_.col[i * 2 + 1] = c; }
                    b_.mesh.vertices = b_.v; b_.mesh.uv = b_.uv; b_.mesh.colors = b_.col; b_.mesh.RecalculateBounds(); for (int j = 0; j < b_.hair.Length; j++) { var l = b_.hair[j]; float lag = 16 + j * 15; for (int i = 0; i < N / 2; i++) { var q = b_.p[i * 2] + new Vector2(Sin(i * .5f + t * 2 + j) * 5, -lag - Sin(i * .33f - t * 1.7f + j * 2) * 8); l.SetPosition(i, U.W(q.x, q.y)); } l.startColor = l.endColor = Color.white.A((.5f - .13f * j) * fade * k * (1 - wrap)); } no++;
                }
                float dk = dark * (burst ? Mathf.Clamp01(1 - gone / .18f) : gone > 0 ? fade : 1); var cam = g.cam.cam.transform.position; veil.enabled = dk > 0; veil.transform.position = new Vector3(cam.x, cam.y, 0); veil.transform.localScale = Vector3.one * 80; veil.color = new Color(.012f, .006f, .022f, dk); eyes.enabled = halo.enabled = red.enabled = dk > 0 && hold != null; lampB.intensity = hold != null ? 1.25f * dk : 0; lampB.transform.position = U.W(B.x, B.y); if (!eyes.enabled) return;
                float blink = gaze * (Mathf.Abs(t % 1.9f - 1) < .05f ? .15f : 1); eyes.transform.position = U.W(cam.x * 32 + Clamp((B.x - cam.x * 32) * .2f, -10, 10), B.y - 158 + Sin(t * 1.4f) * 4); eyes.transform.localScale = new Vector3(1.15f, 1.15f * Mathf.Max(.02f, blink), 1); eyes.color = Color.white.A(gaze * dk); halo.transform.position = U.W(B.x, B.y); halo.color = new Color(.7f, .2f, .26f, .1f * dk);
                for (int i = 0; i < 90; i++)
                {   // its own red thread, leaving it in a slow spiral; at the end all of it goes tight at once
                    float u = i / 89f, a_ = u * TAU * 2.4f - t * .9f, r = (12 + u * 170) * spool; var q = B + new Vector2(Cos(a_) * r * 1.25f, Sin(a_) * r * .72f + Sin(u * 14 + t * 2) * 6 * spool); var y1 = Vector2.Lerp(B, new Vector2(B.x + 30, B.y - 460), u); red.SetPosition(i, U.W(Lerp(q.x, y1.x, taut), Lerp(q.y, y1.y, taut)));
                }
                red.startColor = new Color(1.25f, 1.05f, 1.05f, dk); red.endColor = new Color(1, .9f, .95f, dk * (.3f + .7f * taut));
            }
        }

        // ---------------------------------------------------------------- TAUT: strings itself from floor to ceiling, and strikes down into the cell
        IEnumerator Taut()
        {
            const float cw = 240; float c = Clamp(bead.cx, L0 + cw, L1 - cw), top = Max(arena.y + 100, G - 480); var xs = new List<float>(); foreach (float X in new[] { c - cw * 1.5f, c - cw / 2, c + cw / 2, c + cw * 1.5f }) if (X > L0 + 20 && X < L1 - 20) xs.Add(X); yield return Steer(xs[0], top, 1000, 10, .55f, 40); jaw = 1; Sfx("rustle"); for (int i = 0; i < xs.Count; i++) AddLine(xs[i] + Rand(-24, 24), arena.y, xs[i], G, .85f, 2.6f, 12, false, i == 0 ? "whip" : null);
            yield return Steer(xs[xs.Count - 1], top, 1300, 10, .75f, 40); yield return .1f; yield return Lash(phase >= 3 ? 2 : 1);
        }

        // ---------------------------------------------------------------- MIRROR: it has learned Bead. Hollow copies do what Bead did a moment ago
        class Double : Ent
        {
            readonly HollowThread o; readonly float delay, life; float t; int face; Box? atk; readonly SpriteRenderer ball, swipe; readonly LineRenderer tail; readonly Vector3[] tp = new Vector3[12]; bool live, set; Vector2 last;
            public Double(HollowThread o, float delay, float life) : base(o.g, 0, 0, 22, 22, "double") { this.o = o; this.delay = delay; this.life = life; Pos(); Jumped(); last = new Vector2(cx, cy); ball = Art.Put(tr, "boss/hollowthread.double", Art.Hero - 2, new Vector2(0, .34f), 1.05f); swipe = Art.Put(tr, "boss/hollowthread.swipe", Art.Hero - 1); swipe.enabled = false; tail = Art.Thread(tr, .1f, Art.Hero - 3); tail.sharedMaterial = CordM; tail.widthMultiplier = .16f; tail.textureScale = new Vector2(2, 1); tail.positionCount = tp.Length; }
            void Pos() { var H = o.hist; if (H.Count == 0) return; var s = H[Mathf.Clamp(H.Count - 1 - Mathf.RoundToInt(delay * 60), 0, H.Count - 1)]; x = s.x - 11; y = s.y - 11; atk = s.atk; face = s.f; }
            public override bool Harmful => live; public override IEnumerable<Box> HitBoxes() { yield return new Box(x + 3, y + 3, 16, 16); if (atk is Box q) yield return q; }
            public override void Step(float dt) { t += dt; if (o.dead || o.mode != "fight" || t > life) { dead = true; o.Shards(cx, cy, 9, 160); return; } Pos(); live = t > .55f && t < life - .2f; if (Rnd() < .12f) g.fx.Bits(cx, cy, 1, Ink, 50, 0, TAU, .18f, .5f); }
            public override void Render(float a, float dt)
            {
                base.Render(a, dt); float k = Mathf.Clamp01(t / .55f) * Mathf.Clamp01((life - t) / .2f) * (live ? 1 : .5f); ball.color = Color.white.A(k); ball.transform.localScale = new Vector3(face < 0 ? -1.05f : 1.05f, 1.05f, 1); swipe.enabled = atk != null && live; if (atk is Box q) { swipe.transform.position = U.W(q.cx, q.cy); swipe.transform.localScale = new Vector3((cx > q.cx ? -1 : 1) * q.w / 32 / 1.1f, q.h / 32 / 1.4f, 1); }
                Vector3 p = tr.position + new Vector3(-face * .3f, .24f); if (!set) { set = true; for (int i = 0; i < tp.Length; i++) tp[i] = p; } tp[0] = p; for (int i = 1; i < tp.Length; i++) { var d = tp[i] - tp[i - 1] + new Vector3(-face * .02f, -.03f + Sin(age * 9 + i) * .012f); float m = d.magnitude; tp[i] = tp[i - 1] + (m > .13f ? d / m * .13f : d); } tail.SetPositions(tp); tail.startColor = tail.endColor = Color.white.A(k);
            }
        }
        IEnumerator Mirror()
        {
            yield return Prowl(.3f); tele = .55f; maskFlash = 1; Sfx("phase"); fx.Ring(bead.cx, bead.cy, 60, 10, .5f, Void); yield return Frames(.55f, k => { jaw = 1; hd = Atan2(bead.cy - cy, bead.cx - cx); }); foreach (float d in new[] { .85f, 1.6f }) g.Add(new Double(this, d, 5 + d)); yield return Prowl(.9f); Chain(Rnd() < .5f ? "lash" : "bind");
        }

        // ---------------------------------------------------------------- SURGE: great leaps out of the undone floor, each through the place where Bead stood
        IEnumerator Surge()
        {
            tele = .4f; jaw = 1; Sfx("charge"); under = true; yield return Steer(() => new Vector2(cx, G + 60), 1300, 12, .6f, 20); hittable = false; SetC(cx, G + 90); Shards(cx, G, 14, 300, -PI / 2, 1.6f); for (int i = 0; i < 3; i++)
            {
                int dir = (bead.cx < MidX ? 1 : -1) * (i % 2 == 1 ? -1 : 1); float x0 = Dig(bead.cx - dir * 400), x1 = Dig(bead.cx + dir * 400), y0 = G + 70, H = y0 - Clamp(bead.cy, arena.y + 80, G - 70); Vector2 At(float u) => new Vector2(Lerp(x0, x1, u), y0 - 4 * H * u * (1 - u)); float warn = i == 0 ? .85f : .72f; var prev = At(0); for (int k = 1; k <= 12; k++) { var q = At(k / 12f); if (Min(prev.y, q.y) < G) { Vector2 a = prev, b = q; if (a.y > G) a = Vector2.Lerp(b, a, (G - b.y) / (a.y - b.y)); if (b.y > G) b = Vector2.Lerp(a, b, (G - a.y) / (b.y - a.y)); WarnLine(a.x, a.y, b.x, b.y, 40, warn); } prev = q; }
                Erupt(At(.5f - Mathf.Sqrt(Max(0, .25f - (y0 - G) / (4 * H)))).x, warn); yield return warn; SetC(x0, y0); Jumped(); path.Add(new Vector2(x0, G + 200)); Sfx("burst", 1.2f); Shake(6, .3f); Shards(eruptX, G, 18, 380, -PI / 2, 1.2f); bool low = true; biting = true; yield return Frames(.95f, u => { var q = At(u); var q2 = At(Min(1, u + .02f)); SetC(q.x, q.y); hd = Atan2(q2.y - q.y, q2.x - q.x); jaw = .8f; under = q.y > G - 6; hittable = !under; if (under && !low) { Shards(cx, G, 14, 300, -PI / 2, 1.4f); Sfx("rockBreak", .7f); Shake(4, .2f); } low = under; }); under = true; hittable = false; yield return .12f;
            }
            float rx = RestX(bead.cx + Rand(-160, 160)); SetC(rx, G + 60); Jumped(); path.Add(new Vector2(rx, G + 200)); SetC(rx, G + 40); under = false; hittable = true; Shards(rx, G, 12, 260, -PI / 2, 1.6f); hd = -PI / 2; yield return Straight(-PI / 2, 700, .16f); count = 0; yield return Gasp(rx);   // drags itself out onto solid ground
        }

        // ---------------------------------------------------------------- TUG: it takes the end of Bead's own thread and hauls. Roll away from it hard enough and it is the one that comes off its feet
        IEnumerator Tug()
        {
            int d = bead.cx < MidX ? 1 : -1; if (d > 0 ? bead.cx < L0 + 330 : bead.cx > L1 - 330) d = -d;   /* never straight above Bead, not even in a corner */ yield return Steer(() => new Vector2(Clamp(bead.cx - d * 250, L0 + 80, L1 - 80), G - 128), 860, 10, .85f, 26); tele = .55f; Sfx("rustle", 1, .8f); cast = .55f; Vector2 Mouth() => new Vector2(cx, cy + 34);
            yield return Frames(.55f, k => { redTo = Mouth(); redK = k; slack = 1 - .5f * k; hd = Atan2(bead.cy - cy, bead.cx - cx); jaw = .6f; }); Sfx("hang", 1.2f, .7f); fx.Text(bead.cx, bead.cy - 36, "Pull away!", Palette.Red, 16); g.cam.Kick(-d * 3, 0); float won = 0, T = 0; bool lost = false; int beat = -1; var b = bead.m; float grip = 0;
            while (T < 4.6f && won < 1 && !lost)
            {
                T += 1 / 60f; float ph = T % 1, haul = ph < .62f ? 1 : .25f; if ((int)T != beat && ph < .1f) { beat = (int)T; Sfx("whip", .7f, .55f); bead.Impulse(1.2f, .84f); } int to = cx > bead.cx ? 1 : -1; float gap = Hypot(cx - bead.cx, cy - bead.cy); if (GameInput.Held(to > 0 ? GameInput.B.Left : GameInput.B.Right) || b.vx * to < -90) grip = .3f; else grip -= 1 / 60f; bool away = grip > 0; bead.invuln = Max(bead.invuln, .06f);   /* tapping counts as much as holding; nothing else can hurt Bead while it is held */ strain = Lerp(strain, away ? 1 : .45f, .12f); slack = Lerp(slack, .06f, .15f); redTo = Mouth(); redK = 1; cast = .2f; jaw = .5f + .3f * haul;
                if (pits == null || pits.dead || !Array.Exists(pits.at, q => bead.cx + to * 16 > q.x && bead.cx + to * 16 < q.y)) room.MoveX(ref bead.m.b, to * (away ? 105 : 190) * haul / 60); won += (away ? 1 / 1.5f : -.3f) / 60; won = Max(0, won); if (away) { SetC(cx - to * 34f / 60, cy + 10f / 60); if (Rnd() < .4f) fx.Spark(cx, cy + 34, 1, Palette.Red, 220); if (Rnd() < .3f && b.grounded) fx.Dust(bead.cx, bead.cy + 11, 1, look.dust, 90); } hd = Atan2(bead.cy - cy, bead.cx - cx) + Sin(T * 40) * .05f * strain; ClampIn(); if (Abs(cx - bead.cx) < 46 && gap < 170 && T > 1.5f && !away) lost = true; yield return null;
            }
            strain = 0; if (won >= 1)
            {   // it lets go too late
                Sfx("whip", 1.3f, 1.3f); Sfx("screech", .9f, 1.3f); g.HitStop(.08f); g.SlowMo(.4f, .25f); Shake(6, .3f); Snap(Mouth()); int to = cx > bead.cx ? -1 : 1; float X = RestX(cx + to * 170), x0 = cx, y0 = cy; biting = false; limp = knot = 1; yield return Frames(.34f, k => { SetC(Lerp(x0, X, k), Lerp(y0, G - 46, k * k)); hd = to > 0 ? .6f : PI - .6f; }); Sfx("slam", 1.2f); Shake(8, .3f); fx.Dust(cx, G, 14, look.dust, 260); Shards(cx, G - 20, 14, 280); open = 2; count = 0; yield return Lie(X, 2, 16, .3f, 6); knot = 0; yield return Steer(cx, G - 300, 650, 6, .5f); yield break;
            }
            Snap(Mouth()); if (!lost) { yield return Steer(cx, G - 260, 600, 6, .4f); yield break; }
            tele = .46f; Sfx("warn"); float by = Min(G - 40, cy + 96), y1 = cy; WarnCircle(cx, by, 66, .5f); yield return Frames(.5f, k => { jaw = 1; SetC(cx, y1 - 24 * k); }); Sfx("slam", 1.1f); for (int i = 0; i < 9; i++) { SetC(cx, Lerp(cy, by - 16, .5f)); jaw = i < 4 ? 1 : 0; hits.Add(new Box(cx - 50, by - 50, 100, 90)); yield return null; } Shake(5, .2f); Shards(cx, by, 10, 260); open = .8f; limp = .5f; int fling = 0; if (pits != null && !pits.dead && bead.invuln > .3f) foreach (var q in pits.at) if (bead.cx > q.x - 170 && bead.cx < q.y + 170) fling = bead.cx < (q.x + q.y) / 2 ? -1 : 1;   /* thrown clear of the hole: one hit, not two */ float land = 0; if (fling != 0) foreach (var q in pits.at) if (bead.cx > q.x - 170 && bead.cx < q.y + 170) land = fling < 0 ? q.x - 70 : q.y + 70; yield return Frames(.8f, k => { hd += Sin(k * 26) * .04f; if (fling != 0 && (land - bead.cx) * fling > 0) room.MoveX(ref bead.m.b, fling * 7); else fling = 0; }); limp = 0; yield return Steer(cx, G - 300, 600, 7, .3f);
        }

        // ---------------------------------------------------------------- INHALE: the last act. The hole breathes in and nothing weighs anything; it comes three times through the place where Bead floats
        IEnumerator Inhale()
        {
            var H = HoleAt; yield return Steer(H.x, H.y + 16, 900, 9, .8f, 30); tele = .8f; pulse = 1; holeTo = 1.75f; Sfx("charge", 1.2f, .5f); Sfx("howl", .9f, .5f); Mood("#a876ff", .62f, .7f); Shake(5, 1); yield return Frames(.8f, k => { jaw = 1; lift = k; SetC(H.x + Sin(k * 9) * 8, H.y + 16); hd = PI / 2; });
            for (int i = 0; i < 3; i++)
            {
                float warn = i == 1 ? .66f : .84f, aim = 0, len = 0; tele = warn; Sfx("rustle"); var q = WarnLine(cx, cy, cx, cy, 44, warn); yield return Frames(warn, k => { jaw = 1; if (k < .68f) aim = Atan2(bead.cy - cy, bead.cx - cx); hd = aim; for (len = 0; len < 1050; len += 30) { float X = cx + Cos(aim) * len, Y = cy + Sin(aim) * len; if (X < L0 + 30 || X > L1 - 30 || Y < arena.y + 30 || Y > G - 24) break; } q.a = new Vector2(cx, cy); q.b = End(aim, len); });
                Sfx("whip", 1.2f, .8f); jaw = 1; yield return Straight(aim, 1150, Mathf.Clamp(len, 330, 1050) / 1150); Shake(3, .15f); if (i < 2) { float X = cx < MidX ? L0 + 330 : L1 - 330; yield return Steer(X, G - 330, 620, 8, .5f, 40); }
            }
            lift = pulse = 0; holeTo = 1.2f; Day(.5f); Sfx("slam", 1, .6f); Shake(8, .4f); fx.Dust(MidX, G, 20, look.dust, 300); count = 0; float Z = RestX(cx); yield return Steer(Z, G - 40, 900, 10, .45f, 20); yield return Lie(Z, 1.7f, 20, .3f, 6); yield return Steer(cx, G - 300, 650, 6, .5f);
        }

        // ---------------------------------------------------------------- GASP: it sags, face low, and can be struck
        IEnumerator Gasp(float? at = null) { float X = RestX(at ?? bead.cx + Rand(-200, 200)), T = phase >= 3 ? 1.2f : 1.5f; yield return Steer(X, G - 40, 700, 8, .7f, 20); Sfx("rustle"); yield return Lie(X, T, 20, .3f, 6); yield return Steer(cx, G - 300, 650, 6, .5f); }
        IEnumerator Lie(float X, float T, float q, float sway, float f) { limp = 1; open = T; float x0 = cx, y0 = cy; yield return Frames(T, k => { float e = Mathf.Clamp01(k * T / .15f); SetC(Lerp(x0, X, e) + Sin(k * q) * 3, Lerp(y0, G - 48, e)); hd = PI / 2 + Sin(k * f) * sway; }); limp = 0; }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.3f); Sfx("screech"); Shake(7, .3f); g.SlowMo(.35f, .3f); fx.Spark(cx, cy, 18, Pale, 360); fx.Fluff(cx, cy, 10, Ink, 300); float X = RestX(cx); yield return Steer(X, G - 40, 800, 10, .5f, 20); yield return Lie(X, cfg.staggerTime, 30, .4f, 5); stunned = false; yield return Steer(cx, G - 300, 650, 6, .4f);
        }
        IEnumerator PhaseShift(int n)
        {
            harmless = noStagger = true; hittable = false; Day(.8f); yield return Steer(HoleAt.x, HoleAt.y + 30, 900, 9, .6f, 30); holeTo = n >= 3 ? 1.2f : .85f; Wide(n >= 3 ? 1.26f : 1.2f); g.HitStop(.3f); g.hud.Flash(Ink.A(.85f), .8f); Shake(14, 1); g.cam.Punch(1); Sfx("screech", 1.3f, n == 2 ? 1 : .8f); Sfx("bossRoar", 1.3f, .8f); maskFlash = 1.5f; fx.Ring(cx, cy, 10, 600, 1, Void); Shards(cx, cy, 44, 480); fx.Bits(cx, cy, 16, Pale, 420, 0, TAU, .26f, 1.1f);
            float to; if (n >= 3) { crack = 2; to = 46; speedMul *= 1.1f; Sfx("crystalBreak", 1.2f); fx.Ring(cx, cy, 10, 260, .6f, Color.white); } else { crack = 1; to = 41; speedMul *= 1.06f; } int n0 = nSeg; yield return Frames(.8f, k => { hd += .25f; jaw = 1; SetC(cx + Cos(hd) * 4, cy + Sin(hd) * 4); nSeg = Mathf.RoundToInt(Lerp(n0, to, k)); }); yield return Restring();
            if (n >= 3 && pits == null)
            {   // it plunges into the floor and tears it open
                under = true; yield return Straight(PI / 2, 1400, .5f); Shake(16, 1.4f); Sfx("rockBreak", 1.3f); Sfx("explode", 1.2f); pits = (Pits)g.Add(new Pits(this, new Vector2(L0 + arena.w * .18f, L0 + arena.w * .41f), new Vector2(L0 + arena.w * .59f, L0 + arena.w * .82f))); foreach (var q in pits.at) Shards((q.x + q.y) / 2, G, 30, 420, -PI / 2, 1.6f); yield return Straight(-PI / 2, 1200, .4f); under = false; yield return .4f;
            }
            harmless = noStagger = false; hittable = true;
        }
        /// Two stretches of the floor come undone. What falls in is thrown back up, hurt.
        class Pits : Ent
        {
            public readonly Vector2[] at; readonly HollowThread o; readonly SpriteRenderer[] sr; float t, fade; const float Grow = 1.3f;
            public Pits(HollowThread o, params Vector2[] at) : base(o.g, o.L0, o.G - 16, o.arena.w, 16, "pits") { this.o = o; this.at = at; sr = Array.ConvertAll(at, q => { o.fx.Warn(new Box(q.x, o.G - 14, q.y - q.x, 14), Grow, Void); return Art.Put(tr, "boss/hollowthread.pit", Art.Deco + 1); }); }
            public override bool Harmful => t > Grow && fade == 0; public override IEnumerable<Box> HitBoxes() { foreach (var q in at) yield return new Box(q.x + 10, o.G - 12, q.y - q.x - 20, 16); } public override void OnHitPlayer() => g.bead.m.vy = -760;
            public override void Step(float dt) { t += dt; if (o.dead || o.mode != "fight") { fade += dt; if (fade > 1.2f) dead = true; return; } foreach (var q in at) { float X = Rand(q.x + 20, q.y - 20); if (Rnd() < .16f) g.fx.Spark(X, o.G - 4, 1, Void, 130, -1.57f, .4f, .13f, .9f); if (Rnd() < .05f) g.fx.Fluff(X, o.G, 1, Ink, 70, -1.57f, .5f, .5f, 1.1f); } }
            public override void Render(float al, float dt) { float k = Mathf.Clamp01(t / Grow) * (1 - Mathf.Clamp01(fade / 1.2f)); k = k * k * (3 - 2 * k); for (int i = 0; i < sr.Length; i++) { var q = at[i]; sr[i].transform.position = U.W((q.x + q.y) / 2, o.G - 1); sr[i].transform.localScale = new Vector3((q.y - q.x) / 32 / 13 * k, .25f + .75f * k + Sin(age * 3 + i) * .015f, 1); sr[i].enabled = k > .01f; } }
        }

        // ================================================================= touching it
        Box Head => new Box(cx - 26, cy - 46, 52, 88);
        // the mask, the neck and the shoulders can be struck. The cloak is empty: it only bites while it streams after the head
        protected override bool Solid => !harmless && limp == 0 && mode == "fight" && (biting || under);
        protected override IEnumerable<Box> Shape() { if (mode != "fight" || under) yield break; if (cy < G + 10) yield return Head; for (int i = 1; i < Neck + 4; i++) { float r = i < Neck ? 11 : 20; if (bod[i].y < G) yield return new Box(bod[i].x - r, bod[i].y - r, r * 2, r * 2); } }
        public override IEnumerable<Box> HitBoxes() { if (Solid) { if (cy < G + 10) yield return new Box(cx - 18, cy - 30, 36, 58); if (biting && hangK < .5f) for (int i = 3; i < nSeg - 2; i += 2) if (bod[i].y < G - 4) yield return new Box(bod[i].x - 9, bod[i].y - 9, 18, 18); } foreach (var q in hits) yield return q; }
        protected override void OnDeath() { bool deep = under; OnInterrupt(); under = false; hittable = false; limp = 1; if (deep) SetC(cx, G - 90); g.cam.focus = new Vector2(cx, Min(cy, G - 150)); g.cam.focusZoom = .82f; }
        protected override void OnFinish()
        {   // what it kept is let go, and the moon is whole again
            g.cam.focus = null; for (int i = 0; i < Most / 6; i++) if (rings[i] && rings[i].enabled) fx.Ring(rings[i].transform.position.x * 32, -rings[i].transform.position.y * 32, 4, 60, .6f, Warm); for (int i = 0; i < nSeg; i += 2) { fx.Fluff(bod[i].x, bod[i].y, 1, Ink, 120, -1.57f, 2, .4f, 1.3f); fx.Spark(bod[i].x, bod[i].y, 1, Warm, 160, -1.57f, 1, .15f, 1.2f); } fx.Ring(cx, cy, 20, 600, 1.3f, Color.white); if (!echo) { save.Set("boss_selene"); sky = null; if (room.look == "cradle") foreach (var q in g.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "cradle/moon") sky = q; if (sky) { g.Add(new MoonBack(g, sky)); sky = null; } } g.Ending("B");
        }
        class MoonBack : Ent { readonly SpriteRenderer s; public MoonBack(Game g, SpriteRenderer s) : base(g, 0, 0, 1, 1, "moonback") { this.s = s; } public override void Step(float dt) { if (age > 3) dead = true; } public override void Render(float a, float dt) { if (s) s.color = s.color.A(Mathf.Clamp01(age / 2.2f)); } public override void Gone() { if (s) s.color = s.color.A(1); } }
        public override void Gone() { foreach (var q in spans) room.dyn.Remove(q.solid); if (sky) sky.color = sky.color.A(1); if (stuff) Kit.Kill(stuff.gameObject); }

        // ================================================================= the puppet
        bool faded; SpriteRenderer sky; Transform stuff; LineRenderer rope; Vector3[] pts = new Vector3[Most + 1]; readonly SpriteRenderer[] rings = new SpriteRenderer[8], gems = new SpriteRenderer[8], wisps = new SpriteRenderer[16], dots = new SpriteRenderer[26], binds = new SpriteRenderer[3], horns = new SpriteRenderer[2], dangles = new SpriteRenderer[2], drips = new SpriteRenderer[2], lights = new SpriteRenderer[2]; Cloth cloak; readonly Cloth[] fronds = new Cloth[4]; readonly SpriteRenderer[] uppers = new SpriteRenderer[2], fores = new SpriteRenderer[2], hands = new SpriteRenderer[2], knots = new SpriteRenderer[3]; readonly Vector2[] palm = new Vector2[2]; readonly float[] elbow = new float[2]; Sprite clawS, gripS; SpriteRenderer way, fissure, halo, mane1, mane2, maw, jawP, mask, jawL, jawR, maskL, maskR, crack1, crack2, rift; UnityEngine.Rendering.SortingGroup group; float rot, sway, shownX, shownY, svx; int depth = 99;
        static Material ropeM, cordM, undoneM, ropeF; static Material Tiled(ref Material m, string art, Material of) { if (m && m.mainTexture) return m; m = new Material(of) { mainTexture = Art.Tex(art) }; m.mainTexture.wrapMode = TextureWrapMode.Repeat; return m; } static Material RopeM => Tiled(ref ropeM, "boss/hollowthread.rope", Art.Lit); static Material RopeF => Tiled(ref ropeF, "boss/hollowthread.rope", Art.Flash); static Material CordM => Tiled(ref cordM, "boss/hollowthread.cord", Art.Lit); static Material paleM; static Material PaleM => Tiled(ref paleM, "boss/hollowthread.pale", Art.Lit); static Material UndoneM => Tiled(ref undoneM, "boss/hollowthread.undone", Art.Unlit);
        void Collect()
        {
            group = rig.root.GetComponent<UnityEngine.Rendering.SortingGroup>(); var two = new Dictionary<string, int>(); void Nth(SpriteRenderer[] to, SpriteRenderer q, string n) { two.TryGetValue(n, out int i); if (i < 2) to[i] = q; two[n] = i + 1; } foreach (var q in rig.root.GetComponentsInChildren<SpriteRenderer>()) { string n = q.name.Substring("boss/hollowthread.".Length); switch (n) { case "halo": halo = q; break; case "mane1": mane1 = q; break; case "mane2": mane2 = q; break; case "horn": Nth(horns, q, n); break; case "dangle": Nth(dangles, q, n); break; case "maw": maw = q; break; case "jaw": jawP = q; break; case "mask": mask = q; break; case "jawl": jawL = q; break; case "jawr": jawR = q; break; case "maskl": maskL = q; break; case "maskr": maskR = q; break; case "crack1": crack1 = q; break; case "crack2": crack2 = q; break; case "rift": rift = q; rift.sharedMaterial = Art.Unlit; break; case "light": Nth(lights, q, n); q.sharedMaterial = Art.Unlit; break; case "drip": Nth(drips, q, n); break; } }
            stuff = Kit.Node("hollow", g.actors); SpriteRenderer New(string art, int order, bool lit = true) { var q = Art.Put(stuff, art, order, default, 1, 0, lit); q.enabled = false; return q; } rope = Art.Thread(stuff, .1f, 0); rope.sharedMaterial = RopeM; rope.textureScale = new Vector2(.48f, 1); rope.numCornerVertices = 5; rope.numCapVertices = 3; rope.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.5f, .8f), new Keyframe(1, .95f)); rope.widthMultiplier = .62f; rope.positionCount = 0; cloak = new Cloth(stuff, "boss/hollowthread.cloak", 30, 0); for (int i = 0; i < 4; i++) { fronds[i] = new Cloth(stuff, "boss/hollowthread.frond" + i % 2, 8, 0); for (int j = 0; j < 8; j++) fronds[i].p[j] = U.W(bod[nSeg - 1].x + j * 14, bod[nSeg - 1].y); } for (int i = 0; i < 2; i++) { uppers[i] = New("boss/hollowthread.upper", 0); fores[i] = New("boss/hollowthread.fore", 0); hands[i] = New("boss/hollowthread.hand", 0); uppers[i].enabled = fores[i].enabled = hands[i].enabled = true; palm[i] = new Vector2(cx, cy + 120); } clawS = Art.Get("boss/hollowthread.hand"); gripS = Art.Get("boss/hollowthread.grip"); for (int i = 0; i < 3; i++) knots[i] = New("boss/hollowthread.bind", 0); for (int i = 0; i < wisps.Length; i++) wisps[i] = New("boss/hollowthread.wisp", 0); for (int i = 0; i < rings.Length; i++) { rings[i] = New("boss/hollowthread.ring", 0); gems[i] = New("item/greatbead", 0); }
            hole = New("boss/hollowthread.hole", Art.Guide - 3, false); swirl = New("boss/hollowthread.swirl", Art.Guide - 2, false); red = Art.Thread(stuff, .1f, Art.Hero - 2); red.positionCount = 24; red.enabled = false; int no = 0; foreach (float f in new[] { .06f, .31f, .5f, .74f, .95f, .14f, .4f, .62f, .86f, .23f, .55f, .8f }) { var l = Art.Thread(stuff, .1f, Art.Guide - 1); l.sharedMaterial = PaleM; l.textureScale = new Vector2(.8f, 1); l.widthMultiplier = .085f; l.positionCount = 16; l.enabled = false; strays.Add(new Stray { l = l, from = new Vector2(L0 + arena.w * f, G - 20 - no * 53 % 130), ph = no * 1.9f, lean = no % 2 == 0 ? 60 : -80, phase = no < 2 ? 1 : no < 6 ? 2 : 3 }); no++; }
            for (int i = 0; i < dots.Length; i++) dots[i] = New("boss/hollowthread.light", Art.Actor + 13, false); way = New("boss/hollowthread.way", Art.Actor + 14, false); fissure = New("boss/hollowthread.fissure", Art.Actor + 13, false); for (int i = 0; i < 3; i++) binds[i] = New("boss/hollowthread.bind", Art.Hero + 3); Art.Lamp(body, Palette.Css("#dcc8ff"), .4f, 9, new Vector2(0, Mid)); UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
        }
        /// While any of it is in the ground, all of it is drawn behind the ground.
        void Depth(bool deep)
        {
            int d = deep ? 1 : 0; if (d == depth) return; depth = d; int o = deep ? Art.Fill - 7 : Art.Actor - 1; uppers[1].sortingOrder = o + 1; fores[1].sortingOrder = o + 1; hands[1].sortingOrder = o; foreach (var q in fronds) q.Order = o + 1; foreach (var q in wisps) q.sortingOrder = o + 1; cloak.Order = o + 2; foreach (var q in rings) q.sortingOrder = o + 3; foreach (var q in gems) q.sortingOrder = o + 4; rope.sortingOrder = o + 3; foreach (var q in knots) q.sortingOrder = o + 4; hands[0].sortingOrder = o + 4; fores[0].sortingOrder = o + 5; uppers[0].sortingOrder = o + 5; group.sortingOrder = o + 6; UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
        }
        static void Vis(SpriteRenderer q, bool on) => q.color = on ? Color.white : Color.clear; static void Turn(SpriteRenderer q, float deg) => q.transform.localRotation *= Quaternion.Euler(0, 0, deg); static void Move(SpriteRenderer q, float X, float Y) => q.transform.localPosition += new Vector3(X, Y); static void Size(SpriteRenderer q, float X, float Y) => q.transform.localScale = Vector3.Scale(q.transform.localScale, new Vector3(X, Y, 1));
        protected override void Draw(float dt)
        {
            if (rig == null || !stuff) return; float die = mode == "dying" ? Mathf.Clamp01(dieT / 2) : 0; bool deep = under || cy > G - 20; for (int i = 0; i < nSeg && !deep; i++) deep = seg[i].y > G + 6; Depth(deep); Vector3 hp_ = tr.position + new Vector3(0, Mid);
            // the neck, and the cloak that hangs from it
            bool hit = flashT > 0; int n = Neck + 2; if (pts.Length != n) pts = new Vector3[n]; pts[0] = hp_ + new Vector3(0, .1f); Vector3 At(float i) { i = Mathf.Clamp(i, 0, nSeg - 1.001f); int k = (int)i; var q = Vector2.Lerp(bod[k], bod[k + 1], i - k); return U.W(q.x, q.y); }
            for (int i = 1; i < n; i++) pts[i] = At(i - 1 + (i == n - 1 ? .5f : 0)) + new Vector3(Sin(age * 5 + i), Cos(age * 4 + i)) * .04f; rope.positionCount = n; rope.SetPositions(pts); rope.sharedMaterial = hit ? RopeF : RopeM; bite = Lerp(bite, biting && limp == 0 ? 1 : 0, U.Damp(12, dt)); float gone = (1 - Mathf.Clamp01((die - .45f) / .55f)) * bodyA; rope.startColor = rope.endColor = Color.white.A(gone);
            var cp = cloak.p; int cn = cp.Length; for (int i = 0; i < cn; i++) { float u = i / (cn - 1f), wob = u * (.05f + .16f * hangK); cp[i] = At(Neck + u * (nSeg - 1 - Neck)); cp[i] += new Vector3(Sin(age * 2.1f - u * 7) * wob, 0); } for (int z = 0; z < 3; z++) for (int i = 1; i < cn - 1; i++) cp[i] = Vector3.Lerp(cp[i], (cp[i - 1] + cp[i + 1]) / 2, .5f);
            var shade = Color.Lerp(Palette.Css("#ddd6f0"), Color.white, Max(bite, tele > 0 ? 1 : 0)).A(gone); cloak.Wear("boss/hollowthread.cloak", hit); cloak.Draw(shade, Lerp(.68f, 1.04f, hangK) * (1 + .05f * Mathf.Clamp01(tele * 4) + .03f * (phase - 1)));
            for (int f = 0; f < 4; f++)
            {   // what the hem has become follows a little late, and lies along the floor
                var p = fronds[f].p; Vector3 d0 = (cp[cn - 7] - cp[cn - 10]).normalized, nn = new Vector3(-d0.y, d0.x); int at = cn - 8 - f % 2 * 2; var top = cp[at] + nn * ((f - 1.5f) * .8f * Lerp(.6f, 1, hangK)); if ((p[0] - top).magnitude > 6) for (int j = 0; j < p.Length; j++) p[j] = top + d0 * j * .6f; p[0] = top; float low = -(G - 8) / 32;
                for (int j = 1; j < p.Length; j++) { var d = p[j] - p[j - 1] + d0 * .05f + new Vector3(Sin(age * 3 + f * 2 - j * .7f) * .02f, -.03f * hangK); if (j > 1) d = d.normalized + (p[j - 1] - p[j - 2]) * .9f; else d = d.normalized + d0 * .8f; p[j] = p[j - 1] + d.normalized * .85f; if (!deep && p[j].y < low) p[j].y = low; } for (int j = 1; j < p.Length - 1; j++) p[j] = Vector3.Lerp(p[j], (p[j - 1] + p[j + 1]) / 2, .5f); fronds[f].Wear("boss/hollowthread.frond" + f % 2, hit); fronds[f].Draw(shade, 1);
            }
            for (int j = 0; j < rings.Length; j++) { bool lit = die > 0 && dieT > .5f + (rings.Length - j) * .14f; rings[j].enabled = gems[j].enabled = lit; if (!lit) continue; var q = At(Neck + 4 + j * 3.4f); float s = .5f; rings[j].transform.position = q; rings[j].transform.localScale = Vector3.one * s; gems[j].transform.position = q; gems[j].transform.localScale = Vector3.one * s * .7f; gems[j].color = Color.Lerp(Warm, Color.HSVToRGB(j * .13f % 1, .3f, 1), .6f); }
            for (int j = 0; j < wisps.Length; j++) { int i = 5 + j * 3 / 2; bool on = i < cn - 1; wisps[j].enabled = on; if (!on) continue; int sd = j % 2 == 0 ? 1 : -1; var d = cp[i + 1] - cp[i - 1]; var nn = new Vector3(-d.y, d.x).normalized; float w = Lerp(1, 1.7f, i / (float)cn) * Lerp(.62f, 1, hangK); wisps[j].transform.position = cp[i] + nn * (w * sd); wisps[j].transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * 57.29578f + sd * (24 + Sin(age * 3 + j) * 14)); wisps[j].transform.localScale = new Vector3(.8f, .7f * sd, 1); wisps[j].color = Color.white.A(gone); }
            for (int i = 0; i < 3; i++) { knots[i].enabled = knotC > .05f; if (!knots[i].enabled) continue; knots[i].transform.position = At(Neck + 2 + i * 3); knots[i].transform.rotation = Quaternion.Euler(0, 0, -14 + i * 16 + Sin(age * 9 + i) * 4); knots[i].transform.localScale = new Vector3(2.5f - i * .2f, 2.2f, 1) * (.4f + .6f * knotC); }
            Arms(dt, hit, gone, deep);
            // the face: leans a little the way it is going
            var v = new Vector2(hp_.x - shownX, hp_.y - shownY) / Max(dt, .001f); shownX = hp_.x; shownY = hp_.y; svx = Lerp(svx, Clamp(v.x, -30, 30), U.Damp(7, dt)); float lean = Mathf.DeltaAngle(0, (hd + PI / 2) * 57.29578f) / 57.29578f; rot = Lerp(rot, -(Clamp(lean, -1, 1) * .45f + limpC * -side * .4f) * 57.3f + (die > 0 ? Sin(dieT * 50) * 6 * die : 0) + headTilt, U.Damp(14, dt)); rig.root.localPosition = new Vector3(0, Mid - 2.8f * Mathf.Clamp01((cy - G - 34) / 50)); rig.root.localRotation = Quaternion.Euler(0, 0, rot); rig.root.localScale = new Vector3(.72f, .82f, 1) * big;
            bool torn = crack > 1, hot = tele > 0 || jaw > .5f; split = Lerp(split, torn ? .085f + Sin(age * 6) * .03f + jaw * .05f + die * .25f : 0, U.Damp(8, dt)); float J = Mathf.Clamp01(Max(jaw, die)) * .5f + limpC * .1f; Vis(mask, !torn); Vis(jawP, !torn); Vis(maskL, torn); Vis(maskR, torn); Vis(jawL, torn); Vis(jawR, torn); Vis(maw, J > .03f); Size(maw, 1, .62f + J * 1.1f); Move(jawP, 0, -J); Move(jawL, -split * 1.25f, -J); Move(jawR, split * 1.25f, -J); Move(maskL, -split, 0); Move(maskR, split, 0); Turn(maskL, split * 22); Turn(maskR, -split * 22); Turn(jawL, -J * 9); Turn(jawR, J * 9); Size(rift, .2f + split * 2.6f, 1.02f + J * .1f); rift.color = Color.white.A(torn ? .8f + Sin(age * 21) * .15f : 0); Vis(crack1, crack == 1); Vis(crack2, torn); Turn(jawP, limpC * Sin(age * 3) * 5);
            sway = Lerp(sway, svx, U.Damp(3, dt)); Turn(mane1, sway * .9f + Sin(age * 1.7f) * 4); Turn(mane2, sway * .55f - Sin(age * 2.3f) * 5); float puff = 1 + .1f * Mathf.Clamp01(tele * 4) + .05f * phase + Sin(age * 13) * .012f; Size(mane1, puff, puff); Size(mane2, puff, puff); for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; float hs = 1 + (phase - 1) * .06f, flare = s * (Sin(age * 1.9f) * 1.5f - (hot ? 5 : 0) + limpC * -7); Turn(horns[i], flare); Size(horns[i], hs, hs); Turn(dangles[i], -rot + Sin(age * 2.7f + i * 2) * 7 - svx * 1.6f); Move(dangles[i], s * (hs - 1) * 1.2f + flare * .02f, (hs - 1) * 2.4f); Turn(drips[i], -rot * .9f + Sin(age * 2 + i * 2) * 5 - svx); Move(drips[i], s * split, 0); Size(drips[i], 1, 1 + limpC * .3f + crack * .08f);
                var L = lights[i]; Move(L, s * split + Clamp((bead.cx - cx) / 260, -1, 1) * .13f, Clamp((cy - bead.cy) / 260, -1, 1) * .08f); float e = (hot ? 1.35f : .95f) * (1 - limpC * .45f) * (torn ? 1.15f : 1) + maskFlash * .3f; Size(L, e, e * (hot ? .8f : 1)); L.color = Color.white.A(1 - limpC * .35f);
            }
            halo.color = Color.white.A(.32f + .28f * Mathf.Clamp01(maskFlash) + (tele > 0 ? .16f : 0) + (torn ? .1f : 0));
            if (faceA < 1 || faded) { faded = faceA < 1; foreach (var q in new[] { mask, jawP, maw, halo, crack1, crack2 }) q.color = q.color.A(q.color.a * faceA); foreach (var q in new[] { mane1, mane2, horns[0], horns[1], dangles[0], dangles[1], drips[0], drips[1] }) q.color = Color.white.A(faceA); for (int i = 0; i < 2; i++) lights[i].color = lights[i].color.A(lights[i].color.a * eyeA[i]); }
            DrawHole(dt);
            // marks: the ring it means to close, with its way out; barbs about to fall; dizzy stars; where it will come up
            int dn = 0; void Dot(float X, float Y, float s, float a) { if (dn >= dots.Length) return; var q = dots[dn++]; q.enabled = true; q.transform.position = U.W(X, Y); q.transform.localScale = Vector3.one * s; q.color = Color.white.A(a); }
            if (coilOn) { const int N = 24; for (int i = 0; i < N; i++) { float a = coilGap + coilW / 2 + (TAU - coilW) * ((i + age * 2.4f % 1) / N), X = coilC.x + Cos(a) * CoilR, Y = coilC.y + Sin(a) * CoilR; if (Y < G - 8) Dot(X, Y, .5f + .7f * coilK, .5f + .5f * coilK); } } foreach (var q in shedAt) Dot(q.x, q.y + 6, 1.2f + Sin(age * 30 + q.x) * .25f, shedGlow); if (mode == "fight" && !under && (stunned || open > 0)) for (int i = 0; i < 3; i++) { float a = age * 5 + i * TAU / 3; Dot(cx + Cos(a) * 44, cy - 78 + Sin(a) * 11, .75f, .95f); } while (dn < dots.Length && dots[dn].enabled) dots[dn++].enabled = false;
            way.enabled = coilOn; if (coilOn) { float r = CoilR + 6; way.transform.position = U.W(coilC.x + Cos(coilGap) * r, Min(coilC.y + Sin(coilGap) * r, G - 40)); way.transform.rotation = Quaternion.Euler(0, 0, -coilGap * 57.29578f); way.transform.localScale = Vector3.one * (1.5f + Sin(age * 14) * .15f); }
            fissure.enabled = eruptT > 0; if (fissure.enabled) { float k = 1 - eruptT / eruptMax; fissure.transform.position = U.W(eruptX, G); fissure.transform.localScale = new Vector3(.5f + .6f * k, .6f + .5f * k, 1) * (1 + Sin(age * 60) * .04f * k); } for (int i = 0; i < 3; i++) { binds[i].enabled = bindT > 0 && mode == "fight"; if (!binds[i].enabled) continue; binds[i].transform.position = U.W(bead.cx, bead.cy); binds[i].transform.rotation = Quaternion.Euler(0, 0, age * 170 + i * 60); binds[i].transform.localScale = Vector3.one * (.9f + Sin(age * 12 + i) * .06f); }
        }
        /// Two long arms from the shoulders: 0 before the cloak, 1 behind it. They warn before it does.
        void Arms(float dt, bool hit, float gone, bool deep)
        {
            Vector2 a0 = bod[Neck], a1 = bod[Neck + 4], ax = (a1 - a0).normalized, nn = new Vector2(-ax.y, ax.x); if (nn.x * side + nn.y * .5f < 0) nn = -nn; bool wind = tele > 0 || jaw > .5f || maskFlash > .4f; float stream = 1 - hangK;
            for (int i = 0; i < 2; i++)
            {
                float f = i == 0 ? 1 : -1; const float L1_ = 98, L2_ = 106; var at = bod[Neck] + ax * 26 + nn * (f * Lerp(15, 25, hangK)); Vector2 to; bool grip = false;
                if (stream > .5f) { to = bod[Mathf.Min(nSeg - 1, Neck + 13)] + nn * (f * 40); grip = true; }
                else if (limp > .3f && at.y > G - 230) to = new Vector2(at.x + side * f * (i == 0 ? 128 : 112), G - 14);
                else if (limp > .3f) to = at + new Vector2(side * f * 40, 190);
                else if (cast > 0) { var d = new Vector2(bead.cx - at.x, bead.cy - at.y).normalized; to = at + (d + new Vector2(0, f * .28f)).normalized * 196; grip = true; }
                else if (wind) to = at + new Vector2(side * (i == 0 ? 104 : -112), i == 0 ? -128 : -118);
                else to = at + new Vector2(side * f * (i == 0 ? 74 : 86) + Sin(age * 1.6f + i * 2) * 8, 134 + Sin(age * 1.2f + i) * 9);
                palm[i] = Vector2.Lerp(palm[i], to, U.Damp(stream > .5f ? 18 : wind ? 11 : 8, dt)); var v = palm[i] - at; float m = v.magnitude; if (m < 1) { v = Vector2.up; m = 1; } if (m > L1_ + L2_ - 4) { palm[i] = at + v / m * (L1_ + L2_ - 4); v = palm[i] - at; m = L1_ + L2_ - 4; } if (m < 40) { m = 40; palm[i] = at + v.normalized * 40; } if (!deep && palm[i].y > G - 10) palm[i].y = G - 10; v = palm[i] - at; m = Max(20, v.magnitude);
                var dir = v / m; float c = Clamp((L1_ * L1_ + m * m - L2_ * L2_) / (2 * L1_ * m), -1, 1), h = L1_ * Mathf.Sqrt(1 - c * c); var side_ = new Vector2(-dir.y, dir.x); var want = nn * f + new Vector2(0, limp > .3f ? -1.6f : -.25f); elbow[i] = Lerp(elbow[i], Vector2.Dot(side_, want) > 0 ? 1 : -1, U.Damp(14, dt)); var el = at + dir * (L1_ * c) + side_ * (h * elbow[i]);
                float An(Vector2 p, Vector2 q) => Mathf.Atan2(p.y - q.y, q.x - p.x) * 57.29578f; float A1 = An(at, el), A2 = An(el, palm[i]), len1 = (el - at).magnitude / 32, len2 = (palm[i] - el).magnitude / 32; float fl(float a) => Mathf.Cos(a * Mathf.Deg2Rad) >= 0 ? 1 : -1;
                void Set(SpriteRenderer q, Vector2 p, float rotZ, float sx, float sy) { q.transform.position = U.W(p.x, p.y); q.transform.rotation = Quaternion.Euler(0, 0, rotZ); q.transform.localScale = new Vector3(sx, sy, 1); q.color = Color.white.A(gone); q.sharedMaterial = hit ? Art.Flash : Art.Lit; }
                Set(uppers[i], at, A1, len1 / 2.73f, 1.05f * fl(A1)); Set(fores[i], el, A2, len2 / 3.04f, 1.05f * elbow[i] > 0 ? 1.05f : -1.05f); float turnH = grip ? 0 : wind ? side * f * -46 : limp > .3f ? side * f * 6 : side * f * 14; hands[i].sprite = grip ? gripS : clawS; Set(hands[i], palm[i], A2 + turnH, 1.12f, 1.12f * (side * f > 0 ? 1 : -1) * (wind ? -1 : 1));
            }
        }
        class Cloth
        {
            public readonly Vector3[] p; public readonly float len; readonly float wid; readonly Mesh mesh; readonly MeshRenderer r; readonly Vector3[] v; readonly Color[] col; readonly Transform on; string art; static readonly Dictionary<string, Material> flat = new Dictionary<string, Material>(); bool flash;
            public Cloth(Transform on, string art, int n, int order)
            {
                this.on = on; p = new Vector3[n]; v = new Vector3[n * 3]; col = new Color[n * 3]; var uv = new Vector2[n * 3]; var tri = new int[(n - 1) * 12]; var sp = Art.Get(art); len = sp.rect.height / sp.pixelsPerUnit; wid = sp.rect.width / sp.pixelsPerUnit; for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) uv[i * 3 + k] = new Vector2(k * .5f, 1 - i / (n - 1f));
                for (int i = 0, q = 0; i < n - 1; i++) for (int k = 0; k < 2; k++) { int a = i * 3 + k; tri[q++] = a; tri[q++] = a + 1; tri[q++] = a + 3; tri[q++] = a + 1; tri[q++] = a + 4; tri[q++] = a + 3; } mesh = new Mesh { name = art }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri; r = Art.Mesh(on, mesh, Art.TexMat(art), order, "cloth"); this.art = art;
            }
            public int Order { set => r.sortingOrder = value; }
            static Material Flat(string a) { if (flat.TryGetValue(a, out var m) && m && m.mainTexture) return m; return flat[a] = new Material(Art.Flash) { mainTexture = Art.Tex(a) }; }
            public void Wear(string a, bool hit) { if (a == art && hit == flash) return; art = a; flash = hit; r.sharedMaterial = hit ? Flat(a) : Art.TexMat(a); }
            /// Points are in the world; the mesh lives in the figure, so it is mirrored and squashed with it.
            public void Draw(Color c, float wide = 1)
            {
                int n = p.Length; for (int i = 0; i < n; i++) { Vector3 a = on.InverseTransformPoint(p[Mathf.Max(0, i - 1)]), b = on.InverseTransformPoint(p[Mathf.Min(n - 1, i + 1)]), m = on.InverseTransformPoint(p[i]), d = (b - a).normalized; var s = new Vector3(-d.y, d.x) * wid * .5f * wide; m.z = 0; v[i * 3] = m - s; v[i * 3 + 1] = m; v[i * 3 + 2] = m + s; col[i * 3] = col[i * 3 + 1] = col[i * 3 + 2] = c; }
                mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
            }
        }
    }
}
