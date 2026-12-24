using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Hungry Bloom: a velvet flytrap that outgrew its dome. Rooted, it is all reach: a lunging head on a whip of a stalk,
    /// vines that sweep low and high, an inhale. Hurt it enough and it tears itself out of the soil to hunt on its roots.
    [BossId("petalmaw")]
    public class Petalmaw : Boss
    {
        class Vine { public float x, y, h, max, tele, t, len; public int dir, state; public bool high, dead; public LineRenderer l; public SpriteRenderer bud; } readonly List<Vine> vines = new List<Vine>();
        class Spike { public float x, t, tele, H, h; public bool up, dead; public SpriteRenderer pic; } readonly List<Spike> spikes = new List<Spike>();
        // the pose eases toward these targets
        float jaw, rear, crouch, tilt, shiver, wake, flare, open, droop = .85f, tJaw, tRear, tCrouch, tTilt, tShiver, tWake, tFlare, tOpen, tDroop = .85f, lure, tLure, lift; bool rooted = true, frenzy, swinging;
        Vector2? aim; float aimK, aimTo, aimRate = 30, aimAng, pull; int pullDir = 1; float pullSpeed; Vector3? anchor; float anchorK;

        public Petalmaw(Game g, Marker m) : base(g, m, new BossCfg { id = "petalmaw", music = "boss", w = 150, h = 250, stagger = 40, staggerWindow = 2.4f, staggerTime = 1.4f, glints = 160, introTime = 2.6f, warn = new Color(.93f, .98f, .67f) }) { if (dead) return; trigger = new Box(cx - 420, arena.y, 840, arena.h); Build(); }

        // ================================================================= body
        float GY => groundY; float By => y + h; float Hi => arena.x + arena.w; float LegLift => rooted ? 0 : 64 - crouch * 22; float F => speedMul / 60;
        /// The head at rest, from the foot of the stalk; +x is the way it faces.
        Vector2 Rest() => new Vector2(36 + Sin(anim * 1.3f) * 8 - rear * 52 - tilt * 14 + droop * 74, Min(-lift - 198 - Sin(anim * 1.9f) * 5 - rear * 24 + crouch * 26 + droop * 150, -58));
        Vector2 Head() { var r = Rest(); var p = new Vector2(cx + r.x * facing, By + r.y); return aim != null && aimK > 0 ? Vector2.Lerp(p, aim.Value, aimK) : p; }
        /// Nose down is positive. It never digs its chin through the floor.
        float HeadAng(float hy) { float a = -.12f - rear * .4f - tilt * .45f + droop * .4f + crouch * .12f; if (aimK > 0) a += (aimAng - a) * aimK; return Min(a, Mathf.Asin(Mathf.Clamp((GY - 24 - hy) / 92, -.1f, 1))); }
        float Front(float W, float off = 30) => facing > 0 ? cx + off : cx - off - W;
        void StrikeAt(float X, float Y, float rate = 34) { var q = Head(); aim = new Vector2(X, Y); aimRate = rate; aimTo = 1; aimAng = Clamp(Atan2(Y - q.y, (X - q.x) * facing), -.9f, 1.25f); }
        void Retract(float rate = 9) { aimTo = 0; aimRate = rate; }
        void Dirt(float X, int n, float sp = 260) { fx.Bits(X, GY - 4, n * 3 / 2 + 1, Palette.Css("#7d5636"), sp * 1.4f, -1.57f, 2, .34f); fx.Dust(X, GY, n / 4, look.dust, sp * .6f, -1.57f, 2.6f, .7f); }
        Color Wine => Palette.Css(frenzy ? "#e0405a" : "#b02a50"); static readonly Color Bile = Palette.Css("#eef58c");
        public override IEnumerable<Box> HurtBoxes() { var q = Head(); yield return new Box(q.x + facing * 22 - 64, q.y - 52, 128, 104); yield return new Box(cx - 26, By - lift - 150, 52, 140); if (!rooted) yield return new Box(cx - 50, By - lift - 40, 100, 64); }
        public override IEnumerable<Box> HitBoxes() { var q = Head(); if (!stunned && open < .5f && mode == "fight") yield return new Box(q.x + facing * 24 - 46, q.y - 36, 92, 72); if (!rooted && !stunned) yield return new Box(cx - 42, By - lift - 34, 84, 52); foreach (var z in hits) yield return z; }

        protected override void Idle(float dt) { tWake = 0; tDroop = .85f; }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; if (At(.3f)) { tDroop = 0; Sfx("rustle", 1.4f, .7f); } if (At(.7f)) { tWake = 1; Sfx("grow", 1.3f, .8f); var q = Head(); fx.Bits(q.x, q.y, 20, Wine, 420); fx.Fluff(q.x, q.y, 8, Palette.Bone, 300); }
            if (At(1)) { Sfx("screech", 1.2f, .7f); Shake(10, 1); g.cam.Punch(1); tRear = tJaw = tFlare = tLure = 1; var q = Head(); fx.Ring(q.x, q.y, 40, 380, .8f, Bile); } if (t > 1 && t < 1.9f && Rnd() < .5f) { var q = Head(); fx.Spark(q.x + facing * 50, q.y, 2, Bile, 340, facing > 0 ? 0 : PI, 1.4f); } if (At(2.1f)) tRear = tJaw = tFlare = tLure = 0;
        }
        protected override void OnInterrupt()
        {
            pull = 0; anchor = null; Retract(10); swinging = noStagger = false; tRear = tJaw = tCrouch = tTilt = tShiver = tFlare = tOpen = tLure = 0; if (mode == "fight") tDroop = 0; foreach (var v in vines) if (v.state == 0) v.dead = true; foreach (var s in spikes) if (!s.up) s.dead = true;
        }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? Uproot() : Shred()); Chain(n == 2 ? "swing" : "devour"); }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); var q = Head(); fx.Bits(q.x, q.y, 22, Wine, 380); tDroop = tCrouch = 1; tJaw = .45f; tOpen = 1; yield return .3f; Dirt(Head().x, 8, 180); Sfx("land"); yield return cfg.staggerTime; stunned = false; tDroop = tJaw = tCrouch = tOpen = 0; yield return .3f;
        }
        IEnumerator Uproot()
        {
            noStagger = true; tRear = tJaw = tShiver = tFlare = 1; tDroop = 0; tele = 1.2f; Sfx("bossRoar", 1.4f); Shake(8, 1.2f); g.cam.Punch(1); for (int i = 0; i < 12; i++) { Dirt(cx + Rand(-100, 100), 4); if (i % 3 == 0) { Sfx("rockBreak", .6f, .8f); Squash(1.08f, .93f); } yield return .1f; }
            rooted = false; Sfx("slam", 1.4f, .8f); Sfx("explode"); Shake(12, .5f); g.SlowMo(.3f, .35f); Dirt(cx, 34, 420); Dirt(cx - 60, 12, 360); Dirt(cx + 60, 12, 360); fx.Ring(cx, GY - 20, 30, 300, .6f, Bile); Squash(.8f, 1.25f); tRear = tJaw = tShiver = tFlare = 0; yield return .7f; noStagger = false;
        }
        IEnumerator Shred()
        {
            if (rooted) yield return Uproot(); noStagger = true; tRear = tJaw = tFlare = tShiver = 1; tele = 1; Sfx("bossRoar", 1.5f, .85f); Shake(9, 1); yield return .5f; frenzy = true; Tear(); var q = Head(); g.SlowMo(.3f, .45f); g.cam.Punch(1); Sfx("slash", 1.4f, .8f); Sfx("phase", 1.2f); fx.Bits(q.x, q.y, 50, Wine, 620, -1.57f, TAU, .4f, 1.3f); fx.Fluff(q.x, q.y, 16, Palette.Bone, 420); fx.Ring(q.x, q.y, 30, 320, .7f, Palette.Candle); yield return .6f; tRear = tJaw = tFlare = tShiver = 0; noStagger = false; yield return .2f;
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
            FacePlayer(); tRear = 1; tJaw = .9f; tCrouch = .3f; float T = (n > 0 ? .42f : .58f); tele = T; Sfx(n > 0 ? "rustle" : "screech", 1, .8f); var q = Head(); var at = SnapAt(); var line = WarnLine(q.x, q.y, at.x, at.y, 40, T + .03f); var box = Warn(at.x - 58, at.y - 48, 116, 94, T + .03f);
            for (float t = 0; t < T; t += F) { if (t < T - .2f) at = SnapAt(); line.a = Head(); line.b = at; box.box = new Box(at.x - 58, at.y - 48, 116, 94); yield return null; }
            tRear = tCrouch = 0; tJaw = 1; StrikeAt(at.x - facing * 24, at.y, 36); Sfx("thrust", 1.2f, .8f); yield return .1f; tJaw = 0; jaw *= .3f; Sfx("slam"); Shake(6, .2f); g.cam.Kick(facing * 4, 2); Zone(at.x - 58, at.y - 48, 116, 94, .12f); fx.Spark(at.x + facing * 30, at.y, 8, Palette.Bone, 420); if (at.y > GY - 80) Dirt(at.x, 10);
            if (n < (phase > 2 ? 2 : phase > 1 ? 1 : 0) && Rnd() < .8f) { yield return .14f; Retract(12); yield return Snap(n + 1); yield break; }
            tOpen = 1; tJaw = .2f; yield return .95f - phase * .08f; tOpen = tJaw = 0; Retract(8); yield return .35f;   // jaws stuck in the soil: hit the head
        }
        IEnumerator Whips()
        {   // vines lash out of the soil: low (jump it) then high (stay down), or the other way round
            bool first = Rnd() < .5f; var steps = new List<(bool, float)> { (first, .62f), (!first, .46f) }; if (phase > 1) steps.Add((Rnd() < .6f ? first : !first, .9f));
            for (int i = 0; i < steps.Count; i++)
            {
                var (high, T) = steps[i]; FacePlayer(); tCrouch = high ? 0 : .9f; tRear = high ? .9f : .2f; tShiver = 1; tele = T; Sfx("rustle"); Whip(facing, 660, high, T); if (i == 2 && phase > 2) Whip(-facing, 528, high, T); yield return T; tShiver = tCrouch = 0; tRear = -.35f; tJaw = .7f; yield return .24f;
            }
            tJaw = tRear = 0; tOpen = .4f; yield return .85f; tOpen = 0;
        }
        IEnumerator Mortar()
        {   // pods stick in the soil as thorn bushes: pogo off them to reach the head
            FacePlayer(); tRear = 1; tJaw = .3f; tTilt = .6f; tele = .55f; Sfx("charge"); int n = 2 + phase; float sp = Rand(135, 165); var xs = new List<float>(); for (int i = 0; i < n; i++) { float X = Clamp(bead.cx + (i - (n - 1) / 2f) * sp + Rand(-12, 12), arena.x + 50, Hi - 50); if (Abs(X - cx) > 100) xs.Add(X); }
            const float G = 1200, T = .9f; foreach (var X in xs) WarnFloor(X - 27, 54, .55f + T * speedMul, 34); yield return .55f; tRear = -.3f; tJaw = 1; tTilt = 0; Sfx("spit", 1.3f, .8f); bool hatch = phase > 2;
            foreach (var X in xs)
            {
                var q = Head(); float sx = q.x + facing * 40; var v = ArcVel(sx, q.y, X, GY - 14, T, G); g.Add(new Pod(this, sx, q.y, v, G, hatch)); fx.Spark(sx, q.y, 5, Bile, 320, Atan2(v.y, v.x), 1); jaw = .7f; Squash(1.05f, .95f); yield return .06f;
            }
            yield return .4f; tJaw = tRear = 0; yield return .55f;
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
            pull = 0; tShiver = tFlare = tRear = tTilt = tLure = 0; tJaw = 1; float near = facing > 0 ? x0 + reach * .3f : x0 + reach * .7f; StrikeAt(near, GY - 62, 34); yield return .12f; tJaw = 0; jaw *= .3f; Sfx("slam", 1.4f, .8f); Shake(11, .35f); g.HitStop(.05f); g.cam.Kick(facing * 6, 4); Zone(x0, GY - hh, reach, hh, .14f); Dirt(x0 + reach / 2, 18, 300); fx.Ring(x0 + reach / 2, GY - 50, 20, 170, .35f, Bile); for (float t = 0; t < .12f; t += F) { aim = new Vector2(near + facing * reach * .36f * t / .12f, GY - 60); yield return null; }
        }
        IEnumerator Lure()
        {   // blooms wide, tongue out, then breathes in: walk away, or slip behind it
            FacePlayer(); tFlare = tJaw = tLure = 1; tRear = .5f; tTilt = .4f; tele = .8f; Sfx("charge", 1, .7f); yield return Inhale(phase > 1 ? 1.6f : 1.3f, 250, 150, 150); if (phase > 1 && DistX() < 330) { yield return .25f; Retract(12); Chain("snap"); yield break; } tOpen = 1; tJaw = .2f; yield return 1f; tOpen = tJaw = 0; Retract(8); yield return .35f;
        }
        IEnumerator Devour()
        {   // a long breath while roots burst under you, then a gorged collapse: the big opening
            FacePlayer(); tCrouch = tFlare = tJaw = tLure = 1; tRear = .5f; tTilt = .4f; tele = 1; Sfx("bossRoar", 1.3f); Shake(6, 1); yield return Inhale(3, 270, 160, 175); tOpen = tDroop = tCrouch = 1; tJaw = .3f; Retract(4); yield return 1.8f; tOpen = tDroop = tCrouch = tJaw = 0; Retract(6); yield return .4f;
        }
        /// A petal that falls straight; only the drawing flutters.
        class Leaflet : Shot { readonly float ph = Rand(0, TAU); public Leaflet(Game g, float x, float y, float v, float life, bool hot) : base(g, x, y, 0, v, new Opt { art = hot ? "boss/petalmaw.rag" : "boss/petalmaw.petal", r = 11, life = life, ignoreWalls = true }) { } public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount == 0) return; var t = tr.GetChild(0); t.localRotation = Quaternion.Euler(0, 0, -90 + Sin(age * 5 + ph) * 38); t.localPosition = new Vector3(Sin(age * 5 + ph) * .12f, .45f, 0); t.localScale = new Vector3(1.7f, 1.7f * (.75f + .25f * Cos(age * 7 + ph)), 1); } }
        IEnumerator Rain()
        {   // it shakes its mane and crimson petals fall in marked columns
            tTilt = tShiver = tFlare = 1; tRear = .5f; tele = .6f; Sfx("rustle", 1.4f); yield return .6f; Sfx("burst"); tRear = -.2f; var q = Head(); fx.Bits(q.x, q.y - 30, 26, Wine, 620, -1.57f, 1.3f, .34f, 1); float gap = phase > 2 ? 120 : 136, off0 = Rand(0, gap); int rows = phase > 1 ? 2 : 1;
            for (int r = 0; r < rows; r++)
            {
                Sfx("whip", .5f, .6f); for (float X = arena.x + 40 + (off0 + r * gap / 2) % gap; X < Hi - 30; X += gap) { float y0 = room.CeilingAbove(X, GY - 60) + 14, T = (GY - 12 - y0) / 240; WarnFloor(X - 16, 32, T * speedMul, 20); g.Add(new Leaflet(g, X, y0, 240, T + .05f, frenzy)); } if (r < rows - 1) yield return .9f;
            }
            tTilt = tShiver = tFlare = tRear = 0; if (phase > 1) { yield return .45f; Chain("whip"); yield break; } yield return .9f;
        }
        IEnumerator Scuttle() { FacePlayer(); Sfx("rustle"); for (float t = 0; t < 1 && DistX() > 240 && !hitWall; t += 1 / 60f) { vx = facing * (230 + phase * 30); if (Rnd() < .2f) Dirt(cx + Rand(-60, 60), 1, 100); yield return null; } vx = 0; if (DistX() < 400) Chain(Rnd() < .6f ? "snap" : "whip"); else yield return .2f; }

        void SetHead(float X, float Y) { var r = Rest(); x = Clamp(X - r.x * facing, arena.x + w / 2, Hi - w / 2) - w / 2; y = Y - r.y - h; }
        IEnumerator Swing()
        {   // a vine to the glass roof, over Bead like a pendulum, then down on them
            FacePlayer(); float hx0 = Head().x, ax = (cx + bead.cx) / 2 + facing * 30; if ((ax - hx0) * facing < 140) ax = hx0 + facing * 140; ax = Clamp(ax, arena.x + 420, Hi - 420); float ay = room.CeilingAbove(ax, GY - 100); tRear = tJaw = tCrouch = 1; tele = .6f; Sfx("whip", 1.3f, .8f); anchor = new Vector3(ax, ay, 0); anchorK = 0; for (float t = 0; t < .6f; t += F) { float o = anchorK; anchorK = Min(1, t / .2f); if (anchorK >= 1 && o < 1) { Sfx("bonkWall"); Shake(4, .2f); fx.Dust(ax, ay + 6, 8, look.dust, 160, 1.57f); } yield return null; }
            Sfx("leap", 1.3f, .7f); Dirt(cx, 12); noPhysics = swinging = true; vx = vy = 0; tCrouch = -.3f; tDroop = .5f; tJaw = .3f; tRear = 0; float L = Max(120, GY - 112 - 188 - ay); var h0 = Head(); float s0 = Clamp((h0.x - ax) / L, -.58f, .58f), th0 = Mathf.Asin(s0), rx = ax + Sin(th0) * L, ry = ay + Cos(th0) * L;
            for (float t = 0; t < .32f; t += F) { float k = t / .32f, e = 1 - (1 - k) * (1 - k); SetHead(Lerp(h0.x, rx, e), Lerp(h0.y, ry, e)); yield return null; }
            float amp = th0; Sfx("comet", .7f, .7f); for (float t = 0; t < 1.05f; t += F) { float th = th0 + (-amp - th0) * (.5f - .5f * Cos(PI * t / 1.05f)); SetHead(ax + Sin(th) * L, ay + Cos(th) * L); if (Rnd() < .4f) Dirt2(); yield return null; }
            FacePlayer(); float tx = Clamp(bead.cx, arena.x + w / 2 + 10, Hi - w / 2 - 10); tJaw = 1; tRear = .6f; tele = .45f; Sfx("screech", 1, .8f); Warn(tx - w / 2 - 10, GY - 70, w + 20, 70, .75f); yield return .45f;
            anchor = null; tRear = 0; tCrouch = .4f; tDroop = .75f; Sfx("throw", 1, .6f); yield return GlideTo(tx - w / 2, GY - h, .3f, "in"); noPhysics = swinging = false; vy = 0; y = GY - h; Sfx("slam", 1.5f, .85f); Shake(12, .4f); g.cam.Kick(0, 7); g.HitStop(.05f); Zone(x - 10, GY - 70, w + 20, 70, .14f); Dirt(cx - 50, 14, 340); Dirt(cx + 50, 14, 340); Squash(1.22f, .78f);
            tDroop = tCrouch = tOpen = 1; tJaw = .3f; yield return 1.1f; tDroop = tCrouch = tOpen = tJaw = 0; yield return .3f;
        }
        void Dirt2() => fx.Bits(cx + Rand(-40, 40), By - 20, 1, Palette.Css("#6b4a30"), 90, 1.57f, 1);
        IEnumerator Roots()
        {   // stamps its roots into the soil; thorns erupt in a racing line
            FacePlayer(); tCrouch = 1; tJaw = .6f; tRear = .6f; tele = .45f; Sfx("rustle", 1.2f, .7f); yield return .45f; Shake(6, .3f); Sfx("slam", 1.2f); tRear = -.3f; tJaw = 1; Squash(1.15f, .85f); Dirt(cx, 14); int dir = facing;
            for (int i = 0; i < 12; i++) { for (int s = 0; s < (phase > 2 ? 2 : 1); s++) { int d = s == 0 ? dir : -dir; float X = (s == 0 ? cx + dir * 100 : dir > 0 ? Hi - 50 : arena.x + 50) + d * i * 118; if (X < arena.x + 20 || X > Hi - 20 || s == 1 && (X - cx) * dir < 160) continue; Root(X, .55f, 100); } yield return .13f; }
            tJaw = .2f; tRear = 0; tOpen = 1; yield return .85f; tOpen = tCrouch = tJaw = 0; yield return .2f;   // its roots are stuck down there: get in
        }

        // ================================================================= the puppet
        const float HY = 6.2f; static readonly Vector3 Hinge = new Vector3(0, HY, 0), Mid = new Vector3(-1.06f, HY, 0); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        class Petal { public Transform t; public SpriteRenderer sr; public float r; public bool back; public int order; } readonly List<Petal> petals = new List<Petal>(); Transform head, up, low, shed; readonly Dictionary<string, Transform> P = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> S = new Dictionary<string, SpriteRenderer>();
        LineRenderer stalk, hang; readonly LineRenderer[] legs = new LineRenderer[6]; readonly SpriteRenderer[] claws = new SpriteRenderer[6], barbs = new SpriteRenderer[7]; readonly Vector3[] st = new Vector3[25], pts = new Vector3[26], lg = new Vector3[9]; Vector2 headS; float angS, sweep, legT; bool drawn;
        static Material Mat(string n, bool flash = false) { string k = n + flash; if (mats.TryGetValue(k, out var m) && m && m.mainTexture) return m; var t = Art.Tex("boss/petalmaw." + n); t.wrapModeU = TextureWrapMode.Repeat; return mats[k] = new Material(flash ? Art.Flash : Art.Lit) { mainTexture = t }; }
        /// One flash material per picture: a single shared one draws every part with the first part's picture.
        static Material FlashOf(SpriteRenderer r) { var t = r.sprite.texture; string k = "flash " + t.name; if (mats.TryGetValue(k, out var m) && m && m.mainTexture) return m; return mats[k] = new Material(Art.Flash) { mainTexture = t }; }
        /// A cord whose drawing repeats every so often along its length.
        LineRenderer Line(string n, float width, int order, Transform parent) { var l = Art.Thread(parent, 1, order); l.sharedMaterial = Mat(n); l.textureMode = LineTextureMode.Stretch; l.widthMultiplier = width; l.numCapVertices = 0; return l; }
        void Build()
        {
            foreach (Transform t in rig.root) { var sr = t.GetComponent<SpriteRenderer>(); sr.sortingOrder *= 4; string n = t.name.Substring(t.name.LastIndexOf('.') + 1); if (t.name.EndsWith(".glow")) n = t.name.EndsWith("eyes.glow") ? "eyeglow" : "throat"; if (n is "petal" or "back") petals.Add(new Petal { t = t, sr = sr, back = n == "back", order = sr.sortingOrder }); else { P[n] = t; S[n] = sr; } }
            for (int i = 0; i < petals.Count; i++) petals[i].r = i < 9 ? -124 + i * 31 : -108.5f + (i - 9) * 31;
            head = Kit.Node("head", rig.root); up = Kit.Node("up", head); low = Kit.Node("low", head); foreach (var p in petals) p.t.SetParent(head, false); foreach (var n in new[] { "ruff", "gullet", "throat" }) P[n].SetParent(head, false); foreach (var n in new[] { "jawU", "teethU", "mask", "crack", "eyeglow", "eye1", "eye2" }) P[n].SetParent(up, false); foreach (var n in new[] { "jawL", "teethL", "tongue" }) P[n].SetParent(low, false);
            stalk = Line("stalk", 1.62f, 10, rig.root); stalk.positionCount = 25; stalk.widthCurve = new AnimationCurve(new Keyframe(0, 1.12f), new Keyframe(1, .72f)); stalk.textureScale = new Vector2(2.2f, 1); hang = Line("vine", 1.3f, Art.Actor, g.actors); hang.positionCount = 14; hang.enabled = false; for (int i = 0; i < 7; i++) barbs[i] = Art.Put(rig.root, "boss/petalmaw.barb", 9, default, .72f);
            for (int i = 0; i < 6; i++) { bool far = i % 2 == 1; legs[i] = Line("root", .72f, far ? -4 : 9, rig.root); legs[i].positionCount = 9; legs[i].widthCurve = new AnimationCurve(new Keyframe(0, 1.25f), new Keyframe(1, .55f)); legs[i].textureScale = new Vector2(1.6f, 1); legs[i].startColor = legs[i].endColor = far ? new Color(.6f, .55f, .62f) : Color.white; claws[i] = Art.Put(rig.root, "boss/petalmaw.claw", far ? -3 : 10, default, .85f); claws[i].flipX = i > 2; }
        }
        void Tear() { for (int i = 0; i < petals.Count; i++) { var p = petals[i]; if (!p.back && i % 2 == 0) { fx.Scrap(p.sr, 1); p.sr.sprite = null; } else if (i % 3 != 1) p.sr.sprite = Art.Get(p.back ? "boss/petalmaw.ragback" : "boss/petalmaw.rag"); } petals.RemoveAll(p => !p.sr.sprite); S["eye1"].sprite = Art.Get("boss/petalmaw.hot1"); S["eye2"].sprite = Art.Get("boss/petalmaw.hot2"); S["throat"].color = Palette.Css("#ff9a4a"); }
        void Shed() { var p = petals[Random.Range(0, petals.Count)]; fx.Scrap(p.sr, Rand(-1, 1)); p.sr.sprite = null; petals.Remove(p); }
        public override void Gone() { if (hang) Kit.Kill(hang.gameObject); foreach (var v in vines) { Kit.Kill(v.l.gameObject); Kit.Kill(v.bud.gameObject); } foreach (var s in spikes) Kit.Kill(s.pic.gameObject); vines.Clear(); spikes.Clear(); }
        static Vector3 R(float X, float Y) => new Vector3(-X / 32, -Y / 32, 0);
        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) { float u = 1 - t; return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }
        protected override void Draw(float dt)
        {
            if (rig == null || !head) return; if (mode == "dormant") rig.shut = true; bool flash = flashT > 0; float T = anim, L = lift / 32; var hw = Head(); var to = new Vector2((hw.x - cx) * facing, hw.y - By); float an = HeadAng(hw.y), k = drawn ? U.Damp(45, dt) : 1; drawn = true; float was = headS.x; headS = Vector2.Lerp(headS, to, k); angS = Mathf.Lerp(angS, an, k); sweep = Mathf.Lerp(sweep, Mathf.Clamp((headS.x - was) / Max(dt, .004f) / 900, -1, 1), U.Damp(10, dt));
            // the head, hinge and jaws
            float shake = shiver * Sin(T * 50) * .05f; var rot = Quaternion.Euler(0, 0, (angS + Sin(T * 1.1f) * .04f) * Mathf.Rad2Deg); head.localRotation = rot; head.localPosition = R(headS.x, headS.y) + new Vector3(shake, 0, 0) - rot * Mid; void Turn(Transform n, float deg) { var q = Quaternion.Euler(0, 0, deg); n.localRotation = q; n.localPosition = Hinge - q * Hinge; } float hinge = GY - 34 - (By + headS.y - Sin(angS) * 34), dip = Mathf.Asin(Mathf.Clamp(hinge / 124, 0, 1)) * Mathf.Rad2Deg - angS * Mathf.Rad2Deg, lo = Mathf.Clamp(jaw * 33, 0, Max(0, dip)); Turn(low, lo); Turn(up, -jaw * 31 - (jaw * 33 - lo) * .6f + Sin(T * 2) * 1.2f);
            float glow = Mathf.Clamp01(jaw * 1.1f); S["throat"].color = S["throat"].color.A(glow); S["gullet"].enabled = jaw > .06f; P["gullet"].localScale = new Vector3(.84f, .84f * Mathf.Clamp(jaw * 1.15f, .3f, 1), 1); float tg = Max(lure, open * .8f); S["tongue"].enabled = tg > .08f && jaw > .1f; P["tongue"].localScale = new Vector3(.45f + tg * .6f, .6f + tg * .35f, 1); P["tongue"].localRotation *= Quaternion.Euler(0, 0, -jaw * 28 + open * 12);
            S["eyeglow"].color = Color.white.A(mode == "dormant" || rig.shut ? 0 : tele > 0 || frenzy ? .95f : .45f); S["crack"].enabled = phase > 1; if (!frenzy) { S["eye1"].sprite = Art.Get(tele > 0 ? "boss/petalmaw.hot1" : "boss/petalmaw.eye1"); S["eye2"].sprite = Art.Get(tele > 0 ? "boss/petalmaw.hot2" : "boss/petalmaw.eye2"); }
            // the mane: shut over the face like a bud while it sleeps, opening petal by petal
            float hz = head.localRotation.eulerAngles.z, gap = Max(.25f, (GY - By) / 32 + (head.localPosition + head.localRotation * Hinge).y + .1f); for (int i = 0; i < petals.Count; i++)
            {
                var p = petals[i]; float w0 = Mathf.Clamp01(wake * 1.6f - Abs(p.r) / 124 * .6f), o = w0 * w0 * (3 - 2 * w0), side = p.r < 0 ? -1 : 1, shut = side * (171 - (p.back ? 9 : 0) - Abs(p.r) * .13f), full = p.r * (1 + flare * .07f - Max(0, sweep) * .5f + Max(0, -sweep) * .12f) + (mode == "dying" || stunned ? -p.r * .18f : 0) + shiver * Sin(T * 44 + i * 2) * 3;
                float s = (p.back ? 1.02f : .8f) * (Mathf.Lerp(1.12f, 1, o) + flare * .12f); p.t.localScale = new Vector3(s, s * Mathf.Lerp(.8f, 1, o), 1);
                // petals that would dig into the floor lie along it instead
                float an_ = Mathf.LerpUnclamped(shut, full, o), wa = (an_ + hz) * Mathf.Deg2Rad, reach = 4.4f * s, down = -Sin(wa) * reach; if (down > gap) { if (Cos(wa) >= 0) an_ = -Mathf.Asin(gap / reach) * Mathf.Rad2Deg - hz; else p.t.localScale = new Vector3(s * Max(.2f, (gap - .35f) / down), s, 1); } p.t.localRotation *= Quaternion.Euler(0, 0, an_ - p.r); p.sr.sortingOrder = p.order + (o < .62f ? 200 : 0);
            }
            // below
            S["mound"].enabled = rooted; S["ball"].enabled = !rooted; P["ball"].localPosition = new Vector3(0, L + .05f, 0); P["leaf1"].localPosition = new Vector3(-.15f - L * .3f, .55f + L * .95f, 0); P["leaf2"].localPosition = new Vector3(.2f + L * .3f, .6f + L * .95f, 0); if (rooted) P["mound"].localScale = new Vector3(1 + shiver * Sin(T * 40) * .012f, 1 + shiver * Sin(T * 53) * .05f, 1);
            // the stalk
            float sw = Sin(T * 1.3f) * 16, ca = Cos(angS), sa = Sin(angS), px = headS.x - ca * 40 + sa * 4, py = headS.y - sa * 40 + 6; Vector3 a = R(0, -lift - (rooted ? 14 : 24)), b = R(-38 + sw * .4f - rear * 26, -lift - 96), c = R(px - ca * 90 - 20 + sw, Min(-30, py - sa * 90 + 70)), d = R(px, py); for (int i = 0; i < 25; i++) st[i] = Bez(a, b, c, d, i / 24f);
            for (int i = 0; i < 7; i++) { int j = 3 + i * 3; var dir = (st[j + 1] - st[j - 1]).normalized; int s = i % 2 == 0 ? 1 : -1; var n = new Vector3(-dir.y, dir.x, 0) * s; barbs[i].transform.localPosition = st[j] + n * .4f; barbs[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - s * 24); barbs[i].flipY = s > 0; barbs[i].sharedMaterial = flash ? FlashOf(barbs[i]) : Art.Lit; }
            if (flash) { foreach (var pt in petals) pt.sr.sharedMaterial = FlashOf(pt.sr); foreach (var part in S.Values) part.sharedMaterial = FlashOf(part); }
            for (int i = 0; i < 25; i++) st[i] = rig.root.TransformPoint(st[i]); stalk.SetPositions(st); stalk.sharedMaterial = Mat("stalk", flash);
            // legs of twine
            for (int i = 0; i < 6; i++)
            {
                legs[i].enabled = claws[i].enabled = !rooted; if (rooted) continue; float ph = rig.walk * 1.6f + i * 1.05f, go = rig.going, step = go * Sin(ph) * 20 + (1 - go) * Sin(T * 1.6f + i) * 3, upY = go * Max(0, Cos(ph)) * 16, side = i < 3 ? -1 : 1; float ax = -40 + i * 16, ex = (-96 + i * 38.4f) * (swinging ? .62f : 1) + step, fy = swinging ? -lift + 74 + Sin(T * 6 + i) * 8 : -upY - 4; legT = 0;
                Vector3 p0 = R(ax, -lift + 14), p1 = R(ax + side * 40 + step * .3f, -lift - 14 - crouch * 14), p2 = R(ex + side * 14, (fy - lift) * .5f - 6), p3 = R(ex, fy); for (int j = 0; j < 9; j++) lg[j] = rig.root.TransformPoint(Bez(p0, p1, p2, p3, j / 8f)); legs[i].SetPositions(lg); claws[i].transform.localPosition = p3 + new Vector3(0, .1f, 0); claws[i].flipX = ex > 0 ? false : true;
            }
            // the vine it hangs from, the vines it whips with, the roots it sends
            hang.enabled = anchor != null; if (anchor is Vector3 q) { Vector3 h0 = head.TransformPoint(new Vector3(.1f, HY + .4f, 0)), h1 = Vector3.Lerp(h0, U.W(q.x, q.y), anchorK); float len = (h1 - h0).magnitude; for (int i = 0; i < 14; i++) { float t = i / 13f; pts[i] = Vector3.Lerp(h0, h1, t) + new Vector3(Sin(t * 9 + T * 8) * .1f * Sin(t * PI), 0, 0); } for (int i = 0; i < 14; i++) hang.SetPosition(i, pts[i]); hang.textureScale = new Vector2(Max(.3f, len / 3.4f), 1); }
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
