using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The hollow at the middle of the Strand, which learned to want: a horned bead for a face, a long neck of thread, a cloak with nobody in it, and two arms made of needles.
    /// Drifting, the cloak hangs; when it strikes or closes, the whole length of it streams out along the way the head went, and only then does it bite.
    /// It hunts with its own length: rings Bead, cages Bead, copies Bead. Wherever it overreaches it knots, and then it can be struck.
    [BossId("hollowthread")]
    public class HollowThread : Boss
    {
        const float Gap = 16, Mid = .875f; const int Most = 46; static readonly Color Void = Palette.Css("#c9a4ff"), Ink = Palette.Css("#0a0614"), Pale = Palette.Css("#efe4ff"), Warm = Palette.Css("#ffe6a8");
        struct Past { public float x, y; public int f; public Box? atk; }
        readonly List<Vector2> path = new List<Vector2>(); readonly Vector2[] seg = new Vector2[Most]; readonly List<Past> hist = new List<Past>(); readonly List<Line> lines = new List<Line>();
        int nSeg = 36, count, crack; float hd = -PI / 2, knot, knotC, bindT, jaw, limp, limpC, open, orbit, shedGlow, maskFlash, split, eruptX, eruptT, eruptMax = 1, coilK; bool under, harmless, freeze, coilOn, zig, biting; float bite; const int Neck = 6; readonly Vector2[] bod = new Vector2[Most], hang = new Vector2[Most], was = new Vector2[Most]; float hangK = 1, side = -1, cast; Vector2 sho; Vector2 coilC, home, from0; float coilGap, coilW; const float CoilR = 185; Pits pits; Vector2 look2; readonly List<Vector2> shedAt = new List<Vector2>();

        public HollowThread(Game g, Marker m) : base(g, m, new BossCfg { id = "hollowthread", music = "boss_hollow", w = 56, h = 56, air = true, glints = 0, introTime = 2.8f, stagger = 95, staggerWindow = 2.5f, staggerTime = 1.4f, warn = Void })
        {
            if (dead) return; noPhysics = true; faceTurns = false; home = new Vector2(cx, cy); look2 = home; for (int i = 0; i < 60; i++) path.Add(new Vector2(cx, cy + 240 - i * 4)); Rebuild(); sho = new Vector2(cx + 60, cy); for (int i = 0; i < Most; i++) hang[i] = was[i] = new Vector2(sho.x + (i - Neck) * 3, cy + (i - Neck) * 15); for (int i = 0; i < 6; i++) Hang(1 / 60f); if (rig != null) Collect(); if (room.look == "cradle") foreach (var q in g.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "cradle/moon") { sky = q; sky.color = sky.color.A(0); }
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
            Hang(dt); cast = Max(0, cast - dt); jaw = Max(0, jaw - dt * 2); open = Max(0, open - dt); eruptT = Max(0, eruptT - dt * speedMul); maskFlash = Max(0, maskFlash - dt * 1.5f); limpC += (limp - limpC) * U.Damp(6, dt); knotC += (knot - knotC) * U.Damp(knot > 0 ? 14 : 7, dt);
        }
        protected override void Think(float dt) { if (bindT <= 0) return; bindT -= dt; var b = bead.m; b.vx = Clamp(b.vx, -120, 120); if (b.vy < -420) b.vy = -420; if (b.mode is BeadMotor.Mode.Dash or BeadMotor.Mode.Comet) b.mode = BeadMotor.Mode.Normal; }
        protected override void Idle(float dt) { float a = anim * 1.1f; SetC(home.x + Cos(a) * 92, home.y + Sin(a * 2) * 40); hd = a + PI / 2; }
        protected override void OnStart() { from0 = new Vector2(cx, cy); home = new Vector2(cx, Max(cy, G - 285)); Sfx("unravel", 1.2f, .7f); }
        protected override void IntroUpdate(float dt, float t)
        {   // pours out of what is left of the moon in a widening spiral, then turns its face on Bead
            float r = 40 + t * 90, a = t * 5; SetC(home.x + Cos(a) * r * .9f, home.y + Sin(a) * r * .5f); SetC(Lerp(from0.x, cx, Min(1, t * 3)), Lerp(from0.y, cy, Min(1, t * 3))); ClampIn(); hd = a + PI / 2; if (Rnd() < .5f) fx.Bits(cx, cy, 1, Ink, 160, 0, TAU, .28f, .8f); if (t <= 2.2f) return; jaw = 1; if (t - dt > 2.3f || t <= 2.3f) return;
            Sfx("screech", 1.3f); Sfx("bossRoar", 1, .7f); g.hud.Flash(Ink.A(.7f), .5f); Shake(10, .8f); g.cam.Punch(1); maskFlash = 1; fx.Ring(cx, cy, 10, 500, .9f, Void);
        }
        protected override void OnInterrupt()
        {
            coilOn = freeze = harmless = noStagger = false; shedAt.Clear(); shedGlow = limp = bindT = eruptT = knot = 0; if (under) { under = false; SetC(cx, Min(cy, G - 90)); path.Add(new Vector2(cx, cy)); Jumped(); } if (mode == "fight") hittable = true; foreach (var s in lines) s.dead = true; lines.Clear();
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
            yield return A("taut", Taut, 2.2f * k, () => phase >= 2); yield return A("mirror", Mirror, 1.6f * k, () => phase >= 2 && !g.ents.Exists(e => e is Double && !e.dead)); yield return A("surge", Surge, 3 * k, () => phase >= 3);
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
        class Loop : Shot { readonly HollowThread o_; public Loop(HollowThread o, float X, float Y, float VX, float VY) : base(o.g, X, Y, VX, VY, new Opt { art = "shot/hollowthread_loop", r = 13, life = 3.2f, homing = 1.3f, ignoreWalls = true, tint = Color.white }) { o_ = o; } public override void OnHitPlayer() { o_.bindT = 1.1f; g.snd.Play("tangleHit"); base.OnHitPlayer(); } public override void Render(float a, float dt) { base.Render(a, dt); tr.localScale = Vector3.one * 1.4f; tr.localRotation = Quaternion.Euler(0, 0, age * 260); } }
        IEnumerator Bind()
        {
            yield return Prowl(.4f, 300); tele = .45f; Sfx("charge"); WarnCircle(cx, cy, 44, .45f); yield return Frames(.45f, k => jaw = 1); int n = phase >= 2 ? 4 : 3; for (int i = 0; i < n; i++) { float a = Atan2(bead.cy - cy, bead.cx - cx) + (i - (n - 1) / 2f) * .5f; jaw = 1; g.Add(new Loop(this, cx, cy, Cos(a) * 330, Sin(a) * 330)); cast = .3f; Sfx("throw"); yield return .12f; } yield return Prowl(.6f, 300); if (bindT > 0) yield return Lash(1); yield return .2f;
        }

        // ---------------------------------------------------------------- a stretch of thread or of undone floor: chalk first, then it is real
        class Line : Ent
        {
            readonly HollowThread o; readonly Vector2 a, b; readonly float warn, live, width; readonly bool floor; readonly string sfx; readonly LineRenderer l; float t; bool on;
            public Line(HollowThread o, Vector2 a, Vector2 b, float warn, float live, float width, bool floor, string sfx) : base(o.g, a.x, a.y, 1, 1, "line")
            {
                this.o = o; this.a = a; this.b = b; this.warn = warn; this.live = live; this.width = width; this.floor = floor; this.sfx = sfx; l = Art.Thread(tr, .1f, floor ? Art.Actor + 14 : Art.Actor + 1); l.sharedMaterial = floor ? UndoneM : CordM; l.textureScale = new Vector2(floor ? .39f : .78f, 1); l.positionCount = 12; l.enabled = false; o.lines.Add(this); if (floor) o.Warn(a.x, a.y - 9, b.x - a.x, 16, warn); else o.WarnLine(a.x, a.y, b.x, b.y, width + 8, warn);
            }
            public override bool Harmful => on; public override IEnumerable<Box> HitBoxes() { var p = new Vector2(g.bead.cx, g.bead.cy); var d = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, d) / Max(1, d.sqrMagnitude)); if ((p - a - d * k).magnitude < width * .5f + 7) yield return g.bead.Hurtbox; }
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
        class Thorn : Shot { public Thorn(Game g, float X, float Y, float VX, float VY, float grav) : base(g, X, Y, VX, VY, new Opt { art = "shot/hollowthread_barb", r = 7, gravity = grav, life = 3, tint = Color.white }) { } public override void Render(float a, float dt) { base.Render(a, dt); tr.localScale = Vector3.one * Mathf.Min(2.3f, .6f + age * 9); } }
        void Barb(float X, float Y, float VX, float VY, float grav) { float k = Mathf.Sqrt(speedMul); g.Add(new Thorn(g, X, Y, VX * k, VY * k, grav)); }

        // ---------------------------------------------------------------- SHED: hangs overhead, its whole length lit, and drops barbs in a comb. Stand between them
        IEnumerator Shed()
        {
            int dir = bead.cx < MidX ? 1 : -1; float Y = Max(arena.y + 60, Min(bead.cy, G - 30) - 300), sx = Clamp(bead.cx - dir * 520, L0 + 40, L1 - 40), a = dir > 0 ? 0 : PI; yield return Steer(sx, Y, 900, 9, .8f, 40); yield return Straight(a, 1000, .95f); int combs = phase >= 2 ? 2 : 1, every = phase >= 2 ? 3 : 4;
            for (int c = 0; c < combs; c++)
            {
                if (c > 0) yield return Straight(a, 600, every * Gap / 2 / 600); Sfx("warn"); shedAt.Clear(); shedGlow = 1; var xs = new List<Vector2>(); for (int i = 4; i < nSeg; i += every) xs.Add(bod[i]); shedAt.AddRange(xs); foreach (var s in xs) Warn(s.x - 11, G - 26, 22, 26, 1.05f); tele = .5f; yield return .5f; foreach (var s in xs) Barb(s.x, s.y, 0, 280, 700); shedGlow = 0; shedAt.Clear(); Sfx("spit"); yield return .45f;
            }
            yield return .3f;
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
                int dir = (bead.cx < MidX ? 1 : -1) * (i % 2 == 1 ? -1 : 1); float x0 = Dig(bead.cx - dir * 400), x1 = Dig(bead.cx + dir * 400), y0 = G + 70, H = y0 - Clamp(bead.cy, arena.y + 80, G - 70); Vector2 At(float u) => new Vector2(Lerp(x0, x1, u), y0 - 4 * H * u * (1 - u)); float warn = i == 0 ? .8f : .62f; var prev = At(0); for (int k = 1; k <= 12; k++) { var q = At(k / 12f); if (Min(prev.y, q.y) < G) { Vector2 a = prev, b = q; if (a.y > G) a = Vector2.Lerp(b, a, (G - b.y) / (a.y - b.y)); if (b.y > G) b = Vector2.Lerp(a, b, (G - a.y) / (b.y - a.y)); WarnLine(a.x, a.y, b.x, b.y, 40, warn); } prev = q; }
                Erupt(At(.5f - Mathf.Sqrt(Max(0, .25f - (y0 - G) / (4 * H)))).x, warn); yield return warn; SetC(x0, y0); Jumped(); path.Add(new Vector2(x0, G + 200)); Sfx("burst", 1.2f); Shake(6, .3f); Shards(eruptX, G, 18, 380, -PI / 2, 1.2f); bool low = true; biting = true; yield return Frames(.95f, u => { var q = At(u); var q2 = At(Min(1, u + .02f)); SetC(q.x, q.y); hd = Atan2(q2.y - q.y, q2.x - q.x); jaw = .8f; under = q.y > G - 6; hittable = !under; if (under && !low) { Shards(cx, G, 14, 300, -PI / 2, 1.4f); Sfx("rockBreak", .7f); Shake(4, .2f); } low = under; }); under = true; hittable = false; yield return .12f;
            }
            float rx = RestX(bead.cx + Rand(-160, 160)); SetC(rx, G + 60); Jumped(); path.Add(new Vector2(rx, G + 200)); SetC(rx, G + 40); under = false; hittable = true; Shards(rx, G, 12, 260, -PI / 2, 1.6f); hd = -PI / 2; yield return Straight(-PI / 2, 700, .16f); count = 0; yield return Gasp(rx);   // drags itself out onto solid ground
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
            harmless = noStagger = true; hittable = false; yield return Steer(MidX, G - 300, 800, 8, .5f, 30); g.HitStop(.3f); g.hud.Flash(Ink.A(.85f), .8f); Shake(14, 1); g.cam.Punch(1); Sfx("screech", 1.3f, n == 2 ? 1 : .8f); Sfx("bossRoar", 1.3f, .8f); maskFlash = 1.5f; fx.Ring(cx, cy, 10, 600, 1, Void); Shards(cx, cy, 44, 480); fx.Bits(cx, cy, 16, Pale, 420, 0, TAU, .26f, 1.1f);
            float to; if (n >= 3) { crack = 2; to = 46; speedMul *= 1.1f; Sfx("crystalBreak", 1.2f); fx.Ring(cx, cy, 10, 260, .6f, Color.white); } else { crack = 1; to = 41; speedMul *= 1.06f; } int n0 = nSeg; yield return Frames(.8f, k => { hd += .25f; jaw = 1; SetC(cx + Cos(hd) * 4, cy + Sin(hd) * 4); nSeg = Mathf.RoundToInt(Lerp(n0, to, k)); });
            if (n >= 3 && pits == null)
            {   // it plunges into the floor and tears it open
                under = true; yield return Straight(PI / 2, 1400, .3f); Shake(16, 1.4f); Sfx("rockBreak", 1.3f); Sfx("explode", 1.2f); pits = (Pits)g.Add(new Pits(this, new Vector2(L0 + arena.w * .18f, L0 + arena.w * .41f), new Vector2(L0 + arena.w * .59f, L0 + arena.w * .82f))); foreach (var q in pits.at) Shards((q.x + q.y) / 2, G, 30, 420, -PI / 2, 1.6f); yield return Straight(-PI / 2, 1200, .35f); under = false; yield return .4f;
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
        protected override bool Solid => !harmless && limp == 0 && mode == "fight";
        protected override IEnumerable<Box> Shape() { if (mode != "fight" || under) yield break; if (cy < G + 10) yield return Head; for (int i = 1; i < Neck + 4; i++) { float r = i < Neck ? 11 : 20; if (bod[i].y < G) yield return new Box(bod[i].x - r, bod[i].y - r, r * 2, r * 2); } }
        public override IEnumerable<Box> HitBoxes() { if (Solid) { if (cy < G + 10) yield return new Box(cx - 18, cy - 30, 36, 58); if (biting && hangK < .5f) for (int i = 3; i < nSeg - 2; i += 2) if (bod[i].y < G - 4) yield return new Box(bod[i].x - 9, bod[i].y - 9, 18, 18); } foreach (var q in hits) yield return q; }
        protected override void OnDeath() { bool deep = under; OnInterrupt(); under = false; hittable = false; limp = 1; if (deep) SetC(cx, G - 90); g.cam.focus = new Vector2(cx, Min(cy, G - 150)); g.cam.focusZoom = .82f; }
        protected override void OnFinish()
        {   // what it kept is let go, and the moon is whole again
            g.cam.focus = null; for (int i = 0; i < Most / 6; i++) if (rings[i] && rings[i].enabled) fx.Ring(rings[i].transform.position.x * 32, -rings[i].transform.position.y * 32, 4, 60, .6f, Warm); for (int i = 0; i < nSeg; i += 2) { fx.Fluff(bod[i].x, bod[i].y, 1, Ink, 120, -1.57f, 2, .4f, 1.3f); fx.Spark(bod[i].x, bod[i].y, 1, Warm, 160, -1.57f, 1, .15f, 1.2f); } fx.Ring(cx, cy, 20, 600, 1.3f, Color.white); if (!echo) { save.Set("boss_selene"); if (sky) { g.Add(new MoonBack(g, sky)); sky = null; } } g.Ending("B");
        }
        class MoonBack : Ent { readonly SpriteRenderer s; public MoonBack(Game g, SpriteRenderer s) : base(g, 0, 0, 1, 1, "moonback") { this.s = s; } public override void Step(float dt) { if (age > 3) dead = true; } public override void Render(float a, float dt) { if (s) s.color = s.color.A(Mathf.Clamp01(age / 2.2f)); } public override void Gone() { if (s) s.color = s.color.A(1); } }
        public override void Gone() { if (sky) sky.color = sky.color.A(1); if (stuff) Kit.Kill(stuff.gameObject); }

        // ================================================================= the puppet
        SpriteRenderer sky; Transform stuff; LineRenderer rope; Vector3[] pts = new Vector3[Most + 1]; readonly SpriteRenderer[] rings = new SpriteRenderer[8], gems = new SpriteRenderer[8], wisps = new SpriteRenderer[16], dots = new SpriteRenderer[26], binds = new SpriteRenderer[3], horns = new SpriteRenderer[2], dangles = new SpriteRenderer[2], drips = new SpriteRenderer[2], lights = new SpriteRenderer[2]; Cloth cloak; readonly Cloth[] fronds = new Cloth[4]; readonly SpriteRenderer[] uppers = new SpriteRenderer[2], fores = new SpriteRenderer[2], hands = new SpriteRenderer[2], knots = new SpriteRenderer[3]; readonly Vector2[] palm = new Vector2[2]; readonly float[] elbow = new float[2]; Sprite clawS, gripS; SpriteRenderer way, fissure, halo, mane1, mane2, maw, jawP, mask, jawL, jawR, maskL, maskR, crack1, crack2, rift; UnityEngine.Rendering.SortingGroup group; float rot, sway, shownX, shownY, svx; int depth = 99;
        static Material ropeM, cordM, undoneM, ropeF; static Material Tiled(ref Material m, string art, Material of) { if (m && m.mainTexture) return m; m = new Material(of) { mainTexture = Art.Tex(art) }; m.mainTexture.wrapMode = TextureWrapMode.Repeat; return m; } static Material RopeM => Tiled(ref ropeM, "boss/hollowthread.rope", Art.Lit); static Material RopeF => Tiled(ref ropeF, "boss/hollowthread.rope", Art.Flash); static Material CordM => Tiled(ref cordM, "boss/hollowthread.cord", Art.Lit); static Material UndoneM => Tiled(ref undoneM, "boss/hollowthread.undone", Art.Unlit);
        void Collect()
        {
            group = rig.root.GetComponent<UnityEngine.Rendering.SortingGroup>(); var two = new Dictionary<string, int>(); void Nth(SpriteRenderer[] to, SpriteRenderer q, string n) { two.TryGetValue(n, out int i); if (i < 2) to[i] = q; two[n] = i + 1; } foreach (var q in rig.root.GetComponentsInChildren<SpriteRenderer>()) { string n = q.name.Substring("boss/hollowthread.".Length); switch (n) { case "halo": halo = q; break; case "mane1": mane1 = q; break; case "mane2": mane2 = q; break; case "horn": Nth(horns, q, n); break; case "dangle": Nth(dangles, q, n); break; case "maw": maw = q; break; case "jaw": jawP = q; break; case "mask": mask = q; break; case "jawl": jawL = q; break; case "jawr": jawR = q; break; case "maskl": maskL = q; break; case "maskr": maskR = q; break; case "crack1": crack1 = q; break; case "crack2": crack2 = q; break; case "rift": rift = q; rift.sharedMaterial = Art.Unlit; break; case "light": Nth(lights, q, n); q.sharedMaterial = Art.Unlit; break; case "drip": Nth(drips, q, n); break; } }
            stuff = Kit.Node("hollow", g.actors); SpriteRenderer New(string art, int order, bool lit = true) { var q = Art.Put(stuff, art, order, default, 1, 0, lit); q.enabled = false; return q; } rope = Art.Thread(stuff, .1f, 0); rope.sharedMaterial = RopeM; rope.textureScale = new Vector2(.48f, 1); rope.numCornerVertices = 5; rope.numCapVertices = 3; rope.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.5f, .8f), new Keyframe(1, .95f)); rope.widthMultiplier = .62f; rope.positionCount = 0; cloak = new Cloth(stuff, "boss/hollowthread.cloak", 30, 0); for (int i = 0; i < 4; i++) { fronds[i] = new Cloth(stuff, "boss/hollowthread.frond" + i % 2, 8, 0); for (int j = 0; j < 8; j++) fronds[i].p[j] = U.W(bod[nSeg - 1].x + j * 14, bod[nSeg - 1].y); } for (int i = 0; i < 2; i++) { uppers[i] = New("boss/hollowthread.upper", 0); fores[i] = New("boss/hollowthread.fore", 0); hands[i] = New("boss/hollowthread.hand", 0); uppers[i].enabled = fores[i].enabled = hands[i].enabled = true; palm[i] = new Vector2(cx, cy + 120); } clawS = Art.Get("boss/hollowthread.hand"); gripS = Art.Get("boss/hollowthread.grip"); for (int i = 0; i < 3; i++) knots[i] = New("boss/hollowthread.bind", 0); for (int i = 0; i < wisps.Length; i++) wisps[i] = New("boss/hollowthread.wisp", 0); for (int i = 0; i < rings.Length; i++) { rings[i] = New("boss/hollowthread.ring", 0); gems[i] = New("item/greatbead", 0); }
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
            for (int i = 1; i < n; i++) pts[i] = At(i - 1 + (i == n - 1 ? .5f : 0)) + new Vector3(Sin(age * 5 + i), Cos(age * 4 + i)) * .04f; rope.positionCount = n; rope.SetPositions(pts); rope.sharedMaterial = hit ? RopeF : RopeM; bite = Lerp(bite, biting && limp == 0 ? 1 : 0, U.Damp(12, dt)); float gone = 1 - Mathf.Clamp01((die - .45f) / .55f); rope.startColor = rope.endColor = Color.white.A(gone);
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
            var v = new Vector2(hp_.x - shownX, hp_.y - shownY) / Max(dt, .001f); shownX = hp_.x; shownY = hp_.y; svx = Lerp(svx, Clamp(v.x, -30, 30), U.Damp(7, dt)); float lean = Mathf.DeltaAngle(0, (hd + PI / 2) * 57.29578f) / 57.29578f; rot = Lerp(rot, -(Clamp(lean, -1, 1) * .45f + limpC * -side * .4f) * 57.3f + (die > 0 ? Sin(dieT * 50) * 6 * die : 0), U.Damp(14, dt)); rig.root.localPosition = new Vector3(0, Mid - 2.8f * Mathf.Clamp01((cy - G - 34) / 50)); rig.root.localRotation = Quaternion.Euler(0, 0, rot); rig.root.localScale = new Vector3(.72f, .82f, 1);
            bool torn = crack > 1, hot = tele > 0 || jaw > .5f; split = Lerp(split, torn ? .085f + Sin(age * 6) * .03f + jaw * .05f + die * .25f : 0, U.Damp(8, dt)); float J = Mathf.Clamp01(Max(jaw, die)) * .5f + limpC * .1f; Vis(mask, !torn); Vis(jawP, !torn); Vis(maskL, torn); Vis(maskR, torn); Vis(jawL, torn); Vis(jawR, torn); Vis(maw, J > .03f); Size(maw, 1, .62f + J * 1.1f); Move(jawP, 0, -J); Move(jawL, -split * 1.25f, -J); Move(jawR, split * 1.25f, -J); Move(maskL, -split, 0); Move(maskR, split, 0); Turn(maskL, split * 22); Turn(maskR, -split * 22); Turn(jawL, -J * 9); Turn(jawR, J * 9); Size(rift, .2f + split * 2.6f, 1.02f + J * .1f); rift.color = Color.white.A(torn ? .8f + Sin(age * 21) * .15f : 0); Vis(crack1, crack == 1); Vis(crack2, torn); Turn(jawP, limpC * Sin(age * 3) * 5);
            sway = Lerp(sway, svx, U.Damp(3, dt)); Turn(mane1, sway * .9f + Sin(age * 1.7f) * 4); Turn(mane2, sway * .55f - Sin(age * 2.3f) * 5); float puff = 1 + .1f * Mathf.Clamp01(tele * 4) + .05f * phase + Sin(age * 13) * .012f; Size(mane1, puff, puff); Size(mane2, puff, puff); for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; float hs = 1 + (phase - 1) * .06f, flare = s * (Sin(age * 1.9f) * 1.5f - (hot ? 5 : 0) + limpC * -7); Turn(horns[i], flare); Size(horns[i], hs, hs); Turn(dangles[i], -rot + Sin(age * 2.7f + i * 2) * 7 - svx * 1.6f); Move(dangles[i], s * (hs - 1) * 1.2f + flare * .02f, (hs - 1) * 2.4f); Turn(drips[i], -rot * .9f + Sin(age * 2 + i * 2) * 5 - svx); Move(drips[i], s * split, 0); Size(drips[i], 1, 1 + limpC * .3f + crack * .08f);
                var L = lights[i]; Move(L, s * split + Clamp((bead.cx - cx) / 260, -1, 1) * .13f, Clamp((cy - bead.cy) / 260, -1, 1) * .08f); float e = (hot ? 1.35f : .95f) * (1 - limpC * .45f) * (torn ? 1.15f : 1) + maskFlash * .3f; Size(L, e, e * (hot ? .8f : 1)); L.color = Color.white.A(1 - limpC * .35f);
            }
            halo.color = Color.white.A(.32f + .28f * Mathf.Clamp01(maskFlash) + (tele > 0 ? .16f : 0) + (torn ? .1f : 0));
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
