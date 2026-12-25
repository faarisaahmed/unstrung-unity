using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Who guards the last warmth: a doll's-house stove in a helmet, frozen in line with the empty armour of the rest of the guard. It fights like a dancer.
    /// Everything it does is counted against the music: sixteen steps to a bar, a blow on the beat, "hit, hit, wait, hit". While it wears its shell
    /// the frozen guard behind it keeps the time with their needles. Then the shell bursts, the shield mows them down and melts two holes in the floor,
    /// and it is twice as quick with its stove open. Last it puts out the light and dances by its own fire.
    [BossId("sentinel")]
    public class FrostboundSentinel : Boss
    {
        static readonly Color Rime = new Color(.85f, .96f, 1), Cold = new Color(.56f, .92f, 1), Ember = new Color(1, .7f, .35f), Steel_ = new Color(.9f, .95f, 1);

        // ================================================================= stances. Drawing units, y up, facing left (forward is -x), feet at 0
        /// lean and head in degrees, forward positive; needle angle 0 level ahead, 90 straight down, -90 straight up; h needle hand, s shield, ff/fb far and near foot.
        class Pose { public float lean, drop, hx, hy, ang, sx, sy, sr, ff, fb, head, up; public Pose(float lean, float drop, float hx, float hy, float ang, float ff = -.95f, float fb = .75f, float head = 0, float sx = -2.2f, float sy = 3.3f, float sr = 0, float up = 0) { this.lean = lean; this.drop = drop; this.hx = hx; this.hy = hy; this.ang = ang; this.ff = ff; this.fb = fb; this.head = head; this.sx = sx; this.sy = sy; this.sr = sr; this.up = up; } }
        static readonly Pose Guard1 = new Pose(3, .12f, 1.75f, 3.7f, -82), Guard2 = new Pose(8, .4f, .7f, 3.8f, -16, -1.35f, 1.15f, 2), Raise = new Pose(-6, 0, .7f, 7.5f, -78, -.9f, .9f, -8, -2.3f, 3.4f, -4), Plant = new Pose(12, .5f, -.7f, 2.95f, -90, -1.3f, 1.1f, 10, -2.5f, 3.25f, 4), Rest_ = new Pose(16, .75f, .9f, 2.75f, 25, -1.4f, 1.2f, 16, -2.6f, 3.1f, -15),
            BashBack = new Pose(-10, .55f, 2, 3.6f, -66, -.6f, 1.5f, -4, -1.25f, 3.35f, -7), BashGo = new Pose(20, .6f, 1.5f, 3.3f, -58, -2.2f, 1.6f, 4, -3.5f, 3.5f, 7), RimBack = new Pose(-6, .7f, 1.6f, 3.9f, -58, -1.2f, 1.2f, -14, -2.7f, 3.6f, -6), RimGo = new Pose(-2, 0, -.9f, 7.3f, -58, -1.2f, 1.2f, -20, -2.7f, 3.5f, -10),
            LungeBack = new Pose(12, 1.25f, 2.6f, 2.2f, 10, -.9f, 1.9f, 2, -1.9f, 3.45f, -4), LungeGo = new Pose(27, 1.3f, -1.4f, 2.2f, 11, -2.5f, 2.5f, -8, -2.6f, 3.5f, -10), Stuck = new Pose(24, 1.3f, -1.2f, 2.25f, 22, -2.3f, 2.2f, 12, -2.7f, 3.4f, -14), Skate_ = new Pose(24, 1.3f, -1.1f, 2.2f, 11, -2, 2.4f, -6), SweepLow = new Pose(16, 1.45f, .1f, 1.95f, 11, -1.9f, 1.9f, 6), RiseBack = new Pose(16, 1.1f, 1.5f, 2.3f, 20, -1.5f, 1.5f, 0), RiseGo = new Pose(-8, 0, -.5f, 7.1f, -112, -1.5f, 1.2f, -10),
            Crouch = new Pose(18, 1.45f, 1.2f, 2.6f, 20, -1.2f, 1.2f, 0), Hang_ = new Pose(10, 0, -.3f, 4.1f, 80, -.3f, 1, 10, -2, 3.8f, 0, 1), Buried = new Pose(16, .9f, -1.1f, 5.6f, 82, -1.3f, 1.4f, 14), Kneel = new Pose(17, 1.35f, -.6f, 2.95f, -90, -1, 1.8f, 14), Reel = new Pose(-13, .8f, 2.2f, 2.7f, 24, -.7f, 1.3f, -20, -1.2f, 3.4f, -20), Broken = new Pose(22, 1.5f, 1.2f, 2.1f, 14, -1.1f, 1.9f, 24), Walk_ = new Pose(6, .2f, 1.7f, 3.7f, -80, -1, .8f, 2, -2.3f, 3.35f, 1), Fallen = new Pose(24, 1.75f, -1.3f, 3.1f, -84, -1.15f, 2.1f, 30);
        static readonly Pose Still = new Pose(0, 0, 1.75f, 3.7f, -90), Ride = new Pose(16, 1.25f, -.5f, 2.6f, 6, -1.7f, 1.6f, 0, -1.9f, 4.4f, 0), Perch_ = new Pose(20, 1.5f, -.6f, 2.7f, 30, -.55f, .6f, 4, -2.2f, 4.2f, -10), ThrowBack = new Pose(-14, .35f, 2.5f, 6.9f, 4, -1.4f, 1.5f, 4, -2.7f, 4.2f, -6), ThrowGo = new Pose(24, .7f, -1.5f, 5.2f, 12, -2.2f, 1.9f, 8, -1.2f, 3.2f, 4), Pole = new Pose(20, .2f, -1.3f, 4.6f, 58, -.9f, 1.4f, 6, -2, 4, 0, .5f), Tuck = new Pose(34, .9f, -.5f, 3.6f, 0, -.4f, .8f, 26, -1.9f, 3.6f, 0, 1),
            Heel = new Pose(10, 1.2f, 1.4f, 4.6f, -20, -1.7f, 1.4f, 8), Present = new Pose(-2, 0, -1.3f, 5, -90, -.55f, .5f, 8, -1.9f, 3, 0), Flourish_ = new Pose(20, .6f, 2.3f, 3.2f, 158, -1.7f, 1.2f, 16, -1.2f, 3.5f, -20), Level = new Pose(4, .3f, -.3f, 4.1f, 2, -.5f, .5f, 0), LevelLow = new Pose(14, 1.6f, -.3f, .85f, 1, -1, 1, 4), Conduct0 = new Pose(-4, .1f, -.8f, 8, -80, -.25f, .3f, -6, -2.6f, 5.6f, -20), Conduct1 = new Pose(10, .5f, -1.7f, 4.4f, 0, -.25f, .9f, 8, -1.2f, 3.4f, 10), Hold = new Pose(0, 0, .02f, 8.7f, -90, -.2f, .35f, 6, 0, 0, 0, .7f), Run_ = new Pose(26, .7f, 1.5f, 2.7f, 158, -1.2f, 1, 4, -2.2f, 3.4f);
        Pose t = Still; readonly Pose p = new Pose(0, 0, 1.75f, 3.7f, -90); float quick = 12, strikeT, swing = 1, tSwing = 1, gait, gaitK; bool walking, spinning; void Take(Pose q, bool strike = false) { t = q; quick = strike ? 44 : 14; strikeT = strike ? .2f : 0; } void Ready_() => Take(armored ? Guard1 : Guard2);
        /// Drawn back (-1) or driven home (1), with the point exactly at aimY. The lower the mark, the deeper it crouches: the arm is only so long.
        Pose Aim(float drawn, float aimY) { bool back = drawn < 0; float low = Mathf.Clamp01((3.4f - aimY) / 2.6f), drop = .5f + .95f * low, hy = Max(aimY, 3.5f - drop), hx = back ? 2.4f : Mathf.Lerp(-1.6f, -.9f, low); return new Pose(back ? -5 + 12 * low : 19, drop, hx, hy, Mathf.Atan2(hy - aimY, 5.7f) * Mathf.Rad2Deg, back ? -.9f : -1.9f, back ? 1.6f : 1.8f, 0, back ? -1.9f : -2.5f, 3.2f - .3f * low, back ? 0 : -10); }

        // ================================================================= what else is in the room
        class Lance { public SpriteRenderer sr; public float x, y, ang, tx, ty, ta, snap = 9, age; } readonly List<Lance> lances = new List<Lance>(); class Pic { public Shot s; public Transform t; } readonly List<Pic> pics = new List<Pic>(); class Arc { public SpriteRenderer sr; public float t, a, sx, sy; } readonly List<Arc> arcs = new List<Arc>();
        class Guard { public float x, up, step, eye; public bool odd, dead; public Transform t; public SpriteRenderer body, spear, eyes; } readonly List<Guard> guards = new List<Guard>(); Guard me; bool backed;
        class Block { public float x, vx, rise = -1, due, life = 9; public bool dead; public SpriteRenderer sr, sigil; public DynSolid s; } readonly List<Block> blocks = new List<Block>();
        class Fire_ { public float x, t0, life; public bool lit; public SpriteRenderer sr; } readonly List<Fire_> fires = new List<Fire_>(); class Geyser { public float x, at; } readonly List<Geyser> geysers = new List<Geyser>();
        class Flung { public Vector2 a, b; public float t0, t1, ang, wob; public bool stuck; public Transform t; } Flung fl; SpriteRenderer disc; float discSpin; class Slice { public System.Func<Box> f; public float until; } readonly List<Slice> cuts = new List<Slice>();
        static readonly int[] HaloN = { 5, 7, 9 }; readonly SpriteRenderer[] halo = new SpriteRenderer[9]; readonly float[] haloK = new float[9]; int spent; float regrow, armor, armorMax, warmK, flare, sledK, sledTo; bool armored = true, guard, breakDue, warmDue, inSet, bare, hot, melted, shown; int N => HaloN[Mathf.Min(2, phase - 1)]; UnityEngine.Rendering.Universal.Light2D lamp_; int pa0, pa1, pb0, pb1;

        public FrostboundSentinel(Game g, Marker m) : base(g, m, new BossCfg { id = "sentinel", hp = 950, music = "boss_sentinel", w = 120, h = 262, stagger = 80, staggerWindow = 2.2f, staggerTime = 1.4f, glints = 320, introTime = 2.3f, staged = true, meet = 7, noPhysics = true, phases = new[] { .68f, .36f }, warn = new Color(.82f, .96f, 1) })
        {
            if (dead) return; armor = armorMax = Mathf.Round(180 * (echo ? 1.45f : 1)); noStagger = true; y = groundY - h; trigger = new Box(-9999, -9999, 1, 1); pa0 = Tile(L0) + 8; pa1 = pa0 + 6; pb1 = Tile(L1) - 8; pb0 = pb1 - 6;
            for (int i = 0; i < 7; i++) { var q = new Guard { x = L0 + (i + .5f) * arena.w / 7, odd = i % 2 == 1 }; q.t = Kit.Node("guard", g.actors, U.W(q.x, groundY + 6)); q.body = Art.Put(q.t, "shot/sentinel_guard", Art.Deco + 1); q.eyes = Art.Put(q.t, "boss/sentinel.eyes.glow", Art.Deco + 2, new Vector2(-.703f, 7.42f), 1, 0, false); q.spear = Art.Put(q.t, "boss/sentinel.spear", Art.Deco + 3, new Vector2(1.75f, 3.1f), 1, -90); q.spear.color = new Color(.55f, .78f, .92f); q.eyes.color = Color.white.A(0); guards.Add(q); }
            me = guards[4]; x = me.x - w / 2; Jumped(); if (rig == null) return; for (int i = 0; i < 9; i++) { halo[i] = Art.Put(g.actors, "shot/sentinel_lance", Art.Actor); halo[i].enabled = false; } for (int i = 0; i < 8; i++) { wool[i] = Art.Put(g.actors, "shot/sentinel_smoke", Art.Actor - 2); wool[i].enabled = false; } lamp_ = Art.Lamp(tr, new Color(1, .72f, .38f), .5f, 9, new Vector2(0, 4.6f)); Bind(); rig.root.gameObject.SetActive(false);
        }
        static void KillS(SpriteRenderer s) { if (s) Kit.Kill(s.gameObject); }
        public override void Gone()
        {
            foreach (var s in halo) KillS(s); foreach (var s in wool) KillS(s); foreach (var l in lances) KillS(l.sr); foreach (var a in arcs) KillS(a.sr); foreach (var q in guards) if (q.t) Kit.Kill(q.t.gameObject); foreach (var q in blocks) { KillS(q.sr); KillS(q.sigil); if (q.s != null) room.dyn.Remove(q.s); } foreach (var q in fires) KillS(q.sr); if (fl != null && fl.t) Kit.Kill(fl.t.gameObject); KillS(disc); fl = null; lances.Clear(); arcs.Clear(); guards.Clear(); blocks.Clear(); fires.Clear();
        }
        const float F = 1 / 60f; float L0 => arena.x; float L1 => arena.x + arena.w; float GY => groundY; float FY => groundY - h / 2; float Front(float W, float off = 0) => facing > 0 ? cx + off : cx - off - W; float InX(float X, float pad = 70) => Clamp(X, L0 + pad, L1 - pad); Vector2 At(float ux, float uy) => new Vector2(cx - facing * ux * 32, y + h - uy * 32); float Ceil(float X) => Max(room.CeilingAbove(X, GY - 260), arena.y);
        void Chips(float X, float Y, int n, float sp = 300, float a = -1.57f, float spread = TAU) { fx.Bits(X, Y, n, Rime, sp, a, spread, .26f, .7f); fx.Spark(X, Y, n / 2, armored ? Cold : Ember, sp * 1.3f, a, spread); } void Snow(float X, int n, float sp = 230) { bool wet = Pool(X); fx.Fluff(X, GY - 4, n, Rime, wet ? sp * 1.5f : sp, -1.57f, wet ? 1 : 2.4f, .3f, .6f); fx.Dust(X, GY - 4, n / 2, Rime, sp, -1.57f, 2.4f, .8f); }
        void Swipe(string art, float X, float Y, float a, float sx, float sy) => arcs.Add(new Arc { sr = Art.Put(g.actors, "shot/sentinel_" + art, Art.Actor + 15, U.W(X, Y), 1, -a * Mathf.Rad2Deg, false), a = a, sx = sx, sy = sy }); float Fwd => facing > 0 ? 0 : PI;
        bool Pool(float X) { int q = Tile(X); return melted && (q >= pa0 && q < pa1 || q >= pb0 && q < pb1); }

        // ================================================================= the count. One step is a sixteenth of the music: 16 to a bar, and the drums fall on 0 3 6 9 12 14
        const float Step16 = .0909091f; float UT => Step16 * Game.Pace / speedMul; float q0; float Now => (anim - q0) / UT; AudioSource band;
        float Beat() { if (!Game.Hold) { if (!band || !band.isPlaying || !band.clip || band.clip.name != cfg.music) { band = null; foreach (var s in g.GetComponentsInChildren<AudioSource>()) if (s.isPlaying && s.clip && s.clip.name == cfg.music) band = s; } if (band) return band.time / Step16; } return anim / (Step16 * Game.Pace); }
        /// How long a chalk mark must live to end on step u.
        float To(float u) => Max(.05f, (u - Now) * UT * speedMul);
        IEnumerator Till(float u, System.Action each = null) { while (Now < u - .01f) { each?.Invoke(); yield return null; } }
        /// Every string begins on a half bar, or on a quarter once the shell is off. It spends the steps until then coming to the right distance, light on its feet.
        IEnumerator Bar(float dist = 270)
        {
            solo = false; FacePlayer(); guard = armored; Ready_(); q0 = anim; float bar = armored ? 8 : 4, r = bar - Mathf.Repeat(Beat(), bar); if (r < 3) r += bar; float side = cx < bead.cx ? -1 : 1, X = InX(bead.cx + side * dist); if (Abs(X - bead.cx) < dist * .6f) X = InX(bead.cx - side * dist); if (Abs(X - cx) < 60) X = InX(cx + side * 70); float far = 62 * r; X = cx + Clamp(X - cx, -far, far); Take(armored ? Walk_ : Guard2); walking = true; float x1 = cx; yield return Go(X, FY, r, "inout", 26, 0, k => { gait += Abs(cx - x1) * .05f; x1 = cx; FacePlayer(); }); walking = false; Snow(cx, 3, 140); q0 = anim;
        }
        void Put(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        /// Travel so as to arrive exactly on step `until`. X, Y: where its middle goes. arc lifts the path, spin turns it over (degrees).
        IEnumerator Go(float X, float Y, float until, string ease = "inout", float arc = 0, float spin = 0, System.Action<float> each = null, bool wall = false)
        {
            if (!wall) X = InX(X, w / 2 + 4); float ax = cx, ay = cy, t0 = anim, T = Max(F, q0 + until * UT - anim), f0 = feet; if (spin != 0) feetRate = 30; while (true) { float k = Min(1, (anim - t0 + F) / T), e = ease == "out" ? 1 - (1 - k) * (1 - k) : ease == "in" ? k * k : ease == "lin" ? k : k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); Put(Lerp(ax, X, e), Lerp(ay, Y, e) - arc * 4 * k * (1 - k)); if (spin != 0) feet = f0 + spin * k; each?.Invoke(k); if (k >= 1) break; yield return null; } if (spin != 0) feet = Mathf.Repeat(f0 + spin, 360);
        }
        /// A blow: hurts wherever this box is for the next `steps`. A swing thrown on the beat can catch it.
        void Cut(System.Func<Box> f, float steps) => cuts.Add(new Slice { f = f, until = anim + steps * UT }); void Cut(float X, float Y, float W, float H, float steps) { var q = new Box(X, Y, W, H); Cut(() => q, steps); }
        IEnumerator Open(float steps, Pose q = null) { guard = false; solo = true; Take(q ?? Rest_); q0 = anim; yield return Till(steps); Ready_(); guard = armored; }

        // ================================================================= life
        float seen, peer; Guard warm;
        protected override void Idle(float dt)
        {   // nothing moves. But the helmet behind you has a light in it, and it goes out when you turn round
            if (bead.m.grounded && bead.cy > GY - 90) seen += dt; if (seen > 1.1f || seen > 0 && Abs(bead.cx - cx) < 90) trigger = new Box(L0, arena.y, arena.w, arena.h); peer -= dt; if (warm != null && (warm.x - bead.cx) * bead.m.facing > 0) { warm = null; peer = .5f; } if (warm == null && peer <= 0) { float best = 1e9f; foreach (var q in guards) { float d = (bead.cx - q.x) * bead.m.facing; if (d > 60 && d < best) { best = d; warm = q; } } } foreach (var q in guards) q.eye = Mathf.MoveTowards(q.eye, q == warm ? 1 : 0, dt * (q == warm ? 1.6f : 7));
        }
        protected override void OnStart() { g.cam.focusZoom = 1.12f; Wide(1.12f); foreach (var q in guards) q.eye = 0; warm = null; Chain("surf"); }
        static readonly float[] Down = { 0, 6, 12 }, Up_ = { 3, 9, 14 }; float drum; const float Bar16 = 16 * Step16 * .9f, S0 = 2.25f;
        protected override void IntroUpdate(float dt, float T)
        {
            bool On(float q) => T >= q && T - dt < q; float burst = Met ? .5f : S0 + 2 * Bar16;
            if (!Met)
            {   // a light looks out of one helmet after another, and stays in this one. Then the whole guard beats time, and it breaks out on the last beat
                for (int i = 0; i < 5; i++) { float at = .35f + i * .27f; if (On(at)) Sfx("tick", .8f, .7f + i * .06f); guards[i].eye = i == 4 ? Mathf.Clamp01((T - at) * 5) : Mathf.Clamp01((T - at) * 9) * Mathf.Clamp01((at + .34f - T) * 6); }
                float u = (T - S0) / (Step16 * .9f), last = u - dt / (Step16 * .9f); drum = Min(u, 31.9f); if (u > -4 && u < 32) foreach (float n in u < 16 ? Down : new[] { 16f, 19, 22, 25, 28, 30 }) if (u >= n && last < n) { Sfx("land", .7f + u * .02f, .5f); Shake(2 + u * .12f, .1f); foreach (var q in guards) if (!q.dead) fx.Dust(q.x + 40, GY - 4, 2, Rime, 120); if (n >= 16) { Chips(cx + Rand(-60, 60), y + Rand(40, 220), 6, 240); Sfx("iceCrack", .5f, .8f + u * .01f); } }
            }
            if (On(burst))
            {
                shown = true; rig?.root.gameObject.SetActive(true); g.HitStop(.12f); Sfx("crystalBreak", 1.2f); Chips(cx, cy, 46, 560); Chips(cx, cy - 80, 26, 380); Snow(cx, 16, 320); fx.Ring(cx, cy, 30, 340, .8f, Rime); g.hud.Flash(new Color(.9f, .97f, 1, .6f), .4f); KillGuard(me, true); FacePlayer(); Take(Raise, true); warmK = 1; Reveal(); g.cam.Punch(1); Shake(9, .7f);
            }
            if (On(burst + .6f)) { backed = true; Sfx("slam", .5f, .7f); }
            if (On(burst + .75f)) { FacePlayer(); Take(Present); Sfx("clink", .8f, .8f); } if (On(burst + 1.35f)) { Take(Flourish_, true); Sfx("whip", .6f, .8f); Swipe("arc", cx + facing * 120, cy - 20, Fwd, 1, 1.2f); }   // the salute, as fencers do it
        }
        void KillGuard(Guard q, bool quiet = false)
        {
            if (q.dead) return; q.dead = true; if (!q.t) return; if (!quiet) { foreach (var (n, ox_, oy_) in new[] { ("helm", -.16f, 6.4f), ("paul", 1.1f, 6.2f), ("spear", 1.7f, 3.4f) }) { var s = Art.Put(q.t, "boss/sentinel." + n, Art.Deco + 3, new Vector2(ox_, oy_), 1, n == "spear" ? -90 : 0); s.color = new Color(.55f, .78f, .92f); fx.Scrap(s, Rand(-1f, 1f)); Kit.Kill(s.gameObject); } Chips(q.x, GY - 150, 22, 420); Snow(q.x, 6); Sfx("iceCrack", .8f, Rand(.8f, 1.1f)); } Kit.Kill(q.t.gameObject);
        }
        protected override void OnInterrupt()
        {
            foreach (var l in lances) KillS(l.sr); lances.Clear(); cuts.Clear(); guard = walking = spinning = bare = solo = false; tap = 1; tSwing = 1; feet = 0; feetRate = 9; tele = 0; sledTo = 0; if (fl != null) { if (fl.t) Kit.Kill(fl.t.gameObject); fl = null; } KillS(disc); disc = null; x = Clamp(x, L0 + 4, L1 - w - 4); noStagger = armored; foreach (var q in blocks) if (q.rise < 0) q.dead = true; Ready_(); if (mode == "fight") harmful = hittable = true;
        }
        IEnumerator Land(float sec = .22f) { if (y + h < GY - 2) { q0 = anim; yield return Go(cx, FY, sec / UT, "in"); Shake(4); Snow(cx, 8); Squash(1.15f, .84f); } }
        protected override IEnumerator Staggered()
        {
            stunned = true; Take(Reel); Sfx("bossHit", 1.2f); Sfx("clink", 1, .6f); g.SlowMo(.3f, .35f); Shake(7); var c = At(-.5f, 4.7f); fx.Spark(c.x, c.y, 26, Ember, 460); fx.Dust(c.x, c.y, 8, Palette.Ink, 160); yield return Land(); yield return .25f; Take(Broken); yield return cfg.staggerTime - .25f; stunned = false; Ready_(); yield return .15f;
        }
        protected override bool Shielded(int dir) => armored && guard && dir != 0 && (bead.cx - cx) * facing > 0 && bead.cy > y + 62;
        int caught;
        public override void Hurt(float dmg, int dir, string src)
        {
            if (!hittable || mode != "fight") return; if (src == "snag") caught++; if (armored)
            { armor -= dmg; var c = At(Rand(-1.2f, 1), Rand(3.6f, 6.8f)); Chips(c.x, c.y, 7, 280); Sfx("glassHit", .7f); if (armor <= 0) breakDue = true; dmg *= .5f; }
            base.Hurt(dmg, dir, src);
        }
        protected override void OnPhase(int n) { if (n == 2 && armored) breakDue = true; if (n == 3) warmDue = true; }
        protected override void OnDeath() { OnInterrupt(); breakDue = warmDue = false; foreach (var q in blocks) q.dead = true; foreach (var q in fires) q.life = 0; if (armored) { armored = false; Shed(true); } foreach (var q in guards) KillGuard(q); g.cam.focus = new Vector2(cx, GY - 130); g.cam.focusZoom = .8f; Unmood(1.4f); }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The watch is over", "The hearth it was guarding is still warm. Sit down a minute."); }

        void Shed(bool shield) { foreach (var n in new[] { "shell", "paulice", "paulfice", "helmice", "spearice", "shield" }) { if (n == "shield" && !shield) continue; var s = rig?.Sprite(n); if (s) fx.Scrap(s, -facing * (n == "shield" ? -1 : 1)); } }
        IEnumerator Shatter()
        {   // the shell bursts. It has no more use for the shield, and throws it: round the room, through the guard and the galleries, and into the ice, which it cuts in two places
            inSet = true; noStagger = true; hittable = harmful = false; yield return Land(.16f); g.HitStop(.2f); Sfx("crystalBreak", 1.4f); g.hud.Flash(new Color(.9f, .97f, 1, .7f), .5f); Shake(12, .8f); g.SlowMo(.5f, .3f); g.cam.Punch(1); var c = At(0, 5); Chips(c.x, c.y, 50, 560); Chips(c.x, c.y, 24, 380); fx.Ring(c.x, c.y, 30, 320, .8f, Rime); Shed(false); armored = false; armor = 0; phase = Mathf.Max(phase, 2); spent = N; regrow = -9; if (bead.m.grounded && DistX() < 120) bead.Knock(DirTo() * 380, .15f);
            Take(Reel); disc = Art.Put(g.actors, "boss/sentinel.shield", Art.Actor + 13, U.W(cx, cy), .86f); disc.enabled = false; yield return .3f; Take(ThrowBack); disc.enabled = true; float py = GY - 176; var p0 = new Vector2(cx, y + 90); disc.transform.position = U.W(p0.x, p0.y); yield return .22f; Take(ThrowGo, true); Sfx("throw", 1.3f, .7f); Sfx("bossRoar", 1.1f, 1.1f);
            Warn(pa0 * 32, GY - 10, 192, 42, 1.4f); Warn(pb0 * 32, GY - 10, 192, 42, 1.85f); int f = facing; var way = new[] { p0, new Vector2(f > 0 ? L1 - 70 : L0 + 70, py), new Vector2(f > 0 ? L0 + 70 : L1 - 70, py - 30), new Vector2(pa0 * 32 + 96, GY), new Vector2(pb0 * 32 + 96, GY) }; var T = new[] { 0, .34f, 1.02f, 1.4f, 1.85f }; var L = Ledges(); bool sa = false; float px_ = p0.x;
            for (float s = 0; s < 1.9f; s += F)
            {
                int i = 1; while (i < 4 && s > T[i]) i++; float k = Mathf.Clamp01((s - T[i - 1]) / (T[i] - T[i - 1])); var d = Vector2.Lerp(way[i - 1], way[i], k); if (i == 4) d.y -= 4 * 120 * k * (1 - k); discSpin += 26; disc.transform.position = U.W(d.x, d.y); disc.transform.rotation = Quaternion.Euler(0, 0, discSpin); if (Rnd() < .6f) fx.Fluff(d.x, d.y, 1, Rime, 60); foreach (var q in guards) if (!q.dead && (q.x - px_) * (q.x - d.x) <= 0) { KillGuard(q); Shake(3, .1f); } for (int j = L.Count - 1; j >= 0; j--) { float m = (L[j].x + L[j].width / 2f) * 32; if ((m - px_) * (m - d.x) <= 0) { Carve(L[j].x, L[j].y, L[j].width, 1, ' '); fx.Bits(m, L[j].y * 32, 16, Palette.Wood, 360); Sfx("rockBreak", .7f); L.RemoveAt(j); } } px_ = d.x;
                if (!sa && s > T[3]) { sa = true; Melt(pa0); } if (s > .5f && t != Raise) { FacePlayer(); Take(Raise); warmK = 1; Mood("#ffc89a", .74f, 1.6f, .05f); } yield return null;
            }
            Melt(pb0); fx.Scrap(disc, Rand(-1f, 1f)); KillS(disc); disc = null; foreach (var q in guards) KillGuard(q); var o = At(-.5f, 4.7f); fx.Ring(o.x, o.y, 20, 300, .8f, Ember); fx.Spark(o.x, o.y, 40, Ember, 520); Shake(8, .5f); spent = 0; regrow = 0; hittable = harmful = true; noStagger = false; inSet = false; Ready_(); Chain("pirouette"); yield return .15f;
        }
        void Melt(int tx) { melted = true; Carve(tx, FloorTy, 6, 1, '~'); float X = tx * 32 + 96; Sfx("splash", 1, .8f); Sfx("iceCrack", 1, .7f); Shake(7, .3f); Chips(X, GY, 26, 460, -1.57f, 1.8f); fx.Fluff(X, GY, 24, Rime, 480, -1.57f, 1.4f, .5f, .9f); }
        List<RectInt> Ledges() { var l = new List<RectInt>(); int y0 = Tile(arena.y), x0 = Tile(L0), x1 = Tile(L1 - 1); for (int ty = y0; ty < FloorTy; ty++) for (int tx = x0; tx <= x1; tx++) if (room.At(tx, ty) == '=') { int n = 1; while (tx + n <= x1 && room.At(tx + n, ty) == '=') n++; l.Add(new RectInt(tx, ty, n, 1)); tx += n; } return l; }
        IEnumerator LastWarmth()
        {   // it puts the needle into its own fire. The pipe blows off, the fire stands up out of the helm, and it is the only light left
            inSet = true; noStagger = true; hittable = harmful = false; yield return Land(); FacePlayer(); Take(new Pose(10, .6f, 3, 4.6f, 4, -1.2f, 1.2f, 18)); tele = 1; Sfx("charge", 1, .7f); Mood("#8490e0", .28f, 1.1f); yield return .75f; if (pipe?.sr) fx.Scrap(pipe.sr, -facing * .4f); hot = true; Take(Raise, true); Sfx("explode", .7f); Sfx("bossRoar", 1.3f, .75f); Shake(10, .9f); g.SlowMo(.3f, .4f); g.cam.Punch(1); Wide(1.3f); warmK = 1; var c = At(-.5f, 9.5f); fx.Spark(c.x, c.y, 60, Ember, 700, -1.57f, 1.6f); fx.Ring(c.x, c.y, 20, 400, .9f, Ember); fx.Bits(c.x, c.y, 16, Ember, 420); yield return .75f; hittable = harmful = true; noStagger = false; inSet = false; Ready_();
        }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; if (mode == "dying") { t = dieT < .7f ? Reel : Fallen; if (y + h < GY) y = Min(GY - h, y + 700 * dt); } if ((strikeT -= dt) <= 0 && quick > 14) quick = 14; float k = U.Damp(quick, dt); void E(ref float v, float to) => v += (to - v) * k; E(ref p.lean, t.lean); E(ref p.drop, t.drop); E(ref p.hx, t.hx); E(ref p.hy, t.hy); p.ang += Mathf.DeltaAngle(p.ang, t.ang) * k; E(ref p.sx, t.sx); E(ref p.sy, t.sy); E(ref p.sr, t.sr); E(ref p.ff, t.ff); E(ref p.fb, t.fb); E(ref p.head, t.head); E(ref p.up, t.up); swing = Mathf.MoveTowards(swing, tSwing, dt * (spinning ? 15 : 9)); gaitK = Mathf.MoveTowards(gaitK, walking ? 1 : 0, dt * 8); flare = Mathf.Lerp(flare, armored ? .3f : hot ? 1 : .7f, U.Damp(3, dt)); warmK = Mathf.MoveTowards(warmK, 0, dt * .8f); sledK = Mathf.MoveTowards(sledK, sledTo, dt * 9);
            if (spent > 0 && lances.Count == 0) { regrow += dt; if (regrow > .9f) { spent--; regrow = .5f; } } for (int i = 0; i < 9; i++) { bool on = i >= spent && i < N && shown && mode is "fight" or "intro" && shown; haloK[i] = Mathf.MoveTowards(haloK[i], on && i >= spent && i < N ? 1 : 0, dt * (on ? 4 : 12)); }
            foreach (var l in lances) { if (hot && l.age == 0) l.sr.sharedMaterial = Art.Unlit; float s = U.Damp(l.snap, dt); l.age += dt; l.x += (l.tx - l.x) * s; l.y += (l.ty - l.y) * s; l.ang += Mathf.DeltaAngle(l.ang * Mathf.Rad2Deg, l.ta * Mathf.Rad2Deg) * Mathf.Deg2Rad * Min(1, dt * 12); }
            arcs.RemoveAll(a => { a.t += dt; float f = a.t / .2f; if (f >= 1) { KillS(a.sr); return true; } a.sr.transform.localScale = new Vector3(a.sx * (1 - f * .3f), a.sy * (.85f + f * .25f), 1); a.sr.color = Color.white.A(Mathf.Clamp01((1 - f) * 2.2f)); return false; }); pics.RemoveAll(q => q.s.dead); Ice(dt); Watch(dt);
        }
        /// The frozen guard: every other one lifts its needle and lets it down on the drum.
        void Watch(float dt)
        {
            if (mode == "fight") drum = Beat(); bool beat = mode == "fight" || mode == "intro" && drum > -3; foreach (var q in guards)
            {
                if (q.dead || !q.t) continue; q.step = Mathf.MoveTowards(q.step, backed ? 1 : 0, dt * 2.4f); var set = q.odd ? Up_ : Down; if (mode == "intro" && drum < 16) set = Down; float u = Mathf.Repeat(drum, 16), prev = set[2] - 16, next = set[0] + 16; foreach (float n in set) { if (n <= u) prev = n; else { next = n; break; } } float ph = (u - prev) / (next - prev), up = beat ? Mathf.SmoothStep(0, 1, (ph - .3f) / .4f) * Mathf.Clamp01((1 - ph) / .08f) : 0; if (mode == "fight") q.eye = Mathf.Exp(-(u - prev) * .55f) * .8f;
                float s = Lerp(1, .8f, q.step), sh = 1 - q.step * .3f; q.t.localScale = Vector3.one * s; q.t.localPosition = U.W(q.x, GY + 6 - q.step * 12); q.body.color = new Color(sh * .96f, sh, sh); q.spear.transform.localPosition = new Vector3(1.75f, 3.1f + up * .75f, 0); q.spear.color = new Color(.55f * sh, .78f * sh, .92f * sh); q.eyes.color = (mode == "fight" ? new Color(.45f, .85f, 1) : Color.white).A(Mathf.Clamp01(q.eye));
            }
        }
        // ---- blocks of ice, fire on the floor, steam out of the melt
        const float BW = 84, BH = 112; int Slots => Mathf.FloorToInt(arena.w / 216); float SlotX(int i) => L0 + 108 + i * 216;
        void Raise_(float X, float u) { X = InX(X, 60); var q = new Block { x = X, due = q0 + u * UT, sr = Art.Put(g.actors, "shot/sentinel_block", Art.Actor - 1, U.W(X, GY + 3)), sigil = Art.Put(g.actors, "shot/sentinel_sigil", Art.Actor + 12, U.W(X, GY - 4), 1, 0, false) }; q.sr.transform.localScale = new Vector3(1.08f, 0, 1); blocks.Add(q); Warn(X - BW / 2, GY - BH - 16, BW, BH + 16, To(u)); }
        void Ignite(float X0, float X1, float wait = .55f, float life = 1.5f)
        {   // stitches of fire: always the same places, always a gap between two of them. Where the floor has melted it boils instead
            if (X0 > X1) (X0, X1) = (X1, X0); for (int i = 0; i < Slots; i++) { float X = SlotX(i); if (X < X0 || X > X1 || Pool(X - 50) || Pool(X + 50) || fires.Exists(q => q.x == X)) continue; var sr = Art.Put(g.actors, "shot/sentinel_fire0", Art.Actor + 7, U.W(X, GY + 3), 1, 0, false); sr.transform.localScale = Vector3.zero; fires.Add(new Fire_ { x = X, t0 = anim + wait, life = life, sr = sr }); Warn(X - 54, GY - 30, 108, 30, wait * speedMul); }
            if (!melted) return; foreach (int tx in new[] { pa0, pb0 }) { float X = tx * 32 + 96; if (X > X0 && X < X1 && !geysers.Exists(q => q.x == X)) { geysers.Add(new Geyser { x = X, at = anim + wait + .3f }); Warn(X - 48, GY - 200, 96, 220, (wait + .3f) * speedMul); } }
        }
        void Ice(float dt)
        {
            for (int i = blocks.Count - 1; i >= 0; i--)
            {
                var q = blocks[i]; if (q.rise < 0 && !q.dead) { float u = Mathf.Clamp01(1 - (q.due - anim) / .6f); q.sigil.transform.localScale = new Vector3(.55f + .3f * u, (.55f + .3f * u) * 1.35f, 1); q.sigil.color = new Color(.22f, .6f, .9f).A(.5f + .5f * u); if (anim >= q.due) { q.rise = 0; Cut(q.x - BW / 2, GY - BH - 14, BW, BH + 14, 2.5f); Sfx("crystalBreak", .5f); Chips(q.x, GY - 10, 8, 340, -1.57f, 1.2f); } }
                if (q.rise >= 0)
                {
                    q.rise += dt; q.life -= dt; if (q.sigil) q.sigil.color = q.sigil.color.A(Mathf.Clamp01(1 - q.rise * 3)); if (q.s == null && q.rise > .22f && !q.dead) { q.s = new DynSolid { box = new Box(q.x - BW / 2, GY - BH, BW, BH) }; room.dyn.Add(q.s); var b = bead.m.b; if (q.s.box.Hits(b)) { bead.m.b.y = GY - BH - b.h; bead.m.vy = Min(bead.m.vy, 0); } }
                    if (q.vx != 0) { if (q.s != null && q.s.active) { room.dyn.Remove(q.s); q.s.active = false; } q.x += q.vx * dt; if (Rnd() < .6f) Snow(q.x - Sign(q.vx) * 30, 1, 180); foreach (var o in blocks) if (o != q && o.rise >= 0 && !o.dead && Abs(o.x - q.x) < BW) { o.dead = true; Shake(4, .15f); } if (q.x < L0 + 30 || q.x > L1 - 30) q.dead = true; }
                    float g_ = Mathf.Clamp01(q.rise / .09f) * (1 + .1f * Max(0, 1 - q.rise / .2f)); q.sr.transform.localScale = new Vector3(1.08f, 1.08f * g_, 1); q.sr.transform.localPosition = U.W(q.x + (q.life < .5f ? Sin(anim * 70) * 2 : 0), GY + 3); if (q.life <= 0) q.dead = true;
                }
                if (!q.dead) continue; if (q.rise >= 0) { Chips(q.x, GY - 60, 18, 380); Sfx("glassHit", .8f, .8f); } if (q.s != null) room.dyn.Remove(q.s); KillS(q.sr); KillS(q.sigil); blocks.RemoveAt(i);
            }
            for (int i = fires.Count - 1; i >= 0; i--) { var q = fires[i]; float a = anim - q.t0; if (a >= 0 && !q.lit) { q.lit = true; if (q.life > 0 && mode == "fight") Zone(q.x - 48, GY - 34, 96, 34, q.life); Sfx("freezeBreath", .3f, 1.5f); } float k = a < 0 ? .22f + .1f * Sin(anim * 30) : Mathf.Clamp01(a * 8 + .3f) * Mathf.Clamp01((q.life - a) * 5); if (a > q.life) { KillS(q.sr); fires.RemoveAt(i); continue; } q.sr.sprite = Art.Get("shot/sentinel_fire" + (int)(anim * 9 + i) % 2); q.sr.transform.localScale = new Vector3(.94f, k * (1 + .06f * Sin(anim * 17 + i)), 1); if (a > 0 && Rnd() < dt * 6) fx.Spark(q.x + Rand(-40, 40), GY - 30, 1, Ember, 130, -1.57f, .8f, .1f, .7f); }
            for (int i = geysers.Count - 1; i >= 0; i--) { var q = geysers[i]; if (Rnd() < .25f) fx.Fluff(q.x + Rand(-60, 60), GY, 1, Rime, 90, -1.57f, .8f, .2f, .5f); if (anim < q.at) continue; if (mode == "fight") Zone(q.x - 46, GY - 200, 92, 220, .3f); Sfx("splash", .8f, .7f); fx.Fluff(q.x, GY - 10, 30, Color.white, 900, -1.57f, .34f, .6f, .8f); fx.Dust(q.x, GY - 90, 10, Color.white, 160, -1.57f, 1.4f, 1.4f, .9f); Shake(3, .1f); geysers.RemoveAt(i); }
        }
        // ---- the chimney
        readonly SpriteRenderer[] wool = new SpriteRenderer[8]; readonly Vector4[] puff = new Vector4[8]; int nextPuff; float puffIn; Vector2 Flue() { if (pipe == null) return At(2.1f, 9.6f); var q = pipe.t.TransformPoint(new Vector3(1.4f, 1.65f)); return new Vector2(q.x * 32, -q.y * 32); }
        void Smoke(float dt)
        {
            bool lit = shown && !hot && (mode == "fight" || mode == "intro"); if (lit && (puffIn -= dt) <= 0) { puffIn = armored ? .55f : hot ? .16f : .24f; var c = Flue(); puff[nextPuff] = new Vector4(c.x, c.y, 1, Rand(0, 360)); nextPuff = (nextPuff + 1) % 8; }
            for (int i = 0; i < 8; i++) { var q = puff[i]; var s = wool[i]; if (!s) continue; s.enabled = q.z > 0; if (q.z <= 0) continue; q.z -= dt * (armored ? .8f : .72f); q.x += (-facing * 26 + Sin(age * 3 + i) * 14) * dt; q.y -= (44 + 50 * q.z) * dt; puff[i] = q; float g_ = 1 - q.z; s.transform.localPosition = U.W(q.x, q.y); s.transform.localRotation = Quaternion.Euler(0, 0, q.w + g_ * 70 * -facing); s.transform.localScale = Vector3.one * (.42f + .72f * g_); s.color = (armored ? new Color(.86f, .95f, 1) : new Color(.42f, .37f, .5f)).A(Mathf.Clamp01(q.z * 1.6f) * (armored ? .5f : .85f)); }
        }
        protected override void Think(float dt)
        {
            if (breakDue) { breakDue = false; Interrupt(Shatter()); } else if (warmDue && !inSet && !armored) { warmDue = false; Interrupt(LastWarmth()); Chain("round"); }
            cuts.RemoveAll(q => { if (anim >= q.until) return true; hits.Add(q.f()); return false; }); foreach (var q in blocks) if (q.vx != 0 && !q.dead) hits.Add(new Box(q.x - BW / 2, GY - BH + 8, BW, BH - 8)); FlyOn(); if (mode == "fight" && !solo && !inSet && !stunned && (tap -= dt) <= 0) Heckle(); var c = Flue(); if (!armored && Rnd() < dt * (hot ? 20 : 7)) { var q = Rnd() < .5f ? c : At(-.5f, 4.6f); fx.Spark(q.x, q.y, 1, Ember, 110, -1.57f, 1.4f, .11f, .8f); }
        }
        float tap = 1; bool solo;
        /// It is not alone. While the guard stands, one of them throws in time with it; afterwards the pipe spits a coal. Both come down where Bead is going.
        void Heckle()
        {
            tap = (armored ? 12 : hot ? 7 : 9) * UT; float T = 9 * UT, X = InX(bead.cx + Clamp(bead.m.vx * .3f, -90, 90), 30); Vector2 a; if (armored) { Guard q = null; foreach (var o in guards) if (!o.dead && Abs(o.x - X) > 120 && (q == null || Abs(o.x - X) < Abs(q.x - X))) q = o; if (q == null) return; q.eye = 1; a = new Vector2(q.x + 45, GY - 215); } else a = Flue(); if (a.y > GY - 60) return;
            float gr = armored ? 1700 : 1300, vy = (GY - 6 - a.y - .5f * gr * T * T) / T; Warn(X - 30, GY - 34, 60, 34, 9 * UT * speedMul); Fire(a.x, a.y, (X - a.x) / T, vy, new Opt { art = armored ? "shot/sentinel_lance" : "flame", r = armored ? 10 : 13, noScale = true, gravity = gr, life = T, ignoreWalls = true, parry = true, parryDmg = 14, color = armored ? "#d8f6ff" : "#ff9a34", onDie = s => { if (armored) Chips(s.cx, s.cy, 6, 240); else fx.Spark(s.cx, s.cy, 10, Ember, 320, -1.57f, 2); } }); Sfx(armored ? "throw" : "blip", .4f, armored ? 1.3f : .6f);
        }
        // ---- the needle out of its hand
        void FlyOn()
        {
            if (fl == null) return; void Place(Vector2 c) { fl.t.position = U.W(c.x, c.y); fl.t.rotation = Quaternion.Euler(0, 0, 180 - fl.ang * Mathf.Rad2Deg + Sin(anim * 60) * 5 * fl.wob); }
            if (fl.stuck) { fl.wob *= .93f; Place(fl.b); return; } float k = Mathf.Clamp01((anim - fl.t0) / Max(.01f, fl.t1 - fl.t0)); var p_ = Vector2.Lerp(fl.a, fl.b, k); float ca = Cos(fl.ang), sa = Sin(fl.ang); foreach (float d in new[] { 150f, 90, 30 }) hits.Add(new Box(p_.x + ca * d - 17, p_.y + sa * d - 17, 34, 34)); if (Rnd() < .7f) fx.Spark(p_.x + ca * 150, p_.y + sa * 150, 1, hot ? Ember : Steel_, 120); if (k >= 1) { fl.stuck = true; fl.wob = 1; Sfx("thrust", 1, .8f); Shake(6, .2f); Chips(p_.x + ca * 170, p_.y + sa * 170, 16, 380); } Place(p_);
        }
        const float Tip = 185; Vector2 HandAt => new Vector2(cx + facing * 34, y + 62);
        void Needle(Vector2 a, Vector2 b, float an, float sec) { fl = new Flung { a = a, b = b, ang = an, t0 = anim, t1 = anim + sec, stuck = sec <= 0, wob = 1, t = Kit.Node("needle", g.actors) }; int o = sec <= 0 ? Art.Actor - 4 : Art.Actor + 3; Art.Put(fl.t, "boss/sentinel.spear", o); if (armored) Art.Put(fl.t, "boss/sentinel.spearice", o + 1); if (hot) Art.Put(fl.t, "boss/sentinel.spearhot.glow", o + 1, default, 1, 0, false); fl.t.localScale = new Vector3(1, Cos(an) > .01f ? -1 : 1, 1); bare = true; FlyOn(); }
        /// Throws it from the hand so that it sticks in `at`, tip a little way in.
        void Hurl(Vector2 at, float sp = 1500) { var a = HandAt; float an = Atan2(at.y - a.y, at.x - a.x); var e = at - new Vector2(Cos(an), Sin(an)) * (Tip - 36); Needle(a, e, an, Max(.12f, (e - a).magnitude / (sp * speedMul))); Sfx("throw", 1.2f, .9f); }
        void Grab() { if (fl != null) { if (fl.t) Kit.Kill(fl.t.gameObject); fl = null; } bare = false; }

        // ================================================================= the strings. Numbers are steps: 16 to a bar
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P1 = armored, P2 = !armored, P3 = phase > 2; yield return new Attack("march", March, d < 420 ? 2.2f : 1, () => P1); yield return new Attack("thrust", Thrusts, P3 ? .8f : 1.8f); yield return new Attack("surf", Surf, 2.4f, () => P1); yield return new Attack("cast", Cast, 2.4f); yield return new Attack("vault", Vault, 2.2f); yield return new Attack("muster", Muster, 1.7f, () => P1); yield return new Attack("blocks", Blocks, P3 ? 1 : 1.7f); yield return new Attack("figure", Figure, figT < anim - 22 ? 3.4f : 0);
            yield return new Attack("skate", Skate, 2.2f, () => P2); yield return new Attack("pirouette", Pirouette, 2.4f, () => P2); yield return new Attack("plunge", Plunge, 2, () => P2); yield return new Attack("cage", Cage, 1.8f, () => P3); yield return new Attack("lamp", Lamp_, 2, () => P3); yield return new Attack("round", Round, 2.4f, () => P3);
        }
        float figT = -9;
        IEnumerator March()
        {   // two shoves behind the shield, a held breath, and the long point
            yield return Bar(290); for (int i = 0; i < 2; i++)
            {
                float u = i == 0 ? 6 : 14, r = 215; if (i > 0) yield return Till(9); FacePlayer(); int f = facing; Take(BashBack); tele = To(u); Warn(Front(r + 115, 30), GY - 186, r + 115, 186, To(u)); yield return Till(u); Take(BashGo, true); Sfx("whip", .6f, .7f); Cut(() => new Box(Front(115, 30), GY - 186, 115, 182), 2.6f); yield return Go(cx + f * r, FY, u + 2.2f, "out", 0, 0, k => { if (Rnd() < .5f) Snow(cx, 1, 160); }); Sfx("slam", .8f); Shake(5, .2f); var c = At(-4.4f, 3.7f); Chips(c.x, c.y, 12, 320); Crush(cx - 200, cx + 200);
            }
            yield return Till(17); yield return Skewer(24, 300); yield return Open(13, Stuck);
        }
        IEnumerator Skewer(float u, float dist)
        {
            FacePlayer(); int f = facing; Take(LungeBack); tele = To(u); Sfx("charge", .8f); float a = InX(cx - f * 90), end = InX(a + f * (dist + 90), w / 2 + 6), b = end + f * 262; Warn(Min(a, b), GY - 70, Abs(b - a), 70, To(u)); yield return Go(a, FY, u - 1.5f, "inout", 10); yield return Till(u); Take(LungeGo, true); Sfx("thrust", 1.2f, .85f); Swipe("thrust", cx + f * 60, GY - 40, Fwd, 1.5f, 1.1f); Cut(() => new Box(Front(250, 25), GY - 70, 250, 70), 2.8f); yield return Go(end, FY, u + 2.4f, "out", 0, 0, k => { quick = 44; if (Rnd() < .7f) Snow(cx - f * 40, 1, 150); }); Shake(5); Sfx("clink", .9f, .7f); Take(Stuck); Chips(cx + f * 230, GY - 8, 12, 260, -1.57f, 1.8f); Crush(cx - 60, cx + f * 240); if (!armored) Ignite(a, b);
        }
        void Crush(float a, float b) { if (a > b) (a, b) = (b, a); foreach (var q in blocks) if (q.rise >= 0 && q.x > a - 40 && q.x < b + 40) q.dead = true; }
        IEnumerator Thrusts()
        {   // two at your height, stepping in; round the ankles if both its hands are free; then the long low one, and the point sticks
            yield return Bar(300); var at = armored ? new[] { 6f, 12 } : new[] { 5f, 9 }; foreach (float u in at)
            {
                FacePlayer(); float py = Clamp(bead.cy, GY - 230, GY - 18), ay = (GY - py) / 32; int f = facing; float st = Clamp(DistX() - 130, 30, 170); Take(Aim(-1, ay)); tele = To(u); WarnLine(cx + f * 40, py, cx + f * (300 + st), py, 34, To(u)); yield return Till(u); Take(Aim(1, ay), true); Sfx("thrust", 1, u == at[0] ? 1 : 1.1f); Cut(() => new Box(Front(262, 40), py - 17, 262, 34), 2); Swipe("thrust", cx + f * (90 + st), py, Fwd, 1.12f, .9f); yield return Go(cx + f * st, FY, u + 1.4f, "out"); fx.Spark(cx + f * 290, py, 6, Steel_, 400, Fwd, .8f);
            }
            if (!armored) { yield return Till(11.5f); FacePlayer(); float x0 = cx, x1 = InX(cx + facing * 150, 70); Take(LevelLow); tele = To(17); Warn(Min(x0, x1) - 230, GY - 52, Abs(x1 - x0) + 460, 52, To(17)); yield return Till(17); yield return Twirl(x1, 20, GY - 52, 52); }
            float z = armored ? 17 : 22; yield return Till(z); yield return Skewer(z + 7, armored ? 240 : 330); yield return Open(12, Stuck);
        }
        /// Turns on its heel as it goes, the needle held out level: everything within reach at that height is cut.
        IEnumerator Twirl(float X, float until, float top, float H)
        {
            spinning = true; Take(H < 60 ? LevelLow : Level); quick = 30; Sfx("slash", 1, 1.1f); Cut(() => new Box(cx - 225, top, 450, H), until - Now); float n = Now, y_ = top + H / 2; Swipe("thrust", cx, y_, 0, 1.3f, .8f); Swipe("thrust", cx, y_, PI, 1.3f, .8f); int f = facing; yield return Go(X, FY, until, "out", 10, 0, k => { facing = (int)((Now - n) / 1.1f) % 2 == 0 ? f : -f; if (Rnd() < .5f) Snow(cx + Rand(-150, 150), 1, 200); if (!armored && Rnd() < .5f) fx.Spark(cx + Rand(-220, 220), y_, 1, Ember, 160); }); facing = f; Swipe("thrust", cx, y_, 0, 1.2f, .7f); Swipe("thrust", cx, y_, PI, 1.2f, .7f); Crush(cx - 160, cx + 160); spinning = false;
        }
        IEnumerator Surf()
        {   // slaps the shield down, rides it the length of the hall, up the wall, and comes off the top of it at you
            yield return Bar(330); int f = bead.cx < cx ? -1 : 1; float wall = f > 0 ? L1 : L0; if (Abs(wall - cx) < 520) { f = -f; wall = f > 0 ? L1 : L0; } facing = f; guard = false; Take(Tuck); yield return Go(cx - f * 30, FY - 6, 4, "inout", 60); facing = f; sledTo = 1; Take(Ride); Sfx("slam", .7f, .8f); Shake(4, .15f); Snow(cx, 8); float a = cx - f * 90; Warn(Min(a, wall), GY - 58, Abs(wall - a), 58, To(11)); tele = To(11); yield return Till(11, () => { x += Sin(anim * 40) * .8f; }); Sfx("dash", 1, .8f);
            float X = wall - f * (h / 2 + 24), dist = Abs(X - cx), u = 11 + dist / 124; quick = 30; Cut(() => new Box(f > 0 ? cx - 105 : cx - 225, GY - 56, 330, 56), dist / 124 + .6f); yield return Go(X, FY, u, "lin", 0, 0, k => { Snow(cx - f * 90, 2, 260); if (Rnd() < .3f) fx.Spark(cx + f * 170, GY - 20, 1, Cold, 200, f > 0 ? PI : 0, 1); Crush(cx, cx + f * 120); });
            feetRate = 18; feet = f > 0 ? 90 : 270; facing = f; Sfx("whip", .5f, .6f); yield return Go(wall - f * h / 2, GY - 350, u + 5, "out", 0, 0, k => fx.Fluff(wall - f * 6, cy + 60, 1, Rime, 120), true); sledTo = 0; yield return Off(u + 5, f); yield return Open(13, Buried);
        }
        /// Off the wall or a perch with a somersault, a breath at the top, and down on the point.
        IEnumerator Off(float u, int f)
        {
            Take(Tuck); Sfx("leap", .9f); float X = InX(bead.cx, 90), top = Clamp(GY - 400, Ceil(X) + h / 2 + 6, FY - 120); feet = Mathf.DeltaAngle(0, feet); yield return Go(X, top, u + 6, "inout", 30, f * 360 - feet); feet = 0; yield return Dive(u + 11, u + 14);
        }
        /// Hangs, chooses, and comes down needle first.
        IEnumerator Dive(float go, float down)
        {
            Take(Hang_); quick = 24; float tx = InX(bead.cx, 70), y0 = cy; var ln = WarnLine(cx, y + h, tx, GY, 92, To(go) + .02f); tele = To(go); float u0 = Now; yield return Till(go, () => { if (Now < go - (armored ? 4.2f : 3)) tx = InX(bead.cx, 70); FaceX(tx); Put(cx, y0 - Sin((Now - u0) * .5f) * 10); ln.a = new Vector2(cx, y + h - 30); ln.b = new Vector2(tx, GY); });
            Sfx("thrust", 1.2f); Cut(() => new Box(cx - 46, y + h - 110, 92, 110), down - go); yield return Go(tx, FY, down, "in"); Take(Buried, true); Sfx("slam", 1.2f); Shake(9, .4f); g.HitStop(.04f); g.cam.Kick(0, 6); Squash(1.12f, .86f); Cut(cx - 76, GY - 62, 152, 62, 1.8f); Chips(cx + facing * 40, GY - 8, 20, 380, -1.57f, 1.8f); Snow(cx - 40, 8, 300); Snow(cx + 40, 8, 300); Crush(cx - 90, cx + 90); if (!armored) Ignite(cx - 230, cx + 230, .6f);
        }
        void FaceX(float X) { if (Abs(X - cx) > 14) facing = X < cx ? -1 : 1; }
        IEnumerator Cast()
        {   // throws the needle and goes after it. Into the wall: it stands on it, then drops on you. Into the floor: it lands by it and sweeps
            yield return Bar(340); FacePlayer(); int f = facing; float wall = f > 0 ? L1 : L0; bool high = DistX() < 380 || Rnd() < .5f; if (high && Abs(wall - cx) < 420) { f = -f; facing = f; wall = f > 0 ? L1 : L0; } Take(ThrowBack); tele = To(7); guard = false; Vector2 at = default; var ln = WarnLine(cx, cy, cx, cy + 1, 34, To(7)); yield return Till(7, () => {
                var h0 = HandAt; if (Now < 2.5f || at == default) { if (high) at = new Vector2(wall, GY - 262); else { float an = Atan2(Clamp(bead.cy, GY - 200, GY - 14) - h0.y, bead.cx - h0.x); if (Sin(an) < .12f) an = f > 0 ? .12f : PI - .12f; float ex = h0.x + Cos(an) * (GY - h0.y) / Sin(an), e0 = Clamp(ex, L0, L1); at = new Vector2(e0, ex == e0 ? GY : h0.y + Mathf.Tan(an) * (e0 - h0.x)); } } ln.a = h0; ln.b = at; });
            Take(ThrowGo, true); Hurl(at); var e = fl.b; bool up = e.y < GY - 120; yield return Till(9); Sfx("leap", 1); Snow(cx, 10, 280); Take(Tuck);
            if (up)
            {
                float Y = e.y - 8 - h / 2, u = 9 + Max(6, Abs(e.x - cx) / 105); yield return Go(e.x, Y, u, "inout", 70, f * -360, null, true); facing = -f; Take(Perch_, true); if (fl != null) fl.wob = .8f; Sfx("land", .8f); Chips(e.x, e.y, 5, 200);
                if (phase < 3 && Rnd() < .55f) { yield return Till(u + 1.5f); yield return Column(); u = Now + 1; } yield return Till(u + 2, FacePlayer); Grab(); yield return Off(u + 2, facing < 0 ? 1 : -1); yield return Open(12, Buried);
            }
            else
            {
                float X = InX(e.x - f * 10, 70), u = 9 + Max(6.5f, Abs(X - cx) / 90); yield return Vaulted(X, u, 190, 150); Grab(); float x0 = cx, x1 = InX(cx + DirTo() * 190, 70); FaceX(x1); Take(LevelLow); tele = To(u + 6); Warn(Min(x0, x1) - 230, GY - 58, Abs(x1 - x0) + 460, 58, To(u + 6)); yield return Till(u + 6); yield return Twirl(x1, u + 9, GY - 58, 58); if (!armored) { x0 = cx; x1 = InX(cx + DirTo() * 190, 70); FaceX(x1); Take(Level); tele = To(u + 15.5f); Warn(Min(x0, x1) - 230, GY - 215, Abs(x1 - x0) + 460, 135, To(u + 15.5f)); yield return Till(u + 15.5f); yield return Twirl(x1, u + 18.5f, GY - 215, 135); } yield return Open(11);
            }
        }
        /// Over in an arc and down on the heels at X, on step u. With `aim` it steers after Bead for the first part of the way.
        IEnumerator Vaulted(float X, float u, float height, float W, float aim = 0, float lead = 0)
        {
            var m = Warn(InX(X, 70) - W / 2, GY - 66, W, 66, To(u)); float ax = cx, ay = cy, t0 = anim, T = Max(F, (u - Now) * UT); X = InX(X, 70); bool over = false; while (true)
            {
                float k = Min(1, (anim - t0 + F) / T); if (k < aim) { X = InX(bead.cx + lead, 70); m.box.x = X - W / 2; } FaceX(X); if (k > .3f && !over) { over = true; Take(Tuck); } if (k > .72f) { Take(Heel); quick = 26; } float e = k < .12f ? 0 : (k - .12f) / .88f; Put(Lerp(ax, X, e), Lerp(ay, FY, e) - height * 4 * e * (1 - e)); feet = e > .1f && e < .8f ? -facing * 360 * Mathf.SmoothStep(0, 1, (e - .1f) / .7f) : 0; feetRate = 30; if (k >= 1) break; yield return null;
            }
            feet = 0; Take(Heel, true); Sfx("slam", .7f, 1.1f); Shake(5, .2f); Squash(1.16f, .84f); Cut(cx - W / 2, GY - 66, W, 66, 1.7f); Chips(cx, GY - 6, 10, 340, -1.57f, 2); Snow(cx, 9, 280); Crush(cx - W / 2, cx + W / 2);
        }
        IEnumerator Vault()
        {   // over the needle, heels first: hit, hit, wait, and from higher, hit
            yield return Bar(330); guard = false; var at = armored ? new[] { 8f, 16, 28 } : hot ? new[] { 7f, 13, 19, 30 } : new[] { 7f, 14, 26 }; for (int i = 0; i < at.Length; i++)
            {
                bool big = i == at.Length - 1; if (big) { Take(Crouch); tele = .3f; yield return Till(at[i] - 10); FacePlayer(); } Take(Pole, true); Sfx("leap", .7f, 1 + i * .06f); Snow(cx, 5); yield return Vaulted(bead.cx, at[i], big ? 235 : 150, big ? 190 : 140, armored ? .36f : .48f, i == 1 ? DirTo() * 40 : 0); if (big && !armored) Ignite(cx - 330, cx + 330, .55f);
            }
            yield return Open(13);
        }
        IEnumerator Muster()
        {   // stands on the end of its own needle and conducts. The guard's lances fall in front of them, then between them
            yield return Bar(300); solo = true; guard = false; Take(Plant, true); float X = InX(cx, 120); int f = facing; var nd = new Vector2(X, GY - Tip + 40); Needle(nd, nd, PI / 2, 0); Sfx("thrust", 1, .8f); Shake(4, .15f); Take(Tuck); yield return Go(X, nd.y - 92 - h / 2, 5, "out", 30, f * -360); feet = 0;
            float sp = arena.w / 7, Y = GY - 420; for (int v = 0; v < 3; v++)
            {
                float u = 13 + v * 8; Take(Conduct0); FacePlayer(); int n = v % 2 == 0 ? 7 : 8; var L = Detach(n * 2); for (int i = 0; i < n; i++) { float gx = Clamp(L0 + (i + (v % 2 == 0 ? .5f : 0)) * sp, L0 + 40, L1 - 40); Warn(gx - 56, GY - 210, 112, 210, To(u)); for (int j = 0; j < 2; j++) { var l = L[i * 2 + j]; l.tx = gx + (j - .5f) * 56; l.ty = Y + Abs(i - 3) * 5; l.ta = PI / 2; l.snap = 8; } }
                Sfx("bell", .3f, v == 1 ? 1.35f : 1.1f); yield return Till(u); Take(Conduct1, true); if (fl != null) fl.wob = .5f; Sfx("throw", .9f); foreach (var l in L) Launch(l, 1250, (GY - 26 - l.y) / 1250, false, true, 24); yield return Till(u + 3.4f); Shake(4, .15f); Sfx("glassHit", .7f);
            }
            yield return Till(34); Grab(); yield return Vaulted(bead.cx, 44, 120, 180, .4f); yield return Open(13);
        }
        IEnumerator Blocks()
        {   // stamps up a row of ice, hops along the top of it, and kicks the last one back through the others. You can stand on them too
            yield return Bar(330); FacePlayer(); int f = facing; Take(Raise); tele = To(5); yield return Till(5); Take(Plant, true); Sfx("slam", 1); Shake(5); Snow(cx + f * 22, 10); fx.Ring(cx + f * 22, GY - 6, 10, 150, .4f, Rime); foreach (var q in blocks) q.dead = true; int n = armored ? 3 : 4; float gap = 200, X0 = Clamp(cx + f * 170, L0 + 200 + (f < 0 ? gap * (n - 1) : 0), L1 - 200 - (f > 0 ? gap * (n - 1) : 0)); var xs = new List<float>(); for (int i = 0; i < n; i++) { float X = X0 + f * i * gap; xs.Add(X); Raise_(X, 13 + i); }
            yield return Till(12); float u = 13; for (int i = 0; i < n; i++) { if (n == 4 && i == 1) continue; u += 5.5f; facing = f; Take(Tuck); Sfx("jump", .7f); yield return Go(xs[i], FY - BH, u, "inout", 90, i > 0 ? f * -360 : 0); Take(Perch_, true); Shake(2, .1f); Chips(cx, GY - BH, 5, 200); }
            u += 5; Take(Tuck); yield return Go(xs[n - 1] + f * 130, FY, u, "inout", 60); FaceX(xs[n - 1]); int k = facing; Block last = null; foreach (var q in blocks) if (q.rise >= 0 && !q.dead && (q.x - cx) * k > 0 && (last == null || Abs(q.x - cx) < Abs(last.x - cx))) last = q; if (last == null) { yield return Open(8); yield break; }
            Take(RiseBack); tele = To(u + 7); float end = k > 0 ? L1 : L0; Warn(Min(last.x, end), GY - BH, Abs(end - last.x), BH, To(u + 7)); yield return Till(u + 7); Take(Heel, true); Sfx("slam", 1.1f); Shake(6, .25f); g.HitStop(.05f); if (!last.dead) { last.vx = k * 800 * speedMul; last.life = 9; } yield return Open(14);
        }
        IEnumerator Skate()
        {   // down on one knee and through you on the ice; the needle comes up behind
            yield return Bar(380); FacePlayer(); int f = facing; float end = InX(bead.cx + f * 300, 70), a = InX(cx - f * 100), b = end + f * 200; Take(LungeBack); tele = To(6); Sfx("charge", .8f); Warn(Min(a, b), GY - 64, Abs(b - a), 64, To(6)); yield return Go(a, FY, 5, "inout", 10); yield return Till(6); float T = Max(3, Abs(end - a) / 125); Take(Skate_, true); Sfx("thrust", 1.1f); Sfx("dash", .7f); Cut(() => new Box(Front(210, 20), GY - 64, 210, 64), T + .3f); yield return Go(end, FY, 7 + T, "lin", 0, 0, k => { quick = 44; Snow(cx - f * 30, 2, 200); Crush(cx, cx + f * 60); }); Ignite(a, end, .6f);
            float u = Mathf.Ceil(Now); FacePlayer(); Take(RiseBack); tele = To(u + 6); f = facing; float x1 = InX(cx + f * Clamp(DistX() - 130, 0, 260), 70), X = f > 0 ? x1 + 10 : x1 - 210; Warn(X, GY - 330, 200, 330, To(u + 6)); yield return Till(u + 6); Take(RiseGo, true); Sfx("slash", 1.2f); Cut(X, GY - 330, 200, 326, 2); yield return Go(x1, FY, u + 7.2f, "out"); Swipe("arc", cx + f * 205, GY - 170, Fwd - f * .2f, 1.35f, 1.9f); Shake(4); fx.Spark(cx + f * 120, GY - 240, 14, Ember, 420, -1.57f, 1.4f); if (Rnd() < .5f) { yield return Till(u + 9); FacePlayer(); Take(Pole, true); yield return Vaulted(bead.cx, u + 17, 200, 160, .4f); } yield return Open(12);
        }
        IEnumerator Pirouette()
        {   // round and round and forward: low, high, low, and away over your head
            yield return Bar(330); int first = Rnd() < .5f ? 0 : 1; for (int i = 0; i < 3; i++)
            {
                float u = 6 + i * 7.5f; bool low = (i + first) % 2 == 0; FacePlayer(); int f = facing; float x0 = InX(cx - f * 80), x1 = InX(x0 + f * 330), top = low ? GY - 58 : GY - 215, H = low ? 58 : 135; Take(low ? LevelLow : Level); tele = To(u); Warn(Min(x0, x1) - 230, top, Abs(x1 - x0) + 460, H, To(u)); yield return Go(x0, FY, u - 1, "inout", 14); yield return Till(u); yield return Twirl(x1, u + 3.2f, top, H); if (low) Ignite(Min(x0, x1) - 60, Max(x0, x1) + 60, .7f, 1.1f);
            }
            yield return Till(24.5f); FacePlayer(); Take(Pole, true); yield return Vaulted(bead.cx, 33, 260, 180, .45f, DirTo() * 30); yield return Open(12);
        }
        IEnumerator Plunge()
        {   // up out of sight on the pipe's own puff, and down on the point; when it is hot, twice
            yield return Bar(260); FacePlayer(); Take(Crouch); tele = To(4); yield return Till(4); for (int i = 0; i < (hot ? 2 : 1); i++) { float u = i == 0 ? 4 : Now + 1; Take(Tuck); Sfx("leap", 1); Snow(cx, 12, 300); float X = InX(bead.cx + (Rnd() < .5f ? -1 : 1) * Rand(160, 300), 120); yield return Go(X, Clamp(GY - 420, Ceil(X) + h / 2 + 6, FY - 120), u + 6, "out", 0, (X < cx ? 1 : -1) * 360); feet = 0; yield return Dive(u + 12, u + 15); if (hot && i == 0) yield return Till(u + 17); } yield return Open(13, Buried);
        }

        // ---- the signature. It plays you the figure once, note by note, hung over its head like music; then it dances it
        static readonly float[][] F1 = { new[] { 0f, 0, 6, 0, 12, 0 }, new[] { 0f, 0, 6, 1, 12, 0 }, new[] { 0f, 0, 4, 0, 12, 1 } }, F2 = { new[] { 0f, 0, 4, 0, 12, 1, 18, 0 }, new[] { 0f, 0, 6, 1, 12, 0, 16, 0 } }, F3 = { new[] { 0f, 0, 4, 0, 12, 0, 16, 0, 24, 1, 30, 0 }, new[] { 0f, 1, 6, 0, 10, 0, 18, 1, 24, 0, 28, 0 } };
        IEnumerator Figure()
        {
            figT = anim; yield return Bar(300); solo = true; guard = false; noStagger = true; var set = armored ? F1 : hot ? F3 : F2; var q = set[Random.Range(0, set.Length)]; int n = q.Length / 2; float len = armored ? 16 : hot ? 32 : 24, mid = L1 - L0 < 1000 ? arena.x + arena.w / 2 : Clamp(bead.cx, L0 + 500, L1 - 500); Take(Tuck); yield return Go(InX(mid, 90), FY, 6, "inout", 120, facing * -360); feet = 0; FacePlayer(); Take(Present); yield return Till(8); caught = 0; var L = Detach(n); for (int i = 0; i < n; i++) { L[i].tx = cx; L[i].ty = GY - 330; }
            for (int i = 0; i < n; i++)
            {   // the call
                float at = 8 + q[i * 2]; bool hi_ = q[i * 2 + 1] > 0; yield return Till(at - 2); Take(hi_ ? Raise : LungeBack); yield return Till(at); Take(hi_ ? RiseGo : LevelLow, true); L[i].tx = mid + (q[i * 2] / len - .42f) * 560; L[i].ty = GY - (hi_ ? 420 : 345); L[i].ta = hi_ ? -PI / 2 : PI / 2; L[i].snap = 16; Sfx("clink", 1, hi_ ? 1.3f : .75f); Sfx("land", .7f, hi_ ? .8f : .5f); fx.Ring(L[i].tx, L[i].ty, 8, 60, .4f, armored ? Cold : Ember); Shake(3, .1f); if (!hi_) Snow(cx, 6); warmK = .6f;
            }
            float A = 8 + (len > 24 ? 40 : len + 8); int side = Rnd() < .5f ? -1 : 1; const float R = 430; float lo = mid - R, hi = mid + R; yield return Till(A - 8); Take(Run_); Sfx("dash", .7f); facing = side; yield return Go(side < 0 ? lo : hi, FY, A - 5, "inout", 0, 0, k => Snow(cx, 1)); var mark = new bool[n];
            void Marks() { for (int i = 0; i < n; i++) if (!mark[i] && Now > A + q[i * 2] - (armored ? 7.5f : 6.5f)) { mark[i] = true; bool h_ = q[i * 2 + 1] > 0; Warn(lo - 60, h_ ? GY - 215 : GY - 58, hi - lo + 120, h_ ? 135 : 58, To(A + q[i * 2] - 1.4f)); } }
            for (int i = 0; i < n; i++)
            {   // the answer: once across for every note, in the same time
                float at = A + q[i * 2]; bool h_ = q[i * 2 + 1] > 0; facing = side < 0 ? 1 : -1; Take(h_ ? Level : LungeBack); tele = .3f; yield return Till(at - 1.4f, Marks); Take(h_ ? Level : Skate_, true); quick = 44; Sfx("thrust", 1.1f, h_ ? 1.2f : .9f); Cut(() => h_ ? new Box(cx - 170, GY - 210, 340, 128) : new Box(Front(230, -40), GY - 56, 230, 56), 2.9f); Swipe("thrust", cx, h_ ? GY - 145 : GY - 30, Fwd, 1.6f, h_ ? 1.6f : 1); side = -side; yield return Go(side < 0 ? lo : hi, FY, at + 1.4f, "lin", 0, 0, k => { Marks(); Snow(cx - facing * 40, 1, 200); if (!armored) fx.Spark(cx, h_ ? GY - 150 : GY - 30, 2, Ember, 200); }); if (L[i].sr) { Chips(L[i].x, L[i].y, 8, 260); KillS(L[i].sr); lances.Remove(L[i]); } Shake(4, .12f);
            }
            noStagger = armored; bool beaten = caught >= 2; if (beaten) { Sfx("bossHit", 1); Shake(6); g.fx.Text(cx, y - 10, "Answered!", Palette.Candle, 18); } yield return Open(beaten ? 27 : 17, beaten ? Broken : Rest_);   // meet it blow for blow and it is winded
        }

        // ---- by its own light
        IEnumerator Round()
        {   // right round the room, up the wall and across the ceiling, dripping fire
            yield return Bar(300); solo = true; int f = cx < arena.x + arena.w / 2 ? -1 : 1; facing = f; float wall = f > 0 ? L1 : L0; Take(Run_); tele = To(6); Warn(Min(cx, wall), GY - 58, Abs(wall - cx), 58, To(6)); yield return Till(6); float X = wall - f * (h / 2 + 20), u = 6 + Max(3, Abs(X - cx) / 110); Sfx("dash", 1); Cut(() => new Box(cx - 90, GY - 56, 180, 56), u - 6); walking = true; yield return Go(X, FY, u, "lin", 0, 0, k => { gait += .5f; Snow(cx - f * 40, 1, 200); fx.Spark(cx - f * 60, GY - 20, 1, Ember, 200); }); feetRate = 16; feet = f > 0 ? 90 : 270; float cT = Ceil(arena.x + arena.w * .3f), corner = Ceil(wall - f * 40), cyT = cT + h / 2, xc = wall - f * 270; yield return Go(wall - f * h / 2, Max(corner + 130, cyT + 60), u + 5, "lin", 0, 0, k => gait += .5f, true);
            feet = 180; yield return Go(xc, cyT, u + 9, "inout", 0, 0, k => { if (k > .5f) facing = f; }, true); float u0 = u + 9, x1 = L0 + L1 - xc, U1 = u0 + Abs(x1 - xc) / 66, next = u0 + 1; Sfx("howl", .3f, 1.4f);
            yield return Go(x1, cyT, U1, "lin", 0, 0, k => { gait += .45f; if (Rnd() < .4f) fx.Spark(cx, y + 6, 1, Ember, 120, 1.57f, 1); if (Now > next && next < U1 - 1) { Drip(cx - f * 30, cT + 40, 7.5f); next += 2.6f; } });
            walking = false; yield return Off(Now, -f); Ignite(cx - 320, cx + 320, .6f, 1.6f); yield return Open(15, Buried);
        }
        void Drip(float X, float Y, float wait) { float T = wait * UT; WarnLine(X, Y, X, GY, 40, T * speedMul + .1f); g.After(T / Game.Pace, () => { if (dead || mode != "fight" || !hot) return; Fire(X, Y, 0, 700, new Opt { art = "flame", r = 17, life = (GY - Y) / 700, noScale = true, color = "#ff9a34", onDie = s => fx.Spark(s.cx, GY - 8, 8, Ember, 300, -1.57f, 1.6f) }); }); }
        IEnumerator Lamp_()
        {   // hooks the needle into the ceiling and swings from it like a lamp with the door open. Three rings of lances: hit, hit, wait, hit
            yield return Bar(300); solo = true; float X = bead.cx < arena.x + arena.w / 2 ? arena.x + arena.w * .34f : arena.x + arena.w * .66f, ay = Ceil(X) - 26; const float R = 339; FaceX(X); Take(Crouch); tele = To(4); yield return Till(4); Take(Hold); Sfx("leap", 1.1f); Snow(cx, 12, 300); noStagger = true; float A0 = (X < cx ? -1 : 1) * .55f; yield return Go(X - Sin(A0) * R, ay + Cos(A0) * R, 11, "out", 20); Sfx("thrust", 1, .7f); Shake(5, .2f); Chips(X, ay + 26, 14, 300, 1.57f, 1.6f); feetRate = 40; float Th(float u) => -A0 * Cos((u - 11) * TAU / 24); Vector2 Cen(float u) { float a = Th(u); return new Vector2(X + Sin(a) * R, ay + Cos(a) * R); } void Swing_() { var c = Cen(Now); Put(c.x, c.y); feet = Th(Now) * Mathf.Rad2Deg; if (Rnd() < .3f) fx.Spark(cx, cy, 1, Ember, 160); }
            var at = new[] { 21f, 28, 41 }; float[] hs = { 30, 130, 60 }; const int n = 26; for (int ring = 0; ring < 3; ring++)
            {
                yield return Till(at[ring] - (ring == 1 ? 6.5f : 9.5f), Swing_); var c = Cen(at[ring]); c.y -= 8; float ga = Atan2(GY - hs[ring] - Rand(0, 24) - c.y, bead.cx + Rand(-60, 60) - c.x); var L = Detach(n - 2); for (int i = 0; i < n - 2; i++) { var l = L[i]; float a = ga + (i + 1.5f) / n * TAU; l.tx = c.x + Cos(a) * 96; l.ty = c.y + Sin(a) * 96; l.ta = a; l.snap = 10; float D = Sin(a) > .05f ? Min(760, (GY - c.y) / Sin(a)) : 520; WarnLine(l.tx, l.ty, c.x + Cos(a) * D, c.y + Sin(a) * D, 14, To(at[ring])); } warmK = 1;
                yield return Till(at[ring], Swing_); Sfx("crystalBreak", .8f); Shake(4, .15f); foreach (var l in L) Launch(l, 520, Sin(l.ang) > .05f ? Max(.1f, (GY - 6 - l.y) / Sin(l.ang) / 520) : 1.6f, false, true, 11); fx.Ring(c.x, c.y, 20, 180, .4f, Ember);
            }
            yield return Till(46, Swing_); feetRate = 14; feet = 0; noStagger = false; yield return Vaulted(bead.cx, 55, 60, 170, .4f); yield return Open(18, Broken);
        }
        IEnumerator Cage()
        {   // lances close in a ring about you while it leaps over to the other side. One way out; then it comes down where you were
            yield return Bar(360); solo = true; Take(Raise); tele = To(6); Sfx("howl", .4f, 1.3f); const int n = 15; float ga = Pick(-PI / 2, -PI * .22f, -PI * .78f), X = bead.cx, Y = bead.cy; var L = Detach(n); var marks = new Fx.LineWarning[n]; for (int i = 0; i < n; i++) marks[i] = WarnLine(L[i].x, L[i].y, L[i].x, L[i].y, 14, To(16));
            void Close() { float s = Now / 16; if (s < .6f) { X += (bead.cx - X) * .12f; Y += (Min(bead.cy, GY - 60) - Y) * .12f; } float R = 285 - 135 * Min(1, s); for (int i = 0; i < n; i++) { var l = L[i]; float a = ga + (i + 1) / (n + 1f) * TAU; l.tx = X + Cos(a) * R; l.ty = Min(GY - 14, Y + Sin(a) * R); l.ta = Atan2(Y - l.ty, X - l.tx); l.snap = 14; float d = Run2(l.ty, l.ta, Hypot(X - l.tx, Y - l.ty) + 60); marks[i].a = new Vector2(l.tx, l.ty); marks[i].b = new Vector2(l.tx + Cos(l.ta) * d, l.ty + Sin(l.ta) * d); if (s > .5f) hits.Add(new Box(l.x - 13, l.y - 13, 26, 26)); } }
            int f = bead.cx < cx ? -1 : 1; float to = InX(bead.cx + f * 370); if (Abs(to - bead.cx) < 260) to = InX(bead.cx - f * 370); Take(Tuck); yield return Go(to, FY, 10, "inout", 230, f * -360, k => Close()); feet = 0; FacePlayer(); Take(Raise); yield return Till(16, Close); Take(Plant, true); Sfx("crystalBreak", 1); Shake(5); foreach (var l in L) Launch(l, 900, Run2(l.y, l.ang, Hypot(X - l.x, Y - l.y) + 60) / 900); yield return Till(18); FacePlayer(); Take(Pole, true); yield return Vaulted(bead.cx, 27, 240, 170, .45f); yield return Open(13);
        }
        /// How far a lance flies before it meets the floor.
        float Run2(float Y, float a, float most) => Sin(a) > .05f ? Clamp((GY - 4 - Y) / Sin(a), 60, most) : most;

        // ---- lances leave the halo and form up
        Vector3 HaloAt(int i, int n) { float k = n > 1 ? i / (n - 1f) : .5f, a = -PI * (.9f - .8f * k), ax = Cos(a), ay = Sin(a), R = 150 + Sin(age * 2 + i) * 3; var c = At(.3f, 6 - p.drop); return new Vector3(c.x + ax * R, c.y + ay * R, Atan2(ay, ax)); }
        List<Lance> Detach(int n)
        {
            int have = N - spent, take = Mathf.Min(n, have); var got = new List<Lance>(); for (int i = 0; i < n; i++) { Vector3 q; if (i < take) q = HaloAt(spent + i, N); else { var c = At(.3f, 6); q = new Vector3(c.x + Rand(-70, 70), c.y + Rand(-80, 20), -PI / 2); fx.Ring(q.x, q.y, 4, 34, .3f, Rime); } got.Add(new Lance { x = q.x, y = q.y, ang = q.z, ta = q.z, tx = q.x, ty = q.y, sr = Art.Put(g.actors, "shot/sentinel_lance", Art.Actor + 14) }); }
            for (int i = 0; i < 9; i++) if (i >= spent) haloK[i] = 0; spent = N; regrow = 0; lances.AddRange(got); return got;
        }
        void Launch(Lance l, float speed, float life = 2.6f, bool parry = false, bool walls = true, float r = 9)
        {
            if (!lances.Remove(l)) return; Kit.Kill(l.sr.gameObject); var s = Fire(l.x, l.y, Cos(l.ang) * speed, Sin(l.ang) * speed, new Opt { art = "none", r = r, life = life, noScale = true, parry = parry, parryDmg = 14, ignoreWalls = walls, color = "#d8f6ff", onDie = q => Chips(q.cx, q.cy, 5, 220) }); var pic = Art.Put(s.tr, "shot/sentinel_lance", Art.Actor + 14, default, .8f, -l.ang * Mathf.Rad2Deg); pics.Add(new Pic { s = s, t = pic.transform });
        }
        IEnumerator Column()
        {   // a rank and file with a gap in it, straight across the hall. These can be Bonked back
            int f = DirTo(); facing = f; const int n = 7; int gap = phase > 1 ? Pick(0, 2, 3) : Pick(0, 2); var L = Detach(n - 2); float X = cx + f * 120, end = f > 0 ? L1 : L0; int k = 0; for (int i = 0; i < n; i++) { if (i == gap || i == gap + 1) continue; var l = L[k++]; l.tx = X; l.ty = groundY - 22 - i * 42; l.ta = f > 0 ? 0 : PI; l.snap = 8; WarnLine(X, l.ty, end, l.ty, 18, 9 * UT * speedMul); } Sfx("crystalBreak", .5f); yield return Till(Now + 9); Take(Conduct1, true); Sfx("throw", 1.3f); Shake(3); foreach (var l in L) Launch(l, 560, 3.4f, true, false);
        }

        // ================================================================= boxes
        bool Lying => Abs(Sin(feet * Mathf.Deg2Rad)) > .7f;
        protected override Box BodyBox() { if (Lying) return new Box(cx - h / 2 + 20, cy - w / 2 + 6, h - 40, w - 12); float k = p.drop * 26; return new Box(x + 24, y + 26 + k, w - 48, h - 26 - k); }
        /// Its body never hurts by being there: only what it does with it.
        protected override bool Solid => false;
        public override IEnumerable<Box> HurtBoxes() { if (!hittable) yield break; float sn = Sin(feet * Mathf.Deg2Rad), co = Cos(feet * Mathf.Deg2Rad); if (Abs(sn) > .15f || co < 0) { for (int i = -1; i <= 1; i++) yield return new Box(cx + sn * i * 76 - 52, cy + co * i * 76 - 52, 104, 104); yield break; } float d = p.drop * 26; yield return new Box(x + 8, y + 10 + d, w - 16, h - 10 - d); }

        // ================================================================= the puppet
        class Bit { public Transform t; public SpriteRenderer sr; public Vector2 at; } Bit cloak, auf, alf, paulf, paulfice, tuf, tlf, ftf, tu, tl, ft, torso, fire0, fire1, grate, ember, shell, crack1, crack2, skirt, sled, crest0, crest1, pipe, helm, eyes, helmice, shield, spear, spearice, spearhot, au, al, paul, paulice; Bit[] upper, face, icy; float sway, ox, dipK; const float WaistY = 3.28f;
        void Bind()
        {
            var j = Rig.Raw("boss/sentinel"); Bit B(string n) { var q = rig[n]; if (!q) return new Bit { t = Kit.Node("gone", rig.root), sr = null }; var b = new Bit { t = q, sr = q.GetComponent<SpriteRenderer>() }; foreach (var e in j.List) if (e.S("art") == "boss/sentinel." + n) b.at = new Vector2(e.F("x"), e.F("y")); return b; }
            cloak = B("cloak"); auf = B("auf"); alf = B("alf"); paulf = B("paulf"); paulfice = B("paulfice"); tuf = B("tuf"); tlf = B("tlf"); tu = B("tu"); tl = B("tl"); ft = B("ft"); ftf = B("ftf"); torso = B("torso"); fire0 = B("fire0.flame"); fire1 = B("fire1.flame"); grate = B("grate"); ember = B("ember.glow"); shell = B("shell"); crack1 = B("crack1"); crack2 = B("crack2"); skirt = B("skirt"); pipe = B("pipe"); helm = B("helm"); sled = B("sled"); if (sled.sr) sled.sr.sortingOrder = Art.Actor + 11; crest0 = B("crest0.flame"); crest1 = B("crest1.flame"); eyes = B("eyes.glow"); helmice = B("helmice"); shield = B("shield"); spear = B("spear"); spearice = B("spearice"); spearhot = B("spearhot.glow"); au = B("au"); al = B("al"); paul = B("paul"); paulice = B("paulice");
            upper = new[] { torso, fire0, fire1, grate, ember, shell, crack1, crack2, paulf, paulfice, paul, paulice }; face = new[] { crest0, crest1, pipe, helm, eyes, helmice }; icy = new[] { shell, paulice, paulfice, helmice, spearice, shield };
        }
        static Vector2 Rot(float deg, Vector2 v) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        static void Set(Bit b, Vector2 pos, float r) { b.t.localPosition = pos; b.t.localRotation = Quaternion.Euler(0, 0, r); }
        /// Two bones from a to b; returns where the end really got to.
        static Vector2 Limb(Bit u, Bit l, Vector2 a, Vector2 b, float A, float C, float bend) { var d = b - a; float D = Clamp(d.magnitude, .5f, A + C - .01f); b = a + d.normalized * D; float t0 = Atan2(d.x, -d.y) + bend * Mathf.Acos(Clamp((A * A + D * D - C * C) / (2 * A * D), -1, 1)); var k = a + new Vector2(Sin(t0), -Cos(t0)) * A; var e = b - k; Set(u, a, t0 * Mathf.Rad2Deg); Set(l, k, Atan2(e.x, -e.y) * Mathf.Rad2Deg); return b; }
        protected override void Draw(float dt)
        {
            if (rig == null || upper == null) return; sway = Mathf.Lerp(sway, Clamp((x - ox) / Max(dt, .001f) * facing * .04f, -30, 30), U.Damp(8, dt)); ox = x; bool sleep = mode == "dormant"; { float dip = Pool(cx) && y + h > GY - 4 ? -.7f : 0; dipK = Mathf.Lerp(dipK, dip + sledK * .6f, U.Damp(12, dt)); body.localPosition += body.localRotation * new Vector3(0, dipK, 0); } if (sled.sr) { sled.sr.enabled = sledK > .3f; sled.t.localPosition = new Vector3(-.1f, -.06f, 0); sled.t.localScale = new Vector3(sledK * 1.25f, sledK * 1.25f, 1); } float br = Sin(age * 1.6f) * .035f, shake = tele > 0 ? Sin(age * 50) * .025f : 0; var baseAt = new Vector2(shake, WaistY - p.drop + br + Abs(Sin(gait)) * .1f * gaitK); float lean = p.lean; Vector2 Up(Vector2 q) => baseAt + Rot(lean, q - new Vector2(0, WaistY));
            foreach (var b in upper) Set(b, Up(b.at), lean); Set(skirt, Up(skirt.at), lean * .5f + Sin(age * 1.9f) * .8f - sway * .15f); var neck = Up(new Vector2(-.156f, 6.406f)); float hr = lean * .55f + p.head + Sin(age * 1.6f) * .8f; foreach (var b in face) Set(b, neck + Rot(hr, b.at - new Vector2(-.156f, 6.406f)), hr + (b == pipe ? Sin(age * 2.3f) * 1.2f : 0)); Set(cloak, Up(cloak.at), lean * .35f + Sin(age * 1.3f) * 1.6f - sway * .55f + p.up * 24); cloak.t.localScale = new Vector3(1 + Abs(sway) * .008f + p.up * .15f, 1 - p.drop * .11f - p.up * .1f, 1);
            // legs
            float st = Cos(gait) * .75f * gaitK, up0 = Max(0, Sin(gait)) * .4f * gaitK, up1 = Max(0, -Sin(gait)) * .4f * gaitK; var hip = new Vector2(baseAt.x, baseAt.y - WaistY); Set(ftf, Limb(tuf, tlf, tuf.at + hip, new Vector2(p.ff + st, .5f + up0 + p.up * .5f), 1.5625f, 1.172f, -1), p.up * 32 - up0 * 24); Set(ft, Limb(tu, tl, tu.at + hip, new Vector2(p.fb - st, .5f + up1 + p.up * .95f), 1.5625f, 1.172f, -1), p.up * 38 - up1 * 24);
            // arms and what they hold
            var hand = Limb(au, al, Up(new Vector2(1.09f, 6.17f)), new Vector2(p.hx, p.hy + br), 1.406f, 1.6f, 1); float sw = Abs(swing) < .12f ? .12f * (swing < 0 ? -1 : 1) : swing; foreach (var b in new[] { spear, spearice, spearhot }) { Set(b, hand, p.ang); b.t.localScale = new Vector3(sw, 1, 1); if (b.sr) b.sr.enabled = !bare; }
            var sh = Up(new Vector2(-1.02f, 6.17f)); if (armored) { var sp_ = Limb(auf, alf, sh, new Vector2(p.sx, p.sy), 1.406f, 1.6f, -1); Set(shield, sp_, p.sr + Sin(age * 1.6f) * .5f); shield.t.localScale = new Vector3(.86f, .86f, 1); } else if (bare || hot && t == Hold) Limb(auf, alf, sh, bare ? new Vector2(p.sx, p.sy) : hand + Vector2.down * .5f, 1.406f, 1.6f, -1); else { var d = Rot(p.ang, Vector2.left) * sw; float reach = 1.7f; if (((hand + d * reach) - sh).magnitude > 3) reach = -.75f; Limb(auf, alf, sh, hand + d * reach, 1.406f, 1.6f, -1); }
            // what is left of the ice, and how the fire is doing
            float f = armor / Max(1, armorMax); foreach (var b in icy) if (b.sr) b.sr.enabled = armored && (b != shield || sledK < .5f) && (b != spearice || !bare); if (crack1.sr) crack1.sr.enabled = armored && f < .72f; if (crack2.sr) crack2.sr.enabled = armored && f < .38f; float fl = .85f + .1f * Sin(age * 9) + .05f * Sin(age * 23), op = mode == "dying" ? Max(0, 1 - dieT * .5f) : sleep ? .12f : stunned ? .4f : flare + warmK * .5f; int fr = (int)(age * 9) % 2; if (fire0.sr) { fire0.sr.enabled = fr == 0; fire1.sr.enabled = fr == 1; var c = Color.white.A(Mathf.Clamp01(op * 1.3f)); fire0.sr.color = fire1.sr.color = c; float fh = .45f + .6f * Mathf.Clamp01(op); fire0.t.localScale = fire1.t.localScale = new Vector3(1, fh, 1); }
            if (crest0.sr) { bool cr = hot && mode != "dying"; crest0.sr.enabled = cr && fr == 0; crest1.sr.enabled = cr && fr == 1; crest0.t.localScale = crest1.t.localScale = new Vector3(1, stunned ? .35f : .8f + .12f * Sin(age * 13) + .4f * warmK, 1); } if (pipe.sr) pipe.sr.enabled = !hot; Smoke(dt);
            if (ember.sr) { ember.sr.color = Color.white.A(Mathf.Clamp01(op * fl)); ember.t.localScale = Vector3.one * (.75f + .45f * op); } if (eyes.sr) eyes.sr.color = Color.white.A(sleep ? 0 : mode == "dying" ? Max(0, 1 - dieT * .6f) : stunned ? .25f : tele > 0 ? 1 : .8f * fl + .15f); if (spearhot.sr) { spearhot.sr.enabled = hot && !bare; spearhot.sr.color = Color.white.A(mode == "dying" ? Max(0, 1 - dieT) : .85f * fl + .15f); } if (lamp_) { lamp_.intensity = !shown ? 0 : (.25f + op * .9f) * fl * (hot ? 1.7f : 1); lamp_.pointLightOuterRadius = hot ? 15 : armored ? 9 : 11; }
            for (int i = 0; i < 9; i++) { var s = halo[i]; if (!s) continue; s.enabled = haloK[i] > .01f; if (!s.enabled) continue; var q = HaloAt(i, N); s.transform.localPosition = U.W(q.x, q.y); s.transform.localRotation = Quaternion.Euler(0, 0, -q.z * Mathf.Rad2Deg); s.transform.localScale = Vector3.one * .78f * haloK[i]; }
            foreach (var l in lances) { l.sr.transform.localPosition = U.W(l.x, l.y); l.sr.transform.localRotation = Quaternion.Euler(0, 0, -l.ang * Mathf.Rad2Deg); l.sr.transform.localScale = Vector3.one * .8f * Mathf.Clamp01(.3f + l.age * 6); } foreach (var q in pics) if (q.t) q.t.localRotation = Quaternion.Euler(0, 0, -q.s.rot * Mathf.Rad2Deg);
        }
    }
}
