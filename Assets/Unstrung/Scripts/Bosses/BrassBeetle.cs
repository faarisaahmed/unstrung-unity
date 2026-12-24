using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// The Bellmaker's Folly: a grub crept into an unfinished bell and grew until the bell was its back. All it does is ring.
    /// P1 horn hook, peal, bell jar, hum, chimefall. P2 cracks: the hook grows a lip-butt, the hum a second note, the shards stay in the floor. P3 the bell parts into wing-cases and it flies.
    [BossId("brassbeetle")]
    public class BrassBeetle : Boss
    {
        const float DEG = Mathf.Rad2Deg; static readonly Color Brass = new Color(.86f, .62f, .25f), Tone = new Color(1, .84f, .5f); static readonly float[] Lanes = { 16, 52, 88, 124, 160, 196, 232 };
        // pose. rear: the front lip lifts; tilt: degrees the mouth is turned from the floor toward you; sit: down on its lip, legs in; nod: the head and horn, + is down
        float rear, tRear, tilt, tTilt, sit = 1, tSit = 1, crouch, tCrouch, lunge, tLunge, open, tOpen, split, tSplit, glow, tGlow, nod, tNod, hide = 1, tHide = 1, rate = 12;
        float clap, clapV, walkPh, wingPh, steady, beamT, hotHorn, tHorn; bool flying, busy, scrabble, wide, wasWide; readonly List<SpriteRenderer> under = new List<SpriteRenderer>(); Vector2 beamA, beamB; float[] roof; readonly LineRenderer beam; readonly SpriteRenderer[] ding = new SpriteRenderer[3]; readonly Light2D lamp;

        protected override IEnumerable<Box> Shape() { yield return BodyBox(); yield return Lump("head", -.8f, 0, 60, 46); }
        public BrassBeetle(Game g, Marker m) : base(g, m, new BossCfg { id = "brassbeetle", music = "boss", w = 150, h = 128, glints = 140, introTime = 2.4f, stagger = 62, staggerWindow = 2.4f, staggerTime = 1.5f, warn = new Color(1, .84f, .59f) })
        {
            if (dead) return; var tex = Art.Tex("boss/brassbeetle.hum"); if (tex) tex.wrapMode = TextureWrapMode.Repeat; beam = Art.Thread(g.actors, 1, Art.Actor + 9); beam.sharedMaterial = Art.TexMat("boss/brassbeetle.hum"); beam.widthMultiplier = 1.4f; beam.numCapVertices = 0; beam.positionCount = 24; beam.enabled = false;
            for (int i = 0; i < 3; i++) { ding[i] = Art.Put(g.actors, "boss/brassbeetle.ding", Art.Actor + 5); ding[i].enabled = false; } trigger = new Box(cx - 400, arena.y, 800, arena.h); lamp = Art.Lamp(tr, new Color(1, .72f, .32f), 0, 8, new Vector2(0, 1.6f)); Bind();
        }
        public override void Gone() { if (beam) Kit.Kill(beam.gameObject); foreach (var d in ding) if (d) Kit.Kill(d.gameObject); foreach (var u in under) if (u) Kit.Kill(u.gameObject); if (wasWide) g.cam.focus = null; }

        // ================================================================= where it is
        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float FloorTop => GY - h; float ClampX(float X) => Clamp(X, L0 + w / 2 + 6, L1 - w / 2 - 6);
        /// The highest it may hang about X with its crown clear of the rock, looking a little to both sides.
        float Under(float X) { float m = 0; for (int i = Mathf.Max(0, (int)((X - 150) / 16)); i <= Mathf.Min(roof.Length - 1, (int)((X + 150) / 16)); i++) m = Max(m, roof[i]); return m + 44; }
        float Hover(float X) => Max(Under(X), GY - 330);
        /// The middle of the bell's mouth: where every sound comes from.
        Vector2 Mouth() { var p = BellAt() + (Vector2)(Quaternion.Euler(0, 0, BellAng()) * new Vector3(-1.5f, -.05f)); return new Vector2(cx - facing * 32 * p.x, y + h - 32 * p.y); }
        float BellAng() => -(rear * 26 + tilt) + lunge * 5; Vector2 Off() => new Vector2(-lunge * .5f, -sit * 1.08f - crouch * .28f + (flying && !stunned && mode == "fight" && sit < .5f ? Sin(age * 5) * .12f : 0)); Vector2 BellAt() => Pivot + Off() + new Vector2(-1.4f * Sin(Clamp(tilt, 0, 90) / DEG), 0);
        void Ring(float force = 1) => clapV += 9 * force * Pick(-1, 1);
        void Toll(float X, float Y, float R, float vol = 1, float pitch = 1) { Sfx("bell", vol, pitch); fx.Ring(X, Y, 20, R, .6f, Tone); }
        void Dirt(float X, int n, float sp = 260, float ang = -1.57f, float spread = 2.2f) { fx.Dust(X, GY, n, look.dust, sp, ang, spread, .7f); fx.Bits(X, GY - 4, n, Palette.Moss, sp * 1.2f, ang, spread, .16f, .6f); }
        void Calm() { tRear = tTilt = tSit = tCrouch = tLunge = tOpen = tGlow = tNod = tHorn = 0; tHide = 0; rate = 12; scrabble = false; beamT = 0; tSplit = flying ? 1 : 0; }

        protected override void OnStart()
        {
            FacePlayer(); roof = new float[(int)(room.PxW / 16) + 1]; for (int i = 0; i < roof.Length; i++) roof[i] = room.CeilingAbove(i * 16 + 8, GY - 60);
            foreach (var d in room.dyn) if (!d.oneway && d.box.h > 60 && d.box.y + d.box.h > GY - 8) { float l = L0, r = L1; if (d.box.x < room.PxW * .2f) l = Max(l, d.box.x + d.box.w); else if (d.box.x > room.PxW * .8f) r = Min(r, d.box.x); arena = new Box(l, arena.y, r - l, arena.h); }   // the gate is only three tiles tall: the floor ends there for both of them
        }
        /// The camera draws back while it flies the length of the room; the backdrop has to be bigger for that.
        void Frame()
        {
            if (wide && mode == "fight")
            {
                if (under.Count == 0) foreach (var q in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (q.name.EndsWith("/sky")) q.transform.localScale = Vector3.one * 1.75f; else if (q.name.EndsWith("/near")) { var u = Art.Put(q.transform.parent, q.name, Art.Near, q.transform.localPosition, q.transform.localScale.x, 0, false); u.flipY = true; u.color = q.color; under.Add(u); }
                float bx = bead.cx, hw = 32 * (g.cam.HalfW - 3); g.cam.focus = new Vector2(Clamp((bx + cx) / 2, bx - hw, bx + hw), GY - 200); g.cam.focusZoom = 1; wasWide = true;
            }
            else if (wasWide) { wasWide = false; if (mode != "dying") g.cam.focus = null; }
        }
        protected override void Idle(float dt) { sit = tSit = hide = tHide = 1; rear = tRear = .32f; }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; if (At(.05f)) Sfx("clink", 1, .7f); if (t < .4f) { rear = .32f + Sin(t * 60) * .05f; return; }
            if (At(.4f) || t < .43f && tHide > 0) { tSit = tHide = 0; tRear = 0; tNod = 30; Sfx("rustle", 1.4f, .8f); Dirt(cx, 14); Squash(.86f, 1.18f); } if (At(.7f)) { tNod = -26; tRear = 1; tGlow = 1; }
            if (At(1)) { Ring(1.8f); clapV *= 1.4f; Toll(cx, cy, 340, 1.4f); Sfx("screech", .8f, .7f); Shake(8, .7f); g.cam.Punch(1); } if (At(1.35f)) Toll(cx, cy, 260, .8f, 1.2f); if (At(1.8f)) { Calm(); Sfx("land"); Dirt(cx, 6); }
        }
        protected override void OnInterrupt() { Calm(); busy = wide = false; tele = 0; if (flying) noPhysics = true; }
        protected override IEnumerator Staggered()
        {   // rung dizzy. In the air it drops like what it is
            stunned = true; Ring(2.5f); Toll(cx, cy, 240, 1.3f, .8f); g.SlowMo(.3f, .35f); Shake(8); Squash(1.2f, .8f); fx.Bits(cx, cy, 16, Brass, 420); if (y < FloorTop - 4) yield return Fall(); tCrouch = tOpen = 1; tNod = 34; tRear = -.25f; tSplit = flying ? .35f : 0; yield return cfg.staggerTime; stunned = false; steady = 5; Calm(); if (flying) yield return LiftOff(); yield return .25f;
        }
        IEnumerator Fall() { noPhysics = true; float x0 = x, y0 = y, x1 = ClampX(cx) - w / 2, T = .2f + (FloorTop - y0) / 1700; for (float t = 0; t < T; t += 1 / 60f) { float k = t / T; x = x0 + (x1 - x0) * k; y = y0 + (FloorTop - y0) * k * k; yield return null; } x = x1; y = FloorTop; if (!flying) noPhysics = false; vy = 0; Sfx("slam", 1.2f); Shake(9); Squash(1.3f, .74f); Dirt(cx, 14, 300); }
        protected override void OnPhase(int n)
        {
            speedMul *= 1.06f; Ring(2.5f); Toll(cx, cy, 340, 1.4f, n == 3 ? .7f : .85f); Sfx("rockBreak", 1.2f); Shake(9, .6f); g.HitStop(.08f); g.cam.Punch(1); fx.Bits(cx, cy - 30, 26, Brass, 460, -1.57f, TAU, .28f, 1); if (n == 3) Interrupt(TakeOff()); else Interrupt(Crack());
        }
        IEnumerator Crack() { busy = true; if (y < FloorTop - 4) yield return Fall(); tRear = -.3f; tCrouch = 1; tNod = 24; Shake(4, .5f); yield return .35f; tCrouch = 0; tRear = 1.1f; tGlow = 1; tNod = -24; Ring(2); Toll(cx, cy, 300, 1.2f, 1.1f); if (DistX() < 150) bead.Knock(DirTo() * 380, .15f); yield return .5f; Calm(); busy = false; yield return .2f; }
        IEnumerator TakeOff()
        {   // the bell goes down its seam, and the halves turn out to be wing-cases
            busy = true; if (y < FloorTop - 4) yield return Fall(); tRear = .5f; tGlow = 1; tCrouch = 1; tNod = 20; tele = 1; Shake(6, 1); Sfx("charge", 1.3f, .8f); yield return .65f; tCrouch = 0; tRear = 0; tNod = -28; flying = true; rate = 20; tSplit = 1.15f; Sfx("bossRoar", 1.3f, 1.1f); Sfx("rockBreak", 1.4f, .8f); Toll(cx, cy, 380, 1.4f, .75f); g.SlowMo(.25f, .4f); g.cam.Punch(1); Shake(11, .7f);
            fx.Bits(cx, y + 30, 36, Brass, 560, -1.57f, TAU, .32f, 1.2f); fx.Spark(cx, cy, 20, Tone, 520); if (DistX() < 160) bead.Knock(DirTo() * 420, .15f); yield return .45f; Sfx("buzz", 1.4f); yield return LiftOff(); Calm(); busy = false; yield return .2f;
        }
        IEnumerator LiftOff() { noPhysics = true; tSplit = 1; tSit = tCrouch = 0; Dirt(cx, 10, 240); Sfx("buzz"); float X = ClampX(cx); yield return GlideTo(X - w / 2, Hover(X), .55f, "out"); noPhysics = true; }
        protected override void OnDeath() { Calm(); tHide = 0; tSit = .75f; tRear = .15f; tNod = 14; tOpen = 1; tSplit = flying ? .55f : 0; clapV = 14; vy = 0; g.cam.focusZoom = .75f; Sfx("bell", 1.4f, .55f); }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Folly falls silent", "The bellmaker never heard it ring. Now nobody will."); }

        protected override void Think(float dt)
        {
            if (glow > .4f && Rnd() < .35f) { var p = Mouth(); fx.Spark(p.x + Rand(-50, 50), p.y, 1, Tone, 80, -1.57f, 1.4f, .12f, .5f); } if (flying && y < FloorTop - 40 && Rnd() < .25f) fx.Spark(cx + Rand(-30, 30), y + h - 20, 1, Tone, 60, 1.57f, 1, .1f, .5f);
        }
        public override void Step(float dt)
        {
            base.Step(dt); Frame(); steady -= dt; noStagger = busy || steady > 0;
            if (mode is "intro" or "fight") { if (bead.m.b.x < L0) { bead.m.b.x = L0 + 1; bead.m.vx = Max(0, bead.m.vx); } else if (bead.m.b.x + bead.m.b.w > L1) { bead.m.b.x = L1 - bead.m.b.w - 1; bead.m.vx = Min(0, bead.m.vx); } }
            if (mode == "dying") { g.cam.focus = new Vector2(cx, Max(cy, GY - 200)); if (y < FloorTop) { vy += 2200 * dt; y += vy * dt; if (y >= FloorTop) { y = FloorTop; Ring(3); Toll(cx, cy, 300, 1.4f, .6f); Sfx("slam", 1.4f, .8f); Shake(10); Squash(1.3f, .72f); Dirt(cx, 20, 320); } } }
            float k = U.Damp(rate, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref rear, tRear); E(ref tilt, tTilt); E(ref sit, tSit); E(ref crouch, tCrouch); E(ref lunge, tLunge); E(ref open, tOpen); E(ref split, tSplit); E(ref glow, tGlow); E(ref nod, tNod); E(ref hide, tHide); E(ref hotHorn, tHorn);
            clapV += (-clap * 60 - clapV * 2.6f) * dt; clap = Clamp(clap + clapV * dt, -1.1f, 1.1f); if (Abs(vx) > 5) walkPh += dt * 17; wingPh += dt * (stunned || mode == "dying" ? 6 : 46); beamT -= dt;
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("horn", Horn, d < 240 ? 3.5f : .3f, () => !flying); yield return new Attack("peal", Peal, 2.2f); yield return new Attack("belljar", BellJar, d > 160 ? 2.4f : 1, () => !flying); yield return new Attack("hum", Hum, d > 260 ? 2.4f : 1); yield return new Attack("chimes", Chimes, 1.6f, () => !flying);
            yield return new Attack("plummet", Plummet, 3, () => flying); yield return new Attack("bombing", Bombing, 2.2f, () => flying); yield return new Attack("scuttle", Scuttle, d > 420 ? 1.2f : 0, () => !flying);
        }
        /// A short brassy scuttle into range: it always ends in the horn.
        IEnumerator Scuttle() { FacePlayer(); tNod = 22; tLunge = .4f; for (float t = 0; t < .9f && DistX() > 210 && !hitWall; t += 1 / 60f) { vx = facing * 330; if (Rnd() < .2f) Dirt(cx - facing * 60, 1, 120); yield return null; } vx = 0; tNod = tLunge = 0; if (DistX() < 300) Chain("horn"); yield return .1f; }

        IEnumerator Horn()
        {   // horn low, a scoot, and up. From phase 2 the lip of the bell comes down on whoever ducked
            FacePlayer(); int f = facing; tLunge = -1; tCrouch = .7f; tNod = 46; tHorn = 1; tele = .5f; Sfx("rustle"); float X1 = Clamp(cx + f * 120, L0 + w / 2, L1 - w / 2); const float reach = 110; var hz = new Box(f > 0 ? X1 + w / 2 - 24 : X1 - w / 2 + 24 - reach, GY - 160, reach, 160); Warn(hz.x, hz.y, hz.w, hz.h, .5f); yield return .5f;
            rate = 30; tLunge = 1; tCrouch = 0; tNod = 30; Sfx("thrust", 1.2f); Dirt(cx - f * 60, 8, 260, f > 0 ? PI + .5f : -.5f, .8f); yield return Lunge(f, 120, .12f); tNod = -34; tRear = .25f; Zone(hz.x, hz.y, hz.w, hz.h, .14f, new Opt { art = "none", onHit = _ => bead.m.vy = Min(bead.m.vy, -520) }); fx.Slash(cx + f * (w / 2 + 34), GY - 84, f > 0 ? -1 : PI + 1, 190, Tone, .2f, f < 0); Shake(4); yield return .2f;
            if (phase > 1)
            {
                rate = 14; tLunge = -.6f; tRear = 1.15f; tNod = -20; tGlow = .7f; tHorn = 0; tele = .45f; float bx = Clamp(cx + f * 44, L0 + w / 2, L1 - w / 2); var bz = new Box(f > 0 ? bx - 30 : bx - 160, GY - 56, 190, 56); Warn(bz.x, bz.y, bz.w, bz.h, .45f); yield return .45f;
                rate = 38; tRear = -.42f; tLunge = 1; tCrouch = 1; tNod = 66; yield return Lunge(f, 44, .07f); Ring(1.5f); Sfx("slam", 1.2f); Shake(8); g.cam.Kick(0, 4); g.HitStop(.04f); Zone(bz.x, bz.y, bz.w, bz.h, .14f); Toll(cx + f * 80, GY - 10, 150, 1, .9f); Dirt(cx + f * 90, 12, 300); tGlow = 0; yield return .2f;
            }
            rate = 14; tHorn = 0; tLunge = .6f; tRear = 0; tOpen = 1; tCrouch = .8f; tNod = 72; Sfx("clink", .8f, .8f); float now = 0, len = .8f - phase * .08f; for (; now < len; now += F) { tNod = 72 + Sin(now * 34) * 3; yield return null; } Calm(); yield return .2f;   // the horn is stuck in the floor
        }

        IEnumerator Peal()
        {   // columns of notes roll out both ways, each with one gap: stand, jump, or climb
            if (!flying) FacePlayer(); else { Sfx("buzz"); yield return GlideTo(x, Max(Under(cx), GY - h - 96), .4f); noPhysics = true; } tRear = 1; tGlow = 1; tNod = 16; clapV -= 7; tele = .6f; if (flying) tSplit = .25f; Sfx("charge"); yield return .25f;
            var gaps = new List<int> { 0, 2 }; if (phase > 1) { gaps.Add(5); for (int i = 2; i > 0; i--) { int j = Mathf.FloorToInt(Rnd() * (i + 1)) % (i + 1); (gaps[i], gaps[j]) = (gaps[j], gaps[i]); } }
            foreach (int gap in gaps)
            {
                tRear = 1; tNod = 16; bool Free(int s) => s == gap || s == gap + 1; for (int s = 0; s < 7; s++) if (!Free(s)) Warn(L0, GY - Lanes[s] - 15, arena.w, 30, .6f); yield return .6f;
                Ring(2.2f); Shake(5, .25f); tRear = .35f; tNod = -14; Squash(1.1f, .92f); var m = Mouth(); Toll(m.x, m.y, 340, 1.1f, gap == 0 ? .9f : gap == 2 ? 1 : 1.15f); for (int s = 0; s < 7; s++) if (!Free(s)) foreach (int d in new[] { -1, 1 }) { var n = Fire(cx + d * (flying ? -60 : 40), GY - Lanes[s], d * 400, 0, new Opt { art = "boss/brassbeetle.note", r = 10, life = 4.5f, ignoreWalls = true, tint = Color.white, quiet = true }); n.tr.localScale = Vector3.one * 1.6f; } yield return .55f;
            }
            Calm(); tOpen = 1; tNod = 24; yield return .7f; Calm(); if (flying) yield return LiftOff();
        }

        /// Hangs over Bead with its shadow on the floor, then comes down mouth first.
        IEnumerator Hunt(float T, float speed, float height, float drop)
        {
            var shade = WarnFloor(cx - 95, 190, T + .38f, 22); for (float t = 0; t < T; t += F) { float want = ClampX(bead.cx), sp = speed * F; x += Clamp(want - cx, -sp, sp); FacePlayer(); y += Clamp(Max(Under(cx), GY - height) - y, -14, 14); shade.box.x = cx - 95; yield return null; }
            tele = .38f; Ring(1.4f); Sfx("bell", .9f, 1.3f); tSit = 1; tSplit = 0; tGlow = 1; rate = 20; Warn(cx - 95, GY - h, 190, h, .38f); float y0 = y; for (float t = 0; t < .38f; t += F) { y = y0 - 14 * t / .38f; yield return null; }
            yield return GlideTo(x, FloorTop, drop, "in"); y = FloorTop; vy = 0; Zone(cx - 95, GY - h, 190, h, .12f); Ring(2.8f); Sfx("slam", 1.4f); Toll(cx, GY - 30, 280, 1.4f, .8f); Shake(11, .4f); g.HitStop(.05f); g.cam.Kick(0, 6); Squash(1.28f, .76f); foreach (int s in new[] { -1, 1 }) Dirt(cx + s * 80, 10, 320, -1.57f + s * .7f, 1); tGlow = 0; tOpen = 1; scrabble = true; tHide = 0; tNod = 26;
        }
        IEnumerator BellJar()
        {   // jumps, and puts its bell over you like a glass over a wasp. Then the lip is stuck
            FacePlayer(); tCrouch = 1; tNod = 20; tele = .5f; Sfx("rustle"); yield return .5f; tCrouch = 0; tSit = .8f; tHide = .6f; Sfx("leap", 1.3f); Dirt(cx, 12, 280); Squash(.82f, 1.2f); noPhysics = airborne = true; yield return GlideTo(x, Max(Under(cx), GY - h - 260), .32f, "out"); noPhysics = true;
            yield return Hunt(.78f - phase * .05f, 520, h + 260, .16f); noPhysics = airborne = false; yield return phase > 1 ? .9f : 1.2f; Calm(); if (phase > 1 && DistX() < 260) Chain("horn"); yield return .25f;
        }
        IEnumerator Plummet() { Sfx("buzz", 1.2f); yield return Hunt(.9f, 560, 330, .2f); yield return 1.3f; Calm(); yield return LiftOff(); yield return .2f; }

        IEnumerator Hum()
        {   // turns its mouth on you and holds a note
            if (flying) { tSplit = 0; Sfx("buzz"); }
            for (int s = 0; s < (phase > 1 ? 2 : 1); s++)
            {
                FacePlayer(); int f = facing; tGlow = 1; tNod = 30; tRear = 0; Sfx("charge", 1.2f, s > 0 ? 1.2f : 1); float track = s > 0 ? .45f : .6f, all = track + .32f, ang = 0; tele = all; var line = WarnLine(0, 0, 1, 1, 46, all);
                for (float t = 0; t < all; t += F) { var m = Mouth(); if (t < track) { ang = Atan2(bead.cy - m.y, bead.cx - m.x); if (Cos(ang) * f < .2f) ang = Atan2(Sin(ang), f * .2f); tTilt = Clamp(Atan2(Cos(ang) * f, Sin(ang)) * DEG, 20, 112); } line.a = m; line.b = End(m, ang); yield return null; }
                Sfx("laser", 1.2f, .8f); Sfx("bell", 1, .7f); Ring(1); Shake(5, .5f); tLunge = -.6f; for (float t = 0; t < .5f; t += F) { var m = Mouth(); var e = End(m, ang); beamA = m; beamB = e; beamT = .06f; float L = (e - m).magnitude; for (float d = 20; d < L; d += 24) hits.Add(new Box(m.x + Cos(ang) * d - 15, m.y + Sin(ang) * d - 15, 30, 30)); if (Rnd() < .6f) fx.Spark(e.x, e.y, 2, Tone, 300, ang + PI, 2); yield return null; }
                tLunge = 0; tGlow = .2f; yield return .2f;
            }
            Calm(); tOpen = 1; tNod = 24; yield return .75f; Calm();
        }
        Vector2 End(Vector2 p, float a) { float dx = Cos(a), dy = Sin(a), d = 30; for (; d < 1500; d += 10) if (room.Blocked(p.x + dx * d - 2, p.y + dy * d - 2, 4, 4)) break; return new Vector2(p.x + dx * d, p.y + dy * d); }

        Shot Shard(float X, float Y, float v, float grav, bool stick)
        {
            var s = Fire(X, Y, 0, v, new Opt { gravity = grav, art = "boss/brassbeetle.shard", r = 9, life = 3, stick = stick, stickLife = 1.6f, pogo = stick ? "yes" : "", tint = Color.white, onStick = b => { b.o.boxW = 18; b.o.boxH = 44; b.o.boxY = -35; Sfx("clink", .5f, .8f + Rnd() * .4f); Dirt(b.cx, 3, 120); }, onDie = b => { if (b.cy > GY - 60) fx.Bits(b.cx, b.cy, 4, Brass, 200); } }); s.tr.localScale = Vector3.one * 1.8f; return s;
        }
        IEnumerator Chimes()
        {   // rings the roof down, but for one pocket. In phase 2 twice, and the shards stay standing
            FacePlayer(); tRear = 1.2f; tGlow = 1; tNod = -24; tele = .5f; Sfx("charge"); yield return .5f; Ring(2.4f); tRear = .8f; Toll(cx, y, 340, 1.3f, .8f); Shake(7, .6f); bool stick = phase > 1; float lo = L0 + 24, hi = L1 - 24, gc = bead.cx;
            for (int q = 0; q < (stick ? 2 : 1); q++)
            {
                gc = Clamp(q == 0 ? gc + Rand(-110, 110) : gc + (gc < lo + 300 ? 1 : gc > hi - 300 ? -1 : Pick(-1, 1)) * Rand(170, 230), lo + 80, hi - 80); var xs = new List<float>(); for (float X = Max(lo, bead.cx - 560); X < Min(hi, bead.cx + 560); X += 74) if (X + 14 < gc - 65 || X - 14 > gc + 65) xs.Add(X + Rand(-6, 6));
                foreach (var X in xs) { float c = room.CeilingAbove(X, GY - 60); Warn(X - 13, c, 26, GY - c, .75f); fx.Dust(X, c + 6, 1, look.dust, 60, 1.57f, 1); } fx.Ring(gc, GY - 20, 60, 20, .7f, Tone); yield return .75f; Ring(1.2f); Sfx("drop"); Sfx("bell", .7f, 1.2f); foreach (var X in xs) Shard(X, room.CeilingAbove(X, GY - 60) + 14, 280, 1400, stick); yield return .6f;
            }
            Calm(); tOpen = 1; tNod = 24; yield return .65f; Calm();
        }

        IEnumerator Bombing()
        {   // the length of the room, ringing; a shard at every stride
            float lo = ClampX(0), hi = ClampX(99999), top = Max(Under(room.PxW / 2), GY - h - 150); int dir = bead.cx > (lo + hi) / 2 ? -1 : 1; float x0 = dir > 0 ? lo : hi, span = hi - lo; wide = true; Sfx("buzz", 1.2f); facing = x0 < cx ? -1 : 1; tNod = 14; yield return GlideTo(x0 - w / 2, top, .25f + Abs(x0 - cx) / 1300); noPhysics = true; facing = dir;
            const float stride = 120, speed = 520; float off = (((bead.cx - x0) * dir) % stride + stride) % stride; var xs = new List<float>(); for (float d = off; d <= span; d += stride) xs.Add(x0 + dir * d); foreach (var X in xs) Warn(X - 16, top + h, 32, GY - top - h, .5f + Abs(X - x0) / speed + .3f); tele = .5f; tGlow = 1; tNod = 34; tLunge = -1; yield return .5f; tLunge = 1; tNod = 22; int next = 0;
            for (float t = 0; t < span / speed; t += F) { x = x0 + dir * speed * t - w / 2; while (next < xs.Count && (cx - xs[next]) * dir >= 0) { Ring(.9f); Sfx("bell", .5f, 1 + next * .05f); fx.Ring(cx, y + h, 10, 90, .3f, Tone); Shard(xs[next], y + h - 4, 200, 1900, false); next++; } yield return null; }
            tLunge = 0; tGlow = 0; tOpen = 1; tNod = 26; tSplit = .5f; Sfx("land"); yield return GlideTo(x, FloorTop - 40, .4f); noPhysics = true; yield return .95f; wide = false; Calm(); yield return LiftOff();   // winded at the far wall, low enough to hit
        }

        // ================================================================= the puppet
        class Bit { public Transform t; public SpriteRenderer sr; public Vector2 foot; } static readonly Vector2 Pivot = new Vector2(1.5f, 1.25f), Neck = new Vector2(-1.85f, 1.65f); static readonly float[] Hip = { -.75f, .3f, 1.35f, -.95f, .1f, 1.15f }, Foot = { -1.5f, -.1f, 2.5f, -2.1f, -.75f, 2.0f };
        readonly Dictionary<string, Bit> by = new Dictionary<string, Bit>(); readonly List<Bit> all = new List<Bit>(), heads = new List<Bit>(), mands = new List<Bit>(), bells = new List<Bit>(), thighs = new List<Bit>(), shins = new List<Bit>(); Transform head, bellN;
        void Bind()
        {
            if (rig == null) return; head = Kit.Node("head", rig.root); bellN = Kit.Node("bell", rig.root); var parts = new List<Transform>(); foreach (Transform t in rig.root) if (t != head && t != bellN) parts.Add(t);
            foreach (var t in parts)
            {
                string n = t.name.Substring(t.name.IndexOf('.') + 1); var q = new Bit { t = t, sr = t.GetComponent<SpriteRenderer>() }; all.Add(q); by[n] = q; if (n == "thigh") thighs.Add(q); else if (n == "shin") { q.foot = new Vector2(Foot[shins.Count], 0); shins.Add(q); }
                else if (n is "collar" or "ant" or "horn" or "horn.glow" or "mand" or "head" or "eyes.glow" or "eye1" or "eye2") { heads.Add(q); t.SetParent(head, false); if (n == "mand") mands.Add(q); } else if (n is "crown" or "case1" or "case2" or "bell" or "crack1" or "crack2" or "crack1.glow" or "crack2.glow" or "mouth") { bells.Add(q); t.SetParent(bellN, false); }
            }
            for (int i = 0; i < 3; i++) thighs[i].sr.color = shins[i].sr.color = new Color(.55f, .5f, .66f);
        }
        void Show(string n, bool on, float a = 1) { var q = by[n]; q.sr.enabled = on && a > .01f; if (a < 1 || q.sr.color.a < 1) q.sr.color = q.sr.color.A(Mathf.Clamp01(a)); }
        protected override void Draw(float dt)
        {
            if (rig == null || head == null) return; bool seen = mode != "dormant", dying = mode == "dying", air = y < FloorTop - 6, parted = split > .04f, asleep = hide > .85f; float t = age, shake = tele > 0 ? Sin(t * 48) : 0; var off = Off();
            // the bell turns on its back lip; in the last phase it is two halves hung from the crown
            bellN.localPosition = BellAt(); bellN.localRotation = Quaternion.Euler(0, 0, BellAng() + shake * .8f + clap * 2 + (stunned ? Sin(t * 7) * 3 : 0)); bellN.localScale = new Vector3(1, 1 + Sin(t * 2.4f) * .012f, 1); foreach (var q in bells) q.t.localPosition -= (Vector3)Pivot;
            Show("bell", !parted); Show("case1", parted); Show("case2", parted); float beat = split * 40 + (parted && air ? Sin(wingPh * .5f) * 2.5f : 0); by["case1"].t.localRotation = Quaternion.Euler(0, 0, -beat); by["case2"].t.localRotation = Quaternion.Euler(0, 0, beat);
            float ember = .55f + Sin(t * 5) * .2f + glow * .4f; Show("crack1", !parted && phase > 1); Show("crack2", !parted && phase > 2); Show("crack1.glow", !parted && phase > 1, dying ? .1f : ember); Show("crack2.glow", !parted && phase > 2, dying ? .1f : ember);
            float gape = Mathf.Clamp01(Max(rear, tilt / 90)); Show("mouth", !parted && (sit < .75f || gape > .2f)); by["mouth"].t.localScale = new Vector3(1, (sit > .5f ? .16f : .36f) + gape * .5f, 1); by["mouth"].t.localPosition += new Vector3(0, .04f);
            // what was inside
            foreach (var n in new[] { "back", "back.glow" }) { by[n].t.localPosition += (Vector3)off; by[n].sr.enabled = parted; } by["back.glow"].sr.color = Color.white.A(dying ? .15f : .5f + glow * .5f); by["back"].t.localScale = new Vector3(.86f, .92f + Sin(t * 5) * .015f, 1);
            bool wings = flying && split > .12f; float buzz = Sin(wingPh), lift = air && !stunned ? 1 : .15f; by["wing1"].t.localPosition += (Vector3)off; by["wing2"].t.localPosition = by["wing1"].t.localPosition + new Vector3(-.3f, 0); by["wing1"].t.localRotation = Quaternion.Euler(0, 0, Lerp(-24, 32 + buzz * 24, lift)); by["wing2"].t.localRotation = Quaternion.Euler(0, 0, 180 - Lerp(-24, 32 + buzz * 24, lift)); foreach (var n in new[] { "wing1", "wing2" }) { Show(n, wings || flying && air, .9f); by[n].t.localScale = new Vector3(1, n == "wing1" ? 1 : -1, 1) * Mathf.Clamp01(.45f + split * .6f); }
            // the clapper always hangs straight down: it is the heart
            var hook = parted ? new Vector2(0, 1.35f) + off : BellAt() + (Vector2)(Quaternion.Euler(0, 0, BellAng()) * new Vector3(-1.5f, .12f)); var C = by["clap"]; C.t.localPosition = hook; float ca = clap * 42; C.t.localRotation = Quaternion.Euler(0, 0, ca); C.t.localScale = new Vector3(.66f, .62f, 1); Show("clap", sit < .45f || parted && air); var G = by["clap.glow"]; G.t.localPosition = hook + (Vector2)(Quaternion.Euler(0, 0, ca) * new Vector3(0, -1.1f)); G.t.localScale = Vector3.one * (.5f + glow * .9f + Sin(t * 6) * .04f); Show("clap.glow", !dying && seen, (.3f + glow * .7f) * (sit < .45f || parted ? 1 : .4f)); if (lamp) { lamp.intensity = !seen || dying ? 0 : glow * .8f + (phase > 2 ? .35f : phase > 1 ? .12f : 0); }
            // head and horn
            float hz = nod + shake * 1.5f + (stunned ? Sin(t * 5) * 7 : Sin(t * 1.9f) * 1.6f) + (rig.going > .3f ? Sin(walkPh) * 3 : 0); head.localPosition = (Vector3)Neck + new Vector3(off.x * 1.3f + hide * 1.5f, off.y * .62f - Max(0, rear) * .22f - Mathf.Clamp01(nod / 70) * .2f); head.localRotation = Quaternion.Euler(0, 0, hz); head.localScale = Vector3.one * (1 - hide * .45f);
            foreach (var q in heads) { q.t.localPosition -= (Vector3)Neck; q.sr.enabled = !asleep; } Show("horn.glow", hotHorn > .05f && !asleep, hotHorn); for (int i = 0; i < mands.Count; i++) mands[i].t.localRotation *= Quaternion.Euler(0, 0, (i == 0 ? -1 : 1) * (Sin(t * 3 + i) * 4 + (tele > 0 || open > .5f ? 14 + Sin(t * 30) * 5 : 0))); Show("eyes.glow", !asleep, dying || stunned ? 0 : tele > 0 ? 1 : .45f); if (tele > 0 && !stunned) foreach (var n in new[] { "eye1", "eye2" }) by[n].t.localScale *= 1.2f;
            if (asleep) { foreach (var n in new[] { "eye1", "eye2" }) { by[n].sr.enabled = true; by[n].t.localPosition = new Vector3(n == "eye1" ? -.55f : .35f, -1.0f + rear * .9f); by[n].t.localScale = Vector3.Scale(by[n].t.localScale, new Vector3(2.5f, 1.5f, 1)); } }
            // six legs, each reaching for its own foothold
            for (int i = 0; i < 6; i++)
            {
                var hip = new Vector2(Hip[i], 1.2f) + off * new Vector2(1, sit > .5f && !air ? .8f : 1); float side = i % 3 == 2 ? 1 : -1, ph = walkPh + i * 2.1f + (i < 3 ? PI : 0); Vector2 want; bool on = !asleep && !(sit > .5f && air);
                if (air) want = hip + new Vector2(side * .55f + Sin(t * 6 + i) * .1f, -1.25f + Sin(t * 5 + i * 1.7f) * .12f); else if (sit > .5f) want = new Vector2(side * (2.6f + (i % 3) * .25f) + Sin(t * 26 + i * 2) * .22f, Max(0, Sin(t * 26 + i * 1.3f)) * .4f); else want = new Vector2(Foot[i] + off.x * .3f + (rig.going > .3f ? Sin(ph) * .38f : 0), rig.going > .3f ? Max(0, Cos(ph)) * .3f : stunned ? Max(0, Sin(t * 9 + i)) * .1f : 0);
                shins[i].foot += (want - shins[i].foot) * U.Damp(26, dt); thighs[i].sr.enabled = shins[i].sr.enabled = on; if (!on) { shins[i].foot = want; continue; } const float A = 1.26f, B = 1.62f; var d = shins[i].foot + new Vector2(0, .05f) - hip; float L = Clamp(d.magnitude, .5f, A + B - .02f), a = Atan2(d.y, d.x), q = Mathf.Acos(Clamp((A * A + L * L - B * B) / (2 * A * L), -1, 1)), th = a + side * q; var knee = hip + new Vector2(Cos(th), Sin(th)) * A; var fv = hip + d.normalized * L - knee;
                thighs[i].t.localPosition = hip; thighs[i].t.localRotation = Quaternion.Euler(0, 0, th * DEG - 180); if (side > 0) thighs[i].t.localScale = new Vector3(1, -1, 1); shins[i].t.localPosition = knee; shins[i].t.localRotation = Quaternion.Euler(0, 0, Atan2(fv.y, fv.x) * DEG + 90);
            }
            // the held note, and little ones round a dizzy crown
            beam.enabled = beamT > 0; if (beam.enabled) { var a = U.W(beamA.x, beamA.y); var b = U.W(beamB.x, beamB.y); for (int i = 0; i < 24; i++) beam.SetPosition(i, Vector3.Lerp(a, b, i / 23f)); beam.widthMultiplier = 1.4f + Sin(t * 50) * .14f; beam.textureScale = new Vector2(.36f, 1); }
            bool dizzy = mode == "fight" && (stunned || open > .7f); for (int i = 0; i < 3; i++) { ding[i].enabled = dizzy; if (!dizzy) continue; float a = t * 4 + i * TAU / 3; ding[i].transform.position = head.position + new Vector3(Cos(a) * 1.2f, 1.5f + Sin(a) * .25f); ding[i].transform.localScale = Vector3.one * (1.1f - Sin(a) * .15f); ding[i].sortingOrder = Art.Actor + (Sin(a) > 0 ? 0 : 5); }
        }
    }
}
