using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// The Burrwarden, who clings to everything: walls, roof, and you. A gaunt thing on stilts under a cloak of quills, which lies flat or stands up with its temper.
    /// P1 rake, volley, pounce. P2 sheds its husk: roof stalk, hookline, a held third claw. P3 the heart-seed shows: ricochet, seedstorm, hatching burrs.
    [BossId("mossmother")]
    public class MossMother : Boss
    {
        const float R = 50, LEG = 22, DEG = Mathf.Rad2Deg; static readonly Color Husk = new Color(.43f, .3f, .22f), Mint = new Color(.62f, .91f, .8f), Ember = new Color(.86f, .45f, .2f);
        // pose: an arm is (angle from the shoulder, reach, turn of the claws): 0 = straight ahead, 90 = down, minus = up; reach 3.9 is a straight arm. The mane lies down (0) or stands up (1)
        static readonly Vector3 Rest = new Vector3(0, 999), Cocked = new Vector3(-138, 3.1f, -40), Overhead = new Vector3(-104, 3.5f, -30), Low = new Vector3(33, 3.95f, -12), High = new Vector3(-34, 3.95f, 8), Slam = new Vector3(34, 3.9f, 4), Hang = new Vector3(48, 2.7f, 20), Tuckd = new Vector3(66, 1.5f, 80), Flick = new Vector3(20, 3.6f, 10);
        Vector3 armF = new Vector3(60, 3, 0), armB = new Vector3(60, 3, 0), tF = Rest, tB = Rest, then; float crouch, tCrouch, rear, tRear, lean, tLean, open, tOpen, jaw, tJaw, bristle, tBristle, curl = 1, tCurl = 1, dive, tDive, armRate = 16, flick;
        bool shedding; float steady, rot, rotT, walkPh, spin, flip = 1, hotEye, nod, mane; bool skitter, spinning, aloft, wasWide; int wide; readonly List<SpriteRenderer> under = new List<SpriteRenderer>(); string surface = "floor"; int spinDir = 1, husk; float? ceil; Shot line; readonly List<Shot> burrs = new List<Shot>();
        readonly LineRenderer rope; readonly SpriteRenderer[] down = new SpriteRenderer[3]; readonly Light2D ember;

        public MossMother(Game g, Marker m) : base(g, m, new BossCfg { id = "mossmother", music = "boss_mossmother", w = 150, h = 130, glints = 90, introTime = 2.6f, stagger = 46, staggerWindow = 2.4f, staggerTime = 1.5f, warn = new Color(.78f, 1, .92f) })
        {
            DB.Minion("{\"id\":\"mm_broodling\",\"name\":\"Burrling\",\"hp\":8,\"dmg\":1,\"size\":[28,18],\"behavior\":\"crawler\",\"params\":{\"speed\":80,\"noLedge\":true},\"journal\":\"A Burrwarden seed left too long in warm moss. It hatches already hungry for something to cling to.\",\"kills\":10}");
            if (dead) return; faceTurns = false; flip = -facing; var tex = Art.Tex("boss/mossmother.rope"); if (tex) tex.wrapMode = TextureWrapMode.Repeat; rope = Art.Thread(g.actors, .13f, Art.Actor + 7); rope.sharedMaterial = Art.TexMat("boss/mossmother.rope"); rope.positionCount = 12; rope.enabled = false;
            for (int i = 0; i < 3; i++) { down[i] = Art.Put(g.actors, "boss/mossmother.down", Art.Actor + 5); down[i].enabled = false; } trigger = new Box(cx - 400, arena.y, 800, arena.h); ember = Art.Lamp(tr, new Color(.5f, 1, .84f), 0, 7, new Vector2(0, 2)); Bind();
        }
        public override void Gone() { if (wasWide) g.cam.focus = null; if (rope) Kit.Kill(rope.gameObject); foreach (var u in under) if (u) Kit.Kill(u.gameObject); foreach (var d in down) if (d) Kit.Kill(d.gameObject); }

        // ================================================================= where it is
        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float F => speedMul / 60; float FloorTop => GY - h; float BY => surface == "floor" && !airborne ? y + h - 100 : cy;
        /// Clinging to a wall or falling, the box is a circle about its middle; on the floor it stands on its box.
        float CeilY { get { if (ceil == null) ceil = room.CeilingAbove(L0 + 160, GY - 40); return ceil.Value; } }
        float WallX(int dir) { float X = cx, Y = GY - 150; while (X > 0 && X < room.PxW && !room.Blocked(X - 1, Y, 2, 2)) X += dir * 4; return Mathf.Round(X / 32) * 32; }
        float CeilMax() { float Y = CeilY + 4, X = L0 + 160; while (X < L1 - 10 && room.Blocked(X, Y - 8, 2, 2)) X += 8; return Min(X - w / 2 - 20, L1 - w / 2 - 10); }
        bool Ball => spinning; float Mid0 => surface == "floor" && !airborne ? y + h / 2 - 7 : cy;
        void Dirt(float X, float Y, int n, float sp = 230, float ang = -1.57f, float spread = 2.2f) { fx.Dust(X, Y, n, look.dust, sp, ang, spread, .7f); fx.Bits(X, Y, n, Husk, sp * 1.3f, ang, spread, .17f, .6f); }
        /// The gate at the door is only three tiles tall: nobody gets over it while this lasts, and the floor ends there.
        float gateL = 0, gateR = 1e6f; void Gates() { gateL = 0; gateR = 1e6f; foreach (var d in room.dyn) if (!d.oneway && d.box.h > 60 && d.box.y + d.box.h > GY - 8) { if (d.box.x < room.PxW * .2f) gateL = d.box.x + d.box.w; else if (d.box.x > room.PxW * .8f) gateR = d.box.x; } }
        IEnumerator Tumble()
        {
            if (y > FloorTop - 4) { Grounded(); yield break; } float x0 = x, y0 = y, x1 = Clamp(x, Max(WallX(-1), gateL) + 4, Min(WallX(1), gateR) - w - 4), T = .2f + (FloorTop - y0) / 1600; noPhysics = true; surface = "air"; tDive = -.6f; tF = new Vector3(-60, 3.4f, -20); tB = new Vector3(-120, 3.2f, -20); for (float t = 0; t < T; t += 1 / 60f) { float k = t / T; x = x0 + (x1 - x0) * k; y = y0 + (FloorTop - y0) * k * k; yield return null; }
            x = x1; tDive = 0; Grounded(); Sfx("slam", 1.2f); Shake(8); Squash(1.3f, .72f); Dirt(cx, GY, 12, 280);
        }
        void Calm() { tCrouch = tRear = tLean = tOpen = tJaw = tBristle = tDive = 0; tF = tB = Rest; armRate = 16; flick = 0; }
        /// One claw flicks out and marks the cloth, then draws back.
        void Mark(Vector3 to) { armRate = 30; tF = Flick; then = to; flick = .1f; var c = Claw(); fx.Dust(c.x * 32, -c.y * 32, 3, Palette.Bone, 90); }
        void Grounded() { noPhysics = airborne = aloft = false; surface = "floor"; rot = rotT = 0; y = FloorTop; vy = 0; }

        protected override void Idle(float dt) { tCurl = curl = 1; } protected override void OnStart()
        {
            FacePlayer(); flip = -facing; Gates(); if (under.Count > 0) return;   // the camera will draw back further than the backdrop was made for: a bigger sky, and the near hills mirrored below themselves
            foreach (var q in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (q.name.EndsWith("/sky")) q.transform.localScale = Vector3.one * 1.75f; else if (q.name.EndsWith("/near")) { var u = Art.Put(q.transform.parent, q.name, Art.Near, q.transform.localPosition, q.transform.localScale.x, 0, false); u.flipY = true; u.color = q.color; under.Add(u); }
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; if (t < .35f) { spin = Sin(t * 50) * 3; return; }
            if (At(.35f) || t < .38f && tCurl > 0) { tCurl = 0; spin = 0; Sfx("rustle", 1.5f, .8f); Dirt(cx, GY, 14); fx.Bits(cx, cy, 18, Husk, 380); Squash(1.12f, .9f); tF = tB = Tuckd; } if (At(.62f)) { tF = tB = Rest; Sfx("land"); }
            if (At(1)) { Sfx("screech", 1.3f, .8f); Shake(9, .9f); g.cam.Punch(1); tRear = tJaw = 1; tBristle = 1.15f; tF = new Vector3(26, 3.7f, -34); tB = new Vector3(-72, 3.6f, -14); fx.Ring(cx, BY, 30, 340, .7f, Mint); } if (t > 1 && t < 1.9f && Rnd() < .5f) { var p = Mask(); fx.Spark(p.x, p.y, 1, Mint, 300, facing > 0 ? 0 : PI, 1.6f); }
            if (At(2)) { Calm(); Sfx("slam", .7f); Shake(4); Dirt(cx + facing * 100, GY, 8); }
        }
        protected override void OnInterrupt()
        {   // knocked loose from wherever it was clinging
            surface = "floor"; rotT = 0; spinning = skitter = aloft = false; wide = 0; tCurl = 0; Calm(); tele = 0; if (line != null) { line.dead = true; line = null; } foreach (var e in g.ents) if (e is Shot s && s.o.Area && !s.friendly) s.dead = true;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.5f); g.SlowMo(.3f, .35f); Shake(8); fx.Bits(cx, BY, 22, Husk, 460); Squash(1.25f, .78f); tJaw = .7f; yield return Tumble(); tF = new Vector3(40, 3.6f, -10); tB = new Vector3(62, 3.2f, 0); tOpen = tCrouch = 1; tBristle = -.3f;
            yield return cfg.staggerTime; stunned = false; steady = 5; Calm(); yield return .25f;
        }
        protected override void OnPhase(int n) { speedMul *= 1.07f; Interrupt(Shed(n)); if (n == 3) Chain("seedstorm"); }
        IEnumerator Shed(int n)
        {
            shedding = true; yield return Tumble(); hittable = false; tCrouch = 1; tBristle = -.4f; tF = tB = Tuckd; Sfx("charge"); tele = .8f; Shake(4, .5f); yield return .4f;
            tCrouch = 0; tRear = tJaw = 1; tBristle = 1.3f; tF = new Vector3(26, 3.7f, -34); tB = new Vector3(-72, 3.6f, -14); Sfx("bossRoar", 1.4f, n == 3 ? .85f : 1); Shake(11, .9f); g.SlowMo(.25f, .45f); g.cam.Punch(1); yield return .12f; husk = n - 1; Burst(n);
            if (DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .75f; Calm(); hittable = true; shedding = false; yield return .2f;
        }
        void Burst(int n) { foreach (var q in quills) if (q.sr.enabled && q.kind < 2 && Goes(q, n)) fx.Scrap(q.sr, q.t.position.x > tr.position.x ? 1 : -1); fx.Bits(cx, BY, 40, n == 2 ? Husk : Mint, 560, -1.57f, TAU, .34f, 1.2f); fx.Fluff(cx, BY, 18, n == 2 ? Ember : Mint, 380); fx.Ring(cx, BY, 30, 300, .7f, Mint); Sfx(n == 2 ? "phase" : "crystalBreak", 1.3f); }
        protected override void OnDeath() { surface = "floor"; rotT = 0; spinning = skitter = false; tCurl = 0; Calm(); if (line != null) line.dead = true; line = null; tOpen = tJaw = 1; tF = new Vector3(38, 3.7f, -10); tB = new Vector3(70, 3, 0); tCrouch = 1.5f; tBristle = -.2f; airborne = aloft = false; vy = 0; g.cam.focusZoom = .75f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Burrwarden lets go", "Half the moss comes away with it."); }

        protected override void Think(float dt)
        {
            for (int i = burrs.Count - 1; i >= 0; i--) { var s = burrs[i]; if (s.dead) { burrs.RemoveAt(i); continue; } bool ripe = s.stuck && s.o.art.EndsWith("hatch") && s.life < 1; s.tr.localRotation = Quaternion.Euler(0, 0, s.stuck ? s.x % 90 + (ripe ? Sin(age * 45) * 9 : 0) : age * 480); if (ripe && Rnd() < .2f) fx.Spark(s.cx, s.cy - 6, 1, Mint, 90, -1.57f, 1.2f); }
            if (phase > 2 && Rnd() < .22f) fx.Spark(cx + Rand(-30, 30), BY + Rand(-20, 20), 1, Mint, 60, -1.57f, 1, .11f, .7f); if (surface == "air" && dive > .4f && tDive > 0) foreach (var q in new[] { near, far }) { hits.AddRange(Bar(q[1], 0, -.3f, 0, -1.9f, 6)); hits.AddRange(Bar(q[2], 0, -.2f, -.1f, -.9f, 7)); } if (surface == "air" && Rnd() < .5f) fx.Bits(cx, BY, 1, Husk, 160);
        }
        public override void Step(float dt)
        {
            base.Step(dt); Frame(); if (mode is "intro" or "fight") { if (bead.m.b.x < gateL) { bead.m.b.x = gateL + 1; bead.m.vx = Max(0, bead.m.vx); } else if (bead.m.b.x + bead.m.b.w > gateR) { bead.m.b.x = gateR - bead.m.b.w - 1; bead.m.vx = Min(0, bead.m.vx); } } steady -= dt; noStagger = shedding || steady > 0; if (mode == "dying") { g.cam.focus = new Vector2(cx, Max(cy, GY - 260)); if (y < FloorTop) { vy += 2200 * dt; y += vy * dt; if (y >= FloorTop) { y = FloorTop; Sfx("slam", 1.4f, .8f); Shake(10); Squash(1.35f, .7f); Dirt(cx, GY, 20, 320); } } } float k = U.Damp(14, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref crouch, tCrouch); E(ref rear, tRear); E(ref lean, tLean); E(ref open, tOpen); E(ref jaw, tJaw); E(ref bristle, tBristle); E(ref dive, tDive); if (flick > 0 && (flick -= dt) <= 0) tF = then; curl = Mathf.MoveTowards(curl, tCurl, dt * 9); float ka = U.Damp(armRate, dt);
            Vector3 Arm(Vector3 v, Vector3 t, float side) { if (t.y > 900) t = Planted(side); return new Vector3(v.x + (t.x - v.x) * ka, v.y + (t.y - v.y) * ka, v.z + (t.z - v.z) * ka); } armF = Arm(armF, tF, 1); armB = Arm(armB, tB, -1);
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
            FacePlayer(); int f = facing; tCrouch = .7f; tLean = -.7f; tBristle = .35f; Mark(Cocked); tele = .5f; Sfx("rustle"); float x1 = Clamp(x + f * 46, L0, L1 - w) - x; Warn(Front(190) + x1, GY - 54, 190, 54, .5f); yield return .5f;
            armRate = 60; tF = Low; tLean = 1.1f; tCrouch = 1; tBristle = -.1f; Sfx("slash", 1.2f); yield return Lunge(f, 46, .1f); Zone(Front(190), GY - 54, 190, 54, .12f); fx.Slash(cx + f * 125, GY - 26, f > 0 ? 0 : PI, 190, Mint, .2f); Dirt(cx + f * 150, GY, 8, 240, -1.57f + f * .4f, .8f); Shake(3); yield return .18f;
            FacePlayer(); f = facing; armRate = 18; tB = Overhead; tF = Rest; tRear = .55f; tLean = -.4f; tCrouch = 0; tBristle = .5f; tele = .38f; x1 = Clamp(x + f * 34, L0, L1 - w) - x; Warn(Front(150) + x1, GY - 230, 150, 170, .38f); yield return .38f;
            armRate = 60; tB = High; tRear = .35f; tLean = .9f; tBristle = 0; Sfx("slash", 1.2f, 1.15f); yield return Lunge(f, 34, .08f); Zone(Front(150), GY - 230, 150, 170, .12f); fx.Slash(cx + f * 105, GY - 140, f > 0 ? -.5f : PI, 210, Mint, .2f); yield return .1f; tB = Rest;
            if (phase > 1)
            {
                yield return .1f; FacePlayer(); f = facing; armRate = 14; tF = Overhead; tB = Overhead + new Vector3(26, .2f, 10); tRear = 1; tJaw = 1; tBristle = 1.1f; tLean = -.6f; tele = .75f; Warn(Front(220), GY - 90, 220, 90, .75f); yield return .75f;
                armRate = 60; tF = Slam; tB = Slam + new Vector3(9, 0, 0); tRear = 0; tJaw = .2f; tBristle = 0; tCrouch = 1; tLean = 1.4f; yield return .05f; Sfx("slam", 1.2f); Shake(8); g.HitStop(.04f); g.cam.Kick(0, 4); Zone(Front(220), GY - 90, 220, 90, .14f); float X = Clamp(cx + f * 200, L0 + 14, L1 - 14); Dirt(X, GY, 12, 300); foreach (int s in new[] { -1, 1 }) Spine(X, GY - 10, s * 300, -380, 6, 1.4f, 1400);
            }
            else tF = Low;
            tOpen = 1; tJaw = .3f; yield return .75f - phase * .1f; Calm(); yield return .15f;   // claws stuck in the moss
        }
        Shot Spine(float X, float Y, float VX, float VY, float r, float life, float grav = 0) { var s = Fire(X, Y, VX, VY, new Opt { gravity = grav, art = "boss/mossmother.spine", r = r, life = life, tint = Color.white }); s.tr.localScale = Vector3.one * 1.7f; return s; }

        IEnumerator Volley()
        {   // burrs stick in the floor: pogo off them. In phase 3 they hatch unless broken
            FacePlayer(); if (DistX() < 300) { tCrouch = 1; yield return .2f; tCrouch = 0; tF = tB = Hang; tDive = -.4f; airborne = aloft = true; yield return LeapTo(cx - facing * 180, 90, .4f); airborne = aloft = false; tDive = 0; tF = tB = Rest; Dirt(cx, GY, 6); }
            FacePlayer(); Mark(Rest); tRear = .7f; tLean = -.6f; tBristle = 1.25f; tJaw = .5f; tele = .45f; Sfx("rustle", 1.2f, 1.2f); int n = 2 + phase; const float G = 1100, T = .85f; float px = bead.cx; var xs = new List<float>(); for (int i = 0; i < n; i++) xs.Add(Clamp(px + (i - (n - 1) / 2f) * Rand(120, 150) + Rand(-20, 20), L0 + 40, L1 - 40)); foreach (var X in xs) WarnFloor(X - 26, 52, .45f + T, 22); yield return .45f;
            armRate = 60; tRear = -.1f; tLean = 1.1f; tCrouch = .7f; tBristle = -.3f; tJaw = 0; Sfx("spit", 1.3f); bool hatch = phase > 2;
            foreach (var X in xs)
            {
                float sx = cx - facing * 10, sy = BY - 80; var v = ArcVel(sx, sy, X, GY - 12, T / speedMul, G); var o = new Opt { gravity = G, art = "boss/mossmother." + (hatch ? "hatch" : "burr"), r = 12, life = 4, stick = true, stickLife = hatch ? 2.8f : 3.2f, noScale = true, pogo = hatch ? "break" : "yes", tint = Color.white, onStick = b => { Dirt(b.cx, b.cy + 6, 4, 130); Sfx("clink", .6f, .7f); } };
                if (hatch) o.onDie = b => { if (b.stuck && b.life <= 0 && mode == "fight" && minions.Count < 3) { var e = Summon("mm_broodling", Mathf.FloorToInt(b.cx / 32), Mathf.FloorToInt((GY - 1) / 32)); if (e != null) { e.facing = bead.cx < b.cx ? -1 : 1; Sfx("burst", .7f, 1.3f); fx.Bits(b.cx, b.cy, 10, Mint, 260); } } };
                burrs.Add(Fire(sx, sy, v.x, v.y, o)); yield return .05f;
            }
            yield return .25f; armRate = 16; tLean = tBristle = 0; tOpen = .6f; yield return .65f; tOpen = 0;
        }

        /// Scuttle to a wall and stop with its side against it.
        IEnumerator ToWall(int dir, float speed) { float wx = WallX(dir); facing = dir; skitter = true; tLean = .6f; for (float t = 0; t < 2.5f; t += 1 / 60f) { vx = dir * speed; if (hitWall || Abs((dir > 0 ? x + w : x) - wx) < 6) break; yield return null; } vx = 0; tLean = 0; }
        void OnWall(int dir) { noPhysics = aloft = true; surface = "wall"; rotT = dir < 0 ? PI / 2 : -PI / 2; facing = dir < 0 ? -1 : 1; Sfx("hang"); }
        Vector2 Landing(float x0, float y0, float X, float Y) { float fy = GY - h / 2 - 7, dy = Max(20, Min(Y, fy) - y0), k = (fy - y0) / dy; return new Vector2(Clamp(x0 + (X - x0) * k, L0 + w / 2 + 4, L1 - w / 2 - 4), fy); }
        IEnumerator Pounce()
        {   // up the far wall, aims down the line, launches along it
            float wl = WallX(-1), wr = WallX(1); int dir = bead.cx - wl > wr - bead.cx ? -1 : 1; if (Abs(bead.cx - (dir < 0 ? wl : wr)) > 760) dir = -dir;   // the far wall, unless nobody could see it from there
            float wx = dir < 0 ? wl : wr; wide = 1; yield return ToWall(dir, 520 + phase * 40); OnWall(dir); float X = wx - dir * (R + LEG), Y = GY - 230; yield return GlideTo(X - w / 2, Y - h / 2, .35f, "out"); noPhysics = true; skitter = false; facing = -facing;   // turns to hang head down
            tCrouch = 1; tJaw = .8f; tBristle = .8f; tele = .75f; Sfx("screech"); var aim = WarnLine(X, Y, X, Y, 60, .75f); var pad = WarnFloor(0, w + 20, .75f + .3f, 40); float tx = bead.cx, ty = bead.cy; for (float t = 0; t < .75f; t += F) { if (t < .5f) { tx = bead.cx; ty = bead.cy; } aim.b = Landing(X, Y, tx, ty); pad.box.x = aim.b.x - w / 2 - 10; yield return null; } var L = aim.b;
            tCrouch = tBristle = 0; armRate = 30; tF = new Vector3(4, 3.9f, 0); tB = new Vector3(-14, 3.9f, 0); tDive = 1; Sfx("leap", 1.4f); Dirt(wx, Y, 10, 260, dir > 0 ? PI : 0); surface = "air"; facing = L.x > X ? 1 : -1; rotT = facing * Atan2(L.y - Y, Abs(L.x - X)); airborne = true; yield return GlideTo(L.x - w / 2, L.y - h / 2, Hypot(L.x - X, L.y - Y) / (1150 + phase * 80), "in"); tDive = 0; Grounded(); pad.dead = true;
            wide = 0; Sfx("slam", 1.3f); Shake(9); g.cam.Kick(0, 5); Squash(1.3f, .74f); tF = Slam; tB = Slam + new Vector3(10, 0, 0); tCrouch = 1; tLean = .8f; tBristle = .6f; Zone(x - 10, GY - 40, w + 20, 40, .12f); foreach (int s in new[] { -1, 1 }) Dirt(cx + s * 50, GY, 8, 260, -1.57f + s * .8f, .7f); for (float t = 0; t < .22f; t += 1 / 60f) { vx = facing * 260 * (1 - t / .22f); if (Rnd() < .6f) Dirt(cx + facing * 60, GY, 1, 120); yield return null; } vx = 0;
            if (DistX() < 260 && Rnd() < (phase > 1 ? .85f : .5f)) { Calm(); yield return .15f; Chain("rake"); } else { tOpen = 1; tJaw = .4f; yield return .6f; } Calm();
        }

        IEnumerator Drop(float time)
        {   // lets go of the roof, turning over as it falls
            surface = "air"; airborne = true; rotT = 0; spinning = false; armRate = 30; tBristle = 1; tDive = -.6f; tF = Hang; tB = new Vector3(20, 3.4f, 10); yield return GlideTo(x, FloorTop, time, "in"); tDive = 0; tCurl = 0; Grounded(); g.cam.Kick(0, 6); g.HitStop(.05f); Squash(1.35f, .7f); foreach (int s in new[] { -1, 1 }) Dirt(cx + s * 60, GY, 12, 320, -1.57f + s * .6f, 1);
        }
        IEnumerator Stalk()
        {   // up and over: its shadow follows you, then it falls, and lies stuck
            int dir = cx < L0 + arena.w / 2 ? -1 : 1; float wx = WallX(dir), top = CeilY + R + LEG, X = wx - dir * (R + LEG); yield return ToWall(dir, 560); OnWall(dir); wide = 2; X = Clamp(X, L0 + w / 2 + 10, CeilMax()); yield return GlideTo(wx - dir * (R + LEG) - w / 2, top + 40 - h / 2, .45f); noPhysics = true; surface = "ceil"; rotT = PI; yield return GlideTo((dir < 0 ? X + 30 : X) - w / 2, top - h / 2, .22f, "out"); noPhysics = true;
            var shade = WarnFloor(cx - 80, 160, 9, 18); float T = 1.5f - phase * .1f; tJaw = .5f; var last = shade; for (float t = 0; t < T; t += 1 / 60f) { float want = Clamp(bead.cx, L0 + w / 2 + 10, CeilMax()), sp = (330 + phase * 30) * F; x += Clamp(want - cx, -sp, sp); if (Abs(want - cx) > 6) facing = want < cx ? 1 : -1; skitter = Abs(want - cx) > sp; shade.box.x = cx - 80; if (skitter && Rnd() < .15f) fx.Bits(cx, CeilY + 8, 1, Palette.Moss, 60, 1.57f, 1); yield return null; }
            skitter = false; shade.dead = true; float zx = x - 20; Warn(zx, GY - 60, w + 40, 60, .4f + .3f); tele = .4f; tCrouch = 1; tBristle = 1; Sfx("rustle", 1.4f); Dirt(cx, CeilY + 6, 10, 110, 1.57f, 1.4f); yield return .4f; yield return Drop(.3f);
            Sfx("slam", 1.5f, .9f); Shake(12, .4f); Zone(x - 20, GY - 60, w + 40, 60, .14f); foreach (int s in new[] { -1, 1 }) foreach (float v in new[] { 380f, 560f }) Spine(cx + s * 60, GY - 14, s * v, 0, 7, .55f + (phase > 2 ? .25f : 0)); tF = new Vector3(40, 3.7f, -6); tB = new Vector3(66, 3.1f, 0); tOpen = tCrouch = 1; tJaw = .5f; tBristle = 0; wide = 0; yield return .95f; Calm(); if (phase > 2 && Rnd() < .6f) Chain("volley"); yield return .2f;
        }

        IEnumerator Hookline()
        {   // a treble hook on a cord. If it catches you: reeled into the claws
            FacePlayer(); int f = facing; float Y = Clamp(bead.cy, GY - 150, GY - 20); Mark(Cocked); tRear = .5f; tLean = -.6f; tBristle = .4f; tele = .55f; Sfx("rustle"); float x0 = cx + f * 60, x1 = f > 0 ? L1 : L0; WarnLine(x0, Y, x1, Y, 34, .55f); yield return .55f;
            armRate = 36; tF = new Vector3(Mathf.Asin(Clamp((112 - (GY - Y)) / 160, -.9f, .9f)) * DEG, 3.95f, 0); tRear = 0; tBristle = 0; tLean = .9f; Sfx("whip", 1.4f); bool caught = false; line = Fire(x0, Y, f * 1300, 0, new Opt { art = "boss/mossmother.grapple", r = 12, life = .9f, ignoreWalls = true, pierce = true, tint = Color.white, onHit = _ => caught = true }); var ln = line; ln.tr.localScale = Vector3.one * 1.5f; for (float t = 0; t < .9f && !caught && !ln.dead; t += 1 / 60f) { if (ln.cx < L0 || ln.cx > L1) break; yield return null; }
            if (caught) { ln.dead = true; line = null; Sfx("hook", 1.4f); tF = Cocked; tLean = -.8f; g.HitStop(.05f); Yank(cx, 640, -200); yield return .25f; Calm(); Chain("rake"); yield break; }
            // missed: hand over hand, it hauls the cord back in
            tOpen = 1; tLean = -.3f; tF = new Vector3(30, 3.2f, 0); if (!ln.dead) { ln.harmful = false; ln.vx = 0; ln.life = 2; float X = ln.cx; Dirt(X, Y, 6, 200, f > 0 ? PI : 0); Sfx("clink"); for (float t = 0; t < .6f; t += F) { ln.x = Lerp(X, cx + f * 90, t / .6f * t / .6f) - ln.w / 2; tF.y = 3 + Sin(t * 26) * .6f; tF.x = 22 + Cos(t * 26) * 14; yield return null; } ln.dead = true; yield return .3f; } else yield return .9f; line = null; Calm();
        }

        IEnumerator Ricochet()
        {   // rolled tight, down a path it has already shown you
            FacePlayer(); tCurl = 1; tele = .8f; Sfx("charge", 1.3f); spinning = true; spinDir = facing; wide = 2; Dirt(cx, GY, 8, 200, facing > 0 ? PI : 0, 1); var path = Path(); for (int i = 1; i < path.Count; i++) WarnLine(path[i - 1].x, path[i - 1].y, path[i].x, path[i].y, 70, .8f + i * .06f); yield return .8f;
            noPhysics = airborne = aloft = true; surface = "air"; Sfx("leap", 1.3f);
            for (int i = 1; i < path.Count; i++) { var a = path[i - 1]; var b = path[i]; yield return GlideTo(b.x - w / 2, b.y - h / 2, (b - a).magnitude / 980, "out"); noPhysics = true; Sfx("slam", 1.1f, 1 + i * .06f); Shake(7, .2f); spinDir = -spinDir; Dirt(b.x, b.y, 10, 250, 0, TAU); fx.Ring(b.x, b.y, 10, 110, .3f, Mint); if (i < path.Count - 1) for (int k = 0; k < 2; k++) Spine(b.x, b.y, Rand(-160, 160), Rand(-120, 60), 5, 1.2f, 1200); }
            Grounded(); spinning = false; tCurl = 0; Squash(1.3f, .75f); tOpen = tCrouch = 1; tJaw = .6f; tF = new Vector3(40, 3.6f, -6); tB = new Vector3(70, 3, 0); wide = 0; yield return 1.1f; Calm();
        }
        List<Vector2> Path()
        {
            float r = R + 6, l = WallX(-1) + r, rt = WallX(1) - r, top = CeilY + r, bot = GY - h / 2 - 7, X = cx, Y = Mid0; float ux = DirTo() * Cos(.9f), uy = -Sin(.9f); var p = new List<Vector2> { new Vector2(X, Y) };
            for (int b = 0; b < 4; b++) { float tx = ux > 0 ? (rt - X) / ux : (l - X) / ux, ty = uy > 0 ? (bot - Y) / uy : (top - Y) / uy, t = Min(tx, ty); X += ux * t; Y += uy * t; p.Add(new Vector2(X, Y)); if (ty <= tx && uy > 0) break; if (tx < ty) ux = -ux; else uy = -uy; if (b == 2 && uy < 0) uy = -uy; } if (p[p.Count - 1].y < bot - 1) p.Add(new Vector2(p[p.Count - 1].x, bot)); return p;
        }

        IEnumerator Seedstorm()
        {   // from the roof: two rains of burrs with a gap to stand in, then it drops, spent
            FacePlayer(); tCurl = 1; tele = .5f; Sfx("charge"); spinning = true; wide = 2; spinDir = facing; yield return .4f; noPhysics = airborne = aloft = true; surface = "air"; float mid = Clamp(L0 + arena.w * .42f, L0 + w, CeilMax()), top = CeilY + R + LEG; Sfx("leap"); yield return GlideTo(mid - w / 2, top - h / 2, .6f); noPhysics = true; spinning = false; tCurl = 0; surface = "ceil"; rot = rotT = PI; Shake(6); Dirt(cx, CeilY + 6, 12, 200, 1.57f, 2); Sfx("screech", 1.3f); tJaw = 1; tF = tB = Rest;
            float lo = L0 + 30, hi = Min(L1, WallX(1)) - 30, gc = bead.cx;
            for (int q = 0; q < 2; q++)
            {
                const float gap = 130; gc = q == 0 ? gc + Rand(-200, 200) : gc + Pick(-1, 1) * Rand(160, 230); gc = Clamp(gc, lo + 80, hi - 80); if (q == 1 && Abs(gc - bead.cx) > 330) gc = bead.cx + Mathf.Sign(gc - bead.cx) * 260; var xs = new List<float>(); for (float X = lo; X < hi; X += 64) if (X + 22 < gc - gap / 2 || X - 22 > gc + gap / 2) xs.Add(X + Rand(-6, 6));
                tBristle = 1.4f; tele = 1.1f; tCrouch = 1; Shake(5, .9f); foreach (var X in xs) { float c = room.CeilingAbove(X, GY - 60); Warn(X - 20, c + 6, 40, GY - c - 6, 1.1f); } fx.Ring(gc, GY - 20, 60, 20, .9f, Mint); yield return 1.1f; tBristle = -.6f; tCrouch = 0; Sfx("burst", 1.3f); Shake(8); foreach (var X in xs) { var s = Fire(X, room.CeilingAbove(X, GY - 60) + 18, 0, 200, new Opt { gravity = 1400, art = "boss/mossmother.burr", r = 10, life = 2, tint = Color.white }); s.tr.localScale = Vector3.one * 1.4f; burrs.Add(s); } yield return .8f;
            }
            Warn(x - 10, GY - 44, w + 20, 44, .4f); tele = .4f; yield return .1f; yield return Drop(.35f); Sfx("slam", 1.4f, .85f); Shake(10, .4f); Zone(x - 6, GY - 40, w + 12, 40, .1f); tOpen = tCrouch = 1; tJaw = .6f; tF = new Vector3(38, 3.7f, -6); tB = new Vector3(68, 3.1f, 0); wide = 0; yield return 1.7f; Calm();
        }

        // ================================================================= the puppet
        /// kind: 0 far quill, 1 near quill, 2 ember (under the husk), 3 on the neck
        class Bit { public Transform t; public SpriteRenderer sr; public int i, kind; public float len, bend; } readonly List<Bit> quills = new List<Bit>(), all = new List<Bit>(), neck = new List<Bit>(); readonly Bit[] far = new Bit[6], near = new Bit[6]; readonly Dictionary<string, Bit> by = new Dictionary<string, Bit>(); static readonly string[] Trunk = { "trunk", "raw", "split", "heart", "heart.glow" }, Head = { "crest", "maw", "jaw", "mask", "cr1", "cr2", "eyes.glow", "eye" };
        static readonly Vector2 Mid = new Vector2(0, 2.25f), Hip = new Vector2(1.15f, 2.4f), SF = new Vector2(-.72f, 3.55f), SB = new Vector2(-.98f, 3.72f), HF = new Vector2(1.1f, 2.4f), HB = new Vector2(1.42f, 2.5f), Nape = new Vector2(-1.12f, 4.2f); const float LU = 1.86f, LF = 2.0f, LT = 1.4f, LS = 1.34f;
        static readonly Vector2[] Back = { new Vector2(1.74f, 2.5f), new Vector2(1.6f, 3.2f), new Vector2(1.1f, 3.78f), new Vector2(.4f, 4.26f), new Vector2(-.35f, 4.5f), new Vector2(-1.0f, 4.36f) };
        void Bind()
        {
            if (rig == null) return; int qa = 0, qe = 0, qn = 0; bool trunk = false; foreach (Transform t in rig.root)
            {
                string n = t.name.Substring(t.name.IndexOf('.') + 1); var q = new Bit { t = t, sr = t.GetComponent<SpriteRenderer>() }; all.Add(q); if (q.sr.sprite) { var z = q.sr.sprite.bounds; q.len = z.max.y * .97f; q.bend = z.max.x; } var limb = trunk ? near : far; int j = System.Array.IndexOf(new[] { "upper", "fore", "hand", "thigh", "shank", "foot" }, n);
                if (j >= 0) { limb[j] = q; if (!trunk) q.sr.color = new Color(.56f, .5f, .66f); } else if (n == "qd") { q.kind = 3; q.i = qn++; quills.Add(q); } else if (n[0] == 'q') { q.kind = trunk ? 1 : 0; if (trunk && !by.ContainsKey("n0")) { qa = 0; by["n0"] = q; } q.i = qa++; quills.Add(q); if (!trunk) q.sr.color = new Color(.8f, .74f, .84f); } else if (n is "ea" or "eb") { q.kind = 2; q.i = qe++; quills.Add(q); } else if (n == "nk") { q.i = neck.Count; neck.Add(q); } else by[n] = q; if (n == "trunk") trunk = true;
            }
        }
        static bool Goes(Bit q, int n) => n == 2 ? q.i % 2 == 1 : q.i % 2 == 0 && q.i % 3 != 0;
        static Vector2 Dir(float a) => new Vector2(-Cos(a / DEG), -Sin(a / DEG)); static float Ang(Vector2 d) => Mathf.Atan2(-d.y, -d.x) * DEG; static Vector2 Turn(Vector2 p, float deg) { float c = Cos(deg / DEG), s = Sin(deg / DEG); return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }
        // the trunk swings on the hips: rearing lifts the shoulders, crouching sinks the lot
        float Tall => (1 - Mathf.Clamp01(crouch + open * .5f)) * (1 - Mathf.Clamp01(curl)) * (1 - Mathf.Clamp01(Abs(dive))); float Pitch => -7 * Tall - 38 * rear + 7 * crouch + 9 * lean + 24 * dive + (dive < 0 ? 30 * dive : 0) + curl * 15 + open * 7 + Sin(age * 1.9f) * .8f; Vector2 Hips => Hip + new Vector2(-lean * .62f + rear * .25f, .42f * Tall - .62f * crouch - .1f * open - 1.05f * curl + rear * .1f + Sin(age * 1.9f) * .03f - (skitter ? .25f : 0)); Vector2 At(Vector2 p) => Hips + Turn(p - Hip, Pitch);
        /// Where a resting arm stands: claws on the floor, or stepping.
        Vector3 Planted(float side)
        {
            float ph = walkPh + (side > 0 ? 0 : PI); var s = At(side > 0 ? SF : SB); var w = new Vector2((side > 0 ? -2.45f : -1.2f) - lean * .35f + curl * .5f - crouch * .3f, .9f); if (skitter) w += new Vector2(Sin(ph) * .75f, Max(0, Cos(ph)) * .8f); var d = w - s; return new Vector3(Ang(d), Min(d.magnitude, LU + LF - .02f), 78 - Ang(d) - (skitter ? Max(0, Cos(ph)) * 30 : 0) - curl * 40);
        }
        Vector2 Mask() { var p = by["mask"].t.TransformPoint(new Vector3(-1, 0)); return new Vector2(p.x * 32, -p.y * 32); }
        Vector3 Claw() => near[2] == null ? tr.position : near[2].t.TransformPoint(new Vector3(-.2f, -1.1f));
        // ---- what can be hit follows the drawing. Its stilts can be struck but do no harm: you may weave between them
        IEnumerable<Box> Bar(Bit q, float ax, float ay, float bx, float by_, float r) { var A = Sim(q.t.TransformPoint(new Vector3(ax, ay))); var B = Sim(q.t.TransformPoint(new Vector3(bx, by_))); int n = Mathf.Max(1, Mathf.CeilToInt((B - A).magnitude / (r * 1.5f))); for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(A, B, i / (float)n); yield return new Box(p.x - r, p.y - r, 2 * r, 2 * r); } }
        IEnumerable<Box> Trunk_()
        {
            if (rig == null || dead) yield break; if (Ball || mode == "dormant") { float r = Ball ? 50 : 54, Y = Ball ? Mid0 : y + h - 54; yield return new Box(cx - r, Y - r, r * 2, r * 2); yield break; }
            foreach (var q in Bar(by["trunk"], .3f, .35f, -.7f, 1.35f, 21)) yield return q; foreach (var q in Bar(by["trunk"], -.7f, 1.35f, -1.75f, 1.3f, 24)) yield return q; for (int i = 2; i < neck.Count; i += 2) foreach (var q in Bar(neck[i], 0, 0, 0, 0, 8)) { yield return q; break; } foreach (var q in Bar(by["mask"], -.15f, .12f, -1.55f, -.18f, 9)) yield return q;
        }
        protected override IEnumerable<Box> Shape()
        {
            foreach (var q in Trunk_()) yield return q; if (rig == null || dead || Ball || mode == "dormant") yield break; foreach (var l in new[] { near, far }) { foreach (var q in Bar(l[0], 0, -.3f, 0, -1.8f, 9)) yield return q; foreach (var q in Bar(l[1], 0, -.2f, 0, -1.9f, 8)) yield return q; foreach (var q in Bar(l[2], 0, -.2f, -.1f, -.8f, 9)) yield return q; foreach (var q in Bar(l[3], 0, -.2f, 0, -1.2f, 11)) yield return q; foreach (var q in Bar(l[4], 0, -.1f, 0, -1.3f, 8)) yield return q; }
        }
        protected override bool Solid => !stunned && tOpen < .9f; public override IEnumerable<Box> HitBoxes() { if (Solid) foreach (var q in Trunk_()) { float m = Min(6, q.w * .16f); yield return new Box(q.x + m, q.y + m, q.w - 2 * m, q.h - 2 * m); } foreach (var q in hits) yield return q; }

        protected override void Draw(float dt)
        {
            if (rig == null || neck.Count == 0) return; bool ball = Ball, seen = mode != "dormant"; float t = age; flip = Mathf.MoveTowards(flip, -facing, dt * 12); float fl = Mathf.Abs(flip) < .25f ? .25f * (flip < 0 ? -1 : 1) : flip;
            // the whole of it turns about its middle; walls and roof are just other floors
            var turnBy = Quaternion.Euler(0, 0, -rot * DEG); float drop = surface == "floor" && !airborne ? 0 : (cy - y - h + 72) / 32; Vector2 mid = new Vector2(0, (y + h - (drop == 0 ? y + h - 72 : cy)) / 32); rig.root.localScale = new Vector3(fl, 1, 1); rig.root.localRotation = turnBy; rig.root.localPosition = (Vector3)mid - turnBy * new Vector3(Mid.x * fl, Mid.y);
            foreach (var q in all) q.sr.enabled = !ball; var B = by["ball"]; B.sr.enabled = ball; if (ball) { float pop = 1 + Sin(t * 22) * .02f; B.t.localPosition = Mid; B.t.localScale = Vector3.one * .86f * pop; B.t.localRotation = Quaternion.Euler(0, 0, -spin * fl); }
            float shake = tele > 0 ? Sin(t * 45) : 0, pitch = Pitch; Vector2 hips = Hips; void Put(Bit q, Vector2 p, float deg) { q.t.localPosition = p; q.t.localRotation = Quaternion.Euler(0, 0, deg); }
            foreach (var n in Trunk) { var q = by[n]; float k = n.StartsWith("heart") ? q.t.localScale.x : 1; Put(q, At(n is "trunk" or "raw" ? Hip : new Vector2(-1.0f, 3.32f)), pitch); q.t.localScale = Vector3.one * k; } float br = Sin(t * 1.9f) * .012f; by["trunk"].t.localScale = by["raw"].t.localScale = new Vector3(1 - br, 1 + br, 1); by["raw"].sr.enabled &= husk > 0; foreach (var n in new[] { "split", "heart", "heart.glow" }) by[n].sr.enabled &= husk > 1;
            // arms and legs: two bones and an end, solved to where the end wants to be
            void Two(Bit a, Bit b, Vector2 s, Vector2 w, float la, float lb, int bend, out Vector2 end) { var d = w - s; float m = Clamp(d.magnitude, Abs(la - lb) + .15f, la + lb - .01f), be = Ang(d), A = Mathf.Acos(Clamp((la * la + m * m - lb * lb) / (2 * la * m), -1, 1)) * DEG; var el = s + Dir(be + A * bend) * la; end = s + Dir(be) * m; Put(a, s, be + A * bend - 90); Put(b, el, Ang(end - el) - 90); }
            bool footed = !(airborne || surface == "air"); void Arm(Bit[] l, Vector2 s0, Vector3 a) { var s = At(s0); var w = s + Dir(a.x) * a.y; if (footed) w.y = Max(w.y, .3f); Two(l[0], l[1], s, w, LU, LF, 1, out var e); float h2 = a.x + a.z; if (footed) { float tip = e.y + Dir(h2).y * 1.2f; if (tip < 0) { float c = Mathf.Asin(Clamp(e.y / 1.2f, -.1f, 1)) * DEG; h2 = Cos(h2 / DEG) >= 0 ? c : 180 - c; } } Put(l[2], e, h2 - 90); } Arm(far, SB, armB); Arm(near, SF, armF);
            void Leg(Bit[] l, Vector2 h0, float X, float ph) { var h1 = At(h0); var f = new Vector2(X + curl * .1f, .42f); float ft = 0; if (skitter) { f += new Vector2(Sin(walkPh + ph) * .6f, Max(0, Cos(walkPh + ph)) * .45f); ft = Max(0, Cos(walkPh + ph)) * 24; } if (dive != 0) { float k = Mathf.Clamp01(Abs(dive)); f = Vector2.Lerp(f, h1 + (dive > 0 ? new Vector2(2.35f, -.55f + ph * .12f) : new Vector2(.3f - ph * .35f, -1.9f + ph * .2f)), k); ft = Lerp(ft, dive > 0 ? 80 : 20, k); } Two(l[3], l[4], h1, f, LT, LS, -1, out var e); Put(l[5], e, ft); } Leg(far, HB, 1.75f, 2.1f); Leg(near, HF, .55f, 0);
            // the neck: a chain hung between nape and skull
            var n0 = At(Nape); var bl = (Vector2)rig.root.InverseTransformPoint(new Vector3(bead.cx / 32, -bead.cy / 32)); float down01 = Mathf.Clamp01(open + (stunned ? .3f : 0)); var hp = n0 + new Vector2(-1.3f - lean * .3f + rear * .35f - Max(0, dive) * .5f, -.12f + rear * .75f - down01 * 1.55f - crouch * .1f - lean * .3f - Max(0, dive) * .5f) + new Vector2(Sin(t * 1.3f) * .05f, Sin(t * 1.9f + .8f) * .05f); if (curl > 0) hp = Vector2.Lerp(hp, new Vector2(-1.75f, .95f), curl); if (footed) hp.y = Max(hp.y, .75f);
            float want = seen && !stunned && open < .5f && dive <= .2f ? Clamp(Ang(bl - hp) - 24, -34, 34) : 0; if (Abs(Mathf.DeltaAngle(0, Ang(bl - hp))) > 110) want = 0; want += rear * -16 + down01 * 14 + dive * -4 + curl * 10 + (stunned ? Sin(t * 5) * 7 : 0) + jaw * -8 + (mode == "dying" ? 16 : 0); nod = Lerp(nod, want, U.Damp(9, dt)); float hd = nod + shake * .7f + Sin(t * 1.7f) * 1.2f;
            var c1 = n0 + Turn(new Vector2(-.45f, .72f + rear * .2f - down01 * .3f), pitch * .6f); var c2 = hp + Turn(new Vector2(.72f, .34f), hd * .6f); Vector2 Bz(float k) { float j = 1 - k; return n0 * (j * j * j) + c1 * (3 * j * j * k) + c2 * (3 * j * k * k) + hp * (k * k * k); }
            for (int i = 0; i < neck.Count; i++) { float k = (i + .1f) / neck.Count; var p = Bz(k); Put(neck[i], p, Ang(Bz(k + .05f) - Bz(k - .05f))); neck[i].t.localScale = Vector3.one * Lerp(1.12f, .72f, k); }
            foreach (var n in Head) { var q = by[n]; bool eye = n is "eye" or "eyes.glow"; Vector2 o = eye ? new Vector2(-.4f, .1f) : n is "jaw" or "maw" ? new Vector2(-.1f, -.14f) : Vector2.zero; Put(q, hp + Turn(o, hd), hd + (n == "jaw" ? jaw * 30 + (jaw > .7f ? Sin(t * 38) * 2 : 0) + open * 6 : n == "crest" ? -bristle * 10 + Sin(t * 1.4f) * 2 : 0)); } by["maw"].sr.enabled &= jaw > .1f; by["maw"].t.localScale = new Vector3(1, .3f + jaw * .9f, 1);
            // the mane: each quill hangs from the back and lies down, or stands. Moving air presses it flat
            mane = Lerp(mane, bristle + (husk > 1 ? .3f : husk > 0 ? .1f : 0) - open * .15f - Max(0, dive) * .25f + (skitter ? .1f : 0), U.Damp(10, dt)); Vector2 Spine(float k) { k = Clamp(k, 0, 1) * (Back.Length - 1); int i = Mathf.Min((int)k, Back.Length - 2); return Vector2.Lerp(Back[i], Back[i + 1], k - i); }
            foreach (var q in quills)
            {
                float k, a, up, flat, sc = 1; Vector2 p; float m = mane + Sin(t * 1.6f + q.i * .9f + q.kind) * .025f + shake * Sin(q.i * 2.4f) * .03f * (bristle > .2f ? 2 : 1); int n = q.kind == 0 ? 8 : 6;
                if (q.kind == 3) { k = .1f + q.i * .24f; p = Bz(k); float along = -Ang(Bz(k + .05f) - Bz(k - .05f)); flat = -along - 100; up = -along - 22 + q.i * 6; p += Turn(new Vector2(0, .12f), -along); a = Lerp(flat, up, m); if (stunned) a -= 8; Put(q, p, a); q.t.localScale = Vector3.one * (1.05f - q.i * .12f); continue; }
                k = q.i / (float)n; p = Spine(k * .97f + .02f); flat = Lerp(-172, -104, Mathf.Pow(k, .8f)) - (q.kind == 1 ? 8 : 0); up = Lerp(-122, 14, k) + (q.kind == 1 ? -7 : q.kind == 2 ? 5 : 0); if (q.kind == 1) p += new Vector2(-.1f - k * .02f, -.3f); if (q.kind == 0) p += new Vector2(-.02f, -.1f);
                a = Mathf.LerpUnclamped(flat, up, m + .1f) + pitch * Lerp(.85f, 1, Mathf.Clamp01(m)); if (footed) { float len = q.len, bend = q.bend, y0 = At(p).y; for (int i = 0; i < 24 && y0 + Cos(a / DEG) * len + Sin(a / DEG) * bend < .06f; i++) a += 4; }
                if (q.kind < 2) { if (husk > 0 && Goes(q, 2) || husk > 1 && Goes(q, 3)) q.sr.enabled = false; } else { if (husk == 0) q.sr.enabled = false; sc = husk > 1 ? 1.12f : .95f; } Put(q, At(p), a); q.t.localScale = Vector3.one * sc * (1 + Mathf.Clamp01(m) * .08f);
            }
            by["cr1"].sr.enabled &= husk > 0; by["cr2"].sr.enabled &= husk > 1; hotEye = Lerp(hotEye, !seen || rig.shut ? 0 : open > .5f ? .1f : tele > 0 ? 1 : .22f, U.Damp(12, dt)); by["eyes.glow"].sr.color = Color.white.A(Mathf.Clamp01(hotEye)); var eyeT = by["eye"].t; float ey = eyeT.localScale.y; eyeT.localScale = new Vector3(1, !seen || rig.shut ? .14f : ey * (open > .5f ? .55f : 1), 1) * (tele > 0 && !stunned ? 1.15f : .85f); if (ember) ember.intensity = husk > 1 ? .55f + Sin(t * 6) * .15f : .0f;
            // the cord from claw to hook, and thistledown round a dizzy head
            bool cord = line != null && !line.dead; rope.enabled = cord; if (cord) { var a = Claw(); var b = U.W(line.cx, line.cy); for (int i = 0; i < 12; i++) { float u = i / 11f; rope.SetPosition(i, Vector3.Lerp(a, b, u) + new Vector3(0, Sin(u * PI) * Sin(t * 30 + u * 8) * .16f)); } }
            bool dizzy = mode == "fight" && (stunned || tOpen > .9f); for (int i = 0; i < 3; i++) { down[i].enabled = dizzy; if (!dizzy) continue; float a = t * 4 + i * TAU / 3; down[i].transform.position = by["mask"].t.position + new Vector3(facing * .4f + Cos(a) * 1.0f, .95f + Sin(a) * .2f); down[i].transform.localScale = Vector3.one * (.55f + Sin(a) * -.1f); down[i].sortingOrder = Art.Actor + (Sin(a) > 0 ? 0 : 5); }
        }
    }
}
