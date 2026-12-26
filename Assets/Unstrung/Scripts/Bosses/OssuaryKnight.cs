using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// Last of the Wax Guard: a skeleton in thimble-tin, still standing his watch over the sealed dead, a candle where his heart was.
    /// He sits dead among his dead, and the candles light one by one, and the last of them is his. A duel in and out of the wall of bones;
    /// then the wall comes down behind a horse; then he has no shield, no helm and no great hold on his own bones.
    [BossId("ossuaryknight")]
    public class OssuaryKnight : Boss
    {
        static readonly Color Glow_ = new Color(1, .78f, .5f), Wax = new Color(.95f, .87f, .69f), Fire_ = new Color(1, .7f, .35f), Steel_ = new Color(1, .93f, .78f);
        bool guard, shieldless, ablaze, parryOn, parried, interruptible, counterQ, inTrans, autoFace, open, helmed = true, aloft; int blocked; float strikeT, turnT, jolt, glintT, fireK, fireV, wake;

        /// A stance. Lengths in drawing units, x forward; blade angle in degrees, 0 level ahead, 90 straight up.
        class Pose { public float hx, hy, ang, lean, drop, shift, ff, fb, head, sx, sy, sr; public bool own; public Pose(float hx, float hy, float ang, float lean, float drop, float shift, float ff, float fb, float head = 0, float sx = 0, float sy = 0, float sr = 0) { this.hx = hx; this.hy = hy; this.ang = ang; this.lean = lean; this.drop = drop; this.shift = shift; this.ff = ff; this.fb = fb; this.head = head; this.sx = sx; this.sy = sy; this.sr = sr; own = sx != 0; } }
        static readonly Pose Seat = new Pose(1.55f, 2.95f, -84, 5, 1.12f, -.1f, 1.45f, -.75f, 30, -.75f, 1.75f, -20), Saddle = new Pose(.9f, 4.6f, 50, 4, .1f, 0, .4f, .4f, 0, -.95f, 3.5f, -16), Couch = new Pose(1.6f, 3.9f, 0, 20, .2f, .1f, .4f, .4f, -10, -.95f, 3.5f, -20), Rest = new Pose(.95f, 2.75f, -30, 3, .15f, 0, .6f, .65f), Kneel = new Pose(1.6f, 3.3f, -72, 12, 1.12f, 0, .8f, 1.75f, 18, -.75f, 1.7f, -20), Raise = new Pose(-.3f, 5.2f, 130, -5, .75f, 0, .7f, .7f, -6), Overhead = new Pose(.1f, 5.9f, 112, -9, 0, -.15f, .6f, .85f, -8), Cleaved = new Pose(1.75f, 1.75f, -24, 24, .8f, .35f, 1.3f, 1.1f, 6), Plant = new Pose(1.6f, 3.3f, -80, 12, .5f, .1f, 1, .9f, 10),
            Drawback = new Pose(-1, 2.05f, -3, -2, .8f, -.35f, 1, 1.1f, 2), Thrust = new Pose(1.75f, 1.6f, -5, 24, .95f, .45f, 1.6f, 1.3f, -12), LowBack = new Pose(-.9f, 2, 186, 12, .6f, 0, .95f, .9f, 0), LowSwing = new Pose(1.45f, 1.6f, -14, 18, .85f, .25f, 1.3f, 1.05f, -4), HighBack = new Pose(-.7f, 4.75f, 138, -8, .1f, -.1f, .7f, .85f, -4), HighSwing = new Pose(1.55f, 3.7f, 2, 14, .35f, .2f, 1.15f, .9f, 2),
            Salute = new Pose(1.05f, 3.5f, 88, -3, .3f, -.05f, .75f, .75f, 4), Dive = new Pose(.25f, 2.7f, -90, 14, 0, 0, .45f, .55f, 18), Buried = new Pose(1.4f, 2.4f, -78, 20, 1, .1f, 1, 1.1f, 12), BashBack = new Pose(-.75f, 2.3f, -30, -7, .45f, -.35f, .9f, .9f, 0, .5f, 3, -7), Bash_ = new Pose(-.9f, 2.4f, -24, 20, .55f, .5f, 1.5f, 1.15f, -8, 2.2f, 2.95f, 8), Reel = new Pose(.95f, 1.95f, -29, -15, .6f, -.25f, .5f, 1.05f, -20, -1.05f, 2.1f, -34);
        Pose t = Seat; float quick = 14; readonly Pose p = new Pose(1.55f, 2.95f, -84, 5, 1.12f, -.1f, 1.45f, -.75f, 30, -.75f, 1.75f, -20);
        float goal = -84; void Take(Pose q, bool strike = false) { t = q; goal = p.ang + Mathf.DeltaAngle(p.ang, q.ang); if (strike) { if (q == LowSwing) while (goal < p.ang) goal += 360; else while (goal > p.ang + 20) goal -= 360; } quick = strike ? 42 : 14; strikeT = strike ? .24f : 0; if (strike) sweep?.Clear(); } void Raised() => guard = !shieldless;

        public OssuaryKnight(Game g, Marker m) : base(g, m, new BossCfg { id = "ossuaryknight", music = "boss_ossuaryknight", w = 80, h = 160, stagger = 50, staggerWindow = 2.2f, staggerTime = 1.3f, glints = 200, introTime = 2, staged = true, meet = 5.8f, warn = new Color(1, .83f, .63f) })
        {
            if (dead) return; Lit(240, null, 1, new Vector2(0, 3.4f)); if (rig == null) return; foreach (var n in new[] { "torso", "tabard", "pauldron", "pauldronF" }) trunk.Add(rig[n]); foreach (var n in new[] { "pyre.flame", "hornb", "jaw", "skull", "broken", "eyes.glow", "eye1", "eye2", "helm", "horna" }) head_.Add(rig[n]);
            Transform Lick(string on, float X, float Y) => Art.Put(rig[on], "boss/ossuaryknight.flame", rig.Sprite(on).sortingOrder, new Vector2(X, Y), 1, 0, false).transform; flames[0] = Lick("helm", .2f, 1.34f); flames[1] = Lick("pauldron", .35f, .86f); flames[2] = Lick("torso", -.19f, 1.13f);
            sweep = new Sweep(g.actors, "shot/ossuaryknight_sweep", 2.3f);
            // whatever he drives into the floor goes into it
            floor = Kit.Node("floor", rig.root).gameObject.AddComponent<SpriteMask>(); floor.sprite = Art.Get("fx/white"); foreach (var n in new[] { "sword", "fire.glow", "cloak", "tabard" }) rig.Sprite(n).maskInteraction = SpriteMaskInteraction.VisibleOutsideMask; foot[0] = new Vector2(-1.45f, Ankle); foot[1] = new Vector2(-.75f, Ankle); Furnish();
        }

        public override void Gone() { sweep?.Kill(); Strip_(); }

        // ================================================================= body
        float L0 => arena.x; float R0 => arena.x + arena.w; float FloorTop => groundY - h; float SF => speedMul / 60; float Front => facing > 0 ? x + w : x; float ClX(float X) => Clamp(X, L0, R0 - w); static float Ease(float k) => k < .5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2; float Tempo => shieldless ? .84f : 1;
        /// a box before him, `top` pixels up from the floor
        Box Ahead(float off, float reach, float top, float H, float step = 0) => new Box(Clamp(facing > 0 ? x + w + off + step : x - off - reach - step, L0, R0 - reach), groundY - top, reach, H);
        /// a point on the blade: 0 the hand, 1 the tip
        Vector2 Blade(float q) { float a = p.ang * Mathf.Deg2Rad; return new Vector2(cx + (p.hx + Cos(a) * 4.1f * q) * 32 * facing, y + h - (p.hy + Sin(a) * 4.1f * q) * 32); }
        protected override Box BodyBox() => new Box(cx - 30, y - 18 + p.drop * 30, 60, h + 18 - p.drop * 30);
        public override IEnumerable<Box> HurtBoxes() { if (behind || gone) yield break; if (apart > .4f) { yield return HeadBox; yield break; } if (riding) yield return HorseBox; yield return BodyBox(); yield return Lump("torso", 0, 1, 62, 62); yield return Lump("skull", -.05f, .75f, 52, 52); }
        public override IEnumerable<Box> HitBoxes() { if (dead) yield break; if (!stunned && !open && !behind && !gone && apart < .1f && !riding) yield return new Box(x + 18, y + 14 + p.drop * 24, w - 36, h - 14 - p.drop * 24); foreach (var q in hits) yield return q; }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; Hall(dt); float k = U.Damp(quick, dt), sk = U.Damp(t.own || !guard ? 13 : 16, dt); void E(ref float v, float to, float by) => v += (to - v) * by;
            E(ref p.hx, t.hx, k); E(ref p.hy, t.hy, k); p.ang += (goal - p.ang) * k; E(ref p.lean, t.lean, k); E(ref p.drop, t.drop, k); E(ref p.shift, t.shift, k); E(ref p.ff, t.ff, k); E(ref p.fb, t.fb, k); E(ref p.head, t.head, k);
            bool up = guard && !shieldless; E(ref p.sx, t.own ? t.sx : up ? 1.3f : -.75f, sk); E(ref p.sy, t.own ? t.sy : up ? 3.05f : 2.35f, sk); E(ref p.sr, t.own ? t.sr : up ? 3 : -30, sk); jolt -= dt; glintT -= dt;
            fireV += (Max(fireK, ablaze && mode != "dying" ? .5f : 0) - fireV) * U.Damp(8, dt); if (mode is not ("fight" or "intro")) return; if (fireV > .3f && Rnd() < .2f + fireV * .4f) { var a = Blade(Rand(.25f, 1)); fx.Spark(a.x, a.y, 1, Fire_, 70, -1.57f, 1.2f, .15f, .55f); } if (!helmed && Rnd() < .4f) fx.Spark(cx + facing * 10, y - 40, 1, Fire_, 130, -1.57f, .9f, .16f, .6f);
        }
        float litT; bool woke;
        protected override void Idle(float dt)
        {   // dark, but for one candle over the door-end of the hall. It goes out when she comes in under it, and the next one lights
            if (!woke) { woke = true; Mood("#a08cd8", .36f, .05f); } litT += dt; int near = 0; for (int i = 0; i < hall.Count; i++) if (Abs(hall[i].x - bead.cx) < Abs(hall[near].x - bead.cx)) near = i; for (int i = 0; i < hall.Count; i++) { bool on = i == Min(near + 1, hall.Count - 1); if (on && hall[i].litTo == 0) { Sfx("tick", .5f, .7f); hall[i].jit = .4f; } hall[i].litTo = on ? 1 : 0; }
        }
        protected override void OnStart()
        {
            FacePlayer(); if (!woke) { woke = true; Mood("#a08cd8", .36f, .05f); } foreach (var q in hall) q.litTo = 0; if (Met) { wake = 1; Take(Rest); p.head = 0; p.drop = .15f; p.fb = .65f; p.ff = .6f; foot[0] = new Vector2(-.6f, Ankle); foot[1] = new Vector2(.65f, Ankle); }
        }
        protected override void IntroUpdate(float dt, float at)
        {
            bool Now(float q) => at > q && at - dt <= q; int n = hall.Count;
            if (Met)
            {   // he is up already, and has only been waiting
                for (int i = 0; i < n; i++) if (Now(.12f + .07f * i)) { hall[i].litTo = 1; hall[i].jit = .4f; Sfx("tick", .8f, 1 + i * .06f); } if (Now(.5f)) { Take(Salute); Sfx("slash", .7f); glintT = .5f; Mood("#ffdcae", 1.05f, .5f); } if (Now(1.35f)) { Take(Rest); Raised(); Sfx("clink"); g.cam.Punch(.6f); } return;
            }
            // the candles light one after another, from the door to his chair. The last is the one inside him
            int first = bead.cx < cx ? 0 : n - 1, dir = first == 0 ? 1 : -1; for (int i = 0; i < n; i++) { var q = hall[first + dir * i]; if (Now(.2f + .33f * i)) { q.litTo = 1; q.jit = .5f; Sfx("tick", 1, .8f + i * .07f); Sfx("rustle", .5f, .7f); } }
            if (Now(2.45f)) { foreach (var q in hall) q.litTo = .25f; Sfx("rustle", .8f, .5f); } heart = at > 2.8f ? 1 : 0; if (Now(2.8f)) { Sfx("tick", 1.4f, .5f); glintT = 0; } wake = Mathf.Clamp01((at - 3.05f) / .4f);
            if (Now(3.1f)) { t = new Pose(1.55f, 2.95f, -84, 2, 1.12f, -.1f, 1.45f, -.75f, -4, -.75f, 1.75f, -20); quick = 5; Sfx("clink", .7f, .7f); fx.Bits(cx, y + 40, 4, Palette.Bone, 90); fx.Dust(cx, y + 30, 5, look.dust, 60); }
            if (Now(3.75f)) { Take(Rest); quick = 4.5f; Sfx("clink"); Sfx("land", .8f, .7f); Shake(4, .2f); fx.Dust(cx, groundY, 10, look.dust, 110); fx.Bits(cx, groundY - 60, 6, Palette.Bone, 160); } if (Now(4.35f)) { Take(Salute); quick = 11; Sfx("slash", .7f); glintT = .5f; }
            if (Now(4.8f)) { Take(Plant, true); quick = 26; strikeT = 0; } if (Now(4.92f)) { Reveal(); var a = Blade(1); Sfx("slam"); Shake(9, .5f); g.cam.Punch(1); fx.Spark(a.x, groundY - 4, 24, Fire_, 460, -1.57f, 2.4f, .2f, .7f); fx.Ring(a.x, groundY - 6, 20, 420, .7f, Palette.Candle); Mood("#ffdcae", 1.05f, .35f); foreach (var q in hall) { q.litTo = 1; q.flare = 1; q.jit = 1; } } if (Now(5.5f)) { Take(Rest); Raised(); }
        }
        protected override void OnInterrupt()
        {
            parryOn = interruptible = autoFace = counterQ = inTrans = open = noStagger = aloft = false; Raised(); Take(Rest); fireK = 0; tele = 0; depthTo = 0; if (behind) { behind = false; depth = .5f; } if (gone) gone = false; if (riding) Unhorse(); Whole(); lampsBack(); if (bearer != null) bearer.away = true; if (y > FloorTop - 2) y = FloorTop;
        }
        protected override IEnumerator Staggered() { if (riding) Unhorse(); guard = false; open = true; Take(Reel, true); quick = 20; strikeT = 0; fx.Fluff(cx, y + 20, 8, Wax, 260); yield return base.Staggered(); }
        protected override void OnRecover() { open = false; Take(Rest); Raised(); }
        protected override void OnDeath() { if (riding) Unhorse(); Whole(); lampsBack(); Unstage(); if (bearer != null) bearer.away = true; noPhysics = false; gravity = 2200; parryOn = guard = false; fireK = 0; Take(Kneel); quick = 5; g.cam.focus = new Vector2(cx, groundY - 90); g.cam.focusZoom = .72f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The watch is relieved", "He leans his sword on the wall, like anyone at the end of a shift."); }
        protected override void OnPhase(int n) { speedMul *= 1.05f; Interrupt(n == 2 ? Mount() : Unbound()); }
        protected override void Think(float dt)
        {
            if (autoFace) { if (DirTo() != facing) { if ((turnT += dt) > .28f) { facing = -facing; turnT = 0; } } else turnT = 0; } if (counterQ && interruptible) { counterQ = interruptible = false; Interrupt(BashCore(true)); }
        }

        /// The tallow shield turns a level Bonk from the front. In the salute, any blow at all is what he wants.
        protected override bool Shielded(int dir)
        {
            if (parryOn) { Provoked(); return true; } if (behind || gone || apart > .1f || riding || !guard || shieldless || dir == 0 || (bead.cx < cx ? -1 : 1) != facing) return false;
            jolt = .16f; bead.Knock(facing * 320, .1f); float X = cx + facing * 62; fx.Fluff(X, bead.cy, 4, Wax, 200, facing > 0 ? 0 : PI, 2, .18f, .5f); fx.Spark(X, bead.cy, 6, Fire_, 260); if (++blocked >= 2) { blocked = 0; counterQ = true; } return true;
        }
        void Provoked() { parried = true; glintT = .35f; var a = Blade(.4f); fx.Spark(a.x, a.y, 14, Steel_, 380); fx.Ring(a.x, a.y, 6, 70, .25f, Palette.Candle); }
        public override void Hurt(float dmg, int dir, string src) { if (parryOn && src == "spell" && mode == "fight") { Provoked(); Sfx("clink"); return; } base.Hurt(dmg, dir, src); }
        protected override void OnHurt(float dmg, string src) { if (DirTo() != facing) turnT = Max(turnT, .14f); }

        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P1 = phase == 1, P2 = phase == 2, P3 = phase >= 3; Attack A(string n, System.Func<IEnumerator> f, float w) => new Attack(n, f, w);
            yield return A("niches", Niches, P1 ? 3.4f : 0); yield return A("headfall", Headfall, P1 ? 2 : P2 ? 1.6f : 2.8f); yield return A("string", String, d < 320 ? P1 ? 2 : 1.6f : .5f); yield return A("feint", Feint, P3 ? 0 : d < 340 ? 1.1f : .3f); yield return A("thrust", LongThrust, P3 ? .5f : d > 220 ? 1.5f : .5f); yield return A("riposte", Riposte, P3 ? 0 : d < 300 ? .9f : .2f); yield return A("bash", () => BashCore(false), !shieldless && d < 170 ? 1.2f : 0); yield return A("advance", Advance, P3 ? 0 : .2f);
            yield return A("ride", Ride, P2 ? 3 : 0); yield return A("vigil", Vigil, P1 ? 0 : 2); yield return A("arcs", Arcs, P1 ? 0 : 1.1f); yield return A("plunge", Plunge, P1 ? 0 : P3 ? 2.2f : 1.4f); yield return A("rite", Rite, P3 ? 1.7f : 0); yield return A("mount", Mount, phase >= 2 && !ablaze && !inTrans ? 99 : 0); yield return A("unbound", Unbound, P3 && !shieldless && !inTrans ? 99 : 0);
        }

        // ================================================================= footwork
        IEnumerator Advance()
        {   // shield up, step by step. Two Bonks on the shield and he answers
            Take(Rest); Raised(); autoFace = interruptible = true; float dur = Rand(.6f, 1.1f); for (float q = 0; q < dur; q += 1 / 60f) { float d = bead.cx - cx, ad = Abs(d); float want = Sign(d) == facing ? ad > 170 ? 1 : ad < 90 ? -.6f : 0 : 0; vx = want * facing * (95 + phase * 25) * speedMul; if (ad < 170 && q > .3f) break; yield return null; }
            vx = 0; interruptible = autoFace = false; if (DistX() < 240) Chain(shieldless ? Pick("string", "feint") : Pick("string", "string", "feint", "bash"));
        }
        // ================================================================= the blade
        void Arc(float up, float sp) => Fire(cx + facing * 60, groundY - up, facing * sp, 0, new Opt { art = "shot/ossuaryknight_arc", r = 20, life = 4.5f, parry = true, parryDmg = 14, tint = Color.white });
        /// One cut of a string. High: stay on the floor. Low: jump.
        IEnumerator Cut(bool high, float wind, bool last)
        {
            FacePlayer(); int f = facing; const float step = 34; wind = Max(.36f, wind * Tempo); float bk = 38 * wind; var r = Later(bk, () => high ? Ahead(-24, 150, 150, 114, step) : Ahead(-24, 164, 56, 56, step)); Take(high ? HighBack : LowBack); Raised(); tele = wind; Sfx("charge", .8f); if (ablaze) fireK = 1; Warn(r.x, r.y, r.w, r.h, wind); yield return Coil(wind, bk);
            guard = false; Take(high ? HighSwing : LowSwing, true); Sfx("slash"); yield return Lunge(f, step, .08f); Zone(r.x, r.y, r.w, r.h, .12f); if (!high) fx.Dust(cx + f * 120, groundY, 8, look.dust, 190); if (ablaze && last) Arc(high ? 92 : 24, 420); fireK = 0; yield return .12f;
        }
        /// Drawn back, blade level, then a lunge along the marked lane: over it.
        IEnumerator Stab(float wind, float dist, bool trail)
        {
            FacePlayer(); int f = facing; wind = Max(.38f, wind * Tempo); dist = Max(0, dist); Take(Drawback); Raised(); tele = wind; Sfx("charge", .8f); if (wind > .55f) glintT = .5f; if (ablaze) fireK = 1; float bk = 36 * wind, a = Later(bk, () => new Box(Front, 0, 1, 1)).x, z = Clamp(a + f * (dist + 134), L0, R0); Warn(Min(a, z), groundY - 62, Abs(z - a), 60, wind); yield return Coil(wind, bk);
            guard = false; Take(Thrust, true); Sfx("thrust"); g.cam.Kick(f * 4, 0); float from = x, T = Max(.12f, dist / 980), pool = cx; for (float q = 0; q < T; q += SF) { float k = 1 - (1 - q / T) * (1 - q / T); x = ClX(from + f * dist * k); hits.Add(Ahead(-6, 140, 62, 60)); fx.Dust(cx - f * 40, groundY, 1, look.dust, 110); if (trail && ablaze && Abs(cx - pool) > 60) { pool = cx; g.Add(new Hot(this, cx, groundY, 60, 12, 1.1f, false)); } yield return null; }
            hits.Add(Ahead(-6, 140, 62, 60)); fireK = 0; yield return .12f;
        }
        IEnumerator String()
        {   // two to four cuts to a phrase, never the same phrase
            if (DistX() > 230) { int f0 = DirTo(); float X = bead.cx - f0 * 165; if (X > L0 + 60 && X < R0 - 60) { FacePlayer(); Take(Raise); guard = false; open = true; WarnFloor(X - 44, 88, .5f, 24); yield return .1f; aloft = true; Sfx("leap", .7f); yield return LeapTo(X, 170, .5f); aloft = open = false; } } string pat = phase >= 3 ? Pick("HLHT", "LHLH", "HHLT", "LLHT") : phase >= 2 ? Pick("LHT", "HLT", "HLH", "LHL") : Pick("HL", "LH", "LHT", "HLT"); for (int i = 0; i < pat.Length; i++) { if (pat[i] == 'T') { yield return .06f; yield return Stab(.72f, Clamp(DistX() - 140, 40, 170), true); } else yield return Cut(pat[i] == 'H', i == 0 ? .5f : Rand(.36f, .46f), i == pat.Length - 1); }
            open = true; guard = false; yield return .12f; Take(Cleaved); yield return Tug(.55f); open = false; yield return Back();
        }
        IEnumerator Feint()
        {   // the great overhead is a lie half the time
            FacePlayer(); var r = Ahead(-24, 168, 190, 190); Take(Overhead); Raised(); tele = .75f; Sfx("charge"); if (ablaze) fireK = 1; var mk = Warn(r.x, r.y, r.w, r.h, .75f); if (Rnd() >= (phase >= 2 ? .6f : .5f)) { yield return .75f; yield return Strike(r); yield break; }
            yield return .42f; mk.dead = true; tele = 0; Sfx("clink"); var a = Blade(.9f); fx.Spark(a.x, a.y, 10, Steel_, 260); glintT = .25f; yield return Cut(false, .4f, phase < 2); if (phase >= 2) yield return Stab(.44f, Clamp(DistX() - 130, 60, 200), true); guard = false; open = true; yield return Tug(.6f); open = false; yield return Back();
        }
        IEnumerator Cleave()
        {
            FacePlayer(); float gap = DistX() - 190; if (gap > 20) { Take(Rest); yield return Lunge(facing, Min(140, gap), .3f); } var r = Ahead(-24, 168, 190, 190); Take(Overhead); Raised(); tele = .75f; Sfx("charge"); if (ablaze) fireK = 1; Warn(r.x, r.y, r.w, r.h, .75f); yield return .75f; yield return Strike(r);
        }
        IEnumerator Strike(Box r)
        {   // it bites the floor, and stays there a while
            int f = facing; guard = false; Take(Cleaved, true); yield return .03f; Sfx("slam"); Shake(9); g.cam.Kick(0, 6); g.HitStop(.05f); Zone(r.x, r.y, r.w, r.h, .14f); float X = cx + f * 176; fx.Spark(X, groundY - 4, 20, Fire_, 420, -1.57f, 2.2f, .18f, .5f); fx.Dust(X, groundY, 12, look.dust, 220); fx.Bits(X, groundY - 4, 6, Wax, 300, -1.57f, 1.8f); if (ablaze) Shockwave(X, f, 470, 30, new Opt { color = "#ffaa50" });
            fireK = 0; open = true; yield return Tug(1.1f); open = false; yield return Back();
        }
        IEnumerator LongThrust()
        {
            yield return Stab(.55f, Clamp(DistX() - 140, 120, 430), true); if (shieldless && Rnd() < .55f) { yield return .12f; yield return Stab(.44f, Clamp(DistX() - 140, 100, 380), true); } open = true; yield return Tug(.7f); open = false; yield return Back();
        }
        IEnumerator Riposte()
        {   // a salute, and an invitation. Strike him and be punished; wait, and he loses patience
            FacePlayer(); Take(Salute); guard = false; parryOn = true; parried = false; glintT = .5f; Sfx("clink"); var a = new Vector2(cx + facing * 34, groundY - 170); fx.Ring(a.x, a.y, 6, 60, .4f, Palette.Bone); for (float q = 0; q < 1.3f && !parried; q += 1 / 60f) { if (glintT <= 0 && q % .45f < 1 / 60f) glintT = .3f; yield return null; } parryOn = false;
            if (parried)
            {
                Sfx("parry"); g.HitStop(.08f); g.hud.Flash(Steel_.A(.3f), .2f); FacePlayer(); int f = facing; Take(LowBack); tele = .42f; fireK = 1; float rush = Clamp(DistX() - 100, 0, 240), z0 = Front, z1 = Clamp(z0 + f * (rush + 134), L0, R0); Warn(Min(z0, z1), groundY - 60, Abs(z1 - z0), 60, .42f); yield return .42f; Take(LowSwing, true); Sfx("slash"); float from = x; for (float q = 0; q < .24f; q += SF) { x = ClX(from + f * rush * (q / .24f)); hits.Add(Ahead(-20, 150, 60, 60)); yield return null; }
                fireK = 0; if (phase >= 2) yield return Cut(true, .38f, true); open = true; yield return .5f; open = false;
            }
            else { yield return Stab(.44f, Clamp(DistX() - 140, 30, 130), false); open = true; yield return .7f; open = false; } Take(Rest); Raised(); yield return .15f;
        }
        IEnumerator BashCore(bool counter)
        {
            FacePlayer(); if (shieldless) { yield return Cut(false, .4f, true); yield break; } int f = facing; Take(BashBack); guard = true; tele = .42f; Sfx("charge"); float a = Front, z = Clamp(a + f * 146, L0, R0); Warn(Min(a, z), groundY - 128, Abs(z - a), 126, .42f); yield return .42f; Take(Bash_, true); Sfx("slam", .8f); for (int i = 0; i < 10; i++) { x = ClX(x + f * 560 / 60f); hits.Add(Ahead(-6, 58, 128, 126)); yield return null; }
            Shake(4); fx.Ring(cx + f * 80, groundY - 80, 10, 90, .25f, Palette.Candle); fx.Fluff(cx + f * 90, groundY - 80, 6, Wax, 240, f > 0 ? 0 : PI, 1.6f, .2f, .5f); yield return .06f; Take(Rest); if (counter || Rnd() < .65f) { yield return .08f; Chain("thrust"); yield break; } guard = false; open = true; yield return .5f; open = false; Raised();
        }

        // ================================================================= fire
        IEnumerator Arcs()
        {   // crescents off the burning blade, high and low by turns: Bonk one back
            if (DistX() < 330) yield return Back(230); bool low = Rnd() < .5f; int n = shieldless ? 3 : 2; for (int i = 0; i < n; i++)
            {
                FacePlayer(); int f = facing; Take(low ? LowBack : HighBack); fireK = 1; Raised(); float wind = Max(.38f, (i == 0 ? .55f : .42f) * Tempo), up = low ? 24 : 92, X = cx + f * 50; tele = wind; Sfx("charge"); WarnLine(X, groundY - up, f > 0 ? R0 : L0, groundY - up, 40, wind); var z = Ahead(-8, 120, low ? 60 : 124, 62); Warn(z.x, z.y, z.w, z.h, wind); yield return wind;
                guard = false; Take(low ? LowSwing : HighSwing, true); Sfx("slash"); yield return .04f; Arc(up, 430); Zone(z.x, z.y, z.w, z.h, .12f); low = !low; yield return .26f;
            }
            fireK = 0; open = true; yield return Tug(.55f); open = false; yield return Back();
        }
        IEnumerator Plunge()
        {   // up out of the lamplight, and down on the point
            FacePlayer(); Take(Raise); tele = .4f; Raised(); Sfx("charge", .7f); yield return .38f; Sfx("leap"); guard = false; noPhysics = true; gravity = 0; aloft = true; vx = vy = 0; fx.Dust(cx, groundY, 12, look.dust, 220); Squash(.86f, 1.16f); float y0 = y, top = Max(arena.y + 60, FloorTop - 190); for (float q = 0; q < .4f; q += 1 / 60f) { y = y0 + (top - y0) * Ease(Min(1, q / .4f)); x = ClX(x + Clamp(bead.cx - cx, -650 / 60f, 650 / 60f)); if (q > .2f && t != Dive) Take(Dive); yield return null; }
            Take(Dive); fireK = 1; Sfx("warn"); glintT = .4f; var mk = Warn(cx - 50, groundY - 60, 100, 60, .62f * speedMul); for (float q = 0; q < .5f; q += 1 / 60f) { if (q < .22f) x = ClX(x + Clamp(bead.cx - cx, -5, 5)); mk.box.x = cx - 50; yield return null; }
            for (float v = 600; y < FloorTop;) { v = Min(2000, v + 5000 / 60f); y = Min(FloorTop, y + v / 60); fx.Spark(cx, y, 1, Fire_, 120, -1.57f, 1, .16f, .3f); yield return null; } aloft = false; noPhysics = false; gravity = 2200; vy = 0; Take(Buried, true); Sfx("slam"); Shake(10); g.cam.Kick(0, 8); g.HitStop(.06f); Squash(1.16f, .84f); Zone(cx - 50, groundY - 60, 100, 60, .15f); float X = cx + facing * 50; fx.Spark(X, groundY - 4, 26, Fire_, 460, -1.57f, 2.4f, .2f, .6f); fx.Dust(cx, groundY, 14, look.dust, 260); fx.Ring(X, groundY - 6, 12, 130, .35f, Palette.Candle);
            fireK = 0; open = true; yield return Tug(.95f); open = false; yield return Back();
        }
        IEnumerator Rite()
        {   // he plants the blade, and the sealed dead put up their hands: two rows, the second between the first
            { float M = Clamp(bead.cx + (bead.cx < (L0 + R0) / 2 ? 260 : -260), L0 + 80, R0 - 80); Take(Raise); guard = false; open = true; WarnFloor(M - 44, 88, .66f, 24); yield return .1f; aloft = true; Sfx("leap"); yield return LeapTo(M, 230, .62f); aloft = open = false; Sfx("land"); Shake(3, .1f); }
            FacePlayer(); Take(Overhead); tele = .65f; fireK = 1; Sfx("bossRoar"); Warn(cx + facing * 26 - 56, groundY - 50, 112, 50, .65f); yield return .65f; Take(Plant, true); yield return .04f; Sfx("slam"); Shake(8); g.cam.Kick(0, 6); g.HitStop(.05f); Zone(cx + facing * 26 - 56, groundY - 50, 112, 50, .12f); fx.Ring(cx + facing * 66, groundY - 6, 20, 300, .6f, Palette.Candle); const float H = 190; float c = cx;
            foreach (int off in new[] { 0, 95 }) { var xs = new List<float>(); for (int k = 0; k < 8; k++) foreach (int s in new[] { -1, 1 }) { float X = c + s * (120 + off + k * 190); if (X > L0 + 20 && X < R0 - 20) { xs.Add(X); Warn(X - 24, groundY - H, 48, H, .7f); } } glintT = .4f; yield return .7f; foreach (float X in xs) g.Add(new Hot(this, X, groundY, 48, H, .4f, true)); Sfx("burst"); Shake(5); yield return .3f; }
            fireK = 0; open = true; yield return Tug(.95f); open = false; yield return Back();
        }

        // ================================================================= phases
        IEnumerator Unbound()
        {   // the oath goes, and the shield with it, and the helm, and most of the skull
            if (riding) Unhorse(); Fallen(); noStagger = inTrans = true; vx = 0; ablaze = true; Mood("#ff9468", .62f, 1.2f); lampsOut = true; FacePlayer(); Take(BashBack); guard = true; tele = .9f; Sfx("bossRoar"); Shake(8, .8f); g.SlowMo(.4f, .4f); g.cam.Punch(1); yield return .5f; float X = cx + facing * 36, Y = y + 66, a = Atan2(bead.cy - Y, bead.cx - X); float len = Sin(a) > .05f ? Min(1400, (groundY - Y) / Sin(a)) : 1400; WarnLine(X, Y, X + Cos(a) * len, Y + Sin(a) * len, 46, .45f); yield return .45f;
            shieldless = true; inTrans = guard = false; Take(Bash_, true); Sfx("throw"); g.Add(new Thrown(this, X, Y, Cos(a) * 760, Sin(a) * 760)); yield return .4f;
            Take(Overhead); fireK = 1; yield return .3f; LoseHelm(); Sfx("burst"); g.HitStop(.06f); g.cam.Punch(1); fx.Spark(cx, y - 30, 26, Fire_, 460, -1.57f, 2.2f, .2f, .7f); fx.Bits(cx, y - 30, 8, Palette.Bone, 340); fx.Ring(cx, y - 20, 20, 280, .6f, Palette.Candle); yield return .5f; fireK = 0; Take(Rest); speedMul *= 1.06f; noStagger = false; Chain("headfall", "rite");
        }
        void LoseHelm() { if (!helmed) return; helmed = false; if (rig != null) g.fx.Scrap(rig.Sprite("helm"), -facing * 200); }

        // ================================================================= the hall
        /// A length of the wall: its arch, the dark in it, whoever sits there, and the candle over it.
        class Seat_ { public float x, sink, v, jit, lit, litTo, flare; public bool down; public SpriteRenderer wall, dark, dead; public Transform flame; public Light2D lamp; }
        class Prop_ { public SpriteRenderer r; public int tx, ty; public float k; public bool up; }
        readonly List<Seat_> hall = new List<Seat_>(); readonly List<Prop_> biers = new List<Prop_>(); readonly List<SpriteRenderer> heaps = new List<SpriteRenderer>(); readonly List<Vector2> shelves = new List<Vector2>(); SpriteRenderer throne; SortingGroup grp; float PW, heart = 1, depth, depthTo, shown, heapK; bool behind, gone, lampsOut, fallen; Horse horse; Bearer bearer; static readonly Color Dusk = new Color(.8f, .72f, .78f);
        void Furnish()
        {
            grp = rig.root.GetComponent<SortingGroup>(); int n = Mathf.Max(4, Mathf.RoundToInt(arena.w / 245)); PW = arena.w / n; for (int i = 0; i < n; i++)
            {
                float X = L0 + (i + .5f) * PW; var q = new Seat_ { x = X, dark = Art.Put(g.actors, "boss/ossuaryknight.crypt", -28, U.W(X, groundY)), wall = Art.Put(g.actors, "boss/ossuaryknight.bonewall", -24, U.W(X, groundY), PW / 245) }; if (Abs(X - cx) > PW * .45f) { q.dead = Art.Put(g.actors, "boss/ossuaryknight.sitter", -27, U.W(X, groundY - 6), .94f); q.dead.flipX = i % 2 > 0; q.dead.color = Dusk; }
                q.wall.color = Dusk; q.wall.flipX = i % 2 > 0; q.flame = Art.Put(q.wall.transform, "boss/ossuaryknight.flame", -23, new Vector2(0, 9.42f), .5f, 0, false).transform; q.flame.gameObject.SetActive(false); q.lamp = Art.Lamp(q.wall.transform, Glow_, 0, 10, new Vector2(0, 7)); { var so = Art.Put(q.flame, "fx/soft", -23, new Vector2(0, .5f), 2.6f, 0, false); so.color = Fire_.A(.3f); }; hall.Add(q);
            }
            throne = Art.Put(g.actors, "boss/ossuaryknight.throne", -22, U.W(cx + 12 * -facing, groundY), .82f); throne.color = new Color(.85f, .78f, .8f);
            for (int ty = FloorTy - 7; ty < FloorTy - 3; ty++) for (int tx = 1; tx < room.w - 1; tx++) if (room.In(tx, ty) && room.g[tx, ty] == '=' && room.g[tx - 1, ty] != '=') { int e = tx; while (room.In(e, ty) && room.g[e, ty] == '=') e++; shelves.Add(new Vector2((tx + e) * 16, ty * 32)); }
            foreach (float u in new[] { .36f, .86f }) { int tx = Tile(L0 + arena.w * u) - 2; var r = Art.Put(g.actors, "boss/ossuaryknight.bier", -18, U.W(tx * 32 + 80, groundY - 96), .86f); r.enabled = false; biers.Add(new Prop_ { r = r, tx = tx, ty = FloorTy - 3 }); }
            for (int i = 0; i < n; i += 2) { var h_ = Art.Put(g.actors, "boss/ossuaryknight.heap", -20, U.W(hall[i].x + 40, groundY + 2), .9f); h_.enabled = false; h_.color = Dusk; heaps.Add(h_); } trigger = new Box(L0 + 230, arena.y, arena.w - 294, arena.h); for (int i = 0; i < 40; i++) { sx_[i] = Rand(-1.7f, 1.7f); sr_[i] = Pick(-1, 1) * Rand(74, 104); }
        }
        /// A loose thing that falls, lies on the floor a while and is gone.
        class Junk { public SpriteRenderer r; public float x, y, vx, vy, va, a, t, half; } readonly List<Junk> junk = new List<Junk>();
        void Litter(SpriteRenderer src, float VX, float VY)
        {
            if (!src || !src.enabled) return; var g_ = Kit.Node("junk", g.actors).gameObject; var r = g_.AddComponent<SpriteRenderer>(); r.sprite = src.sprite; r.sharedMaterial = src.sharedMaterial; r.color = src.color; r.flipX = src.flipX; r.sortingOrder = -17; var L = src.transform.lossyScale; r.transform.localScale = new Vector3(L.x, L.y, 1); var c = src.bounds.center; r.transform.rotation = src.transform.rotation; var o = src.transform.position - c; r.transform.position = src.transform.position;
            junk.Add(new Junk { r = r, x = src.transform.position.x * 32, y = -src.transform.position.y * 32, vx = VX, vy = VY, va = Rand(-200, 200), a = src.transform.eulerAngles.z, t = Rand(1.1f, 1.7f) });
        }
        void Strip_()
        {
            foreach (var q in junk) if (q.r) Kit.Kill(q.r.gameObject); junk.Clear();
            foreach (var q in hall) { if (q.wall) Kit.Kill(q.wall.gameObject); if (q.dark) Kit.Kill(q.dark.gameObject); if (q.dead) Kit.Kill(q.dead.gameObject); } hall.Clear(); foreach (var q in biers) if (q.r) Kit.Kill(q.r.gameObject); biers.Clear(); foreach (var r in heaps) if (r) Kit.Kill(r.gameObject); heaps.Clear(); if (throne) Kit.Kill(throne.gameObject); horse?.Kill(); horse = null; bearer?.Kill(); bearer = null; lampsBack();
        }
        Seat_ At_(float X) { Seat_ s = hall[0]; foreach (var q in hall) if (Abs(q.x - X) < Abs(s.x - X)) s = q; return s; }
        /// The furniture's own small life, every step.
        void Hall(float dt)
        {
            foreach (var q in hall)
            {
                q.jit = Max(0, q.jit - dt * 3); q.flare = Max(0, q.flare - dt * 1.6f); q.lit = Mathf.MoveTowards(q.lit, q.down || lampsOut ? 0 : q.litTo, dt * 5); if (!q.wall) continue; if (q.down && q.sink < 500) { q.v = Min(900, q.v + 1500 * dt); q.sink += q.v * dt; q.jit = 1; if (Rnd() < .5f) fx.Dust(q.x + Rand(-110, 110), groundY, 1, look.dust, 220); if (Rnd() < .35f) fx.Bits(q.x + Rand(-110, 110), groundY - Rand(20, 260), 1, Palette.Bone, 240); if (q.dead) { q.dead.transform.position = U.W(q.x, groundY - 6 + q.sink); q.dead.transform.localRotation = Quaternion.Euler(0, 0, q.sink * .12f * (q.x > cx ? 1 : -1)); } if (q.sink >= 500) { q.wall.enabled = false; if (q.dead) q.dead.enabled = false; } }
                float jx = q.jit > 0 ? Sin(anim * 70 + q.x) * 3 * q.jit : 0; q.wall.transform.position = U.W(q.x + jx, groundY + q.sink); bool on = q.lit > .03f; q.flame.gameObject.SetActive(on); float w1 = 1 + Sin(age * 13 + q.x) * .07f, k = (.56f + q.flare * .5f) * q.lit; q.flame.localScale = new Vector3(k / w1, k * w1, 1); q.lamp.intensity = q.lit * (1.5f + q.flare * 1.8f) * w1;
            }
            for (int i = junk.Count - 1; i >= 0; i--) { var q = junk[i]; if (!q.r) { junk.RemoveAt(i); continue; } q.t -= dt; if (q.t <= 0) { Kit.Kill(q.r.gameObject); junk.RemoveAt(i); continue; } q.vy += 1700 * dt; q.x += q.vx * dt; q.y += q.vy * dt; q.a += q.va * dt; q.r.transform.position = U.W(q.x, q.y); q.r.transform.rotation = Quaternion.Euler(0, 0, q.a); float low = -q.r.bounds.min.y * 32; if (low > groundY) { q.y -= low - groundY; if (q.vy > 200) { q.vy *= -.35f; Sfx("clink", .4f, Rand(.7f, 1.2f)); } else q.vy = 0; q.vx *= .6f; q.va *= .4f; q.r.transform.position = U.W(q.x, q.y); } q.r.color = new Color(q.r.color.r, q.r.color.g, q.r.color.b, Mathf.Clamp01(q.t * 3)); }
            foreach (var q in biers) if (q.up && q.k < 1) { if (q.k == 0) { if (new Box(q.tx * 32 - 4, q.ty * 32 - 22, 168, 24).Hits(bead.m.b)) continue; Carve(q.tx, q.ty, 5, 1, '='); Sfx("land", 1, .7f); q.r.enabled = true; fx.Dust(q.tx * 32 + 80, groundY, 12, look.dust, 220); } q.k = Min(1, q.k + dt * 5); q.r.transform.position = U.W(q.tx * 32 + 80, groundY - 98 * q.k); }
            if (fallen && heapK < 1) { heapK = Min(1, heapK + dt * 1.4f); foreach (var r in heaps) if (r) { r.enabled = true; r.transform.localScale = new Vector3(.9f, .9f * Ease(heapK), 1); } }
            depth = Mathf.MoveTowards(depth, depthTo, dt * 7); if (depth > .55f && depthTo == 1) behind = true; if (depthTo == 0 && depth < .6f) behind = false; apart = Mathf.MoveTowards(apart, apartTo, dt * (apartTo > 0 ? 4.5f : 7)); if (apart < .12f && apartTo == 0) headOff = false; horse?.Step(dt); if (bearer != null) { bearer.Step(dt); if (bearer.gone) { bearer.Kill(); bearer = null; } }
        }
        void Topple(Seat_ q) { if (q.down) return; q.down = true; q.v = 40; q.dark.enabled = false; Sfx("burst", .8f, Rand(.6f, .8f)); Shake(5, .25f); if (throne && Abs(throne.transform.position.x * 32 - q.x) < PW * .6f) { Litter(throne, Rand(-60, 60), -260); Kit.Kill(throne.gameObject); throne = null; } }
        /// The wall is down and the coffins are up, however far the show got.
        void Fallen() { foreach (var q in hall) if (!q.down) { q.down = true; q.dark.enabled = false; q.v = 500; } if (throne) { Kit.Kill(throne.gameObject); throne = null; } fallen = true; foreach (var q in biers) q.up = true; }

        // ================================================================= never quite still
        /// Winding up, he gives a little ground; the chalk is drawn for where he will be when he lets go.
        IEnumerator Coil(float T, float back) { float x0 = x, x1 = ClX(x - facing * back), S = T / speedMul; for (float q = 0; q < S; q += 1 / 60f) { x = Lerp(x0, x1, q / S); yield return null; } x = x1; }
        Box Later(float back, System.Func<Box> f) { float s = x; x = ClX(x - facing * back); var r = f(); x = s; return r; }
        /// The blade is fast in the floor and he heaves at it. The opening.
        IEnumerator Tug(float T) { float x0 = x, S = T / speedMul; for (float q = 0; q < S; q += 1 / 60f) { x = ClX(x0 - facing * (3 - 6 * Mathf.Abs(Sin(q * 5.5f)))); if (q % .57f < 1 / 60f && q > .1f) { Sfx("tick", .5f, .7f); fx.Dust(cx + facing * 120, groundY, 1, look.dust, 60); } yield return null; } x = x0; }
        /// Out of reach again in one leap: back, or over her head if there is no room behind him.
        IEnumerator Back(float far = 190)
        {
            FacePlayer(); Take(Rest); guard = false; float X = cx - facing * far; bool over = X < L0 + 60 || X > R0 - 60; if (over) X = Clamp(bead.cx + facing * 210, L0 + 60, R0 - 60); open = true; if (over) { WarnFloor(X - 44, 88, .5f, 24); yield return .1f; } fx.Dust(cx, groundY, 6, look.dust, 150); Sfx("leap", .6f); aloft = true; yield return LeapTo(X, over ? 215 : 150, over ? .56f : .44f); aloft = false; open = false; FacePlayer(); Raised(); yield return .06f;
        }

        // ================================================================= in and out of the wall
        IEnumerator Into()
        {
            if (behind || fallen) yield break; var q = At_(cx); Take(Rest); guard = false; int d = Sign(q.x - cx); float D = Abs(q.x - cx); if (D > 6) { facing = d; yield return Lunge(d, D, Clamp(D / 620, .08f, .24f)); } x = ClX(q.x - w / 2); depthTo = 1; q.jit = .6f; Sfx("rustle", .8f, .8f); yield return .13f; behind = true;
        }
        IEnumerator Along(float X)
        {
            float x0 = cx, D = Abs(X - cx), T = Max(.14f, D / 1050) / speedMul; if (D > 10) facing = Sign(X - cx); float tick = 0; for (float q = 0; q < T; q += 1 / 60f) { x = ClX(Lerp(x0, X, Ease(q / T)) - w / 2); var s = At_(cx); s.jit = Max(s.jit, .8f); if ((tick -= 1 / 60f) <= 0) { tick = .09f; Sfx("bonkWall", .4f, Rand(.8f, 1.1f)); fx.Bits(cx, groundY - Rand(80, 300), 1, Palette.Bone, 80); fx.Dust(cx, groundY - Rand(20, 260), 1, look.dust, 80); } yield return null; } x = ClX(X - w / 2);
        }
        /// Niches: into the wall, and out of it at one side of Bead, then the other; he waits; and out over her with the great cut. The candle over an arch flares before he is in it.
        IEnumerator Niches()
        {
            int side = bead.cx < cx ? -1 : 1; for (int i = 0; i < 3; i++)
            {
                yield return Into(); bool last = i == 2; float want = last ? bead.cx + Sign(cx - bead.cx) * 330 : bead.cx - side * 300; var s = At_(Clamp(want, L0 + PW * .5f, R0 - PW * .5f)); if (!last && Abs(s.x - bead.cx) < 120) s = At_(Clamp(s.x - side * PW, L0 + 60, R0 - 60)); s.flare = 1; s.litTo = 1; Sfx("tick", 1.4f, 1.3f); yield return Along(s.x); if (last) { Sfx("rustle", .5f, .6f); yield return .32f; }
                depthTo = 0; if (!last) { if (i == 0) yield return Stab(.6f, Clamp(DistX() + 60, 140, 420), false); else { float gap = DistX() - 120; FacePlayer(); if (gap > 60) yield return Lunge(facing, Min(220, gap), .22f); yield return Cut(Rnd() < .5f, .46f, false); yield return Cut(false, .4f, false); } side = -side; }
                else { FacePlayer(); int f = facing; float X = Clamp(bead.cx - f * 120, L0 + 60, R0 - 60), s0 = x; x = ClX(X - w / 2); var r = Ahead(-24, 168, 190, 190); x = s0; Take(Overhead); tele = .8f; Sfx("charge"); Warn(r.x, r.y, r.w, r.h, .8f); yield return .16f; aloft = true; open = true; Sfx("leap"); yield return LeapTo(X, 200, .62f); facing = f; aloft = open = false; yield return Strike(r); }
            }
        }

        // ================================================================= to pieces
        /// His head is thrown, and the rest of him has to go after it. hd = the neck of it, in the room.
        Vector2 hd; float hs, apart, apartTo; bool headOff; readonly float[] sx_ = new float[40], sr_ = new float[40]; Box HeadBox => new Box(hd.x - 32, hd.y - 62, 64, 68); void Whole() { apart = apartTo = 0; headOff = false; }
        IEnumerator Toss(float X, float Y, float wind)
        {
            FacePlayer(); guard = false; Take(HighBack); tele = wind; Sfx("charge", 1, 1.2f); const float T = .56f; WarnCircle(X, Y - 28, 46, wind + T * speedMul); yield return wind; Take(HighSwing, true); Sfx("throw", 1.2f); hd = new Vector2(cx + facing * 7, y + h - 150); headOff = true; hs = 0; var from = hd; apartTo = 1; yield return .04f; Sfx("clink", 1.2f, .7f); fx.Bits(cx, cy, 8, Palette.Bone, 260); fx.Dust(cx, groundY, 8, look.dust, 180); int f = Sign(X - from.x);
            for (float q = 0; q < T; q += 1 / 60f) { float k = Min(1, q / T); hd = new Vector2(Lerp(from.x, X, k), Lerp(from.y, Y - 4, k) - 4 * k * (1 - k) * 110); hs = -f * 720 * k; hits.Add(new Box(hd.x - 20, hd.y - 44, 40, 40)); if (Rnd() < .5f) fx.Spark(hd.x, hd.y - 40, 1, Fire_, 80, -1.57f, 1, .15f, .4f); yield return null; }
            hd = new Vector2(X, Y - 4); hs = 0; Sfx("slam", .7f, 1.3f); Shake(4, .15f); fx.Dust(X, Y, 7, look.dust, 180);
        }
        /// The bones run along the floor to it, and he stands up round it with a cut.
        IEnumerator Gather(float X, float Y, bool high)
        {
            float x0 = cx, D = Abs(X - cx), T = Max(.26f, D / 860) / speedMul; int f = Sign(X - cx); WarnFloor(Min(x0, X) - 40, D + 80, .4f, 30); yield return Coil(.4f, -facing * f * 0 + 14 * (facing == f ? -1 : 1)); x0 = cx; float tick = 0; for (float q = 0; q < T; q += 1 / 60f) { x = ClX(Lerp(x0, X, Ease(q / T)) - w / 2); hits.Add(new Box(cx - 46, groundY - 30, 92, 28)); if ((tick -= 1 / 60f) <= 0) { tick = .06f; Sfx("tick", .8f, Rand(.7f, 1.3f)); } fx.Dust(cx - f * 40, groundY, 1, look.dust, 130); yield return null; } x = ClX(X - w / 2);
            if (Y < groundY - 4) { noPhysics = true; gravity = 0; vy = 0; yield return .1f; y = Y - h; Whole(); fx.Bits(X, Y - 60, 10, Palette.Bone, 280); Sfx("clink", 1.2f); fx.Dust(X, Y, 8, look.dust, 160); Take(Rest); yield return .1f; yield break; }
            FacePlayer(); var r = new Box(X - 118, groundY - (high ? 150 : 58), 236, high ? 112 : 56); Warn(r.x, r.y, r.w, r.h, .46f); tele = .46f; Sfx("rustle", 1.2f, .7f); { float xx = x; for (float q = 0; q < .4f / speedMul; q += 1 / 60f) { x = ClX(xx + Sin(q * 16) * 9 * (1 - q / .42f)); yield return null; } x = xx; } apartTo = 0; p.ang = high ? 138 : 186; Take(high ? HighBack : LowBack); yield return .06f; Take(high ? HighSwing : LowSwing, true); Sfx("slash"); Sfx("clink", 1.3f); fx.Ring(cx, groundY - 70, 12, 120, .25f, Palette.Bone); Zone(r.x, r.y, r.w, r.h, .12f); yield return .16f;
        }
        IEnumerator Headfall()
        {
            int n = phase >= 3 ? 3 : phase == 2 ? 2 : 2; for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1; if ((last || phase >= 3 && i == 1) && shelves.Count > 0 && Rnd() < .62f) { var s = shelves[0]; foreach (var q in shelves) if (Abs(q.x - bead.cx) < Abs(s.x - bead.cx)) s = q; yield return Toss(s.x, s.y, .34f); yield return Gather(s.x, s.y, false); yield return Plunge(); yield break; }
                float X = bead.cx + Sign(bead.cx - cx) * Rand(110, 210); if (X < L0 + 60 || X > R0 - 60) X = bead.cx - Sign(bead.cx - cx) * Rand(150, 230); if (last && n > 2) yield return .3f; yield return Toss(Clamp(X, L0 + 60, R0 - 60), groundY, i == 0 ? .46f : .28f); yield return Gather(Clamp(X, L0 + 60, R0 - 60), groundY, i % 2 == 1);
            }
            if (DistX() < 260) yield return Cut(false, .42f, true); open = true; Take(Cleaved); yield return Tug(.9f); open = false; yield return Back();
        }

        // ================================================================= the horse
        bool riding; float lift; Box HorseBox => new Box(cx + facing * 24 - 100, groundY - lift - 150, 200, 122); const float SaddleUp = 58;
        void Unhorse() { if (!riding) return; riding = false; aloft = false; lift = 0; if (horse != null) { horse.Burst(this); horse = null; } noPhysics = false; gravity = 2200; vy = 0; }
        IEnumerator Saddle_()
        {   // it comes up out of the floor under him
            if (riding) yield break; Take(Raise); guard = false; tele = .3f; Sfx("bossRoar", .7f, 1.5f); yield return .18f; horse = new Horse(this); riding = aloft = true; noPhysics = true; gravity = 0; vx = vy = 0; Take(Saddle); fx.Bits(cx, groundY - 20, 12, Palette.Bone, 340); fx.Dust(cx, groundY, 14, look.dust, 240); Sfx("burst", .9f); Shake(6, .3f); for (float q = 0; q < .34f; q += 1 / 60f) { float k = Ease(q / .34f); horse.k = k; y = FloorTop - SaddleUp * k; yield return null; } horse.k = 1; y = FloorTop - SaddleUp;
        }
        IEnumerator Turn(int f) { if (facing == f) yield break; Take(Saddle); for (float q = 0; q < .22f; q += 1 / 60f) { horse.rear = Sin(q / .22f * PI) * .7f; if (q > .1f) facing = f; yield return null; } horse.rear = 0; }
        /// One pass, end to end. He jumps once on the way, and under the jump is the only quiet place in the room.
        IEnumerator Pass(float wind, bool crash)
        {
            float mid = (L0 + R0) / 2; int f = cx < mid ? 1 : -1; yield return Turn(f); float x0 = cx, x1 = f > 0 ? R0 - 96 : L0 + 96, gc = Clamp(bead.cx + Pick(-1, 1) * Rand(40, 150), Min(x0 + f * 330, x1 - f * 330), Max(x0 + f * 330, x1 - f * 330)); if (Abs(x1 - x0) < 700) gc = (x0 + x1) / 2; const float Q = 96; float a = gc - Q, z = gc + Q; Warn(L0, groundY - 214, a - L0, 214, wind); Warn(z, groundY - 214, R0 - z, 214, wind); tele = wind; Take(Saddle); fireK = 1; Sfx("charge", 1.2f, .8f); Sfx("bossRoar", .6f, 1.7f);
            for (float q = 0; q < wind / speedMul; q += 1 / 60f) { float k = Min(1, q / (wind / speedMul)); horse.rear = Sin(Mathf.Pow(k, .7f) * PI); if (k > .75f) Take(Couch); x = ClX(x0 - f * 34 * k); yield return null; } horse.rear = 0; Take(Couch, true); float v = 200, V = 690 * speedMul; bool flew = false; const float G2 = 205; while (f > 0 ? cx < x1 : cx > x1)
            {
                v = Min(V, v + 2600 / 60f); x = ClX(x + f * v / 60); float u = (f * (cx - gc) + G2) / (2 * G2); lift = u > 0 && u < 1 ? 4 * u * (1 - u) * 150 : 0; if (u > 0 && !flew) { flew = true; Sfx("leap", 1.2f, .7f); fx.Dust(cx, groundY, 12, look.dust, 260); } horse.fly = lift > 4 ? 1 : 0; y = FloorTop - SaddleUp - lift; hits.Add(new Box(cx - 84, groundY - lift - 200, 168, 196)); horse.phase += v / 60 * .058f; if (lift < 4) { if (Rnd() < .6f) fx.Dust(cx - f * 60, groundY, 1, look.dust, 220); if ((int)(horse.phase / PI) != horse.beat) { horse.beat = (int)(horse.phase / PI); Sfx("land", .7f, Rand(.8f, 1)); Shake(2.5f, .1f); } } yield return null;
            }
            lift = 0; y = FloorTop - SaddleUp; fireK = 0; horse.fly = 0; Shake(5, .2f); fx.Dust(cx + f * 80, groundY, 12, look.dust, 260); if (!crash) { horse.rear = .5f; yield return .1f; horse.rear = 0; yield break; }
            Sfx("slam", 1.4f); Shake(12, .5f); g.HitStop(.06f); fx.Bits(cx + f * 80, groundY - 90, 18, Palette.Bone, 460); Unhorse(); y = FloorTop - 60; vy = -260; open = true; Take(Reel, true); strikeT = 0; quick = 18; yield return Lunge(-f, 90, .25f); { float xx = x; for (float q = 0; q < 1.6f / speedMul; q += 1 / 60f) { x = ClX(xx + Sin(q * 4) * 10); yield return null; } } open = false; yield return Back(230);
        }
        IEnumerator Ride()
        {
            if (Abs(cx - (L0 + R0) / 2) < arena.w * .22f && !riding) { Take(Rest); int f = cx < (L0 + R0) / 2 ? -1 : 1; yield return LeapTo(f > 0 ? R0 - 130 : L0 + 130, 150, .5f); } yield return Saddle_(); yield return Pass(1, false); yield return Pass(.85f, false); if (phase == 2 && hp < maxHp * .5f) yield return Pass(.8f, false); horse.rear = 0; yield return .3f; yield return Pass(1, true);
        }

        // ================================================================= the last light
        readonly List<Light2D> snuffed = new List<Light2D>(); void lampsBack() { foreach (var l in snuffed) if (l) l.enabled = true; if (snuffed.Count > 0) Mood(phase >= 3 ? "#ff9468" : "#a9b6ff", phase >= 3 ? .62f : .8f, .5f); snuffed.Clear(); }
        /// Vigil: everything goes dark but one candle, and somebody small is carrying it. Walk with it. Outside it he is anywhere, and cuts; and now and then he comes straight through, low.
        IEnumerator Vigil()
        {
            bool P3 = phase >= 3; if (riding) Unhorse(); FacePlayer(); Take(Salute); guard = false; tele = .5f; Sfx("rustle", 1.2f, .5f); yield return .45f; noStagger = true; Mood("#6a76c4", .2f, .4f); foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None)) if (l && l.enabled && l.lightType != Light2D.LightType.Global && !l.transform.IsChildOf(tr) && l.transform.position.x > L0 / 32 - 2 && l.transform.position.x < R0 / 32 + 2 && !l.GetComponentInParent<Camera>() && Abs(l.transform.position.x * 32 - bead.cx) + Abs(-l.transform.position.y * 32 - bead.cy) > 40) { l.enabled = false; snuffed.Add(l); }
            float Rl = P3 ? 100 : 118; int d = bead.cx < (L0 + R0) / 2 ? 1 : -1; bearer = new Bearer(this, Clamp(bead.cx + d * 70, L0 + 130, R0 - 130), Rl) { dir = d }; gone = true; fx.Fluff(cx, cy, 14, Wax, 240); Sfx("rustle", 1, .6f); float now = 0, dark = 0, turnAt = Rand(1.8f, 2.4f), pace = 0, dur = P3 ? 6.6f : 6f; int sweepN = 0; var cuts = P3 ? new[] { 1.7f, 2.9f, 4.4f, 5.1f } : new[] { 1.9f, 3.4f, 4.9f }; float bite = -1, low = -1; Box bb = default, lb = default; int bf = 1, lf = 1; yield return .5f;
            while (now < dur)
            {
                const float S_ = 1 / 60f; now += S_; pace = Min(P3 ? 128 : 104, pace + S_ * 130); bearer.x += bearer.dir * pace * S_; if ((turnAt -= S_) <= 0 || bearer.x < L0 + 120 && bearer.dir < 0 || bearer.x > R0 - 120 && bearer.dir > 0) { bearer.dir = -bearer.dir; pace = 0; turnAt = Rand(1.6f, 2.6f); Sfx("tick", .8f, .8f); }
                // out in the dark
                if (Abs(bead.cx - bearer.x) > Rl + 14) dark += S_; else dark = Max(0, dark - S_ * 2); if (bite < 0 && dark > .3f && low < 0) { bite = .52f; bf = bead.cx < bearer.x ? 1 : -1; bb = new Box(bead.cx - 66, Min(bead.cy - 60, groundY - 118), 132, 116); Warn(bb.x, bb.y, bb.w, bb.h, .52f); gone = false; facing = bf; x = ClX(bead.cx - bf * 96 - w / 2); y = Min(FloorTop, bb.y + bb.h - h); noPhysics = true; vx = vy = 0; depth = depthTo = .5f; Take(HighBack); glintT = .5f; Sfx("clink", .8f); }
                if (bite >= 0 && (bite -= S_) < 0) { Take(HighSwing, true); Sfx("slash"); Zone(bb.x, bb.y, bb.w, bb.h, .1f); dark = 0; hold = .24f; }
                // straight through the light
                if (sweepN < cuts.Length && now > cuts[sweepN] && bite < 0 && hold <= 0) { sweepN++; low = .62f; lf = Pick(-1, 1); if (bearer.x - lf * 330 < L0 + 40 || bearer.x - lf * 330 > R0 - 40) lf = -lf; float c = bearer.x; lb = new Box(Max(L0, c - 300), groundY - 54, Min(R0, c + 300) - Max(L0, c - 300), 52); Warn(lb.x, lb.y, lb.w, lb.h, .62f); Sfx("charge", .9f, 1.2f); gone = false; depth = depthTo = .3f; facing = lf; x = ClX((lf > 0 ? lb.x : lb.x + lb.w) - lf * 20 - w / 2); y = FloorTop; noPhysics = true; Take(Drawback); glintT = .5f; }
                if (low >= 0 && (low -= S_) < 0) { Take(Thrust, true); Sfx("thrust", 1.2f); dash_ = .3f; } if (dash_ > 0) { dash_ -= S_; x = ClX(x + lf * 560 / .3f * S_); hits.Add(Ahead(-70, 190, 54, 52)); bearer.duck = .3f; if (dash_ <= 0) hold = .16f; } if (hold > 0 && (hold -= S_) <= 0) { gone = true; fx.Fluff(cx, cy, 8, Wax, 180); } if (gone) x = ClX(x + Clamp(bearer.x - bearer.dir * 260 - cx, -5, 5)); yield return null;
            }
            // he comes in to put the candle out himself, and cannot get the blade back out of the floor
            yield return .25f; gone = false; depth = .5f; depthTo = 0; y = FloorTop; noPhysics = false; int e = bead.cx < bearer.x ? -1 : 1; x = ClX(bearer.x - e * 150 - w / 2); facing = e; var r = Ahead(-24, 176, 190, 190); Take(Overhead); fireK = 1; tele = .75f; Sfx("charge", 1.3f); Warn(r.x, r.y, r.w, r.h, .75f); yield return .75f; bearer.away = true; bearer.duck = 9; Mood(P3 ? "#ff9468" : "#a9b6ff", P3 ? .62f : .8f, .35f); lampsBack(); noStagger = false; yield return Strike(r);
        }
        float hold, dash_;

        // ================================================================= the wall comes down
        IEnumerator Mount()
        {   // back into the wall. Hooves; round behind it from end to end, and it falls in behind them
            noStagger = inTrans = true; guard = false; vx = 0; foreach (var q in biers) Warn(q.tx * 32, groundY - 96, 160, 96, 2.1f); Sfx("rustle", 1, .5f); yield return Into(); inTrans = true; hittable = false; int f = bead.cx < (L0 + R0) / 2 ? -1 : 1; yield return Along(f > 0 ? L0 + 110 : R0 - 110); facing = f; ablaze = true; fireK = 1; horse = new Horse(this) { back = true, k = 1 }; riding = aloft = true; noPhysics = true; gravity = 0; y = FloorTop - SaddleUp; Take(Saddle); Sfx("bossRoar", 1.2f, 1.3f); Mood("#a9b6ff", .8f, 1.4f); yield return .16f; Take(Couch);
            float v = 300; float end = f > 0 ? R0 - 110 : L0 + 110; while (f > 0 ? cx < end : cx > end) { v = Min(900, v + 40); x = ClX(x + f * v / 60); horse.phase += v / 60 * .058f; foreach (var q in hall) { if (Abs(q.x - cx) < PW * .7f) q.jit = 1.6f; if (!q.down && f * (cx - q.x) > PW * .35f) Topple(q); } if ((int)(horse.phase / PI) != horse.beat) { horse.beat = (int)(horse.phase / PI); Sfx("land", 1, .7f); Shake(4, .12f); } yield return null; }
            Fallen(); behind = false; depth = .4f; depthTo = 0; horse.back = false; Sfx("explode", 1.1f); Shake(12, .5f); g.cam.Punch(1); fx.Bits(cx, groundY - 120, 22, Palette.Bone, 480); fx.Ring(cx, groundY - 90, 20, 300, .6f, Palette.Candle); fireK = 1; for (int i = 0; i < 8; i++) { var a = Blade(i / 7f); fx.Spark(a.x, a.y, 4, Fire_, 280, -1.57f, 2.6f, .2f, .7f); } yield return Turn(-f); horse.rear = 1; Take(Raise); yield return .45f; horse.rear = 0; hittable = true; inTrans = noStagger = false; fireK = 0; Chain("ride", "vigil");
        }

        class Horse
        {
            public float k, rear, phase, fly; public int beat; public bool back; readonly OssuaryKnight o; readonly Transform root, tilt, head; readonly SortingGroup grp; readonly Transform[] th = new Transform[4], sh = new Transform[4]; readonly SpriteRenderer body; float r_; static readonly float[] X = { -1.55f, 1.75f, -1.95f, 2.1f };
            public Horse(OssuaryKnight o)
            {
                this.o = o; root = Kit.Node("horse", o.g.actors); grp = root.gameObject.AddComponent<SortingGroup>(); grp.sortingOrder = Art.Actor; tilt = Kit.Node("tilt", root); SpriteRenderer P(string n, int ord, Transform on) => Art.Put(on, "boss/ossuaryknight.horse_" + n, ord); for (int i = 0; i < 4; i++) { bool far = i < 2; var a = P("thigh", far ? 0 : 6, tilt); var c = P("shank", far ? 1 : 5, a.transform); c.transform.localPosition = new Vector3(0, -1.5f, 0); th[i] = a.transform; sh[i] = c.transform; if (far) a.color = c.color = new Color(.6f, .52f, .58f); }
                head = P("head", 3, tilt).transform; body = P("body", 8, tilt); body.transform.localPosition = new Vector3(0, 3.55f, 0); Step(0);
            }
            public void Step(float dt)
            {
                if (!root) return; grp.sortingOrder = back ? -25 : Art.Actor; root.position = o.gone ? new Vector3(0, -999, 0) : U.W(o.cx + o.facing * 20, o.groundY - o.lift); float sc = back ? .88f : 1; root.localScale = new Vector3((o.facing < 0 ? 1 : -1) * sc, sc * Mathf.Max(.02f, k), 1); r_ = Mathf.Lerp(r_, rear, U.Damp(14, dt)); tilt.localRotation = Quaternion.Euler(0, 0, -r_ * 24); tilt.localPosition = new Vector3(1.9f, 0) - tilt.localRotation * new Vector3(1.9f, 0); float bob = Abs(Sin(phase)) * .16f; body.transform.localPosition = new Vector3(0, 3.55f + bob, 0); body.transform.localRotation = Quaternion.Euler(0, 0, Sin(phase * 1) * 2.5f);
                head.localPosition = new Vector3(-2.55f, 4.15f + bob, 0); head.localRotation = Quaternion.Euler(0, 0, Sin(phase + .6f) * 6 - r_ * 14 + Sin(o.age * 2) * 2); for (int i = 0; i < 4; i++) { bool fr = i % 2 == 0; float ph = phase + (i < 2 ? .7f : 0) + (fr ? 0 : 2.2f), run = Mathf.Clamp01(phase * 3), a = Sin(ph) * 40 * run + (fr ? -r_ * 50 : r_ * 20), b = Mathf.Max(0, Sin(ph + 1.4f)) * 62 * run + (fr ? r_ * 80 : 0); if (fly > 0) { a = fr ? -62 : 58; b = fr ? 46 : 16; } th[i].localPosition = new Vector3(X[i], 3.05f + bob, 0); th[i].localRotation = Quaternion.Euler(0, 0, a); sh[i].localRotation = Quaternion.Euler(0, 0, b * (fr ? 1 : 1) - (run == 0 && r_ < .05f ? 0 : 4)); }
            }
            public void Burst(OssuaryKnight o) { if (!root) return; o.fx.Bits(o.cx, o.groundY - 90, 16, Palette.Bone, 420); foreach (var r in root.GetComponentsInChildren<SpriteRenderer>()) o.Litter(r, U.Rand(-260, 260), U.Rand(-420, -160)); Kill(); }
            public void Kill() { if (root) Kit.Kill(root.gameObject); }
        }
        /// One of the small dead, with the last candle. It walks its round whatever is going on.
        class Bearer
        {
            public float x, duck; public int dir = 1; public bool away, gone; readonly OssuaryKnight o; readonly Transform root, flame, inner; readonly Transform[] leg = new Transform[2]; readonly Light2D lamp; readonly SpriteRenderer pool; float k, turn, age; readonly float R;
            public Bearer(OssuaryKnight o, float X, float R)
            {
                this.o = o; x = X; this.R = R; root = Kit.Node("bearer", o.g.actors); var gr = root.gameObject.AddComponent<SortingGroup>(); gr.sortingOrder = Art.Actor - 1; inner = Kit.Node("inner", root); for (int i = 0; i < 2; i++) leg[i] = Art.Put(inner, "boss/ossuaryknight.bearer_leg", i, new Vector2(i * .5f - .12f, .85f)).transform; Art.Put(inner, "boss/ossuaryknight.bearer", 2, new Vector2(0, .3f)); flame = Art.Put(inner, "boss/ossuaryknight.flame", 3, new Vector2(-.59f, 3.42f), .34f, 0, false).transform; lamp = Art.Lamp(root, Glow_, 0, R / 32 * 1.9f, new Vector2(0, 2)); pool = Art.Put(root, "fx/soft", -1, new Vector2(0, .05f), 1, 0, false); pool.color = Color.clear; Step(0);
            }
            public void Step(float dt)
            {
                if (!root) return; age += dt; k = Mathf.MoveTowards(k, away ? 0 : 1, dt * (away ? 1.6f : 2.6f)); if (away && k <= 0) gone = true; duck = Mathf.Max(0, duck - dt); turn = Mathf.MoveTowards(turn, -dir, dt * 9); float fl = Mathf.Abs(turn) < .2f ? .2f : turn; root.position = U.W(x, o.groundY); float w = age * 9; inner.localScale = new Vector3(fl, Mathf.Clamp01(k * 1.4f) * (duck > 0 ? .72f : 1), 1); inner.localPosition = new Vector3(0, Abs(Sin(w)) * .06f, 0); inner.localRotation = Quaternion.Euler(0, 0, Sin(w) * 2.5f * dir); for (int i = 0; i < 2; i++) leg[i].localRotation = Quaternion.Euler(0, 0, Sin(w + i * PI) * 26);
                float f = 1 + Sin(age * 14) * .07f; flame.localScale = new Vector3(.36f / f, .36f * f, 1); lamp.intensity = k * 2.1f * f; pool.color = Glow_.A(.34f * k * f); pool.transform.localScale = new Vector3(R / 32 * 1.25f, .9f, 1);
            }
            public void Kill() { if (root) Kit.Kill(root.gameObject); }
        }

      
        /// Drawn last: the head wherever it has got to, and the bones on the floor.
        void Apart(Vector2 neck)
        {
            if (apart <= 0 && !headOff) return; float e = Ease(Mathf.Clamp01(apart)); var hl = (Vector2)rig.root.InverseTransformPoint(U.W(hd.x, hd.y)); var hq = Quaternion.Euler(0, 0, facing < 0 ? hs : -hs);
            int i = 0; foreach (Transform q in rig.root)
            {
                i = (i + 1) % 40; if (q == floor.transform) continue; if (head_.Contains(q)) { if (headOff) { var rel = (Vector2)q.localPosition - neck; float back = apartTo == 0 ? 1 - e : 0; q.localPosition = Vector2.Lerp(hl + (Vector2)(hq * rel), q.localPosition, back); q.localRotation = hq * q.localRotation; } continue; }
                if (e <= 0) continue; string n = q.name; if (n.EndsWith(".glow")) { var sr = q.GetComponent<SpriteRenderer>(); if (sr) sr.enabled = false; continue; } bool cloth = n.EndsWith("cloak") || n.EndsWith("tabard") || n.EndsWith("shield") || n.EndsWith("chip"), blade = n.EndsWith("sword"); float base_ = rig.root.InverseTransformPoint(U.W(cx, groundY)).y, wob = Sin(age * 30 + i) * .1f; var to = new Vector2(sx_[i] * (blade ? .3f : 1), base_ + (n.EndsWith("torso") ? 1.05f : n.Contains("pauldron") ? .85f : n.Contains("shield") ? .9f : n.Contains("helm") || n.Contains("skull") ? .6f : .24f + (i % 3) * .12f) + Abs(wob)); q.localPosition = Vector2.Lerp(q.localPosition, to, e); q.localRotation = Quaternion.Slerp(q.localRotation, Quaternion.Euler(0, 0, blade ? 0 : cloth ? 80 : sr_[i] + wob * 200), e); if (cloth) q.localScale = Vector3.Lerp(q.localScale, new Vector3(.3f, .45f, 1), e);
            }
        }

        // ================================================================= the puppet
        readonly List<Transform> trunk = new List<Transform>(), head_ = new List<Transform>(); readonly Transform[] flames = new Transform[3]; readonly float[] lit = new float[3]; readonly Vector2[] foot = new Vector2[2], from_ = new Vector2[2]; readonly float[] step_ = new float[2]; SpriteMask floor; Sweep sweep; float lastAng; Vector2 lastHand; Vector2 wasAt; float cape, vk;
        const float Ankle = .353f, UpperArm = 1.147f, ForeArm = 1.1f, Thigh = 1.333f, Shin = 1.367f; static readonly Vector2 Waist = new Vector2(0, 2.7f), Neck = new Vector2(-.213f, 4.707f), ShF = new Vector2(-.55f, 4.5f), ShN = new Vector2(.59f, 4.47f); static readonly Vector2[] Hip = { new Vector2(-.2f, 2.6f), new Vector2(.25f, 2.6f) };
        static Vector2 Spin(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Cos(a), s = Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); } Vector2 Off => new Vector2(-p.shift, -p.drop + Sin(age * 2.4f) * .035f); Vector2 Bd(Vector2 q) => Spin(q - Waist, p.lean) + Waist + Off;
        protected override void Draw(float dt)
        {
            if (rig == null) return; var now = (Vector2)tr.position; var moved = now - wasAt; wasAt = now; if (moved.sqrMagnitude > 4) moved = default; rig.root.localScale = Vector3.one * (1 - .13f * depth); rig.root.localPosition = new Vector3(0, .3f * depth - (gone ? 80 : 0), 0); if (shown != depth) { shown = depth; rig.Tint(Color.Lerp(Color.white, new Color(.52f, .45f, .55f), depth)); } int ord = behind || depth > .55f ? -25 : Art.Actor + 1; if (grp && grp.sortingOrder != ord) grp.sortingOrder = ord; float s = facing < 0 ? 1 : -1; bool asleep = mode == "dormant", dying = mode == "dying"; var br = Quaternion.Euler(0, 0, p.lean);
            foreach (var q in trunk) { q.localPosition = Bd(q.localPosition); if (q.name.EndsWith("tabard")) q.localRotation *= Quaternion.Euler(0, 0, cape * .4f + p.lean * .15f); else q.localRotation = br * q.localRotation; }
            float nod = p.head + Sin(age * 1.8f) * 1.3f - rig.look.y * 5; var hr = Quaternion.Euler(0, 0, nod + p.lean * .55f); var neck = Bd(Neck); foreach (var q in head_) { q.localPosition = neck + Spin((Vector2)q.localPosition - Neck, nod + p.lean * .55f); q.localRotation = hr * q.localRotation; } if (stunned || dying) rig["jaw"].localRotation *= Quaternion.Euler(0, 0, 13);
            // sword arm
            float tremble = tele > 0 ? Sin(age * 60) * .025f : 0; var hand = new Vector2(-p.hx + tremble, p.hy + Sin(age * 2.4f) * .02f); var sh = Bd(ShF); hand = sh + Vector2.ClampMagnitude(hand - sh, UpperArm + ForeArm - .04f); Limb("armA", "armB", sh, hand, UpperArm, ForeArm, 1); var sr = Quaternion.Euler(0, 0, -p.ang); var dir = new Vector2(-Cos(p.ang * Mathf.Deg2Rad), Sin(p.ang * Mathf.Deg2Rad)); foreach (var n in new[] { "sword", "fist", "fire.glow" }) { var q = rig[n]; q.localPosition = hand; q.localRotation = sr; }
            var fire = rig.Sprite("fire.glow"); fire.enabled = fireV > .03f; float fl = .5f + fireV * .6f; fire.color = Color.white.A(Mathf.Clamp01(fireV * 2)); fire.transform.localScale = new Vector3(1 + Sin(age * 31) * .012f, fl * (1 + Sin(age * 23) * .1f), 1); var gl = rig.Sprite("glint.glow"); gl.enabled = glintT > 0; if (glintT > 0) { gl.transform.localPosition = hand + dir * 3.3f; gl.transform.localRotation = Quaternion.Euler(0, 0, age * 120); gl.transform.localScale = Vector3.one * Sin(Mathf.Clamp01(glintT / .5f) * PI) * 1.1f; }
            strikeT -= dt; bool stab = t == Thrust; if (strikeT > 0 && t != Bash_ && t != Buried) { bool lowly = t == LowSwing; float keep = U.W(0, groundY).y + .62f; sweep.width = stab ? .55f : lowly ? 1.15f : 2.2f; for (int i = 1; i <= 6; i++) { float k = i / 6f, an = (lastAng + Mathf.DeltaAngle(lastAng, p.ang) * k) * Mathf.Deg2Rad; var w0 = rig.root.TransformPoint(Vector2.Lerp(lastHand, hand, k) + new Vector2(-Cos(an), Sin(an)) * (stab ? 3.9f : lowly ? 3.4f : 2.95f)); if (lowly && w0.y < keep) w0.y = keep; sweep.Add(w0, age); } } lastAng = p.ang; lastHand = hand; sweep.Draw(age, Color.Lerp(Color.white, new Color(1, .72f, .36f), fireV));
            // shield arm, or both hands on the hilt
            var ns = Bd(ShN); var hold = shieldless ? hand - dir * .42f : new Vector2(-p.sx + (jolt > 0 ? .16f : 0), p.sy - (t.own ? 0 : p.drop * .7f)); var reach = ns + Vector2.ClampMagnitude(hold - ns, UpperArm + ForeArm - .04f); Limb("shA", "shB", ns, reach, UpperArm, ForeArm, 1); var grip = rig.Sprite("grip"); grip.enabled = shieldless; grip.transform.localPosition = reach; grip.transform.localRotation = sr;
            foreach (var n in new[] { "shield", "chip" }) { var q = rig[n]; q.localPosition = hold; q.localRotation = Quaternion.Euler(0, 0, p.sr + (jolt > 0 ? -5 : 0)); } rig.Sprite("shield").enabled = !shieldless; rig.Sprite("chip").enabled = !shieldless && phase >= 2;
            // legs: a planted foot stays where it is until he has to move it
            for (int i = 0; i < 2; i++)
            {
                var want = new Vector2(i == 0 ? -p.ff : p.fb, Ankle); float lift = 0; if (aloft) { want = new Vector2(i == 0 ? -.35f : .75f, i == 0 ? .95f : .5f); foot[i] = Vector2.Lerp(foot[i], want, U.Damp(14, dt)); step_[i] = 0; } else { foot[i].y = Mathf.MoveTowards(foot[i].y, Ankle, dt * 14); foot[i].x -= moved.x * s; from_[i].x -= moved.x * s; float off = Abs(want.x - foot[i].x); if (step_[i] > 0) { step_[i] -= dt / (off > 1.2f ? .09f : .17f); float k = Mathf.Clamp01(1 - step_[i]); foot[i] = Vector2.Lerp(from_[i], want, k * k * (3 - 2 * k)); lift = Sin(k * PI) * .28f; if (step_[i] <= 0 && Abs(vx) > 20) Sfx("tick", .5f, .7f); } else if (off > (step_[1 - i] > 0 ? .9f : .3f)) { step_[i] = 1; from_[i] = foot[i]; } if (off > 2.6f) { foot[i] = want; step_[i] = 0; } }
                string n = i == 0 ? "F" : "N"; var hip = Hip[i] + Off; var an = foot[i] + new Vector2(0, lift); Limb("thigh" + n, "shin" + n, hip, an, Thigh, Shin, -1); var bt = rig["boot" + n]; float L = Mathf.Min((an - hip).magnitude, Thigh + Shin - .02f); bt.localPosition = hip + (an - hip).normalized * L; float heel = i == 1 && p.fb > 1.5f ? 48 : 0; bt.localRotation = Quaternion.Euler(0, 0, aloft ? 28 : lift * 40 + heel); if (heel > 0) bt.localPosition += new Vector3(0, .34f, 0);
            }
            // the cloak trails, and never goes through the floor
            float push = Mathf.Clamp(-moved.x * s / Max(dt, .008f) * 2.2f, -20, 34); cape = Mathf.Lerp(cape, push + (aloft ? 16 : 0) + Sin(age * 1.6f) * 1.6f, U.Damp(7, dt)); vk = Mathf.Lerp(vk, Mathf.Clamp(-moved.y / Max(dt, .008f) * .016f, -.1f, .45f), U.Damp(9, dt)); { var q = rig["cloak"]; var a = Bd(q.localPosition); q.localPosition = a; q.localRotation = Quaternion.Euler(0, 0, cape + p.lean * .3f + Mathf.Max(0, vk) * 30); q.localScale = new Vector3(1 + p.drop * .1f, Mathf.Clamp((a.y + (aloft ? .2f : 0)) / 4.52f, .4f, 1.1f) * (1 - Mathf.Max(0, vk) * .5f), 1); var hm = rig["hem.glow"]; hm.localPosition = a + (Vector2)(q.localRotation * Vector3.Scale(new Vector3(.73f, -4.1f, 0), q.localScale)); hm.localRotation = q.localRotation; }
            // what is left of him, phase by phase
            float al = asleep ? .08f : Mathf.Clamp01(wake) * (dying ? Mathf.Clamp01(1.2f - dieT * .7f) : 1); bool flare = tele > 0 || parryOn || fireV > .8f; rig.Sprite("eyes.glow").color = Color.white.A(al * (stunned ? .2f : flare ? 1 : .55f)); foreach (var n in new[] { "eye1", "eye2" }) { var e = rig[n]; float k = Mathf.Max(.05f, al) * (stunned ? .55f : flare ? 1.2f : 1); e.localScale = new Vector3(e.localScale.x * k, e.localScale.y * k, 1); }
            rig.Sprite("helm").enabled = helmed; rig.Sprite("broken").enabled = !helmed; var py = rig.Sprite("pyre.flame"); py.enabled = !helmed; if (!helmed) { float k = al * (flare ? 1.18f : 1); py.transform.localScale = new Vector3(k * (1 + Sin(age * 15) * .05f), k * (1 + Sin(age * 19) * .1f), 1); py.transform.localRotation *= Quaternion.Euler(0, 0, -cape * .5f + Sin(age * 9) * 3); } var hem = rig.Sprite("hem.glow"); hem.enabled = shieldless; hem.color = Color.white.A(al * (.8f + .2f * Sin(age * 17)));
            for (int i = 0; i < 3; i++) { bool on = i == 2 || !asleep && wake > .6f; if (dying) on = dieT < .5f + i * .5f; if (i == 0 && !helmed) on = false; lit[i] = Mathf.MoveTowards(lit[i], on ? 1 : 0, dt * 3); float k = (i == 2 ? .42f : .4f) * lit[i] * (asleep ? .5f : 1 + fireV * .5f + (phase >= 3 ? .25f : 0)) * (open ? .75f : 1), w1 = 1 + Sin(age * 14 + i * 2) * .08f; flames[i].gameObject.SetActive(k > .02f); flames[i].localScale = new Vector3(k / w1, k * w1, 1); flames[i].rotation = Quaternion.Euler(0, 0, Mathf.Clamp(moved.x / Max(dt, .008f) * 1.6f, -36, 36) + Sin(age * 6 + i) * 4); }
            floor.transform.position = new Vector3(now.x, U.W(0, groundY).y - 3.02f, 0); var fs = floor.sprite.bounds.size; floor.transform.localScale = new Vector3(16 / fs.x, 6 / fs.y, 1); floor.transform.rotation = Quaternion.identity; Apart(neck);
        }
        /// Two bones from A to B. side 1: the joint hangs back and down, like an elbow; -1: forward, like a knee.
        void Limb(string a, string b_, Vector2 A, Vector2 B, float la, float lb, int side)
        {
            var d = B - A; float L = Mathf.Max(.01f, d.magnitude), l = Mathf.Clamp(L, Abs(la - lb) + .05f, la + lb - .02f); d /= L; float m = (la * la - lb * lb + l * l) / (2 * l), hh = Mathf.Sqrt(Mathf.Max(0, la * la - m * m)); var N1 = A + d * m + new Vector2(-d.y, d.x) * hh; var N2 = A + d * m - new Vector2(-d.y, d.x) * hh; bool first = side < 0 ? N1.x < N2.x : N1.y - N1.x * .5f < N2.y - N2.x * .5f; var N = first ? N1 : N2; var T = A + d * l;
            var p1 = rig[a]; p1.localPosition = A; p1.localRotation = Quaternion.Euler(0, 0, Atan2(N.x - A.x, A.y - N.y) * Mathf.Rad2Deg); var p2 = rig[b_]; p2.localPosition = N; p2.localRotation = Quaternion.Euler(0, 0, Atan2(T.x - N.x, N.y - T.y) * Mathf.Rad2Deg);
        }

        // ================================================================= what he leaves about
        /// A brush stroke of light behind a blade.
        class Sweep
        {
            readonly LineRenderer l; readonly List<Vector3> pts = new List<Vector3>(); readonly List<float> at = new List<float>(); readonly Vector3[] buf = new Vector3[40]; public float width;
            public Sweep(Transform parent, string art, float width) { this.width = width; l = Art.Thread(parent, .1f, Art.Actor + 9); l.sharedMaterial = Art.TexMat(art); l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; l.numCapVertices = 0; l.numCornerVertices = 0; l.widthCurve = new AnimationCurve(new Keyframe(0, .25f), new Keyframe(.5f, .8f), new Keyframe(1, 1)); l.enabled = false; }
            public void Clear() { pts.Clear(); at.Clear(); } public void Add(Vector3 q, float now) { if (pts.Count > 0 && (pts[pts.Count - 1] - q).sqrMagnitude < .004f) return; if (pts.Count == 40) { pts.RemoveAt(0); at.RemoveAt(0); } pts.Add(q); at.Add(now); }
            public void Draw(float now, Color c) { while (at.Count > 0 && now - at[0] > .15f) { at.RemoveAt(0); pts.RemoveAt(0); } l.enabled = pts.Count > 2; if (!l.enabled) return; pts.CopyTo(buf); l.positionCount = pts.Count; l.SetPositions(buf); l.widthMultiplier = width; l.startColor = l.endColor = c.A(Mathf.Clamp01(1.1f - (now - at[at.Count - 1]) * 7) * .8f); }
            public void Kill() { if (l) Kit.Kill(l.gameObject); }
        }
        /// Burning wax on the floor, or an arm of the sealed dead in a column of fire.
        class Hot : Ent
        {
            readonly float life; readonly bool arm; readonly SpriteRenderer pic; readonly Transform[] fl = new Transform[3]; readonly Box hot; readonly OssuaryKnight o;
            public Hot(OssuaryKnight o, float X, float Y, float W, float H, float life, bool arm) : base(o.g, X - W / 2, Y - H, W, H, "hot") { this.o = o; this.life = life; this.arm = arm; hot = b; pic = Art.Put(tr, arm ? "shot/ossuaryknight_pillar" : "shot/ossuaryknight_pool", Art.Actor + 7, default, .1f, 0, !arm); if (arm) { pic.flipX = Rnd() < .5f; g.fx.Spark(X, Y, 8, Palette.Candle, 420, -1.57f, .9f, .2f, .5f); } else for (int i = 0; i < 3; i++) fl[i] = Art.Put(tr, "boss/ossuaryknight.flame", Art.Actor + 8, new Vector2((i - 1) * .56f, .14f), .3f, 0, false).transform; }
            public override bool Harmful => age > .04f && life - age > .08f; public override IEnumerable<Box> HitBoxes() { yield return hot; } public override void Step(float dt) { if (age >= life || o.mode != "fight") dead = true; }
            public override void Render(float a, float dt)
            {
                base.Render(a, dt); float up = Mathf.Clamp01(age * (arm ? 13 : 9)), end = Mathf.Clamp01((life - age) * (arm ? 8 : 4)); pic.color = (arm ? Color.white : Glow_).A(end); if (arm) { up = 1 - (1 - up) * (1 - up); pic.transform.localScale = new Vector3(.95f * (.7f + .3f * end) * (1 + Sin(age * 50) * .03f), .92f * up, 1); return; }
                pic.transform.localScale = new Vector3(.74f * up, .8f * up, 1); for (int i = 0; i < 3; i++) { float k = (.62f + .12f * Sin(age * 19 + i * 2)) * up * end * (i == 1 ? 1.2f : 1); fl[i].localScale = new Vector3(k, k * (1 + .15f * Sin(age * 23 + i)), 1); }
            }
        }
        /// The tallow shield, hurled. It stays where it strikes.
        class Thrown : Ent
        {
            readonly OssuaryKnight o; readonly SpriteRenderer pic; bool stuck; float spin, shake;
            public Thrown(OssuaryKnight o, float X, float Y, float VX, float VY) : base(o.g, X - 22, Y - 22, 44, 44, "shield") { this.o = o; vx = VX; vy = VY; pic = Art.Put(tr, "shot/ossuaryknight_shield", Art.Actor + 7, new Vector2(0, .69f), .92f); }
            public override bool Harmful => !stuck; public override IEnumerable<Box> HitBoxes() { yield return new Box(x + 4, y + 4, 36, 36); }
            public override void Step(float dt)
            {
                shake -= dt; if (o.dead) { dead = true; g.fx.Fluff(cx, cy, 10, Wax, 220); return; } if (stuck) return; spin += dt * 900 * (vx < 0 ? 1 : -1); if (Rnd() < .5f) g.fx.Fluff(cx, cy, 1, Wax, 60, 0, TAU, .14f, .4f); bool hx = room.MoveX(ref b, vx * dt); int hy = room.MoveY(ref b, vy * dt, true); if (!hx && hy == 0 && age < 3) return;
                stuck = true; shake = .3f; spin = hx ? vx < 0 ? 74 : -74 : vx < 0 ? 16 : -16; g.snd.Play("slam"); g.cam.AddTrauma(.35f); g.fx.Fluff(cx, cy, 12, Wax, 260); g.fx.Bits(cx, cy, 6, Palette.Bone, 300); pic.sortingOrder = Art.Actor - 2; pic.transform.localPosition = new Vector3(0, hx ? .69f : 1.35f, 0);
            }
            public override void Render(float a, float dt) { base.Render(a, dt); pic.transform.localRotation = Quaternion.Euler(0, 0, spin + (shake > 0 ? Sin(age * 70) * shake * 30 : 0)); }
        }
    }
}
