using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Hungry Bloom: a flytrap that dances, in a gown of its own petals. Rooted, it is all reach: a lunging head on a whip of a stalk,
    /// vines that sweep low and high, an inhale. Hurt it enough and it tears itself out of the soil to hunt on its roots.
    [BossId("petalmaw")]
    public class Petalmaw : Boss
    {
        class Vine { public float x, y, h, max, tele, t, len; public int dir, state; public bool high, dead; public LineRenderer l; public SpriteRenderer bud; } readonly List<Vine> vines = new List<Vine>();
        class Spike { public float x, t, tele, H, h; public bool up, dead; public SpriteRenderer pic; } readonly List<Spike> spikes = new List<Spike>();
        // the pose eases toward these targets
        float jaw, rear, crouch, tilt, shiver, wake, flare, open, droop, tJaw, tRear, tCrouch, tTilt, tShiver, tWake, tFlare, tOpen, tDroop, lure, tLure, lift; bool rooted = true, frenzy, swinging, twirl;
        Vector2? aim; float aimK, aimTo, aimRate = 30, aimAng, pull; int pullDir = 1; float pullSpeed; Vector3? anchor; float anchorK;

        public Petalmaw(Game g, Marker m) : base(g, m, new BossCfg { id = "petalmaw", music = "boss", w = 150, h = 250, stagger = 40, staggerWindow = 2.4f, staggerTime = 1.4f, glints = 160, introTime = 2.6f, warn = new Color(.93f, .98f, .67f) }) { if (dead) return; trigger = new Box(cx - 420, arena.y, 840, arena.h); Build(); }

        // ================================================================= body
        float GY => groundY; float By => y + h; float Hi => arena.x + arena.w; float LegLift => rooted ? 0 : 64 - crouch * 22; float F => speedMul / 60;
        /// The head at rest, from the foot of the stalk; +x is the way it faces.
        Vector2 Rest() => new Vector2(44 + Sin(anim * 1.3f) * 8 - rear * 56 - tilt * 14 + droop * 74, Min(-lift - 234 - Sin(anim * 1.9f) * 5 - rear * 24 + crouch * 26 + droop * 182, -50));
        Vector2 Head() { var r = Rest(); var p = new Vector2(cx + r.x * facing, By + r.y); return aim != null && aimK > 0 ? Vector2.Lerp(p, aim.Value, aimK) : p; }
        /// Nose down is positive. It never digs its chin through the floor.
        float HeadAng(float hy) { float a = -.12f - rear * .4f - tilt * .45f + droop * .4f + crouch * .12f; if (aimK > 0) a += (aimAng - a) * aimK; return Min(a, Mathf.Asin(Mathf.Clamp((GY - 22 - hy) / 70, -.1f, 1))); }
        float Front(float W, float off = 30) => facing > 0 ? cx + off : cx - off - W;
        void StrikeAt(float X, float Y, float rate = 34) { var q = Head(); aim = new Vector2(X, Y); aimRate = rate; aimTo = 1; aimAng = Clamp(Atan2(Y - q.y, (X - q.x) * facing), -.9f, 1.25f); }
        void Retract(float rate = 9) { aimTo = 0; aimRate = rate; }
        void Dirt(float X, int n, float sp = 260) { fx.Bits(X, GY - 4, n * 3 / 2 + 1, Palette.Css("#7d5636"), sp * 1.4f, -1.57f, 2, .34f); fx.Dust(X, GY, n / 4, look.dust, sp * .6f, -1.57f, 2.6f, .7f); }
        Color Wine => Palette.Css(frenzy ? "#e0405a" : "#b02a50"); static readonly Color Bile = Palette.Css("#eef58c");
        protected override void Idle(float dt) { tWake = 0; tDroop = droop = 0; }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; if (At(.3f)) { tDroop = 0; Sfx("rustle", 1.4f, .7f); } if (At(.7f)) { tWake = 1; Sfx("grow", 1.3f, .8f); var q = Head(); fx.Bits(q.x, q.y, 20, Wine, 420); fx.Fluff(q.x, q.y, 8, Palette.Bone, 300); }
            if (At(1)) { Sfx("screech", 1.2f, .7f); Shake(10, 1); g.cam.Punch(1); tRear = tJaw = tFlare = tLure = 1; Pose(new Vector3(-12, 2.9f, -40), new Vector3(-168, 2.9f, 40)); var q = Head(); fx.Ring(q.x, q.y, 40, 380, .8f, Bile); } if (t > 1 && t < 1.9f && Rnd() < .5f) { var q = Head(); fx.Spark(q.x + facing * 50, q.y, 2, Bile, 340, facing > 0 ? 0 : PI, 1.4f); } if (At(2.1f)) { tRear = tJaw = tFlare = tLure = 0; Pose(); }
        }
        protected override void OnInterrupt()
        {
            pull = 0; anchor = null; Retract(10); swinging = noStagger = twirl = false; Pose(); tRear = tJaw = tCrouch = tTilt = tShiver = tFlare = tOpen = tLure = 0; if (mode == "fight") tDroop = 0; foreach (var v in vines) if (v.state == 0) v.dead = true; foreach (var s in spikes) if (!s.up) s.dead = true;
        }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? Uproot() : Shred()); Chain(n == 2 ? "swing" : "devour"); }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); var q = Head(); fx.Bits(q.x, q.y, 22, Wine, 380); tDroop = tCrouch = 1; tJaw = .45f; tOpen = 1; yield return .3f; Dirt(Head().x, 8, 180); Sfx("land"); yield return cfg.staggerTime; stunned = false; tDroop = tJaw = tCrouch = tOpen = 0; yield return .3f;
        }
        IEnumerator Uproot()
        {
            noStagger = true; tRear = tJaw = tShiver = tFlare = 1; tDroop = 0; Pose(new Vector3(58, 2.9f, 10), new Vector3(118, 2.9f, -10)); tele = 1.2f; Sfx("bossRoar", 1.4f); Shake(8, 1.2f); g.cam.Punch(1); for (int i = 0; i < 12; i++) { Dirt(cx + Rand(-100, 100), 4); if (i % 3 == 0) { Sfx("rockBreak", .6f, .8f); Squash(1.08f, .93f); } yield return .1f; }
            rooted = false; Sfx("slam", 1.4f, .8f); Sfx("explode"); Shake(12, .5f); g.SlowMo(.3f, .35f); Dirt(cx, 34, 420); Dirt(cx - 60, 12, 360); Dirt(cx + 60, 12, 360); fx.Ring(cx, GY - 20, 30, 300, .6f, Bile); Squash(.8f, 1.25f); tRear = tJaw = tShiver = tFlare = 0; twirl = true; Pose(new Vector3(-62, 2.8f, -30), new Vector3(-118, 2.8f, 30)); yield return .45f; twirl = false; yield return .25f; Pose(); noStagger = false;
        }
        IEnumerator Shred()
        {
            if (rooted) yield return Uproot(); noStagger = true; tRear = tJaw = tFlare = tShiver = 1; Pose(new Vector3(60, 1.4f, 70), new Vector3(120, 1.4f, -70)); tele = 1; Sfx("bossRoar", 1.5f, .85f); Shake(9, 1); yield return .5f; frenzy = true; Tear(); Pose(new Vector3(-20, 2.9f, -20), new Vector3(-160, 2.9f, 20)); var q = Head(); g.SlowMo(.3f, .45f); g.cam.Punch(1); Sfx("slash", 1.4f, .8f); Sfx("phase", 1.2f); fx.Bits(q.x, q.y, 50, Wine, 620, -1.57f, TAU, .4f, 1.3f); fx.Fluff(q.x, q.y, 16, Palette.Bone, 420); fx.Ring(q.x, q.y, 30, 320, .7f, Palette.Candle); yield return .6f; Pose(); tRear = tJaw = tFlare = tShiver = 0; noStagger = false; yield return .2f;
        }
        protected override void OnDeath() { OnInterrupt(); foreach (var v in vines) v.dead = true; foreach (var s in spikes) s.dead = true; Sweep(); Retract(6); tJaw = tRear = tFlare = tShiver = tLure = 1; tDroop = 0; g.cam.focus = new Vector2(cx, By - 215); g.cam.focusZoom = .96f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Bloom goes hungry", "Something small climbs out of its throat, looks around, and leaves."); }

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
            Sweep(); var q = Head();
            if (pull > 0)
            {   // the inhale: slower than a walk, so you can always walk out
                float dx = bead.cx - cx; if (dx * pullDir > 0 && Abs(dx) < 1000) room.MoveX(ref bead.m.b, -pullDir * pullSpeed * (g.stats["noKnock"] ? .6f : 1) * dt);
                for (int i = 0; i < 2; i++) { float X = cx + pullDir * Rand(160, 640), Y = GY - Rand(10, 300); fx.Spark(X, Y, 1, Rnd() < .5f ? Bile : Palette.Bone, 640, Atan2(q.y - Y, q.x - X), .1f, .1f, .5f); } if (Rnd() < .2f) fx.Bits(cx + pullDir * Rand(200, 520), GY - Rand(4, 120), 1, Palette.Css("#7fb04a"), 520, pullDir > 0 ? PI + .25f : -.25f, .3f);
            }
            if (Rnd() < (frenzy ? .16f : .07f)) fx.Spark(q.x + Rand(-50, 50), q.y + Rand(-40, 40), 1, frenzy ? Palette.Candle : Bile, 40, -1.57f, 1, .09f, 1.1f);
        }
        void Sweep() { foreach (var v in vines) if (v.dead) { Kit.Kill(v.l.gameObject); Kit.Kill(v.bud.gameObject); } vines.RemoveAll(v => v.dead); foreach (var s in spikes) if (s.dead) Kit.Kill(s.pic.gameObject); spikes.RemoveAll(s => s.dead); }
        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(12, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref jaw, tJaw); E(ref rear, tRear); E(ref crouch, tCrouch); E(ref tilt, tTilt); E(ref shiver, tShiver); E(ref flare, tFlare); E(ref open, tOpen); E(ref droop, tDroop); E(ref lure, tLure); wake = Mathf.MoveTowards(wake, tWake, dt * 1.9f); lift += (LegLift - lift) * U.Damp(14, dt);
            aimK += (aimTo - aimK) * U.Damp(aimRate, dt); if (aimTo == 0 && aimK < .005f) { aimK = 0; aim = null; } if (mode == "dying" && petals.Count > 0 && Rnd() < dt * 9) Shed();
        }

        void Whip(int dir, float max, bool high, float tele)
        {
            var v = new Vine { x = cx + dir * 36, dir = dir, max = max, high = high, y = high ? 104 : 17, h = high ? 38 : 30, tele = tele }; v.l = Line("vine", 1.35f, Art.Actor + 10, g.actors); v.l.positionCount = 26; v.bud = Art.Put(g.actors, "boss/petalmaw.bud", Art.Actor + 11, default, .82f); v.l.enabled = v.bud.enabled = false; vines.Add(v);
            Warn(dir > 0 ? v.x : v.x - max, GY - v.y - v.h / 2, max, v.h, tele);
        }
        void Root(float X, float tele, float H) { var s = new Spike { x = X, tele = tele, H = H, pic = Art.Put(g.actors, "boss/petalmaw.spike", Art.Actor + 9, U.W(X, GY + 3)) }; s.pic.enabled = false; s.pic.flipX = Rnd() < .5f; spikes.Add(s); Warn(X - 18, GY - H, 36, H, tele); }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("snap", () => Snap(0), d < 400 ? 3.2f : .3f); yield return new Attack("whip", Whips, d < 640 ? 2.4f : .8f); yield return new Attack("mortar", Mortar, d > 260 ? 2.4f : 1); yield return new Attack("lure", Lure, d > 300 ? 2 : .9f); yield return new Attack("rain", Rain, 1.3f);
            yield return new Attack("swing", Swing, 2.2f, () => !rooted); yield return new Attack("roots", Roots, 2, () => !rooted); yield return new Attack("scuttle", Scuttle, d > 420 ? 1.8f : 0, () => !rooted); yield return new Attack("devour", Devour, 1.1f, () => phase > 2 && !rooted);
        }

        Vector2 SnapAt()
        {
            float px = cx, py = By - lift - 100, tx = bead.cx, ty = Clamp(bead.cy, arena.y + 90, GY - 46), R = rooted ? 340 : 360; if ((tx - cx) * facing < 70) tx = cx + facing * 70; float dx = tx - px, dy = ty - py, d = Hypot(dx, dy); if (d > R) { tx = px + dx / d * R; ty = py + dy / d * R; } return new Vector2(tx, Min(ty, GY - 46));
        }
        IEnumerator Snap(int n)
        {   // the head coils back, an aim line tracks Bead, locks, and the head lunges along it
            FacePlayer(); tRear = 1; tJaw = .9f; tCrouch = .3f; Pose(new Vector3(-150, 2.6f, 30), new Vector3(-172, 2.9f, 30)); float T = (n > 0 ? .42f : .58f); tele = T; Sfx(n > 0 ? "rustle" : "screech", 1, .8f); var q = Head(); var at = SnapAt(); var line = WarnLine(q.x, q.y, at.x, at.y, 40, T + .03f); var box = Warn(at.x - 58, at.y - 48, 116, 94, T + .03f);
            for (float t = 0; t < T; t += F) { if (t < T - .2f) at = SnapAt(); line.a = Head(); line.b = at; box.box = new Box(at.x - 58, at.y - 48, 116, 94); yield return null; }
            tRear = tCrouch = 0; tJaw = 1; Pose(new Vector3(168, 2.9f, 0), new Vector3(-160, 2.9f, 0)); StrikeAt(at.x - facing * 14, at.y, 36); Sfx("thrust", 1.2f, .8f); yield return .1f; tJaw = 0; jaw *= .3f; Sfx("slam"); Shake(6, .2f); g.cam.Kick(facing * 4, 2); Zone(at.x - 58, at.y - 48, 116, 94, .12f); fx.Spark(at.x + facing * 30, at.y, 8, Palette.Bone, 420); if (at.y > GY - 80) Dirt(at.x, 10);
            if (n < (phase > 2 ? 2 : phase > 1 ? 1 : 0) && Rnd() < .8f) { yield return .14f; Retract(12); yield return Snap(n + 1); yield break; }
            tOpen = 1; tJaw = .2f; Pose(new Vector3(70, 2.8f, 10), new Vector3(125, 2.6f, 0)); yield return .95f - phase * .08f; Pose(); tOpen = tJaw = 0; Retract(8); yield return .35f;   // jaws stuck in the soil: hit the head
        }
        IEnumerator Whips()
        {   // vines lash out of the soil: low (jump it) then high (stay down), or the other way round
            bool first = Rnd() < .5f; var steps = new List<(bool, float)> { (first, .62f), (!first, .46f) }; if (phase > 1) steps.Add((Rnd() < .6f ? first : !first, .9f));
            for (int i = 0; i < steps.Count; i++)
            {
                var (high, T) = steps[i]; FacePlayer(); tCrouch = high ? 0 : .9f; tRear = high ? .9f : .2f; tShiver = 1; Pose(high ? new Vector3(-118, 2.8f, -20) : new Vector3(128, 2.8f, 20), new Vector3(-152, 2.7f, 40)); tele = T; Sfx("rustle"); Whip(facing, 660, high, T); if (i == 2 && phase > 2) Whip(-facing, 528, high, T); yield return T; Pose(high ? new Vector3(8, 2.94f, 0) : new Vector3(40, 2.94f, -10), new Vector3(-172, 2.9f, 20)); tShiver = tCrouch = 0; tRear = -.35f; tJaw = .7f; yield return .24f;
            }
            Pose(); tJaw = tRear = 0; tOpen = .4f; yield return .85f; tOpen = 0;
        }
        IEnumerator Mortar()
        {   // pods stick in the soil as thorn bushes: pogo off them to reach the head
            FacePlayer(); tRear = 1; tJaw = .3f; tTilt = .6f; Pose(new Vector3(-70, 1.6f, -50), new Vector3(-150, 2.2f, 60)); tele = .55f; Sfx("charge"); int n = 2 + phase; float sp = Rand(135, 165); var xs = new List<float>(); for (int i = 0; i < n; i++) { float X = Clamp(bead.cx + (i - (n - 1) / 2f) * sp + Rand(-12, 12), arena.x + 50, Hi - 50); if (Abs(X - cx) > 100) xs.Add(X); }
            const float G = 1200, T = .9f; foreach (var X in xs) WarnFloor(X - 27, 54, .55f + T * speedMul, 34); yield return .55f; tRear = -.3f; tJaw = 1; tTilt = 0; Pose(new Vector3(-24, 2.94f, -10), new Vector3(166, 2.8f, 10)); Sfx("spit", 1.3f, .8f); bool hatch = phase > 2;
            foreach (var X in xs)
            {
                var q = Head(); float sx = q.x + facing * 40; var v = ArcVel(sx, q.y, X, GY - 14, T, G); g.Add(new Pod(this, sx, q.y, v, G, hatch)); fx.Spark(sx, q.y, 5, Bile, 320, Atan2(v.y, v.x), 1); jaw = .7f; Squash(1.05f, .95f); yield return .06f;
            }
            yield return .4f; Pose(); tJaw = tRear = 0; yield return .55f;
        }
        /// A lobbed seed pod; when it lands it bristles, and in the frenzy it hatches thorns.
        class Pod : Shot
        {
            readonly Petalmaw p; readonly bool hatch; Transform burr; public Pod(Petalmaw p, float x, float y, Vector2 v, float grav, bool hatch) : base(p.g, x, y, v.x, v.y, new Opt { gravity = grav, art = "boss/petalmaw.pod", r = 14, life = 4, stick = true, stickLife = hatch ? 2.2f : 2.6f, pogo = "yes" })
            { this.p = p; this.hatch = hatch; o.onStick = _ => { burr = Art.Put(tr, "boss/petalmaw.burr", Art.Actor + 8, new Vector2(0, -.12f), .1f).transform; tr.GetChild(0).gameObject.SetActive(false); p.Dirt(cx, 5, 160); p.Sfx("clink", .8f, .8f); }; o.onDie = _ => { if (!stuck || p.mode != "fight") return; g.fx.Bits(cx, cy, 6, Palette.Css("#4f8a3c"), 240); if (!hatch) return; g.snd.Play("burst", .6f); foreach (float a in new[] { -2.2f, -1.57f, -.94f }) p.Fire(cx, cy - 8, Cos(a) * 320, Sin(a) * 320, new Opt { gravity = 900, art = "boss/petalmaw.thorn", r = 8, life = 1.4f, noScale = true }); }; }
            public override void Render(float a, float dt) { base.Render(a, dt); if (!burr) { if (tr.childCount > 0) tr.GetChild(0).localRotation = Quaternion.Euler(0, 0, -age * 420); return; } float k = Mathf.Lerp(burr.localScale.y, .93f, U.Damp(22, dt)), late = hatch && life < .8f ? 1 : 0; burr.localScale = new Vector3(k * (1 + late * Sin(age * 40) * .08f), k, 1); burr.localRotation = Quaternion.Euler(0, 0, late * Sin(age * 46) * 9); }
        }
        IEnumerator Inhale(float T, float reach, float hh, float speed)
        {
            float x0 = Front(reach); Warn(x0, GY - hh, reach, hh, tele + T + .12f); yield return tele; Sfx("howl", 1.1f, .6f); pull = 1; pullDir = facing; pullSpeed = speed; tShiver = 1; float next = .45f; bool roots = T > 2;
            for (float t = 0; t < T; t += F) { if (roots && (next -= F) <= 0) { next = .75f; float X = Clamp(bead.cx, arena.x + 30, Hi - 30); if ((X - cx) * facing > reach + 50) Root(X, .55f, 92); } if ((int)(t * 3) != (int)((t - F) * 3)) { Sfx("buzz", .7f, .7f); Shake(3, .2f); } yield return null; }
            Pose(new Vector3(150, 2.9f, 0), new Vector3(-165, 2.9f, 0)); pull = 0; tShiver = tFlare = tRear = tTilt = tLure = 0; tJaw = 1; float near = facing > 0 ? x0 + reach * .3f : x0 + reach * .7f; StrikeAt(near, GY - 62, 34); yield return .12f; tJaw = 0; jaw *= .3f; Sfx("slam", 1.4f, .8f); Shake(11, .35f); g.HitStop(.05f); g.cam.Kick(facing * 6, 4); Zone(x0, GY - hh, reach, hh, .14f); Dirt(x0 + reach / 2, 18, 300); fx.Ring(x0 + reach / 2, GY - 50, 20, 170, .35f, Bile); for (float t = 0; t < .12f; t += F) { aim = new Vector2(near + facing * reach * .36f * t / .12f, GY - 60); yield return null; }
        }
        IEnumerator Lure()
        {   // blooms wide, tongue out, then breathes in: walk away, or slip behind it
            FacePlayer(); tFlare = tJaw = tLure = 1; tRear = .5f; tTilt = .4f; Pose(new Vector3(14, 2.9f, -60), new Vector3(-160, 2.9f, 60)); tele = .8f; Sfx("charge", 1, .7f); yield return Inhale(phase > 1 ? 1.6f : 1.3f, 250, 150, 150); if (phase > 1 && DistX() < 330) { yield return .25f; Retract(12); Pose(); Chain("snap"); yield break; } tOpen = 1; tJaw = .2f; Pose(new Vector3(70, 2.8f, 10), new Vector3(125, 2.6f, 0)); yield return 1f; Pose(); tOpen = tJaw = 0; Retract(8); yield return .35f;
        }
        IEnumerator Devour()
        {   // a long breath while roots burst under you, then a gorged collapse: the big opening
            FacePlayer(); tCrouch = tFlare = tJaw = tLure = 1; tRear = .5f; tTilt = .4f; Pose(new Vector3(-14, 2.9f, -50), new Vector3(-166, 2.9f, 50)); tele = 1; Sfx("bossRoar", 1.3f); Shake(6, 1); yield return Inhale(3, 270, 160, 175); tOpen = tDroop = tCrouch = 1; tJaw = .3f; Pose(new Vector3(66, 2.7f, 10), new Vector3(120, 2.6f, 0)); Retract(4); yield return 1.8f; Pose(); tOpen = tDroop = tCrouch = tJaw = 0; Retract(6); yield return .4f;
        }
        /// A petal that falls straight; only the drawing flutters.
        class Leaflet : Shot { readonly float ph = Rand(0, TAU); public Leaflet(Game g, float x, float y, float v, float life, bool hot) : base(g, x, y, 0, v, new Opt { art = hot ? "boss/petalmaw.rag" : "boss/petalmaw.petal", r = 11, life = life, ignoreWalls = true }) { } public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount == 0) return; var t = tr.GetChild(0); t.localRotation = Quaternion.Euler(0, 0, -90 + Sin(age * 5 + ph) * 38); t.localPosition = new Vector3(Sin(age * 5 + ph) * .12f, .45f, 0); t.localScale = new Vector3(1.7f, 1.7f * (.75f + .25f * Cos(age * 7 + ph)), 1); } }
        IEnumerator Rain()
        {   // it turns on the spot, the gown flies out, and crimson petals fall in marked columns
            tFlare = 1; tTilt = .4f; tRear = .2f; twirl = true; Pose(new Vector3(-66, 2.6f, -46), new Vector3(-114, 2.6f, 46)); tele = .6f; Sfx("rustle", 1.4f); yield return .6f; Sfx("burst"); twirl = false; Pose(new Vector3(-16, 2.94f, -20), new Vector3(-164, 2.94f, 20)); tRear = -.1f; var q = st == null ? Head() : new Vector2(cx, By - lift - 110); fx.Bits(q.x, q.y - 30, 26, Wine, 620, -1.57f, 1.3f, .34f, 1); float gap = phase > 2 ? 120 : 136, off0 = Rand(0, gap); int rows = phase > 1 ? 2 : 1;
            for (int r = 0; r < rows; r++)
            {
                Sfx("whip", .5f, .6f); for (float X = arena.x + 40 + (off0 + r * gap / 2) % gap; X < Hi - 30; X += gap) { float y0 = room.CeilingAbove(X, GY - 60) + 14, T = (GY - 12 - y0) / 240; WarnFloor(X - 16, 32, T * speedMul, 20); g.Add(new Leaflet(g, X, y0, 240, T + .05f, frenzy)); } if (r < rows - 1) yield return .9f;
            }
            Pose(); tTilt = tShiver = tFlare = tRear = 0; if (phase > 1) { yield return .45f; Chain("whip"); yield break; } yield return .9f;
        }
        IEnumerator Scuttle() { FacePlayer(); Sfx("rustle"); for (float t = 0; t < 1 && DistX() > 240 && !hitWall; t += 1 / 60f) { vx = facing * (230 + phase * 30); if (Rnd() < .2f) Dirt(cx + Rand(-60, 60), 1, 100); yield return null; } vx = 0; if (DistX() < 400) Chain(Rnd() < .6f ? "snap" : "whip"); else yield return .2f; }

        void SetHead(float X, float Y) { var r = Rest(); x = Clamp(X - r.x * facing, arena.x + w / 2, Hi - w / 2) - w / 2; y = Y - r.y - h; }
        IEnumerator Swing()
        {   // a vine to the glass roof, over Bead like a pendulum, then down on them
            FacePlayer(); float hx0 = Head().x, ax = (cx + bead.cx) / 2 + facing * 30; if ((ax - hx0) * facing < 140) ax = hx0 + facing * 140; ax = Clamp(ax, arena.x + 420, Hi - 420); float ay = room.CeilingAbove(ax, GY - 100); tRear = tJaw = tCrouch = 1; Pose(new Vector3(-104, 2.94f, 0), new Vector3(-130, 2.6f, 10)); tele = .6f; Sfx("whip", 1.3f, .8f); anchor = new Vector3(ax, ay, 0); anchorK = 0; for (float t = 0; t < .6f; t += F) { float o = anchorK; anchorK = Min(1, t / .2f); if (anchorK >= 1 && o < 1) { Sfx("bonkWall"); Shake(4, .2f); fx.Dust(ax, ay + 6, 8, look.dust, 160, 1.57f); } yield return null; }
            Sfx("leap", 1.3f, .7f); Dirt(cx, 12); noPhysics = swinging = true; vx = vy = 0; tCrouch = -.3f; tDroop = .5f; tJaw = .3f; tRear = 0; float L = Max(120, GY - 112 - 188 - ay); var h0 = Head(); float s0 = Clamp((h0.x - ax) / L, -.58f, .58f), th0 = Mathf.Asin(s0), rx = ax + Sin(th0) * L, ry = ay + Cos(th0) * L;
            for (float t = 0; t < .32f; t += F) { float k = t / .32f, e = 1 - (1 - k) * (1 - k); SetHead(Lerp(h0.x, rx, e), Lerp(h0.y, ry, e)); yield return null; }
            float amp = th0; Sfx("comet", .7f, .7f); for (float t = 0; t < 1.05f; t += F) { float th = th0 + (-amp - th0) * (.5f - .5f * Cos(PI * t / 1.05f)); SetHead(ax + Sin(th) * L, ay + Cos(th) * L); if (Rnd() < .4f) Dirt2(); yield return null; }
            FacePlayer(); float tx = Clamp(bead.cx, arena.x + w / 2 + 10, Hi - w / 2 - 10); tJaw = 1; tRear = .6f; tele = .45f; Sfx("screech", 1, .8f); Warn(tx - w / 2 - 10, GY - 70, w + 20, 70, .75f); yield return .45f;
            anchor = null; tRear = 0; tCrouch = .4f; tDroop = .75f; Pose(new Vector3(-30, 2.8f, -20), new Vector3(-150, 2.8f, 20)); tFlare = .8f; Sfx("throw", 1, .6f); yield return GlideTo(tx - w / 2, GY - h, .3f, "in"); noPhysics = swinging = false; vy = 0; y = GY - h; Sfx("slam", 1.5f, .85f); Shake(12, .4f); g.cam.Kick(0, 7); g.HitStop(.05f); Zone(x - 10, GY - 70, w + 20, 70, .14f); Dirt(cx - 50, 14, 340); Dirt(cx + 50, 14, 340); Squash(1.22f, .78f);
            tDroop = tCrouch = tOpen = 1; tFlare = .5f; tJaw = .3f; Pose(new Vector3(60, 2.8f, 0), new Vector3(120, 2.8f, 0)); yield return 1.1f; Pose(); tFlare = 0; tDroop = tCrouch = tOpen = tJaw = 0; yield return .3f;
        }
        void Dirt2() => fx.Bits(cx + Rand(-40, 40), By - 20, 1, Palette.Css("#6b4a30"), 90, 1.57f, 1);
        IEnumerator Roots()
        {   // stamps its roots into the soil; thorns erupt in a racing line
            FacePlayer(); tCrouch = 1; tJaw = .6f; tRear = .6f; Pose(new Vector3(-78, 2.9f, -10), new Vector3(-106, 2.9f, 10)); tele = .45f; Sfx("rustle", 1.2f, .7f); yield return .45f; Shake(6, .3f); Sfx("slam", 1.2f); tRear = -.3f; tJaw = 1; Pose(new Vector3(62, 2.94f, 0), new Vector3(112, 2.94f, 0)); Squash(1.15f, .85f); Dirt(cx, 14); int dir = facing;
            for (int i = 0; i < 12; i++) { for (int s = 0; s < (phase > 2 ? 2 : 1); s++) { int d = s == 0 ? dir : -dir; float X = (s == 0 ? cx + dir * 100 : dir > 0 ? Hi - 50 : arena.x + 50) + d * i * 118; if (X < arena.x + 20 || X > Hi - 20 || s == 1 && (X - cx) * dir < 160) continue; Root(X, .55f, 100); } yield return .13f; }
            tJaw = .2f; tRear = 0; tOpen = 1; yield return .85f; Pose(); tOpen = tCrouch = tJaw = 0; yield return .2f;   // its roots are stuck down there: get in
        }

        // ================================================================= the puppet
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
        public override void Gone() { if (hang) Kit.Kill(hang.gameObject); foreach (var v in vines) { Kit.Kill(v.l.gameObject); Kit.Kill(v.bud.gameObject); } foreach (var s in spikes) Kit.Kill(s.pic.gameObject); vines.Clear(); spikes.Clear(); }
        static Vector3 R(float X, float Y) => new Vector3(-X / 32, -Y / 32, 0);
        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) { float u = 1 - t; return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }
        /// Where the gown is gathered, and the shoulders, along the spine (0 the root, 1 the head).
        const int Waist = 10, Chest = 16; static Vector2 Dir(float a) => new Vector2(-Cos(a * Mathf.Deg2Rad), -Sin(a * Mathf.Deg2Rad)); static float Ang(Vector2 d) => Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg;
        void Spine() { var hw = Head(); var to = new Vector2((hw.x - cx) * facing, hw.y - By); Spine(to, HeadAng(hw.y)); }
        void Spine(Vector2 h, float an)
        {   // hips back, chest forward, neck back, head high; when the head flies out the curve pays out like a whip
            float T = anim, sw = Sin(T * 1.3f) * 9, ca = Cos(an), sa = Sin(an), px = h.x - ca * 36, py = h.y - sa * 36, straight = Mathf.Clamp01(aimK + droop * .9f); Vector3 a = R(0, -lift - (rooted ? 14 : 24)), b = R(-76 + sw - rear * 22 + aimK * 18 - tilt * 14, -lift - 98 + crouch * 14), d = R(px, py); var c = Vector3.Lerp(R(84 - sw * .8f - rear * 50, -lift - 150 + crouch * 22), R(px - ca * 90 - 10 + sw, Min(-30, py - sa * 90 + 50)), straight); for (int i = 0; i < 25; i++) st[i] = Bez(a, b, c, d, i / 24f);
        }
        protected override IEnumerable<Box> Shape()
        {
            if (rig == null || dead || !head) yield break; if (mode == "dormant") { yield return new Box(cx - 34, By - 200, 68, 190); yield break; }
            foreach (var q in Skull()) yield return q; Spine(); for (int i = 1; i < 24; i += 2) { var p = st[i]; float r = i < 12 ? 21 : 13; yield return new Box(cx - p.x * 32 * facing - r, By - p.y * 32 - r, r * 2, r * 2); } if (!rooted) for (int i = 0; i < 3; i++) yield return new Box(cx - 16, By - lift + 4 + i * 20, 32, 20);
        }
        IEnumerable<Box> Skull() { var q = Head(); float an = HeadAng(q.y), ca = Cos(an) * facing, sa = Sin(an); for (int i = -2; i <= 2; i++) { float r = 20 - i * 3.5f; yield return new Box(q.x + ca * i * 17 - r, q.y + sa * i * 17 - r, r * 2, r * 2); } }
        /// The jaws bite and, once it walks, the root of it tramples. The stalk itself is only a stalk.
        protected override bool Solid => !stunned && open < .5f && mode == "fight"; public override IEnumerable<Box> HitBoxes()
        {
            if (Solid && !dead) { foreach (var q in Skull()) yield return new Box(q.x + 5, q.y + 5, q.w - 10, q.h - 10); if (!rooted) { yield return new Box(cx - 14, By - lift - 30, 28, 44); } } foreach (var z in hits) yield return z;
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
            if (rig == null || !head) return; if (mode == "dormant") rig.shut = true; bool flash = flashT > 0; float T = anim, L = lift / 32, bud = 1 - wake; var hw = Head(); var to = new Vector2((hw.x - cx) * facing, hw.y - By); float an = HeadAng(hw.y), k = drawn ? U.Damp(45, dt) : 1; bool first = !drawn; drawn = true; if (bud > 0) { float e = bud * bud * (3 - 2 * bud); to = Vector2.Lerp(to, new Vector2(4, -lift - 156), e); an = Mathf.Lerp(an, -1.42f, e); }
            float was = headS.x; headS = Vector2.Lerp(headS, to, k); angS = Mathf.Lerp(angS, an, k); sweep = Mathf.Lerp(sweep, Mathf.Clamp((headS.x - was) / Max(dt, .004f) / 900, -1, 1), U.Damp(10, dt));
            // a turn on the spot: the whole figure narrows and widens, and the gown flies out
            swirl = Mathf.MoveTowards(swirl, twirl ? 1 : 0, dt * 5); if (twirl) spinA += dt * 15; else if (Abs(Sin(spinA * .5f)) > .02f) { float was2 = Mathf.Floor(spinA / TAU); spinA += dt * 12; if (Mathf.Floor(spinA / TAU) > was2) spinA = 0; } float tw = Cos(spinA); if (Abs(tw) < .24f) tw = tw < 0 ? -.24f : .24f; rig.root.localScale = new Vector3(tw, 1, 1);
            // the spine
            Spine(headS, angS); if (bud > 0) for (int i = 0; i < 25; i++) st[i] = Vector3.Lerp(st[i], new Vector3(Sin(i * .26f) * .16f, (lift + 14) / 32 + i / 24f * 4.0f, 0), bud);
            // the head, hinge and jaws
            float shake = shiver * Sin(T * 50) * .05f; var rot = Quaternion.Euler(0, 0, (angS + Sin(T * 1.1f) * .04f) * Mathf.Rad2Deg); head.localRotation = rot; head.localPosition = R(headS.x, headS.y) + new Vector3(shake, 0, 0) - rot * Mid; float hinge = GY - 26 - (By + headS.y - Sin(angS) * 36), dip = Mathf.Asin(Mathf.Clamp(hinge / 96, 0, 1)) * Mathf.Rad2Deg - angS * Mathf.Rad2Deg, lo = Mathf.Clamp(jaw * 30, 0, Max(0, dip)); low.localRotation = Quaternion.Euler(0, 0, lo); up.localRotation = Quaternion.Euler(0, 0, -jaw * 27 - (jaw * 30 - lo) * .6f + Sin(T * 2) * 1.2f);
            foreach (var n in new[] { "ruff", "gullet", "jawU", "jawL", "crack" }) P[n].localPosition = Vector3.zero; P["eyeglow"].localPosition = P["eye1"].localPosition = new Vector3(-.64f, .5f); P["throat"].localPosition = new Vector3(-1.1f, 0); P["tongue"].localPosition = new Vector3(-.45f, -.12f); for (int i = 0; i < plumes.Count; i++) { plumes[i].localPosition = new Vector3(.06f - i * .12f, .5f + i * .08f); plumes[i].localRotation = Quaternion.Euler(0, 0, -34 + i * 27 + Sin(T * 1.7f - i * .6f) * 4 - sweep * 22 + flare * 9 - droop * 24 + shiver * Sin(T * 44 + i * 2) * 3); plumes[i].localScale = Vector3.one * (1 - i * .12f) * (1 - bud); }
            float glow = Mathf.Clamp01(jaw * 1.1f); S["throat"].color = S["throat"].color.A(glow); S["gullet"].enabled = jaw > .06f; P["gullet"].localScale = new Vector3(.95f, Mathf.Clamp(jaw * 1.02f, .1f, 1), 1); float tg = Max(lure, open * .8f); S["tongue"].enabled = tg > .08f && jaw > .1f; P["tongue"].localScale = new Vector3(.35f + tg * .4f, .45f + tg * .22f, 1); P["tongue"].localRotation = Quaternion.Euler(0, 0, -jaw * 24 + open * 12 + Sin(T * 3) * 4);
            S["eyeglow"].color = Color.white.A(mode == "dormant" || rig.shut ? 0 : tele > 0 || frenzy ? .8f : .3f); S["crack"].enabled = phase > 1; if (!frenzy) S["eye1"].sprite = Art.Get(tele > 0 ? "boss/petalmaw.hot1" : "boss/petalmaw.eye1");
            // the gown: a shut bud while it sleeps, it peels open petal by petal, hangs, sways, and stands out as it turns
            var wa = st[Waist]; float lean = Vector2.SignedAngle(Vector2.up, st[Waist + 1] - st[Waist - 1]); P["waist"].localPosition = wa; P["waist"].localRotation = Quaternion.Euler(0, 0, lean); P["waist"].localScale = Vector3.one * .9f; float wide = 21 + flare * 34 + swirl * 46 + rear * 5 + jaw * 3 - aimK * 6 + (swinging ? -10 : 0) + (rooted ? 0 : 5), floorY = (GY - By) / 32 + wa.y;
            foreach (var p in petals)
            {
                float w0 = Mathf.Clamp01(wake * 1.7f - (1 - Abs(p.r)) * .7f), o = w0 * w0 * (3 - 2 * w0), side = p.r < 0 ? -1 : 1, hangs = p.r * wide * (p.back ? 1.12f : 1) + Max(0, p.r) * 20 + sweep * 26 + lean * .18f + Sin(T * 1.5f + p.r * 3) * 2.4f + shiver * Sin(T * 44 + p.r * 9) * 3 + (stunned || mode == "dying" ? p.r * 14 : 0), shut = side * (180 - Abs(p.r) * 11);
                float a = -90 + Mathf.Lerp(shut, hangs, o), s = (p.back ? 1f : .92f) * Mathf.Lerp(1.02f, 1, o) * (1 - Mathf.Clamp01(L / 2) * .16f) * (1 + flare * .06f + Max(0, p.r) * .2f * o - Max(0, -p.r) * .06f * o); float dn = -Sin(a * Mathf.Deg2Rad) * 3.3f * s; if (dn > floorY - .05f && Cos(a * Mathf.Deg2Rad) != 0) { float lim = Mathf.Asin(Mathf.Clamp((floorY - .05f) / (3.3f * s), 0, 1)) * Mathf.Rad2Deg; if (floorY < 2.2f) a = Cos(a * Mathf.Deg2Rad) >= 0 ? -lim : -180 + lim; else s *= Max(.6f, (floorY - .05f) / dn); }
                p.t.localPosition = wa + new Vector3(p.r * .16f, -.05f); p.t.localRotation = Quaternion.Euler(0, 0, a); p.t.localScale = new Vector3(s, (p.r < 0 ? -1 : 1) * s * (1 - swirl * .12f) * (Abs(p.r) < .1f ? .92f : 1), 1); p.sr.sortingOrder = p.order + (o < .55f ? 200 : 0);
            }
            // arms: a shoulder on the spine, two canes, a leaf
            foreach (var m in arms)
            {
                var v = Gesture(m.side); if (stunned || mode == "dying") v = m.side > 0 ? new Vector3(62, 2.6f, 20) : new Vector3(120, 2.5f, -10); if (first) m.v = v; float r = U.Damp(aimK > .5f ? 26 : 12, dt); m.v = new Vector3(Mathf.Lerp(m.v.x, v.x, r), Mathf.Lerp(m.v.y, v.y, r), Mathf.Lerp(m.v.z, v.z, r)); var sh = (Vector2)st[Chest] + new Vector2(m.side * -.06f, 0); const float A = 1.44f, B = 1.5f; float ang = m.v.x - lean * .4f, d = Clamp(m.v.y, .4f, A + B - .02f); var w = sh + Dir(ang) * d; float fl = -(By - GY) / 32 + .25f; if (w.y < fl) { w.y = fl; ang = Ang(w - sh); d = Clamp((w - sh).magnitude, .4f, A + B - .02f); }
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
                v.l.enabled = v.bud.enabled = true; float yC = GY - v.y, len; Vector3 e, e0; if (v.state == 0) { float q0 = Mathf.Clamp01(v.t / v.tele * 2.4f), top = (v.high ? v.y + 26 : 58) * q0; for (int i = 0; i < 26; i++) { float t = i / 25f; pts[i] = U.W(v.x + v.dir * (16 - 26 * Sin(t * 2.6f) * t + Sin(t * 3 + T * 11) * 5 * t), GY + 4 - top * t); } len = top / 32; e = pts[25]; e0 = e - new Vector3(v.dir * .6f, .2f, 0); }
                else { for (int i = 0; i < 26; i++) { float t = i / 25f, D = v.len * t, rise = v.high ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(D / 110)) : Mathf.Clamp01(D / 30); pts[i] = U.W(v.x + v.dir * D, Lerp(GY + 4, yC, rise) - Sin(D * .045f - T * 22) * 6 * t); } len = v.len / 32; e = pts[25]; e0 = pts[23]; }
                v.l.SetPositions(pts); v.l.textureScale = new Vector2(Max(.2f, len / 3.85f), 1); var dd = e - e0; v.bud.transform.position = e; v.bud.transform.localScale = new Vector3(.82f, .82f * (1 + Sin(T * 30) * .06f), 1); v.bud.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg);
            }
            foreach (var s in spikes) { s.pic.enabled = s.up || s.t > s.tele * .4f; s.pic.transform.localScale = new Vector3(.62f, s.up ? s.h / 32 / 3.5f : .09f + Sin(T * 50) * .02f, 1); }
        }
    }
}
