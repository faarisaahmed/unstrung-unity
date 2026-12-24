using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Tangled Warden: the Fray's lost knitting, balled up around old needles and woken angry.
    /// It fights like a knitter: stabbing, throwing and reeling needles, a rope arm with a knot for a fist.
    [BossId("gnarlknot")]
    public class Gnarlknot : Boss
    {
        class Snag { public LineRenderer l; public float x, top, life, max; } readonly List<Snag> snags = new List<Snag>();
        // the pose eases toward these targets
        float crouch, rear, lean, jaw, shrug, open, heap = 1, tCrouch, tRear, tLean, tJaw, tShrug, tOpen, spin, needleAng = 2; Vector2 fist; Vector2? fistRel; bool fistLock, hanging, holding, moving; float ox;
        readonly LineRenderer arm; readonly SpriteRenderer fistPic, pin;

        public Gnarlknot(Game g, Marker m) : base(g, m, new BossCfg { id = "gnarlknot", music = "boss_gnarlknot", hp = 210, w = 130, h = 116, stagger = 52, staggerWindow = 2.6f, staggerTime = 1.9f, glints = 40, introTime = 2.1f, phases = new[] { .68f, .33f } })
        {
            if (dead) return; ox = x; arm = Art.Thread(g.actors, .24f, Art.Actor + 3); arm.sharedMaterial = Art.TexMat("thread/gnarl"); arm.positionCount = 16; pin = Art.Put(g.actors, "boss/gnarlknot.pin", Art.Actor + 4); pin.enabled = false; fistPic = Art.Put(g.actors, "boss/gnarlknot.fist", Art.Actor + 5); fist = RestFist(); trigger = new Box(cx - 330, arena.y, 660, arena.h);
        }
        public override void Gone() { if (arm) Kit.Kill(arm.gameObject); if (fistPic) Kit.Kill(fistPic.gameObject); if (pin) Kit.Kill(pin.gameObject); foreach (var s in snags) Kit.Kill(s.l.gameObject); }

        // ================================================================= body
        float GY => groundY; float By => y + h - 62; float L0 => arena.x; float L1 => arena.x + arena.w; Vector2 Loc(float X, float Y) => new Vector2(cx + X * facing, By + Y); float Clx(float X, float pad = 60) => Clamp(X, L0 + pad, L1 - pad); float F => speedMul / 60;
        Vector2 RestFist() => heap > .5f ? new Vector2(cx + facing * 84, GY - 14) : hanging ? new Vector2(cx + facing * 54, By + 74 + Sin(age * 2) * 5) : new Vector2(cx + facing * (92 + (moving ? Cos(ox * .05f) * 14 : Sin(age * 1.6f) * 3)), GY - 17 - (moving ? Max(0, Sin(ox * .05f)) * 18 : 0));
        Shot Hitbox(float X, float Y, float W, float H, float t) => Zone(X, Y, W, H, t); void Puff(float X, float Y, int n, float sp = 230) { fx.Dust(X, Y, n, look.dust, sp, -1.57f, 2.6f, .8f); fx.Fluff(X, Y, n, Palette.Cotton, sp * 1.1f, -1.57f, 2); }
        public override IEnumerable<Box> HurtBoxes() { yield return new Box(cx - 60, By - 58, 120, 116); yield return new Box(fist.x - 22, fist.y - 22, 44, 44); }
        public override IEnumerable<Box> HitBoxes() { if (!stunned && open < .4f) yield return new Box(cx - 46, By - 42, 92, 98); }
        public override void Hurt(float dmg, int dir, string src) { bool was = open > .4f; if (was && mode == "fight") fx.Fluff(cx, By, 8, Palette.Cotton, 330); base.Hurt(was ? dmg * 1.25f : dmg, dir, src); }

        protected override void IntroUpdate(float dt, float t)
        {
            if (t < .45f) return; heap = Mathf.MoveTowards(heap, 0, dt * 1.8f); if (t - dt < .45f) { Sfx("rustle", 1.6f, .7f); Puff(cx, GY, 12); } FacePlayer();
            if (t > 1 && t - dt <= 1) { Sfx("bossRoar", 1.3f); Shake(10); g.cam.Punch(1); tRear = tJaw = 1; fistRel = new Vector2(10, -140); fx.Ring(cx, By, 30, 340, .7f, Palette.Danger); } if (t > 1 && t < 1.8f && Rnd() < .6f) fx.Bits(cx + facing * 30, By, 1, Palette.Felt, 420); if (t > 1.8f) { tRear = tJaw = 0; fistRel = null; }
        }
        protected override void OnInterrupt() { foreach (var s in snags) s.life = Min(s.life, .2f); foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; hanging = fistLock = holding = false; fistRel = null; tele = 0; tCrouch = tRear = tLean = tJaw = tShrug = tOpen = 0; }
        protected override void OnPhase(int p) => Interrupt(Unwind(p));
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.5f); g.SlowMo(.3f, .35f); Shake(8); fx.Bits(cx, By, 26, Palette.Felt, 460); tCrouch = tOpen = 1; tJaw = .6f; fistRel = new Vector2(66, 56); yield return cfg.staggerTime; stunned = false; tCrouch = tJaw = tOpen = 0; fistRel = null; yield return .15f;
        }
        IEnumerator Unwind(int n)
        {
            hittable = false; tRear = tJaw = 1; fistRel = new Vector2(0, -150); Sfx("bossRoar", 1.4f, n == 3 ? .85f : 1); Shake(12); g.SlowMo(.25f, .45f); g.cam.Punch(1); yield return .5f; fx.Bits(cx, By, 40, n == 2 ? Palette.Felt : Palette.Red, 560, -1.57f, TAU, .34f, 1.3f); fx.Fluff(cx, By, 26, Palette.Cotton, 420, -1.57f, TAU, .5f, 1.4f); fx.Ring(cx, By, 30, 300, .7f, n == 2 ? Palette.Moon : Palette.Red); Sfx(n == 2 ? "phase" : "explode", 1.3f);
            torn = n - 1; if (!bead.m.grounded || DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .7f; tRear = tJaw = 0; fistRel = null; hittable = true; yield return .25f; Chain(n == 3 ? "rain" : "snare");
        }
        int torn;
        protected override void OnDeath() { OnInterrupt(); tCrouch = tOpen = tJaw = 1; fistRel = new Vector2(70, 60); g.cam.focus = new Vector2(cx, By); g.cam.focusZoom = .72f; } protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Warden unravels", "Its thread was only ever trying to hold on."); }

        protected override void Think(float dt)
        {
            moving = Abs(x - ox) > .5f; spin -= (x - ox) * .45f; ox = x; for (int i = snags.Count - 1; i >= 0; i--) { var s = snags[i]; if ((s.life -= dt) <= 0) { Kit.Kill(s.l.gameObject); snags.RemoveAt(i); } } if (torn >= 2 && Rnd() < .2f) fx.Spark(cx - facing * 26 + Rand(-14, 14), By + Rand(-6, 16), 1, Palette.Red, 60, -1.57f, 1, .12f, .7f);
        }
        public override void Step(float dt)
        {
            base.Step(dt); float k = U.Damp(13, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref crouch, tCrouch); E(ref rear, tRear); E(ref lean, tLean); E(ref jaw, tJaw); E(ref shrug, tShrug); E(ref open, tOpen); if (!fistLock) fist = Vector2.Lerp(fist, fistRel != null ? Loc(fistRel.Value.x, fistRel.Value.y) : RestFist(), U.Damp(18, dt)); if (mode == "dying") spin += dt * 200;
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool above = bead.cy < y + 24 && d < 120;
            yield return new Attack("thrust", Thrust, d < 340 ? 3.2f : .5f); yield return new Attack("slam", Slam, d > 130 && d < 470 ? 2.7f : .7f); yield return new Attack("toss", Toss, d > 250 ? 2.4f : 1); yield return new Attack("bristle", Bristle, above ? 7 : d < 110 ? 1.6f : 0);
            yield return new Attack("snare", Snare, phase > 1 ? 1.9f : 0); yield return new Attack("rain", Rain, phase > 2 ? 1.6f : 0); yield return new Attack("approach", Approach, d > 380 ? 1.7f : 0);
        }
        IEnumerator Approach() { FacePlayer(); for (float t = 0; t < .85f && DistX() > 220; t += 1 / 60f) { vx = facing * (210 + phase * 35); yield return null; } vx = 0; yield return .08f; if (DistX() < 370) Chain("thrust"); }

        IEnumerator Thrust()
        {   // a low stab: jump it. The needle snags in the floor.
            FacePlayer(); int f = facing; holding = true; needleAng = 2; tCrouch = 1; tLean = -.7f; tJaw = .35f; fistRel = new Vector2(-14, 40); Sfx("rustle"); float wind = phase > 1 ? .5f : .64f; tele = wind; float c1 = Clamp(cx + f * 110, L0 + w / 2, L1 - w / 2), x0 = c1 + f * 44; const float reach = 205; float zx = f > 0 ? x0 : x0 - reach; Warn(zx, GY - 42, reach, 42, wind); yield return wind;
            Sfx("thrust", 1.3f); tLean = .8f; tJaw = 0; fistRel = new Vector2(108, 42); Hitbox(zx, GY - 40, reach, 40, .2f); yield return Lunge(f, 110, .11f); fx.Spark(cx + f * 200, GY - 18, 12, Palette.Steel, 700, f > 0 ? 0 : PI, .7f); g.cam.Kick(f * 4, 0); needleAng = -12; Shake(4); Sfx("clink"); Puff(cx + f * 210, GY, 5);
            if (phase < 2) { tOpen = 1; yield return .85f; }
            else
            {
                yield return .28f; if (phase > 2 && DirTo() != f)
                { facing = -f; needleAng = 4; fistRel = new Vector2(10, 44); tele = .4f; Sfx("rustle"); float bx = facing > 0 ? cx + 40 : cx - 40 - 180; Warn(bx, GY - 46, 180, 46, .4f); yield return .4f; Sfx("thrust", 1.2f, 1.1f); fistRel = new Vector2(108, 42); Hitbox(bx, GY - 44, 180, 44, .16f); yield return Lunge(facing, 44, .08f); needleAng = -12; yield return .22f; }
                int h_ = facing; tRear = .4f; tele = .45f; needleAng = -24; float rx = h_ > 0 ? cx + 40 : cx - 40 - 205; Warn(rx, GY - 225, 205, 182, .45f); yield return .45f;   // the rip: stay grounded
                Sfx("slash", 1.3f); tRear = 1; fistRel = new Vector2(82, -100); needleAng = 66; Hitbox(rx, GY - 222, 205, 178, .15f); fx.Slash(cx + h_ * 130, GY - 120, h_ > 0 ? -.6f : PI, 250, Palette.Steel, .24f); Shake(4); yield return .2f; tOpen = 1; tRear = 0; yield return .68f;
            }
            tOpen = tCrouch = tLean = tRear = 0; holding = false; fistRel = null; yield return .2f;
        }

        IEnumerator SlamOnce(bool quick)
        {
            FacePlayer(); tRear = .8f; tJaw = .7f; fistRel = new Vector2(-24, -160); Sfx("rustle"); float T = quick ? .48f : .7f; tele = T; float Rx(float X) => Clx(Clamp(X, cx - 470, cx + 470), 20); float tx = Rx(bead.cx); var q = Warn(tx - 58, GY - 170, 116, 170, T); for (float t = 0; t < T; t += F) { if (t < T - .27f) tx += Clamp(Rx(bead.cx + bead.m.vx * .1f) - tx, -8.8f, 8.8f); q.box.x = tx - 58; yield return null; }
            fistLock = true; var s = fist; for (float t = 0; t < .1f; t += F) { float k = t / .1f; fist = new Vector2(Lerp(s.x, tx, k), Lerp(s.y, GY - 18, k * k)); yield return null; } fist = new Vector2(tx, GY - 18); Hitbox(tx - 54, GY - 160, 108, 160, .1f); Sfx("slam", 1.3f); Shake(9); g.cam.Kick(0, 5); g.HitStop(.05f); tRear = tJaw = 0; tLean = .5f; tCrouch = .6f; Puff(tx - 26, GY, 9, 300); Puff(tx + 26, GY, 9, 300); fx.Ring(tx, GY - 6, 10, 130, .35f, Palette.Moon);
        }
        IEnumerator Slam()
        {
            yield return SlamOnce(false); if (phase > 2) { yield return .28f; fistLock = false; yield return SlamOnce(true); }
            if (phase < 2) { tOpen = 1; tLean = -.4f; float X = fist.x; for (float t = 0; t < .85f; t += F) { fist.x = X + Sin(t * 40) * 3; yield return null; } tOpen = 0; fistLock = false; yield return .3f; }
            else
            {   // it drags the knot home along the floor: jump it
                yield return .15f; float f0 = fist.x, home = cx + facing * 84, D = Abs(home - f0); int d = home > f0 ? 1 : -1; Warn(Min(f0, home) - 22, GY - 38, D + 44, 38, .42f); tLean = -.5f; tele = .42f; yield return .42f; Sfx("whip"); var z = Hitbox(0, 0, 44, 36, 9); z.o.follow = () => new Vector2(fist.x, GY - 18); float T = Max(.2f, D / 900); for (float t = 0; t < T; t += F) { fist = new Vector2(f0 + d * D * t / T, GY - 17); if (Rnd() < .7f) Puff(fist.x, GY, 1, 150); yield return null; } z.dead = true; fistLock = false; tLean = 0; tOpen = 1; yield return .55f; tOpen = 0;
            }
            tCrouch = tLean = 0; fistRel = null; yield return .18f;
        }

        Shot Pin(float X, float Y, float VX, float VY, float grav, float stick) => Fire(X, Y, VX, VY, new Opt { art = "needle", r = 9, gravity = grav, stick = stick > 0, stickLife = stick, life = 4, pogo = "yes", noScale = true, color = "#d9dcf0" });
        IEnumerator Toss()
        {
            FacePlayer(); if (DistX() < 220) { tCrouch = 1; yield return .2f; tCrouch = 0; yield return LeapTo(cx - facing * 200, 90, .42f); FacePlayer(); }
            int n = phase > 1 ? 3 : 2; bool reel = phase > 1; tRear = .6f; tJaw = .4f; fistRel = new Vector2(-34, -126); holding = true; needleAng = 110; tele = .52f; Sfx("rustle"); var xs = new List<float>(); for (int i = 0; i < n; i++) xs.Add(Clx(bead.cx + (i - (n - 1) / 2f) * 165 + Rand(-15, 15), 10)); const float G = 1500, T = .74f; foreach (var X in xs) Warn(X - 14, GY - 74, 28, 74, .52f + T); yield return .52f;
            Sfx("throw", 1.4f); tRear = 0; fistRel = new Vector2(60, -76); holding = false; var live = new List<Shot>(); foreach (var X in xs) { var p = Loc(20, -84); live.Add(Pin(p.x, p.y, (X - p.x) / T, (GY - 9 - p.y) / T - G * T / 2, G, reel ? 3.4f : 1.7f)); yield return .06f; } yield return T; tJaw = 0;
            if (!reel) { tOpen = 1; fistRel = new Vector2(84, 50); yield return .95f; tOpen = 0; }
            else
            {   // still on their thread: it braces, then reels them all home along the floor
                fistRel = new Vector2(86, 48); tLean = -.3f; yield return .4f; float home = cx + facing * 70; live.RemoveAll(s => s.dead); foreach (var s in live) Warn(Min(s.cx, home) - 10, GY - 32, Abs(home - s.cx) + 20, 32, .5f); tele = .5f; tLean = -.7f; tCrouch = .6f; yield return .5f; Sfx("whip", 1.3f); float longest = 0;
                foreach (var s in live) { if (s.dead) continue; s.dead = true; float D = Abs(home - s.cx); int d = home > s.cx ? 1 : -1; float life = Max(.05f, D / 660); Fire(s.cx, GY - 15, d * 660, 0, new Opt { art = "needle", r = 9, life = life, pogo = "yes", pierce = true, ignoreWalls = true, noScale = true, color = "#d9dcf0" }); longest = Max(longest, life); } yield return longest; tLean = tCrouch = 0; tOpen = 1; yield return .6f; tOpen = 0;
            }
            fistRel = null; yield return .2f;
        }
        IEnumerator Bristle()
        {   // answers Bead sitting on its back
            tShrug = 1; tCrouch = 1; tJaw = .5f; tele = .46f; Sfx("rustle", 1.3f, 1.3f); Warn(cx - 105, y - 100, 210, 140, .46f); yield return .46f; tShrug = -.7f; tCrouch = 0; Sfx("burst", 1.4f); Shake(7); Hitbox(cx - 100, y - 98, 200, 134, .14f); fx.Spark(cx, y + 10, 26, Palette.Steel, 900, -1.57f, 1.5f, .2f, .35f); if (phase > 1) foreach (int s in new[] { -1, 1 }) Fire(cx + s * 30, y + 6, s * 165, -620, new Opt { gravity = 1300, r = 10, color = "#8f7cc4", noScale = true }); yield return .3f; tShrug = tJaw = 0; tOpen = 1; yield return .45f; tOpen = 0; yield return .12f;
        }
        IEnumerator Snare()
        {   // strands from the roof cut the room into lanes, and it follows up while you're boxed in
            FacePlayer(); tRear = tJaw = 1; fistRel = new Vector2(0, -166); tele = .6f; Sfx("screech"); var xs = new List<float>(); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { float X = bead.cx + s * (108 + k * 200) + Rand(-12, 12); if (X > L0 + 10 && X < L1 - 10 && Abs(X - cx) > 74) xs.Add(X); } var tops = new List<float>(); foreach (var X in xs) { float tp = room.CeilingAbove(X, GY - 60); tops.Add(tp); Warn(X - 13, tp, 26, GY - tp, .6f); } yield return .6f; Sfx("whip", 1.4f); Shake(5); tRear = 0; tJaw = .3f; fistRel = new Vector2(40, -60); float life = phase > 2 ? 3.7f : 3.1f;
            for (int i = 0; i < xs.Count; i++) { Hitbox(xs[i] - 8, tops[i], 16, GY - tops[i], life - .2f); var l = Art.Thread(g.actors, .12f, Art.Actor + 6); l.positionCount = 12; snags.Add(new Snag { l = l, x = xs[i], top = tops[i], life = life, max = life }); Puff(xs[i], tops[i] + 8, 3, 100); } yield return .42f; tJaw = 0; fistRel = null; Chain(DistX() < 320 ? "thrust" : "toss");
        }
        IEnumerator Rain()
        {   // hauls itself up to the roof; two waves of needles with a moving gap; falls exhausted
            FacePlayer(); float top = room.CeilingAbove(cx, y); tRear = 1; tJaw = .8f; fistRel = new Vector2(10, -156); tele = .5f; Sfx("rustle", 1.4f); yield return .5f; Sfx("whip"); fistLock = true; var f0 = fist; float ax = cx + facing * 10; for (float t = 0; t < .16f; t += F) { fist = Vector2.Lerp(f0, new Vector2(ax, top + 10), t / .16f); yield return null; } fist = new Vector2(ax, top + 10); Shake(4); Puff(ax, top + 6, 5, 120); hanging = noPhysics = true; yield return GlideTo(Clamp(ax - w / 2, L0, L1 - w), Max(top + 80, GY - 350), .5f); noPhysics = true; float gc = bead.cx;
            for (int q = 0; q < 2; q++)
            {
                const float gap = 146; gc = q == 0 ? gc + Rand(-120, 120) : gc + (Rnd() < .5f ? -1 : 1) * Rand(170, 230); gc = Clx(gc, 90); if (q == 1 && Abs(gc - bead.cx) > 300) gc = bead.cx + Mathf.Sign(gc - bead.cx) * 260; var xs = new List<float>(); for (float X = L0 + 10; X < L1 - 10; X += 68) if (X + 18 < gc - gap / 2 || X - 18 > gc + gap / 2) xs.Add(X + Rand(-5, 5)); tShrug = 1; tele = .95f; Sfx("charge"); foreach (var X in xs) { float tp = room.CeilingAbove(X, GY - 60); Warn(X - 14, tp, 28, GY - tp, .95f); } fx.Ring(gc, GY - 20, 60, 20, .9f, Palette.Moon); yield return .95f; tShrug = -.5f; Sfx("burst", 1.2f); Shake(7); foreach (var X in xs) Pin(X, room.CeilingAbove(X, GY - 60) + 40, 0, 320, 1700, .55f); yield return .72f; tShrug = 0;
            }
            tJaw = .6f; Warn(x - 10, GY - 52, w + 20, 52, .42f); yield return .42f; hanging = fistLock = false; yield return GlideTo(x, GY - h, .28f, "in"); noPhysics = false; vy = 0; Hitbox(x - 6, GY - 48, w + 12, 48, .1f); Sfx("slam", 1.5f, .85f); Shake(12); g.cam.Kick(0, 6); Puff(cx - 50, GY, 12, 320); Puff(cx + 50, GY, 12, 320); fistRel = new Vector2(80, 54); tCrouch = tOpen = 1; tJaw = .4f; yield return 1.75f; tCrouch = tOpen = tJaw = tRear = 0; fistRel = null; yield return .2f;
        }

        // ================================================================= the puppet
        readonly Vector3[] ap = new Vector3[16], th = new Vector3[12]; static readonly string[] Upper = { "n1", "n2", "n3", "n4", "ball", "shade", "tear", "heart.glow", "heart", "patch", "eyes.glow", "eye1", "eye2", "mouth" }; Vector2 fistShown;
        void Shift(string n, Vector2 by) { var t = rig[n]; if (t) t.localPosition += (Vector3)by; }
        protected override void Draw(float dt)
        {
            if (rig == null) return; if (mode == "dormant") rig.shut = true; float br = Sin(age * 2.2f) * .02f * (1 - heap), drop = heap * .7f + crouch * .3f - rear * .26f - (hanging ? .2f : 0); foreach (var n in Upper) Shift(n, new Vector2(-lean * .16f, -drop));
            float sqx = 1 + br + heap * .14f + crouch * .06f, sqy = 1 - br - heap * .26f - crouch * .1f + rear * .07f + shrug * .05f; foreach (var n in new[] { "ball", "shade" }) { var t = rig[n]; t.localScale = new Vector3(sqx, sqy, 1); } rig["ball"].localRotation = Quaternion.Euler(0, 0, spin * .5f * (facing < 0 ? 1 : -1));
            foreach (var n in new[] { "patch", "eyes.glow", "eye1", "eye2", "mouth" }) { Shift(n, new Vector2(-lean * .08f - rear * .05f, rear * .1f - heap * .06f)); } rig["patch"].localRotation = Quaternion.Euler(0, 0, lean * 5 + (torn > 1 ? -6 : 0) - rear * 4); var mo = rig["mouth"]; mo.localScale = new Vector3(.92f * (1 - jaw * .08f), .92f * (.24f + jaw * .95f), 1);
            for (int i = 1; i <= 4; i++) { var t = rig["n" + i]; t.localPosition += t.localRotation * Vector3.up * (shrug * .32f - heap * .3f); t.localRotation *= Quaternion.Euler(0, 0, Sin(age * 3 + i) * 1.5f + (tele > 0 ? Sin(age * 40 + i) * 2 : 0)); }
            float lit = mode == "dormant" ? 0 : (1 - heap) * (open > .5f ? .3f : tele > 0 ? 1 : .55f); rig.Sprite("eyes.glow").color = Color.white.A(lit); if (torn > 0) { var e = rig["eye2"]; e.localPosition += new Vector3(-.06f, -.5f + Sin(age * 2) * .04f); e.localRotation = Quaternion.Euler(0, 0, 40 + Sin(age * 2.4f) * 14); } foreach (var n in new[] { "tear", "heart", "heart.glow" }) rig.Sprite(n).enabled = torn > 1 || mode == "dying";
            // the arm
            var w0 = body.TransformPoint(new Vector3(-.95f - lean * .16f, 1.55f - drop + rear * .35f, 0)); fistShown = dt > 0 ? Vector2.Lerp(fistShown == default ? fist : fistShown, fist, U.Damp(45, dt)) : fist; Vector3 fw = U.W(fistShown.x, fistShown.y), mid = (w0 + fw) / 2; float L = (fw - w0).magnitude; mid += new Vector3(facing * .5f, Max(0, 3.4f - L) * .3f, 0); for (int i = 0; i < 16; i++) { float t = i / 15f; ap[i] = Vector3.Lerp(Vector3.Lerp(w0, mid, t), Vector3.Lerp(mid, fw, t), t); } arm.SetPositions(ap);
            fistPic.transform.position = fw; fistPic.transform.rotation = Quaternion.Euler(0, 0, fistShown.x * -2.2f); fistPic.transform.localScale = Vector3.one * .92f; fistPic.sharedMaterial = flashT > 0 ? Art.Flash : Art.Lit; pin.enabled = holding; if (holding) { pin.transform.position = fw; pin.transform.localScale = new Vector3(facing < 0 ? 1 : -1, 1, 1); pin.transform.rotation = Quaternion.Euler(0, 0, facing < 0 ? -needleAng : needleAng); }
            foreach (var s in snags) { float k = Mathf.Clamp01((s.max - s.life) * 9), y1 = Lerp(s.top, GY, k); for (int i = 0; i < 12; i++) { float t = i / 11f; th[i] = U.W(s.x + Sin(t * 9 + age * 30) * 5 * Sin(t * 3.14f) * (1 - k * .8f), Lerp(s.top - 20, y1, t)); } s.l.SetPositions(th); s.l.startColor = s.l.endColor = Color.white.A(Mathf.Clamp01(s.life * 5)); }
        }
    }
}
