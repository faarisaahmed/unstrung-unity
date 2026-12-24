using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Wind Without Rest: a storm wearing the shape of a bird. Its wind is the fight: it shoves, drags, lifts and pins,
    /// and the weathervane through its skull always tells which way the air is about to go.
    [BossId("galeharrow")]
    public class Galeharrow : Boss
    {
        static readonly Color Slate = new Color(.36f, .45f, .63f), Pale = new Color(.86f, .94f, 1), Ice = new Color(.72f, .92f, 1), Lamp = new Color(1, .82f, .5f); const float Sit = 46, SK = .84f;
        class Gust { public int dir, cur; public float str, t, tele, dur, flipAt; public bool warned; } Gust gust; class Storm { public float t, tele = 1, dur = 4.6f, a, emit; public int dir; } Storm storm;
        class Streak { public SpriteRenderer pic; public float x, y, vx, vy, t, life, a, k; public bool on; } readonly List<Streak> streaks = new List<Streak>(); class Later_ { public float t; public Action fn; } readonly List<Later_> timers = new List<Later_>();
        class Twist { public float x, t, tele = .9f, dur = 3.6f, v; public LineRenderer l, shade; } readonly List<Twist> twists = new List<Twist>(); class Bolt { public float x, t, tele; public bool struck; public LineRenderer l; public float jag; } readonly List<Bolt> bolts = new List<Bolt>(); readonly LineRenderer[] arms = new LineRenderer[3];
        // where it wants to hang, and the shape it wants to be in
        float tx, ty, homeY, flap, flapRate = 7, dive, inhaling, wake, fallV; bool drift = true; float spread, fold, beak, ground, open, lean, beat, reach;
        readonly SpriteRenderer shade;

        public Galeharrow(Game g, Marker m) : base(g, m, new BossCfg { id = "galeharrow", music = "boss_optional", w = 140, h = 112, air = true, noPhysics = true, glints = 260, introTime = 2.6f, stagger = 70, staggerWindow = 2.4f, staggerTime = 1.6f, scale = SK, warn = new Color(.86f, .95f, 1) })
        {
            if (dead) return; homeY = Max(arena.y + 90, groundY - 262); x = Clamp(x, L0 + 40, L1 - w - 40); y = groundY - Sit - h / 2; tx = cx; ty = cy; Jumped(); trigger = new Box(cx - 330, arena.y, 660, arena.h); Lit(280, Lamp, .8f, new Vector2(-1.8f, 1.2f));
            shade = Art.Put(g.actors, "fx/soft", Art.Prop + 3, default, 1, 0, false); for (int i = 0; i < 3; i++) { arms[i] = Line("coil", .34f, Art.Prop + 4); arms[i].positionCount = sp.Length; arms[i].enabled = false; }
        }
        public override void Gone() { Drop(shade); foreach (var s in streaks) Drop(s.pic); foreach (var t in twists) { Drop(t.l); Drop(t.shade); } foreach (var b_ in bolts) Drop(b_.l); foreach (var a in arms) Drop(a); }
        static void Drop(UnityEngine.Object o) { if (o is Component c && c) Kit.Kill(c.gameObject); }

        // ================================================================= body
        float L0 => arena.x; float L1 => arena.x + arena.w; float Mid => arena.x + arena.w / 2; float SideX(int s) => s < 0 ? L0 + 130 : L1 - 130; static float Ease(float k) => k * k * (3 - 2 * k); void At(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        protected override Box BodyBox() => new Box(cx - 50, cy - 40, 100, 84);
        public override IEnumerable<Box> HurtBoxes() { yield return BodyBox(); yield return Lump("head", -.7f, .1f, 56, 54); yield return Lump("head", -2.2f, -.1f, 52, 34); }
        public override IEnumerable<Box> HitBoxes() { if (dead) yield break; if (!stunned && open < .5f) yield return BodyBox(); foreach (var q in hits) yield return q; }
        public override void Hurt(float dmg, int dir, string src) { if (hittable && mode == "fight") { fx.Bits(Clamp(bead.cx, x, x + w), Clamp(bead.cy, y, y + h), 4, Slate, 320); fx.Fluff(cx, cy, 2, Pale, 240); } base.Hurt(dmg, dir, src); }
        void Hover(float dt, float k) { if (!drift) return; x += (tx - cx) * Min(1, k * dt); y += (ty + Sin(anim * 2.2f) * 10 - cy) * Min(1, k * dt); }
        /// The wind takes Bead by the coat.
        void Push(float dx)
        {
            if (bead.dead || g.cutscene != null || mode != "fight") return; var m = bead.m; if (m.mode is BeadMotor.Mode.Hang or BeadMotor.Mode.Hook or BeadMotor.Mode.Magnet or BeadMotor.Mode.Pound) return; var q = m.b; room.MoveX(ref q, dx, m.grounded ? 10 : 0); m.b = q;
        }
        void Beat(float k = 1) { beat = k; flap = 0; }
        void After(float t, Action fn) => timers.Add(new Later_ { t = t, fn = fn });

        protected override void Idle(float dt) { ground = 1; fold = .8f; lean = .8f; wake = 0; if (Rnd() < .02f) Blow(Pick(-1, 1), .35f); Air(dt); }
        protected override void IntroUpdate(float dt, float t)
        {   // the window lights; it shakes itself out, climbs, and shows how wide it is
            wake = Mathf.Clamp01(t * 2.4f); bool At_(float q) => t >= q && t - dt < q; if (At_(.55f)) { ground = fold = lean = 0; Beat(); flapRate = 15; Sfx("rustle"); Sfx("howl", .8f); fx.Dust(cx, groundY, 14, look.dust, 300); ty = homeY; tx = cx; } if (t > .55f) { Hover(dt, 4.2f); flap += dt * flapRate; }
            if (At_(1.25f)) { spread = beak = 1; Sfx("screech", 1.3f, .8f); Shake(9, .7f); g.cam.Punch(1); for (int i = 0; i < 20; i++) Blow(i % 2 * 2 - 1, 1); } if (At_(2.1f)) { spread = beak = 0; flapRate = 7; } if (t > .5f && Rnd() < .5f) Blow(Pick(-1, 1), .6f); Air(dt);
        }
        protected override void Think(float dt)
        {
            Hover(dt, 2.5f); flap += dt * flapRate; for (int i = 0; i < timers.Count; i++) { var q = timers[i]; if ((q.t -= dt * speedMul) <= 0) { timers.RemoveAt(i--); q.fn(); } }
            if (gust != null)
            {   // it leans in, slackens for a breath, and may come back from the other side
                var G = gust; G.t += dt; bool on = G.t > G.tele; int dir = G.flipAt > 0 && G.t > G.flipAt ? -G.dir : G.dir; float lull = G.flipAt > 0 ? Mathf.Clamp01(Abs(G.t - G.flipAt) * 3 - .25f) : 1; if (G.flipAt > 0 && !G.warned && G.t > G.flipAt - .55f) { G.warned = true; Sfx("rustle", 1.2f, 1.2f); }
                if (G.cur != dir) { if (G.cur != 0) { Sfx("screech"); Shake(4, .3f); Beat(); } G.cur = dir; } if (Rnd() < (on ? .95f * lull : .4f)) Blow(dir, on ? 1 : .5f); if (on) Push(dir * G.str * lull * Min(1, (G.t - G.tele) * 3) * dt); if (G.t > G.tele + G.dur) gust = null;
            }
            if (inhaling > 0) { float d = cx - bead.cx; if (Abs(d) > 80) Push(Mathf.Sign(d) * inhaling * dt); if (Rnd() < .85f) Suck(); if (Rnd() < .3f) { float X = cx + facing * Rand(160, 520); fx.Bits(X, groundY - 6, 1, look.dust, 260, facing > 0 ? -2.7f : -.45f, .4f, .14f); } }
            foreach (var T in twists)
            {
                T.t += dt; float k = T.t - T.tele; if (k <= 0 || k >= T.dur) continue; T.x = Clamp(T.x + Clamp(bead.cx - T.x, -1, 1) * T.v * dt, L0 + 40, L1 - 40); hits.Add(new Box(T.x - 26, arena.y, 52, groundY - arena.y)); float d = bead.cx - T.x; if (Abs(d) < 230 && Abs(d) > 20) Push(-Mathf.Sign(d) * 110 * (1 - Abs(d) / 230) * dt); if (Rnd() < .5f) fx.Dust(T.x, groundY, 1, look.dust, 160); if (Rnd() < .2f) fx.Bits(T.x, groundY - Rand(0, 300), 1, Slate, 200);
            }
            for (int i = twists.Count - 1; i >= 0; i--) if (twists[i].t > twists[i].tele + twists[i].dur + .5f) { Drop(twists[i].l); Drop(twists[i].shade); twists.RemoveAt(i); }
            foreach (var q in bolts) { q.t += dt; if (q.t > q.tele && !q.struck) { q.struck = true; Sfx("laser", .8f, .8f); Sfx("crystalBreak", .4f, .7f); Shake(5, .2f); fx.Spark(q.x, groundY - 4, 12, Ice, 420, -1.57f, 2.4f); fx.Dust(q.x, groundY, 5, look.dust, 180); } if (q.t > q.tele && q.t < q.tele + .22f) hits.Add(new Box(q.x - 20, arena.y, 40, groundY - arena.y)); }
            for (int i = bolts.Count - 1; i >= 0; i--) if (bolts[i].t > bolts[i].tele + .5f) { Drop(bolts[i].l); bolts.RemoveAt(i); }
            if (storm != null) Wheel(dt); if (dive != 0 && Rnd() < .8f) fx.Dust(cx + Rand(-30, 30), cy + Rand(-20, 20), 1, Pale, 60); if (phase >= 3 && Rnd() < .08f) fx.Spark(cx + Rand(-50, 50), cy + Rand(-36, 36), 3, Ice, 180, 0, TAU, .09f); Air(dt);
            x = Clamp(x, L0, L1 - w); y = Clamp(y, arena.y - 10, groundY - Sit - h / 2);
        }
        /// The whole hall wheels round it: one wall lifts, the floor carries one way and the roof the other.
        void Wheel(float dt)
        {
            var S = storm; S.t += dt; bool on = S.t > S.tele && S.t < S.tele + S.dur; S.a += S.dir * (on ? .95f : .3f) * dt; bool below = bead.cy > cy; if (Rnd() < .8f) Blow(Rnd() < .5f ? -S.dir : S.dir, on ? .8f : .4f, true); if (Rnd() < .7f) { float X = S.dir > 0 ? L0 + Rand(4, 140) : L1 - Rand(4, 140); Whisk(X, groundY - Rand(0, 200), 0, -700, .8f, .9f); }
            if (on) { Push(S.dir * (below ? -1 : 1) * 150 * dt); bool lift = S.dir > 0 ? bead.cx < L0 + 150 : bead.cx > L1 - 150; if (lift && bead.cy > arena.y + 120 && bead.m.mode != BeadMotor.Mode.Hang && !bead.dead && g.cutscene == null) bead.m.vy = Min(bead.m.vy, -430); if ((S.emit -= dt) <= 0) { S.emit = .3f; for (int k = 0; k < 3; k++) { float a = S.a + k * TAU / 3; Quill(cx + Cos(a) * 60, cy + Sin(a) * 60, Cos(a) * 230, Sin(a) * 230, 4.5f); } } }
            if (S.t > S.tele + S.dur) storm = null;
        }
        public override void Step(float dt)
        {   // dying, it comes down like washing off a line
            base.Step(dt); if (mode != "dying") return; Air(dt); ground = 1; float to = groundY - Sit - h / 2; if (y < to) { fallV += 900 * dt; y = Min(to, y + fallV * dt); if (y >= to) { Sfx("slam"); Shake(9, .4f); fx.Dust(cx, groundY, 18, look.dust, 320); fx.Fluff(cx, groundY - 20, 14, Pale, 300); } } x = Clamp(x, L0, L1 - w);
        }

        // ================================================================= wind you can see
        Vector2 Beak => new Vector2(cx + facing * 128, cy - 14 + lean * 24);
        void Whisk(float X, float Y, float VX, float VY, float a, float life, float k = 1) { Streak s = null; foreach (var q in streaks) if (!q.on) { s = q; break; } if (s == null) { if (streaks.Count >= 70) return; s = new Streak { pic = Art.Put(g.actors, "shot/galeharrow_wind" + (streaks.Count % 3 == 0 ? 2 : 1), Art.Actor + 6, default, 1, 0, false) }; streaks.Add(s); } s.x = X; s.y = Y; s.vx = VX; s.vy = VY; s.a = a; s.t = 0; s.life = life; s.k = k * Rand(.8f, 1.5f); s.on = true; }
        void Blow(int dir, float a, bool wide = false) { Whisk(bead.cx - dir * Rand(60, 660), groundY - Rand(8, 460), dir * Rand(700, 1200), wide ? Rand(-60, 60) : 0, a, 1.1f); }
        void Suck() { var b_ = Beak; float d = Rand(260, 560), Y = Rand(-170, 130); Whisk(b_.x + facing * d, b_.y + Y, -facing * d * 1.7f, -Y * 1.7f, 1, .56f, .8f); }
        void Air(float dt) { foreach (var s in streaks) { if (!s.on) continue; s.t += dt; s.x += s.vx * dt; s.y += s.vy * dt; if (s.t > s.life) s.on = false; } }

        // ================================================================= words
        IEnumerator During(float sec, Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += 1 / 60f) { fn(t / T); yield return null; } fn(1); }
        IEnumerator FlyTo(float X, float Y, float time)
        {
            X = Clamp(X, L0 + w / 2 + 10, L1 - w / 2 - 10); Y = Clamp(Y, arena.y + h / 2, groundY - Sit); drift = false; float x0 = cx, y0 = cy; time = Max(time, Hypot(X - x0, Y - y0) / 950); if (Abs(X - x0) > 60) facing = X > x0 ? 1 : -1;
            yield return During(time, k => { float e = Ease(k), nx = Lerp(x0, X, e), ny = Lerp(y0, Y, e); vx = (nx - cx) * 60; vy = (ny - cy) * 60; At(nx, ny); }); vx = vy = 0; tx = cx; ty = cy; drift = true;
        }
        IEnumerator Rise() { ground = open = 0; Beat(); flapRate = 14; Sfx("rustle"); fx.Dust(cx, groundY, 8, look.dust, 240); yield return FlyTo(cx, homeY, .6f); flapRate = 7; }
        static void Big(float k, Shot s) { var p = s.tr.Find("pic"); if (p) p.localScale = Vector3.one * k; }
        Shot Quill(float X, float Y, float VX, float VY, float life = 4) { var s = Fire(X, Y, VX, VY, new Opt { art = "shot/galeharrow_feather", r = 8, life = life, tint = Pale }); Big(1.9f, s); return s; }

        protected override IEnumerable<Attack> Attacks()
        {
            yield return new Attack("gust", Headwind, gust != null ? 0 : 2); yield return new Attack("inhale", Inhale, DistX() > 260 ? 2 : 1); yield return new Attack("dive", Stoop, 2.2f); yield return new Attack("swoop", Swoop, 1.9f); yield return new Attack("feathers", Fan, 1.7f);
            yield return new Attack("tornado", Tornado, twists.Count > 0 ? 0 : 1.8f, () => phase >= 2); yield return new Attack("thunder", Thunder, 1.7f, () => phase >= 3); yield return new Attack("eye", EyeOfIt, .55f, () => phase >= 3);
        }

        // ================================================================= what it does
        IEnumerator Headwind()
        {   // the wind gathers, then shoves Bead at a wall; feathers ride it in four lanes, one always open. Later it veers halfway
            int dir = bead.cx < Mid ? -1 : 1; yield return FlyTo(Clamp(bead.cx - dir * 410, SideX(-1), SideX(1)), homeY - 10, .7f); facing = dir; spread = 1; tele = .75f; Sfx("screech"); float dur = 2.7f + phase * .3f; gust = new Gust { dir = dir, str = 170 + phase * 30, tele = .75f, dur = dur, flipAt = phase >= 2 ? .75f + dur * .5f : 0 }; yield return .75f; flapRate = 16; spread = .45f; Sfx("howl"); int last = -1;
            for (int i = 0, n = 3 + phase; i < n; i++)
            {
                int fd = gust != null && gust.cur != 0 ? gust.cur : dir, rows = phase >= 2 ? 4 : 3, gap = Mathf.Min(rows - 1, (int)(Rnd() * rows)); if (gap == last) gap = (gap + 1) % rows; last = gap; float sx = fd == dir ? cx + dir * 40 : fd > 0 ? L0 + 10 : L1 - 10; Lanes(fd, sx, gap, .4f); yield return .4f;
                Beat(.6f); for (int r = 0; r < 4; r++) if (r != gap) Quill(sx, groundY - 18 - r * 46, fd * 340, 0, 6); Sfx("throw"); yield return .45f;
            }
            for (int i = 0; i < 400 && gust != null; i++) yield return null; gust = null; flapRate = 7; spread = 0; open = .4f; yield return .5f; open = 0;
        }
        void Lanes(int fd, float sx, int gap, float life) { for (int r = 0; r < 4; r++) if (r != gap) Warn(fd > 0 ? sx : sx - 240, groundY - 18 - r * 46 - 11, 240, 22, life); }

        IEnumerator Inhale()
        {   // one long breath drags Bead across the hall to its beak. The wind dies: that is the snap coming
            int side = bead.cx < Mid ? 1 : -1; yield return FlyTo(Clamp(bead.cx + side * 430, SideX(-1), SideX(1)), groundY - 120, .7f); FacePlayer(); drift = false; beak = .8f; lean = 1; tele = .5f; Sfx("rustle"); yield return .5f; inhaling = 220 + phase * 20; Sfx("freezeBreath", 1.2f, .8f); yield return 1.5f;
            inhaling = 0; int f = facing; var z = new Box(f > 0 ? cx + 50 : cx - 280, cy - 60, 230, groundY - cy + 60); Warn(z.x, z.y, z.w, z.h, .46f); beak = 1.25f; reach = -.5f; tele = .46f; Sfx("tick"); yield return .46f;
            beak = 0; reach = 1; Sfx("slash", 1.3f, .7f); Sfx("clink", 1, .6f); Shake(7, .2f); g.cam.Kick(f * 6, 0); float x0 = cx, y0 = cy; Zone(z.x, z.y, z.w, z.h, .16f); fx.Spark(cx + f * 215, cy + 50, 16, Palette.Bone, 520); fx.Dust(cx + f * 200, groundY, 8, look.dust, 260); yield return During(.08f, k => At(Clamp(x0 + f * 50 * k, L0 + w / 2, L1 - w / 2), y0 + 34 * k)); yield return .25f;
            reach = lean = 0; float y1 = cy; yield return During(.15f, k => At(cx, Lerp(y1, y0, k))); if (phase >= 2 && DistX() > 220) { tx = cx; ty = homeY; drift = true; Chain("feathers"); yield return .2f; yield break; }
            // winded: it coughs the air back out, harmlessly, and hangs there
            Yank(bead.cx * 2 - cx, 380, -160); beak = .6f; for (int i = 0; i < 12; i++) Whisk(Beak.x, Beak.y + Rand(-30, 30), f * Rand(700, 1100), Rand(-160, 160), 1, .5f); fx.Fluff(Beak.x, Beak.y, 10, Pale, 380, f > 0 ? 0 : PI, 1); Sfx("rustle", 1, .7f); open = 1; yield return 1.1f; open = beak = 0; drift = true; tx = cx; ty = homeY; yield return .3f;
        }

        IEnumerator Stoop()
        {   // locks a line and drops like a stone, ploughs a furrow, and lies there dazed; then a wing-beat shoves Bead off
            int reps = phase >= 2 && Rnd() < .65f ? 2 : 1;
            for (int r = 0; r < reps; r++)
            {
                float sx = Clamp(bead.cx + Pick(-1, 1) * Rand(180, 280), L0 + 100, L1 - 100); yield return FlyTo(sx, Max(arena.y + 80, groundY - (r > 0 ? 280 : 320)), r > 0 ? .35f : .5f); FacePlayer(); drift = false; float ax = bead.cx, T = r > 0 ? .55f : .7f, y1 = groundY - Sit; bool locked = false; var line = WarnLine(cx, cy, ax, y1, 88, T + .1f); tele = T; Sfx("screech"); spread = 1; Fx.Warning rut = null;
                yield return During(T, k =>
                {
                    if (k < .5f) { ax = Clamp(bead.cx, L0 + 80, L1 - 80); FacePlayer(); } else if (!locked) { locked = true; facing = ax >= cx ? 1 : -1; float a = ax - facing * 40, b_ = Clamp(ax + facing * 200, L0, L1); rut = Warn(Min(a, b_), groundY - 60, Abs(b_ - a), 60, T * .5f + .4f); }
                    line.a = new Vector2(cx, cy); line.b = new Vector2(ax, y1); y -= .5f * (1 - k);
                });
                spread = 0; fold = 1; float x0 = cx, y0 = cy, d = Hypot(ax - x0, y1 - y0), sp_ = 1150 * speedMul; dive = Atan2(y1 - y0, Abs(ax - x0)); facing = ax >= x0 ? 1 : -1; Sfx("dash", 1.2f, .7f); for (float s = 0; s < d; s += sp_ / 60) { At(Lerp(x0, ax, s / d), Lerp(y0, y1, s / d)); yield return null; }
                At(ax, y1); dive = 0; Sfx("slam", 1.2f); Shake(9, .35f); g.HitStop(.04f); g.cam.Kick(0, 7); fx.Dust(cx, groundY, 18, look.dust, 340); fx.Fluff(cx, groundY - 10, 8, Pale, 300); fold = 0; ground = 1; reach = .6f; int f = facing;
                yield return During(.32f, k => { x = Clamp(x + f * 520 * (1 - k) / 60, L0, L1 - w); hits.Add(new Box(f > 0 ? cx + 30 : cx - 120, groundY - 60, 90, 60)); if (Rnd() < .8f) { fx.Bits(cx + f * 90, groundY - 2, 2, look.dust, 320, -1.57f + f * .6f, .8f, .16f); fx.Dust(cx + f * 60, groundY, 1, look.dust, 200); } }); reach = 0;
                if (r < reps - 1) { tele = .3f; yield return .28f; ground = 0; Beat(); continue; }
                open = 1; yield return 1.05f; open = 0; spread = 1; tele = .4f; Sfx("rustle"); yield return .4f; if (DistX() < 320) Yank(bead.cx * 2 - cx, 520, -240); for (int i = 0; i < 14; i++) { int s = i % 2 * 2 - 1; Whisk(cx + s * 40, groundY - Rand(10, 130), s * Rand(600, 1100), 0, 1, .5f); } fx.Dust(cx, groundY, 16, look.dust, 420); Sfx("howl"); spread = 0; yield return Rise();
            }
            drift = true; tx = cx; ty = homeY; yield return .3f;
        }

        IEnumerator Swoop()
        {   // skims the floor from end to end, wheels, and beats a wall of wind back over the hall with one gap in it
            int side = bead.cx < Mid ? 1 : -1; float xa = SideX(side), xb = SideX(-side), top = Max(arena.y + 80, groundY - 300), low = groundY - Sit; yield return FlyTo(xa, top, .6f); facing = -side; tele = .7f; Sfx("screech"); spread = 1; drift = false; Vector2 On(float k) => new Vector2(Lerp(xa, xb, k), top + (low - top) * Sin(PI * k)); for (int i = 0; i < 10; i++) { var a = On(i / 10f); var b_ = On((i + 1) / 10f); WarnLine(a.x, a.y, b_.x, b_.y, 88, .7f + i * .11f); }
            yield return During(.7f, k => { }); spread = 0; fold = .55f; Sfx("dash", 1.2f, .8f); float px_ = cx, py_ = cy; yield return During(1.25f, k => { var p = On(k); vx = (p.x - px_) * 60; vy = (p.y - py_) * 60; px_ = p.x; py_ = p.y; At(p.x, p.y); dive = Atan2(vy, Abs(vx)) * .8f; if (cy > groundY - 110) { fx.Dust(cx, groundY, 1, look.dust, 260); if (Rnd() < .5f) Whisk(cx, groundY - Rand(4, 60), vx * .5f, -60, .8f, .4f); } });
            dive = vx = vy = 0; fold = 0; facing = side; int last = -1, sets = phase >= 2 ? 3 : 2;
            for (int wv = 0; wv < (phase >= 2 ? 2 : 1); wv++)
            {
                int gs = Mathf.Min(sets - 1, (int)(Rnd() * sets)); if (gs == last) gs = (gs + 1) % sets; last = gs; float X = cx + side * 60; void Block(int a, int b_) { if (b_ >= a) Warn(X - 16, groundY - 18 - b_ * 36 - 16, 32, (b_ - a) * 36 + 32, .5f); } Block(0, gs * 2 - 1); Block(gs * 2 + 2, 7); spread = 1; tele = .5f; Sfx("rustle"); yield return .5f;
                spread = 0; Beat(); Sfx("throw", 1.2f, .7f); Sfx("howl"); Shake(4, .15f); for (int i = 0; i < 8; i++) if (i / 2 != gs) Big(1.45f, Fire(X, groundY - 18 - i * 36, side * 420, 0, new Opt { art = "shot/galeharrow_gale", r = 14, life = arena.w / 420 + .6f, ignoreWalls = true, tint = Pale, quiet = true })); for (int i = 0; i < 6; i++) Whisk(X, groundY - Rand(20, 290), side * 760, 0, .7f, .7f); yield return .6f;
            }
            tx = cx; ty = homeY; drift = true; open = .4f; yield return .7f; open = 0;
        }

        IEnumerator Fan()
        {   // aimed fans that alternate their offset: what was safe is not, next time
            FacePlayer(); drift = true; ty = homeY - 30; spread = 1; tele = .6f; Sfx("rustle"); int n = 5 + phase;
            for (int v = 0; v < (phase >= 2 ? 4 : 3); v++)
            {
                // chalk rays follow Bead, then hold still for a breath before the volley
                bool ring = phase >= 3 && v % 2 > 0; int m = ring ? 14 : n; float a0 = 0, T = v == 0 ? .62f : .42f; float Ray(int i) => ring ? a0 + .22f + i * TAU / 14 : a0 + (i - (n - 1) / 2f) * .2f + (v % 2 > 0 ? .1f : 0); var rays = new Fx.LineWarning[m]; for (int i = 0; i < m; i++) rays[i] = WarnLine(cx, cy, cx, cy + 1, 12, T); spread = .95f; tele = T;
                yield return During(T, k => { if (k < .55f || a0 == 0) { FacePlayer(); a0 = Atan2(bead.cy - cy, bead.cx - cx); } for (int i = 0; i < m; i++) { var u = new Vector2(Cos(Ray(i)), Sin(Ray(i))); var c = new Vector2(cx, cy); rays[i].a = c + u * 60; rays[i].b = c + u * (ring ? 170 : 250); } }); spread = 0; Beat(); for (int i = 0; i < m; i++) { float a = Ray(i), sp_ = ring ? 240 : 360; Quill(cx + Cos(a) * 40, cy + Sin(a) * 40, Cos(a) * sp_, Sin(a) * sp_); }
                Sfx("throw"); yield return .16f;
            }
            spread = 0; open = .4f; yield return .6f; open = 0;
        }

        IEnumerator Tornado()
        {   // winds cloud on to nothing until it stands up by itself, and goes looking
            drift = true; ty = homeY; tele = .6f; spread = 1; flapRate = 14; Sfx("rustle"); float px_ = bead.cx; var xs = new List<float> { Clamp(px_ + Pick(-1, 1) * 230, L0 + 60, L1 - 60) }; xs.Add(Clamp(px_ * 2 - xs[0], L0 + 60, L1 - 60)); if (phase >= 3) xs.Add(px_ < Mid ? L1 - 90 : L0 + 90);
            foreach (float X in xs) { var T = new Twist { x = X, v = 70 + phase * 12, tele = .9f / speedMul, shade = Line("coil", .72f, Art.Prop + 5), l = Line("coil", .5f, Art.Actor + 5) }; T.shade.positionCount = T.l.positionCount = tw.Length; twists.Add(T); Warn(X - 27, arena.y, 54, groundY - arena.y, .9f); }
            yield return .9f; Sfx("burst"); Sfx("howl"); Shake(5, .3f); yield return 1f; flapRate = 7; spread = 0; yield return .5f;
        }

        void Strike(float X, float tele_, float delay = 0) { if (X < L0 + 20 || X > L1 - 20) return; void Go() { if (mode != "fight") return; Warn(X - 20, arena.y, 40, groundY - arena.y, tele_); bolts.Add(new Bolt { x = X, tele = tele_ / speedMul }); } if (delay > 0) After(delay, Go); else Go(); }
        IEnumerator Thunder()
        {   // three rows of lightning, each stitched between the last
            drift = true; ty = homeY - 40; tele = .5f; spread = 1; Sfx("warn"); yield return .5f; for (int v = 0; v < 3; v++) { float b_ = bead.cx + (v % 2 > 0 ? 95 : 0); for (int i = -2; i <= 2; i++) Strike(b_ + i * 190, .7f); Sfx("charge"); tele = .7f; beak = .3f; yield return .7f; beak = 0; Beat(.7f); spread = .3f; yield return .15f; spread = 1; } spread = 0; open = .4f; yield return .7f; open = 0;
        }

        IEnumerator EyeOfIt()
        {   // the hall wheels round it: arms of feathers, a wall that lifts. Then it has nothing left and falls out of the sky
            noStagger = true; yield return FlyTo(Mid, arena.y + arena.h * .36f, .8f); drift = false; spread = 1; beak = .8f; tele = 1; Sfx("screech", 1.3f, .8f); Shake(6, 1); WarnCircle(cx, cy, 120, 1); storm = new Storm { tele = 1 / speedMul, dir = Pick(-1, 1), a = Rand(0, TAU) }; flapRate = 18; for (int i = 0; i < 900 && storm != null; i++) { if (i == 60) beak = 0; yield return null; }
            storm = null; flapRate = 3; spread = 0; open = .4f; noStagger = false; Sfx("screech", 1, .6f); Warn(cx - 54, groundY - 90, 108, 90, .85f); float y0 = cy, x0 = cx; yield return During(.4f, k => At(x0 + Sin(k * 30) * 4, y0 - 14 * Sin(k * PI))); fold = .5f; yield return During(.45f, k => At(x0, Lerp(y0, groundY - Sit, k * k)));
            fold = 0; Sfx("slam", 1.2f); Shake(9, .3f); fx.Dust(cx, groundY, 18, look.dust, 340); fx.Fluff(cx, groundY - 10, 12, Pale, 320); ground = open = 1; yield return 2f; yield return Rise(); yield return .3f;
        }

        // ================================================================= turning points
        protected override void OnPhase(int n) { Sfx("screech"); Shake(7, .6f); tele = .8f; speedMul *= 1.06f; if (n == 3) g.hud.Flash(Ice.A(.4f), .3f); Interrupt(Veer()); if (n == 3) Chain("eye"); }
        IEnumerator Veer()
        {   // it screams, and the wind changes
            noStagger = true; yield return FlyTo(cx, homeY - 30, .4f); spread = beak = 1; torn = phase; Sfx("bossRoar"); Sfx("howl", 1.3f); g.cam.Punch(1); for (int i = 0; i < 26; i++) Blow(i % 2 * 2 - 1, 1); fx.Bits(cx, cy, 26, Slate, 420); fx.Fluff(cx, cy, 16, Pale, 380); if (phase >= 3) for (int i = 0; i < 4; i++) Strike(cx + Rand(-300, 300), .6f, .02f + i * .15f); yield return 1f; spread = beak = 0; noStagger = false; yield return .25f;
        }
        int torn = 1;
        protected override void OnInterrupt() { dive = inhaling = spread = beak = fold = ground = open = lean = reach = vy = 0; gust = null; storm = null; noStagger = false; torn = Mathf.Max(torn, 1); flapRate = 7; tx = cx; ty = cy; drift = true; }
        protected override IEnumerator Staggered()
        {
            stunned = true; drift = false; Sfx("bossHit", 1.3f); Sfx("screech", 1, .7f); Shake(7, .3f); g.SlowMo(.4f, .3f); fx.Bits(cx, cy, 18, Slate, 380); fx.Fluff(cx, cy, 10, Pale, 300); float y0 = cy; fold = .3f; yield return During(.4f, k => At(cx, Lerp(y0, groundY - Sit, k * k))); fold = 0; ground = 1; fx.Dust(cx, groundY, 12, look.dust, 260); Sfx("slam", .8f); yield return cfg.staggerTime; stunned = false; yield return Rise(); yield return .2f;
        }
        protected override void OnDeath() { OnInterrupt(); timers.Clear(); foreach (var t in twists) t.t = Mathf.Max(t.t, t.tele + t.dur); foreach (var q in bolts) q.t = 99; open = ground = beak = 1; fallV = 0; g.cam.focus = new Vector2(cx, groundY - 90); g.cam.focusZoom = .82f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The wind lies down", "In the tower that nobody can find, someone puts out the lamp and sleeps."); }

        // ================================================================= the puppet
        readonly Vector3[] tw = new Vector3[300], sp = new Vector3[46], bo = new Vector3[16]; float s_, f_, b_k, g_, o_, l_, r_, d_, bt, wk, vane, creak, hd; static readonly Dictionary<string, Material> bright = new Dictionary<string, Material>();
        static Material Bright(string n, Texture2D t) { if (bright.TryGetValue(n, out var m) && m && m.mainTexture == t) return m; return bright[n] = new Material(Art.Unlit) { mainTexture = t }; }
        LineRenderer Line(string art, float W, int order) { string n = "shot/galeharrow_" + art; var t = Art.Tex(n); t.wrapModeU = TextureWrapMode.Repeat; var l = Art.Thread(g.actors, W, order); l.widthMultiplier = W; l.sharedMaterial = Bright(n, t); l.textureScale = new Vector2(t.height / (float)t.width / W, 1); l.numCapVertices = 0; return l; }
        static Vector3 Turn(Vector3 v, float deg) => Quaternion.Euler(0, 0, deg) * v; void Put(string n, Vector3 at, float deg, float sx = 1, float sy = 1) { var t = rig[n]; if (!t) return; t.localPosition = at; t.localRotation = Quaternion.Euler(0, 0, deg); t.localScale = new Vector3(sx, sy, 1); }
        void Alpha(string n, float a) { var s = rig.Sprite(n); if (!s) return; s.enabled = a > .01f; s.color = Color.white.A(a); }

        /// Shoulder, wrist, fingers. `m` is 1 for the near wing, -1 for the far one, which is its mirror.
        void Wing(string a, string h_, string t, int m, float A, float H, float T, float sx, float sy)
        {
            var p = rig[a].localPosition; Put(a, p, A * m, sx, sy); var q = p + Turn(new Vector3(2.89f * m * sx, .234f * sy, 0), A * m); Put(h_, q, (A + H) * m, sx, sy); var e = q + Turn(new Vector3(2.2f * m * sx, -.05f * sy, 0), (A + H) * m); Put(t, e, (A + H + T) * m, sx, sy);
            if (m > 0) { Put("varm.glow", p, A, sx, sy); Put("vhand.glow", q, A + H, sx, sy); }
        }
        protected override void Draw(float dt)
        {
            Weather(dt); if (rig == null) return; void E(ref float v, float to, float rate) => v += (to - v) * U.Damp(rate, dt); bool asleep = mode == "dormant", dazed = stunned || mode == "dying" || open > .5f;
            E(ref s_, spread, 9); E(ref f_, fold, 16); E(ref b_k, mode == "dying" && y > groundY - Sit - h / 2 - 40 ? 0 : beak, beak > b_k ? 9 : 30); E(ref g_, ground, 11); E(ref o_, open, 8); E(ref l_, lean, 8); E(ref r_, reach, 24); d_ = Mathf.LerpAngle(d_, dive * 57.3f * .86f + (ground < .5f && dive == 0 ? Mathf.Clamp(Abs(vx) * .014f, 0, 12) : 0), U.Damp(ground > .5f ? 40 : 18, dt)); beat = Mathf.MoveTowards(beat, 0, dt * 3.2f); E(ref bt, beat, 26); E(ref wk, asleep ? 0 : mode == "intro" ? wake : 1, 14);
            float fs = Sin(flap), quiet = Mathf.Clamp01(1 - g_ - f_) * (1 - s_ * .82f) * (1 - o_ * .5f), tr_ = tele > 0 && spread > .5f ? Sin(age * 46) * 1.6f : 0, sag = asleep ? 1 : 0; var root = rig.root; root.localPosition = new Vector3(0, h / 64 - fs * .13f * quiet + (asleep ? Sin(age * 1.4f) * .04f : 0) + (dazed ? 0 : bt * .3f), 0); root.localRotation = Quaternion.Euler(0, 0, d_ + Sin(age * 1.3f) * 2.4f * (1 - g_) + l_ * 5 * (1 - g_) - s_ * 7 + bt * 9); 
            // wings: hanging in the air, thrown wide, swept back for the stoop, or spilled along the floor
            float A = 20 + 34 * fs, H = 4 + 20 * Sin(flap - .8f), T = 2 + 18 * Sin(flap - 1.5f); void Mix(float k, float a, float h_, float t) { A = Lerp(A, a, k); H = Lerp(H, h_, k); T = Lerp(T, t, k); } float br = Sin(age * 2.6f) * 3; Mix(o_ * .85f, -16 + br, -16, -14); Mix(s_, 50 + br + tr_, 8, 9); Mix(bt, -34, -20, -26); float Af = A, Hf = H, Tf = T, sy = 1 - .28f * o_; Mix(f_, 14, -10, -8); Af = Lerp(Af, 128, f_); Hf = Lerp(Hf, 14, f_); Tf = Lerp(Tf, 10, f_); float gx = g_ * (1 - s_);
            if (asleep) { A = 2; H = -2; T = 2; Af = -3; Hf = 5; Tf = 4; } else { A = Lerp(A, -12 + (dazed ? br : 0), gx); H = Lerp(H, 9, gx); T = Lerp(T, 5, gx); Af = Lerp(Af, -10 + (dazed ? -br : 0), gx); Hf = Lerp(Hf, 6, gx); Tf = Lerp(Tf, 6, gx); } float low = Lerp(-70, -4, Mathf.Clamp01(1.4f - (groundY - cy - Sit) / 70)); if (f_ < .3f && gx < .5f) { A = Mathf.Max(A, low); Af = Mathf.Max(Af, low); if (A + H < low * 1.4f) H = low * 1.4f - A; if (Af + Hf < low * 1.4f) Hf = low * 1.4f - Af; } sy *= Lerp(1, .62f, f_) * Lerp(1, .42f, gx); Wing("narm", "nhand", "ntip", 1, An(ref wa, A, dt), An(ref wh, H, dt), An(ref wt, T, dt), Lerp(1, .9f, Mathf.Max(f_, gx)), sy); Wing("farm", "fhand", "ftip", -1, An(ref va, Af, dt), An(ref vh, Hf, dt), An(ref vt, Tf, dt), Lerp(.94f, .78f, Mathf.Max(f_, gx)), sy);
            // tail and legs drag behind whatever the rest is doing
            float drag = Mathf.Clamp(vy * .02f, -14, 22) * (1 - g_); int i_ = 0; foreach (var n in new[] { "tail1", "tail2", "tail3" }) { var t = rig[n]; t.localRotation = Quaternion.Euler(0, 0, (i_ - 1) * (9 + s_ * 9) - 10 * (1 - g_) - drag * .5f + Sin(age * (4.4f + f_ * 9) - i_ * .9f) * (5 - f_ * 2) + g_ * 7); i_++; }
            float tuck = Mathf.Max(g_, Mathf.Clamp01(1.25f - (groundY - cy - Sit) / 90)), leg = Lerp(Lerp(8 + Sin(flap - 1) * 7 * quiet + s_ * -16, 92, Min(1, f_ * 1.7f)), 116, tuck); Put("legn", rig["legn"].localPosition + new Vector3(0, tuck * .32f, 0), leg); Put("legf", rig["legf"].localPosition + new Vector3(0, tuck * .32f, 0), Lerp(leg + 9, -84, tuck)); var hang = rig["legn"].localPosition + Turn(new Vector3(-.05f, -1.55f, 0), leg); Put("bunting", hang, (-14 - drag + Sin(age * 5) * 7) * (1 - tuck) + f_ * 14 * (1 - tuck) + tuck * 9);
            // the head goes where it looks, on a neck that can be paid out
            float aim = asleep || dazed ? 0 : Mathf.Clamp(Mathf.Atan2(bead.cy - cy + 30, Abs(bead.cx - cx) + 60) * 57.3f, -30, 40) * .4f, wantH = asleep ? 13 : dazed ? 20 + Sin(age * 5) * 7 : aim - b_k * 13 + l_ * 4 - s_ * 5; hd = Mathf.LerpAngle(hd, wantH, U.Damp(12, dt)); var neck = rig["neck"]; var np = neck.localPosition; Vector3 hb = new Vector3(-2.344f, .9375f, 0), hp_ = hb + new Vector3(-r_ * 1.55f - l_ * .35f, -r_ * .5f - l_ * .75f - g_ * .62f - (mode == "dying" ? -.12f : dazed ? .22f : 0) + Sin(age * 2.2f) * .05f + s_ * .16f, 0); if (asleep) hp_ = new Vector3(-2.3f, .22f + Sin(age * 1.4f - .4f) * .05f, 0); hs = hs == default ? hp_ : Vector3.Lerp(hs, hp_, U.Damp(26, dt)); hp_ = hs;
            var nv = hp_ - np; float na = Mathf.Atan2(-nv.y, -nv.x) * 57.3f; Put("neck", np, na, nv.magnitude / 1.42f, 1 - Mathf.Clamp01(r_) * .14f); Put("ruff", rig["ruff"].localPosition + nv * .08f, na * .5f + Sin(age * 6) * 1.2f, 1 + (tele > 0 ? .08f : 0), 1 + (tele > 0 ? .08f : 0));
            void Head(string n, float r = 0, float sx = 1, float sy_ = 1) { var t = rig[n]; if (!t) return; Put(n, hp_ + Turn(t.localPosition - hb, hd), hd + r, sx, sy_); } Head("head"); Head("crack"); Head("pole"); Head("jaw", Mathf.Max(0, b_k) * 29 + (asleep ? 0 : dazed ? 9 + Sin(age * 6) * 4 : 0)); for (int i = 0; i < 3; i++) Head("crest" + (i + 1), (new[] { -24f, -7, 12 })[i] * (1 + s_ * .5f - f_ * .6f) + Sin(age * (5 + f_ * 8) - i) * 4 + g_ * 6 - bt * 10); Head("eye.glow"); Head("eyeb.glow"); E(ref frown, asleep ? 1.6f : dazed ? -1 : tele > 0 ? 1 : .2f, 11); Head("brow", frown * 5 + (tele > 0 ? Sin(age * 42) * 1.2f : 0)); rig["brow"].localPosition += Turn(new Vector3(0, -.1f * frown, 0), hd); Head("daze.glow", age * 260);
            float lit = wk * (mode == "dying" ? Mathf.Clamp01(1.6f - dieT) : 1), fl = .88f + .12f * Mathf.PerlinNoise(age * 7, 3); bool spin = dazed && mode != "dying"; Alpha("daze.glow", spin ? 1 : 0); Alpha("eye.glow", spin || torn > 2 ? 0 : lit * fl * (tele > 0 ? 1 : .9f)); Alpha("eyeb.glow", spin || torn < 3 ? 0 : lit * (Mathf.PerlinNoise(age * 22, 1) > .4f ? 1 : .72f)); if (tele > 0) { rig["eye.glow"].localScale = rig["eyeb.glow"].localScale = Vector3.one * 1.14f; }
            Alpha("crack", torn > 1 ? 1 : 0); Alpha("seam", torn < 2 ? 1 : 0); Alpha("heart", torn > 1 ? 1 : 0); Alpha("swirl.glow", torn > 1 ? .75f + .25f * Sin(age * 5) : 0); rig["swirl.glow"].localRotation = Quaternion.Euler(0, 0, -age * (torn > 2 ? 300 : 170)); rig["swirl.glow"].localScale = Vector3.one * (1 + (inhaling > 0 ? .25f : 0)); float v_ = torn > 2 && !asleep ? (Mathf.PerlinNoise(age * 11, 7) > .42f ? 1 : .15f) * (tele > 0 || storm != null ? 1 : .8f) * lit : 0; Alpha("veins.glow", v_); Alpha("varm.glow", v_); Alpha("vhand.glow", torn > 2 && !asleep ? (Mathf.PerlinNoise(age * 11, 29) > .42f ? 1 : .15f) * lit : 0);
            // the vane: the way the wind will go, before it goes
            int wd = 0; if (gust != null) wd = gust.warned ? -gust.dir : gust.dir; else if (inhaling > 0 || lean > .5f) wd = -facing; else if (storm != null) wd = -storm.dir; creak += dt * (asleep ? .5f : dazed || storm != null ? 9 : 1.6f); float to = wd == 0 ? 35 + Sin(creak) * 60 : wd == facing ? 0 : 180; if (storm != null && wd != 0) to = creak * 57.3f; vane = Mathf.MoveTowards(vane, to, Mathf.Max(60, Abs(to - vane) * 9) * dt); float vs = Mathf.Cos(vane * Mathf.Deg2Rad); if (Abs(vs) < .12f) vs = vs < 0 ? -.12f : .12f; Head("vane", wd != 0 ? Sin(age * 38) * 2.5f : Sin(age * 3) * 2, vs);
            float air = Max(0, groundY - cy - Sit), sk = 1 / (1 + air / 180); shade.transform.position = U.W(cx, groundY - 1); shade.transform.localScale = new Vector3(9 * sk + 2, .8f * sk + .2f, 1); shade.color = new Color(.04f, .05f, .12f, .42f * sk);
        }
        float frown, wa, wh, wt, va = 0, vh, vt; Vector3 hs; float An(ref float v, float to, float dt) => v += (to - v) * U.Damp(22, dt);
        void Weather(float dt)
        {
            foreach (var s in streaks) { if (s.pic.enabled != s.on) s.pic.enabled = s.on; if (!s.on) continue; float k = s.t / s.life; s.pic.transform.position = U.W(s.x, s.y); s.pic.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-s.vy, s.vx) * 57.3f); s.pic.transform.localScale = new Vector3(s.k * (.7f + k * .7f), s.k, 1); s.pic.color = Color.white.A(Mathf.Clamp01(s.t * 9) * Mathf.Clamp01((1 - k) * 2.4f) * .85f * s.a); }
            foreach (var T in twists)
            {
                float k = Mathf.Clamp01(T.t / T.tele), on = T.t - T.tele, fade = on < T.dur ? 1 : Mathf.Clamp01(1 - (on - T.dur) / .5f), tall = on < 0 ? k * k * 90 : Lerp(90, groundY - arena.y, Mathf.Clamp01(on * 5)); int n = tw.Length; for (int side = 0; side < 2; side++) { for (int j = 0; j < n; j++) { float u = j / (n - 1f), ph = u * 17 * TAU * Lerp(.22f, 1, tall / (groundY - arena.y)) - age * 15 + (side > 0 ? 2.7f : 0), W = Lerp(15, 44, u * u * .6f + u * .4f) * (1 + .2f * Sin(ph * .31f + age * 5)) * (on < 0 ? .7f : 1) * (.4f + .6f * fade), Y = groundY - 4 - u * tall; tw[j] = U.W(T.x + Sin(u * 7 + age * 4) * 7 * u + Cos(ph) * W, Y + Sin(ph) * (4 + u * 5)); } var l = side > 0 ? T.shade : T.l; l.SetPositions(tw); l.startColor = l.endColor = side > 0 ? new Color(.5f, .6f, .76f, .9f * fade) : Color.white.A((on < 0 ? .75f : 1) * fade); }
            }
            foreach (var q in bolts) { if (q.t < q.tele || q.t > q.tele + .5f) { if (q.l) q.l.enabled = false; continue; } if (!q.l) { q.l = Line("bolt", 1.5f, Art.Actor + 9); q.l.positionCount = bo.Length; } q.l.enabled = true; float k = (q.t - q.tele) / .5f; if ((q.jag -= dt) <= 0) { q.jag = .05f; for (int j = 0; j < bo.Length; j++) { float u = j / (bo.Length - 1f); bo[j] = U.W(q.x + (j == 0 || j == bo.Length - 1 ? 0 : (j % 2 * 2 - 1) * Rand(5, 17)), Lerp(arena.y - 40, groundY, u)); } q.l.SetPositions(bo); } q.l.widthMultiplier = 1.5f * (1 - k * k); q.l.startColor = q.l.endColor = Color.white.A(1 - k * k); }
            for (int i = 0; i < 3; i++) { var l = arms[i]; bool on = storm != null; if (l.enabled != on) l.enabled = on; if (!on) continue; float k = Mathf.Clamp01(storm.t / storm.tele), out_ = Mathf.Clamp01((storm.tele + storm.dur - storm.t) / .5f); for (int j = 0; j < sp.Length; j++) { float u = j / (sp.Length - 1f), r = 60 + u * 720 * k, a = storm.a + i * TAU / 3 - u * 3.1f * storm.dir; sp[j] = U.W(cx + Cos(a) * r, cy + Sin(a) * r * .86f); } l.SetPositions(sp); l.startColor = Color.white.A(.75f * k * out_); l.endColor = Color.white.A(0); }
        }
    }
}
