using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Hungry Bloom: a flytrap in a gown of its own petals, and the room is its body. While it is rooted it travels through the soil and comes up out of floor, walls and roof.
    /// Hurt it enough and it tears itself out and runs on its roots, up the walls and over the dome. At the end it hangs from the middle of the roof and flowers.
    [BossId("petalmaw")]
    public class Petalmaw : Boss
    {
        class Vine { public float x, y, h, max, tele, t, len; public int dir, state; public bool high, dead, wall; public LineRenderer l; public SpriteRenderer bud; } readonly List<Vine> vines = new List<Vine>();
        class Spike { public float x, t, tele, H, h; public bool up, dead; public SpriteRenderer pic; } readonly List<Spike> spikes = new List<Spike>();
        /// The mouth under the floor: two lobes that stand up out of the soil and clap together.
        class Trap { public float x, t, tele, k = 1; public bool bit, dead; public SpriteRenderer a, b; } readonly List<Trap> traps = new List<Trap>();
        /// A pretty flower on a thread of a stem. It turns to look at Bead.
        class Bud { public float x, k = 1, toK = 1, grow, to, shut, toShut, turn, ph; public SpriteRenderer stem, face; } readonly List<Bud> buds = new List<Bud>(); readonly List<SpriteRenderer> teeth = new List<SpriteRenderer>();
        // the pose eases toward these targets
        float jaw, rear, crouch, tilt, shiver, wake, flare, open, droop, tJaw, tRear, tCrouch, tTilt, tShiver, tWake, tFlare, tOpen, tDroop, lure, tLure, lift; bool rooted = true, frenzy, swinging, twirl, loose, digging;
        Vector2? aim; float aimK, aimTo, aimRate = 30, aimAng, pull, sink, bulge, gait, going, wantFeet, at0; int pullDir = 1, turnNo; float pullSpeed; Vector3? anchor; float anchorK;

        Color Wine => Palette.Css(frenzy ? "#e0405a" : "#b02a50"); static readonly Color Bile = Palette.Css("#eef58c");

        public Petalmaw(Game g, Marker m) : base(g, m, new BossCfg { id = "petalmaw", music = "boss_petalmaw", w = 150, h = 250, stagger = 40, staggerWindow = 2.4f, staggerTime = 1.4f, glints = 160, introTime = 1.9f, staged = true, meet = 7.2f, noPhysics = true, warn = new Color(.93f, .98f, .67f) })
        {
            if (dead) return; trigger = new Box(cx - 64, arena.y, 128, arena.h); feetRate = 200; speedMul *= 1.13f; Lay(); at0 = Flo(cx); sink = Deep; Build(); buds.Add(NewBud(cx, 1.25f, 1)); buds[0].grow = 1; for (int i = 0; i < 8; i++) { int d = i < 4 ? -1 : 1; teeth.Add(Art.Put(g.actors, "boss/petalmaw.barb", Art.Actor + 6, U.W(cx + d * (66 + i % 4 * 30), GY + 4), .34f + i % 4 * .05f, 90 + d * (8 + i % 4 * 5))); }
        }

        // ================================================================= the way round the room, and body space
        const float Deep = 340; float[] sum; Vector2[] mid; static readonly float[,] Way = { { 189, 672, 0 }, { 1731, 672, 0 }, { 1856, 547, 90 }, { 1856, 330, 90 }, { 1790, 200, 128 }, { 1640, 108, 160 }, { 1400, 64, 180 }, { 520, 64, 180 }, { 280, 108, 200 }, { 130, 200, 232 }, { 64, 330, 270 }, { 64, 547, 270 } }; float Round => sum[12];
        static Vector2 DownOf(float a) => new Vector2(Sin(a * Mathf.Deg2Rad), Cos(a * Mathf.Deg2Rad));
        void Lay() { mid = new Vector2[13]; sum = new float[13]; for (int i = 0; i < 13; i++) { int k = i % 12; mid[i] = new Vector2(Way[k, 0], Way[k, 1]) - DownOf(Way[k, 2]) * 125; sum[i] = i == 0 ? 0 : sum[i - 1] + (mid[i] - mid[i - 1]).magnitude; } }
        static float Flo(float X) => Clamp(X, 189, 1731) - 189; float Cei(float X) => sum[6] + 1400 - Clamp(X, 520, 1400);
        /// A place on a wall: Y is the height of its middle on the screen, 330 (up) to 547 (down).
        float Wal(bool right, float Y) => right ? sum[2] + 547 - Clamp(Y, 332, 545) : sum[10] + Clamp(Y, 332, 545) - 330;
        float Rep(float s) => Mathf.Repeat(s, Round); float Short(float d) { d = Mathf.Repeat(d, Round); return d > Round / 2 ? d - Round : d; }
        void Put(float s, bool snap = false) { at0 = Rep(s); int i = 0; while (i < 11 && at0 > sum[i + 1]) i++; float k = Mathf.Clamp01((at0 - sum[i]) / Max(.01f, sum[i + 1] - sum[i])); var c = Vector2.Lerp(mid[i], mid[i + 1], k); wantFeet = Mathf.LerpAngle(Way[i, 2], Way[(i + 1) % 12, 2], k); if (i == 0) wantFeet = 0; if (snap) feet = wantFeet; x = c.x - w / 2; y = c.y - h / 2; }
        Vector2 Down => DownOf(feet); Vector2 Foot => new Vector2(cx, cy) + Down * 125; bool Upright => Abs(Mathf.DeltaAngle(feet, 0)) < 16;
        /// From its own measure (x ahead, y down, from the foot of the stalk) to the room, and back.
        Vector2 Out(Vector2 l) { float a = feet * Mathf.Deg2Rad, dx = l.x * facing, dy = l.y + h / 2 + sink; return new Vector2(cx + dx * Cos(a) + dy * Sin(a), cy - dx * Sin(a) + dy * Cos(a)); }
        Vector2 In(Vector2 p) { float a = feet * Mathf.Deg2Rad, X = p.x - cx, Y = p.y - cy; return new Vector2((X * Cos(a) - Y * Sin(a)) * facing, X * Sin(a) + Y * Cos(a) - h / 2 - sink); }
        void Face() { var l = In(new Vector2(bead.cx, bead.cy)); if (l.x < 0) facing = -facing; }

        float GY => groundY; float By => y + h; float Hi => arena.x + arena.w; float LegLift => rooted ? 0 : 64 - crouch * 22; float F => speedMul / 60;
        /// The head at rest, from the foot of the stalk; +x is the way it faces.
        Vector2 Rest() => new Vector2(44 + Sin(anim * 1.3f) * 8 - rear * 56 - tilt * 14 + droop * 74, Min(-lift - 234 - Sin(anim * 1.9f) * 5 - rear * 24 + crouch * 26 + droop * 182, -50));
        Vector2 Head() { var p = Out(Rest()); return aim != null && aimK > 0 ? Vector2.Lerp(p, aim.Value, aimK) : p; }
        /// Nose down is positive. It never digs its chin through the floor.
        float HeadAng(float hy) { float a = -.12f - rear * .4f - tilt * .45f + droop * .4f + crouch * .12f; if (aimK > 0) a += (aimAng - a) * aimK; return Upright ? Min(a, Mathf.Asin(Mathf.Clamp((GY - 22 - hy) / 70, -.1f, 1))) : a; }
        float Front(float W, float off = 30) => facing > 0 ? cx + off : cx - off - W;
        void StrikeAt(float X, float Y, float rate = 34) { var q = In(Head()); var to = In(new Vector2(X, Y)); aim = new Vector2(X, Y); aimRate = rate; aimTo = 1; aimAng = Clamp(Atan2(to.y - q.y, to.x - q.x), Upright ? -.9f : -1.5f, 1.25f); }
        void Retract(float rate = 9) { aimTo = 0; aimRate = rate; }
        void Dirt(float X, int n, float sp = 260) { fx.Bits(X, GY - 4, n * 3 / 2 + 1, Palette.Css("#7d5636"), sp * 1.4f, -1.57f, 2, .34f); fx.Dust(X, GY, n / 4, look.dust, sp * .6f, -1.57f, 2.6f, .7f); }
        /// Soil out of whatever it is standing on.
        void Soil(int n, float sp = 260, float aside = 0) { var p = Foot; var d = Down; float a = Atan2(-d.y, -d.x); p += new Vector2(d.y, -d.x) * aside; fx.Bits(p.x, p.y, n * 3 / 2 + 1, Palette.Css("#7d5636"), sp * 1.4f, a, 2, .34f); fx.Dust(p.x, p.y, n / 4, look.dust, sp * .6f, a, 2.6f, .7f); }

        // ================================================================= the entrance
        Bud NewBud(float X, float k, float to) { var b = new Bud { x = X, k = k, toK = k, to = to, ph = Rand(0, TAU), stem = Art.Put(g.actors, "boss/petalmaw.stem", Art.Actor + 5), face = Art.Put(g.actors, "boss/petalmaw.bloom", Art.Actor + 6) }; return b; }
        void Clear() { foreach (var b in buds) { Kit.Kill(b.stem.gameObject); Kit.Kill(b.face.gameObject); } buds.Clear(); foreach (var t in teeth) Kit.Kill(t.gameObject); teeth.Clear(); }
        protected override void Idle(float dt)
        {   // one pretty flower, and the grass round it breathes
            tWake = 0; tDroop = droop = 0; sink = Deep; if (Rnd() < dt * 1.4f) fx.Fluff(cx + Rand(-30, 30), GY - 88, 1, Palette.Css("#ffc6c0"), 60, -.6f, 1.2f, .2f, 1.8f);
        }
        protected override void OnStart() { Put(Flo(cx), true); sink = Deep; digging = true; Wide(1.2f); }
        void Gulp(float k) { traps.Add(new Trap { x = bead.cx, tele = 99, k = k, a = Art.Put(g.actors, "boss/petalmaw.lobe", 27), b = Art.Put(g.actors, "boss/petalmaw.lobe", 26) }); }
        void Emerge() { digging = false; sink = Deep * .8f; tWake = 1; Soil(26, 420); Sfx("grow", 1.3f, .8f); Sfx("explode", .8f, .8f); Shake(10, .5f); foreach (var t in teeth) Kit.Kill(t.gameObject); teeth.Clear(); }
        void Roar() { Face(); tRear = tJaw = tFlare = tLure = 1; Pose(new Vector3(-12, 2.9f, -40), new Vector3(-168, 2.9f, 40)); g.cam.Punch(1); var q = Head(); fx.Ring(q.x, q.y, 40, 380, .8f, Bile); }
        void Calm() { tRear = tJaw = tFlare = tLure = 0; Pose(); }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; var f = buds.Count > 0 ? buds[0] : null;
            if (Met) { if (At(.1f) && f != null) { f.toShut = 1; Sfx("rustle", 1.2f, .8f); } if (At(.35f) && f != null) { f.to = 0; Dirt(cx, 8); } if (At(.55f)) Emerge(); if (At(.95f)) { Roar(); Sfx("screech", 1, .7f); } if (At(1.6f)) Calm(); return; }
            if (At(.7f) && f != null) f.toK = 1.6f; if (At(1.6f) && f != null) { f.toShut = 1; Sfx("rustle", .8f, 1.2f); } if (At(2.1f) && f != null) { f.to = 0; Dirt(cx, 8); Sfx("drop", .7f, .8f); }
            if (At(2.9f)) { Gulp(2.1f); Sfx("rustle", 1.3f, .55f); Shake(4, .5f); foreach (var q in teeth) q.enabled = false; } if (t > 2.9f && t < 3.7f && Rnd() < .5f) Dirt(cx + (Rnd() < .5f ? -1 : 1) * Rand(60, 130), 2, 200);
            if (At(3.7f)) { traps[0].bit = true; traps[0].t = 0; Sfx("slam", 1.4f, .8f); Shake(9, .3f); } if (At(4.2f) || At(4.55f)) { Squash(1, 1); Sfx("land", .8f, .6f); Shake(3, .15f); }
            if (At(4.9f)) { foreach (var q in traps) { q.bit = false; q.tele = 1; q.t = 5; } int d = bead.cx > cx ? 1 : -1; bead.Knock(d * 620, .34f); bead.m.vy = -560; Emerge(); Reveal(); fx.Fluff(cx, GY - 90, 26, Palette.Css("#ffc6c0"), 420, -1.57f, 2.4f, .34f, 1.4f); }
            if (At(5.35f)) Roar(); if (t > 5.35f && t < 6.2f && Rnd() < .5f) { var q = Head(); fx.Spark(q.x + facing * 50, q.y, 2, Bile, 340, facing > 0 ? 0 : PI, 1.4f); } if (At(6.4f)) Calm();
        }

        // ================================================================= the turns of the fight
        protected override void OnInterrupt()
        {
            pull = 0; anchor = null; bulge = 0; digging = false; going = 0; if (rooted && !Upright) { } else Retract(10); swinging = noStagger = twirl = false; Pose(); tRear = tJaw = tCrouch = tTilt = tShiver = tFlare = tOpen = tLure = 0; if (mode == "fight") tDroop = 0; foreach (var v in vines) if (v.state == 0) v.dead = true; foreach (var s in spikes) if (!s.up) s.dead = true; foreach (var q in traps) if (!q.bit) q.dead = true;
        }
        protected override void OnPhase(int n) { speedMul *= 1.12f; hittable = false; Interrupt(n == 2 ? Uproot() : Shred()); turnNo = 0; Chain(n == 2 ? "hang" : "bloom"); }
        protected override void OnHurt(float dmg, string src) { if (fed) return; }
        /// Off a wall or the roof, feet first. With `slam` it lands on somebody, and the place is chalked.
        IEnumerator Fall(float X = -1, bool slam = false)
        {
            X = Clamp(X < 0 ? cx : X, 189, 1731); if (slam) { tele = .4f; tCrouch = 1; tFlare = .5f; Sfx("screech", .9f, .8f); Warn(X - 85, GY - 70, 170, 70, .4f + .36f); yield return .4f; Sfx("throw", 1, .6f); }
            Retract(20); swinging = false; anchor = null; loose = true; wantFeet = 0; tFlare = 1; tCrouch = 0; Pose(new Vector3(-50, 2.8f, -20), new Vector3(-130, 2.8f, 20)); float x0 = cx, y0 = cy, y1 = GY - h / 2; for (float t = 0; t < .36f; t += F) { float k = t / .36f; x = Lerp(x0, X, k) - w / 2; y = Lerp(y0, y1, k * k) - h / 2; yield return null; }
            feet = 0; Put(Flo(X), true); loose = false; tFlare = 0; Pose(); Squash(1.22f, .78f); Sfx("slam", slam ? 1.4f : .8f, .85f); Shake(slam ? 11 : 5, .3f); Dirt(cx - 40, 10, 300); Dirt(cx + 40, 10, 300); if (slam) { g.cam.Kick(0, 6); Zone(cx - 85, GY - 70, 170, 70, .13f); }
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); var q = Head(); fx.Bits(q.x, q.y, 22, Wine, 380); if (!rooted && (loose || !Upright)) yield return Fall(); bool limp = !Upright; if (limp) StrikeAt(Clamp(q.x, arena.x + 90, Hi - 90), GY - 52, 9); else tDroop = tCrouch = 1;
            tJaw = .45f; tOpen = 1; yield return .3f; Dirt(Head().x, 8, 180); Sfx("land"); yield return cfg.staggerTime; stunned = false; tDroop = tJaw = tCrouch = tOpen = 0; Retract(8); yield return .3f;
        }
        const int PitX = 29; bool wrecked;
        /// Tears itself out of the middle of the floor. What is left is a hole full of its thorns, and two old roots to stand on.
        IEnumerator Uproot()
        {
            noStagger = true; float mx = (PitX + 1.5f) * 32; Retract(12); if (rooted && (Abs(cx - mx) > 60 || !Upright)) { yield return Under_(Flo(mx)); } Warn((PitX - .2f) * 32, GY - 46, 3.4f * 32, 46, 1.5f); Mood("#cfdc9a", .84f, 1.4f);
            tRear = tJaw = tShiver = tFlare = 1; tDroop = 0; Pose(new Vector3(58, 2.9f, 10), new Vector3(118, 2.9f, -10)); tele = 1.2f; Sfx("bossRoar", 1.4f); Shake(8, 1.2f); g.cam.Punch(1); for (int i = 0; i < 14; i++) { Dirt(cx + Rand(-100, 100), 4); if (i % 3 == 0) { Sfx("rockBreak", .6f, .8f); Squash(1.08f, .93f); } yield return .1f; }
            rooted = false; Sfx("slam", 1.4f, .8f); Sfx("explode"); Shake(12, .5f); g.SlowMo(.3f, .35f); Dirt(cx, 34, 420); Dirt(cx - 60, 12, 360); Dirt(cx + 60, 12, 360); fx.Ring(cx, GY - 20, 30, 300, .6f, Bile); Squash(.8f, 1.25f); tRear = tJaw = tShiver = tFlare = 0; twirl = true; Pose(new Vector3(-62, 2.8f, -30), new Vector3(-118, 2.8f, 30));
            Wreck(); int d = bead.cx < cx ? 1 : -1; loose = true; yield return LeapTo(cx + d * 330, 150, .6f); Put(Flo(cx), true); loose = false; twirl = false; Shake(6, .2f); Dirt(cx, 14); Pose(); yield return .2f; noStagger = false; hittable = true;
        }
        void Wreck() { if (wrecked) return; wrecked = true; int f = FloorTy; Carve(PitX, f - 1, 3, 1, '^'); Carve(19, f - 3, 5, 1, '='); Carve(37, f - 3, 5, 1, '='); foreach (float X in new[] { 21.5f, 39.5f }) { fx.Dust(X * 32, GY - 90, 10, look.dust, 160); Dirt(X * 32, 8); } }
        IEnumerator Shred()
        {
            noStagger = true; hittable = false; if (rooted) { yield return Uproot(); hittable = false; noStagger = true; } if (loose || !Upright) yield return Fall(); tRear = tJaw = tFlare = tShiver = 1; Pose(new Vector3(60, 1.4f, 70), new Vector3(120, 1.4f, -70)); tele = 1; Sfx("bossRoar", 1.5f, .85f); Shake(9, 1); yield return .5f; frenzy = true; Tear(); Pose(new Vector3(-20, 2.9f, -20), new Vector3(-160, 2.9f, 20)); var q = Head(); g.SlowMo(.3f, .45f); g.cam.Punch(1); Sfx("slash", 1.4f, .8f); Sfx("phase", 1.2f); fx.Bits(q.x, q.y, 50, Wine, 620, -1.57f, TAU, .4f, 1.3f); fx.Fluff(q.x, q.y, 16, Palette.Bone, 420); fx.Ring(q.x, q.y, 30, 320, .7f, Palette.Candle);
            Mood("#ffbccb", .92f, 1.8f); for (int i = 0; i < 10; i++) if (Abs(BudX(i) - (PitX + 1.5f) * 32) > 80) buds.Add(NewBud(BudX(i), .8f, 1)); Sfx("grow", 1, 1.2f); yield return .9f; Calm(); tShiver = 0; noStagger = false; hittable = true; yield return .1f;
        }
        static float BudX(int i) => 124 + i * 186;
        protected override void OnDeath() { OnInterrupt(); foreach (var v in vines) v.dead = true; foreach (var s in spikes) s.dead = true; foreach (var q in traps) q.dead = true; foreach (var b in buds) { b.to = 0; b.toShut = 1; } Sweep(); Retract(6); tJaw = tRear = tFlare = tShiver = tLure = 1; tDroop = 0; sink = 0; g.cam.focus = new Vector2(cx, cy - (Upright ? 90 : -60)); g.cam.focusZoom = .96f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Bloom goes hungry", "Something small climbs out of its throat, looks around, and leaves."); }

        // ================================================================= what is loose in the room
        protected override void Think(float dt)
        {
            foreach (var v in vines)
            {
                v.t += dt * speedMul; if (v.state == 0) { if (v.t >= v.tele) { v.state = 1; v.t = 0; Sfx("whip", 1.2f, v.high ? 1.15f : .9f); Shake(4, .15f); } }
                else if (v.state == 1) { v.len = v.max * Min(1, v.t / .18f); if (v.t > .42f) { v.state = 2; v.t = 0; } } else { v.len = v.max * Max(0, 1 - v.t / .3f); if (v.t > .3f) v.dead = true; }
                if (v.state > 0 && v.len > 10) { float x1 = v.x + v.dir * v.len; hits.Add(new Box(Min(v.x, x1), GY - v.y - v.h / 2, Abs(x1 - v.x), v.h)); if (v.state == 1 && v.t < .2f) { if (!v.high) Dirt(x1, 1, 160); fx.Bits(x1, GY - v.y, 1, Palette.Css("#4f8a3c"), 200); } }
            }
            foreach (var s in spikes)
            {
                s.t += dt * speedMul; if (s.t > s.tele && !s.up) { s.up = true; Sfx("thrust", .9f, Rand(.85f, 1.1f)); Dirt(s.x, 7, 240); Shake(2, .1f); } else if (!s.up && Rnd() < .25f) Dirt(s.x + Rand(-14, 14), 1, 110); if (!s.up) continue;
                float k = s.t - s.tele; s.h = k < .08f ? s.H * k / .08f : k < .42f ? s.H : Max(0, s.H * (1 - (k - .42f) / .22f)); if (s.h > 12) hits.Add(new Box(s.x - 16, GY - s.h, 32, s.h)); if (k > .66f) s.dead = true;
            }
            foreach (var q in traps)
            {
                q.t += dt * speedMul; if (!q.bit && q.t >= q.tele) { q.bit = true; Sfx("slam", .8f, 1.25f); Shake(4, .15f); Dirt(q.x, 8, 240); } else if (!q.bit && Rnd() < .3f) Dirt(q.x + Rand(-60, 60), 1, 120);
                if (q.bit) { float k = q.t - q.tele; if (k < .16f) hits.Add(new Box(q.x - 56, GY - 112, 112, 112)); if (k > .75f) q.dead = true; }
            }
            Sweep(); var h_ = Head();
            if (pull > 0)
            {   // the inhale: slower than a run, so you can always get out
                float dx = bead.cx - cx; if (dx * pullDir > 0 && Abs(dx) < 1000) room.MoveX(ref bead.m.b, -pullDir * pullSpeed * (g.stats["noKnock"] ? .6f : 1) * dt);
                for (int i = 0; i < 2; i++) { float X = cx + pullDir * Rand(160, 640), Y = GY - Rand(10, 300); fx.Spark(X, Y, 1, Rnd() < .5f ? Bile : Palette.Bone, 640, Atan2(h_.y - Y, h_.x - X), .1f, .1f, .5f); } if (Rnd() < .2f) fx.Bits(cx + pullDir * Rand(200, 520), GY - Rand(4, 120), 1, Palette.Css("#7fb04a"), 520, pullDir > 0 ? PI + .25f : -.25f, .3f);
            }
            if (sink < 60 && Rnd() < (frenzy ? .16f : .07f)) fx.Spark(h_.x + Rand(-50, 50), h_.y + Rand(-40, 40), 1, frenzy ? Palette.Candle : Bile, 40, -1.57f, 1, .09f, 1.1f);
        }
        void Sweep() { foreach (var v in vines) if (v.dead) { Kit.Kill(v.l.gameObject); Kit.Kill(v.bud.gameObject); } vines.RemoveAll(v => v.dead); foreach (var s in spikes) if (s.dead) Kit.Kill(s.pic.gameObject); spikes.RemoveAll(s => s.dead); foreach (var q in traps) if (q.dead) { Kit.Kill(q.a.gameObject); Kit.Kill(q.b.gameObject); } traps.RemoveAll(q => q.dead); }
        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; Ease(dt); float k = U.Damp(12, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref jaw, tJaw); E(ref rear, tRear); E(ref crouch, tCrouch); E(ref tilt, tTilt); E(ref shiver, tShiver); E(ref flare, tFlare); E(ref open, tOpen); E(ref droop, tDroop); E(ref lure, tLure); wake = Mathf.MoveTowards(wake, tWake, dt * 1.9f); lift += (LegLift - lift) * U.Damp(14, dt);
            aimK += (aimTo - aimK) * U.Damp(aimRate, dt); if (aimTo == 0 && aimK < .005f) { aimK = 0; aim = null; } if (mode == "dying" && petals.Count > 0 && Rnd() < dt * 9) Shed(); feet = Mathf.LerpAngle(feet, wantFeet, U.Damp(13, dt)); if (!digging && sink > 0) sink = Max(0, sink - 1900 * dt); if (mode == "intro") foreach (var q in traps) { q.t += dt; if (!q.bit && q.tele < 9 && q.t > 5.35f) q.dead = true; }
        }

        void Whip(int dir, float max, bool high, float tele, float from = -1)
        {
            var v = new Vine { x = from >= 0 ? from : cx + dir * 36, wall = from >= 0, dir = dir, max = max, high = high, y = high ? 104 : 17, h = high ? 38 : 30, tele = tele }; v.l = Line("vine", 1.35f, Art.Actor + 10, g.actors); v.l.positionCount = 26; v.bud = Art.Put(g.actors, "boss/petalmaw.bud", Art.Actor + 11, default, .82f); v.l.enabled = v.bud.enabled = false; vines.Add(v);
            Warn(dir > 0 ? v.x : v.x - max, GY - v.y - v.h / 2, max, v.h, tele);
        }
        void Root(float X, float tele, float H) { var s = new Spike { x = X, tele = tele, H = H, pic = Art.Put(g.actors, "boss/petalmaw.spike", Art.Actor + 9, U.W(X, GY + 3)) }; s.pic.enabled = false; s.pic.flipX = Rnd() < .5f; spikes.Add(s); Warn(X - 18, GY - H, 36, H, tele); }
        void Snare(float X, float tele) { X = Clamp(X, arena.x + 96, Hi - 96); traps.Add(new Trap { x = X, tele = tele, a = Art.Put(g.actors, "boss/petalmaw.lobe", Art.Actor + 13), b = Art.Put(g.actors, "boss/petalmaw.lobe", Art.Actor + 12) }); Warn(X - 58, GY - 114, 116, 114, tele); Sfx("rustle", .8f, 1.1f); }

        // ================================================================= getting about
        IEnumerator Sinks() { digging = true; tOpen = tJaw = tRear = 0; Pose(); Retract(16); tCrouch = 1; Sfx("rustle", 1.1f, .7f); for (float t = 0; t < .26f; t += F) { float k = t / .26f; sink = Deep * k * k; if (Rnd() < .6f) Soil(3, 200, Rand(-60, 60)); yield return null; } sink = Deep; tCrouch = 0; }
        /// Through the soil: a hump of earth runs along the floor, up the wall, over the roof.
        IEnumerator Tunnel(float s1, float speed = 1500) { float d = Short(s1 - at0), v = 300; bulge = 1; Sfx("grow", .7f, .6f); for (float left = Abs(d); left > 0;) { v = Min(speed, v + speed * F * 4); float s = Min(v * F, left); left -= s; Put(at0 + Sign(d) * s, true); if (Rnd() < .7f) Soil(2, 170, Rand(-30, 30)); yield return null; } }
        IEnumerator Rises(bool nip)
        {
            Put(at0, true); bulge = 1; if (nip) { Warn(cx - 62, GY - 170, 124, 170, .55f); tele = .55f; } Sfx("rustle", 1, 1.1f); for (float t = 0; t < (nip ? .55f : .22f); t += F) { if (Rnd() < .6f) Soil(2, 200, Rand(-50, 50)); yield return null; }
            Face(); bulge = 0; tJaw = 1; tWake = 1; Sfx("grow", 1.1f, 1); Soil(16, 380); Shake(5, .2f); for (float t = 0; t < .16f; t += F) { sink = Deep * (1 - t / .16f); yield return null; } sink = 0; digging = false; if (nip) Zone(cx - 60, GY - 168, 120, 168, .1f); tJaw = 0; Squash(.85f, 1.18f);
        }
        IEnumerator Under_(float s1, bool nip = false) { if (sink < Deep - 5) yield return Sinks(); yield return Tunnel(s1); yield return Rises(nip); }
        /// To a place on the way round: through the soil while it has roots there, on them afterwards.
        IEnumerator Go(float s1, float speed = 640, int way = 0)
        {
            Retract(12); if (rooted) { if (Abs(Short(s1 - at0)) < 80 && sink <= 0) { Face(); yield break; } yield return Under_(s1, Rep(s1) < sum[1]); yield break; }
            if (loose) yield return Fall(); float d = Short(s1 - at0); if (way != 0 && Sign(d) != way && Abs(d) > 40) d += way * Round; if (Abs(d) < 24) { Face(); yield break; } facing = d > 0 ? 1 : -1; going = 1; tCrouch = .7f; tRear = -.3f; Pose(new Vector3(30, 2.7f, -10), new Vector3(-170, 2.5f, 20)); Sfx("rustle", 1, .9f); float v = 120, puff = 0;
            for (float left = Abs(d); left > 0;) { v = Min(speed, v + speed * F * 5); float s = Min(v * F, left); left -= s; Put(at0 + Sign(d) * s); gait += s * .05f; if ((puff += s) > 60) { puff = 0; Soil(2, 140); if (Rnd() < .4f) Sfx("land", .35f, 1.3f); } yield return null; }
            going = 0; tCrouch = tRear = 0; Pose(); Face();
        }

        // ================================================================= moves
        static readonly string[] Last = { "bloom", "bounds", "devour" };
        protected override IEnumerable<Attack> Attacks()
        {
            if (phase > 2) { for (int i = 0; i < 3; i++) { var n = Last[i]; yield return new Attack(n, () => { turnNo++; return n == "bloom" ? Bloom() : n == "bounds" ? Bounds() : Devour(); }, turnNo % 3 == i ? 1 : 0); } yield break; }
            yield return new Attack("snap", Stalk, 2.4f); yield return new Attack("lash", Lash, 2.2f); yield return new Attack("hang", Hang, 2.2f); yield return new Attack("trap", Snares, 2); yield return new Attack("mortar", Mortar, 1.6f); yield return new Attack("rain", Rain, 1.2f, () => rooted);
            yield return new Attack("swing", Swing, 2.2f, () => !rooted); yield return new Attack("roots", Roots, 1.6f, () => !rooted); yield return new Attack("devour", Devour, 2, () => !rooted);
        }

        /// Never quite still: it slides along whatever it is rooted in (or walks), a little soil coming up behind it.
        void Edge(float s1, float speed) { float d = Short(s1 - at0), m = Clamp(d, -speed * F, speed * F); if (loose || Abs(d) < 2) { going = 0; return; } Put(at0 + m); gait += Abs(m) * .05f; going = rooted ? 0 : 1; if (Rnd() < .25f) Soil(1, 130); }
        IEnumerator Slide(float s1, float speed, float T) { for (float t = 0; t < T; t += F) { Edge(s1, speed); yield return null; } going = 0; }
        /// Where it would rather be: over Bead on the roof, at arm's length on the floor, level with Bead's head on a wall.
        float Rather() => Upright ? Flo(bead.cx - facing * 235) : wantFeet > 120 && wantFeet < 240 ? Cei(bead.cx) : Wal(wantFeet < 180, 430 + Sin(anim * 3) * 90);

        float Lead(float sec) => Clamp(bead.m.vx, -228, 228) * sec;
        Vector2 SnapAt()
        {
            var p = Out(new Vector2(0, -lift - 100)); bool up = Upright; float tx = bead.cx + Lead(.2f), ty = Clamp(bead.cy, arena.y + 90, GY - 46), R = up ? rooted ? 340 : 360 : 700; if (up && (tx - cx) * facing < 70) tx = cx + facing * 70; float dx = tx - p.x, dy = ty - p.y, d = Hypot(dx, dy); if (d > R) { tx = p.x + dx / d * R; ty = p.y + dy / d * R; } return new Vector2(Clamp(tx, arena.x + 80, Hi - 80), Min(ty, GY - 46));
        }
        /// What stops Bead simply walking off: a thorn on the way out, or on the roof and walls the mouth under the floor.
        void Bar(float X) { int d = Abs(bead.m.vx) > 40 ? Sign(bead.m.vx) : bead.cx > cx ? 1 : -1; if (!Upright) { if (bead.cy > GY - 90) Snare(X + d * 128, .64f); } else if (phase > 1) Root(Clamp(X + d * 96, arena.x + 50, Hi - 50), .6f, 88); }
        IEnumerator Snap(int more, bool stay = true)
        {   // the head coils back, an aim line tracks Bead, locks, and the head lunges along it
            Face(); tRear = 1; tJaw = .9f; tCrouch = .3f; Pose(new Vector3(-150, 2.6f, 30), new Vector3(-172, 2.9f, 30)); float T = (Upright ? .5f : .56f) - more * .02f; tele = T; Sfx("screech", 1, .8f); var q = Head(); var at = SnapAt(); var line = WarnLine(q.x, q.y, at.x, at.y, 40, T + .03f); var box = Warn(at.x - 64, at.y - 50, 128, 96, T + .03f); bool pinned = false;
            for (float t = 0; t < T; t += F) { if (t < T - .22f) at = SnapAt(); else if (!pinned) { pinned = true; Bar(at.x); } Edge(Rather(), Upright ? 190 : 260); line.a = Head(); line.b = at; box.box = new Box(at.x - 64, at.y - 50, 128, 96); yield return null; }
            going = 0; int wx = at.x > Out(new Vector2(0, -lift - 100)).x ? 1 : -1; tRear = tCrouch = 0; tJaw = 1; Pose(new Vector3(168, 2.9f, 0), new Vector3(-160, 2.9f, 0)); StrikeAt(at.x - (Upright ? wx * 14 : 0), at.y, 36); Sfx("thrust", 1.2f, .8f); yield return .1f; tJaw = 0; jaw *= .3f; Sfx("slam"); Shake(6, .2f); g.cam.Kick(wx * 4, 2); Zone(at.x - 64, at.y - 50, 128, 96, .12f); fx.Spark(at.x + wx * 30, at.y, 8, Palette.Bone, 420); if (at.y > GY - 80) Dirt(at.x, 10);
            if (more > 0) { yield return .14f; Retract(12); yield return Slide(Rather(), 420, .16f); yield return Snap(more - 1, stay); yield break; } if (!stay) { yield return .2f; Retract(10); yield break; }
            yield return Stuck(.95f);
        }
        /// Teeth caught in the soil: hit the head.
        IEnumerator Stuck(float T) { tOpen = 1; tJaw = .2f; Pose(new Vector3(70, 2.8f, 10), new Vector3(125, 2.6f, 0)); yield return T; Pose(); tOpen = tJaw = 0; Retract(9); yield return .15f; }
        float Beside(float off) { int s = Rnd() < .5f ? 1 : -1; float X = bead.cx + s * off; if (X < 200 || X > 1720) X = bead.cx - s * off; return Flo(X); }
        /// Up out of the ground (or at a run) to one side of Bead, and the head goes for it.
        IEnumerator Stalk() { yield return Go(Beside(250), 760); yield return Snap(phase > 1 ? 2 : 1); }
        IEnumerator Lash()
        {   // out of the wall: vines along the floor (jump), then above it (stay down), then the head at the end of the longest neck
            bool right = bead.cx > (arena.x + Hi) / 2; yield return Go(Wal(right, 440), 860); int d = right ? -1 : 1; float wx = right ? Hi - 32 : arena.x + 32; bool first = Rnd() < .5f; int n = phase > 1 ? 4 : 3;
            for (int i = 0; i < n; i++) { bool high = i % 2 == 0 == first; float T = i == 0 ? .72f : .65f; tShiver = 1; tRear = .8f; Pose(new Vector3(-118, 2.8f, -20), new Vector3(-152, 2.7f, 40)); tele = T; Sfx("rustle"); if (i > 0) Snare(bead.cx + Lead(.25f), T + .12f); if (i == 2) Whip(-d, 900, high, T, right ? arena.x + 32 : Hi - 32); else Whip(d, 1050, high, T, wx); yield return Slide(Wal(right, high ? 350 : 520), 280, T); tShiver = 0; tRear = -.35f; tJaw = .7f; Pose(new Vector3(40, 2.94f, 0), new Vector3(-172, 2.9f, 20)); yield return Slide(Wal(right, 430), 240, .3f); }
            Pose(); tJaw = tRear = 0; if (rooted) { yield return .15f; yield return Snap(0); yield break; } yield return Pounce(); yield return Stuck2(.9f);
        }
        IEnumerator Stuck2(float T) { tDroop = tCrouch = tOpen = 1; tFlare = .4f; tJaw = .3f; Pose(new Vector3(60, 2.8f, 0), new Vector3(120, 2.8f, 0)); yield return T; Pose(); tFlare = tDroop = tCrouch = tOpen = tJaw = 0; yield return .2f; }
        IEnumerator Pounce() { yield return Fall(bead.cx + Lead(.3f), true); for (int i = 0; i < 3; i++) foreach (int d in new[] { -1, 1 }) { float X = cx + d * (150 + i * 105); if (X > arena.x + 40 && X < Hi - 40) Root(X, .5f + i * .13f, 80); } }
        IEnumerator Hang()
        {   // the roof opens over Bead and the head comes down out of it
            yield return Go(Cei(bead.cx), 980); tFlare = .5f; yield return .08f; if (rooted) { yield return Snap(2); tFlare = 0; yield break; } yield return Snap(0, false); yield return Pounce(); yield return Stuck2(1.05f);
        }
        IEnumerator Snares()
        {   // the mouth under the floor: it comes for wherever Bead is standing
            if (rooted) yield return Sinks(); else { yield return Go(Cei(bead.cx), 980); } int n = phase > 1 ? 4 : 3; float X = bead.cx;
            for (int i = 0; i < n; i++) { X = bead.cx + Clamp(bead.m.vx, -228, 228) * .22f; Snare(X, phase > 1 ? .62f : .68f); if (rooted) bulge = 1; yield return Slide(rooted ? Flo(X) : Cei(bead.cx), rooted ? 620 : 300, .56f); }
            yield return .3f; if (rooted) { yield return Tunnel(Beside(210)); yield return Rises(true); yield return .1f; yield return Stuck2(1.05f); } else { yield return Pounce(); yield return Stuck2(.95f); }
        }
        IEnumerator Mortar()
        {   // pods stick in the soil as thorn bushes: pogo off them to reach the head
            yield return Go(Beside(500), 760); tRear = 1; tJaw = .3f; tTilt = .6f; Pose(new Vector3(-70, 1.6f, -50), new Vector3(-150, 2.2f, 60)); tele = .55f; Sfx("charge"); int n = 2 + phase; float sp = Rand(135, 165); var xs = new List<float>(); for (int i = 0; i < n; i++) { float X = Clamp(bead.cx + (i - (n - 1) / 2f) * sp + Rand(-12, 12), arena.x + 50, Hi - 50); if (Abs(X - cx) > 100) xs.Add(X); }
            const float G = 1200, T = .9f; foreach (var X in xs) WarnFloor(X - 27, 54, .55f + T * speedMul, 34); yield return Slide(Flo(cx - facing * 130), 230, .55f); tRear = -.3f; tJaw = 1; tTilt = 0; Pose(new Vector3(-24, 2.94f, -10), new Vector3(166, 2.8f, 10)); Sfx("spit", 1.3f, .8f); bool hatch = phase > 2;
            foreach (var X in xs)
            {
                var q = Head(); float sx = q.x + facing * 40; var v = ArcVel(sx, q.y, X, GY - 14, T, G); g.Add(new Pod(this, sx, q.y, v, G, hatch)); fx.Spark(sx, q.y, 5, Bile, 320, Atan2(v.y, v.x), 1); jaw = .7f; Squash(1.05f, .95f); yield return .06f;
            }
            Pose(); tJaw = tRear = 0; yield return .1f; Chain("snap");
        }
        /// A lobbed seed pod; when it lands it bristles, and in the frenzy it hatches thorns.
        class Pod : Shot
        {
            readonly Petalmaw p; readonly bool hatch; Transform burr; public Pod(Petalmaw p, float x, float y, Vector2 v, float grav, bool hatch) : base(p.g, x, y, v.x, v.y, new Opt { gravity = grav, art = "boss/petalmaw.pod", r = 14, life = 4, stick = true, stickLife = hatch ? 2.2f : 2.6f, pogo = "yes" })
            { this.p = p; this.hatch = hatch; o.onStick = _ => { burr = Art.Put(tr, "boss/petalmaw.burr", Art.Actor + 8, new Vector2(0, -.12f), .1f).transform; tr.GetChild(0).gameObject.SetActive(false); p.Dirt(cx, 5, 160); p.Sfx("clink", .8f, .8f); }; o.onDie = _ => { if (!stuck || p.mode != "fight") return; g.fx.Bits(cx, cy, 6, Palette.Css("#4f8a3c"), 240); if (!hatch) return; g.snd.Play("burst", .6f); foreach (float a in new[] { -2.2f, -1.57f, -.94f }) p.Fire(cx, cy - 8, Cos(a) * 320, Sin(a) * 320, new Opt { gravity = 900, art = "boss/petalmaw.thorn", r = 8, life = 1.4f, noScale = true }); }; }
            public override void Render(float a, float dt) { base.Render(a, dt); if (!burr) { if (tr.childCount > 0) tr.GetChild(0).localRotation = Quaternion.Euler(0, 0, -age * 420); return; } float k = Mathf.Lerp(burr.localScale.y, .93f, U.Damp(22, dt)), late = hatch && life < .8f ? 1 : 0; burr.localScale = new Vector3(k * (1 + late * Sin(age * 40) * .08f), k, 1); burr.localRotation = Quaternion.Euler(0, 0, late * Sin(age * 46) * 9); }
        }
        /// A burr the breath rolls along the floor. Jump it; or hit it, and it flies into the open mouth.
        class Tumble : Shot
        {
            readonly Petalmaw p; bool hit; public Tumble(Petalmaw p, float x, float vx) : base(p.g, x, p.GY - 19, vx, 0, new Opt { art = "boss/petalmaw.pod", r = 17, life = 7, ignoreWalls = true, parry = true, noScale = true }) { this.p = p; o.onHit = _ => { }; }
            public override bool OnBonk(float dmg, int dir) { if (hit) return false; hit = true; harmful = hittable = false; g.snd.Play("parry"); g.fx.Ring(cx, cy, 4, 40, .25f, Palette.Bone); g.fx.Spark(cx, cy, 12, Palette.Candle); g.HitStop(.06f); return true; }
            public override void Step(float dt)
            {
                if (hit) { var q = p.Head(); float a = Atan2(q.y - cy, q.x - cx); vx = Cos(a) * 1100; vy = Sin(a) * 1100; if (Hypot(q.x - cx, q.y - cy) < 46) { Die(false); if (p.mode == "fight" && p.pull > 0) { p.fed = true; p.Interrupt(p.Choke()); } return; } }
                else { vy = -Abs(Cos(age * 7)) * 40 + 25; y = Min(y, p.GY - 36); if (p.pull <= 0 && age > .5f || Abs(cx - p.cx) < 60) { g.fx.Bits(cx, cy, 6, Palette.Css("#4f8a3c"), 200); Die(false); return; } } base.Step(dt);
            }
        }
        bool fed;
        /// It swallowed its own thorns.
        IEnumerator Choke() { noStagger = true; stunned = true; tJaw = tShiver = 1; tRear = .8f; g.SlowMo(.3f, .4f); Sfx("bossHit", 1.4f, .8f); Shake(9, .4f); g.cam.Punch(1); var q = Head(); fx.Bits(q.x, q.y, 26, Bile, 420); Hurt(24, 1, "spell"); fed = false; if (mode != "fight") yield break; yield return .5f; tRear = tShiver = 0; Dirt(cx + facing * 90, 12); Sfx("land"); yield return Stuck2(2.5f); stunned = noStagger = false; }
        IEnumerator Inhale(float T, float reach, float hh, float speed)
        {
            float x0 = Front(reach), next = .2f; yield return tele; Sfx("howl", 1.1f, .6f); pull = 1; pullDir = facing; pullSpeed = speed; tShiver = 1; bool chalked = false; Fx.Warning box = null;
            for (float t = 0; t < T; t += F)
            {
                if (!chalked && t > T - .9f) { chalked = true; box = Warn(x0, GY - hh, reach, hh, .9f + .1f); } if ((next -= F) <= 0 && t < T - .7f) { next = phase > 2 ? 1.05f : 1.2f; float X = Clamp(Max(bead.cx * facing, cx * facing) * facing + facing * 560, arena.x + 50, Hi - 50); if (Abs(X - bead.cx) > 200) { Dirt(X, 6); g.Add(new Tumble(this, X, -facing * (phase > 2 ? 360 : 330))); } }
                if ((int)(t * 2) != (int)((t - F) * 2)) { Sfx("buzz", .6f, .7f); Shake(3, .2f); } Edge(Flo(cx + facing * 60), 46); x0 = Front(reach); if (box != null) box.box = new Box(x0, GY - hh, reach, hh); yield return null;
            }
            going = 0;
            Pose(new Vector3(150, 2.9f, 0), new Vector3(-165, 2.9f, 0)); pull = 0; tShiver = tFlare = tRear = tTilt = tLure = 0; tJaw = 1; float near = facing > 0 ? x0 + reach * .3f : x0 + reach * .7f; StrikeAt(near, GY - 62, 34); yield return .12f; tJaw = 0; jaw *= .3f; Sfx("slam", 1.4f, .8f); Shake(11, .35f); g.HitStop(.05f); g.cam.Kick(facing * 6, 4); Zone(x0, GY - hh, reach, hh, .14f); Dirt(x0 + reach / 2, 18, 300); fx.Ring(x0 + reach / 2, GY - 50, 20, 170, .35f, Bile); for (float t = 0; t < .12f; t += F) { aim = new Vector2(near + facing * reach * .36f * t / .12f, GY - 60); yield return null; }
        }
        IEnumerator Devour()
        {   // from one end of the room it breathes the other end in, burrs and all
            yield return Go(Beside(440), 900); Face(); tCrouch = tFlare = tJaw = tLure = 1; tRear = .5f; tTilt = .4f; Pose(new Vector3(-14, 2.9f, -50), new Vector3(-166, 2.9f, 50)); tele = .8f; Sfx("bossRoar", 1.3f); Shake(6, .8f); yield return Inhale(phase > 2 ? 3.6f : 3.4f, 270, 160, phase > 2 ? 150 : 130); Retract(5); yield return Stuck2(phase > 2 ? 2 : 1.6f);
        }
        /// A petal that falls straight; only the drawing flutters.
        class Leaflet : Shot { readonly float ph = Rand(0, TAU); public Leaflet(Game g, float x, float y, float v, float life, bool hot) : base(g, x, y, 0, v, new Opt { art = hot ? "boss/petalmaw.rag" : "boss/petalmaw.petal", r = 11, life = life, ignoreWalls = true }) { } public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount == 0) return; var t = tr.GetChild(0); t.localRotation = Quaternion.Euler(0, 0, -90 + Sin(age * 5 + ph) * 38); t.localPosition = new Vector3(Sin(age * 5 + ph) * .12f, .45f, 0); t.localScale = new Vector3(1.7f, 1.7f * (.75f + .25f * Cos(age * 7 + ph)), 1); } }
        void Petals(float gap, float off, float v = 240) { Sfx("whip", .5f, .6f); for (float X = arena.x + 40 + off % gap; X < Hi - 30; X += gap) { float y0 = room.CeilingAbove(X, GY - 60) + 14, T = (GY - 12 - y0) / v; WarnFloor(X - 16, 32, T * speedMul, 20); g.Add(new Leaflet(g, X, y0, v, T + .05f, frenzy)); } }
        IEnumerator Rain()
        {   // out of the top of the dome; it turns on the spot, the gown flies out, and the petals come down in marked columns
            yield return Go(Cei(Clamp(bead.cx, 720, 1200)), 980); tFlare = 1; tTilt = .4f; tRear = .2f; twirl = true; Pose(new Vector3(-66, 2.6f, -46), new Vector3(-114, 2.6f, 46)); tele = .6f; Sfx("rustle", 1.4f); yield return .6f; Sfx("burst"); twirl = false; Pose(new Vector3(-16, 2.94f, -20), new Vector3(-164, 2.94f, 20)); tRear = -.1f; var q = Foot; fx.Bits(q.x, q.y + 90, 26, Wine, 620, 1.57f, 1.3f, .34f, 1); float off = Rand(0, 150);
            Petals(150, off); yield return Slide(Cei(bead.cx), 260, 1.1f); Pose(); tTilt = tShiver = tFlare = tRear = 0; yield return Snap(2);
        }

        void SetHead(float X, float Y) { var r = Rest(); x = Clamp(X - r.x * facing, arena.x + w / 2, Hi - w / 2) - w / 2; y = Y - r.y - h; }
        IEnumerator Swing()
        {   // a vine to the glass roof, over Bead like a pendulum, then down on them
            if (!Upright) yield return Fall(); yield return Go(Beside(330), 760); float hx0 = Head().x, ax = (cx + bead.cx) / 2 + facing * 30; if ((ax - hx0) * facing < 140) ax = hx0 + facing * 140; ax = Clamp(ax, arena.x + 420, Hi - 420); float ay = room.CeilingAbove(ax, GY - 100); tRear = tJaw = tCrouch = 1; Pose(new Vector3(-104, 2.94f, 0), new Vector3(-130, 2.6f, 10)); tele = .5f; Sfx("whip", 1.3f, .8f); anchor = new Vector3(ax, ay, 0); anchorK = 0; for (float t = 0; t < .5f; t += F) { float o = anchorK; anchorK = Min(1, t / .2f); if (anchorK >= 1 && o < 1) { Sfx("bonkWall"); Shake(4, .2f); fx.Dust(ax, ay + 6, 8, look.dust, 160, 1.57f); } yield return null; }
            Sfx("leap", 1.3f, .7f); Dirt(cx, 12); swinging = loose = true; tCrouch = -.3f; tDroop = .5f; tJaw = .3f; tRear = 0; float L = Max(120, GY - 112 - 188 - ay); var h0 = Head(); float s0 = Clamp((h0.x - ax) / L, -.58f, .58f), th0 = Mathf.Asin(s0), rx = ax + Sin(th0) * L, ry = ay + Cos(th0) * L;
            for (float t = 0; t < .32f; t += F) { float k = t / .32f, e = 1 - (1 - k) * (1 - k); SetHead(Lerp(h0.x, rx, e), Lerp(h0.y, ry, e)); yield return null; }
            float amp = th0; int swings = phase > 1 ? 2 : 1; for (int n = 0; n < swings; n++) { float a0 = n % 2 == 0 ? th0 : -amp; Sfx("comet", .7f, .7f); for (float t = 0; t < .95f; t += F) { float th = -a0 * -Cos(PI * t / .95f); SetHead(ax + Sin(th) * L, ay + Cos(th) * L); if (Rnd() < .4f) Dirt2(); yield return null; } if (n < swings - 1) { facing = -facing; } }
            Face(); tJaw = 1; tDroop = 0; yield return Pounce(); yield return Stuck2(1.1f);
        }
        void Dirt2() => fx.Bits(cx + Rand(-40, 40), By - 20, 1, Palette.Css("#6b4a30"), 90, 1.57f, 1);
        IEnumerator Roots()
        {   // stamps its roots into the soil; thorns erupt in a racing line, and it leaps after them
            yield return Go(Beside(420), 760); tCrouch = 1; tJaw = .6f; tRear = .6f; Pose(new Vector3(-78, 2.9f, -10), new Vector3(-106, 2.9f, 10)); tele = .45f; Sfx("rustle", 1.2f, .7f); yield return .45f; Shake(6, .3f); Sfx("slam", 1.2f); tRear = -.3f; tJaw = 1; Pose(new Vector3(62, 2.94f, 0), new Vector3(112, 2.94f, 0)); Squash(1.15f, .85f); Dirt(cx, 14); int dir = facing;
            for (int i = 0; i < 12; i++) { float X = cx + dir * 100 + dir * i * 118; if (X < arena.x + 20 || X > Hi - 20) break; Root(X, .55f, 96); yield return .12f; }
            tJaw = tRear = tCrouch = 0; Pose(); yield return Leap(bead.cx); yield return Stuck2(1);
        }
        /// One bound along the floor. The landing is chalked before it goes.
        IEnumerator Leap(float X, float wait = .4f) { X = Clamp(X, 189, 1731); if (X != cx) facing = X > cx ? 1 : -1; tCrouch = 1; tele = wait; Warn(X - 80, GY - 66, 160, 66, wait + .56f); Sfx("rustle", .9f, .8f); yield return wait; tCrouch = -.3f; tJaw = .8f; loose = true; swinging = true; Pose(new Vector3(-30, 2.8f, -10), new Vector3(-150, 2.8f, 10)); Sfx("leap", 1.1f, .7f); Dirt(cx, 8); yield return LeapTo(X, 190, .56f); loose = swinging = false; Put(Flo(cx), true); tCrouch = .6f; tJaw = 0; Pose(); Sfx("slam", 1.2f, .9f); Shake(8, .25f); g.cam.Kick(0, 5); Zone(cx - 80, GY - 66, 160, 66, .12f); Dirt(cx - 40, 8, 280); Dirt(cx + 40, 8, 280); yield return .06f; tCrouch = 0; }

        // ---- the last act: it flowers; it runs; it eats
        IEnumerator Bloom()
        {   // hung in the middle of the dome, wide open. Under it every other flower is a mouth, then the ones between
            float mid0 = Clamp(bead.cx, 720, 1200); yield return Go(Cei(mid0), 1150); tFlare = 1.6f; tRear = .4f; tJaw = tLure = .8f; twirl = true; Pose(new Vector3(-20, 2.9f, -20), new Vector3(-160, 2.9f, 20)); Sfx("bossRoar", 1, 1.15f); fx.Fluff(cx, 260, 30, Palette.Css("#ffb0b8"), 420, 1.57f, 2.6f, .34f, 1.8f); yield return .35f; twirl = false; int odd = Rnd() < .5f ? 1 : 0;
            for (int n = 0; n < 4; n++) { if (n % 2 == 0) Petals(200, Rand(0, 200), 260); for (int i = 0; i < 10; i++) if (i % 2 == (n + odd) % 2) Snare(BudX(i), .8f); for (int i = 0; i < 6; i++) { fx.Fluff(Rand(500, 1420), Rand(180, 300), 1, Palette.Css("#ffb0b8"), 80, 1.57f, 1, .3f, 2); yield return Slide(Cei(mid0 + (n % 2 == 0 ? 240 : -240)), 300, .13f); } }
            yield return .2f; tFlare = .8f; tRear = tLure = 0; yield return Snap(0, false); yield return Pounce(); yield return Stuck2(1.3f);
        }
        IEnumerator Bounds()
        {   // three bounds the length of the floor, up the wall, over the dome, and down on Bead again
            if (!Upright) yield return Fall(); int d = bead.cx > cx ? 1 : -1; float end = d > 0 ? 1690 : 230; if (Abs(end - cx) < 500) { d = -d; end = d > 0 ? 1690 : 230; } float step = (end - cx) / 3; for (int i = 0; i < 3; i++) yield return Leap(cx + step, i == 0 ? .42f : .24f);
            yield return Go(Cei(bead.cx), 1250, d); yield return Snap(1, false); yield return Pounce(); yield return Stuck2(1.4f);
        }

        // ================================================================= the puppet
        SpriteRenderer hump; UnityEngine.Rendering.SortingGroup grp; UnityEngine.Rendering.Universal.Light2D glow; float humpK;
        /// Everything that is not the puppet: the hump in the soil, the flowers, the teeth in the grass, the light it gives off.
        void Loose(float dt)
        {
            if (!hump) hump = Art.Put(g.actors, "boss/petalmaw.mound", Art.Actor - 1); hump.enabled = humpK > .03f; var f = Foot; hump.transform.position = U.W(f.x, f.y); hump.transform.rotation = Quaternion.Euler(0, 0, feet); hump.transform.localScale = new Vector3(.72f + Sin(anim * 31) * .03f, (1.1f + Sin(anim * 23) * .09f) * humpK, 1);
            if (!glow) glow = Art.Lamp(rig.root, Palette.Css("#ffe2b8"), 0, 9, new Vector2(0, 6)); glow.intensity = sink > 100 ? 0 : phase > 2 ? .85f : phase > 1 ? .4f : 0; glow.color = Palette.Css(phase > 2 ? "#ffc4cc" : "#ffe9b8");
            foreach (var b in buds) { b.stem.enabled = b.face.enabled = b.grow > .03f; float s = b.k * b.grow, lean = -b.turn * 16 + Sin(anim * 1.4f + b.ph) * 5; b.stem.transform.position = U.W(b.x, GY + 3); b.stem.transform.rotation = Quaternion.Euler(0, 0, lean); b.stem.transform.localScale = new Vector3(b.k * Mathf.Min(1, b.grow * 1.6f), s, 1); b.face.transform.position = U.W(b.x, GY + 3) + Quaternion.Euler(0, 0, lean) * new Vector3(0, 2.15f * s, 0); b.face.transform.rotation = Quaternion.Euler(0, 0, lean * 1.6f); b.face.transform.localScale = new Vector3(.74f * b.k * Mathf.Min(1, b.grow * 1.6f) * (1 - b.shut * .62f), .74f * b.k * Mathf.Min(1, b.grow * 1.6f) * (1 + b.shut * .15f), 1); }
            for (int i = 0; i < teeth.Count; i++) { int d = i < 4 ? -1 : 1; teeth[i].transform.position = U.W(cx + d * (66 + i % 4 * 30), GY + 7 - Sin(anim * 1.1f - i % 4 * .5f) * 5); }
        }
        void Ease(float dt) { humpK = Mathf.Lerp(humpK, bulge > 0 && sink > 200 ? 1 : 0, U.Damp(16, dt)); foreach (var b in buds) { b.grow += (b.to - b.grow) * U.Damp(b.to > b.grow ? 5 : 14, dt); b.shut += (b.toShut - b.shut) * U.Damp(14, dt); b.turn += (Mathf.Clamp((bead.cx - b.x) / 160, -1, 1) - b.turn) * U.Damp(4, dt); b.k += (b.toK - b.k) * U.Damp(4, dt); } }
        const float HY = 6.8f; static readonly Vector3 Mid = new Vector3(-1.15f, .1f, 0); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        class Petal { public Transform t; public SpriteRenderer sr; public float r; public bool back; public int order; } readonly List<Petal> petals = new List<Petal>(); class Arm_ { public Transform a, f, h; public Vector3 v; public int side; } readonly Arm_[] arms = { new Arm_ { side = -1 }, new Arm_ { side = 1 } };
        Transform head, up, low; readonly List<Transform> plumes = new List<Transform>(); readonly Dictionary<string, Transform> P = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> S = new Dictionary<string, SpriteRenderer>(); readonly List<SpriteRenderer> extra = new List<SpriteRenderer>();
        LineRenderer stalk, hang; readonly LineRenderer[] legs = new LineRenderer[6]; readonly SpriteRenderer[] claws = new SpriteRenderer[6], barbs = new SpriteRenderer[4]; readonly Vector3[] st = new Vector3[25], pts = new Vector3[26], lg = new Vector3[9]; Vector2 headS; float angS, sweep, swirl, spinA; bool drawn;
        static Material Mat(string n, bool flash = false) { string k = n + flash; if (mats.TryGetValue(k, out var m) && m && m.mainTexture) return m; var t = Art.Tex("boss/petalmaw." + n); t.wrapModeU = TextureWrapMode.Repeat; return mats[k] = new Material(flash ? Art.Flash : Art.Lit) { mainTexture = t }; }
        /// One flash material per picture: a single shared one draws every part with the first part's picture.
        static Material FlashOf(SpriteRenderer r) { var t = r.sprite.texture; string k = "flash " + t.name; if (mats.TryGetValue(k, out var m) && m && m.mainTexture) return m; return mats[k] = new Material(Art.Flash) { mainTexture = t }; }
        /// A cord whose drawing repeats every so often along its length.
        LineRenderer Line(string n, float width, int order, Transform parent) { var l = Art.Thread(parent, 1, order); l.sharedMaterial = Mat(n); l.textureMode = LineTextureMode.Stretch; l.widthMultiplier = width; l.numCapVertices = 0; return l; }
        void Build()
        {
            int plume = 0, limb = 0; foreach (Transform t in rig.root) { var sr = t.GetComponent<SpriteRenderer>(); sr.sortingOrder *= 4; string n = t.name.Substring(t.name.LastIndexOf('.') + 1); if (t.name.EndsWith(".glow")) n = t.name.EndsWith("eyes.glow") ? "eyeglow" : "throat"; if (n is "arm" or "fore" or "hand") { var a = arms[limb / 3]; if (limb < 3) sr.color = new Color(.6f, .6f, .72f); if (n == "arm") a.a = t; else if (n == "fore") a.f = t; else a.h = t; limb++; extra.Add(sr); } else if (n is "petal" or "back") petals.Add(new Petal { t = t, sr = sr, back = n == "back", order = sr.sortingOrder }); else if (n == "plume") { plumes.Add(t); extra.Add(sr); plume++; } else { P[n] = t; S[n] = sr; } }
            for (int i = 0; i < petals.Count; i++) petals[i].r = i < 9 ? -1 + i * .25f : -.86f + (i - 9) * .245f;   // where it hangs across the gown, -1 at the front hem to 1 at the back
            head = Kit.Node("head", rig.root); up = Kit.Node("up", head); low = Kit.Node("low", head); foreach (var n in new[] { "ruff", "gullet", "throat" }) P[n].SetParent(head, false); foreach (var t in plumes) t.SetParent(up, false); foreach (var n in new[] { "jawU", "crack", "eyeglow", "eye1" }) P[n].SetParent(up, false); foreach (var n in new[] { "jawL", "tongue" }) P[n].SetParent(low, false);
            stalk = Line("stalk", .92f, 6, rig.root); stalk.positionCount = 25; stalk.widthCurve = new AnimationCurve(new Keyframe(0, .95f), new Keyframe(.4f, .7f), new Keyframe(.62f, .86f), new Keyframe(1, .56f)); stalk.textureScale = new Vector2(3.4f, 1); hang = Line("vine", 1.3f, Art.Actor, g.actors); hang.positionCount = 14; hang.enabled = false; for (int i = 0; i < 4; i++) barbs[i] = Art.Put(rig.root, "boss/petalmaw.barb", 5, default, .5f);
            for (int i = 0; i < 6; i++) { bool far = i % 2 == 1; legs[i] = Line("root", .62f, far ? 1 : 3, rig.root); legs[i].positionCount = 9; legs[i].widthCurve = new AnimationCurve(new Keyframe(0, 1.1f), new Keyframe(.5f, .75f), new Keyframe(1, .3f)); legs[i].textureScale = new Vector2(1.6f, 1); legs[i].startColor = legs[i].endColor = far ? new Color(.6f, .55f, .66f) : Color.white; claws[i] = Art.Put(rig.root, "boss/petalmaw.claw", far ? 2 : 4, default, .8f); claws[i].color = legs[i].startColor; }
        }
        void Tear() { for (int i = 0; i < petals.Count; i++) { var p = petals[i]; if (!p.back && i % 2 == 0) { fx.Scrap(p.sr, 1); p.sr.sprite = null; } else if (i % 3 != 1) p.sr.sprite = Art.Get(p.back ? "boss/petalmaw.ragback" : "boss/petalmaw.rag"); } petals.RemoveAll(p => !p.sr.sprite); S["eye1"].sprite = Art.Get("boss/petalmaw.hot1"); S["throat"].color = Palette.Css("#ff9a4a"); }
        void Shed() { var p = petals[Random.Range(0, petals.Count)]; fx.Scrap(p.sr, Rand(-1, 1)); p.sr.sprite = null; petals.Remove(p); }
        public override void Gone() { Clear(); if (hump) Kit.Kill(hump.gameObject); foreach (var q in traps) { Kit.Kill(q.a.gameObject); Kit.Kill(q.b.gameObject); } traps.Clear(); if (hang) Kit.Kill(hang.gameObject); foreach (var v in vines) { Kit.Kill(v.l.gameObject); Kit.Kill(v.bud.gameObject); } foreach (var s in spikes) Kit.Kill(s.pic.gameObject); vines.Clear(); spikes.Clear(); }
        static Vector3 R(float X, float Y) => new Vector3(-X / 32, -Y / 32, 0);
        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) { float u = 1 - t; return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }
        /// Where the gown is gathered, and the shoulders, along the spine (0 the root, 1 the head).
        const int Waist = 10, Chest = 16; static Vector2 Dir(float a) => new Vector2(-Cos(a * Mathf.Deg2Rad), -Sin(a * Mathf.Deg2Rad)); static float Ang(Vector2 d) => Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg;
        void Spine() { var hw = Head(); var to = In(hw); Spine(to, HeadAng(hw.y)); }
        void Spine(Vector2 h, float an)
        {   // hips back, chest forward, neck back, head high; when the head flies out the curve pays out like a whip
            float T = anim, sw = Sin(T * 1.3f) * 9, ca = Cos(an), sa = Sin(an), px = h.x - ca * 36, py = h.y - sa * 36, straight = Mathf.Clamp01(aimK + droop * .9f); Vector3 a = R(0, -lift - (rooted ? 14 : 24)), b = R(-76 + sw - rear * 22 + aimK * 18 - tilt * 14, -lift - 98 + crouch * 14), d = R(px, py); var c = Vector3.Lerp(R(84 - sw * .8f - rear * 50, -lift - 150 + crouch * 22), R(px - ca * 90 - 10 + sw, Min(-30, py - sa * 90 + 50)), straight); for (int i = 0; i < 25; i++) st[i] = Bez(a, b, c, d, i / 24f);
        }
        protected override IEnumerable<Box> Shape()
        {
            if (rig == null || dead || !head) yield break; if (mode is "dormant" or "intro" || sink > 130) yield break;
            foreach (var q in Skull()) yield return q; Spine(); for (int i = 1; i < 24; i += 2) { float r = i < 12 ? 21 : 13; var p = Out(new Vector2(-st[i].x * 32, -st[i].y * 32)); yield return new Box(p.x - r, p.y - r, r * 2, r * 2); } if (!rooted) for (int i = 0; i < 3; i++) { var p = Out(new Vector2(0, -lift + 14 + i * 20)); yield return new Box(p.x - 16, p.y - 12, 32, 24); }
        }
        IEnumerable<Box> Skull() { var q = Head(); float an = HeadAng(q.y); var o0 = Out(default); var dd = Out(new Vector2(Cos(an), Sin(an))) - o0; float ca = dd.x, sa = dd.y; for (int i = -2; i <= 2; i++) { float r = 20 - i * 3.5f; yield return new Box(q.x + ca * i * 17 - r, q.y + sa * i * 17 - r, r * 2, r * 2); } }
        /// The jaws bite while they are open, and while it runs or falls. The stalk is only a stalk, and a head stuck in the soil is harmless.
        protected override bool Solid => (jaw > .45f || loose || going > 0) && open < .3f && !stunned && sink < 40 && mode == "fight"; public override IEnumerable<Box> HitBoxes()
        {
            if (Solid && !dead) { foreach (var q in Skull()) yield return new Box(q.x + 5, q.y + 5, q.w - 10, q.h - 10); } foreach (var z in hits) yield return z;
        }
        /// (angle from the shoulder, reach, turn of the leaf) for front and back arm. 0 ahead, 90 down, minus up
        Vector3 Gesture(int side)
        {
            float T = anim, s = Sin(T * 1.3f + side); if (gF.y > 0 && side > 0) return gF; if (gB.y > 0 && side < 0) return gB;
            var v = side > 0 ? new Vector3(8 + s * 5, 2.75f, -38 + s * 8) : new Vector3(-148 + s * 5, 2.7f, 46 - s * 8); return v;
        }
        /// A leaf laid along the floor, never through it.
        static float Off(float a, float room) { if (Sin(a * Mathf.Deg2Rad) * 2.2f <= room) return a; float l = Mathf.Asin(Mathf.Clamp(room / 2.2f, -.2f, 1)) * Mathf.Rad2Deg; return Cos(a * Mathf.Deg2Rad) >= 0 ? l : 180 - l; }
        Vector3 gF, gB; void Pose(Vector3 f, Vector3 b) { gF = f; gB = b; } void Pose() => gF = gB = default;
        protected override void Draw(float dt)
        {
            if (rig == null || !head) return; if (mode == "dormant") rig.shut = true; bool flash = flashT > 0; rig.root.localPosition = new Vector3(0, -sink / 32, 0); if (!grp) grp = rig.root.GetComponent<UnityEngine.Rendering.SortingGroup>(); if (grp) grp.sortingOrder = sink > 20 ? -25 : Art.Actor; Loose(dt); if (going > 0) { rig.walk = gait; rig.going = 1; } bool upr = Upright; float bell = Mathf.SmoothStep(0, 1, Mathf.Clamp01((-Cos(feet * Mathf.Deg2Rad) - .55f) / .4f)); float T = anim, L = lift / 32, bud = 1 - wake; var hw = Head(); var to = In(hw); float an = HeadAng(hw.y), k = drawn ? U.Damp(45, dt) : 1; bool first = !drawn; drawn = true; if (bud > 0) { float e = bud * bud * (3 - 2 * bud); to = Vector2.Lerp(to, new Vector2(4, -lift - 156), e); an = Mathf.Lerp(an, -1.42f, e); }
            float was = headS.x; headS = Vector2.Lerp(headS, to, k); angS = Mathf.Lerp(angS, an, k); sweep = Mathf.Lerp(sweep, Mathf.Clamp((headS.x - was) / Max(dt, .004f) / 900, -1, 1), U.Damp(10, dt));
            // a turn on the spot: the whole figure narrows and widens, and the gown flies out
            swirl = Mathf.MoveTowards(swirl, twirl ? 1 : 0, dt * 5); if (twirl) spinA += dt * 15; else if (Abs(Sin(spinA * .5f)) > .02f) { float was2 = Mathf.Floor(spinA / TAU); spinA += dt * 12; if (Mathf.Floor(spinA / TAU) > was2) spinA = 0; } float tw = Cos(spinA); if (Abs(tw) < .24f) tw = tw < 0 ? -.24f : .24f; rig.root.localScale = new Vector3(tw, 1, 1);
            // the spine
            Spine(headS, angS); if (bud > 0) for (int i = 0; i < 25; i++) st[i] = Vector3.Lerp(st[i], new Vector3(Sin(i * .26f) * .16f, (lift + 14) / 32 + i / 24f * 4.0f, 0), bud);
            // the head, hinge and jaws
            float shake = shiver * Sin(T * 50) * .05f; var rot = Quaternion.Euler(0, 0, (angS + Sin(T * 1.1f) * .04f) * Mathf.Rad2Deg); head.localRotation = rot; head.localPosition = R(headS.x, headS.y) + new Vector3(shake, 0, 0) - rot * Mid; float hinge = upr ? GY - 26 - (By + headS.y - Sin(angS) * 36) : 96, dip = Mathf.Asin(Mathf.Clamp(hinge / 96, 0, 1)) * Mathf.Rad2Deg - angS * Mathf.Rad2Deg, lo = Mathf.Clamp(jaw * 30, 0, Max(0, dip)); low.localRotation = Quaternion.Euler(0, 0, lo); up.localRotation = Quaternion.Euler(0, 0, -jaw * 27 - (jaw * 30 - lo) * .6f + Sin(T * 2) * 1.2f);
            foreach (var n in new[] { "ruff", "gullet", "jawU", "jawL", "crack" }) P[n].localPosition = Vector3.zero; P["eyeglow"].localPosition = P["eye1"].localPosition = new Vector3(-.64f, .5f); P["throat"].localPosition = new Vector3(-1.1f, 0); P["tongue"].localPosition = new Vector3(-.45f, -.12f); for (int i = 0; i < plumes.Count; i++) { plumes[i].localPosition = new Vector3(.06f - i * .12f, .5f + i * .08f); plumes[i].localRotation = Quaternion.Euler(0, 0, -34 + i * 27 + Sin(T * 1.7f - i * .6f) * 4 - sweep * 22 + flare * 9 - droop * 24 + shiver * Sin(T * 44 + i * 2) * 3); plumes[i].localScale = Vector3.one * (1 - i * .12f) * (1 - bud); }
            float glow = Mathf.Clamp01(jaw * 1.1f); S["throat"].color = S["throat"].color.A(glow); S["gullet"].enabled = jaw > .06f; P["gullet"].localScale = new Vector3(.95f, Mathf.Clamp(jaw * 1.02f, .1f, 1), 1); float tg = Max(lure, open * .8f); S["tongue"].enabled = tg > .08f && jaw > .1f; P["tongue"].localScale = new Vector3(.35f + tg * .4f, .45f + tg * .22f, 1); P["tongue"].localRotation = Quaternion.Euler(0, 0, -jaw * 24 + open * 12 + Sin(T * 3) * 4);
            S["eyeglow"].color = Color.white.A(mode == "dormant" || rig.shut ? 0 : tele > 0 || frenzy ? .8f : .3f); S["crack"].enabled = phase > 1; if (!frenzy) S["eye1"].sprite = Art.Get(tele > 0 ? "boss/petalmaw.hot1" : "boss/petalmaw.eye1");
            // the gown: a shut bud while it sleeps, it peels open petal by petal, hangs, sways, and stands out as it turns
            var wa = st[Waist]; float lean = Vector2.SignedAngle(Vector2.up, st[Waist + 1] - st[Waist - 1]); P["waist"].localPosition = wa; P["waist"].localRotation = Quaternion.Euler(0, 0, lean); P["waist"].localScale = Vector3.one * .9f; float wide = 21 + flare * 34 + swirl * 46 + rear * 5 + jaw * 3 - aimK * 6 + (swinging ? -10 : 0) + (rooted ? 0 : 5), floorY = (upr ? GY - By : 0) / 32 + wa.y; stalk.textureScale = new Vector2(3.4f * Max(1, (headS - new Vector2(0, -lift)).magnitude / 250), 1);
            foreach (var p in petals)
            {
                float w0 = Mathf.Clamp01(wake * 1.7f - (1 - Abs(p.r)) * .7f), o = w0 * w0 * (3 - 2 * w0), side = p.r < 0 ? -1 : 1, hangs = p.r * wide * (p.back ? 1.12f : 1) + Max(0, p.r) * 20 + sweep * 26 + lean * .18f + Sin(T * 1.5f + p.r * 3) * 2.4f + shiver * Sin(T * 44 + p.r * 9) * 3 + (stunned || mode == "dying" ? p.r * 14 : 0), shut = side * (180 - Abs(p.r) * 11); hangs = Mathf.Lerp(hangs, side * (180 - Abs(p.r) * (34 + flare * 58)) + Sin(T * 1.5f + p.r * 3) * 3, bell);
                float a = -90 + Mathf.Lerp(shut, hangs, o), s = (p.back ? 1f : .92f) * Mathf.Lerp(1.02f, 1, o) * (1 - Mathf.Clamp01(L / 2) * .16f) * (1 + flare * .06f + Max(0, p.r) * .2f * o - Max(0, -p.r) * .06f * o); float dn = -Sin(a * Mathf.Deg2Rad) * 3.3f * s; if (bell < .3f && dn > floorY - .05f && Cos(a * Mathf.Deg2Rad) != 0) { float lim = Mathf.Asin(Mathf.Clamp((floorY - .05f) / (3.3f * s), 0, 1)) * Mathf.Rad2Deg; if (floorY < 2.2f) a = Cos(a * Mathf.Deg2Rad) >= 0 ? -lim : -180 + lim; else s *= Max(.6f, (floorY - .05f) / dn); }
                p.t.localPosition = wa + new Vector3(p.r * .16f, -.05f); p.t.localRotation = Quaternion.Euler(0, 0, a); p.t.localScale = new Vector3(s, (p.r < 0 ? -1 : 1) * s * (1 - swirl * .12f) * (Abs(p.r) < .1f ? .92f : 1), 1); p.sr.sortingOrder = p.order + (o < .55f ? 200 : 0);
            }
            // arms: a shoulder on the spine, two canes, a leaf
            foreach (var m in arms)
            {
                var v = Gesture(m.side); if (stunned || mode == "dying") v = m.side > 0 ? new Vector3(62, 2.6f, 20) : new Vector3(120, 2.5f, -10); if (first) m.v = v; float r = U.Damp(aimK > .5f ? 26 : 12, dt); m.v = new Vector3(Mathf.Lerp(m.v.x, v.x, r), Mathf.Lerp(m.v.y, v.y, r), Mathf.Lerp(m.v.z, v.z, r)); var sh = (Vector2)st[Chest] + new Vector2(m.side * -.06f, 0); const float A = 1.44f, B = 1.5f; float ang = m.v.x - lean * .4f, d = Clamp(m.v.y, .4f, A + B - .02f); var w = sh + Dir(ang) * d; float fl = (upr ? GY - By : 0) / 32 + .25f; if (w.y < fl) { w.y = fl; ang = Ang(w - sh); d = Clamp((w - sh).magnitude, .4f, A + B - .02f); }
                float q = Mathf.Acos(Clamp((A * A + d * d - B * B) / (2 * A * d), -1, 1)) * Mathf.Rad2Deg * (m.side > 0 ? 1 : -1); var el = sh + Dir(ang + q) * A; var wr = sh + Dir(ang) * d; float fa = Ang(wr - el); m.a.localPosition = sh; m.a.localRotation = Quaternion.Euler(0, 0, ang + q - 90); m.f.localPosition = el; m.f.localRotation = Quaternion.Euler(0, 0, fa - 90); m.h.localPosition = wr; m.h.localRotation = Quaternion.Euler(0, 0, Off(fa + m.v.z + Sin(T * 1.9f + m.side) * 4, wr.y - fl + .3f) - 90 + shiver * Sin(T * 47) * 4); m.h.localScale = new Vector3(m.side > 0 ? 1 : -1, 1, 1) * (1 - bud * .4f); foreach (var t in new[] { m.a, m.f, m.h }) t.gameObject.SetActive(bud < .7f);
            }
            // below
            S["mound"].enabled = rooted; S["ball"].enabled = !rooted; P["ball"].localPosition = new Vector3(0, L + .55f, 0); if (rooted) P["mound"].localScale = new Vector3(1 + shiver * Sin(T * 40) * .012f, 1 + shiver * Sin(T * 53) * .05f, 1) * .86f;
            for (int i = 0; i < 4; i++) { int j = i < 2 ? 3 + i * 3 : 13 + (i - 2) * 5; var dir = (st[j + 1] - st[j - 1]).normalized; int s = i % 2 == 0 ? 1 : -1; var n = new Vector3(-dir.y, dir.x, 0) * s; barbs[i].transform.localPosition = st[j] + n * .24f; barbs[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - s * 24); barbs[i].flipY = s > 0; barbs[i].enabled = bud < .5f; barbs[i].sharedMaterial = flash ? FlashOf(barbs[i]) : Art.Lit; }
            if (flash) { foreach (var pt in petals) pt.sr.sharedMaterial = FlashOf(pt.sr); foreach (var part in S.Values) part.sharedMaterial = FlashOf(part); foreach (var part in extra) part.sharedMaterial = FlashOf(part); }
            for (int i = 0; i < 25; i++) st[i] = rig.root.TransformPoint(st[i]); stalk.SetPositions(st); stalk.sharedMaterial = Mat("stalk", flash);
            // roots for legs, up on their points
            for (int i = 0; i < 6; i++)
            {
                legs[i].enabled = claws[i].enabled = !rooted; if (rooted) continue; float ph = rig.walk * 1.6f + i * 1.05f, go = rig.going, step = go * Sin(ph) * 22 + (1 - go) * Sin(T * 1.6f + i) * 3, upY = go * Max(0, Cos(ph)) * 18, side = i < 3 ? -1 : 1; float ax = -12 + i * 5, ex = (-62 + i * 25f) * (swinging ? .5f : 1) + step, fy = swinging ? -lift + 84 + Sin(T * 6 + i) * 8 : -upY - 13;
                Vector3 p0 = R(ax, -lift - 24), p1 = R(ax + side * 34 + step * .3f, -lift - 8 - crouch * 10), p2 = R(ex + side * 5, (fy - lift) * .4f - 6), p3 = R(ex, fy); for (int j = 0; j < 9; j++) lg[j] = rig.root.TransformPoint(Bez(p0, p1, p2, p3, j / 8f)); legs[i].SetPositions(lg); claws[i].transform.localPosition = p3 + new Vector3(0, .06f, 0); claws[i].flipX = ex < 0;
            }
            // the vine it hangs from, the vines it whips with, the roots it sends
            hang.enabled = anchor != null; if (anchor is Vector3 q0_) { Vector3 h0 = arms[1].h.position, h1 = Vector3.Lerp(h0, U.W(q0_.x, q0_.y), anchorK); float len = (h1 - h0).magnitude; for (int i = 0; i < 14; i++) { float t = i / 13f; pts[i] = Vector3.Lerp(h0, h1, t) + new Vector3(Sin(t * 9 + T * 8) * .1f * Sin(t * PI), 0, 0); } for (int i = 0; i < 14; i++) hang.SetPosition(i, pts[i]); hang.textureScale = new Vector2(Max(.3f, len / 3.4f), 1); }
            foreach (var v in vines)
            {
                v.l.enabled = v.bud.enabled = true; float yC = GY - v.y, len; Vector3 e, e0; if (v.state == 0) { float q0 = Mathf.Clamp01(v.t / v.tele * 2.4f), top = (v.high ? v.y + 26 : 58) * q0; for (int i = 0; i < 26; i++) { float t = i / 25f; if (v.wall) { pts[i] = U.W(v.x + v.dir * (70 * q0 * t - 10), yC + Sin(t * 3 + T * 11) * 6 * t); continue; } pts[i] = U.W(v.x + v.dir * (16 - 26 * Sin(t * 2.6f) * t + Sin(t * 3 + T * 11) * 5 * t), GY + 4 - top * t); } len = (v.wall ? 70 : top) / 32; e = pts[25]; e0 = e - new Vector3(v.dir * .6f, v.wall ? 0 : .2f, 0); }
                else { for (int i = 0; i < 26; i++) { float t = i / 25f, D = v.len * t, rise = v.high ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(D / 110)) : Mathf.Clamp01(D / 30); pts[i] = U.W(v.x + v.dir * D, v.wall ? yC : Lerp(GY + 4, yC, rise) - Sin(D * .045f - T * 22) * 6 * t); } len = v.len / 32; e = pts[25]; e0 = pts[23]; }
                v.l.SetPositions(pts); v.l.textureScale = new Vector2(Max(.2f, len / 3.85f), 1); var dd = e - e0; v.bud.transform.position = e; v.bud.transform.localScale = new Vector3(.82f, .82f * (1 + Sin(T * 30) * .06f), 1); v.bud.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg);
            }
            foreach (var q in traps)
            {   // flat in the grass, then standing, then shut
                float kk = q.bit ? 1 : Mathf.Clamp01(q.t / Min(q.tele, .8f)), up = Mathf.SmoothStep(0, 1, kk * 1.4f), age = q.t - (q.tele > 9 ? 0 : q.tele), shut = q.bit ? Mathf.Clamp01(age / .08f) : 0, gone = q.bit && q.tele < 9 ? Mathf.Clamp01((age - .45f) / .3f) : !q.bit && q.tele < 9 && q.t > 4.9f ? Mathf.Clamp01((q.t - 5) / .3f) : 0, spread = Mathf.Lerp(q.t > 4.9f && !q.bit ? 46 : 74 - up * 30 + Sin(T * 34) * 2 * kk, 0, shut), hi = up * (1 - gone);
                foreach (var (sr, d) in new[] { (q.a, -1), (q.b, 1) }) { sr.enabled = hi > .02f; sr.sortingOrder = hi < .97f ? -25 : (q.tele > 9 ? 26 : Art.Actor + 12) + (d > 0 ? 0 : 1); sr.transform.position = U.W(q.x + d * Mathf.Lerp(15, 5, shut) * q.k, GY + 6 + (1 - hi) * 125 * q.k); sr.transform.localScale = new Vector3(-d * q.k, q.k * (1 + (q.bit && q.tele > 9 ? Sin(T * 9) * .04f : 0)), 1); sr.transform.rotation = Quaternion.Euler(0, 0, -d * spread); }
            }
            foreach (var s in spikes) { s.pic.enabled = s.up || s.t > s.tele * .4f; s.pic.transform.localScale = new Vector3(.62f, s.up ? s.h / 32 / 3.5f : .09f + Sin(T * 50) * .02f, 1); }
        }
    }
}
