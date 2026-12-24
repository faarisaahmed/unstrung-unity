using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Softest Voice: an ancient mushroom-priest asleep under a velvet nightcap sewn with moons. He sings the wood to
    /// sleep, swings a thimble censer from a crochet-hook crozier, calls roots up through the moss, and wakes beneath you.
    [BossId("sporecap")]
    public class SporecapElder : Boss
    {
        const float Brim = 150; const string A_ = "boss/sporecap.";
        class Pose { public float crouch, rise, lean, bow, staff = .15f, mouth, eye, droop, open, shudder, split, arm, lift; public void Ease(Pose t, float k) { void E(ref float v, float to) => v += (to - v) * k; E(ref crouch, t.crouch); E(ref rise, t.rise); E(ref lean, t.lean); E(ref bow, t.bow); E(ref staff, t.staff); E(ref mouth, t.mouth); E(ref eye, t.eye); E(ref droop, t.droop); E(ref open, t.open); E(ref shudder, t.shudder); E(ref split, t.split); E(ref arm, t.arm); E(ref lift, t.lift); } }
        class Song { public float x, y, r = 30, speed, max, gapA, gapW; public LineRenderer l; public SpriteRenderer[] z; }
        class Mark { public float t, dur; public System.Action done; }
        readonly Pose p = new Pose(), q = new Pose(); readonly List<Song> songs = new List<Song>(); readonly List<Mark> marks = new List<Mark>(); readonly List<GameObject> mine = new List<GameObject>();
        readonly float lo, hi; float sink, moteT, ringX, ringT = -1, songT; bool under; Vector2? censerAt; readonly Material yarnMat;
        readonly SpriteRenderer mound, fin; readonly SpriteRenderer[] minis, zs; readonly SpriteMask mask;
        /// He has a second body for going underground: masked parts need paint of their own, or the batcher swaps their pictures, so the two never mix.
        class Skin { public Rig rig; public readonly Dictionary<string, SpriteRenderer> by = new Dictionary<string, SpriteRenderer>(); public readonly List<Transform> sprigs = new List<Transform>(), beards = new List<Transform>(); public readonly List<Material> own = new List<Material>(); public Skin(Rig r, bool cut) { rig = r; foreach (var q in r.root.GetComponentsInChildren<SpriteRenderer>(true)) { by.TryAdd(q.name.Substring(A_.Length), q); if (q.name.EndsWith(".sprig")) sprigs.Add(q.transform); if (q.name.EndsWith(".beard2")) beards.Add(q.transform); if (!cut) continue; var m = new Material(q.sharedMaterial) { mainTexture = q.sprite.texture }; own.Add(m); q.sharedMaterial = m; q.maskInteraction = SpriteMaskInteraction.VisibleInsideMask; } } }
        readonly Skin whole, buried; Skin skin;

        public SporecapElder(Game g, Marker m) : base(g, m, new BossCfg { id = "sporecap", music = "boss_mid", w = 200, h = 240, glints = 160, introTime = 2.8f, stagger = 60, staggerWindow = 2.6f, staggerTime = 1.6f, warn = new Color(.89f, .8f, 1) })
        {
            if (dead) return; lo = hi = cx; float Y = GY - 200; while (lo > arena.x && !room.Blocked(lo - 4, Y, 4, 4)) lo -= 4; while (hi < arena.x + arena.w && !room.Blocked(hi, Y, 4, 4)) hi += 4;
            trigger = new Box(cx - 330, arena.y, 660, arena.h); p.droop = q.droop = .35f;
            var tex = Art.Tex("boss/sporecap.song"); tex.wrapMode = TextureWrapMode.Repeat; yarnMat = Art.TexMat("boss/sporecap.song");
            SpriteRenderer Own(string n, int order) { var r = Art.Put(g.actors, A_ + n, order); r.enabled = false; mine.Add(r.gameObject); return r; }
            mound = Own("mound", Art.Actor + 9); fin = Own("tip", Art.Actor + 8); minis = new SpriteRenderer[12]; for (int i = 0; i < 12; i++) minis[i] = Own("mini", Sin(i / 12f * TAU) > 0 ? Art.Actor + 10 : Art.Actor - 1); zs = new SpriteRenderer[3]; for (int i = 0; i < 3; i++) zs[i] = Own("zz", Art.Actor + 12);
            if (rig == null) return; skin = whole = new Skin(rig, false); buried = new Skin(new Rig(body, A_.TrimEnd('.'), Art.Actor + 1), true); mask = Kit.Node("mask", buried.rig.root).gameObject.AddComponent<SpriteMask>(); mask.sprite = Art.Get("fx/white"); buried.rig.root.gameObject.SetActive(false); Lit(170, new Color(.6f, .96f, .88f), .8f, new Vector2(0, 4.4f));
        }
        public override void Gone() { if (buried != null) foreach (var m in buried.own) if (m) Kit.Kill(m); foreach (var o in mine) if (o) Kit.Kill(o); foreach (var s in songs) Drop(s); songs.Clear(); }
        void Drop(Song s) { if (s.l) Kit.Kill(s.l.gameObject); foreach (var z in s.z) if (z) Kit.Kill(z.gameObject); }

        // ================================================================= body. Local pixels: foot of the stalk is 0,0, +x is forward, up is negative
        float GY => groundY; float Hh => 150 + p.rise * 34 - p.crouch * 18 - p.droop * 26; float Ln => p.lean * 18 + p.bow * 34 + p.droop * 22;
        Vector2 FaceW => new Vector2(cx + facing * (Ln + 12 + p.bow * 10), GY + sink * 290 - Hh + 40); Vector2 TopW => new Vector2(cx + facing * Ln, GY - Hh - 100); float In(float X, float pad) => Clamp(X, lo + pad, hi - pad);
        float BaseEye => phase >= 3 ? 1 : .62f; Shot Spore(float X, float Y, float VX, float VY, float grav, float r = 9, bool exact = false) => Fire(X, Y, VX, VY, new Opt { art = A_ + "spore", r = r, gravity = grav, life = 2.2f, color = "#dcfff4", noScale = exact });
        public override IEnumerable<Box> HurtBoxes()
        {
            if (under || dead) yield break; float X = cx + facing * Ln, T = GY + sink * 290 - Hh; yield return new Box(X - Brim, T - 104, Brim * 2, 112); yield return new Box(cx + facing * Ln * .5f - 46, T, 92, Hh);
        }
        public override IEnumerable<Box> HitBoxes()
        {
            if (!under && mode == "fight" && !stunned && open_ < .5f) { float X = cx + facing * Ln, T = GY - Hh; yield return new Box(cx + facing * Ln * .5f - 32, T, 64, Hh - 10); yield return new Box(X - Brim + 10, T - 96, Brim * 2 - 20, 88); }
        }
        float open_ => p.open;

        public override void Step(float dt)
        {
            base.Step(dt); p.Ease(q, U.Damp(12, dt)); if (dead) return;
            if (mode == "dying") { if (dieT > .8f) { q.rise = 0; q.droop = 1; q.eye = 0; q.mouth = .25f; q.crouch = .6f; q.staff = 1.1f; q.arm = q.lift = 0; } }   // wide awake for one breath, then asleep for good
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; if ((m.t += dt) >= m.dur) { marks.RemoveAt(i); if (mode == "fight") m.done?.Invoke(); } } if (ringT >= 0 && (ringT += dt) > 1.35f) ringT = -1;
            if ((moteT -= dt) <= 0 && mode != "dying" && !under) { moteT = mode == "dormant" ? .2f : .09f; fx.Spark(cx + facing * Ln + Rand(-130, 130), GY - Hh + 10, 1, look.mote, 26, 1.57f, 1.6f, .1f, 1.7f); }
        }
        protected override void Idle(float dt) { q.eye = q.mouth = 0; q.droop = .35f; }
        protected override void OnStart() => FacePlayer();
        protected override void IntroUpdate(float dt, float t)
        {
            q.droop = t < 1 ? .35f : 0; q.eye = t < .8f ? 0 : t < 1.6f ? .3f : 1; if (t > .7f && t - dt <= .7f) { Sfx("rustle", 1.2f, .7f); fx.Dust(cx, GY, 14, look.dust, 160); }
            if (t > 1.6f && t - dt <= 1.6f) { Sfx("bell", 1.3f, .7f); Shake(8, .8f); g.cam.Punch(1); q.rise = q.mouth = q.arm = q.lift = 1; q.staff = -.2f; var f = FaceW; fx.Ring(f.x, f.y, 20, 300, .8f, look.mote.A(.6f)); fx.Fluff(TopW.x, TopW.y + 40, 24, look.mote, 380, -1.57f, 2.6f); } if (t > 1.6f && Rnd() < .5f) fx.Spark(FaceW.x + facing * 14, FaceW.y + 60, 1, look.mote, 200, facing > 0 ? -.3f : -2.8f, 1.2f, .12f, .7f); if (t > 2.4f) { q.rise = q.mouth = q.arm = q.lift = 0; q.staff = .15f; q.eye = BaseEye; }
        }
        void Rest() { q.crouch = q.rise = q.lean = q.bow = q.mouth = q.droop = q.open = q.shudder = q.arm = q.lift = 0; q.staff = .15f; q.eye = BaseEye; censerAt = null; }
        protected override void OnInterrupt() { under = noStagger = false; sink = 0; ringT = -1; marks.Clear(); tele = 0; Rest(); }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(Stir(n)); Chain(n >= 3 ? "requiem" : "lullaby"); }
        protected override void OnDeath() { OnInterrupt(); foreach (var s in songs) Drop(s); songs.Clear(); foreach (var e in g.ents) if (e is Bloom b) b.life = Min(b.life, .3f); q.eye = q.mouth = q.rise = q.arm = q.lift = 1; q.staff = -.2f; g.cam.focus = new Vector2(cx, GY - 150); g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Elder sleeps on", "He rolls over, mutters something about rain, and starts to snore."); }
        protected override IEnumerator Staggered()
        {   // enough of a knock and he nods off on his feet
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); q.droop = q.open = 1; q.crouch = .3f; q.eye = 0; q.mouth = .3f; q.staff = .75f; fx.Fluff(TopW.x, TopW.y + 50, 20, look.mote, 340); fx.Bits(cx, GY - 150, 12, Palette.Plum, 380); yield return cfg.staggerTime; stunned = false; Rest(); yield return .3f;
        }
        IEnumerator Stir(int n)
        {
            noStagger = true; q.rise = q.eye = q.mouth = q.shudder = q.arm = q.lift = 1; q.staff = -.35f; tele = .9f; Sfx("bossRoar", 1.2f, .75f); Shake(9, 1); g.SlowMo(.3f, .4f); g.cam.Punch(1); yield return .5f; if (n >= 3) q.split = 1; float X = cx + facing * Ln, Y = GY - Hh - 56; Sfx(n >= 3 ? "burst" : "phase", 1.4f); fx.Bits(X, Y, 34, n >= 3 ? new Color(.35f, .25f, .7f) : Palette.Plum, 560, -1.57f, 4, .3f, 1.3f); fx.Fluff(X, Y, n >= 3 ? 44 : 22, Palette.Cotton, 460, -1.57f, 4, .45f, 1.4f); fx.Spark(X, Y, 30, look.mote, 520, -1.57f, TAU, .16f, .8f); fx.Ring(X, Y, 30, 330, .8f, look.mote);
            if (DistX() < 170) bead.Knock(DirTo() * 420, .15f); yield return .7f; Rest(); noStagger = false; yield return .2f;
        }

        protected override void Think(float dt)
        {
            if (under && Rnd() < .5f) fx.Dust(cx + Rand(-60, 60), GY - 4, 1, look.dust, 160);
            for (int i = songs.Count - 1; i >= 0; i--)
            {   // the song: harmless while dashing, or in the breath between the words
                var s = songs[i]; s.r += s.speed * speedMul * dt; if (s.r > s.max) { Drop(s); songs.RemoveAt(i); continue; } float dx = bead.cx - s.x, dy = bead.cy - s.y; if (Abs(Hypot(dx, dy) - s.r) > 15 || bead.invuln > 0 || bead.dead || bead.m.dashing) continue; if (s.gapW > 0 && Abs(Mathf.DeltaAngle(Atan2(dy, dx) * Mathf.Rad2Deg, s.gapA * Mathf.Rad2Deg)) < s.gapW * Mathf.Rad2Deg / 2) continue; if (bead.Hurt(1, s.x)) fx.Spark(bead.cx, bead.cy, 10, look.mote, 260);
            }
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = phase >= 2, P3 = phase >= 3, hides = bead.cx < lo || bead.cx > hi; minions.RemoveAll(m => m.dead);
            yield return new Attack("swing", Swing, d < 330 ? 4 : .15f); yield return new Attack("lullaby", Lullaby, 1.8f); yield return new Attack("mortar", () => Mortar(), d > 260 ? 2.2f : .9f); yield return new Attack("roots", Roots, hides ? 9 : 1.8f); yield return new Attack("shower", Shower, 1.4f);
            yield return new Attack("burrow", () => Burrow(null), d > 360 ? 2.6f : 1, () => P2); yield return new Attack("sporelings", Sporelings, minions.Count < 2 ? 1.1f : 0, () => P2); yield return new Attack("requiem", Requiem, .9f, () => P3); yield return new Attack("approach", Approach, d > 420 ? P2 ? .8f : 1.8f : 0);
        }
        IEnumerator Approach() { FacePlayer(); q.lean = .4f; for (float t = 0; t < 1.5f && DistX() > 250; t += 1 / 60f) { vx = facing * (120 + phase * 22); if ((int)(t * 60) % 24 == 0) { Sfx("rustle", .5f, .7f); fx.Dust(cx - facing * 40, GY, 3, look.dust, 90); } if (hitWall) break; yield return null; } vx = 0; q.lean = 0; if (DistX() < 340) Chain("swing"); }

        IEnumerator Swing()
        {
            FacePlayer(); float Front(float a, float W) => facing > 0 ? cx + a : cx - a - W; float x1 = Front(40, 250);   // a low sweep through the moss: jump it
            q.staff = -.55f; q.lift = 1; q.lean = -.6f; q.crouch = .4f; tele = .52f; Sfx("rustle", 1.2f); Warn(x1, GY - 62, 250, 62, .52f); yield return .52f; q.staff = 1.95f; q.lift = 0; q.lean = .8f; q.crouch = .3f; Sfx("slash", 1.2f, .8f); censerAt = new Vector2(cx + facing * 120, GY - 30); yield return .07f; Zone(x1, GY - 62, 250, 62, .14f); g.Add(new Smear(g, cx + facing * 168, GY - 40, 8.4f, 2.1f, 0, facing)); fx.Dust(cx + facing * 200, GY, 9, look.dust, 220); Shake(4); for (float t = 0; t < .14f; t += 1 / 60f * speedMul) { censerAt = new Vector2(cx + facing * Lerp(170, 268, t / .14f), GY - 28); yield return null; }
            yield return Rand(.05f, .3f); FacePlayer(); float x2 = Front(30, 230);   // the backhand comes up through the air: stay down
            q.staff = 2.1f; q.lean = 1; q.crouch = .5f; censerAt = new Vector2(cx + facing * 150, GY - 26); tele = .4f; Warn(x2, GY - 215, 230, 150, .4f); yield return .4f; q.staff = .35f; q.lift = .7f; q.lean = -.5f; q.crouch = 0; Sfx("slash", 1.2f); censerAt = new Vector2(cx + facing * 262, GY - 120); yield return .06f; Zone(x2, GY - 215, 230, 150, .14f); g.Add(new Smear(g, cx + facing * 176, GY - 136, 7, 3, -62, facing)); yield return .1f; censerAt = new Vector2(cx + facing * 190, GY - 250); yield return .08f; censerAt = null;
            if (phase >= 2)
            {   // over the cap, held a moment too long, and down: it leaves a cloud
                yield return .1f; FacePlayer(); q.staff = -.6f; q.lift = 1.25f; q.rise = .7f; q.lean = -.7f; tele = .75f; Sfx("charge", .8f); float ix = In(cx + facing * 215, 60); WarnCircle(ix, GY - 38, 82, .78f); yield return .72f; q.staff = 1.36f; q.lift = 0; q.rise = 0; q.lean = 1; q.crouch = 1; censerAt = new Vector2(ix, GY - 230); yield return .06f; censerAt = new Vector2(ix, GY - 34); yield return .05f; Sfx("slam", 1.3f); Sfx("bell", .7f, 1.4f); Shake(8); g.cam.Kick(0, 5); g.HitStop(.05f); Zone(ix - 72, GY - 112, 144, 112, .16f); g.Add(new Bloom(g, this, ix, GY, 130, 84, 2.2f + phase * .3f)); fx.Fluff(ix, GY - 20, 16, look.mote, 340, -1.57f, 2.6f); fx.Dust(ix, GY, 12, look.dust, 260); yield return .16f;
            }
            else censerAt = null;
            q.open = 1; q.lift = 0; q.crouch = .6f; q.lean = .5f; q.staff = 1.36f; q.eye = .3f; yield return .85f - phase * .08f; Rest(); yield return .2f;   // the censer drags in the moss
        }

        IEnumerator Lullaby()
        {
            FacePlayer(); q.rise = .7f; q.eye = 0; q.mouth = 1; q.arm = 1; q.staff = .12f; q.lift = .35f; tele = .9f; Sfx("warn", .8f); var f = FaceW; Gather(f, 24, 210); WarnCircle(f.x, f.y, 60, .9f); yield return .9f; int verses = phase >= 2 ? 2 : 1;
            for (int k = 0; k < verses; k++) { Sing(k == 1 && phase >= 3 ? GapTo(bead.cx + Rand(-220, 220)) : null, 270 + phase * 20); if (k < verses - 1) { q.mouth = .3f; tele = .4f; yield return .48f; q.mouth = 1; } }
            yield return .5f; q.mouth = q.rise = q.arm = q.lift = 0; q.droop = .7f; q.open = 1; q.staff = .3f; yield return .9f; Rest(); if (phase >= 2 && Rnd() < .4f) Chain("mortar"); yield return .15f;   // his own song nearly has him
        }
        void Gather(Vector2 f, int n, float R) { for (int i = 0; i < n; i++) { float a = Rnd() * TAU, d = Rand(R * .55f, R); fx.Spark(f.x + Cos(a) * d, f.y + Sin(a) * d, 1, look.mote, d * 1.7f, a + PI, .1f, .13f, .65f); } }
        void Sing(float? gap, float speed)
        {
            var f = FaceW; var s = new Song { x = f.x, y = f.y, speed = speed, max = Hypot(Max(f.x - arena.x, arena.x + arena.w - f.x), Max(f.y - arena.y, GY - f.y)) + 60, gapA = gap ?? 0, gapW = gap == null ? 0 : .46f }; s.l = Art.Thread(g.actors, .24f, Art.Actor + 11); s.l.sharedMaterial = yarnMat; s.l.textureScale = new Vector2(1.1f, 1); s.l.positionCount = 161; s.z = new SpriteRenderer[14]; for (int i = 0; i < 14; i++) s.z[i] = Art.Put(g.actors, A_ + "zz", Art.Actor + 11, U.W(f.x, f.y), .6f); songs.Add(s);
            songT = .35f; Sfx("bell", 1.2f, songs.Count % 2 == 0 ? .8f : .67f); Shake(3); fx.Ring(f.x, f.y, 10, 90, .4f, look.mote);
        }
        float? GapTo(float X) { var f = FaceW; return Atan2(GY - 14 - f.y, Clamp(X, arena.x + 40, arena.x + arena.w - 40) - f.x); }

        void Lob(float X, float T, float delay)
        {
            WarnFloor(X - 44, 88, delay + T, 22);
        }
        void Throw(float X, float T) { const float G = 1200; var t = TopW; var v = ArcVel(t.x, t.y, X, GY - 14, T, G); Fire(t.x, t.y, v.x, v.y, new Opt { art = A_ + "puff", r = 13, gravity = G, life = 3, noScale = true, quiet = true, color = "#f4f0ff", onDie = Burst }); fx.Fluff(t.x, t.y, 4, look.mote, 200, -1.57f, 1.4f, .2f, .5f); Squash(1.03f, .95f); }
        void Burst(Shot s) { if (mode != "fight") return; Sfx("burst", .8f, 1.2f); fx.Fluff(s.cx, s.cy, 9, Palette.Plum.To(Color.white, .5f), 260); g.Add(new Bloom(g, this, s.cx, Min(s.cy + 20, GY), 92, 74, 1.9f + phase * .4f)); }
        IEnumerator Mortar()
        {   // ripe puffballs shaken out of the cap; each leaves a cloud where it lands
            FacePlayer(); q.staff = .1f; q.crouch = .8f; q.shudder = .7f; q.arm = .5f; tele = .5f; Sfx("rustle", 1.3f); int n = 2 + phase; const float T = .9f; float px = bead.cx; var xs = new List<float> { In(px, 40) };
            for (int i = 1; xs.Count < n && i < 12; i++) { float X = In(px + (i % 2 == 1 ? 1 : -1) * Mathf.Ceil(i / 2f) * Rand(160, 200), 40); if (xs.TrueForAll(o => Abs(o - X) > 120)) xs.Add(X); } foreach (var X in xs) Lob(X, T, .5f); yield return .5f;
            q.staff = .15f; q.crouch = q.shudder = 0; q.rise = .6f; Sfx("spit", 1.2f, .8f); foreach (var X in xs) { Throw(X, T); yield return .06f; } yield return .25f; q.rise = q.arm = 0; q.droop = .4f; yield return .45f; q.open = 1; yield return .45f; Rest();
        }

        IEnumerator Roots()
        {   // a running line of thorns, then the whole root-mass under wherever Bead has got to
            FacePlayer(); int f = facing; q.staff = -.1f; q.lift = 1.1f; q.rise = .8f; q.lean = -.4f; q.arm = 1; tele = .55f; Sfx("charge"); yield return .55f; q.staff = .02f; q.crouch = 1; q.rise = q.arm = q.lift = 0; q.lean = .5f; yield return .06f; Sfx("slam", 1.2f); Shake(6); fx.Dust(cx + f * 92, GY, 12, look.dust, 240); fx.Ring(cx + f * 92, GY - 6, 10, 110, .35f, look.mote);
            float a0 = arena.x + 30, a1 = arena.x + arena.w - 30; var lines = new List<List<float>>(); int n = 0; foreach (int d in phase >= 3 ? new[] { f, -f } : new[] { f }) { var xs = new List<float>(); float end = d == f ? bead.cx + d * 200 : cx + d * 560; for (float X = cx + d * 90; d > 0 ? X < Min(end, a1) : X > Max(end, a0); X += d * 62) xs.Add(X); lines.Add(xs); n = Mathf.Max(n, xs.Count); }
            for (int i = 0; i < n; i++) { foreach (var xs in lines) if (i < xs.Count) { float X = xs[i]; WarnFloor(X - 28, 56, .38f, 20); marks.Add(new Mark { dur = .38f / speedMul, done = () => { g.Add(new Thorn(g, X, GY, 48, 92, .32f, false)); fx.Dust(X, GY, 2, look.dust, 160); } }); } if (i % 2 == 0) Sfx("rustle", .7f, 1.2f); yield return .085f; }
            float bx = Clamp(bead.cx, a0 + 60, a1 - 60); WarnFloor(bx - 75, 150, .62f, 30); for (int i = 0; i < 3; i++) { fx.Dust(bx, GY, 3, look.dust, 120); yield return .2f; } g.Add(new Thorn(g, bx, GY, 140, 165, .4f, true)); Sfx("slam", 1.3f); Shake(8); g.cam.Kick(0, -4); fx.Dust(bx, GY, 14, look.dust, 320); fx.Bits(bx, GY - 20, 10, look.dust, 460); if (phase >= 2) foreach (int s in new[] { -1, 1 }) foreach (float v in new[] { 160f, 260f }) Spore(bx, GY - 150, s * v, -320, 1200, 8);
            q.open = 1; q.eye = .2f; yield return .8f; Rest(); yield return .15f;   // the crozier is stuck fast
        }

        IEnumerator Shower()
        {   // he shakes the gills out: spores rain in lanes. Under his brim it is dry
            FacePlayer(); q.rise = q.shudder = q.arm = 1; q.staff = .1f; q.eye = .1f; tele = 1; Sfx("rustle", 1.4f, .8f); float bx = cx + facing * Ln, gap = Abs(bead.cx - bx) > Brim + 240 ? In(bead.cx + Rand(-120, 120), 60) : -9999; var lanes = new List<Vector2>();
            for (float X = lo + 24; X < hi - 16; X += 64) { if (Abs(X - bx) < Brim + 16 || Abs(X - gap) < 58) continue; float c = room.CeilingAbove(X, GY - 60); lanes.Add(new Vector2(X, c)); Warn(X - 18, c, 36, GY - c, 1); }
            for (int i = 0; i < 5; i++) { fx.Fluff(TopW.x + Rand(-90, 90), TopW.y + 30, 5, look.mote, 420, -1.57f, .8f, .22f, .8f); yield return .2f; } Sfx("burst"); for (int k = 0; k < 3; k++) { foreach (var l in lanes) Spore(l.x, l.y + 12, 0, 460, 700, 10); yield return .12f; }
            q.shudder = 0; yield return .5f; q.rise = q.arm = 0; q.droop = .75f; q.open = 1; q.eye = 0; q.staff = .5f; yield return 1.05f; Rest(); yield return .15f;   // spent: the cap sags
        }

        static float Ez(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        IEnumerator Burrow(float? to)
        {   // the Fairy Ring: down into the bed, along under the moss, and up in the middle of a ring of mushrooms
            FacePlayer(); q.crouch = 1; q.droop = .3f; q.staff = .3f; q.eye = 0; tele = .45f; Sfx("rustle", 1.3f, .7f); yield return .45f; under = true; Sfx("rockBreak", .7f); for (float t = 0; t < .45f; t += 1 / 60f) { sink = Ez(t / .45f); if (Rnd() < .6f) fx.Dust(cx + Rand(-80, 80), GY, 1, look.dust, 220); yield return null; } sink = 1; q.crouch = q.droop = 0;
            float T = to != null ? 1 : 1.25f - .12f * phase, sp = (360 + 40 * phase) * speedMul / 60; for (float t = 0; t < T; t += 1 / 60f) { float want = Clamp(to ?? bead.cx, lo + 100, hi - 100); x += Clamp(want - cx, -sp, sp); if ((int)(t * 60) % 9 == 0) Sfx("rustle", .3f, .7f); yield return null; }
            float ex = ringX = cx; ringT = 0; FacePlayer(); WarnFloor(ex - 120, 240, .72f, 26); Sfx("grow"); yield return .72f; Zone(ex - 115, GY - 275, 230, 275, .22f); Sfx("slam", 1.4f, .85f); Shake(11, .4f); g.cam.Kick(0, -7); fx.Dust(ex, GY, 24, look.dust, 420, -1.57f, 2.4f); fx.Bits(ex, GY - 10, 18, look.dust, 620, -1.57f, 1.6f, .3f, 1); fx.Fluff(ex, GY - 30, 14, look.mote, 460, -1.57f, 1.6f);
            q.rise = q.arm = 1; q.eye = 1; for (float t = 0; t < .22f; t += 1 / 60f) { sink = 1 - Ez(t / .22f); yield return null; } sink = 0; under = false; Squash(.9f, 1.12f);
            if (phase >= 3 && to == null) { var s = TopW; Sfx("burst"); foreach (float d in new[] { -260f, -170, -80, 80, 170, 260 }) { float X = In(ex + d, 30); WarnFloor(X - 22, 44, .9f, 16); var v = ArcVel(s.x, s.y, X, GY - 10, .9f, 1200); Spore(s.x, s.y, v.x, v.y, 1200, 9, true); } }
            yield return .2f; q.rise = q.arm = 0; q.open = 1; q.droop = .6f; yield return to != null ? .3f : .95f; Rest(); if (to == null && DistX() < 300 && Rnd() < .5f) Chain("swing");
        }

        IEnumerator Sporelings()
        {   // two of the children climb out of bed
            tele = .6f; q.shudder = q.arm = 1; q.rise = .4f; Sfx("rustle"); int ty = Mathf.FloorToInt((GY - 1) / 32); foreach (int s in new[] { -1, 1 }) { float X = In(cx + s * 180, 40); WarnFloor(X - 26, 52, .6f, 18); marks.Add(new Mark { dur = .6f / speedMul, done = () => { var m = Summon("hushwood_drowsecap", Mathf.FloorToInt(X / 32), ty, J.Parse("{\"params\":{\"speed\":95}}"), .6f); if (m != null) m.facing = bead.cx < m.cx ? -1 : 1; Sfx("grow", .7f, 1.4f); fx.Dust(X, GY, 6, look.dust, 180); } }); } yield return .6f; q.shudder = q.rise = q.arm = 0; q.open = .4f; yield return .8f; q.open = 0;
        }

        IEnumerator Requiem()
        {   // from the middle of the bed: three verses, each with a breath in it, and puffballs between
            noStagger = true; float mid = Clamp((lo + hi) / 2, lo + 150, hi - 150); if (Abs(cx - mid) > 120) yield return Burrow(mid); FacePlayer(); q.rise = q.eye = q.mouth = q.arm = q.lift = 1; q.staff = -.2f; tele = 1; Sfx("charge", 1.2f, .8f); Shake(4, 1); yield return .1f; var f = FaceW; Gather(f, 30, 260); WarnCircle(f.x, f.y, 80, .9f); yield return .9f;
            for (int k = 0; k < 3; k++) { Sing(GapTo(bead.cx + Pick(-1, 1) * Rand(60, 260)), 250); q.mouth = .4f; yield return .45f; if (k < 2) { foreach (int d in new[] { -1, 1 }) { float X = In(bead.cx + d * Rand(110, 190), 40); Lob(X, .9f, 0); Throw(X, .9f); } Sfx("spit", 1, .8f); } q.mouth = 1; yield return .75f; }
            yield return .6f; noStagger = false; q.rise = q.eye = q.arm = q.lift = 0; q.mouth = .2f; q.droop = q.open = 1; q.staff = .7f; yield return 2; Rest(); yield return .2f;   // the song leaves him hollow
        }

        // ================================================================= the puppet
        static readonly string[] CapSet = { "tip", "gills", "gills.glow", "cap", "moon.glow", "crack", "tear", "tear.glow", "moon" }, HeadSet = { "hood", "face", "mouth", "eye1", "eye2", "lid1", "lid2", "scar", "eyes.glow", "beard1" }; float cenA, cenV, lastDt = .016f; Vector2 cenP, cenW, hangV, stretch; bool cenInit;
        Transform Bone(string n) => skin.by[n].transform; SpriteRenderer Pic(string n) => skin.by[n];
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        protected override void Draw(float dt)
        {
            if (rig == null) return; bool cut = sink > .01f; var now = cut ? buried : whole; if (now != skin) { skin.rig.root.gameObject.SetActive(false); skin = now; rig = skin.rig; rig.root.gameObject.SetActive(true); rig.Pose(0); } if (cut) flashT = 0; var sprigs = skin.sprigs; var beards = skin.beards;
            songT -= dt; float h = Hh / 32, L = -Ln / 32, br = Sin(age * (mode == "dormant" ? 1.3f : 1.9f)), walk = rig.going * Abs(Sin(rig.walk)) * .08f; h += br * .035f + walk; rig.root.localPosition = new Vector3(0, -sink * 9.2f, 0);
            float shud = p.shudder * Sin(age * 46) * 1.6f, tilt = (p.bow * .2f + p.droop * .2f - p.rise * .05f) * Mathf.Rad2Deg + shud + Sin(age * .9f) * .8f - vx * facing * .012f; Vector2 cap = new Vector2(L * 1.02f, h + .06f); float csx = 1 + br * .008f + p.rise * .02f + p.crouch * .03f, csy = 1 - br * .012f + p.rise * .06f - p.crouch * .05f - p.droop * .03f;
            void OnCap(Transform t, float extra = 0) { Vector2 v = (Vector2)t.localPosition - new Vector2(0, 4.75f); v = Rot(new Vector2(v.x * csx, v.y * csy), tilt); t.localPosition = cap + v; t.localRotation *= Quaternion.Euler(0, 0, tilt + extra); }
            foreach (var n in CapSet) OnCap(Bone(n), n == "tip" ? Sin(age * 1.3f) * 3 - p.rise * 12 + p.droop * 6 : 0); for (int i = 0; i < sprigs.Count; i++) OnCap(sprigs[i], Sin(age * 2.1f + i) * 5 + shud * 3); Bone("cap").localScale = Bone("gills").localScale = new Vector3(csx, csy, 1);
            // robe leans and stretches between the roots and the cap; the head hangs under the brim
            var robe = Bone("robe"); robe.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-L, h) * Mathf.Rad2Deg); robe.localScale = new Vector3(1 + p.crouch * .06f - p.rise * .03f, h / 4.69f, 1);
            float nod = p.droop * 9 + p.bow * 11 - p.rise * 7 + Sin(age * .9f) * 1.2f; Vector2 neck = new Vector2(L, h), n0 = new Vector2(0, 4.69f); void OnHead(Transform t, float ex = 0) { t.localPosition = neck + Rot((Vector2)t.localPosition - n0, nod); t.localRotation *= Quaternion.Euler(0, 0, nod + ex); } foreach (var n in HeadSet) OnHead(Bone(n), n == "beard1" ? -nod + Sin(age * 1.4f) * 3 : 0); for (int i = 0; i < beards.Count; i++) OnHead(beards[i], -nod + Sin(age * 1.4f + i + 1) * 4 - vx * facing * .03f);
            float eye = mode == "dormant" ? 0 : p.eye, blink = Mathf.Repeat(age, 4.3f) < .12f ? 0 : 1; for (int i = 1; i <= 2; i++) { bool shut = eye * blink < .3f; Pic("lid" + i).enabled = shut; Pic("eye" + i).enabled = !shut; } Pic("eyes.glow").color = Color.white.A(eye * blink * (tele > 0 ? 1 : .55f) * (.9f + br * .1f)); Bone("mouth").localScale = new Vector3(.62f + p.mouth * .38f, .1f + p.mouth * .9f + (songT > 0 ? .12f : 0), 1);
            bool P2 = phase >= 2; Pic("crack").enabled = P2; Pic("scar").enabled = P2; bool torn = p.split > .04f; Bone("tear.glow").localScale = Vector3.one * .72f; Pic("tear").enabled = Pic("tear.glow").enabled = torn; Bone("tear").localScale = Vector3.one * (.82f * p.split * (1 + Sin(age * 3) * .012f)); Pic("tear.glow").color = Color.white.A(p.split * (.4f + .12f * Sin(age * 5)));
            float gl = .3f + .12f * br + (P2 ? .15f : 0) + p.shudder * .4f + p.rise * .25f; Pic("gills.glow").color = Color.white.A(gl); Pic("moon.glow").color = Color.white.A(torn ? 0 : gl * .8f); if (torn) { var m = Bone("moon"); m.localPosition = Vector2.Lerp(m.localPosition, cap + Rot(new Vector2(.45f, .28f), tilt), p.split); m.localRotation = Quaternion.Euler(0, 0, (34 + Sin(age * 2.2f) * 13) * p.split); m.localScale = Vector3.one * .86f; }
            // the crozier: held in front, its butt on the ground whenever it stands upright
            Vector2 sh = new Vector2(L * .62f - .2f, h * .63f), hand = new Vector2(L * .4f - 2.75f + p.arm * .1f, h * .42f + p.rise * .3f); float s = p.staff, cs = Mathf.Cos(s); if (cs > .35f) { float slide = Max(0, 2.72f * cs - hand.y); hand.y += slide * .55f; hand.x += Mathf.Sin(s) * slide * .3f; } hand += new Vector2(.35f, 2.3f) * p.lift; if (cs < 0) hand.y = Max(hand.y, .55f - 4.4f * cs); var up = Rot(Vector2.up, s * Mathf.Rad2Deg); float butt = 0; if (cs > .1f) butt = Max(0, (2.72f * cs - hand.y) / cs); var st = Bone("staff"); st.localPosition = hand + up * butt; st.localRotation = Quaternion.Euler(0, 0, s * Mathf.Rad2Deg); Bone("hand").localPosition = hand; Bone("hand").localRotation = Quaternion.Euler(0, 0, s * Mathf.Rad2Deg * .8f); Arm(Bone("sleeve"), sh, hand + new Vector2(.25f, .05f), 2.95f, .86f);
            var bs = new Vector2(L * .7f + .55f, h * .68f); float ba = Lerp(66, -38, p.arm) + br * 2 + p.droop * 10; var backT = Bone("back"); backT.localPosition = bs; backT.localRotation = Quaternion.Euler(0, 0, 180 - ba) ; backT.localScale = new Vector3(.82f, -.82f, 1);
            Censer(dt, hand + up * butt + Rot(new Vector2(-.6f, 3.92f), s * Mathf.Rad2Deg));
            // underground
            if (cut) { mask.transform.localScale = new Vector3(60, 16, 1); mask.transform.position = U.W(cx, GY - 254); } bool heap = sink > .6f; mound.enabled = fin.enabled = heap; if (heap) { float k = Mathf.Clamp01((sink - .6f) * 4); mound.transform.position = U.W(cx, GY + 2); mound.transform.localScale = new Vector3(1.15f, k * (1.2f + Sin(age * 17) * .06f), 1); fin.transform.position = U.W(cx - facing * 10, GY - 22 * k); fin.transform.localScale = new Vector3(facing < 0 ? .62f : -.62f, .62f * k, 1); fin.transform.localRotation = Quaternion.Euler(0, 0, facing * (6 + Sin(age * 15) * 7)); mound.transform.localRotation = Quaternion.Euler(0, 0, Sin(age * 13) * 1.1f); }
            for (int i = 0; i < 12; i++) { bool on = ringT >= 0; minis[i].enabled = on; if (!on) continue; float a = i / 12f * TAU, k = Mathf.Clamp01(ringT * 3.2f - i % 3 * .25f) * Mathf.Clamp01((1.35f - ringT) * 5); k *= 1 + Mathf.Clamp01(1 - ringT * 2) * Sin(ringT * 26) * .2f; minis[i].transform.position = U.W(ringX + Cos(a) * 114, GY + 1 + Sin(a) * 5); minis[i].transform.localScale = Vector3.one * Max(0, k) * (1.35f + .35f * Sin(i * 2.7f)); minis[i].transform.localRotation = Quaternion.Euler(0, 0, -Cos(a) * 14 + Sin(age * 5 + i) * 4); }
            // sleep, drifting off him
            bool zz = !under && (mode == "dormant" || stunned || p.open > .5f && mode == "fight" && p.eye < .4f || mode == "dying" && dieT > 1.1f); for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(age * .5f + i / 3f, 1); zs[i].enabled = zz; if (!zz) continue; var f = FaceW; zs[i].transform.position = U.W(f.x + facing * (52 + u * 50) + Sin(u * 9) * 6, f.y + 14 - u * 92); zs[i].transform.localScale = Vector3.one * (.5f + u * .6f); zs[i].color = Color.white.A(Mathf.Sin(u * PI)); }
            foreach (var o in songs) DrawSong(o); void Trim(Transform t, float len) => t.localScale = new Vector3(t.localScale.x, Mathf.Clamp((t.localPosition.y - .12f) / len, .5f, 1), 1); Trim(Bone("beard1"), 2.35f); foreach (var b in beards) Trim(b, 1.8f);
        }
        void Arm(Transform t, Vector2 a, Vector2 b, float natural, float wide) { var d = a - b; float D = d.magnitude; t.localPosition = a; t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); t.localScale = new Vector3(Mathf.Clamp(D / natural, .55f, 1.3f), wide, 1); }
        void Censer(float dt, Vector2 hangLocal)
        {   // a real pendulum, unless a swing is carrying it somewhere
            Vector2 hang = body.TransformPoint(hangLocal + (Vector2)rig.root.localPosition); const float R = 1.75f; if (!cenInit) { cenInit = true; cenP = hang; cenW = hang + Vector2.down * R; } dt = Max(dt, 1e-4f); var v = (hang - cenP) / dt; var ac = Vector2.ClampMagnitude((v - hangV) / dt, 38); if (dt > .002f) { hangV = v; cenP = hang; cenV += (-(44 + ac.y) * Mathf.Sin(cenA) - ac.x * Mathf.Cos(cenA)) / R * dt; cenV *= Mathf.Exp(-dt * 3.2f); cenA = Mathf.Clamp(cenA + cenV * dt, -1.1f, 1.1f); }
            Vector2 free = hang + new Vector2(Mathf.Sin(cenA), -Mathf.Cos(cenA)) * R; float floor = -GY / 32 + (censerAt != null ? 1.1f : 1.8f) - sink * 9.2f; if (censerAt != null) { Vector2 to = U.W(censerAt.Value.x, censerAt.Value.y); to.y += .8f; cenW = Vector2.Lerp(cenW, to, U.Damp(30, dt)); cenA = Mathf.Clamp(Mathf.Atan2(cenW.x - hang.x, hang.y - cenW.y), -1.6f, 1.6f); cenV = 0; } else cenW = Vector2.Lerp(cenW, free, U.Damp(sink > 0 ? 200 : 26, dt)); if (cenW.y < floor) cenW.y = floor;
            Vector2 a = rig.root.InverseTransformPoint(hang), b = rig.root.InverseTransformPoint(cenW), d = b - a; float ang = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg; var ch = Bone("chain"); ch.localPosition = a; ch.localRotation = Quaternion.Euler(0, 0, ang); ch.localScale = new Vector3(1, Max(.2f, d.magnitude / 1.78f), 1); var ce = Bone("censer"); ce.localPosition = b; ce.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(ang * (censerAt != null ? 1 : .7f), -100, 100)); var gw = Bone("censer.glow"); gw.localPosition = b + Vector2.down * .9f; Pic("censer.glow").color = Color.white.A(.45f + .12f * Sin(age * 5) + (tele > 0 ? .25f : 0)); if (mode != "dying" && !under && Rnd() < dt * 9) { var w = (Vector2)cenW * new Vector2(32, -32); fx.Fluff(w.x, w.y + 20, 1, look.mote, 40, -1.57f, .8f, .22f, .9f); }
        }
        void DrawSong(Song s)
        {
            float al = Min(1, (s.max - s.r) / 300) * Mathf.Clamp01((s.r - 20) / 40), a0 = s.gapA + s.gapW / 2, span = TAU - s.gapW; for (int i = 0; i <= 160; i++) { float a = a0 + span * i / 160, r = s.r + Sin(a * 10 + s.r * .05f); s.l.SetPosition(i, U.W(s.x + Cos(a) * r, s.y + Sin(a) * r)); } s.l.startColor = s.l.endColor = Color.white.A(al); for (int i = 0; i < s.z.Length; i++) { float a = a0 + span * (i + .5f) / s.z.Length; var t = s.z[i].transform; float R = s.r - 20; t.position = U.W(s.x + Cos(a) * R, s.y + Sin(a) * R); t.localRotation = Quaternion.Euler(0, 0, Sin(age * 4 + i) * 12); t.localScale = Vector3.one * Min(.62f, s.r / 260); s.z[i].color = Color.white.A(al * .9f); }
        }

        /// A cloud of sleep: spores that hang where they were spilled.
        class Bloom : Ent
        {
            public float life; readonly float max; readonly Boss who; readonly SpriteRenderer a, c; readonly float seed;
            public Bloom(Game g, Boss who, float X, float floor, float W, float H, float life) : base(g, X - W / 2, floor - H, W, H, "bloom") { this.who = who; this.life = max = life; seed = Rnd() * 9; a = Art.Put(tr, A_ + "cloud", Art.Actor + 6, new Vector2(0, H / 64)); c = Art.Put(tr, A_ + "cloud", Art.Actor + 7, new Vector2(0, H / 64)); c.flipX = true; }
            public override bool Harmful => age > .18f && life > .25f && who.mode == "fight";
            public override IEnumerable<Box> HitBoxes() { yield return new Box(x + 8, y + 10, w - 16, h - 10); }
            public override void Step(float dt) { if ((life -= dt) <= 0) dead = true; else if (Rnd() < dt * 7) g.fx.Spark(cx + Rand(-.45f, .45f) * w, cy + Rand(-.4f, .3f) * h, 1, g.look.mote, 40, -1.57f, 1, .1f, .9f); }
            public override void Render(float al, float dt) { base.Render(al, dt); float k = Min(1, age * 6), f = Mathf.Clamp01(life * 3), pop = 1 + Mathf.Clamp01(.3f - age) * .8f; for (int i = 0; i < 2; i++) { var r = i == 0 ? a : c; float u = age * (i == 0 ? 1.1f : 1.5f) + seed + i * 2; r.color = Color.white.A(k * f * (i == 0 ? .8f : .5f)); r.transform.localScale = new Vector3(w / 32 / 3.9f * (1 + Mathf.Sin(u) * .05f), h / 32 / 2.75f * (1 + Mathf.Cos(u * 1.2f) * .06f), 1) * k * pop * (i == 0 ? 1 : .84f) * (1 + (1 - f) * .25f); r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * .7f) * 5); } }
        }
        /// The wet brushstroke a swing leaves on the air.
        class Smear : Ent
        {
            readonly SpriteRenderer r; readonly Vector2 size; public Smear(Game g, float X, float Y, float W, float H, float deg, int f) : base(g, X, Y, 1, 1, "smear") { r = Art.Put(tr, A_ + "smear", Art.Actor + 13, default, 1, f < 0 ? deg : -deg, false); size = new Vector2(W / 8f * (f < 0 ? 1 : -1), H / 2.2f); r.transform.localScale = size; }
            public override void Step(float dt) { if (age > .2f) dead = true; } public override void Render(float al, float dt) { base.Render(al, dt); float k = age / .2f; r.color = Color.white.A(1 - k * k); r.transform.localScale = new Vector3(size.x * (.86f + .18f * k), size.y * (1 - k * .45f), 1); }
        }
        /// Roots with bead tips, up out of the floor and back.
        class Thorn : Ent
        {
            float life; readonly SpriteRenderer r; readonly bool big; readonly float size;
            public Thorn(Game g, float X, float floor, float W, float H, float life, bool big) : base(g, X - W / 2, floor - H, W, H, "thorn") { this.life = life; this.big = big; r = Art.Put(tr, A_ + (big ? "spikes" : "spike"), Art.Actor + 5); r.flipX = Rnd() < .5f; size = big ? 1 : Rand(.95f, 1.1f); }
            public override bool Harmful => life > .07f; public override IEnumerable<Box> HitBoxes() { yield return new Box(x + 4, y + 8, w - 8, h - 8); } public override void Step(float dt) { if ((life -= dt) <= -.14f) dead = true; }
            public override void Render(float al, float dt) { base.Render(al, dt); float up = Mathf.Clamp01(age / .06f), k = up * Mathf.Clamp01((life + .14f) / .2f); r.transform.localScale = new Vector3(size * (.8f + .2f * k), k * size * (1 + Mathf.Clamp01(.16f - age) * .9f), 1); r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 50) * Mathf.Clamp01(.3f - age) * 6); }
        }
    }
}
