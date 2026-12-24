using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// The Burrwarden, who clings to everything: walls, roof, and you. A burr the size of a cottage behind a bone mask.
    /// P1 rake, volley, pounce. P2 sheds its husk: roof stalk, hookline, a held third claw. P3 the heart-seed shows: ricochet, seedstorm, hatching burrs.
    [BossId("mossmother")]
    public class MossMother : Boss
    {
        const float R = 50, LEG = 22, DEG = Mathf.Rad2Deg; static readonly Color Husk = new Color(.43f, .3f, .22f), Mint = new Color(.62f, .91f, .8f), Ember = new Color(.86f, .45f, .2f);
        // pose: arms are (shoulder, blade) angles in degrees, 0 = straight ahead, 90 = straight down; the head nods, the jaw drops, the mane bristles
        static readonly Vector2 Rest = new Vector2(-16, 999), Cocked = new Vector2(-128, -210), Overhead = new Vector2(-84, -118), Low = new Vector2(8, 28), High = new Vector2(-42, -28), Slam = new Vector2(4, 32), Hang = new Vector2(52, 100), Spread = new Vector2(-52, -76), Tuckd = new Vector2(30, 160);
        Vector2 armF = Rest, armB = Rest, tF = Rest, tB = Rest; float crouch, tCrouch, rear, tRear, lean, tLean, open, tOpen, jaw, tJaw, bristle, tBristle, curl = 1, tCurl = 1, armRate = 16;
        bool shedding; float steady, rot, rotT, walkPh, spin, flip = 1, hotEye, headUp; bool skitter, spinning, aloft, wasWide; int wide; readonly List<SpriteRenderer> under = new List<SpriteRenderer>(); string surface = "floor"; int spinDir = 1, husk; float? ceil; Shot line; readonly List<Shot> burrs = new List<Shot>();
        readonly LineRenderer rope; readonly SpriteRenderer[] down = new SpriteRenderer[3]; readonly Light2D ember;

        public MossMother(Game g, Marker m) : base(g, m, new BossCfg { id = "mossmother", music = "boss", w = 150, h = 130, glints = 90, introTime = 2.6f, stagger = 46, staggerWindow = 2.4f, staggerTime = 1.5f, warn = new Color(.78f, 1, .92f) })
        {
            DB.Minion("{\"id\":\"mm_broodling\",\"name\":\"Burrling\",\"hp\":8,\"dmg\":1,\"size\":[28,18],\"behavior\":\"crawler\",\"params\":{\"speed\":80,\"noLedge\":true},\"journal\":\"A Burrwarden seed left too long in warm moss. It hatches already hungry for something to cling to.\",\"kills\":10}");
            if (dead) return; faceTurns = false; flip = -facing; var tex = Art.Tex("boss/mossmother.rope"); if (tex) tex.wrapMode = TextureWrapMode.Repeat; rope = Art.Thread(g.actors, .13f, Art.Actor + 7); rope.sharedMaterial = Art.TexMat("boss/mossmother.rope"); rope.positionCount = 12; rope.enabled = false;
            for (int i = 0; i < 3; i++) { down[i] = Art.Put(g.actors, "boss/mossmother.down", Art.Actor + 5); down[i].enabled = false; } trigger = new Box(cx - 400, arena.y, 800, arena.h); ember = Art.Lamp(tr, new Color(.5f, 1, .84f), 0, 7, new Vector2(0, 2)); Bind();
        }
        public override void Gone() { if (wasWide) g.cam.focus = null; if (rope) Kit.Kill(rope.gameObject); foreach (var u in under) if (u) Kit.Kill(u.gameObject); foreach (var d in down) if (d) Kit.Kill(d.gameObject); }

        // ================================================================= where it is
        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float FloorTop => GY - h; float BY => surface == "floor" && !airborne ? y + h / 2 - 7 : cy;
        /// Clinging to a wall or falling, the box is a circle about its middle; on the floor it stands on its box.
        float CeilY { get { if (ceil == null) ceil = room.CeilingAbove(L0 + 160, GY - 40); return ceil.Value; } }
        float WallX(int dir) { float X = cx, Y = GY - 150; while (X > 0 && X < room.PxW && !room.Blocked(X - 1, Y, 2, 2)) X += dir * 4; return Mathf.Round(X / 32) * 32; }
        float CeilMax() { float Y = CeilY + 4, X = L0 + 160; while (X < L1 - 10 && room.Blocked(X, Y - 8, 2, 2)) X += 8; return Min(X - w / 2 - 20, L1 - w / 2 - 10); }
        protected override Box BodyBox() { float r = curl > .5f ? 58 : 54; return new Box(cx - r, BY - r, r * 2, r * 2); }
        void Dirt(float X, float Y, int n, float sp = 230, float ang = -1.57f, float spread = 2.2f) { fx.Dust(X, Y, n, look.dust, sp, ang, spread, .7f); fx.Bits(X, Y, n, Husk, sp * 1.3f, ang, spread, .17f, .6f); }
        /// The gate at the door is only three tiles tall: nobody gets over it while this lasts, and the floor ends there.
        float gateL = 0, gateR = 1e6f; void Gates() { gateL = 0; gateR = 1e6f; foreach (var d in room.dyn) if (!d.oneway && d.box.h > 60 && d.box.y + d.box.h > GY - 8) { if (d.box.x < room.PxW * .2f) gateL = d.box.x + d.box.w; else if (d.box.x > room.PxW * .8f) gateR = d.box.x; } }
        IEnumerator Tumble()
        {
            if (y > FloorTop - 4) { Grounded(); yield break; } float x0 = x, y0 = y, x1 = Clamp(x, Max(WallX(-1), gateL) + 4, Min(WallX(1), gateR) - w - 4), T = .2f + (FloorTop - y0) / 1600; noPhysics = true; surface = "air"; curl = 1.6f; spinning = true; spinDir = -facing; for (float t = 0; t < T; t += 1 / 60f) { float k = t / T; x = x0 + (x1 - x0) * k; y = y0 + (FloorTop - y0) * k * k; yield return null; }
            x = x1; spinning = false; Grounded(); Sfx("slam", 1.2f); Shake(8); Squash(1.3f, .72f); Dirt(cx, GY, 12, 280);
        }
        void Calm() { tCrouch = tRear = tLean = tOpen = tJaw = tBristle = 0; tF = tB = Rest; armRate = 16; }
        void Grounded() { noPhysics = airborne = aloft = false; surface = "floor"; rot = rotT = 0; y = FloorTop; vy = 0; }

        protected override void Idle(float dt) { tCurl = curl = 1; } protected override void OnStart()
        {
            FacePlayer(); flip = -facing; Gates(); if (under.Count > 0) return;   // the camera will draw back further than the backdrop was made for: a bigger sky, and the near hills mirrored below themselves
            foreach (var q in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (q.name.EndsWith("/sky")) q.transform.localScale = Vector3.one * 1.75f; else if (q.name.EndsWith("/near")) { var u = Art.Put(q.transform.parent, q.name, Art.Near, q.transform.localPosition, q.transform.localScale.x, 0, false); u.flipY = true; u.color = q.color; under.Add(u); }
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; if (t < .35f) { spin = Sin(t * 50) * 3; return; }
            if (At(.35f) || t < .38f && tCurl > 0) { tCurl = 0; spin = 0; Sfx("rustle", 1.5f, .8f); Dirt(cx, GY, 14); fx.Bits(cx, cy, 18, Husk, 380); Squash(1.25f, .8f); tF = tB = Tuckd; } if (At(.62f)) { tF = tB = Rest; Sfx("land"); }
            if (At(1)) { Sfx("screech", 1.3f, .8f); Shake(9, .9f); g.cam.Punch(1); tRear = tJaw = tBristle = 1; tF = tB = Spread; fx.Ring(cx, BY, 30, 340, .7f, Mint); } if (t > 1 && t < 1.9f && Rnd() < .5f) { var p = Mask(); fx.Spark(p.x, p.y, 1, Mint, 300, facing > 0 ? 0 : PI, 1.6f); }
            if (At(2)) { Calm(); Sfx("slam", .7f); Shake(4); Dirt(cx + facing * 100, GY, 8); }
        }
        protected override void OnInterrupt()
        {   // knocked loose from wherever it was clinging
            surface = "floor"; rotT = 0; spinning = skitter = aloft = false; wide = 0; tCurl = 0; Calm(); tele = 0; if (line != null) { line.dead = true; line = null; } foreach (var e in g.ents) if (e is Shot s && s.o.Area && !s.friendly) s.dead = true;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.5f); g.SlowMo(.3f, .35f); Shake(8); fx.Bits(cx, BY, 22, Husk, 460); Squash(1.25f, .78f); tF = new Vector2(26, 46); tB = new Vector2(34, 60); tJaw = .7f; tOpen = tCrouch = 1; yield return Tumble();
            yield return cfg.staggerTime; stunned = false; steady = 5; Calm(); yield return .25f;
        }
        protected override void OnPhase(int n) { speedMul *= 1.07f; Interrupt(Shed(n)); if (n == 3) Chain("seedstorm"); }
        IEnumerator Shed(int n)
        {
            shedding = true; yield return Tumble(); hittable = false; tCrouch = 1; tBristle = -.6f; tF = tB = Tuckd; Sfx("charge"); tele = .8f; Shake(4, .5f); yield return .4f;
            tCrouch = 0; tRear = tJaw = 1; tBristle = 1.3f; tF = tB = Spread; Sfx("bossRoar", 1.4f, n == 3 ? .85f : 1); Shake(11, .9f); g.SlowMo(.25f, .45f); g.cam.Punch(1); yield return .12f; husk = n - 1; Burst(n);
            if (DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .75f; Calm(); hittable = true; shedding = false; yield return .2f;
        }
        void Burst(int n) { foreach (var q in outer) if (q.sr.enabled && Goes(q, n)) fx.Scrap(q.sr, q.t.position.x > tr.position.x ? 1 : -1); fx.Bits(cx, BY, 40, n == 2 ? Husk : Mint, 560, -1.57f, TAU, .34f, 1.2f); fx.Fluff(cx, BY, 18, n == 2 ? Ember : Mint, 380); fx.Ring(cx, BY, 30, 300, .7f, Mint); Sfx(n == 2 ? "phase" : "crystalBreak", 1.3f); }
        protected override void OnDeath() { surface = "floor"; rotT = 0; spinning = skitter = false; tCurl = 0; Calm(); if (line != null) line.dead = true; line = null; tOpen = tJaw = 1; tF = new Vector2(20, 34); tB = new Vector2(30, 52); tCrouch = 1; airborne = aloft = false; vy = 0; g.cam.focusZoom = .75f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Burrwarden lets go", "It never learned how to hold a thing gently."); }

        protected override void Think(float dt)
        {
            for (int i = burrs.Count - 1; i >= 0; i--) { var s = burrs[i]; if (s.dead) { burrs.RemoveAt(i); continue; } bool ripe = s.stuck && s.o.art.EndsWith("hatch") && s.life < 1; s.tr.localRotation = Quaternion.Euler(0, 0, s.stuck ? s.x % 90 + (ripe ? Sin(age * 45) * 9 : 0) : age * 480); if (ripe && Rnd() < .2f) fx.Spark(s.cx, s.cy - 6, 1, Mint, 90, -1.57f, 1.2f); }
            if (phase > 2 && Rnd() < .22f) fx.Spark(cx + Rand(-30, 30), BY + Rand(-20, 20), 1, Mint, 60, -1.57f, 1, .11f, .7f); if (surface == "air" && Rnd() < .5f) fx.Bits(cx, BY, 1, Husk, 160);
        }
        public override void Step(float dt)
        {
            base.Step(dt); Frame(); if (mode is "intro" or "fight") { if (bead.m.b.x < gateL) { bead.m.b.x = gateL + 1; bead.m.vx = Max(0, bead.m.vx); } else if (bead.m.b.x + bead.m.b.w > gateR) { bead.m.b.x = gateR - bead.m.b.w - 1; bead.m.vx = Min(0, bead.m.vx); } } steady -= dt; noStagger = shedding || steady > 0; if (mode == "dying") { g.cam.focus = new Vector2(cx, Max(cy, GY - 260)); if (y < FloorTop) { vy += 2200 * dt; y += vy * dt; if (y >= FloorTop) { y = FloorTop; Sfx("slam", 1.4f, .8f); Shake(10); Squash(1.35f, .7f); Dirt(cx, GY, 20, 320); } } } float k = U.Damp(14, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref crouch, tCrouch); E(ref rear, tRear); E(ref lean, tLean); E(ref open, tOpen); E(ref jaw, tJaw); E(ref bristle, tBristle); curl = Mathf.MoveTowards(curl, tCurl, dt * 9); float ka = U.Damp(armRate, dt);
            Vector2 Arm(Vector2 v, Vector2 t, float side) { float ph = walkPh + (side > 0 ? 0 : PI); if (t.y > 900) { t.x = Rest.x + side * 6 + (skitter ? Sin(ph) * 22 : Sin(age * 1.7f + side) * 1.5f); t.y = Plant(t.x, side) - (skitter ? Max(0, Cos(ph)) * 26 : 0); } return v + (t - v) * ka; } armF = Arm(armF, tF, 1); armB = Arm(armB, tB, -1);
            rot += Mathf.DeltaAngle(rot * DEG, rotT * DEG) / DEG * U.Damp(12, dt); if (skitter) walkPh += dt * 18; if (spinning) spin += dt * 24 * DEG * spinDir;
        }

        /// While it hangs from the roof the camera draws back to hold both of them.
        void Frame()
        {
            if (wide > 0 && mode == "fight") { float bx = bead.cx, hw = 32 * (g.cam.HalfW - 3); g.cam.focus = new Vector2(Clamp((bx + cx) / 2, bx - hw, bx + hw), wide > 1 ? GY - 262 : GY - 200); g.cam.focusZoom = wide > 1 ? 1.15f : 1; wasWide = true; } else if (wasWide) { wasWide = false; if (mode != "dying") g.cam.focus = null; }
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("rake", Rake, d < 260 ? 4 : .2f); yield return new Attack("volley", Volley, d > 200 ? 2.2f : 1); yield return new Attack("pounce", Pounce, 2.2f); yield return new Attack("stalk", Stalk, 2.4f, () => phase > 1); yield return new Attack("hookline", Hookline, d > 220 ? 2.6f : .6f, () => phase > 1);
            yield return new Attack("ricochet", Ricochet, 2.4f, () => phase > 2); yield return new Attack("seedstorm", Seedstorm, .8f, () => phase > 2); yield return new Attack("approach", Approach, d > 320 ? 1.2f : 0);
        }
        /// It never just walks: a short scuttle into range, then claws.
        IEnumerator Approach() { FacePlayer(); skitter = true; tLean = .5f; for (float t = 0; t < .6f && DistX() > 200 && !hitWall; t += 1 / 60f) { vx = facing * (300 + phase * 40); yield return null; } vx = 0; skitter = false; tLean = 0; if (DistX() < 280) Chain("rake"); }

        float Front(float W) => facing > 0 ? cx + 20 : cx - 20 - W;
        IEnumerator Rake()
        {   // low, high, and from phase 2 a held third: "wait for it"
            FacePlayer(); int f = facing; tCrouch = .8f; tLean = -.7f; tF = Cocked; tele = .5f; Sfx("rustle"); float x1 = Clamp(x + f * 46, L0, L1 - w) - x; Warn(Front(190) + x1, GY - 54, 190, 54, .5f); yield return .5f;
            armRate = 34; tF = Low; tLean = 1; tCrouch = 1; Sfx("slash", 1.2f); yield return Lunge(f, 46, .1f); Zone(Front(190), GY - 54, 190, 54, .12f); fx.Slash(cx + f * 125, GY - 26, f > 0 ? 0 : PI, 190, Mint, .2f); Dirt(cx + f * 150, GY, 8, 240, -1.57f + f * .4f, .8f); Shake(3); yield return .18f;
            FacePlayer(); f = facing; armRate = 18; tB = Overhead; tF = Rest; tRear = .7f; tLean = -.4f; tCrouch = 0; tele = .38f; x1 = Clamp(x + f * 34, L0, L1 - w) - x; Warn(Front(150) + x1, GY - 230, 150, 170, .38f); yield return .38f;
            armRate = 34; tB = High; tRear = .45f; tLean = .9f; Sfx("slash", 1.2f, 1.15f); yield return Lunge(f, 34, .08f); Zone(Front(150), GY - 230, 150, 170, .12f); fx.Slash(cx + f * 105, GY - 140, f > 0 ? -.5f : PI, 210, Mint, .2f); yield return .06f; tB = new Vector2(8, 40);
            if (phase > 1)
            {
                yield return .1f; FacePlayer(); f = facing; armRate = 14; tF = Overhead; tB = Overhead + new Vector2(14, 20); tRear = 1; tJaw = 1; tBristle = .7f; tLean = -.6f; tele = .75f; Warn(Front(220), GY - 90, 220, 90, .75f); yield return .75f;
                armRate = 38; tF = Slam; tB = Slam + new Vector2(6, -4); tRear = 0; tJaw = .2f; tBristle = 0; tCrouch = 1; tLean = 1.4f; yield return .05f; Sfx("slam", 1.2f); Shake(8); g.HitStop(.04f); g.cam.Kick(0, 4); Zone(Front(220), GY - 90, 220, 90, .14f); float X = Clamp(cx + f * 200, L0 + 14, L1 - 14); Dirt(X, GY, 12, 300); foreach (int s in new[] { -1, 1 }) Spine(X, GY - 10, s * 300, -380, 6, 1.4f, 1400);
            }
            else tF = Low;
            tOpen = 1; tJaw = .3f; yield return .75f - phase * .1f; Calm(); yield return .15f;   // claws stuck in the moss
        }
        Shot Spine(float X, float Y, float VX, float VY, float r, float life, float grav = 0) { var s = Fire(X, Y, VX, VY, new Opt { gravity = grav, art = "boss/mossmother.spine", r = r, life = life, tint = Color.white }); s.tr.localScale = Vector3.one * 1.7f; return s; }

        IEnumerator Volley()
        {   // burrs stick in the floor: pogo off them. In phase 3 they hatch unless broken
            FacePlayer(); if (DistX() < 300) { tCrouch = 1; yield return .2f; tCrouch = 0; tF = tB = Hang; airborne = aloft = true; yield return LeapTo(cx - facing * 180, 90, .4f); airborne = aloft = false; tF = Rest; Dirt(cx, GY, 6); }
            FacePlayer(); tB = Cocked; tRear = .6f; tLean = -.5f; tBristle = 1; tele = .45f; Sfx("rustle", 1.2f, 1.2f); int n = 2 + phase; const float G = 1100, T = .85f; float px = bead.cx; var xs = new List<float>(); for (int i = 0; i < n; i++) xs.Add(Clamp(px + (i - (n - 1) / 2f) * Rand(120, 150) + Rand(-20, 20), L0 + 40, L1 - 40)); foreach (var X in xs) WarnFloor(X - 26, 52, .45f + T, 22); yield return .45f;
            armRate = 34; tB = High; tRear = 0; tLean = .8f; tBristle = -.5f; Sfx("spit", 1.3f); bool hatch = phase > 2;
            foreach (var X in xs)
            {
                float sx = cx - facing * 10, sy = BY - 60; var v = ArcVel(sx, sy, X, GY - 12, T / speedMul, G); var o = new Opt { gravity = G, art = "boss/mossmother." + (hatch ? "hatch" : "burr"), r = 12, life = 4, stick = true, stickLife = hatch ? 2.8f : 3.2f, noScale = true, pogo = hatch ? "break" : "yes", tint = Color.white, onStick = b => { Dirt(b.cx, b.cy + 6, 4, 130); Sfx("clink", .6f, .7f); } };
                if (hatch) o.onDie = b => { if (b.stuck && b.life <= 0 && mode == "fight" && minions.Count < 3) { var e = Summon("mm_broodling", Mathf.FloorToInt(b.cx / 32), Mathf.FloorToInt((GY - 1) / 32)); if (e != null) { e.facing = bead.cx < b.cx ? -1 : 1; Sfx("burst", .7f, 1.3f); fx.Bits(b.cx, b.cy, 10, Mint, 260); } } };
                burrs.Add(Fire(sx, sy, v.x, v.y, o)); yield return .05f;
            }
            yield return .25f; tB = Rest; armRate = 16; tLean = tBristle = 0; tOpen = .6f; yield return .65f; tOpen = 0;
        }

        /// Scuttle to a wall and stop with its side against it.
        IEnumerator ToWall(int dir, float speed) { float wx = WallX(dir); facing = dir; skitter = true; tLean = .6f; for (float t = 0; t < 2.5f; t += 1 / 60f) { vx = dir * speed; if (hitWall || Abs((dir > 0 ? x + w : x) - wx) < 6) break; yield return null; } vx = 0; tLean = 0; }
        void OnWall(int dir) { noPhysics = aloft = true; surface = "wall"; rotT = dir < 0 ? PI / 2 : -PI / 2; facing = dir < 0 ? -1 : 1; Sfx("hang"); }
        Vector2 Landing(float x0, float y0, float X, float Y) { float fy = GY - h / 2 - 7, dy = Max(20, Min(Y, fy) - y0), k = (fy - y0) / dy; return new Vector2(Clamp(x0 + (X - x0) * k, L0 + w / 2 + 4, L1 - w / 2 - 4), fy); }
        IEnumerator Pounce()
        {   // up the far wall, aims down the line, launches along it
            float wl = WallX(-1), wr = WallX(1); int dir = bead.cx - wl > wr - bead.cx ? -1 : 1; if (Abs(bead.cx - (dir < 0 ? wl : wr)) > 760) dir = -dir;   // the far wall, unless nobody could see it from there
            float wx = dir < 0 ? wl : wr; wide = 1; yield return ToWall(dir, 520 + phase * 40); OnWall(dir); float X = wx - dir * (R + LEG), Y = GY - 230; yield return GlideTo(X - w / 2, Y - h / 2, .35f, "out"); noPhysics = true; skitter = false;
            tCrouch = 1; tJaw = .8f; tBristle = .8f; tele = .75f; Sfx("screech"); var aim = WarnLine(X, Y, X, Y, 60, .75f); var pad = WarnFloor(0, w + 20, .75f + .3f, 40); float tx = bead.cx, ty = bead.cy; for (float t = 0; t < .75f; t += F) { if (t < .5f) { tx = bead.cx; ty = bead.cy; } aim.b = Landing(X, Y, tx, ty); pad.box.x = aim.b.x - w / 2 - 10; yield return null; } var L = aim.b;
            tCrouch = tBristle = 0; armRate = 30; tF = High; tB = new Vector2(-70, -60); Sfx("leap", 1.4f); Dirt(wx, Y, 10, 260, dir > 0 ? PI : 0); surface = "air"; rotT = 0; facing = L.x > X ? 1 : -1; flip = -facing; curl = 2.2f; spinDir = facing; spinning = true; airborne = true; yield return GlideTo(L.x - w / 2, L.y - h / 2, Hypot(L.x - X, L.y - Y) / (1150 + phase * 80), "in"); spinning = false; Grounded(); pad.dead = true;
            wide = 0; Sfx("slam", 1.3f); Shake(9); g.cam.Kick(0, 5); Squash(1.3f, .74f); tF = tB = Slam; tCrouch = 1; tLean = 1; Zone(x - 10, GY - 40, w + 20, 40, .12f); foreach (int s in new[] { -1, 1 }) Dirt(cx + s * 50, GY, 8, 260, -1.57f + s * .8f, .7f); for (float t = 0; t < .22f; t += 1 / 60f) { vx = facing * 260 * (1 - t / .22f); if (Rnd() < .6f) Dirt(cx + facing * 60, GY, 1, 120); yield return null; } vx = 0;
            if (DistX() < 260 && Rnd() < (phase > 1 ? .85f : .5f)) { Calm(); yield return .15f; Chain("rake"); } else { tOpen = 1; tJaw = .4f; yield return .6f; } Calm();
        }

        IEnumerator Drop(float time)
        {   // lets go of the roof, turning over as it falls
            surface = "air"; airborne = true; rotT = 0; tCurl = 1; spinning = true; spinDir = facing; armRate = 30; yield return GlideTo(x, FloorTop, time, "in"); spinning = false; tCurl = 0; curl = .3f; Grounded(); g.cam.Kick(0, 6); g.HitStop(.05f); Squash(1.35f, .7f); foreach (int s in new[] { -1, 1 }) Dirt(cx + s * 60, GY, 12, 320, -1.57f + s * .6f, 1);
        }
        IEnumerator Stalk()
        {   // up and over: its shadow follows you, then it falls, and lies stuck
            int dir = cx < L0 + arena.w / 2 ? -1 : 1; float wx = WallX(dir), top = CeilY + R + LEG, X = wx - dir * (R + LEG); yield return ToWall(dir, 560); OnWall(dir); wide = 2; X = Clamp(X, L0 + w / 2 + 10, CeilMax()); yield return GlideTo(wx - dir * (R + LEG) - w / 2, top + 40 - h / 2, .45f); noPhysics = true; surface = "ceil"; rotT = PI; yield return GlideTo((dir < 0 ? X + 30 : X) - w / 2, top - h / 2, .22f, "out"); noPhysics = true;
            var shade = WarnFloor(cx - 80, 160, 9, 18); float T = 1.5f - phase * .1f; tJaw = .5f; var last = shade; for (float t = 0; t < T; t += 1 / 60f) { float want = Clamp(bead.cx, L0 + w / 2 + 10, CeilMax()), sp = (330 + phase * 30) * F; x += Clamp(want - cx, -sp, sp); if (Abs(want - cx) > 6) facing = want < cx ? 1 : -1; skitter = Abs(want - cx) > sp; shade.box.x = cx - 80; if (skitter && Rnd() < .15f) fx.Bits(cx, CeilY + 8, 1, Palette.Moss, 60, 1.57f, 1); yield return null; }
            skitter = false; shade.dead = true; float zx = x - 20; Warn(zx, GY - 60, w + 40, 60, .4f + .3f); tele = .4f; tCrouch = 1; tBristle = 1; Sfx("rustle", 1.4f); Dirt(cx, CeilY + 6, 10, 110, 1.57f, 1.4f); yield return .4f; yield return Drop(.3f);
            Sfx("slam", 1.5f, .9f); Shake(12, .4f); Zone(x - 20, GY - 60, w + 40, 60, .14f); foreach (int s in new[] { -1, 1 }) foreach (float v in new[] { 380f, 560f }) Spine(cx + s * 60, GY - 14, s * v, 0, 7, .55f + (phase > 2 ? .25f : 0)); tF = new Vector2(22, 40); tB = new Vector2(30, 60); tOpen = tCrouch = 1; tJaw = .5f; tBristle = 0; wide = 0; yield return .95f; Calm(); if (phase > 2 && Rnd() < .6f) Chain("volley"); yield return .2f;
        }

        IEnumerator Hookline()
        {   // a treble hook on a cord. If it catches you: reeled into the claws
            FacePlayer(); int f = facing; float Y = Clamp(bead.cy, GY - 150, GY - 20); tF = Cocked; tRear = .5f; tLean = -.6f; tele = .55f; Sfx("rustle"); float x0 = cx + f * 60, x1 = f > 0 ? L1 : L0; WarnLine(x0, Y, x1, Y, 34, .55f); yield return .55f;
            armRate = 36; float up = Mathf.InverseLerp(GY - 20, GY - 150, Y); tF = new Vector2(Lerp(14, -26, up), Lerp(12, -22, up)); tRear = 0; tLean = .9f; Sfx("whip", 1.4f); bool caught = false; line = Fire(x0, Y, f * 1300, 0, new Opt { art = "boss/mossmother.grapple", r = 12, life = .9f, ignoreWalls = true, pierce = true, tint = Color.white, onHit = _ => caught = true }); var ln = line; ln.tr.localScale = Vector3.one * 1.5f; for (float t = 0; t < .9f && !caught && !ln.dead; t += 1 / 60f) { if (ln.cx < L0 || ln.cx > L1) break; yield return null; }
            if (caught) { ln.dead = true; line = null; Sfx("hook", 1.4f); tF = Cocked; tLean = -.8f; g.HitStop(.05f); Yank(cx, 640, -200); yield return .25f; Calm(); Chain("rake"); yield break; }
            // missed: hand over hand, it hauls the cord back in
            tOpen = 1; tLean = -.3f; tF = new Vector2(24, 20); if (!ln.dead) { ln.harmful = false; ln.vx = 0; ln.life = 2; float X = ln.cx; Dirt(X, Y, 6, 200, f > 0 ? PI : 0); Sfx("clink"); for (float t = 0; t < .6f; t += F) { ln.x = Lerp(X, cx + f * 90, t / .6f * t / .6f) - ln.w / 2; tF.x = 24 + Sin(t * 26) * 14; yield return null; } ln.dead = true; yield return .3f; } else yield return .9f; line = null; Calm();
        }

        IEnumerator Ricochet()
        {   // rolled tight, down a path it has already shown you
            FacePlayer(); tCurl = 1; tele = .8f; Sfx("charge", 1.3f); spinning = true; spinDir = facing; wide = 2; Dirt(cx, GY, 8, 200, facing > 0 ? PI : 0, 1); var path = Path(); for (int i = 1; i < path.Count; i++) WarnLine(path[i - 1].x, path[i - 1].y, path[i].x, path[i].y, 70, .8f + i * .06f); yield return .8f;
            noPhysics = airborne = aloft = true; surface = "air"; Sfx("leap", 1.3f);
            for (int i = 1; i < path.Count; i++) { var a = path[i - 1]; var b = path[i]; yield return GlideTo(b.x - w / 2, b.y - h / 2, (b - a).magnitude / 980, "out"); noPhysics = true; Sfx("slam", 1.1f, 1 + i * .06f); Shake(7, .2f); spinDir = -spinDir; Dirt(b.x, b.y, 10, 250, 0, TAU); fx.Ring(b.x, b.y, 10, 110, .3f, Mint); if (i < path.Count - 1) for (int k = 0; k < 2; k++) Spine(b.x, b.y, Rand(-160, 160), Rand(-120, 60), 5, 1.2f, 1200); }
            Grounded(); spinning = false; tCurl = 0; Squash(1.3f, .75f); tOpen = tCrouch = 1; tJaw = .6f; tF = new Vector2(28, 52); tB = new Vector2(34, 70); wide = 0; yield return 1.1f; Calm();
        }
        List<Vector2> Path()
        {
            float r = R + 6, l = WallX(-1) + r, rt = WallX(1) - r, top = CeilY + r, bot = GY - h / 2 - 7, X = cx, Y = BY; float ux = DirTo() * Cos(.9f), uy = -Sin(.9f); var p = new List<Vector2> { new Vector2(X, Y) };
            for (int b = 0; b < 4; b++) { float tx = ux > 0 ? (rt - X) / ux : (l - X) / ux, ty = uy > 0 ? (bot - Y) / uy : (top - Y) / uy, t = Min(tx, ty); X += ux * t; Y += uy * t; p.Add(new Vector2(X, Y)); if (ty <= tx && uy > 0) break; if (tx < ty) ux = -ux; else uy = -uy; if (b == 2 && uy < 0) uy = -uy; } if (p[p.Count - 1].y < bot - 1) p.Add(new Vector2(p[p.Count - 1].x, bot)); return p;
        }

        IEnumerator Seedstorm()
        {   // from the roof: two rains of burrs with a gap to stand in, then it drops, spent
            FacePlayer(); tCurl = 1; tele = .5f; Sfx("charge"); spinning = true; wide = 2; spinDir = facing; yield return .4f; noPhysics = airborne = aloft = true; surface = "air"; float mid = Clamp(L0 + arena.w * .42f, L0 + w, CeilMax()), top = CeilY + R + LEG; Sfx("leap"); yield return GlideTo(mid - w / 2, top - h / 2, .6f); noPhysics = true; spinning = false; tCurl = 0; surface = "ceil"; rot = rotT = PI; Shake(6); Dirt(cx, CeilY + 6, 12, 200, 1.57f, 2); Sfx("screech", 1.3f); tJaw = 1; tF = tB = Hang;
            float lo = L0 + 30, hi = Min(L1, WallX(1)) - 30, gc = bead.cx;
            for (int q = 0; q < 2; q++)
            {
                const float gap = 130; gc = q == 0 ? gc + Rand(-200, 200) : gc + Pick(-1, 1) * Rand(160, 230); gc = Clamp(gc, lo + 80, hi - 80); if (q == 1 && Abs(gc - bead.cx) > 330) gc = bead.cx + Mathf.Sign(gc - bead.cx) * 260; var xs = new List<float>(); for (float X = lo; X < hi; X += 64) if (X + 22 < gc - gap / 2 || X - 22 > gc + gap / 2) xs.Add(X + Rand(-6, 6));
                tBristle = 1.4f; tele = 1.1f; tCrouch = 1; Shake(5, .9f); foreach (var X in xs) { float c = room.CeilingAbove(X, GY - 60); Warn(X - 20, c + 6, 40, GY - c - 6, 1.1f); } fx.Ring(gc, GY - 20, 60, 20, .9f, Mint); yield return 1.1f; tBristle = -.6f; tCrouch = 0; Sfx("burst", 1.3f); Shake(8); foreach (var X in xs) { var s = Fire(X, room.CeilingAbove(X, GY - 60) + 18, 0, 200, new Opt { gravity = 1400, art = "boss/mossmother.burr", r = 10, life = 2, tint = Color.white }); s.tr.localScale = Vector3.one * 1.4f; burrs.Add(s); } yield return .8f;
            }
            Warn(x - 10, GY - 44, w + 20, 44, .4f); tele = .4f; yield return .1f; yield return Drop(.35f); Sfx("slam", 1.4f, .85f); Shake(10, .4f); Zone(x - 6, GY - 40, w + 12, 40, .1f); tOpen = tCrouch = 1; tJaw = .6f; tF = new Vector2(20, 34); tB = new Vector2(30, 52); wide = 0; yield return 1.7f; Calm();
        }

        // ================================================================= the puppet
        class Bit { public Transform t; public SpriteRenderer sr; public int i; } readonly List<Bit> outer = new List<Bit>(), inner = new List<Bit>(), legs = new List<Bit>(), limbs = new List<Bit>(), all = new List<Bit>(); Transform head; readonly Dictionary<string, Bit> by = new Dictionary<string, Bit>(); static readonly string[] Head = { "horn1", "horn2", "maw", "jaw", "mask", "cr1", "cr2", "eyes.glow", "eye1", "eye2" };
        static readonly Vector2 Neck = new Vector2(-1.35f, 2.55f), Mid = new Vector2(0, 2.25f), HumpAt = new Vector2(.12f, 2.3f), SF = new Vector2(-.45f, 2.05f), SB = new Vector2(-.62f, 2.35f); const float LU = 1.98f, LF = 2.95f;
        void Bind()
        {
            if (rig == null) return; foreach (Transform t in rig.root) { string n = t.name.Substring(t.name.IndexOf('.') + 1); var q = new Bit { t = t, sr = t.GetComponent<SpriteRenderer>() }; all.Add(q); if (n[0] == 'q') { q.i = outer.Count; outer.Add(q); } else if (n[0] == 'e' && n.Length == 2) { q.i = inner.Count; inner.Add(q); } else if (n == "leg") legs.Add(q); else if (n is "upper" or "fore") limbs.Add(q); else by[n] = q; }
            head = Kit.Node("head", rig.root); foreach (var n in Head) by[n].t.SetParent(head, false); foreach (var i in new[] { 0, 1 }) { limbs[i].sr.color = new Color(.7f, .66f, .76f); legs[i].sr.color = new Color(.6f, .56f, .72f); }
        }
        static bool Goes(Bit q, int n) => n == 2 ? q.i % 2 == 1 : q.i % 2 == 0 && q.i % 3 != 0;
        Vector2 Dir(float a) => new Vector2(-Cos(a / DEG), -Sin(a / DEG));
        /// The blade angle that sets the claw's tip on the floor.
        float Plant(float a, float side) { float hy = (side > 0 ? SF.y : SB.y) - crouch * .2f + rear * .12f + Dir(a).y * LU; return Mathf.Asin(Clamp(hy / LF, .2f, .98f)) * DEG; }
        Vector2 Mask() => new Vector2(cx + facing * 80, BY - 24);
        Vector3 Claw() => limbs[3].t.TransformPoint(new Vector3(-2.95f, -.55f));
        protected override void Draw(float dt)
        {
            if (rig == null || head == null) return; bool ball = curl > .55f, seen = mode != "dormant"; float t = age; flip = Mathf.MoveTowards(flip, -facing, dt * 12); float fl = Mathf.Abs(flip) < .25f ? .25f * (flip < 0 ? -1 : 1) : flip;
            // the whole of it turns about its middle; walls and roof are just other floors
            var turnBy = Quaternion.Euler(0, 0, -rot * DEG); float drop = surface == "floor" && !airborne ? 0 : (cy - y - h + 72) / 32; Vector2 mid = new Vector2(0, (y + h - (drop == 0 ? y + h / 2 - 7 : cy)) / 32); rig.root.localScale = new Vector3(fl, 1, 1); rig.root.localRotation = turnBy; rig.root.localPosition = (Vector3)mid - turnBy * new Vector3(Mid.x * fl, Mid.y);
            foreach (var q in all) q.sr.enabled = !ball; foreach (var n in new[] { "ball", "ball2", "tuck" }) by[n].sr.enabled = ball; by[husk > 0 ? "ball" : "ball2"].sr.enabled = false; var B = by[husk > 0 ? "ball2" : "ball"]; float br = Sin(t * 2.2f) * .015f, pop = ball ? .9f + Mathf.Clamp01((curl - .55f) * 3) * .1f : 1; B.t.localScale = new Vector3(pop + br, pop - br, 1) * .92f; B.t.localRotation = Quaternion.Euler(0, 0, spin * (fl > 0 ? 1 : 1) * -1 * fl); var T = by["tuck"].t; T.localScale = Vector3.one * .8f * pop; T.localRotation = B.t.localRotation; T.localPosition = B.t.localPosition + B.t.localRotation * new Vector3(-.5f, -.1f);
            float shake = tele > 0 ? Sin(t * 45) : 0, dy = -crouch * .2f + rear * .12f - (mode == "dying" ? .25f : 0), dx = -lean * .3f; var hump = new Vector3(dx, dy); var hr = Quaternion.Euler(0, 0, lean * 5 - rear * 9 + crouch * 2);
            foreach (var n in new[] { "hump", "raw", "split", "heart", "heart.glow" }) { var q = by[n]; q.t.localPosition = (Vector3)HumpAt + hump + hr * (q.t.localPosition - (Vector3)HumpAt); q.t.localRotation = hr; } by["hump"].t.localScale = by["raw"].t.localScale = new Vector3(1 + br + crouch * .05f, 1 - br - crouch * .06f + rear * .03f, 1); by["hump"].sr.enabled = !ball && husk == 0; by["raw"].sr.enabled = !ball && husk > 0; foreach (var n in new[] { "split", "heart", "heart.glow" }) by[n].sr.enabled = !ball && husk > 1;
            void Quill(Bit q, float s) { var p = q.t.localPosition - (Vector3)HumpAt; float a = q.t.localRotation.eulerAngles.z; a = Mathf.DeltaAngle(0, a); a = a * (1 - bristle * .12f) + bristle * 8 + Sin(t * 1.8f + q.i * 1.3f) * 2.2f + shake * Sin(q.i * 2.4f) * 2.5f + (surface != "floor" ? Sin(t * 14 + q.i) * 3 : 0) + (open > .5f ? -7 * open : 0); q.t.localPosition = (Vector3)HumpAt + hump + hr * p * (1 + bristle * .05f); q.t.localRotation = hr * Quaternion.Euler(0, 0, a); q.t.localScale = Vector3.one * s * (1 + bristle * .12f); }
            foreach (var q in outer) { Quill(q, husk > 0 ? .92f : 1); if (husk > 0 && Goes(q, 2) || husk > 1 && Goes(q, 3)) q.sr.enabled = false; } foreach (var q in inner) { Quill(q, 1 + (husk > 1 ? .1f : 0)); if (husk == 0) q.sr.enabled = false; }
            foreach (var q in legs) { q.t.localPosition += new Vector3(dx * .4f, 0); q.t.localScale = new Vector3(1, 1 - crouch * .08f, 1); if (aloft && surface == "air") q.t.localRotation *= Quaternion.Euler(0, 0, 26 + Sin(t * 20 + q.t.localPosition.x) * 8); }
            // arms: shoulder, then blade
            void Arm(int i, Vector2 s, Vector2 a) { var S0 = (Vector3)s + hump; if (surface == "floor" && !airborne) { float hy = S0.y + Dir(a.x).y * LU + .06f; if (Sin(a.y / DEG) * LF > hy) { float q = Mathf.Asin(Clamp(hy / LF, -.2f, 1)) * DEG; a.y = a.y > 90 ? 180 - q : q; } } limbs[i].t.localPosition = S0; limbs[i].t.localRotation = Quaternion.Euler(0, 0, a.x); limbs[i + 1].t.localPosition = S0 + (Vector3)(Dir(a.x) * LU * .98f); limbs[i + 1].t.localRotation = Quaternion.Euler(0, 0, a.y - 10); } Arm(0, SB, armB); Arm(2, SF, armF);
            // head
            float look2 = seen && !stunned && surface == "floor" ? Clamp((BY - 20 - bead.cy) / 160, -.7f, .7f) : 0; headUp = Lerp(headUp, look2, U.Damp(6, dt)); float nod = 6 - rear * 24 + crouch * 5 + open * 13 + (stunned ? Sin(t * 5) * 5 : Sin(t * 1.7f) * 1.5f) - headUp * 9 + lean * 4 + (mode == "dying" ? 14 : 0) + shake * .6f;
            head.localPosition = (Vector3)Neck + hump * 1.35f + new Vector3(rear * .1f - lean * .12f, rear * .22f - open * .22f); head.localRotation = Quaternion.Euler(0, 0, nod); foreach (var n in Head) by[n].t.localPosition -= (Vector3)Neck; by["jaw"].t.localRotation = Quaternion.Euler(0, 0, -5 + jaw * 36 + (jaw > .7f ? Sin(t * 38) * 2 : 0)); by["maw"].sr.enabled &= jaw > .05f; by["maw"].t.localScale = new Vector3(.9f, .25f + jaw * .75f, 1);
            by["cr1"].sr.enabled &= husk > 0; by["cr2"].sr.enabled &= husk > 1; hotEye = Lerp(hotEye, !seen || rig.shut ? 0 : open > .5f ? .15f : tele > 0 ? 1 : .35f, U.Damp(12, dt)); by["eyes.glow"].sr.color = Color.white.A(Mathf.Clamp01(hotEye)); foreach (var n in new[] { "eye1", "eye2" }) if (tele > 0 && !stunned) by[n].t.localScale *= 1.2f; if (ember) ember.intensity = husk > 1 ? .55f + Sin(t * 6) * .15f : .0f;
            rig.walk = walkPh; rig.going = skitter ? 1 : 0;
            // the cord from claw to hook, and thistledown round a dizzy head
            bool cord = line != null && !line.dead; rope.enabled = cord; if (cord) { var a = Claw(); var b = U.W(line.cx, line.cy); for (int i = 0; i < 12; i++) { float u = i / 11f; rope.SetPosition(i, Vector3.Lerp(a, b, u) + new Vector3(0, Sin(u * PI) * Sin(t * 30 + u * 8) * .16f)); } }
            bool dizzy = mode == "fight" && (stunned || tOpen > .9f); for (int i = 0; i < 3; i++) { down[i].enabled = dizzy; if (!dizzy) continue; float a = t * 4 + i * TAU / 3; down[i].transform.position = head.position + new Vector3(-facing * -.4f + Cos(a) * 1.15f, 1.75f + Sin(a) * .25f); down[i].transform.localScale = Vector3.one * (.62f + Sin(a) * -.12f); down[i].sortingOrder = Art.Actor + (Sin(a) > 0 ? 0 : 5); }
        }
    }
}
