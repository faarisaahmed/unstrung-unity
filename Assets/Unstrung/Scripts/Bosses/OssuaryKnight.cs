using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Last of the Wax Guard: a skeleton in thimble-tin, still standing his watch over the sealed dead, a candle where his heart was.
    /// He fences like a gentleman with half a pair of shears. First the shield, then the fire, and last of all no shield at all.
    [BossId("ossuaryknight")]
    public class OssuaryKnight : Boss
    {
        static readonly Color Glow_ = new Color(1, .78f, .5f), Wax = new Color(.95f, .87f, .69f), Fire_ = new Color(1, .7f, .35f), Steel_ = new Color(1, .93f, .78f);
        bool guard, shieldless, ablaze, parryOn, parried, interruptible, counterQ, inTrans, autoFace, open, helmed = true, aloft; int blocked; float strikeT, turnT, jolt, glintT, fireK, fireV, wake;

        /// A stance. Lengths in drawing units, x forward; blade angle in degrees, 0 level ahead, 90 straight up.
        class Pose { public float hx, hy, ang, lean, drop, shift, ff, fb, head, sx, sy, sr; public bool own; public Pose(float hx, float hy, float ang, float lean, float drop, float shift, float ff, float fb, float head = 0, float sx = 0, float sy = 0, float sr = 0) { this.hx = hx; this.hy = hy; this.ang = ang; this.lean = lean; this.drop = drop; this.shift = shift; this.ff = ff; this.fb = fb; this.head = head; this.sx = sx; this.sy = sy; this.sr = sr; own = sx != 0; } }
        static readonly Pose Rest = new Pose(.95f, 2.75f, -30, 3, .15f, 0, .6f, .65f), Kneel = new Pose(1.6f, 3.3f, -72, 12, 1.12f, 0, .8f, 1.75f, 18, -.75f, 1.7f, -20), Raise = new Pose(-.3f, 5.2f, 130, -5, .75f, 0, .7f, .7f, -6), Overhead = new Pose(.1f, 5.9f, 112, -9, 0, -.15f, .6f, .85f, -8), Cleaved = new Pose(1.75f, 1.75f, -24, 24, .8f, .35f, 1.3f, 1.1f, 6), Plant = new Pose(1.6f, 3.3f, -80, 12, .5f, .1f, 1, .9f, 10),
            Drawback = new Pose(-1, 2.05f, -3, -2, .8f, -.35f, 1, 1.1f, 2), Thrust = new Pose(1.75f, 1.6f, -5, 24, .95f, .45f, 1.6f, 1.3f, -12), LowBack = new Pose(-.9f, 2, 186, 12, .6f, 0, .95f, .9f, 0), LowSwing = new Pose(1.45f, 1.6f, -14, 18, .85f, .25f, 1.3f, 1.05f, -4), HighBack = new Pose(-.7f, 4.75f, 138, -8, .1f, -.1f, .7f, .85f, -4), HighSwing = new Pose(1.55f, 3.7f, 2, 14, .35f, .2f, 1.15f, .9f, 2),
            Salute = new Pose(1.05f, 3.5f, 88, -3, .3f, -.05f, .75f, .75f, 4), Dive = new Pose(.25f, 2.7f, -90, 14, 0, 0, .45f, .55f, 18), Buried = new Pose(1.4f, 2.4f, -78, 20, 1, .1f, 1, 1.1f, 12), BashBack = new Pose(-.75f, 2.3f, -30, -7, .45f, -.35f, .9f, .9f, 0, .5f, 3, -7), Bash_ = new Pose(-.9f, 2.4f, -24, 20, .55f, .5f, 1.5f, 1.15f, -8, 2.2f, 2.95f, 8), Reel = new Pose(.95f, 1.95f, -29, -15, .6f, -.25f, .5f, 1.05f, -20, -1.05f, 2.1f, -34);
        Pose t = Kneel; float quick = 14; readonly Pose p = new Pose(1.6f, 3.3f, -72, 12, 1.12f, 0, .8f, 1.75f, 18, -.75f, 1.7f, -20);
        float goal = -72; void Take(Pose q, bool strike = false) { t = q; goal = p.ang + Mathf.DeltaAngle(p.ang, q.ang); if (strike) { if (q == LowSwing) while (goal < p.ang) goal += 360; else while (goal > p.ang + 20) goal -= 360; } quick = strike ? 42 : 14; strikeT = strike ? .24f : 0; if (strike) sweep?.Clear(); } void Raised() => guard = !shieldless;

        public OssuaryKnight(Game g, Marker m) : base(g, m, new BossCfg { id = "ossuaryknight", music = "boss", w = 80, h = 160, stagger = 50, staggerWindow = 2.2f, staggerTime = 1.3f, glints = 200, introTime = 2.5f, warn = new Color(1, .83f, .63f) })
        {
            if (dead) return; Lit(240, null, 1, new Vector2(0, 3.4f)); if (rig == null) return; foreach (var n in new[] { "torso", "tabard", "pauldron", "pauldronF" }) trunk.Add(rig[n]); foreach (var n in new[] { "pyre.flame", "hornb", "jaw", "skull", "broken", "eyes.glow", "eye1", "eye2", "helm", "horna" }) head_.Add(rig[n]);
            Transform Lick(string on, float X, float Y) => Art.Put(rig[on], "boss/ossuaryknight.flame", rig.Sprite(on).sortingOrder, new Vector2(X, Y), 1, 0, false).transform; flames[0] = Lick("helm", .2f, 1.34f); flames[1] = Lick("pauldron", .35f, .86f); flames[2] = Lick("torso", -.19f, 1.13f);
            sweep = new Sweep(g.actors, "shot/ossuaryknight_sweep", 2.3f);
            // whatever he drives into the floor goes into it
            floor = Kit.Node("floor", rig.root).gameObject.AddComponent<SpriteMask>(); floor.sprite = Art.Get("fx/white"); foreach (var n in new[] { "sword", "fire.glow", "cloak", "tabard" }) rig.Sprite(n).maskInteraction = SpriteMaskInteraction.VisibleOutsideMask; foot[0] = new Vector2(-.75f, Ankle); foot[1] = new Vector2(1.75f, Ankle);
        }

        public override void Gone() => sweep?.Kill();

        // ================================================================= body
        float L0 => arena.x; float R0 => arena.x + arena.w; float FloorTop => groundY - h; float SF => speedMul / 60; float Front => facing > 0 ? x + w : x; float ClX(float X) => Clamp(X, L0, R0 - w); static float Ease(float k) => k < .5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2; float Tempo => shieldless ? .84f : 1;
        /// a box before him, `top` pixels up from the floor
        Box Ahead(float off, float reach, float top, float H, float step = 0) => new Box(Clamp(facing > 0 ? x + w + off + step : x - off - reach - step, L0, R0 - reach), groundY - top, reach, H);
        /// a point on the blade: 0 the hand, 1 the tip
        Vector2 Blade(float q) { float a = p.ang * Mathf.Deg2Rad; return new Vector2(cx + (p.hx + Cos(a) * 4.1f * q) * 32 * facing, y + h - (p.hy + Sin(a) * 4.1f * q) * 32); }
        protected override Box BodyBox() => new Box(cx - 30, y - 18 + p.drop * 30, 60, h + 18 - p.drop * 30);
        public override IEnumerable<Box> HurtBoxes() { yield return BodyBox(); yield return Lump("torso", 0, 1, 62, 62); yield return Lump("skull", -.05f, .75f, 52, 52); }
        public override IEnumerable<Box> HitBoxes() { if (dead) yield break; if (!stunned && !open) yield return new Box(x + 18, y + 14 + p.drop * 24, w - 36, h - 14 - p.drop * 24); foreach (var q in hits) yield return q; }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(quick, dt), sk = U.Damp(t.own || !guard ? 13 : 16, dt); void E(ref float v, float to, float by) => v += (to - v) * by;
            E(ref p.hx, t.hx, k); E(ref p.hy, t.hy, k); p.ang += (goal - p.ang) * k; E(ref p.lean, t.lean, k); E(ref p.drop, t.drop, k); E(ref p.shift, t.shift, k); E(ref p.ff, t.ff, k); E(ref p.fb, t.fb, k); E(ref p.head, t.head, k);
            bool up = guard && !shieldless; E(ref p.sx, t.own ? t.sx : up ? 1.3f : -.75f, sk); E(ref p.sy, t.own ? t.sy : up ? 3.05f : 2.35f, sk); E(ref p.sr, t.own ? t.sr : up ? 3 : -30, sk); jolt -= dt; glintT -= dt;
            fireV += (Max(fireK, ablaze && mode != "dying" ? .5f : 0) - fireV) * U.Damp(8, dt); if (mode is not ("fight" or "intro")) return; if (fireV > .3f && Rnd() < .2f + fireV * .4f) { var a = Blade(Rand(.25f, 1)); fx.Spark(a.x, a.y, 1, Fire_, 70, -1.57f, 1.2f, .15f, .55f); } if (!helmed && Rnd() < .4f) fx.Spark(cx + facing * 10, y - 40, 1, Fire_, 130, -1.57f, .9f, .16f, .6f);
        }
        protected override void OnStart() => FacePlayer();
        protected override void IntroUpdate(float dt, float at)
        {   // he gets to his feet, and salutes
            wake = Mathf.Clamp01(at / .9f); bool Now(float q) => at > q && at - dt <= q; if (Now(.6f)) { Take(Rest); quick = 5; Sfx("clink"); Shake(3); fx.Dust(cx, groundY, 8, look.dust, 90); } if (Now(1.25f)) { Take(Salute); Sfx("slash", .7f); glintT = .5f; } if (Now(2.1f)) { Take(Rest); Raised(); Sfx("clink"); g.cam.Punch(.6f); }
        }
        protected override void OnInterrupt() { parryOn = interruptible = autoFace = counterQ = inTrans = open = noStagger = aloft = false; Raised(); Take(Rest); fireK = 0; tele = 0; if (y > FloorTop - 2) y = FloorTop; }
        protected override IEnumerator Staggered() { guard = false; open = true; Take(Reel, true); quick = 20; strikeT = 0; fx.Fluff(cx, y + 20, 8, Wax, 260); yield return base.Staggered(); }
        protected override void OnRecover() { open = false; Take(Rest); Raised(); }
        protected override void OnDeath() { parryOn = guard = false; fireK = 0; Take(Kneel); quick = 5; g.cam.focus = new Vector2(cx, groundY - 90); g.cam.focusZoom = .72f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The watch is relieved", "He leans his sword on the wall, like anyone at the end of a shift."); }
        protected override void OnPhase(int n) { speedMul *= 1.05f; Interrupt(n == 2 ? Kindle() : Unbound()); }
        protected override void Think(float dt)
        {
            if (autoFace) { if (DirTo() != facing) { if ((turnT += dt) > .28f) { facing = -facing; turnT = 0; } } else turnT = 0; } if (counterQ && interruptible) { counterQ = interruptible = false; Interrupt(BashCore(true)); }
        }

        /// The tallow shield turns a level Bonk from the front. In the salute, any blow at all is what he wants.
        protected override bool Shielded(int dir)
        {
            if (parryOn) { Provoked(); return true; } if (!guard || shieldless || dir == 0 || (bead.cx < cx ? -1 : 1) != facing) return false;
            jolt = .16f; bead.Knock(facing * 320, .1f); float X = cx + facing * 62; fx.Fluff(X, bead.cy, 4, Wax, 200, facing > 0 ? 0 : PI, 2, .18f, .5f); fx.Spark(X, bead.cy, 6, Fire_, 260); if (++blocked >= 2) { blocked = 0; counterQ = true; } return true;
        }
        void Provoked() { parried = true; glintT = .35f; var a = Blade(.4f); fx.Spark(a.x, a.y, 14, Steel_, 380); fx.Ring(a.x, a.y, 6, 70, .25f, Palette.Candle); }
        public override void Hurt(float dmg, int dir, string src) { if (parryOn && src == "spell" && mode == "fight") { Provoked(); Sfx("clink"); return; } base.Hurt(dmg, dir, src); }
        protected override void OnHurt(float dmg, string src) { if (DirTo() != facing) turnT = Max(turnT, .14f); }

        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = phase >= 2, P3 = phase >= 3; yield return new Attack("advance", Advance, d > 260 ? 2.2f : .3f); yield return new Attack("string", String, d < 300 ? 3.4f : .7f); yield return new Attack("feint", Feint, d < 340 ? 1.8f : .4f); yield return new Attack("thrust", LongThrust, d > 220 ? 2.6f : .9f); yield return new Attack("riposte", Riposte, d < 300 ? 1.4f : .3f); yield return new Attack("cleave", Cleave, d < 300 ? 1.6f : .6f);
            yield return new Attack("bash", () => BashCore(false), !shieldless && d < 170 ? 1.8f : 0); yield return new Attack("arcs", Arcs, P2 ? d > 220 ? 2.4f : 1.2f : 0); yield return new Attack("plunge", Plunge, P2 ? 1.5f : 0); yield return new Attack("rite", Rite, P3 ? 1.6f : 0); yield return new Attack("kindle", Kindle, P2 && !ablaze && !inTrans ? 99 : 0); yield return new Attack("unbound", Unbound, P3 && !shieldless && !inTrans ? 99 : 0);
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
            FacePlayer(); int f = facing; const float step = 34; wind = Max(.36f, wind * Tempo); var r = high ? Ahead(-24, 150, 150, 114, step) : Ahead(-24, 164, 56, 56, step); Take(high ? HighBack : LowBack); Raised(); tele = wind; Sfx("charge", .8f); if (ablaze) fireK = 1; Warn(r.x, r.y, r.w, r.h, wind); yield return wind;
            guard = false; Take(high ? HighSwing : LowSwing, true); Sfx("slash"); yield return Lunge(f, step, .08f); Zone(r.x, r.y, r.w, r.h, .12f); if (!high) fx.Dust(cx + f * 120, groundY, 8, look.dust, 190); if (ablaze && last) Arc(high ? 92 : 24, 420); fireK = 0; yield return .12f;
        }
        /// Drawn back, blade level, then a lunge along the marked lane: over it.
        IEnumerator Stab(float wind, float dist, bool trail)
        {
            FacePlayer(); int f = facing; wind = Max(.38f, wind * Tempo); dist = Max(0, dist); Take(Drawback); Raised(); tele = wind; Sfx("charge", .8f); if (wind > .55f) glintT = .5f; if (ablaze) fireK = 1; float a = Front, z = Clamp(a + f * (dist + 134), L0, R0); Warn(Min(a, z), groundY - 62, Abs(z - a), 60, wind); yield return wind;
            guard = false; Take(Thrust, true); Sfx("thrust"); g.cam.Kick(f * 4, 0); float from = x, T = Max(.12f, dist / 980), pool = cx; for (float q = 0; q < T; q += SF) { float k = 1 - (1 - q / T) * (1 - q / T); x = ClX(from + f * dist * k); hits.Add(Ahead(-6, 140, 62, 60)); fx.Dust(cx - f * 40, groundY, 1, look.dust, 110); if (trail && ablaze && Abs(cx - pool) > 60) { pool = cx; g.Add(new Hot(this, cx, groundY, 60, 12, 1.1f, false)); } yield return null; }
            hits.Add(Ahead(-6, 140, 62, 60)); fireK = 0; yield return .12f;
        }
        IEnumerator String()
        {   // two to four cuts to a phrase, never the same phrase
            string pat = phase >= 3 ? Pick("HLHT", "LHLH", "HHLT", "LLHT") : phase >= 2 ? Pick("LHT", "HLT", "HLH", "LHL") : Pick("HL", "LH", "LHT", "HLT"); for (int i = 0; i < pat.Length; i++) { if (pat[i] == 'T') { yield return .06f; yield return Stab(.72f, Clamp(DistX() - 140, 40, 170), true); } else yield return Cut(pat[i] == 'H', i == 0 ? .5f : Rand(.36f, .46f), i == pat.Length - 1); }
            open = true; guard = false; yield return .12f; Take(Cleaved); yield return .5f - (phase >= 3 ? .1f : 0); open = false; Take(Rest); Raised(); yield return .12f;
        }
        IEnumerator Feint()
        {   // the great overhead is a lie half the time
            FacePlayer(); var r = Ahead(-24, 168, 190, 190); Take(Overhead); Raised(); tele = .75f; Sfx("charge"); if (ablaze) fireK = 1; var mk = Warn(r.x, r.y, r.w, r.h, .75f); if (Rnd() >= (phase >= 2 ? .6f : .5f)) { yield return .75f; yield return Strike(r); yield break; }
            yield return .42f; mk.dead = true; tele = 0; Sfx("clink"); var a = Blade(.9f); fx.Spark(a.x, a.y, 10, Steel_, 260); glintT = .25f; yield return Cut(false, .4f, phase < 2); if (phase >= 2) yield return Stab(.44f, Clamp(DistX() - 130, 60, 200), true); guard = false; open = true; yield return .55f; open = false; Take(Rest); Raised(); yield return .1f;
        }
        IEnumerator Cleave()
        {
            FacePlayer(); float gap = DistX() - 190; if (gap > 20) { Take(Rest); yield return Lunge(facing, Min(140, gap), .3f); } var r = Ahead(-24, 168, 190, 190); Take(Overhead); Raised(); tele = .75f; Sfx("charge"); if (ablaze) fireK = 1; Warn(r.x, r.y, r.w, r.h, .75f); yield return .75f; yield return Strike(r);
        }
        IEnumerator Strike(Box r)
        {   // it bites the floor, and stays there a while
            int f = facing; guard = false; Take(Cleaved, true); yield return .03f; Sfx("slam"); Shake(9); g.cam.Kick(0, 6); g.HitStop(.05f); Zone(r.x, r.y, r.w, r.h, .14f); float X = cx + f * 176; fx.Spark(X, groundY - 4, 20, Fire_, 420, -1.57f, 2.2f, .18f, .5f); fx.Dust(X, groundY, 12, look.dust, 220); fx.Bits(X, groundY - 4, 6, Wax, 300, -1.57f, 1.8f); if (ablaze) Shockwave(X, f, 470, 30, new Opt { color = "#ffaa50" });
            fireK = 0; open = true; yield return 1; open = false; Take(Rest); yield return .25f; Raised();
        }
        IEnumerator LongThrust()
        {
            yield return Stab(.55f, Clamp(DistX() - 140, 120, 430), true); if (shieldless && Rnd() < .55f) { yield return .12f; yield return Stab(.44f, Clamp(DistX() - 140, 100, 380), true); } open = true; yield return .65f; open = false; Take(Rest); yield return .15f; Raised();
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
            bool low = Rnd() < .5f; int n = shieldless ? 3 : 2; for (int i = 0; i < n; i++)
            {
                FacePlayer(); int f = facing; Take(low ? LowBack : HighBack); fireK = 1; Raised(); float wind = Max(.38f, (i == 0 ? .55f : .42f) * Tempo), up = low ? 24 : 92, X = cx + f * 50; tele = wind; Sfx("charge"); WarnLine(X, groundY - up, f > 0 ? R0 : L0, groundY - up, 40, wind); var z = Ahead(-8, 120, low ? 60 : 124, 62); Warn(z.x, z.y, z.w, z.h, wind); yield return wind;
                guard = false; Take(low ? LowSwing : HighSwing, true); Sfx("slash"); yield return .04f; Arc(up, 430); Zone(z.x, z.y, z.w, z.h, .12f); low = !low; yield return .26f;
            }
            fireK = 0; open = true; yield return .55f; open = false; Take(Rest); Raised(); yield return .1f;
        }
        IEnumerator Plunge()
        {   // up out of the lamplight, and down on the point
            FacePlayer(); Take(Raise); tele = .4f; Raised(); Sfx("charge", .7f); yield return .38f; Sfx("leap"); guard = false; noPhysics = true; gravity = 0; aloft = true; vx = vy = 0; fx.Dust(cx, groundY, 12, look.dust, 220); Squash(.86f, 1.16f); float y0 = y, top = Max(arena.y + 60, FloorTop - 190); for (float q = 0; q < .4f; q += 1 / 60f) { y = y0 + (top - y0) * Ease(Min(1, q / .4f)); x = ClX(x + Clamp(bead.cx - cx, -650 / 60f, 650 / 60f)); if (q > .2f && t != Dive) Take(Dive); yield return null; }
            Take(Dive); fireK = 1; Sfx("warn"); glintT = .4f; var mk = Warn(cx - 50, groundY - 60, 100, 60, .62f * speedMul); for (float q = 0; q < .5f; q += 1 / 60f) { if (q < .22f) x = ClX(x + Clamp(bead.cx - cx, -5, 5)); mk.box.x = cx - 50; yield return null; }
            for (float v = 600; y < FloorTop;) { v = Min(2000, v + 5000 / 60f); y = Min(FloorTop, y + v / 60); fx.Spark(cx, y, 1, Fire_, 120, -1.57f, 1, .16f, .3f); yield return null; } aloft = false; noPhysics = false; gravity = 2200; vy = 0; Take(Buried, true); Sfx("slam"); Shake(10); g.cam.Kick(0, 8); g.HitStop(.06f); Squash(1.16f, .84f); Zone(cx - 50, groundY - 60, 100, 60, .15f); float X = cx + facing * 50; fx.Spark(X, groundY - 4, 26, Fire_, 460, -1.57f, 2.4f, .2f, .6f); fx.Dust(cx, groundY, 14, look.dust, 260); fx.Ring(X, groundY - 6, 12, 130, .35f, Palette.Candle);
            fireK = 0; open = true; yield return .95f; open = false; Take(Rest); yield return .2f; Raised();
        }
        IEnumerator Rite()
        {   // he plants the blade, and the sealed dead put up their hands: two rows, the second between the first
            FacePlayer(); Take(Overhead); tele = .65f; fireK = 1; Sfx("bossRoar"); Warn(cx + facing * 26 - 56, groundY - 50, 112, 50, .65f); yield return .65f; Take(Plant, true); yield return .04f; Sfx("slam"); Shake(8); g.cam.Kick(0, 6); g.HitStop(.05f); Zone(cx + facing * 26 - 56, groundY - 50, 112, 50, .12f); fx.Ring(cx + facing * 66, groundY - 6, 20, 300, .6f, Palette.Candle); const float H = 190; float c = cx;
            foreach (int off in new[] { 0, 95 }) { var xs = new List<float>(); for (int k = 0; k < 8; k++) foreach (int s in new[] { -1, 1 }) { float X = c + s * (120 + off + k * 190); if (X > L0 + 20 && X < R0 - 20) { xs.Add(X); Warn(X - 24, groundY - H, 48, H, .7f); } } glintT = .4f; yield return .7f; foreach (float X in xs) g.Add(new Hot(this, X, groundY, 48, H, .4f, true)); Sfx("burst"); Shake(5); yield return .3f; }
            fireK = 0; open = true; yield return .95f; open = false; Take(Rest); yield return .2f; Raised();
        }

        // ================================================================= phases
        IEnumerator Kindle()
        {   // he holds the blade to his own heart until it takes
            noStagger = inTrans = true; guard = false; vx = 0; Take(Salute); tele = 1; Sfx("charge"); Sfx("bossRoar"); Shake(7, .6f); g.SlowMo(.4f, .4f); g.cam.Punch(1); yield return .6f; ablaze = true; inTrans = false; fireK = 1; glintT = .5f; Sfx("burst"); for (int i = 0; i < 8; i++) { var a = Blade(i / 7f); fx.Spark(a.x, a.y, 5, Fire_, 280, -1.57f, 2.6f, .2f, .7f); } var m = Blade(.5f); fx.Ring(m.x, m.y, 20, 260, .6f, Palette.Candle); yield return .7f; fireK = 0; Take(Rest); Raised(); noStagger = false; Chain("arcs");
        }
        IEnumerator Unbound()
        {   // the oath goes, and the shield with it, and the helm, and most of the skull
            noStagger = inTrans = true; vx = 0; ablaze = true; FacePlayer(); Take(BashBack); guard = true; tele = .9f; Sfx("bossRoar"); Shake(8, .8f); g.SlowMo(.4f, .4f); g.cam.Punch(1); yield return .5f; float X = cx + facing * 36, Y = y + 66, a = Atan2(bead.cy - Y, bead.cx - X); float len = Sin(a) > .05f ? Min(1400, (groundY - Y) / Sin(a)) : 1400; WarnLine(X, Y, X + Cos(a) * len, Y + Sin(a) * len, 46, .45f); yield return .45f;
            shieldless = true; inTrans = guard = false; Take(Bash_, true); Sfx("throw"); g.Add(new Thrown(this, X, Y, Cos(a) * 760, Sin(a) * 760)); yield return .4f;
            Take(Overhead); fireK = 1; yield return .3f; LoseHelm(); Sfx("burst"); g.HitStop(.06f); g.cam.Punch(1); fx.Spark(cx, y - 30, 26, Fire_, 460, -1.57f, 2.2f, .2f, .7f); fx.Bits(cx, y - 30, 8, Palette.Bone, 340); fx.Ring(cx, y - 20, 20, 280, .6f, Palette.Candle); yield return .5f; fireK = 0; Take(Rest); speedMul *= 1.06f; noStagger = false; Chain("string");
        }
        void LoseHelm() { if (!helmed) return; helmed = false; if (rig != null) g.fx.Scrap(rig.Sprite("helm"), -facing * 200); }

        // ================================================================= the puppet
        readonly List<Transform> trunk = new List<Transform>(), head_ = new List<Transform>(); readonly Transform[] flames = new Transform[3]; readonly float[] lit = new float[3]; readonly Vector2[] foot = new Vector2[2], from_ = new Vector2[2]; readonly float[] step_ = new float[2]; SpriteMask floor; Sweep sweep; float lastAng; Vector2 lastHand; Vector2 wasAt; float cape, vk;
        const float Ankle = .353f, UpperArm = 1.147f, ForeArm = 1.1f, Thigh = 1.333f, Shin = 1.367f; static readonly Vector2 Waist = new Vector2(0, 2.7f), Neck = new Vector2(-.213f, 4.707f), ShF = new Vector2(-.55f, 4.5f), ShN = new Vector2(.59f, 4.47f); static readonly Vector2[] Hip = { new Vector2(-.2f, 2.6f), new Vector2(.25f, 2.6f) };
        static Vector2 Spin(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Cos(a), s = Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); } Vector2 Off => new Vector2(-p.shift, -p.drop + Sin(age * 2.4f) * .035f); Vector2 Bd(Vector2 q) => Spin(q - Waist, p.lean) + Waist + Off;
        protected override void Draw(float dt)
        {
            if (rig == null) return; var now = (Vector2)tr.position; var moved = now - wasAt; wasAt = now; if (moved.sqrMagnitude > 4) moved = default; float s = facing < 0 ? 1 : -1; bool asleep = mode == "dormant", dying = mode == "dying"; var br = Quaternion.Euler(0, 0, p.lean);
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
            floor.transform.position = new Vector3(now.x, U.W(0, groundY).y - 3.02f, 0); var fs = floor.sprite.bounds.size; floor.transform.localScale = new Vector3(16 / fs.x, 6 / fs.y, 1); floor.transform.rotation = Quaternion.identity;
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
