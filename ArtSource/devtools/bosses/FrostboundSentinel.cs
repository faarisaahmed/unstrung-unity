using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Who guards the last warmth: a doll's-house stove in a helmet, frozen where it stood. Behind the ice and the shield is all the fire
    /// that is left in the Reliquary. First break the shell; then it fights with both hands, and the needle comes out of the fire red hot.
    [BossId("sentinel")]
    public class FrostboundSentinel : Boss
    {
        static readonly Color Rime = new Color(.85f, .96f, 1), Cold = new Color(.56f, .92f, 1), Ember = new Color(1, .7f, .35f), Steel_ = new Color(.9f, .95f, 1);

        // ================================================================= stances. Drawing units, y up, facing left (forward is -x), feet at 0
        /// lean and head in degrees, forward positive; needle angle 0 level ahead, 90 straight down, -90 straight up; h needle hand, s shield, ff/fb far and near foot.
        class Pose { public float lean, drop, hx, hy, ang, sx, sy, sr, ff, fb, head, up; public Pose(float lean, float drop, float hx, float hy, float ang, float ff = -.95f, float fb = .75f, float head = 0, float sx = -2.2f, float sy = 3.3f, float sr = 0, float up = 0) { this.lean = lean; this.drop = drop; this.hx = hx; this.hy = hy; this.ang = ang; this.ff = ff; this.fb = fb; this.head = head; this.sx = sx; this.sy = sy; this.sr = sr; this.up = up; } }
        static readonly Pose Guard1 = new Pose(3, .12f, 1.75f, 3.7f, -82), Guard2 = new Pose(8, .4f, .7f, 3.8f, -16, -1.35f, 1.15f, 2), Asleep = new Pose(15, 1.4f, 1.75f, 2.9f, -87, -.9f, 1.75f, 16, -2.05f, 3.12f, 3), Raise = new Pose(-6, 0, .7f, 7.5f, -78, -.9f, .9f, -8, -2.3f, 3.4f, -4), Plant = new Pose(12, .5f, -.7f, 2.95f, -90, -1.3f, 1.1f, 10, -2.5f, 3.25f, 4), Rest_ = new Pose(16, .75f, .9f, 2.75f, 25, -1.4f, 1.2f, 16, -2.6f, 3.1f, -15),
            BashBack = new Pose(-10, .55f, 2, 3.6f, -66, -.6f, 1.5f, -4, -1.25f, 3.35f, -7), BashGo = new Pose(20, .6f, 1.5f, 3.3f, -58, -2.2f, 1.6f, 4, -3.5f, 3.5f, 7), RimBack = new Pose(-6, .7f, 1.6f, 3.9f, -58, -1.2f, 1.2f, -14, -2.7f, 3.6f, -6), RimGo = new Pose(-2, 0, -.9f, 7.3f, -58, -1.2f, 1.2f, -20, -2.7f, 3.5f, -10),
            LungeBack = new Pose(12, 1.25f, 2.6f, 2.2f, 10, -.9f, 1.9f, 2, -1.9f, 3.45f, -4), LungeGo = new Pose(27, 1.3f, -1.4f, 2.2f, 11, -2.5f, 2.5f, -8, -2.6f, 3.5f, -10), Stuck = new Pose(24, 1.3f, -1.2f, 2.25f, 22, -2.3f, 2.2f, 12, -2.7f, 3.4f, -14), Skate = new Pose(24, 1.3f, -1.1f, 2.2f, 11, -2, 2.4f, -6), SweepLow = new Pose(16, 1.45f, .1f, 1.95f, 11, -1.9f, 1.9f, 6), RiseBack = new Pose(16, 1.1f, 1.5f, 2.3f, 20, -1.5f, 1.5f, 0), RiseGo = new Pose(-8, 0, -.5f, 7.1f, -112, -1.5f, 1.2f, -10),
            Crouch = new Pose(18, 1.45f, 1.2f, 2.6f, 20, -1.2f, 1.2f, 0), Hang_ = new Pose(10, 0, -.3f, 4.1f, 80, -.3f, 1, 10, -2, 3.8f, 0, 1), Buried = new Pose(16, .9f, -1.1f, 5.6f, 82, -1.3f, 1.4f, 14), Kneel = new Pose(17, 1.35f, -.6f, 2.95f, -90, -1, 1.8f, 14), Reel = new Pose(-13, .8f, 2.2f, 2.7f, 24, -.7f, 1.3f, -20, -1.2f, 3.4f, -20), Broken = new Pose(22, 1.5f, 1.2f, 2.1f, 14, -1.1f, 1.9f, 24), Walk_ = new Pose(6, .2f, 1.7f, 3.7f, -80, -1, .8f, 2, -2.3f, 3.35f, 1), Fallen = new Pose(24, 1.75f, -1.3f, 3.1f, -84, -1.15f, 2.1f, 30);
        Pose t = Asleep; readonly Pose p = new Pose(15, 1.4f, 1.75f, 2.9f, -87, -.9f, 1.75f, 16, -2.05f, 3.5f, 3); float quick = 12, strikeT, swing = 1, tSwing = 1, gait, gaitK; bool walking, spinning; void Take(Pose q, bool strike = false) { t = q; quick = strike ? 44 : 12; strikeT = strike ? .2f : 0; } void Ready_() => Take(armored ? Guard1 : Guard2);
        /// Drawn back (-1) or driven home (1), with the point exactly at aimY. The lower the mark, the deeper it crouches: the arm is only so long.
        Pose Aim(float drawn, float aimY) { bool back = drawn < 0; float low = Mathf.Clamp01((3.4f - aimY) / 2.6f), drop = .5f + .95f * low, hy = Max(aimY, 3.5f - drop), hx = back ? 2.4f : Mathf.Lerp(-1.6f, -.9f, low); return new Pose(back ? -5 + 12 * low : 19, drop, hx, hy, Mathf.Atan2(hy - aimY, 5.7f) * Mathf.Rad2Deg, back ? -.9f : -1.9f, back ? 1.6f : 1.8f, 0, back ? -1.9f : -2.5f, 3.2f - .3f * low, back ? 0 : -10); }

        // ================================================================= ice
        class Lance { public SpriteRenderer sr; public float x, y, ang, tx, ty, ta, snap = 9, age; } readonly List<Lance> lances = new List<Lance>(); class Glyph { public float x, t0, te, age = -1; public SpriteRenderer sigil, ice; } readonly List<Glyph> glyphs = new List<Glyph>(); class Pic { public Shot s; public Transform t; } readonly List<Pic> pics = new List<Pic>(); class Arc { public SpriteRenderer sr; public float t, a, sx, sy; } readonly List<Arc> arcs = new List<Arc>();
        static readonly int[] HaloN = { 5, 7, 9 }; readonly SpriteRenderer[] halo = new SpriteRenderer[9]; readonly float[] haloK = new float[9]; int spent; float regrow, clock, armor, armorMax, warmK, flare; bool armored = true, guard, breakDue, warmDue, inSet; int N => HaloN[Mathf.Min(2, phase - 1)]; UnityEngine.Rendering.Universal.Light2D lamp_;

        public FrostboundSentinel(Game g, Marker m) : base(g, m, new BossCfg { id = "sentinel", music = "boss_optional", w = 120, h = 262, stagger = 75, staggerWindow = 2.2f, staggerTime = 1.4f, glints = 320, introTime = 2.6f, phases = new[] { .62f, .35f }, warn = new Color(.82f, .96f, 1) })
        {
            if (dead) return; armor = armorMax = Mathf.Round(230 * (echo ? 1.45f : 1)); noStagger = true; trigger = new Box(arena.x + 32, arena.y + 288, arena.w - 64, arena.h - 288);   // you drop in from above, over its head
            if (rig == null) return; for (int i = 0; i < 9; i++) { halo[i] = Art.Put(g.actors, "shot/sentinel_lance", Art.Actor); halo[i].enabled = false; } for (int i = 0; i < 8; i++) { wool[i] = Art.Put(g.actors, "shot/sentinel_smoke", Art.Actor - 2); wool[i].enabled = false; } lamp_ = Art.Lamp(tr, new Color(1, .72f, .38f), .5f, 9, new Vector2(0, 4.6f)); Bind();
        }
        public override void Gone() { foreach (var s in halo) if (s) Kit.Kill(s.gameObject); foreach (var s in wool) if (s) Kit.Kill(s.gameObject); foreach (var l in lances) if (l.sr) Kit.Kill(l.sr.gameObject); foreach (var q in glyphs) { if (q.sigil) Kit.Kill(q.sigil.gameObject); if (q.ice) Kit.Kill(q.ice.gameObject); } foreach (var a in arcs) if (a.sr) Kit.Kill(a.sr.gameObject); lances.Clear(); glyphs.Clear(); arcs.Clear(); }
        const float F = 1 / 60f; float L0 => arena.x; float L1 => arena.x + arena.w; float Front(float W, float off = 0) => facing > 0 ? cx + off : cx - off - W; float Clx(float X, float pad = 10) => Clamp(X, L0 + pad, L1 - w - pad); Vector2 At(float ux, float uy) => new Vector2(cx - facing * ux * 32, y + h - uy * 32);
        void Chips(float X, float Y, int n, float sp = 300, float a = -1.57f, float spread = TAU) { fx.Bits(X, Y, n, Rime, sp, a, spread, .26f, .7f); fx.Spark(X, Y, n / 2, armored ? Cold : Ember, sp * 1.3f, a, spread); } void Snow(float X, int n, float sp = 230) { fx.Fluff(X, groundY - 4, n, Rime, sp, -1.57f, 2.4f, .3f, .6f); fx.Dust(X, groundY - 4, n / 2, Rime, sp, -1.57f, 2.4f, .8f); }
        void Swipe(string art, float X, float Y, float a, float sx, float sy) => arcs.Add(new Arc { sr = Art.Put(g.actors, "shot/sentinel_" + art, Art.Actor + 15, U.W(X, Y), 1, -a * Mathf.Rad2Deg, false), a = a, sx = sx, sy = sy }); float Fwd => facing > 0 ? 0 : PI;

        // ================================================================= life
        protected override void Idle(float dt) => t = Asleep;
        protected override void IntroUpdate(float dt, float T)
        {
            bool On(float q) => T >= q && T - dt < q; if (On(.35f)) { FacePlayer(); Take(Guard1); quick = 5; Sfx("crystalBreak", 1.2f); Sfx("iceCrack"); Shake(6, .8f); for (int i = 0; i < 5; i++) Chips(cx + Rand(-60, 60), y + Rand(60, 200), 6, 260); Snow(cx, 14, 260); }
            if (On(1.05f)) { guard = true; Sfx("land", 1.4f, .5f); Shake(5); Snow(cx - 40, 5); Snow(cx + 40, 5); } if (On(1.25f)) { Take(Raise); Sfx("bossRoar", 1.1f, .7f); var c = At(-.5f, 7.4f); fx.Ring(c.x, c.y, 20, 320, .8f, Ember); Shake(8, .7f); g.cam.Punch(1); } if (On(2)) { Take(Guard1, true); Sfx("clink", 1.4f, .6f); Sfx("slam", .9f); Shake(5); Snow(cx - facing * 50, 8); }
        }
        protected override void OnInterrupt()
        {
            foreach (var l in lances) Kit.Kill(l.sr.gameObject); lances.Clear(); guard = false; walking = false; tSwing = 1; spinning = false; noPhysics = false; tele = 0; if (y + h > groundY || y + h < groundY - 2) { y = Min(y, groundY - h); } vy = 0; noStagger = armored; foreach (var q in glyphs) if (q.age < 0) q.te = -1; Ready_(); if (mode == "fight") harmful = hittable = true;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; Take(Reel); Sfx("bossHit", 1.4f); Sfx("clink", 1.2f, .6f); g.SlowMo(.3f, .35f); Shake(7); var c = At(-.5f, 4.7f); fx.Spark(c.x, c.y, 26, Ember, 460); fx.Dust(c.x, c.y, 8, Palette.Ink, 160); if (y + h < groundY - 4) yield return GlideTo(x, groundY - h, .25f, "in"); noPhysics = false; yield return .25f; Take(Broken); yield return cfg.staggerTime - .25f; stunned = false; Ready_(); yield return .25f;
        }
        protected override bool Shielded(int dir) => armored && guard && dir != 0 && (bead.cx - cx) * facing > 0 && bead.cy > y + 62;
        public override void Hurt(float dmg, int dir, string src)
        {
            if (!hittable || mode != "fight") return; if (armored)
            { armor -= dmg; var c = At(Rand(-1.2f, 1), Rand(3.6f, 6.8f)); Chips(c.x, c.y, 7, 280); Sfx("glassHit", .7f); if (armor <= 0) breakDue = true; dmg *= .3f; }
            base.Hurt(dmg, dir, src);
        }
        protected override void OnPhase(int n) { if (n == 2 && armored) breakDue = true; if (n == 3) warmDue = true; }
        protected override void OnDeath() { OnInterrupt(); breakDue = warmDue = false; foreach (var q in glyphs) q.te = -1; if (armored) { armored = false; Drop(); } g.cam.focus = new Vector2(cx, groundY - 130); g.cam.focusZoom = .8f; } protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The watch is over", "The hearth was never meant to be kept. It was meant to be shared."); }

        IEnumerator Shatter()
        {   // the shell bursts, and the shield with it. Everything it was keeping is suddenly in the open
            inSet = true; noStagger = true; harmful = false; g.HitStop(.25f); Sfx("crystalBreak", 1.6f); Sfx("bossRoar", 1.2f, 1.1f); g.hud.Flash(new Color(.9f, .97f, 1, .85f), .6f); Shake(14, 1); g.SlowMo(.5f, .35f); g.cam.Punch(1); var c = At(0, 5); Chips(c.x, c.y, 50, 560); Chips(c.x, c.y, 24, 380); fx.Ring(c.x, c.y, 30, 320, .8f, Rime); Drop();
            armored = false; armor = 0; phase = Max2(phase, 2); spent = N; regrow = -9; Take(Broken); harmful = false; if (bead.m.grounded && DistX() < 120) bead.Knock(DirTo() * 380, .15f); yield return 1.9f; Take(Reel); yield return .3f; harmful = true; FacePlayer(); Take(Raise); warmK = 1; Sfx("bossRoar", 1.3f, .8f); Shake(8, .6f); spent = 0; regrow = 0; var q = At(-.5f, 4.7f); fx.Ring(q.x, q.y, 20, 300, .8f, Ember); fx.Spark(q.x, q.y, 40, Ember, 520); yield return .6f; noStagger = false; inSet = false; Ready_(); yield return .3f;
        }
        void Drop() { foreach (var n in new[] { "shell", "paulice", "paulfice", "helmice", "spearice", "shield" }) { var s = rig?.Sprite(n); if (s) fx.Scrap(s, -facing * (n == "shield" ? -1 : 1)); } }
        static int Max2(int a, int b) => a > b ? a : b;
        IEnumerator LastWarmth()
        {   // it puts the needle into its own fire
            inSet = true; noStagger = true; FacePlayer(); Take(new Pose(10, .6f, 3, 4.6f, 4, -1.2f, 1.2f, 18)); tele = 1; Sfx("charge", 1.2f, .7f); yield return .6f; hot = true; Take(Raise, true); Sfx("explode", .8f); Sfx("bossRoar", 1.4f, .75f); Shake(10, 1); g.hud.Flash(new Color(1, .75f, .45f, .4f), .5f); g.SlowMo(.3f, .4f); g.cam.Punch(1); speedMul *= 1.1f; warmK = 1; var c = At(-.5f, 4.7f); fx.Ring(c.x, c.y, 20, 400, .9f, Ember); fx.Spark(c.x, c.y, 50, Ember, 600); fx.Bits(c.x, c.y, 16, Ember, 420); yield return .7f; noStagger = false; inSet = false; Ready_(); yield return .3f;
        }
        bool hot;

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; clock += dt; if (mode == "dying") { t = dieT < .7f ? Reel : Fallen; } if ((strikeT -= dt) <= 0 && quick > 12) quick = 12; float k = U.Damp(quick, dt); void E(ref float v, float to) => v += (to - v) * k; E(ref p.lean, t.lean); E(ref p.drop, t.drop); E(ref p.hx, t.hx); E(ref p.hy, t.hy); E(ref p.ang, t.ang); E(ref p.sx, t.sx); E(ref p.sy, t.sy); E(ref p.sr, t.sr); E(ref p.ff, t.ff); E(ref p.fb, t.fb); E(ref p.head, t.head); E(ref p.up, t.up); swing = Mathf.MoveTowards(swing, tSwing, dt * (spinning ? 15 : 9)); gaitK = Mathf.MoveTowards(gaitK, walking ? 1 : 0, dt * 6); flare = Mathf.Lerp(flare, armored ? .3f : hot ? 1 : .7f, U.Damp(3, dt)); warmK = Mathf.MoveTowards(warmK, 0, dt * .8f);
            if (spent > 0 && lances.Count == 0) { regrow += dt; if (regrow > 1.1f) { spent--; regrow = .6f; } } for (int i = 0; i < 9; i++) { bool on = i >= spent && i < N && mode is "fight" or "intro" && !(mode == "intro" && introT < .8f); haloK[i] = Mathf.MoveTowards(haloK[i], on && i >= spent && i < N ? 1 : 0, dt * (on ? 4 : 12)); }
            foreach (var l in lances) { float s = U.Damp(l.snap, dt); l.age += dt; l.x += (l.tx - l.x) * s; l.y += (l.ty - l.y) * s; l.ang += Mathf.DeltaAngle(l.ang * Mathf.Rad2Deg, l.ta * Mathf.Rad2Deg) * Mathf.Deg2Rad * Min(1, dt * 12); }
            for (int i = glyphs.Count - 1; i >= 0; i--)
            {
                var q = glyphs[i]; if (q.age < 0 && clock >= q.te) { if (mode != "fight" || q.te < 0) { Kill(q); glyphs.RemoveAt(i); continue; } q.age = 0; Zone(q.x - 38, groundY - 180, 76, 180, .45f); Sfx("crystalBreak", .7f); Chips(q.x, groundY - 10, 8, 340, -1.57f, 1.2f); } if (q.age >= 0 && (q.age += dt) > .6f) { Chips(q.x, groundY - 80, 6, 220); Kill(q); glyphs.RemoveAt(i); continue; }
                float u = Mathf.Clamp01((clock - q.t0) / Max(.01f, q.te - q.t0)); { float z = .55f + .3f * u; q.sigil.transform.localScale = new Vector3(z, z * 1.35f, 1); } q.sigil.color = new Color(.22f, .6f, .9f).A(q.age < 0 ? .5f + .5f * u : Mathf.Clamp01(1 - q.age * 3)); float g_ = q.age < 0 ? .05f * u : Mathf.Clamp01(q.age / .08f) * (1 + .1f * Max(0, 1 - q.age / .18f)) * Mathf.Clamp01((.6f - q.age) / .14f); q.ice.transform.localScale = new Vector3(.82f, .92f * g_, 1);
            }
            arcs.RemoveAll(a => { a.t += dt; float f = a.t / .2f; if (f >= 1) { Kit.Kill(a.sr.gameObject); return true; } a.sr.transform.localScale = new Vector3(a.sx * (1 - f * .3f), a.sy * (.85f + f * .25f), 1); a.sr.color = Color.white.A(Mathf.Clamp01((1 - f) * 2.2f)); return false; }); pics.RemoveAll(q => q.s.dead);
        }
        void Kill(Glyph q) { Kit.Kill(q.sigil.gameObject); Kit.Kill(q.ice.gameObject); }
        // ---- the chimney
        readonly SpriteRenderer[] wool = new SpriteRenderer[8]; readonly Vector4[] puff = new Vector4[8]; int nextPuff; float puffIn; Vector2 Flue() { if (pipe == null) return At(2.1f, 9.6f); var q = pipe.t.TransformPoint(new Vector3(1.4f, 1.65f)); return new Vector2(q.x * 32, -q.y * 32); }
        void Smoke(float dt)
        {
            bool lit = mode is "fight" or "intro" && !(mode == "intro" && introT < 1); if (lit && (puffIn -= dt) <= 0) { puffIn = armored ? .55f : hot ? .16f : .24f; var c = Flue(); puff[nextPuff] = new Vector4(c.x, c.y, 1, Rand(0, 360)); nextPuff = (nextPuff + 1) % 8; }
            for (int i = 0; i < 8; i++) { var q = puff[i]; var s = wool[i]; if (!s) continue; s.enabled = q.z > 0; if (q.z <= 0) continue; q.z -= dt * (armored ? .8f : .72f); q.x += (-facing * 26 + Sin(age * 3 + i) * 14) * dt; q.y -= (44 + 50 * q.z) * dt; puff[i] = q; float g_ = 1 - q.z; s.transform.localPosition = U.W(q.x, q.y); s.transform.localRotation = Quaternion.Euler(0, 0, q.w + g_ * 70 * -facing); s.transform.localScale = Vector3.one * (.42f + .72f * g_); s.color = (armored ? new Color(.86f, .95f, 1) : new Color(.42f, .37f, .5f)).A(Mathf.Clamp01(q.z * 1.6f) * (armored ? .5f : .85f)); }
        }
        protected override void Think(float dt)
        {
            if (breakDue) { breakDue = false; Interrupt(Shatter()); } else if (warmDue && !inSet) { warmDue = false; Interrupt(LastWarmth()); Chain("nova"); }
            var c = Flue(); if (!armored) { if (Rnd() < dt * (hot ? 20 : 7)) { var q = Rnd() < .5f ? c : At(-.5f, 4.6f); fx.Spark(q.x, q.y, 1, Ember, 110, -1.57f, 1.4f, .11f, .8f); } }
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = !armored; yield return new Attack("bash", Bash, d < 240 ? 3.2f : .4f, () => armored); yield return new Attack("advance", Advance, d > 260 ? 1.6f : .3f, () => armored); yield return new Attack("thrust", Thrusts, d < 330 ? 3 : .8f); yield return new Attack("phalanx", Phalanx, d > 260 ? 2.6f : 1.6f); yield return new Attack("glyphs", Glyphs, 1.8f);
            yield return new Attack("lunge", GlacierLunge, d > 220 ? 2.4f : 1.2f, () => P2); yield return new Attack("plunge", Plunge, 2, () => P2); yield return new Attack("cage", Cage, 2, () => phase > 2); yield return new Attack("nova", Nova, 1.3f, () => phase > 2);
        }
        /// The shield sinks and it blows: this is when to hit it.
        IEnumerator Open(float T, Pose q = null) { guard = false; Take(q ?? Rest_); yield return T; Ready_(); guard = armored; } void GuardUp() { guard = armored; Ready_(); }
        IEnumerator Advance()
        {
            FacePlayer(); GuardUp(); Take(Walk_); walking = true; float T = Rand(.9f, 1.3f), last = gait; for (float s = 0; s < T; s += F) { FacePlayer(); walking = DistX() > 150; if (walking) { float v = 120 * speedMul / 60; x = Clx(x + facing * v); gait += v / 32 * PI / 1.5f; } if ((int)(gait / PI) != (int)(last / PI)) { Shake(3, .08f); Sfx("land", 1.1f, .55f); Snow(cx + facing * 34, 3, 160); } last = gait; yield return null; } walking = false; Ready_(); if (DistX() < 240) Chain("bash"); yield return .15f;
        }
        IEnumerator Bash()
        {   // a shove behind the shield. If you go over it, the needle comes up over the rim
            FacePlayer(); GuardUp(); Take(BashBack); tele = .5f; Sfx("charge"); const float reach = 150; Warn(Front(reach + 110, 40), groundY - 190, reach + 110, 190, .52f); yield return .5f; Take(BashGo, true); Sfx("slam", 1.2f); Sfx("whip", .7f, .7f); for (float s = 0; s < .16f; s += F) { x = Clamp(x + facing * reach / .16f / 60, L0 + 6, L1 - w - 6); hits.Add(new Box(Front(110, 40), groundY - 190, 110, 186)); if (Rnd() < .6f) Snow(cx, 2, 160); yield return null; }
            Shake(6, .25f); g.cam.Kick(facing * 5, 0); var c = At(-4.4f, 3.7f); Chips(c.x, c.y, 14, 320); fx.Ring(c.x, c.y, 10, 90, .3f, Rime);
            if (bead.cy < groundY - 120 && DistX() < 260) { FacePlayer(); Take(RimBack); tele = .38f; Sfx("rustle"); float X = Front(170, 10); Warn(X, groundY - 400, 170, 200, .38f); yield return .38f; Take(RimGo, true); Sfx("thrust", 1.2f); Zone(X, groundY - 400, 170, 200, .14f); Swipe("thrust", cx + facing * 40, groundY - 215, -1.57f + facing * .57f, 1.15f, 1.2f); yield return .28f; }
            yield return Open(.95f); yield return .2f;
        }
        IEnumerator Thrusts()
        {   // two at your height, then a long low one you must jump, and the point sticks
            FacePlayer(); GuardUp(); float T = armored ? .44f : .36f; for (int i = 0; i < 2; i++)
            {
                FacePlayer(); float py = Clamp(bead.cy, groundY - 230, groundY - 18), ay = (groundY - py) / 32; Take(Aim(-1, ay)); tele = T; Sfx("rustle"); WarnLine(cx + facing * 40, py, cx + facing * 300, py, 34, T); yield return T; Take(Aim(1, ay), true); Sfx("thrust", 1.2f, 1 + i * .08f); yield return Lunge(facing, 24, .06f); Zone(Front(262, 40), py - 17, 262, 34, .13f); Swipe("thrust", cx + facing * 110, py, Fwd, 1.12f, .9f); fx.Spark(cx + facing * 290, py, 6, Steel_, 400, Fwd, .8f); yield return i > 0 ? .14f : .2f;
            }
            if (!armored)
            {   // round the ankles, both sides
                FacePlayer(); Take(SweepLow); tele = .42f; Sfx("rustle", 1.2f); Warn(cx - 240, groundY - 50, 480, 50, .42f); yield return .3f; spinning = true; tSwing = -1; yield return .12f; tSwing = 1; Sfx("slash", 1.3f); Zone(cx - 240, groundY - 50, 480, 50, .16f); Swipe("thrust", cx, groundY - 26, 0, 1.4f, .8f); Swipe("thrust", cx, groundY - 26, PI, 1.4f, .8f); Snow(cx - 150, 6); Snow(cx + 150, 6); yield return .26f; spinning = false;
            }
            FacePlayer(); Take(LungeBack); tele = .7f; Sfx("charge"); float dist = armored ? 150 : 210, end = Clamp(cx + facing * dist, L0 + w / 2 + 6, L1 - w / 2 - 6), a = cx, b = end + facing * 275; Warn(Min(a, b), groundY - 70, Abs(b - a), 70, .7f); yield return .7f; Take(LungeGo, true); Sfx("thrust", 1.4f, .85f); Sfx("dash", .8f); Swipe("thrust", cx + facing * 60, groundY - 40, Fwd, 1.5f, 1.1f);
            for (float s = 0; s < .18f; s += F) { x = Clamp(x + facing * dist / .18f / 60, L0 + 6, L1 - w - 6); quick = 44; hits.Add(new Box(Front(250, 25), groundY - 70, 250, 70)); Snow(cx - facing * 40, 1, 150); yield return null; }
            Shake(5); Sfx("clink", 1.2f, .7f); Take(Stuck); Chips(cx + facing * 240, groundY - 8, 12, 260, -1.57f, 1.8f); yield return Open(.95f, Stuck); yield return .15f;
        }

        // ---- the phalanx: lances leave the halo and form up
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
        IEnumerator Phalanx()
        {
            FacePlayer(); GuardUp(); Take(Raise); tele = .5f; Sfx("rustle"); Sfx("bell", .5f, 1.6f); string a = Pick("column", "rank"), b = phase > 1 ? Pick("pincer", "column", "rank") : null; if (b == a) b = "pincer"; yield return .3f; foreach (var k in new[] { a, b }) { if (k == null) continue; guard = false; Take(Raise); yield return k == "column" ? Column() : k == "rank" ? Rank() : Pincer(); yield return .25f; } yield return Open(.75f);
        }
        IEnumerator Column()
        {   // a rank and file with a gap in it, straight across the hall. These can be Bonked back
            int f = DirTo(); facing = f; const int n = 7; int gap = phase > 1 ? Pick(0, 2, 3) : Pick(0, 2); var L = Detach(n - 2); float X = cx + f * 120, end = f > 0 ? L1 : L0; int k = 0; for (int i = 0; i < n; i++) { if (i == gap || i == gap + 1) continue; var l = L[k++]; l.tx = X; l.ty = groundY - 22 - i * 42; l.ta = f > 0 ? 0 : PI; l.snap = 8; WarnLine(X, l.ty, end, l.ty, 18, .95f); } Sfx("crystalBreak", .5f); yield return .95f; Take(new Pose(14, .3f, -1.6f, 5.6f, 0, -1.5f, 1.2f), true); Sfx("throw", 1.3f); Shake(3); foreach (var l in L) Launch(l, 560, 3.4f, true, false);
        }
        IEnumerator Rank()
        {   // over your head, points down
            const int n = 12; float px_ = bead.cx, mid = (n - 1) / 2f + (int)Rand(-1.5f, 1.5f), Y = Max(arena.y + 60, groundY - 400); var xs = new List<float>(); for (int i = 0; i < n; i++) { if (Abs(i - mid) < 1) continue; float X = px_ + (i - (n - 1) / 2f) * 74; if (X > L0 + 16 && X < L1 - 16) xs.Add(X); } var L = Detach(xs.Count); for (int i = 0; i < xs.Count; i++) { L[i].tx = xs[i]; L[i].ty = Y; L[i].ta = PI / 2; L[i].snap = 7; Warn(xs[i] - 15, Y, 30, groundY - Y, 1.1f); } Sfx("crystalBreak", .5f); yield return 1.05f; Take(Plant, true); Sfx("throw", 1.3f); foreach (var l in L) Launch(l, 1100, (groundY - 30 - l.y) / 1100); yield return .35f; Shake(4); Sfx("glassHit", .8f);
        }
        /// How far a lance flies before it meets the floor.
        float Run_(float Y, float a, float most) => Sin(a) > .05f ? Clamp((groundY - 4 - Y) / Sin(a), 60, most) : most;
        IEnumerator Pincer()
        {   // a half ring about you, that fires one after another at where you stood
            float X = bead.cx, Y = bead.cy; const int n = 10; int g0 = (int)(Rnd() * n); var L = Detach(n - 2); int k = 0; for (int i = 0; i < n; i++) { if (i == g0 || i == (g0 + 1) % n) continue; float a = PI + i / (float)n * PI + .15f, lx = Clamp(X + Cos(a) * 270, L0 + 20, L1 - 20), ly = Min(groundY - 40, Y + Sin(a) * 270), ta = Atan2(Y - ly, X - lx); var l = L[k]; l.tx = lx; l.ty = ly; l.ta = ta; l.snap = 8; float D = Run_(ly, ta, 420); WarnLine(lx, ly, lx + Cos(ta) * D, ly + Sin(ta) * D, 18, .85f + k * .07f); k++; } Sfx("crystalBreak", .5f); yield return .85f; Take(Plant, true); foreach (var l in L) { Launch(l, 760, Run_(l.y, l.ang, 470) / 760); Sfx("throw", .7f, 1.2f); yield return .07f; }
        }
        void Sigil(float X, float te) { glyphs.Add(new Glyph { x = X, t0 = clock, te = te, sigil = Art.Put(g.actors, "shot/sentinel_sigil", Art.Actor + 12, U.W(X, groundY - 4), 1, 0, false), ice = Art.Put(g.actors, "shot/sentinel_pillar", Art.Actor + 13, U.W(X, groundY + 2)) }); glyphs[glyphs.Count - 1].ice.transform.localScale = new Vector3(.8f, 0, 1); Warn(X - 38, groundY - 180, 76, 180, (te - clock) * speedMul); }
        IEnumerator Glyphs()
        {   // the needle's butt comes down, and frost flowers open round you
            FacePlayer(); GuardUp(); Take(Raise); tele = .55f; Sfx("rustle"); yield return .5f; Take(Plant, true); yield return .06f; Sfx("slam", 1.3f); Shake(5); Snow(cx + facing * 22, 10); fx.Ring(cx + facing * 22, groundY - 6, 10, 150, .4f, Rime); int waves = armored ? 1 : 2, n = armored ? 3 : 4; const float gap = 170; float X0 = bead.cx; for (int q = 0; q < waves; q++) { float off = q > 0 ? gap / 2 : 0; for (int i = 0; i < n + q; i++) Sigil(Clamp(X0 + off + (i - (n + q - 1) / 2f) * gap, L0 + 40, L1 - 40), clock + .9f + i * .05f); Sfx("warn"); yield return .85f; } yield return .3f; yield return Open(.75f);
        }
        IEnumerator GlacierLunge()
        {   // skates to a point past you, then the needle comes up
            FacePlayer(); int f = facing; float end = Clx(bead.cx + f * 160 - w / 2); if ((end - x) * f < 0) end = x; Take(LungeBack); tele = .6f; Sfx("charge"); float a = cx, b = end + w / 2 + f * 235; Warn(Min(a, b), groundY - 66, Abs(b - a), 66, .62f); yield return .6f; Take(Skate, true); Sfx("thrust", 1.3f); Sfx("dash"); float sp = 980 * speedMul; while (true) { x += f * sp / 60; hits.Add(new Box(Front(210, 20), groundY - 66, 210, 66)); Snow(cx - f * 30, 2, 200); if ((x - end) * f >= 0) { x = end; break; } yield return null; }
            FacePlayer(); Take(RiseBack); tele = .34f; Sfx("rustle"); float X = Front(200, 10); Warn(X, groundY - 330, 200, 300, .36f); yield return .36f; Take(RiseGo, true); Sfx("slash", 1.4f); Zone(X, groundY - 330, 200, 300, .14f); Swipe("arc", cx + facing * 205, groundY - 190, Fwd - facing * .2f, 1.35f, 1.8f); Shake(4); fx.Spark(cx + facing * 120, groundY - 240, 14, Ember, 420, -1.57f, 1.4f); yield return .3f; if (DistX() < 260 && Rnd() < .6f) { yield return .1f; Chain("thrust"); yield break; } yield return Open(.8f);
        }
        IEnumerator Plunge()
        {   // up to the vault, a pause to choose, and down on the point
            FacePlayer(); Take(Crouch); tele = .45f; Sfx("charge"); yield return .45f; Take(Hang_); quick = 20; Sfx("leap", 1.3f); Snow(cx, 14, 300); noPhysics = true; float top = Max(arena.y + 60, groundY - h - 190), hx = Clamp(bead.cx + Rand(-200, 200), L0 + 140, L1 - 140); yield return GlideTo(hx - w / 2, top, .42f, "out"); noPhysics = true; float tx = bead.cx; var ln = WarnLine(cx, y + h, cx, groundY, 90, .8f); tele = .7f;
            for (float s = 0; s < .8f / speedMul; s += F) { if (s < .5f) tx = Clamp(bead.cx, L0 + w / 2 + 10, L1 - w / 2 - 10); if (Abs(tx - cx) > 14) facing = tx < cx ? -1 : 1; y = top + Sin(s * 9) * 3; ln.a = new Vector2(cx, y + h + 20); ln.b = new Vector2(tx, groundY); yield return null; }
            Sfx("thrust", 1.4f); float d = Hypot(tx - cx, groundY - h - y); yield return GlideTo(tx - w / 2, groundY - h, d / 1500, "in"); noPhysics = false; vy = 0; Take(Buried, true); Sfx("slam", 1.5f); Sfx("crystalBreak"); Shake(11, .45f); g.HitStop(.05f); g.cam.Kick(0, 7); Squash(1.12f, .86f); Zone(cx - 70, groundY - 60, 140, 60, .14f); Chips(cx + facing * 40, groundY - 8, 20, 380, -1.57f, 1.8f); Snow(cx - 40, 10, 300); Snow(cx + 40, 10, 300);
            foreach (int s in new[] { -1, 1 }) { float X = cx + s * 140; if (X > L0 + 40 && X < L1 - 40) Sigil(X, clock + .55f); } yield return Open(1.2f, Buried); Sfx("rustle"); yield return .2f;
        }
        IEnumerator Cage()
        {   // fifteen lances about you, closing. One way out
            FacePlayer(); if (DistX() < 260) { int f = facing; float to = Clx(bead.cx - f * 330 - w / 2); if (Abs(to + w / 2 - bead.cx) < 200) to = Clx(bead.cx + f * 330 - w / 2); harmful = false; Take(Skate); Sfx("dash"); Snow(cx, 8); yield return GlideTo(to, y, .4f); harmful = true; FacePlayer(); }   // never on top of you when it shuts
            Take(Raise); tele = .6f; Sfx("rustle"); Sfx("howl", .6f, 1.3f); const int n = 15; float ga = Pick(-PI / 2, -PI * .22f, -PI * .78f); var L = Detach(n); var marks = new Fx.LineWarning[n]; for (int i = 0; i < n; i++) marks[i] = WarnLine(L[i].x, L[i].y, L[i].x, L[i].y, 14, 1.25f * speedMul); float X = bead.cx, Y = bead.cy;
            for (float s = 0; s < 1.25f; s += F) { if (s < .8f) { X += (bead.cx - X) * .12f; Y += (Min(bead.cy, groundY - 60) - Y) * .12f; } float R = 270 - 130 * Min(1, s); for (int i = 0; i < n; i++) { var l = L[i]; float a = ga + (i + 1) / (n + 1f) * TAU; l.tx = X + Cos(a) * R; l.ty = Min(groundY - 14, Y + Sin(a) * R); l.ta = Atan2(Y - l.ty, X - l.tx); l.snap = 14; float d = Run_(l.ty, l.ta, Hypot(X - l.tx, Y - l.ty) + 60); marks[i].a = new Vector2(l.tx, l.ty); marks[i].b = new Vector2(l.tx + Cos(l.ta) * d, l.ty + Sin(l.ta) * d); if (s > .5f) hits.Add(new Box(l.x - 13, l.y - 13, 26, 26)); } yield return null; }
            Take(Plant, true); Sfx("crystalBreak", 1.2f); Shake(5); foreach (var l in L) Launch(l, 900, Run_(l.y, l.ang, Hypot(X - l.x, Y - l.y) + 60) / 900); yield return Open(.85f);
        }
        IEnumerator Nova()
        {   // on one knee with the door open: three rings, each with a way through near you
            FacePlayer(); noStagger = true; Take(Kneel); tele = .8f; Sfx("charge"); yield return .6f; Sfx("bossRoar", .9f, .8f); Shake(8, .6f); const int n = 28; float[] hs = { 30, 130, 70 };
            for (int ring = 0; ring < 3; ring++)
            {
                var c = At(-.3f, 3.9f); float ga = Atan2(groundY - hs[ring] - Rand(0, 30) - c.y, bead.cx + Rand(-60, 60) - c.x); var an = new List<float>(); for (int i = 1; i <= n - 2; i++) { float a = ga + (i + .5f) / n * TAU; if (Sin(a) > .2f && c.y + Sin(a) * 60 > groundY - 20) continue; an.Add(a); } var L = Detach(an.Count); for (int i = 0; i < an.Count; i++) { var l = L[i]; float a = an[i]; l.tx = c.x + Cos(a) * 90; l.ty = c.y + Sin(a) * 90; l.ta = a; l.snap = 10; float D = Sin(a) > .05f ? Min(700, (groundY - c.y) / Sin(a)) : 700; if (D > 100) WarnLine(l.tx, l.ty, c.x + Cos(a) * D, c.y + Sin(a) * D, 14, .85f); }
                warmK = 1; yield return .85f; Sfx("crystalBreak"); Shake(4); foreach (var l in L) Launch(l, 420, Sin(l.ang) > .05f ? Max(.1f, (groundY - 6 - l.y) / Sin(l.ang) / 420) : 2.2f, false, true, 11); fx.Ring(c.x, c.y, 20, 180, .4f, Ember); yield return .55f;
            }
            noStagger = false; yield return Open(1.6f, Broken); yield return .2f;
        }

        // ================================================================= boxes
        protected override Box BodyBox() { float k = p.drop * 26; return new Box(x + 24, y + 26 + k, w - 48, h - 26 - k); }
        public override IEnumerable<Box> HurtBoxes() { if (hittable) yield return new Box(x + 8, y + 10 + p.drop * 26, w - 16, h - 10 - p.drop * 26); } public override IEnumerable<Box> HitBoxes() { if (stunned) yield break; yield return BodyBox(); foreach (var q in hits) yield return q; }

        // ================================================================= the puppet
        class Bit { public Transform t; public SpriteRenderer sr; public Vector2 at; } Bit cloak, auf, alf, paulf, paulfice, tuf, tlf, ftf, tu, tl, ft, torso, fire0, fire1, grate, ember, shell, crack1, crack2, skirt, pipe, helm, eyes, helmice, shield, spear, spearice, spearhot, au, al, paul, paulice; Bit[] upper, face, icy; float sway, ox; const float WaistY = 3.28f;
        void Bind()
        {
            var j = Rig.Raw("boss/sentinel"); Bit B(string n) { var q = rig[n]; if (!q) return new Bit { t = Kit.Node("gone", rig.root), sr = null }; var b = new Bit { t = q, sr = q.GetComponent<SpriteRenderer>() }; foreach (var e in j.List) if (e.S("art") == "boss/sentinel." + n) b.at = new Vector2(e.F("x"), e.F("y")); return b; }
            cloak = B("cloak"); auf = B("auf"); alf = B("alf"); paulf = B("paulf"); paulfice = B("paulfice"); tuf = B("tuf"); tlf = B("tlf"); tu = B("tu"); tl = B("tl"); ft = B("ft"); ftf = B("ftf"); torso = B("torso"); fire0 = B("fire0.flame"); fire1 = B("fire1.flame"); grate = B("grate"); ember = B("ember.glow"); shell = B("shell"); crack1 = B("crack1"); crack2 = B("crack2"); skirt = B("skirt"); pipe = B("pipe"); helm = B("helm"); eyes = B("eyes.glow"); helmice = B("helmice"); shield = B("shield"); spear = B("spear"); spearice = B("spearice"); spearhot = B("spearhot.glow"); au = B("au"); al = B("al"); paul = B("paul"); paulice = B("paulice");
            upper = new[] { torso, fire0, fire1, grate, ember, shell, crack1, crack2, paulf, paulfice, paul, paulice }; face = new[] { pipe, helm, eyes, helmice }; icy = new[] { shell, paulice, paulfice, helmice, spearice, shield };
        }
        static Vector2 Rot(float deg, Vector2 v) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        static void Set(Bit b, Vector2 pos, float r) { b.t.localPosition = pos; b.t.localRotation = Quaternion.Euler(0, 0, r); }
        /// Two bones from a to b; returns where the end really got to.
        static Vector2 Limb(Bit u, Bit l, Vector2 a, Vector2 b, float A, float C, float bend) { var d = b - a; float D = Clamp(d.magnitude, .5f, A + C - .01f); b = a + d.normalized * D; float t0 = Atan2(d.x, -d.y) + bend * Mathf.Acos(Clamp((A * A + D * D - C * C) / (2 * A * D), -1, 1)); var k = a + new Vector2(Sin(t0), -Cos(t0)) * A; var e = b - k; Set(u, a, t0 * Mathf.Rad2Deg); Set(l, k, Atan2(e.x, -e.y) * Mathf.Rad2Deg); return b; }
        protected override void Draw(float dt)
        {
            if (rig == null || upper == null) return; sway = Mathf.Lerp(sway, Clamp((x - ox) / Max(dt, .001f) * facing * .04f, -30, 30), U.Damp(8, dt)); ox = x; bool sleep = mode == "dormant"; float br = Sin(age * 1.6f) * .035f, shake = tele > 0 ? Sin(age * 50) * .025f : 0; var baseAt = new Vector2(shake, WaistY - p.drop + br + Abs(Sin(gait)) * .1f * gaitK); float lean = p.lean; Vector2 Up(Vector2 q) => baseAt + Rot(lean, q - new Vector2(0, WaistY));
            foreach (var b in upper) Set(b, Up(b.at), lean); Set(skirt, Up(skirt.at), lean * .5f + Sin(age * 1.9f) * .8f - sway * .15f); var neck = Up(new Vector2(-.156f, 6.406f)); float hr = lean * .55f + p.head + Sin(age * 1.6f) * .8f; foreach (var b in face) Set(b, neck + Rot(hr, b.at - new Vector2(-.156f, 6.406f)), hr + (b == pipe ? Sin(age * 2.3f) * 1.2f : 0)); Set(cloak, Up(cloak.at), lean * .35f + Sin(age * 1.3f) * 1.6f - sway * .55f + p.up * 24); cloak.t.localScale = new Vector3(1 + Abs(sway) * .008f + p.up * .15f, 1 - p.drop * .11f - p.up * .1f, 1);
            // legs
            float st = Cos(gait) * .75f * gaitK, up0 = Max(0, Sin(gait)) * .4f * gaitK, up1 = Max(0, -Sin(gait)) * .4f * gaitK; var hip = new Vector2(baseAt.x, baseAt.y - WaistY); Set(ftf, Limb(tuf, tlf, tuf.at + hip, new Vector2(p.ff + st, .5f + up0 + p.up * .5f), 1.5625f, 1.172f, -1), p.up * 32 - up0 * 24); Set(ft, Limb(tu, tl, tu.at + hip, new Vector2(p.fb - st, .5f + up1 + p.up * .95f), 1.5625f, 1.172f, -1), p.up * 38 - up1 * 24);
            // arms and what they hold
            var hand = Limb(au, al, Up(new Vector2(1.09f, 6.17f)), new Vector2(p.hx, p.hy + br), 1.406f, 1.6f, 1); float sw = Abs(swing) < .12f ? .12f * (swing < 0 ? -1 : 1) : swing; foreach (var b in new[] { spear, spearice, spearhot }) { Set(b, hand, p.ang); b.t.localScale = new Vector3(sw, 1, 1); }
            var sh = Up(new Vector2(-1.02f, 6.17f)); if (armored) { var sp_ = Limb(auf, alf, sh, new Vector2(p.sx, p.sy), 1.406f, 1.6f, -1); Set(shield, sp_, p.sr + Sin(age * 1.6f) * .5f); shield.t.localScale = new Vector3(.86f, .86f, 1); } else { var d = Rot(p.ang, Vector2.left) * sw; float reach = 1.7f; if (((hand + d * reach) - sh).magnitude > 3) reach = -.75f; Limb(auf, alf, sh, hand + d * reach, 1.406f, 1.6f, -1); }
            // what is left of the ice, and how the fire is doing
            float f = armor / Max(1, armorMax); foreach (var b in icy) if (b.sr) b.sr.enabled = armored; if (crack1.sr) crack1.sr.enabled = armored && f < .72f; if (crack2.sr) crack2.sr.enabled = armored && f < .38f; float fl = .85f + .1f * Sin(age * 9) + .05f * Sin(age * 23), op = mode == "dying" ? Max(0, 1 - dieT * .5f) : sleep ? .12f : stunned ? .4f : flare + warmK * .5f; int fr = (int)(age * 9) % 2; if (fire0.sr) { fire0.sr.enabled = fr == 0; fire1.sr.enabled = fr == 1; var c = Color.white.A(Mathf.Clamp01(op * 1.3f)); fire0.sr.color = fire1.sr.color = c; float fh = .45f + .6f * Mathf.Clamp01(op); fire0.t.localScale = fire1.t.localScale = new Vector3(1, fh, 1); }
            Smoke(dt);
            if (ember.sr) { ember.sr.color = Color.white.A(Mathf.Clamp01(op * fl)); ember.t.localScale = Vector3.one * (.75f + .45f * op); } if (eyes.sr) eyes.sr.color = Color.white.A(sleep ? 0 : mode == "intro" ? Mathf.Clamp01(introT * 1.5f - .5f) : mode == "dying" ? Max(0, 1 - dieT * .6f) : stunned ? .25f : tele > 0 ? 1 : .8f * fl + .15f); if (spearhot.sr) { spearhot.sr.enabled = hot; spearhot.sr.color = Color.white.A(mode == "dying" ? Max(0, 1 - dieT) : .85f * fl + .15f); } if (lamp_) lamp_.intensity = (.25f + op * .9f) * fl;
            for (int i = 0; i < 9; i++) { var s = halo[i]; if (!s) continue; s.enabled = haloK[i] > .01f; if (!s.enabled) continue; var q = HaloAt(i, N); s.transform.localPosition = U.W(q.x, q.y); s.transform.localRotation = Quaternion.Euler(0, 0, -q.z * Mathf.Rad2Deg); s.transform.localScale = Vector3.one * .78f * haloK[i]; }
            foreach (var l in lances) { l.sr.transform.localPosition = U.W(l.x, l.y); l.sr.transform.localRotation = Quaternion.Euler(0, 0, -l.ang * Mathf.Rad2Deg); l.sr.transform.localScale = Vector3.one * .8f * Mathf.Clamp01(.3f + l.age * 6); } foreach (var q in pics) if (q.t) q.t.localRotation = Quaternion.Euler(0, 0, -q.s.rot * Mathf.Rad2Deg);
        }
    }
}
