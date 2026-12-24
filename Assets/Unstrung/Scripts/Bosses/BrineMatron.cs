using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// The Brine Matron, Mother of Tides: a hermit crab the size of a cottage in a drowned sewing basket. Tucked in she is armour all over,
    /// bar the crown. She nurses her brood in bubbles and calls the tide; when the basket bursts she comes out soft, fast and furious.
    [BossId("brinematron")]
    public class BrineMatron : Boss
    {
        const float D = 1 / 60f; const string A_ = "boss/brinematron."; readonly float lo, hi, baseSpeed, GY; static Color Foam => Css("#d8f6ff"); static Color Rope => Css("#d9b27a");
        // pose, eased toward its targets. claw: -1 slammed, 0 at rest, 1 raised; inv: upside down on her spire; roll: on her back
        float tucked = 1, tuckTo = 1, claw, clawTo, reach, reachTo, snip, rear, rearTo, siphon, brood, roll, rollTo, inv, walkT, skitter, open, clock, fall; bool naked, bubbled, hunting; int stage, order = Art.Actor + 1;
        class Spout { public float x, warn, h; public bool fired, heard; } readonly List<Spout> spouts = new List<Spout>(); class Mark { public float x, t; } readonly List<Mark> marks = new List<Mark>(); class Pic { public string kind; public SpriteRenderer r; public float t, life, x, y, vx, vy, rot, k; } readonly List<Pic> pics = new List<Pic>(); SpriteRenderer wreck, shadow;

        public BrineMatron(Game g, Marker m) : base(g, m, new BossCfg { id = "brinematron", w = 200, h = 150, music = "boss_mid", glints = 180, introTime = 2.6f, stagger = 56, staggerWindow = 2.4f, staggerTime = 1.6f, warn = Css("#beefff") })
        {
            if (dead) return; GY = groundY; baseSpeed = speedMul; DB.Minion("{\"id\":\"matron_brood\",\"name\":\"Brineling\",\"hp\":14,\"dmg\":1,\"size\":[30,22],\"behavior\":\"hopper\",\"params\":{\"interval\":1.1,\"vx\":170,\"vy\":460,\"sight\":600},\"journal\":\"Each one hatched with a thimble too big for it, and each one scuttles straight at whatever upsets its mother.\"}");
            // she keeps out of the dye at the arena's ends
            lo = arena.x; hi = arena.x + arena.w; while (lo < cx && Room.Liquid(room.AtPx(lo + 2, GY - 8))) lo += 32; while (hi > cx && Room.Liquid(room.AtPx(hi - 2, GY - 8))) hi -= 32;
            shadow = Art.Put(g.actors, A_ + "shadow", Art.Prop + 2, U.W(cx, GY - 1)); shadow.color = Color.clear;
        }
        float Ap(float v, float to, float rate) => v + (to - v) * Min(1, rate * D); float In(float X) => Clamp(X, lo + w / 2, hi - w / 2);

        // ================================================================= life
        public override void Step(float dt) { base.Step(dt); if (dead) return; if (mode == "dying") Dying(dt); if (mode is "intro" or "fight" or "dying") g.cam.foe = new Vector2(cx, GY - 130); }
        protected override void Idle(float dt) => Animate(dt); protected override void Think(float dt) => Animate(dt);
        protected override void IntroUpdate(float dt, float t)
        {
            if (t > .6f) tuckTo = 0; bool roar = t > 1.2f && t < 2.2f; clawTo = rearTo = roar ? 1 : 0; if (t > 1.3f && !bubbled) { bubbled = true; Sfx("splash", 1.3f, .8f); Shake(6, .6f); var m = Mouth; fx.Fluff(m.x, m.y, 14, Foam, 240, -1.57f, 3, .35f, .8f); fx.Ring(m.x, m.y, 20, 260, .6f, Foam); }
            Animate(dt);
        }
        protected override void OnPhase(int p) { speedMul = baseSpeed * (1 + .08f * (p - 1)); Interrupt(p == 2 ? Bellow() : Shatter()); noStagger = true; }
        protected override void OnInterrupt()
        {
            inv = 0; hunting = false; reachTo = 0; reach = Min(reach, .5f); skitter = open = rollTo = clawTo = rearTo = tele = 0; noStagger = false; if (!naked) tuckTo = 0; if (y + h > GY || y + h < GY - 4) { y = GY - h; vy = 0; } spouts.Clear();
        }
        protected override void OnDeath() { OnInterrupt(); marks.Clear(); tuckTo = 0; vx = 0; y = GY - h; }
        void Dying(float dt)
        {   // rears up, claws high, then her legs go and she keels over
            float k = dieT; rearTo = clawTo = k < 1.1f ? 1 : -1; if (k > 1.1f) { if (fall == 0) { Sfx("slam", 1.4f, .8f); Shake(9, .4f); Dust(cx, 22); } fall = Ap(Max(fall, .01f), 1, 9); } skitter = k < 1.1f ? 1 : 0; Animate(dt);
        }
        protected override void OnFinish() { Unseal(); for (int i = 0; i < 14; i++) Fling("rope", cx + Rand(-90, 90), GY - Rand(30, 220), 1); fx.Fluff(cx, GY - 60, 24, Foam, 420, -1.57f, 3, .4f, 1.2f); if (naked && wreck) { fx.Dust(wreck.transform.position.x * 32, GY, 12, look.dust, 200); } }
        protected override void OnStart() => Seal(); public override void Gone() { Unseal(); foreach (var p in pics) if (p.r) Kit.Kill(p.r.gameObject); if (wreck) Kit.Kill(wreck.gameObject); if (shadow) Kit.Kill(shadow.gameObject); }

        // The arena's gates can be hopped over, so the doorways themselves are pinned shut while the fight lasts.
        readonly List<DynSolid> seals = new List<DynSolid>(); readonly List<GameObject> sealPins = new List<GameObject>();
        void Seal()
        {
            foreach (var d in room.doors.Values) { if (d.room == null || d.x1 < 0) continue; var q = new Box(d.x0 * 32, d.y0 * 32, (d.x1 - d.x0 + 1) * 32, (d.y1 - d.y0 + 1) * 32); var s = new DynSolid { box = q }; room.dyn.Add(s); seals.Add(s); float len = q.h / 32; for (int i = 0; i < 2; i++) { var r = Art.Put(g.actors, "prop/gate.pin", Art.Fill - 2, U.W(q.x + 8 + i * 16, q.y + q.h) + new Vector3(0, len + .45f, 0)); r.transform.localScale = new Vector3(.62f, (len + .7f) / 3.33f, 1); sealPins.Add(r.gameObject); } }
        }
        void Unseal() { foreach (var s in seals) room.dyn.Remove(s); seals.Clear(); foreach (var o in sealPins) if (o) Kit.Kill(o); sealPins.Clear(); }

        protected override Box BodyBox() { if (inv > .5f) return new Box(cx - 80, y + h - 300, 160, 300); if (naked) return new Box(cx - 70, y + 40, 140, h - 40); return new Box(x + 12, y + 8, w - 24, h - 8); }
        public override IEnumerable<Box> HurtBoxes() { yield return BodyBox(); if (tucked < .5f && inv <= .5f) yield return Lump("mask1", 0, .1f, 92, 104); if (inv > .5f || naked) yield break; foreach (var q in Limb("shell1", 1, 1.6f, 3, 4.4f, 46)) yield return q; foreach (var q in Limb("shell1", 3.4f, 5, 5, 6.8f, 24)) yield return q; }
        public override IEnumerable<Box> HitBoxes()
        {   // tucked in and still, her crown is safe to land on
            var q = BodyBox(); if (open > 0 || stunned) q = new Box(q.x + 26, q.y + 20, q.w - 52, q.h - 20); yield return tucked > .5f && inv <= 0 ? new Box(q.x, q.y + 30, q.w, q.h - 30) : q; if (tucked < .5f && open <= 0 && !stunned && (reach > .3f || claw < -.5f)) { var c = Hand; yield return new Box(c.x - 36, c.y - 26, 72, 52); } foreach (var z in hits) yield return z;
        }
        bool Shut => tucked > .5f && inv <= 0; protected override bool Shielded(int dir) => Shut && !(dir == 0 && bead.cy < y + 30);
        public override void Hurt(float dmg, int dir, string src) { if (Shut && src != "bonk" && dmg < 100 && mode == "fight") { Sfx("clink"); fx.Spark(cx, y + 20, 6, Palette.Steel, 260); return; } base.Hurt(naked ? dmg * 1.2f : dmg, dir, src); if (tucked > .5f) fx.Bits(cx, y + 10, 8, Rope, 260); }

        Vector2 At(float ax, float ay) => new Vector2(cx - facing * ax / 4f, y + h + ay / 4f); // a point of the drawing (px, facing left) in the room
        Vector2 Mouth => At(-404, -200 - rear * 86); Vector2 Hand { get { var q = Wrist(out _); return At(q.x - 280, q.y); } } float Front(float W) => facing > 0 ? x + w - 20 : x + 20 - W;
        void Dust(float X, int n) { fx.Dust(X, GY, n, look.dust, 300); fx.Bits(X, GY - 6, n / 2, Foam, 380, -1.57f, 2.4f, .16f, .6f); }

        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.3f); Shake(7); g.SlowMo(.3f, .3f); fx.Spark(cx, y + 30, 14, Foam, 420); fx.Bits(cx, y + 40, 12, naked ? Css("#f3bfae") : Rope, 340); tuckTo = clawTo = reachTo = 0; rollTo = 1; yield return .16f; Shake(5); Dust(cx, 14); yield return cfg.staggerTime; rollTo = 0; yield return .35f; stunned = false;
        }

        void Animate(float dt)
        {
            clock += dt; tucked = Ap(tucked, tuckTo, 7); claw = Ap(claw, clawTo, clawTo < claw - .3f ? 26 : 9); reach = Ap(reach, reachTo, reachTo > reach ? 22 : 6); rear = Ap(rear, rearTo, 6); roll = Ap(roll, rollTo, 7); snip = Max(0, snip - dt * 3); siphon = Max(0, siphon - dt * 1.5f); brood = Max(0, brood - dt * 1.2f); walkT += (Abs(vx) + skitter * 600) * dt * .06f; if (mode != "dormant") x = Clamp(x, lo, hi - w);
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.t -= dt; if (Rnd() < .25f) fx.Bits(m.x + Rand(-6, 6), arena.y + 6, 1, Rope, 60, 1.57f, .4f, .12f, .7f); if (m.t <= 0) { marks.RemoveAt(i); var s = Fire(m.x, arena.y + 10, 0, 520, new Opt { art = "none", gravity = 900, r = 9, life = 3, noScale = true, color = "#bcc4d3", onDie = q => { if (q.cy > GY - 60) { fx.Bits(q.cx, GY - 6, 5, Palette.Steel, 260); fx.Dust(q.cx, GY, 3, look.dust, 120); } } }); Art.Put(s.tr, A_ + "thimble", Art.Actor + 8, default, .62f); } }
            if (mode == "fight")
            {
                bool any = false; foreach (var s in spouts) { s.warn -= dt; if (s.warn > 0) { if (Rnd() < .3f) fx.Bits(s.x + Rand(-18, 18), GY - 2, 1, Foam, 190, -1.57f, .7f, .14f, .4f); if (Rnd() < .05f) New("foam", s.x, GY, .4f, .55f); } else { s.fired = any = true; Zone(s.x - 28, GY - s.h, 56, s.h, .45f); New("spout", s.x, GY + 4, .5f, s.h / 236); fx.Fluff(s.x, GY - 4, 5, Foam, 420, -1.57f, .7f, .3f, .6f); } }
                if (any) { Sfx("splash", 1.3f, .85f); Shake(4, .14f); spouts.RemoveAll(s => s.fired); } if (Rnd() < .04f && tucked < .5f) { var m = Mouth; fx.Fluff(m.x, m.y, 1, Foam, 50, -1.57f, 1, .16f, 1.2f); } if (naked && Rnd() < .12f) fx.Bits(cx - facing * 30 + Rand(-30, 30), GY - 60, 1, Css("#f3bfae"), 60, 1.57f, 1, .1f, .6f);
            }
            for (int i = pics.Count - 1; i >= 0; i--) { var p = pics[i]; if ((p.t += dt) >= p.life) { Kit.Kill(p.r.gameObject); pics.RemoveAt(i); continue; } if (p.kind is "rope" or "thimble") { p.vy += 1000 * dt; p.x += p.vx * dt; p.y += p.vy * dt; if (p.y > GY - 6 && p.vy > 0) { p.y = GY - 6; p.vy *= -.35f; p.vx *= .6f; p.rot *= .5f; } } }
            if (stage != (naked ? 3 : phase > 1 ? 2 : 1)) { stage = naked ? 3 : phase > 1 ? 2 : 1; if (rig != null) { for (int i = 1; i < 4; i++) { rig.Sprite("mask" + i).enabled = i == stage; if (i < 3) rig.Sprite("shell" + i).enabled = i == stage; } rig.Sprite("belly").enabled = naked; foreach (var n in new[] { "kelp", "brood", "brood.glow" }) rig.Sprite(n).enabled = !naked; } SortingGroup.UpdateAllSortingGroups(); }
        }
        Pic New(string kind, float X, float Y, float life, float k) { var r = Art.Put(g.actors, A_ + kind, kind is "tide" or "spout" or "foam" ? Art.Actor + 7 : Art.Actor + 9, U.W(X, Y), .01f); var p = new Pic { kind = kind, r = r, life = life, x = X, y = Y, k = k }; if (kind is "spout" or "foam") r.flipX = Rnd() < .5f; pics.Add(p); return p; }
        void Fling(string kind, float X, float Y, float k) { var p = New(kind, X, Y, Rand(.9f, 1.5f), k); p.vx = Rand(-360, 360); p.vy = Rand(-620, -200); p.rot = Rand(-420, 420); }

        // ================================================================= what she does
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); int eggs = minions.Count; foreach (var e in g.ents) if (e is Egg q && !q.dead) eggs++; yield return new Attack("claw", Crush, d < 320 ? 3.5f : 1.2f); yield return new Attack("eggs", Eggs, eggs < 3 ? 2.2f : 0); yield return new Attack("undertow", Undertow, naked ? 0 : d > 260 ? 2.4f : 1.2f); yield return new Attack("drop", SpireDrop, naked ? 0 : 2);
            yield return new Attack("geysers", Geysers, phase > 1 ? 2.2f : 0); yield return new Attack("scuttle", Scuttle, naked ? 3 : 0); yield return new Attack("leap", LeapPincer, naked ? d > 260 ? 2.6f : 1.4f : 0);
        }
        IEnumerator Run(float X, float speed, float maxT) { X = In(X); for (float t = 0; t < maxT; t += D) { float dx = X - cx; if (Abs(dx) < 16 || hitWall) break; vx = Sign(dx) * speed * speedMul; if (Rnd() < .2f) fx.Dust(cx + Rand(-70, 70), GY, 1, look.dust, 90); yield return null; } vx = 0; }

        /// A low sweep (jump it), then the shears go up and hold before they fall. Later a third beat: a long thrust, or two quick snips.
        IEnumerator Crush()
        {
            FacePlayer(); if (DistX() > 200) yield return Run(bead.cx - DirTo() * 170, naked ? 380 : 250, 1); FacePlayer(); int f = facing; float fast = naked ? .8f : 1; clawTo = .2f; rearTo = .2f; tele = .45f * fast; Sfx("rustle"); var r1 = new Box(Front(228), GY - 58, 228, 58); Warn(r1.x, r1.y, r1.w, r1.h, .45f * fast); yield return .45f * fast;
            clawTo = -1; Sfx("slash"); Zone(r1.x, r1.y, r1.w, r1.h, .12f); fx.Fluff(cx + f * 170, GY - 6, 8, Foam, 260, -1.57f + f * .6f, .9f, .25f, .5f); yield return .22f;
            FacePlayer(); f = facing; clawTo = rearTo = 1; float hold = (phase >= 2 ? Pick(.55f, .85f) : .75f) * fast; tele = hold; Sfx("rustle", 1, .7f); var r2 = new Box(Front(222), GY - 170, 222, 170); Warn(r2.x, r2.y, r2.w, r2.h, hold); yield return hold;
            clawTo = -1; rearTo = 0; Sfx("slam"); Shake(8); g.HitStop(.03f); Zone(r2.x, r2.y, r2.w, r2.h, .14f); Dust(cx + f * 180, 14);
            if (phase >= 2)
            {
                yield return .2f; FacePlayer();
                if (DistX() > 230)
                {   // the long thrust, at mid height: stay on the ground
                    clawTo = 0; reachTo = -.15f; tele = .42f; var r3 = new Box(Front(330), GY - 120, 330, 74); Warn(r3.x, r3.y, r3.w, r3.h, .42f); yield return .42f; reachTo = 1; Sfx("whip"); Zone(r3.x, r3.y, r3.w, r3.h, .14f); yield return .2f; open = 1; yield return .6f; reachTo = open = 0; yield return .3f; yield break;
                }
                for (int i = 0; i < 2; i++) { FacePlayer(); clawTo = .55f; var r4 = new Box(Front(120), GY - 96, 120, 70); tele = .36f; Warn(r4.x, r4.y, r4.w, r4.h, .36f); yield return .36f; snip = 1; Sfx("slash", 1, 1.2f); Zone(r4.x, r4.y, r4.w, r4.h, .1f); yield return .18f; }
            }
            open = 1; yield return naked ? .55f : .85f; open = 0; clawTo = 0; yield return .35f; // stuck in the floor
        }

        /// Eggs in bubbles, blown after Bead. Pop them, or they sink and hatch.
        IEnumerator Eggs()
        {
            FacePlayer(); rearTo = siphon = brood = 1; tele = .55f; Sfx("charge"); var m = Mouth; WarnCircle(m.x, m.y, 40, .55f); yield return .55f; int n = naked ? 4 : phase >= 2 ? 3 : 2;
            for (int i = 0; i < n; i++) { m = Mouth; float a = -PI / 2 + facing * (.45f + i * .32f); g.Add(new Egg(this, m.x, m.y - 10, Cos(a) * 240, Sin(a) * 240, 4 + i * .35f)); Sfx("splash", .8f, 1.3f); siphon = 1; fx.Fluff(m.x, m.y, 3, Foam, 160, a, 1, .2f, .5f); yield return .28f; } rearTo = 0; yield return .9f;
        }

        /// The tide draws back and drags Bead in; then the surge rolls home from the far wall: jump it. Later a second one crosses it.
        IEnumerator Undertow()
        {
            FacePlayer(); rearTo = 1; clawTo = .6f; Sfx("bossRoar"); Shake(5, .5f); tele = .5f; yield return .4f; int f = facing;
            for (float t = 0; t < 1; t += D) { float d = cx - bead.cx; if (Sign(d) == -f && Abs(d) < 900 && bead.m.grounded) room.MoveX(ref bead.m.b, Sign(d) * 120 * D); if (Rnd() < .8f) fx.Spark(cx + f * Rand(140, 900), GY - Rand(2, 12), 1, Foam, 420, f > 0 ? PI : 0, .1f, .16f, .5f); if (Rnd() < .14f) New("foam", cx + f * Rand(200, 800), GY, .5f, .5f).vx = -f * 260; yield return null; }
            var dirs = phase >= 2 ? new[] { -f, f } : new[] { -f };
            foreach (int d in dirs)
            {
                float X = d > 0 ? arena.x : arena.x + arena.w, x0 = d == -f ? X + d * 48 : cx + d * 150, lead = d == -f ? .7f : .4f; Warn(x0 - 48, GY - 92, 96, 92, lead); var p = New("tide", x0, GY + 4, lead / speedMul, 1); p.r.flipX = d > 0; if (d != -f) { clawTo = -1; Sfx("slam"); Shake(6); Dust(x0, 12); } Shake(3, .7f); Sfx("splash", 1.2f, .7f); yield return lead;
                float sp = (330 + 25 * phase) * Mathf.Sqrt(speedMul); var s = Fire(x0, GY - 46, d * sp, 0, new Opt { art = "none", r = 0, boxW = 96, boxH = 92, life = (arena.w + 96) / sp, pierce = true, ignoreWalls = true, noScale = true }); Art.Put(s.tr, A_ + "tide", Art.Actor + 7, new Vector2(0, -50 / 32f), .9f).flipX = d > 0; Sfx("slam", .8f, 1.2f); if (d == -f && dirs.Length > 1) yield return .55f;
            }
            rearTo = clawTo = 0; yield return 1f; if (phase >= 2 && DistX() < 260) Chain("claw");
        }

        /// Up into the dark; her shadow hunts; down she comes spire first and sticks, with all the soft of her hanging out.
        IEnumerator SpireDrop()
        {
            tuckTo = 1; clawTo = rearTo = 0; Sfx("rustle"); tele = .5f; yield return .5f; noPhysics = airborne = true; vx = vy = 0; Sfx("leap", 1.3f, .7f); Dust(cx, 16); float y0 = y, top = arena.y - 60; for (float t = 0, T = .45f / speedMul; t < T; t += D) { float k = t / T; y = Lerp(y0, top, 1 - (1 - k) * (1 - k)); inv = Min(1, .02f + k * 1.2f); yield return null; }
            inv = 1; hunting = true; harmful = hittable = false; float tx = In(bead.cx); var col = Warn(tx - 80, arena.y, 160, GY - arena.y, 1.1f); for (float t = 0, T = 1.1f / speedMul; t < T; t += D) { if (t < T - .36f) tx = Ap(tx, In(bead.cx), 6); col.box = new Box(tx - 80, arena.y, 160, GY - arena.y); x = tx - w / 2; yield return null; }
            harmful = hittable = true; Sfx("whip", 1.3f, .7f); float yEnd = GY - h; for (float v = 300; y < yEnd; v += 5200 * D) { y = Min(yEnd, y + v * D * speedMul); yield return null; }
            hunting = airborne = false; Sfx("slam", 1.5f, .8f); Shake(13, .5f); g.HitStop(.05f); g.cam.Kick(0, 7); Zone(tx - 80, GY - 70, 160, 70, .14f); Dust(tx, 24); fx.Bits(tx, GY - 6, 18, Rope, 460, -1.57f, 2.4f); if (phase >= 2) Barnacles(2);
            tuckTo = 0; open = 1; for (float t = 0, T = 1.6f / speedMul; t < T; t += D) { skitter = 1; yield return null; } skitter = open = 0;
            tuckTo = 1; yield return .25f; Sfx("rustle"); for (float t = 0, T = .35f / speedMul; t < T; t += D) { inv = 1 - t / T; y = yEnd - Sin(t / T * PI) * 60; yield return null; } inv = 0; y = yEnd; noPhysics = false; Shake(4); Dust(cx, 8); tuckTo = 0; yield return .5f;
        }
        /// Thimbles off the ceiling in waves; each fills the gaps of the last.
        void Barnacles(int waves) { float a = arena.x + 40, b = arena.x + arena.w - 40, S = 150, off = Rand(0, S); for (int k = 0; k < waves; k++) for (float X = a + off + k * S / 2; X < b; X += S) { float t = (.8f + k * .9f) / speedMul; marks.Add(new Mark { x = X, t = t }); WarnFloor(X - 14, 28, (t + .9f) * speedMul, 18); } }

        /// Columns of water in two sets, then the gaps between: stand where the last ones blew.
        IEnumerator Geysers()
        {
            FacePlayer(); rearTo = .3f; siphon = 1; clawTo = -.4f; tele = .5f; Sfx("charge"); yield return .4f; const float S = 160; float hgt = Min(230, GY - arena.y - 20), off = ((bead.cx - arena.x) % S + S) % S, end = arena.x + arena.w - 30; List<float> a = new List<float>(), b = new List<float>(); bool Ok(float X) => X > lo + 20 && X < hi - 20 && X < end && Abs(X - cx) > w / 2 + 10; for (float X = arena.x + 30 + (off + S / 2) % S; X < end; X += S) { if (Ok(X)) a.Add(X); if (Ok(X + S / 2)) b.Add(X + S / 2); }
            var seq = phase >= 3 ? new[] { a, b, a } : new[] { a, b }; float gap = phase >= 3 ? .62f : .75f, t0 = .75f; for (int i = 0; i < seq.Length; i++) foreach (float X in seq[i]) { float t = t0 + i * gap; spouts.Add(new Spout { x = X, warn = t / speedMul, h = hgt }); Warn(X - 28, GY - hgt, 56, hgt, t, Foam); }
            for (float t = 0, T = (t0 + (seq.Length - 1) * gap + .5f) / speedMul; t < T; t += D) { siphon = 1; yield return null; } open = 1; clawTo = 0; yield return .6f; open = rearTo = 0; yield return .3f;
        }

        /// Naked: a sideways rush that stops short, then snip-SNIP.
        IEnumerator Scuttle()
        {
            FacePlayer(); skitter = 1; tele = .3f; Sfx("rustle", 1.3f, 1.2f); yield return .3f; yield return Run(bead.cx - DirTo() * 150, 620, .8f); skitter = 0; FacePlayer(); clawTo = .55f; var r1 = new Box(Front(130), GY - 100, 130, 70); tele = .38f; Warn(r1.x, r1.y, r1.w, r1.h, .38f); yield return .38f; snip = 1; Sfx("slash", 1, 1.2f); Zone(r1.x, r1.y, r1.w, r1.h, .1f); yield return .16f;
            var r2 = new Box(Front(228), GY - 54, 228, 54); clawTo = .2f; tele = .4f; Warn(r2.x, r2.y, r2.w, r2.h, .4f); yield return .4f; clawTo = -1; Sfx("slash"); Zone(r2.x, r2.y, r2.w, r2.h, .12f); fx.Fluff(cx + facing * 170, GY - 6, 6, Foam, 240, -1.57f, 1.4f, .25f, .5f); open = 1; yield return .6f; open = clawTo = 0; yield return .25f; if (Rnd() < .4f) Chain("leap");
        }

        /// Naked: a crouch, a leap with both claws high, and down across the marked spot.
        IEnumerator LeapPincer()
        {
            FacePlayer(); rearTo = -.3f; clawTo = .5f; tele = .45f; Sfx("charge"); float tx = In(bead.cx); Warn(tx - 120, GY - 60, 240, 60, 1.15f); yield return .45f; rearTo = clawTo = 1; Sfx("leap"); Dust(cx, 10); airborne = true; yield return LeapTo(tx, 230, .7f); airborne = false; clawTo = -1; rearTo = 0; Sfx("slam", 1.2f); Shake(9, .35f); g.HitStop(.04f); Zone(tx - 120, GY - 60, 240, 60, .14f); Dust(tx, 20); open = 1; yield return .75f; open = clawTo = 0; yield return .3f;
        }

        // ================================================================= the turns of the fight
        IEnumerator Bellow()
        {
            noStagger = true; tuckTo = 0; rearTo = clawTo = 1; Sfx("bossRoar", 1.3f, .85f); Shake(8, .9f); g.cam.Punch(.7f); tele = .8f; var m = Mouth; fx.Fluff(m.x, m.y, 18, Foam, 300, -1.57f, 3, .35f, .8f); fx.Ring(m.x, m.y, 20, 320, .7f, Foam); var c = At(40, -560); fx.Bits(c.x, c.y, 16, Rope, 380); for (int i = 0; i < 6; i++) Fling(i < 4 ? "rope" : "thimble", c.x, c.y, .8f); yield return .9f; rearTo = 0; clawTo = -1; Sfx("slam"); Shake(6); Dust(cx + facing * 180, 12); yield return .3f; clawTo = 0; noStagger = false; Chain("geysers");
        }
        IEnumerator Shatter()
        {
            noStagger = true; tuckTo = .6f; tele = 1; Sfx("charge", 1.3f, .7f); for (float t = 0, T = 1 / speedMul; t < T; t += D) { x += Sin(t * 60) * 1.5f; if (Rnd() < .25f) { var q = At(Rand(-60, 300), Rand(-700, -300)); fx.Bits(q.x, q.y, 2, Rope, 260); } yield return null; }
            Sfx("glassHit", 1.4f, .7f); Sfx("bossRoar", 1.4f, 1.15f); Shake(12, .9f); g.cam.Punch(1); g.HitStop(.08f); g.hud.Flash(Foam.A(.35f), .3f); var c = At(140, -520); fx.Bits(c.x, c.y, 40, Rope, 620, 0, TAU, .3f, 1.1f); fx.Bits(c.x, c.y, 16, Css("#3f8f92"), 520, 0, TAU, .28f, 1); for (int i = 0; i < 18; i++) Fling(i % 4 == 3 ? "thimble" : "rope", c.x + Rand(-60, 60), c.y + Rand(-60, 60), Rand(.8f, 1.5f));
            wreck = Art.Put(g.actors, A_ + "wreck", Art.Prop + 1, U.W(Clamp(cx - facing * 90, arena.x + 150, arena.x + arena.w - 150), GY + 8), 1); wreck.flipX = facing > 0; wreck.color = new Color(.74f, .78f, .9f); naked = true; tucked = tuckTo = 0; rearTo = clawTo = 1; yield return .6f; yield return Run(cx + facing * 180, 500, .5f); rearTo = clawTo = 0; noStagger = false; yield return .3f;
        }

        /// An egg in a bubble. It drifts after Bead; a Bonk pops it, or it sinks and hatches.
        class Egg : Shot
        {
            readonly BrineMatron e; readonly float ph; readonly SpriteRenderer pic, halo; public Egg(BrineMatron e, float x, float y, float vx, float vy, float life) : base(e.g, x, y, vx, vy, new Opt { art = "none", r = 19, life = life, dmg = 1, quiet = true }) { this.e = e; hittable = true; ph = Rand(0, TAU); halo = Art.Put(tr, A_ + "egg.glow", Art.Actor + 7, default, .8f, 0, false); pic = Art.Put(tr, A_ + "egg", Art.Actor + 8, default, .95f); }
            public override void Step(float dt)
            {
                life -= dt; if (life <= 0) { Hatch(); return; } if (life < .9f) { vx *= 1 - 3 * dt; vy = Min(vy + 500 * dt, 260); } else { float dx = bead.cx + Cos(ph + age) * 46 - cx, dy = bead.cy - 30 + Sin(ph + age) * 34 - cy, d = Max(1, Hypot(dx, dy)); vx += dx / d * 110 * dt; vy += dy / d * 110 * dt - 20 * dt; float sp = Hypot(vx, vy); if (sp > 85) { float k = Max(85 / sp, 1 - 4 * dt); vx *= k; vy *= k; } }
                x += (vx + Sin(age * 4 + ph) * 20) * dt; y += vy * dt; if (y + h > e.GY) { y = e.GY - h; if (life < .9f) { Hatch(); return; } } if (room.Blocked(x + 4, y + 4, w - 8, h - 8)) { vy = Abs(vy) * .5f; vx *= -.5f; }
            }
            void Pop(Color c) { dead = true; g.fx.Ring(cx, cy, 6, 38, .25f, c); g.fx.Fluff(cx, cy, 5, c, 200, 0, TAU, .2f, .4f); g.fx.Bits(cx, cy, 6, c, 240); }
            public override bool OnBonk(float dmg, int dir) { if (dead) return false; Pop(Foam); g.snd.Play("splash", .9f, 1.4f); return true; } public override void OnHitPlayer() => Pop(Foam);
            void Hatch() { if (dead) return; Pop(Css("#ffe6c8")); if (e.mode != "fight" || e.dead || e.minions.FindAll(m => !m.dead).Count >= 3) return; var b = e.Summon("matron_brood", Mathf.FloorToInt(cx / 32), Mathf.FloorToInt(e.GY / 32) - 1); if (b != null) b.facing = bead.cx < cx ? -1 : 1; }
            public override void Render(float a, float dt) { base.Render(a, dt); bool late = life < 1.2f; float k = Sin(age * 6 + ph) * .05f; pic.transform.localScale = new Vector3(.95f * (1 + k), .95f * (1 - k), 1); pic.transform.localRotation = Quaternion.Euler(0, 0, Sin(age * 2 + ph) * 12); halo.color = Color.white.A(late ? .6f + .4f * Sin(age * 20) : .25f); }
        }

        // ================================================================= the puppet: drawing pixels, foot at 0,0, facing left
        static Vector2 P(float ax, float ay) => new Vector2(ax / 128, -ay / 128); static readonly Vector2 Lip = P(-186, -292), Hub = P(96, -403), Neck = P(-190, -190); float outK;
        Vector2 Wrist(out float ang)
        {   // the great claw's wrist, in drawing pixels, and how it points
            float c = claw, up = Max(0, c), dn = Max(0, -c), X = c >= 0 ? Lerp(-590, -450, up) : Lerp(-590, -650, dn), Y = c >= 0 ? Lerp(-200, -760, up) : Lerp(-200, -140, dn); ang = c >= 0 ? Lerp(4, -98, up) : Lerp(4, 0, dn); X -= reach * 460; Y -= reach * 150; ang -= Max(0, reach) * 4; Y -= rear * 30 * (1 - dn); return new Vector2(X, Y);
        }
        const float Big = 1.16f; static Vector2 Turn(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        /// A part of the crab: pulled small and close into the mouth of the shell when she tucks in.
        void Set(string n, Vector2 p, float rot, float sx_ = 1, float sy_ = 1) { var t = rig[n]; if (!t) return; float s = Lerp(.3f, 1, outK); t.localPosition = Vector2.Lerp(Lip + P(0, tucked * 40), p, outK); t.localRotation = Quaternion.Euler(0, 0, rot); t.localScale = new Vector3(sx_ * s, sy_ * s, 1); t.GetComponent<SpriteRenderer>().enabled = outK > .07f; }
        /// Two bones from a to b, bending upward (side 1) or down; both parts are drawn running left from their joint.
        void Limb(string upper, string lower, Vector2 a, Vector2 b, float l1, float l2, float side = 1)
        {
            l1 /= 128; l2 /= 128; var d = b - a; float L = Mathf.Max(.05f, d.magnitude), k = Mathf.Max(1, L / (l1 + l2) * 1.01f); l1 *= k; l2 *= k; L = Mathf.Max(L, Mathf.Abs(l1 - l2) * 1.01f); float bend = Mathf.Acos(Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2 * l1 * L), -1, 1)) * Mathf.Rad2Deg, dir = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; var j1 = a + Turn(new Vector2(l1, 0), dir + bend); var j2 = a + Turn(new Vector2(l1, 0), dir - bend); var j = j1.y > j2.y == side > 0 ? j1 : j2; Bone(upper, a, j, k); Bone(lower, j, b, k);
        }
        void Bone(string n, Vector2 a, Vector2 b, float k) { var d = b - a; float len = n[0] is 'f' or 'b' ? n[1] == 't' ? 238 : 476 : n == "arm1" ? 200 : n == "arm2" ? 190 : 150; Set(n, a, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 180, d.magnitude * 128 / len, Mathf.Lerp(1, 1 / k, .4f)); }

        protected override void Draw(float dt)
        {
            if (rig == null) return; float t = rig.Time; outK = Mathf.Clamp01(1 - tucked); bool hurt = stunned || mode == "dying" && dieT > 1.1f, moving = Mathf.Abs(vx) > 10 || skitter > 0; float flail = inv > .5f && outK > .2f || roll > .5f ? 1 : 0, breath = Mathf.Sin(t * 1.9f), shake = tele > 0 ? Mathf.Sin(t * 70) * 3 : 0, strain = open > 0 && inv <= 0 ? Mathf.Sin(t * 26) * 5 : 0;
            // legs: three a side, stepping under her or thrashing at the sky
            for (int b = 0; b < 2; b++) for (int i = 0; i < 3; i++)
            {
                float ph = walkT * 6 + i * 2.1f + b * 1.05f, lift = moving ? Mathf.Max(0, Mathf.Sin(ph)) * 70 : 0; var hip = new Vector2(-150 - i * 80 + b * 150, -205 - rear * 20 + fall * 70); var foot = new Vector2((b == 0 ? -60 - i * 230 : 330 - i * 190) - (moving ? Mathf.Cos(ph) * 56 : 0) + fall * (i - 1) * -130, -lift + 62 * outK * (1 - fall));
                if (flail > 0) { float q = Mathf.Sin(t * 22 + i * 1.7f + b); foot = new Vector2(-260 - i * 190 - q * 66 + b * 120, -520 - i * 40 + b * -60 + q * 70); } string s = b == 0 ? "f" : "b"; Limb(s + "t" + (i + 1), s + "s" + (i + 1), P(hip.x, hip.y), P(foot.x, foot.y), 238, 476);
            }
            // the head and everything on it nods about the neck
            float nod = rear * -9 + breath * .8f + (hurt ? 10 + Mathf.Sin(t * 5) * 4 : 0) + strain * .3f + (moving ? Mathf.Sin(walkT * 12) * 2 : 0); var off = P(shake + (reach > 0 ? -reach * 90 : 0), -rear * 80 + breath * 5 - fall * 20);
            foreach (var n in new[] { "stalk1", "stalk2", "dome", "beard", "mask1", "mask2", "mask3", "eyes.glow" }) { var p = rig[n]; if (!p) continue; bool on = !n.StartsWith("mask") || n[4] - '0' == stage; float r = p.localEulerAngles.z; var q = Neck + Turn((Vector2)p.localPosition - Neck, nod) * Big + off; if (n[0] == 's') r += (tele > 0 ? -6 : 0) * (n == "stalk1" ? 1 : -1) + (hurt ? (n == "stalk1" ? 38 : -34) : 0) + open * (n == "stalk1" ? 16 : -14); Set(n, q, nod + r, Big, Big); if (!on) p.GetComponent<SpriteRenderer>().enabled = false; }
            var eyes = rig.Sprite("eyes.glow"); eyes.color = (naked ? Css("#ffb07a") : Color.white).A(hurt ? .12f : tele > 0 ? 1 : .55f);
            // the small snips
            var sh = Neck + Turn(P(-330, -330) - Neck, nod) + off; float jab = snip; float cockd = tele > 0 && claw > .3f && claw < .7f ? 1 : 0; var sw = P(-585 - jab * 60 + cockd * 40, -455 - rear * 60 + jab * 205 - cockd * 30 + Mathf.Sin(t * 2) * 8); float sa = Mathf.Lerp(-18 + Mathf.Sin(t * 2) * 5, 8, jab) - rear * 30; var sd = sw - sh; Set("sarm", sh, Mathf.Atan2(sd.y, sd.x) * Mathf.Rad2Deg - 180, sd.magnitude * 128 / 150, 1); Set("spalm", sw, sa, 1.3f, 1.3f); Set("sblade", sw + Turn(P(-88, -34) * 1.3f, sa), sa - (jab > .5f ? 2 : 24 + 12 * Mathf.Sin(t * 3)), 1.3f, 1.3f);
            // the shears
            var so = Neck + Turn(P(-288, -210) - Neck, nod * .6f) + off; var wq = Wrist(out float wa); wq.x += strain; if (flail > 0) { wq = new Vector2(-560 + Mathf.Sin(t * 9) * 60, -560 + Mathf.Cos(t * 7) * 60); wa = -50 + Mathf.Sin(t * 8) * 16; } if (fall > 0) wa = Mathf.Lerp(wa, 0, fall); var wr = P(wq.x, wq.y); Limb("arm1", "arm2", so, wr, 200, 190); float gape = reach > .5f ? 4 : claw > .3f ? 46 : claw < -.3f ? 2 : 16 + 8 * Mathf.Sin(t * 2.5f); if (flail > 0) gape = 24 + 20 * Mathf.Sin(t * 14);
            // tucked in, they are the door
            float plug = tucked * tucked, s0 = Mathf.Lerp(.9f, .84f, plug); var pp = Vector2.Lerp(wr, P(-116, -66), plug); float pa = Mathf.LerpAngle(wa, -72, plug), ga = Mathf.Lerp(gape, 1, plug); foreach (var n in new[] { "palm", "blade" }) { var q = rig[n]; bool hinge = n == "blade"; q.localPosition = pp + (hinge ? Turn(P(-212, -76) * s0, pa) : Vector2.zero); q.localRotation = Quaternion.Euler(0, 0, pa - (hinge ? ga : 0)); q.localScale = Vector3.one * s0; }
            // eyes on stalks peep over the door
            if (outK < .5f) for (int i = 1; i < 3; i++) { var q = rig["stalk" + i]; float k = Mathf.Clamp01(1 - outK * 2), peep = mode == "dormant" ? Mathf.Clamp01(Mathf.Sin(t * .7f) * 3) : 1; q.GetComponent<SpriteRenderer>().enabled = true; q.localPosition = Vector2.Lerp(q.localPosition, P(-240 + i * 66, -330 - peep * 74), k); q.localScale = Vector3.one * Mathf.Lerp(q.localScale.x, .62f, k); }
            // the shell settles when she is in it, and rides her walk when she is not
            float ride = moving ? Mathf.Sin(walkT * 12) * 1.6f : breath * .5f, jolt = (siphon > 0 ? Mathf.Sin(t * 34) * 3 * siphon : 0) + (mode == "fight" && phase == 3 && !naked ? Mathf.Sin(t * 80) * 7 : 0); foreach (var n in new[] { "shell1", "shell2", "kelp", "brood", "brood.glow", "belly" }) { var q = rig[n]; if (!q) continue; var o = (Vector2)q.localPosition; q.localPosition = P(96, -200) + Turn(o - P(96, -200), ride) + P(jolt, tucked * 46 + (n == "belly" ? fall * 30 : -rear * 14)); q.localRotation *= Quaternion.Euler(0, 0, ride); }
            var bg = rig.Sprite("brood.glow"); bg.color = Color.white.A(.35f + .5f * brood + .12f * Mathf.Sin(t * 3));
            // over she goes: onto her back, or right over onto the spire
            float an = inv > 0 ? -139 * Ease(inv) : roll * (naked ? -52 : -58), hop = inv > 0 ? inv * 330 : roll * (naked ? -150 : 6); float stand = 62 * outK * (1 - fall) * (1 - Mathf.Clamp01(inv * 3)) * (1 - roll); var R = rig.root; hop += stand; R.localRotation = Quaternion.Euler(0, 0, an); R.localPosition = Hub + P(0, -hop) - Turn(Hub, an);
            int want = inv > .5f ? Art.Fill - 2 : Art.Actor + 1; if (want != order) { order = want; R.GetComponent<SortingGroup>().sortingOrder = want; SortingGroup.UpdateAllSortingGroups(); }
            shadow.transform.position = U.W(Shown(1).x + w / 2, GY - 1); float hk = Mathf.Clamp01((GY - h - y) / 700); shadow.transform.localScale = new Vector3(Mathf.Lerp(2, hunting ? 1.5f : 1, hk), 1, 1); shadow.color = Color.white.A(mode == "dying" ? 0 : hunting ? .95f : .6f * (1 - hk));
            foreach (var p in pics) { float k = p.t / p.life; p.r.transform.position = U.W(p.x + (p.kind == "foam" ? p.vx * p.t : 0), p.y); switch (p.kind) { case "tide": p.r.transform.localScale = new Vector3(.9f * Mathf.Lerp(.4f, 1, k), .9f * k * k, 1); break; case "spout": { float up = Mathf.Min(1, p.t * 14) * (k > .75f ? 1 - (k - .75f) * 3.2f : 1); p.r.transform.localScale = new Vector3(1.05f * (1 + Mathf.Sin(p.t * 50) * .05f), p.k * up, 1); break; } case "foam": p.r.transform.localScale = Vector3.one * p.k * Mathf.Sin(k * PI); break; default: p.r.transform.localScale = Vector3.one * p.k * .8f; p.r.transform.localRotation = Quaternion.Euler(0, 0, p.rot * p.t); p.r.color = Color.white.A(Mathf.Clamp01((1 - k) * 3)); break; } }
        }
        static float Ease(float k) => k * k * (3 - 2 * k);
    }
}
