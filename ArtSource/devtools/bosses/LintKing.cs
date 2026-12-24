using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Lint King, Sovereign of Fluff: everything ever swept under the rug, grown fat and crowned with a thimble. He fences
    /// with a needle, sneezes his court into being, rolls up the floor to grow, and cannot bear to lose his hat.
    [BossId("lintking")]
    public class LintKing : Boss
    {
        const string A_ = "boss/lintking."; static readonly Color Lint = Palette.Css("#a79cb6"), Wine = Palette.Css("#a03350"), Gilt = Palette.Css("#ffe08a"), Silver = Palette.Css("#dfe3f4");
        static readonly string Page = DB.Minion("{\"id\":\"lk_courtier\",\"name\":\"Lint Courtier\",\"hp\":18,\"dmg\":1,\"size\":[30,28],\"behavior\":\"hopper\",\"params\":{\"interval\":1.0,\"vx\":200,\"vy\":560,\"sight\":900},\"weight\":1,\"journal\":\"A pinch of the Lint King, plucked from his own robes and told to be loyal. It is very loyal. It is also mostly hair.\",\"kills\":10}");
        /// Hands are pixels forward of and above his feet; `ang` is the needle, tip up; `bx, by` the empty hand.
        class Pose { public float hx = 80, hy = 38, ang = 24, bx = 66, by = 74, lean, sq, puff, head, mouth, brow, open, fan, spin; public void Ease(Pose t, float k, float slow) { void E(ref float v, float to, float q) => v += (to - v) * q; E(ref hx, t.hx, k); E(ref hy, t.hy, k); E(ref ang, t.ang, k); E(ref bx, t.bx, k); E(ref by, t.by, k); E(ref lean, t.lean, k); E(ref head, t.head, k); E(ref mouth, t.mouth, k); E(ref sq, t.sq, slow); E(ref puff, t.puff, slow); E(ref brow, t.brow, slow); E(ref open, t.open, slow); E(ref fan, t.fan, slow); E(ref spin, t.spin, slow); } }
        readonly Pose p = new Pose(), q = new Pose(); float rate = 12, mass = 1, massT = 1, rollAng, rollV, wake, barkT, fray, wild, sweep; bool curl, floating, spinning, snag, crownOn = true;
        class Hat { public float x, y, vx, vy, rot, vr; public bool landed, held; } Hat hat; float fumble = -1;
        class Mark { public SpriteRenderer r; public float t, life; public Vector3 s; } readonly List<Mark> marks = new List<Mark>();
        readonly Dictionary<string, SpriteRenderer> by = new Dictionary<string, SpriteRenderer>(); readonly SpriteRenderer hatPic, shade; readonly SpriteRenderer[] stars, junk; readonly List<GameObject> mine = new List<GameObject>();

        public LintKing(Game g, Marker m) : base(g, m, new BossCfg { id = "lintking", music = "boss_optional", w = 150, h = 150, stagger = 72, staggerWindow = 2.4f, staggerTime = 1.5f, glints = 220, introTime = 2.7f, warn = new Color(1, .93f, .78f) })
        {
            if (dead) return; Flat(); trigger = new Box(cx - 420, arena.y, 840, arena.h); p.sq = q.sq = 1; p.hy = q.hy = 20; p.ang = q.ang = -8;
            SpriteRenderer Own(string n, int order, float k = 1) { var r = Art.Put(g.actors, n, order, default, k); r.enabled = false; mine.Add(r.gameObject); return r; }
            hatPic = Own(A_ + "crown", Art.Actor + 4, .95f); shade = Own(A_ + "shadow", Art.Actor - 2); stars = new SpriteRenderer[3]; for (int i = 0; i < 3; i++) stars[i] = Own("shot/lintking_star", Art.Actor + 9, .8f); junk = new SpriteRenderer[7]; for (int i = 0; i < 7; i++) junk[i] = Own(i == 6 ? "shot/lintking_thimble" : i == 5 ? "shot/lintking_star" : "shot/lintking_btn" + i % 4, Art.Actor + 7, i == 6 ? .6f : .8f);
            if (rig != null) foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) { string n = r.name.Substring(A_.Length); if (!by.TryAdd(n, r)) by[n + "_"] = r; } Funnel();
        }
        /// The fight happens on the level floor: the dune at the end of the room is out of bounds for him.
        void Flat()
        {
            int row = Mathf.RoundToInt(groundY / 32) - 1, a = Mathf.FloorToInt(cx / 32), b = a; bool Ok(int t) { char c = room.At(t, row); return t > 0 && t < room.w - 1 && !Room.Solid(c) && c != '/' && c != '\\' && !Room.Solid(room.At(t, row - 1)) && Room.Solid(room.At(t, row + 1)) && !room.markers.Exists(k => k.kind == "gate" && k.tx == t); }
            while (Ok(a - 1)) a--; while (Ok(b + 1)) b++; arena = new Box(a * 32, arena.y, (b - a + 1) * 32, groundY - arena.y);
        }
        public override void Gone() { foreach (var o in mine) if (o) Kit.Kill(o); foreach (var m in marks) if (m.r) Kit.Kill(m.r.gameObject); if (front) Kit.Kill(front); if (back) Kit.Kill(back); }

        // ================================================================= body
        float GY => groundY; float By => y + h; float Lo => arena.x; float Hi => arena.x + arena.w; float F => speedMul / 60; float R => 62 * mass; float BodyY => By - (curl ? R : 76 + p.puff * 20); float Sky => Max(arena.y + 24, GY - 405); float In(float X, float pad) => Clamp(X, Lo + pad, Hi - pad);
        static bool Roll(float chance) => Rnd() < chance; float Fwd(float d) => cx + facing * d; Vector2 Face => new Vector2(Fwd(24), By - 100);
        /// One royal utterance at a time, in chalk with an ink shadow so it can be read against the sky.
        void Bark(string s, float size = 15)
        {
            if (words == null) { words = new TextMesh[5]; var font = Resources.Load<Font>("Fonts/IMFeENrm28P"); for (int i = 0; i < 5; i++) { var t = Kit.Node("bark", g.actors); mine.Add(t.gameObject); var m = t.gameObject.AddComponent<TextMesh>(); m.font = font; m.fontSize = 72; m.anchor = TextAnchor.MiddleCenter; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = Art.Front + (i == 4 ? 1 : 0); words[i] = m; } }
            foreach (var m in words) { m.text = s; m.characterSize = size * .0078f; } barkT = 1.25f;
        }
        TextMesh[] words; void Say(float dt)
        {
            if (words == null) return; float a = Mathf.Clamp01(barkT * 3.2f), k = 1.25f - barkT; var at = U.W(Fwd(10), By - (curl ? 165 : 226 + p.puff * 34 + p.spin * 110) - k * 14); for (int i = 0; i < 5; i++) { var m = words[i]; m.gameObject.SetActive(barkT > 0); m.transform.position = at + (i < 4 ? new Vector3(i % 2 * .09f - .045f, i / 2 * .09f - .06f, 0) : Vector3.zero); m.transform.localScale = Vector3.one * (k < .1f ? .6f + k * 4.6f : 1.06f - Mathf.Min(.06f, (k - .1f) * .6f)); m.color = (i == 4 ? Palette.Css("#fff3d6") : Palette.Css("#1a0a14")).A(a); }
        }
        void Fuzz(float X, float Y, int n, float sp = 300, float ang = -1.57f, float spread = TAU) { fx.Fluff(X, Y, n, Lint, sp, ang, spread, .42f, .9f); fx.Bits(X, Y, n / 3, Pick(Lint, Wine, Palette.Css("#7f93bd"), Palette.Css("#d6c890")), sp, ang, spread, .16f, .8f); }
        void Trail(string art, float X, float Y, float k, float life, bool lit = false) { var r = Art.Put(g.actors, art, Art.Actor + 8, U.W(X, Y), k, 0, lit); if (facing > 0) r.flipX = true; marks.Add(new Mark { r = r, life = life, s = r.transform.localScale }); }
        public override IEnumerable<Box> HurtBoxes()
        {
            if (curl) { yield return new Box(cx - R * .92f, By - R * 1.92f, R * 1.84f, R * 1.88f); yield break; } float k = 1 + p.puff * .3f, l = p.spin * 120; yield return new Box(cx - 68 * k, By - 148 * k - l, 136 * k, 146 * k); if (crownOn) yield return new Box(Fwd(8) - 26, By - 196 * k - l, 52, 60);
        }
        public override IEnumerable<Box> HitBoxes()
        {
            if (!stunned && p.open < .5f && fumble < 0 && mode == "fight") { float k = curl ? .84f * R / 62 : 1 + p.puff * .25f; if (curl) yield return new Box(cx - R * .8f, By - R * 1.8f, R * 1.6f, R * 1.7f); else yield return new Box(cx - 54 * k, By - 132 * k, 108 * k, 128 * k); } foreach (var z in hits) yield return z;
        }
        public override void Hurt(float dmg, int dir, string src) { bool soft = p.open > .5f || fumble >= 0; if (soft && mode == "fight") fx.Fluff(cx, BodyY, 8, Lint, 320); base.Hurt(dmg, dir, src); }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; rate += (12 - rate) * U.Damp(5, dt); p.Ease(q, U.Damp(rate, dt), U.Damp(11, dt)); mass += (massT - mass) * U.Damp(4, dt); barkT -= dt; fray = Mathf.MoveTowards(fray, phase > 1 ? 1 : 0, dt); wild = Mathf.MoveTowards(wild, phase > 2 && !crownOn || mode == "dying" ? 1 : 0, dt * 2);
            if (curl) rollAng += rollV * dt / Max(30, R); if (mode == "fight") x = Clamp(x, Lo, Hi - w); Fall(dt);
        }
        void Fall(float dt)
        {   // the crown, when it is not on his head
            var c = hat; if (c == null || c.landed || c.held) return; c.vy += 1600 * dt; c.x += c.vx * dt; c.y += c.vy * dt; c.rot += c.vr * dt; if (c.x < Lo + 24 || c.x > Hi - 24) { c.vx *= -.6f; c.x = In(c.x, 24); } if (c.y < GY - 4) return; c.y = GY - 4; Sfx("clink", 1, .9f); fx.Spark(c.x, c.y, 5, Silver, 260); if (Abs(c.vy) > 240) { c.vy *= -.4f; c.vx *= .6f; c.vr *= -.5f; } else { c.landed = true; c.rot = .42f; c.vx = 0; }
        }
        void Doff() { hat = new Hat { x = Fwd(8), y = By - 140, vx = (cx < arena.x + arena.w / 2 ? 1 : -1) * Rand(380, 560), vy = -640, vr = 9 }; crownOn = false; Sfx("clink", 1.3f); fx.Spark(hat.x, hat.y, 10, Silver, 420); }

        protected override void Idle(float dt) { q.sq = 1; q.hy = 20; q.ang = -8; q.hx = 84; if (Roll(.011f)) fx.Text(cx + 60 * facing, By - 150, "z", Palette.Css("#fff3d6"), 16); }
        protected override void OnStart() { FacePlayer(); q.sq = .6f; }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; wake = Mathf.MoveTowards(wake, t > .4f ? 1 : 0, dt * 3); if (At(.35f)) { Sfx("rustle", 1.5f, .7f); q.sq = -.2f; q.brow = 1; Fuzz(cx, GY - 10, 16, 260, -1.57f, 2.6f); }
            if (At(.9f)) { Sfx("bell", 1.2f); Sfx("bossRoar", .8f, 1.15f); Bark("WHO DARES WAKE THE KING?", 17); Shake(7, .8f); g.cam.Punch(1); Raise(); q.puff = .45f; q.fan = 1; q.mouth = 1; q.brow = 0; q.sq = -.1f; fx.Ring(cx, BodyY, 30, 340, .8f, Gilt); Fuzz(cx, BodyY, 22, 460); } if (At(1.9f)) { Rest(); q.ang = 0; q.hx = 92; q.hy = 70; Sfx("clink", 1, 1.2f); }
        }
        void Raise() { q.hx = 104; q.hy = 128; q.ang = 70; rate = 22; }
        void Rest() { q.hx = 80; q.hy = 38; q.ang = 24; q.bx = 66; q.by = 74; q.lean = q.sq = q.puff = q.head = q.mouth = q.brow = q.open = q.fan = q.spin = 0; if (phase > 2 && !crownOn) q.brow = .7f; }
        protected override void OnInterrupt()
        {
            curl = floating = spinning = snag = noStagger = false; rollV = 0; tele = 0; Rest(); if (hat != null && hat.held) { hat = null; Doff(); } fumble = -1; if (phase >= 3 && crownOn && mode == "fight") Doff();
        }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? Rage() : Uncrowned()); Chain(n == 2 ? "balloon" : "tornado"); }
        protected override void OnHurt(float dmg, string src) { if (fumble >= 0) fumble += dmg; }
        protected override IEnumerator Staggered()
        {   // flat on his back
            stunned = true; Sfx("bossHit", 1.5f); Sfx("land", 1.2f, .7f); g.SlowMo(.3f, .3f); Shake(8); Fuzz(cx, BodyY, 26, 420); q.sq = 1; q.open = 1; q.head = -.6f; q.brow = 1; q.mouth = .5f; q.hx = 96; q.hy = 14; q.ang = -4; q.by = 20; q.bx = 90; yield return cfg.staggerTime; stunned = false; Rest(); Squash(.9f, 1.12f); yield return .25f;
        }
        IEnumerator Rage()
        {
            noStagger = true; FacePlayer(); Raise(); q.puff = .6f; q.fan = q.mouth = 1; tele = .9f; Sfx("bossRoar", 1.3f); Shake(9, .8f); g.cam.Punch(1); Bark("HOW DARE YOU!", 20); if (DistX() < 170) bead.Knock(DirTo() * 420, .15f); yield return .6f; fray = 1; Sfx("slash", 1.3f, .7f); Sfx("phase"); g.SlowMo(.3f, .35f); fx.Bits(Fwd(-70), BodyY, 44, Wine, 560, -1.57f, TAU, .36f, 1.2f); Fuzz(cx, BodyY, 18, 460); fx.Ring(cx, BodyY, 30, 300, .7f, Gilt); yield return .5f; Rest(); noStagger = false; yield return .2f;
        }
        IEnumerator Uncrowned()
        {
            noStagger = true; q.open = q.mouth = q.brow = 1; q.sq = .5f; q.head = -.6f; q.by = 150; q.bx = 40; Sfx("bossRoar", 1.4f, .85f); Shake(11, .9f); g.SlowMo(.25f, .5f); g.cam.Punch(1); if (crownOn) Doff(); massT = Max(.84f, massT - .14f); wild = 1; Fuzz(cx, BodyY, 46, 560); fx.Spark(cx, BodyY + 40, 20, Palette.Candle, 380); fx.Ring(cx, BodyY, 30, 320, .8f, Palette.Candle); Bark("MY CROWN!!", 22); yield return 1f; Rest(); noStagger = false; yield return .2f;
        }
        protected override void OnDeath() { OnInterrupt(); q.head = -.7f; q.open = q.mouth = q.brow = 1; q.puff = .5f; q.hy = 130; q.ang = 50; q.by = 150; if (crownOn) Doff(); foreach (var m in marks) m.t = m.life; g.cam.focus = new Vector2(cx, By - 90); g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; Fuzz(cx, By - 70, 60, 620); g.hud.Banner("The King is swept away", "Long live whatever settles next."); }

        protected override void Think(float dt)
        {
            foreach (var m in minions) if (!m.dead && m.age > 14) m.Die();
            if (curl && Abs(rollV) > 10 && By > GY - 6) { if (Roll(.6f)) fx.Dust(cx + Rand(-30, 30), GY, 1, look.dust, 160); if (Roll(.5f)) fx.Bits(cx + Rand(-30, 30), GY - 6, 1, Lint, 260, rollV > 0 ? -2.6f : -.5f, 1); } if (Roll(phase > 1 ? .1f : .04f)) fx.Fluff(cx + Rand(-60, 60), BodyY + Rand(-50, 50), 1, Lint, 40, -1.57f, 2, .16f, 1.5f); if (phase > 2 && Roll(.15f)) fx.Spark(Fwd(-11), By - 40, 1, Palette.Candle, 70, -1.57f, 2, .1f, .7f);
        }

        // ================================================================= what he throws
        /// A royal button. Bonk it back and it flies home and hurts.
        class Button : Shot
        {
            readonly LintKing k; bool back; public Button(LintKing k, float x, float y, Vector2 v, float grav, float life, int bounce, float r = 12) : base(k.g, x, y, v.x, v.y, new Opt { gravity = grav, life = life, bounce = bounce, r = r, parry = true, art = "shot/lintking_btn" + Random.Range(0, 4), color = "#ffffff", noScale = true }) { this.k = k; }
            public override void Step(float dt) { base.Step(dt); if (dead || !friendly) return; if (!back) { back = true; damage = 34; o.gravity = 0; o.bounce = 0; o.ignoreWalls = true; life = 1.4f; } float a = Atan2(k.BodyY - cy, k.cx - cx); vx = Cos(a) * 980; vy = Sin(a) * 980; g.fx.Spark(cx, cy, 1, Gilt, 60); }
            public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount > 0) tr.GetChild(0).localRotation = Quaternion.Euler(0, 0, -age * 520 * (vx < 0 ? -1 : 1)); if (!friendly && Rnd() < dt * 7) g.fx.Spark(cx + 6, cy - 6, 1, Color.white, 20, 0, TAU, .12f, .2f); }
        }
        /// A clot of dust: rushes out, hangs, thins away. In a sneeze, some of them open their eyes.
        class Puff : Shot
        {
            readonly SpriteRenderer[] rs; readonly float size, turn = Rand(-60, 60), full; readonly Transform eyes; public Puff(LintKing k, float x, float y, float vx, float vy, float r, float life, float accel, bool page) : base(k.g, x, y, vx, vy, new Opt { art = "shot/lintking_puff", r = r, pierce = true, ignoreWalls = true, accel = accel, life = life, color = "#ffffff", noScale = true })
            {
                full = life; rs = tr.GetComponentsInChildren<SpriteRenderer>(); foreach (var s in rs) if (s.name == "fx/soft") s.enabled = false; size = 1; if (!page) return; eyes = Art.Put(tr, "shot/lintking_gaze", Art.Actor + 10, new Vector2(0, .05f), r / 34, 0, false).transform; eyes.gameObject.SetActive(false);
                o.onDie = _ => { if (k.mode == "fight" && k.minions.FindAll(m => !m.dead).Count < 3) k.Page1(k.In(cx, 30), k.bead.cx < cx ? -1 : 1); };
            }
            public override void Step(float dt) { base.Step(dt); if (life < .2f) harmful = false; }
            public override void Render(float a, float dt) { base.Render(a, dt); float k = Mathf.Clamp01(age * 5) * (.94f + Sin(age * 7) * .05f), fade = eyes ? 1 : Mathf.Clamp01(life / .24f); var pic = tr.GetChild(0); pic.localRotation = Quaternion.Euler(0, 0, age * turn); pic.localScale = Vector3.one * (.45f + .55f * k) * (eyes && life < .3f ? .6f + life * 1.3f : .7f + .3f * fade); foreach (var s in rs) s.color = Color.white.A(fade); if (eyes) eyes.gameObject.SetActive(age > full * .45f); }
        }
        void Page1(float X, int f, float up = 0) { var m = Summon(Page, Mathf.FloorToInt(X / 32), Mathf.FloorToInt((GY - 1) / 32)); if (m == null) return; m.facing = f; if (up != 0) m.vy = up; Fuzz(X, GY - 14, 6, 200); }
        int Court => minions.FindAll(m => !m.dead).Count;

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = phase > 1, P3 = phase > 2; yield return new Attack("fence", Fence, d < 340 ? 3.2f : .4f); yield return new Attack("sneeze", Sneeze, d < 520 ? 2.2f : 1); yield return new Attack("buttons", Buttons, d > 260 ? 2.4f : 1.1f); yield return new Attack("roll", Rolling, 2); yield return new Attack("court", Shed, 1.1f, () => Court < (P2 ? 3 : 2) && massT > .8f);
            yield return new Attack("balloon", Balloon, 2.2f, () => P2); yield return new Attack("tornado", Tornado, 2, () => P3); yield return new Attack("reclaim", Reclaim, 2.8f, () => P3 && hat != null && hat.landed && !crownOn); yield return new Attack("coronation", Coronation, 0); yield return new Attack("rage", Rage, 0); yield return new Attack("uncrowned", Uncrowned, 0); yield return new Attack("approach", Approach, d > 380 ? 1.3f : 0);
        }
        IEnumerator Approach() { FacePlayer(); q.head = .4f; q.lean = .4f; for (float t = 0; t < .7f && DistX() > 230; t += 1 / 60f) { x = Clamp(x + facing * (250 + phase * 30) * F, Lo, Hi - w); yield return null; } q.head = q.lean = 0; if (DistX() < 340) Chain("fence"); }

        const float Tip = 53, Reach = 215;
        IEnumerator Fence()
        {   // thrust, thrust, a held breath, then the whole length of him. The needle sticks in the floor.
            FacePlayer(); tele = .5f; Sfx("rustle"); if (Roll(.35f)) Bark(Pick("En garde!", "Have at thee!", "A lesson in manners!"));
            for (int i = 0; i < 2; i++)
            {
                FacePlayer(); int f = facing; float Y = Clamp(bead.cy, GY - 140, GY - 22), H = GY - Y, wind = i > 0 ? .34f : .5f; tele = wind; q.hx = 22; q.hy = H; q.ang = 0; q.lean = -.8f; q.sq = .15f; q.by = 120; q.bx = 40; rate = 20; float c1 = Clamp(cx + f * 36, Lo + w / 2, Hi - w / 2), xa = c1 + f * Tip, zx = f > 0 ? xa : xa - Reach; Warn(zx, Y - 17, Reach, 34, wind); yield return wind;
                Sfx("thrust", 1.2f, i > 0 ? 1.12f : 1); rate = 46; q.hx = 103; q.lean = 1; q.sq = -.1f; yield return Lunge(f, 36, .06f); Zone(zx, Y - 15, Reach, 30, .12f); Trail("shot/lintking_lance", zx + Reach / 2, Y, Reach / 200, .15f); fx.Spark(f > 0 ? zx + Reach : zx, Y, 6, Silver, 420, f > 0 ? 0 : PI, .8f); g.cam.Kick(f * 3, 0); yield return .14f; q.lean = 0; q.hx = 70; yield return .06f;
            }
            FacePlayer(); int d = facing; float y0 = GY - 40, dist = Clamp(DistX() - 40, 160, 380); { float room_ = d > 0 ? Hi - w / 2 - cx : cx - Lo - w / 2; dist = Min(dist, room_); } q.hx = -34; q.hy = 42; q.ang = 0; q.lean = -1.6f; q.sq = .6f; q.head = .3f; q.brow = 0; q.by = 135; q.bx = 20; rate = 16; tele = .72f; Sfx("charge"); float a = cx + d * Tip, z = a + d * (dist + Reach); Warn(Min(a, z), y0 - 20, Abs(z - a), 40, .72f); yield return .72f;
            rate = 50; q.hx = 103; q.lean = 1.3f; q.sq = -.35f; q.head = 0; Sfx("slash", 1.3f); g.cam.Kick(d * 6, 0); float sx0 = x, T = .24f / speedMul; for (float t = 0; t < T; t += 1 / 60f) { float k = Min(1, t / T), e = 1 - (1 - k) * (1 - k); x = Clamp(sx0 + d * dist * e, Lo, Hi - w); float xa = cx + d * Tip; hits.Add(new Box(d > 0 ? xa : xa - Reach, y0 - 17, Reach, 34)); if ((int)(t * 30) % 2 == 0) fx.Dust(Fwd(-50), GY, 1, look.dust, 200); fx.Spark(Fwd(Tip + Reach), y0, 1, Silver, 300, d > 0 ? PI : 0, .8f); yield return null; }
            Trail("shot/lintking_lance", Fwd(Tip + Reach / 2 - 40), y0, Reach / 160, .2f); snag = true; rate = 24; q.hx = 84; q.hy = 60; q.ang = -21; q.lean = .4f; q.sq = .25f; q.open = 1; q.brow = .8f; q.bx = 92; q.by = 58; Sfx("clink", 1.3f, .8f); Shake(4, .2f); fx.Bits(Fwd(236), GY - 4, 10, look.dust, 320, -1.57f, 1.6f); fx.Dust(Fwd(236), GY, 6, look.dust, 160);
            if (phase > 1 && bead.cy < y + 20 && DistX() < 240)
            {   // you went over him: he tears it free, upward
                yield return .28f; snag = false; q.open = 0; q.brow = 0; FacePlayer(); int f = facing; rate = 18; q.hx = 66; q.hy = 26; q.ang = -20; q.sq = .5f; q.lean = -.4f; tele = .4f; Sfx("rustle", 1.2f, 1.2f); float rx = f > 0 ? cx - 20 : cx - 200; Warn(rx, GY - 320, 220, 240, .4f); yield return .4f;
                Sfx("slash", 1.4f, 1.1f); rate = 40; q.hx = 74; q.hy = 142; q.ang = 82; q.sq = -.4f; q.lean = 0; yield return .03f; Zone(rx, GY - 320, 220, 240, .12f); Trail("shot/lintking_arc", cx, GY - 116, 2.02f, .2f); Shake(4, .2f); q.open = 1; yield return .55f;
            }
            else yield return .9f - phase * .08f;
            snag = false; Rest(); yield return .15f;
        }

        IEnumerator Sneeze()
        {
            int times = phase > 2 ? 2 : 1; for (int s = 0; s < times; s++)
            {
                FacePlayer(); int f = facing; float x0 = cx + f * 26, T = s > 0 ? .75f : 1; Warn(f > 0 ? x0 : x0 - 600, GY - 140, 600, 140, T + .16f); tele = T; for (int k = 0; k < 3; k++) { q.head = (k + 1) / 3f; q.puff = .16f * (k + 1); q.sq = -.12f * k; q.lean = -.35f * (k + 1); q.mouth = .2f + .2f * k; q.brow = .3f * (k + 1); q.by = 90 + k * 8; q.bx = 52; Squash(.97f, 1.04f); Bark(k < 2 ? "ah…" : "AH—", 14 + k * 3); Sfx("rustle", .9f, 1 + k * .15f); yield return T / 3; }
                yield return .14f; rate = 44; q.head = -1; q.puff = 0; q.sq = .5f; q.lean = 1.5f; q.mouth = 1; q.brow = 0; q.by = 40; q.bx = 20; Bark("CHOO!", 26); Sfx("burst", 1.5f); Sfx("spit", 1.3f, .7f); Shake(9, .35f); g.cam.Kick(-f * 7, 0); Squash(1.15f, .86f); float mx = Fwd(48);
                for (int row = 0; row < 2; row++) for (int i = 0; i < 4; i++) { float d = 150 + i * 125 + row * 40, yy = GY - (row == 0 ? 36 : 100); bool page = phase > 1 && row == 0 && i == 3 - s && Court < 3; g.Add(new Puff(this, mx, yy + Rand(-4, 4), f * d * 2.24f, 0, 32 + i % 2 * 5, 1.4f + i * .08f, -2.2f, page)); }
                Fuzz(mx, GY - 74, 24, 620, f > 0 ? 0 : PI, .8f); yield return Lunge(-f, 54, .22f); q.sq = q.lean = 0; if (s < times - 1) { q.head = q.mouth = 0; yield return .3f; continue; }
                q.open = 1; q.brow = .8f; q.head = -.3f; q.mouth = .15f; q.by = 88; q.bx = 60; for (int k = 0; k < 2; k++) { yield return .42f; Squash(.98f, 1.03f); if (k == 0) Sfx("rustle", .6f, 1.4f); } Rest();   // sniffling
            }
        }

        IEnumerator Buttons()
        {
            for (int v = 0; v < (phase > 1 ? 2 : 1); v++)
            {
                FacePlayer(); q.bx = 24; q.by = 172; q.lean = -.6f; q.head = .3f; q.hy = 34; q.ang = -6; tele = .45f; Sfx("rustle"); if (v == 0) Bark(Pick("Catch!", "A royal gift!", "For you, peasant!")); float px = bead.cx; int n = v > 0 ? 2 : 3 + (phase > 2 ? 1 : 0); var xs = new List<float>(); for (int i = 0; i < n; i++) xs.Add(In(px + (i - (n - 1) / 2f) * 150, 30)); const float T = .85f, G = 1300; foreach (var X in xs) WarnFloor(X - 22, 44, .45f + T * speedMul, 26);
                yield return .45f; rate = 36; q.bx = 104; q.by = 118; q.lean = .8f; q.head = -.2f; q.mouth = .5f; Sfx("throw", 1.2f); float sx = Fwd(48), sy = By - 158; foreach (var X in xs) g.Add(new Button(this, sx, sy, ArcVel(sx, sy, X, GY - 12, T, G), G, T + .9f, phase > 1 ? 1 : 0)); fx.Spark(sx, sy, 8, Gilt, 300, facing > 0 ? -.6f : -2.5f, 1); yield return .35f;
            }
            Rest(); q.open = .7f; q.bx = 92; q.by = 60; q.head = .4f; yield return .7f; Rest();   // he watches them land, very pleased
        }

        IEnumerator Rolling()
        {   // curls up, gathers the floor, runs up the far end, hangs over you and drops
            FacePlayer(); int d = facing; q.sq = .8f; tele = .7f; Sfx("rustle", 1.3f, .8f); if (Roll(.5f)) Bark("Sweep them UP!"); float edge = d > 0 ? Hi : Lo; Warn(Min(cx, edge), GY - 150, Abs(edge - cx), 150, .7f); yield return .12f; curl = true; Fuzz(cx, By - 60, 16, 320); Squash(1.2f, .8f); Sfx("charge"); rollV = d * 260; yield return .58f;
            Sfx("dash", 1.2f, .8f); float sp = (520 + phase * 60) * speedMul, m0 = massT, D = Max(1, Abs(edge - cx)); rollV = d * sp; for (float t = 0; t < 4; t += 1 / 60f) { x = Clamp(x + d * sp / 60, Lo, Hi - w); massT = mass = Min(1.22f, m0 + .24f * Mathf.Clamp01(1 - Abs(edge - cx) / D)); if (x <= Lo || x >= Hi - w) break; if ((int)(t * 6) != (int)((t - 1 / 60f) * 6)) Sfx("rustle", .5f, .6f); yield return null; }
            Shake(7, .3f); Sfx("slam", 1.2f); Fuzz(cx + d * 60, GY - 60, 14, 340); Squash(.75f, 1.2f); noPhysics = true; float ty = Sky + R * 2 - h; rollV = d * 400; yield return GlideTo(Clamp(x - d * 60, Lo, Hi - w), ty, .5f, "out"); noPhysics = true;
            float sw = R * 2 + 10, tx = In(bead.cx, sw / 2), hang = .85f - phase * .08f; var mark = Warn(tx - sw / 2, GY - 40, sw, 40, hang + .4f); float hx0 = x; for (float t = 0; t < hang; t += F) { tx = In(bead.cx, sw / 2); mark.box.x = tx - sw / 2; x = Lerp(hx0, tx - w / 2, Mathf.SmoothStep(0, 1, t / hang)); y = ty + Sin(t * 9) * 3; yield return null; }
            tele = .4f; float x1 = tx - w / 2; for (float t = 0; t < .4f; t += F) { x = Lerp(x, x1, .25f) + Sin(t * 70) * 2; yield return null; } Sfx("leap", 1.2f, .8f); rollV = -d * 600; yield return GlideTo(Clamp(x1, Lo, Hi - w), GY - h, .32f, "in"); noPhysics = false; vy = 0; rollV = 0; Sfx("slam", 1.6f, .85f); Shake(12, .4f); g.cam.Kick(0, 7); g.HitStop(.05f); Zone(tx - sw / 2, GY - 70, sw, 70, .14f); fx.Dust(cx, GY, 18, look.dust, 340);
            curl = false; rollAng = 0; massT = Max(1, mass - .12f); Fuzz(cx, By - 60, 34, 480); Squash(1.25f, .72f); if (phase > 1) foreach (int s in new[] { -1, 1 }) if (Court < 3) Page1(In(cx + s * 115, 30), s); q.open = 1; q.sq = .55f; q.brow = 1; q.mouth = .4f; q.head = -.3f; q.hx = 92; q.hy = 16; q.ang = -4; yield return 1.25f - phase * .1f; Rest(); yield return .1f;   // dizzy
        }

        IEnumerator Shed()
        {   // plucks a courtier out of each side of himself, and is the smaller for it
            FacePlayer(); q.bx = 30; q.by = 150; q.head = .5f; q.mouth = 1; q.fan = 1; tele = .55f; Bark("ATTEND ME!", 18); Sfx("bell"); yield return .55f; int n = Mathf.Clamp((phase > 1 ? 3 : 2) - Court, 0, 2);
            for (int i = 0; i < n; i++) { int s = i % 2 == 0 ? facing : -facing; rate = 30; q.bx = 62; q.by = 60; q.sq = .3f; q.mouth = .2f; yield return .12f; q.bx = 112; q.by = 120; q.sq = -.2f; Fuzz(cx + s * 60, BodyY, 14, 320); massT = Max(.75f, massT - .1f); Sfx("rustle", 1.2f, 1.2f); Sfx("whip", .6f, 1.3f); Page1(In(cx + s * 118, 30), s, -300); yield return .22f; }
            Rest(); q.head = .3f; q.open = .4f; yield return .6f; Rest();
        }

        IEnumerator Balloon()
        {
            FacePlayer(); q.puff = .7f; q.sq = .3f; q.mouth = 1; q.head = .5f; q.fan = 1; tele = .7f; Sfx("charge", 1, .8f); Bark("Behold your KING!", 16); for (int i = 0; i < 3; i++) { Squash(.92f, 1.08f); q.puff = .5f + i * .25f; Sfx("spit", .5f, .6f + i * .15f); yield return .233f; } q.puff = 1.2f; q.mouth = 0; q.sq = 0; q.brow = 0; noPhysics = floating = true; Raise(); q.by = 130; q.bx = 90; float ty = Max(arena.y + 180, GY - 175) - h; yield return GlideTo(x, ty, .8f, "out"); noPhysics = true;
            const float sw = 172; float dur = phase > 2 ? 2 : 1.6f, drop = 0; var mark = Warn(cx - sw / 2, GY - 60, sw, 60, dur + .45f); for (float t = 0; t < dur; t += F)
            {
                float sp = 240 * F; x = Clamp(x + Clamp(bead.cx - cx, -sp, sp), Lo, Hi - w); y = ty + Sin(t * 3) * 6; mark.box.x = cx - sw / 2; FacePlayer(); if (phase > 2 && (drop += F) > .5f) { drop = 0; g.Add(new Button(this, cx + Rand(-50, 50), By - 10, new Vector2(Rand(-60, 60), 80), 900, 2, 0, 11)); Sfx("throw", .6f); } yield return null;
            }
            tele = .45f; rate = 26; q.sq = -.6f; q.hy = 90; q.ang = -70; q.hx = 40; q.brow = 0; q.mouth = 1; Bark("KNEEL!", 20); Sfx("warn", .8f); yield return .45f; Sfx("drop", 1.3f); yield return GlideTo(x, GY - h, .2f, "in"); noPhysics = floating = false; vy = 0; Sfx("slam", 1.7f, .8f); Shake(13, .45f); g.cam.Kick(0, 9); g.HitStop(.06f); Zone(cx - sw / 2, GY - 80, sw, 80, .14f); fx.Dust(cx - 50, GY, 14, look.dust, 380); fx.Dust(cx + 50, GY, 14, look.dust, 380); Fuzz(cx, GY - 20, 26, 480, -1.57f, 2.6f); Squash(1.35f, .65f);
            Rest(); q.open = 1; q.sq = .6f; q.brow = 1; q.head = -.3f; q.hx = 96; q.hy = 18; q.ang = -4; Bark("pffffbbbt", 16); Sfx("buzz", 1.2f, .7f); for (float t = 0; t < .6f; t += F) { fx.Fluff(Fwd(-64), BodyY + 20, 1, Lint, 380, facing > 0 ? PI : 0, .6f, .3f, .5f); if ((int)(t * 12) % 2 == 0) Squash(1.02f, .98f); yield return null; } yield return 1f; Rest(); yield return .1f;
        }

        IEnumerator Tornado()
        {   // spins himself into a whirlwind that drags you in and flings rings of dust, each with a hole in it
            FacePlayer(); q.sq = .6f; q.lean = -.8f; q.ang = 0; q.hx = 70; q.hy = 60; q.mouth = 1; tele = .8f; Sfx("charge", 1.1f, .8f); Bark("I SHALL SWEEP YOU AWAY!", 16); const float fw = 200, fh = 300; Warn(cx - fw / 2, GY - fh, fw, fh, .8f); yield return .45f; q.spin = 1; q.sq = q.lean = 0; q.hx = 44; q.hy = 120; q.ang = 84; q.bx = 40; q.by = 140; yield return .35f;
            spinning = true; Sfx("howl", 1.3f); Shake(5, 1); float ringT = .35f; int k = 0; for (float t = 0; t < 3.4f; t += 1 / 60f)
            {
                hits.Add(new Box(cx - fw / 2 + 8, GY - fh + 10, fw - 16, fh - 10)); float d = cx - bead.cx; if (Abs(d) < 760 && !bead.dead) room.MoveX(ref bead.m.b, Sign(d) * 150 * (1 - Abs(d) / 950) / 60 * (g.stats["noKnock"] ? .6f : 1)); if ((ringT -= 1 / 60f) <= 0) { ringT = .8f / speedMul; DustRing(k++); g.cam.AddTrauma(.12f); } if (k > 0 && (int)(t * 2) != (int)((t - 1 / 60f) * 2)) Sfx("howl", .5f, 1.2f);
                if (Roll(.7f)) { int s = Pick(-1, 1); float X = cx + s * Rand(200, 520), Y = GY - Rand(10, 260); fx.Spark(X, Y, 1, Palette.Css("#e6d8c4"), 700, Atan2(GY - 130 - Y, cx - X), .1f, .1f, .5f); if (Roll(.3f)) fx.Dust(X, GY, 1, look.dust, 220, s > 0 ? PI : 0, .4f); } yield return null;
            }
            spinning = false; q.spin = 0; Sfx("land", 1.3f, .8f); Shake(5, .3f); massT = Max(.78f, massT - .05f); Fuzz(cx, BodyY, 26, 460); q.open = 1; q.sq = .6f; q.brow = 1; q.lean = .4f; q.mouth = .5f; q.hx = 96; q.hy = 18; q.ang = -4; yield return 1.5f; Rest(); yield return .1f;
        }
        void DustRing(int k) { float X = cx, Y = GY - 150, gap = Atan2(bead.cy - Y, bead.cx - X) + (k % 2 > 0 ? .45f : -.45f); for (int i = 2; i < 19; i++) { float a = gap + i / 20f * TAU; g.Add(new Puff(this, X + Cos(a) * 80, Y + Sin(a) * 80, Cos(a) * 230, Sin(a) * 230, 15, 2.6f, 0, false)); } Sfx("burst", .6f); }

        IEnumerator Reclaim()
        {   // runs for the crown and tries to get it the right way up: hit him hard enough and he drops it again
            var c = hat; if (c == null || !c.landed || crownOn) { yield return .2f; yield break; } Bark("MY CROWN!", 20); Sfx("screech", 1, .8f); int d = c.x < cx ? -1 : 1; facing = d; q.sq = .4f; q.lean = -.6f; q.mouth = 1; q.brow = 1; q.bx = 40; q.by = 150; tele = .45f; Warn(Min(cx, c.x) - (d < 0 ? 20 : 0), GY - 130, Abs(c.x - cx) + 20, 130, .45f); yield return .45f;
            q.sq = -.15f; q.lean = 1; q.bx = 120; q.by = 70; for (float t = 0; t < 2.5f; t += 1 / 60f) { x = Clamp(x + d * 580 * F, Lo, Hi - w); if (Roll(.3f)) fx.Dust(Fwd(-40), GY, 1, look.dust, 160); if ((c.x - cx) * d <= 20 || x <= Lo || x >= Hi - w) break; yield return null; }
            c.held = true; fumble = 0; q.lean = q.sq = 0; q.brow = 1; q.mouth = .3f; Bark("Which way is UP?!", 14); for (float t = 0; t < 1.4f && fumble < 45; t += F) { float s = Sin(t * 13); q.hx = 78; q.hy = 142 + s * 10; q.ang = 60 + s * 8; q.bx = 34; q.by = 150 - s * 10; c.x = Fwd(52); c.y = By - 134 + Sin(t * 18) * 5; c.rot = PI + Sin(t * 11) * 1.2f; if (Roll(.05f)) Sfx("clink", .5f, 1.3f); yield return null; }
            bool knocked = fumble >= 45; fumble = -1; c.held = false; hat = null; if (knocked) { Bark("NO! MY CROWN!", 18); Doff(); Rest(); q.open = 1; q.sq = .4f; q.brow = 1; q.mouth = 1; q.by = 150; q.bx = 60; yield return 1.1f; Rest(); }
            else { crownOn = true; Rest(); Squash(1.1f, .9f); Sfx("bell", 1.3f); fx.Ring(Fwd(8), By - 170, 10, 160, .5f, Gilt); fx.Spark(Fwd(8), By - 170, 14, Gilt, 420); Bark("BY ROYAL DECREE!", 20); Chain("coronation"); }
        }
        IEnumerator Coronation()
        {   // thimbles from the sky, every other lane, three times over
            FacePlayer(); Raise(); q.fan = q.mouth = 1; q.head = .4f; q.by = 160; q.bx = 60; tele = .5f; yield return .4f; float y0 = Max(arena.y + 26, GY - 560), G = 1500, fall = (-300 + Mathf.Sqrt(90000 + 2 * G * (GY - 24 - y0))) / G; var lanes = new List<float>(); for (float X = Lo + 50; X < Hi - 30; X += 100) lanes.Add(X);
            for (int v = 0; v < 3; v++) { for (int i = v % 2; i < lanes.Count; i += 2) Warn(lanes[i] - 20, y0, 40, GY - y0, .6f + fall * speedMul); Sfx("warn"); q.hy = 104; yield return .4f; q.hy = 136; yield return .2f; Sfx("drop", 1.1f); Shake(3, .2f); for (int i = v % 2; i < lanes.Count; i += 2) Fire(lanes[i], y0, 0, 300, new Opt { gravity = G, art = "shot/lintking_thimble", r = 20, life = 2, noScale = true, color = "#ffffff", onDie = s => { if (Abs(s.cx - bead.cx) < 500) fx.Dust(s.cx, GY, 3, look.dust, 160); } }); yield return .62f; if (v == 0) Sfx("clink", 1.2f, .7f); }
            q.mouth = 0; yield return .5f; if (crownOn) { Doff(); Bark("Not AGAIN!", 17); } Rest(); q.open = 1; q.brow = 1; q.by = 150; q.bx = 40; yield return .9f; Rest();   // it never did fit
        }

        // ================================================================= the whirlwind: rings of combed lint that really go round
        const int Rings = 7, Seg = 14; Mesh ringF, ringB; GameObject front, back; readonly Vector3[] vf = new Vector3[Rings * (Seg + 1) * 2], vb = new Vector3[Rings * (Seg + 1) * 2]; readonly Vector2[] uf = new Vector2[Rings * (Seg + 1) * 2], ub = new Vector2[Rings * (Seg + 1) * 2]; readonly Color[] cf = new Color[Rings * (Seg + 1) * 2], cb = new Color[Rings * (Seg + 1) * 2];
        void Funnel()
        {
            Art.Tex(A_ + "swirl").wrapMode = TextureWrapMode.Repeat; int[] Tri(params int[] o) { var l = new List<int>(); for (int i = 0; i < Rings; i++) for (int s = 0; s < Seg; s++) foreach (int k in o) l.Add((i * (Seg + 1) + s) * 2 + k); return l.ToArray(); }
            Mesh M(int[] t) { var m = new Mesh(); m.MarkDynamic(); m.vertices = vf; m.uv = uf; m.colors = cf; m.triangles = t; return m; } ringF = M(Tri(0, 2, 1, 2, 3, 1)); ringB = M(Tri(0, 1, 2, 2, 1, 3)); var mat = Art.TexMat(A_ + "swirl"); front = Art.Mesh(g.actors, ringF, mat, Art.Actor + 6, "lk front").gameObject; back = Art.Mesh(g.actors, ringB, mat, Art.Actor, "lk back").gameObject; front.SetActive(false); back.SetActive(false);
        }
        float Wide(float u) => 38 + u * 66; float Sway(float u) => Sin(age * 5 + u * 4) * 13 * u; float High(float u) => 16 + u * 158;
        void Whirl()
        {
            bool on = p.spin > .06f; front.SetActive(on); back.SetActive(on); for (int i = 0; i < junk.Length; i++) { junk[i].enabled = on; if (!on) continue; float u = (i + .5f) / junk.Length, a = age * (7 + i * .4f) + i * 2.1f; junk[i].transform.position = U.W(cx + Sway(u) + Cos(a) * (Wide(u) + 20) * p.spin, By - High(u) * p.spin + Sin(a) * 14); junk[i].transform.rotation = Quaternion.Euler(0, 0, a * 90); junk[i].sortingOrder = Sin(a) > 0 ? Art.Actor + 7 : Art.Actor - 1; }
            if (!on) return; float k = p.spin; for (int i = 0; i < Rings; i++) { float u = i / (Rings - 1f), W = Wide(u) * (.4f + .6f * k), Y = By - High(u) * k, X = cx + Sway(u), hh = 25 + u * 7, dip = 7 + u * 12, spd = age * (3.1f - u); for (int s = 0; s <= Seg; s++) { float f = s / (float)Seg, a = f * PI, c = Cos(a), n = Sin(a); int v = (i * (Seg + 1) + s) * 2; float wob = Sin(age * 11 + i * 1.7f) * 3; vf[v] = U.W(X - c * W, Y + n * dip - hh + wob); vf[v + 1] = U.W(X - c * W, Y + n * dip + hh + wob); vb[v] = U.W(X + c * W, Y - n * dip - hh); vb[v + 1] = U.W(X + c * W, Y - n * dip + hh); float uu = f * (.5f + u * .5f) + spd + i * .37f; uf[v] = new Vector2(uu, 1); uf[v + 1] = new Vector2(uu, 0); ub[v] = new Vector2(uu + .5f, 1); ub[v + 1] = new Vector2(uu + .5f, 0); float sh = .72f + .28f * n - f * .12f; cf[v] = cf[v + 1] = new Color(sh, sh, sh, Mathf.Clamp01(k * 1.6f)); cb[v] = cb[v + 1] = new Color(.42f, .38f, .5f, Mathf.Clamp01(k * 1.6f)); } }
            ringF.vertices = vf; ringF.uv = uf; ringF.colors = cf; ringF.RecalculateBounds(); ringB.vertices = vb; ringB.uv = ub; ringB.colors = cb; ringB.RecalculateBounds();
        }

        // ================================================================= the puppet
        void Shift(string n, float X, float Y) { by[n].transform.localPosition += new Vector3(X, Y, 0); } void Turn(string n, float a) => by[n].transform.localRotation *= Quaternion.Euler(0, 0, a); void Show(string n, bool on) => by[n].enabled = on;
        static readonly string[] Head_ = { "hollow", "eyes.glow", "eye1", "eye2", "brow", "brow_", "mouth", "tache1", "tache2", "nose", "crown" };
        protected override void Draw(float dt)
        {
            if (rig == null || by.Count == 0) return; bool torn = fray >= 1 || phase > 1, bare = phase > 2, asleep = wake < .05f && mode == "dormant"; float k = mass, pf = p.puff, lean = p.lean, br = Sin(age * (asleep ? 1.5f : 2.4f)) * (asleep ? .035f : .018f);
            foreach (var kv in by) kv.Value.enabled = !curl; Show("ball", curl); Show("slit", curl); Show("crown", crownOn); Show("cape", !curl && !torn); Show("cape2", !curl && torn); Show("ruff", !curl && !torn); Show("ruff2", !curl && torn); foreach (var n in new[] { "wild", "hole", "heart", "heart.glow" }) Show(n, !curl && (n == "wild" ? wild > 0 || bare : bare || mode == "dying"));
            float sxr = 1 + p.sq * .24f + br, syr = 1 - p.sq * .27f - br, bob = rig.going * Abs(Sin(rig.walk * 1.2f)) * .1f; var root = rig.root; root.localPosition = new Vector3(0, p.spin * 3.7f + bob, 0); var tip = root.localRotation = Quaternion.Euler(0, 0, p.spin > .2f ? Sin(age * 9) * 7 * p.spin : curl ? 0 : lean * 5.5f); var untip = Quaternion.Inverse(tip); root.localScale = new Vector3(sxr * Lerp(1, Cos(age * 21), Mathf.Clamp01(p.spin * 1.5f - .3f)), syr, 1);
            if (curl) { var b = by["ball"].transform; b.localPosition = new Vector3(0, 1.94f * k, 0); b.localScale = Vector3.one * k; b.localRotation = Quaternion.Euler(0, 0, rollAng * Mathf.Rad2Deg * (facing < 0 ? -1 : 1)); var s = by["slit"].transform; s.localPosition = new Vector3(-.55f * k, 2.25f * k, 0); s.localScale = Vector3.one * k * .95f; s.localRotation = Quaternion.Euler(0, 0, Sin(age * 20) * 4); var c = by["crown"].transform; c.localPosition = new Vector3(Sin(age * 14) * .14f, 3.7f * k, 0); c.localRotation = Quaternion.Euler(0, 0, Sin(age * 20) * 13); }
            else
            {
                float up = pf * .62f, grow = k * (1 + pf * .3f); var b = by["body"].transform; b.localPosition = new Vector3(-lean * .06f, 2.35f * k + up, 0); b.localScale = Vector3.one * grow; b.localRotation = Quaternion.Euler(0, 0, lean * 3.5f); float topY = 2.35f * k + up; var wl = by["wild"].transform; wl.localPosition = b.localPosition; wl.localScale = b.localScale * (1.02f + Sin(age * 9) * .01f + (tele > 0 ? .05f : 0)); wl.localRotation = b.localRotation * Quaternion.Euler(0, 0, Sin(age * 3) * 2);
                foreach (var n in new[] { "hole", "heart", "heart.glow" }) by[n].transform.localPosition = b.localPosition + new Vector3(.35f, -1.15f, 0) * grow;
                string rf = torn ? "ruff2" : "ruff", cp = torn ? "cape2" : "cape"; var r = by[rf].transform; r.localPosition = new Vector3(.12f - lean * .16f, topY + .95f * grow, 0); r.localScale = new Vector3(1 + p.fan * .07f + pf * .1f, 1 + p.fan * .1f + pf * .1f - p.open * .1f, 1) * Mathf.Sqrt(k); r.localRotation = Quaternion.Euler(0, 0, lean * 5 + Sin(age * 1.7f) * 1.4f - p.head * 5 - p.open * 6 + (tele > 0 ? Sin(age * 34) * .8f : 0));
                var cl = by[cp].transform; cl.localPosition = new Vector3(.8f - lean * .12f, 3.98f * Mathf.Sqrt(k) + up * 1.4f + Max(0, -lean) * .3f, 0); cl.localScale *= Mathf.Sqrt(k) * (1 + pf * .06f); cl.localRotation = Quaternion.Euler(0, 0, Sin(age * 1.9f) * 2.2f + rig.going * 9 + (floating ? 6 + Sin(age * 4) * 5 : 0) + lean * 4 + p.fan * 5); 
                // the head: everything on the face slides together
                float hx = -lean * .2f - pf * .25f + p.head * .14f, hy = (k - 1) * 3.1f + up * 1.3f + p.head * .24f - Max(0, p.open - .5f) * .1f; foreach (var n in Head_) Shift(n, hx, hy); float tilt = -p.head * 9 + lean * 3 + (stunned ? Sin(age * 5) * 4 : 0); foreach (var n in Head_) { var t = by[n].transform; var o = new Vector3(-.75f + hx, 3.0f + hy, 0); t.localPosition = o + Quaternion.Euler(0, 0, tilt) * (t.localPosition - o); t.localRotation = Quaternion.Euler(0, 0, tilt) * t.localRotation; }
                Shift("crown", 0, pf * .42f - p.sq * .02f); Turn("crown", asleep ? 24 : Sin(age * 2) * 2 + (tele > 0 ? Sin(age * 30) * 1.5f : 0) - p.open * 10); if (asleep) Shift("crown", -.28f, -.12f);
                float shut = asleep || p.head > .75f && !stunned ? 1 : p.open > .5f || stunned ? .75f : wake < 1 && mode != "fight" ? 1 - wake : 0; foreach (var n in new[] { "eye1", "eye2" }) { var t = by[n].transform; var s = t.localScale; float pan = p.brow > .8f && shut == 0 ? 1.12f : 1; t.localScale = new Vector3(s.x * pan, s.y * pan * Lerp(1, .14f, shut), 1); if (p.brow > .6f && shut == 0) t.localPosition += new Vector3(Sin(age * 42) * .02f, 0, 0); } by["eyes.glow"].color = Color.white.A((asleep ? 0 : tele > 0 ? 1 : .6f) * (1 - shut * .8f));
                float lift = p.brow * .26f + (asleep ? -.1f : 0); Shift("brow", 0, lift); Shift("brow_", 0, lift); Turn("brow", p.brow * 34 + (asleep ? 20 : tele > 0 ? -6 : 0)); Turn("brow_", -p.brow * 34 - (asleep ? 20 : tele > 0 ? -6 : 0)); float wig = Sin(age * 2.6f) * 2.2f + (asleep ? Sin(age * 1.5f) * 4 : 0) + p.brow * Sin(age * 24) * 1.5f, droop = p.open * 13 + p.brow * 5 - p.mouth * 9; Turn("tache1", wig + droop); Turn("tache2", -wig - droop); var mo = by["mouth"].transform; float open = Mathf.Clamp01(p.mouth + (asleep ? .12f + br * 4 : 0) + (barkT > .7f ? .3f : 0)); mo.localScale = new Vector3(.85f + open * .2f, .1f + open * .95f, 1); if (open < .06f) Show("mouth", false);
                // feet dangle when he floats
                if (floating || p.spin > .3f) { Turn("foot", 18 + Sin(age * 5) * 9); Turn("foot_", 14 + Sin(age * 5 + 1.4f) * 9); Shift("foot", 0, -.12f); Shift("foot_", 0, -.12f); }
                // arms: hands go where the pose says, sleeves follow them home
                float shk = tele > 0 ? Sin(age * 46) * .02f : 0; void Arm(string hand, string sleeve, float X, float Y, float shx, float shy) { var H = untip * new Vector3(-X / 32 - pf * .35f + shk, Y / 32 + up * .7f, 0); H.x /= sxr; H.y /= syr; var S = new Vector3(shx, shy + up, 0); var d = H - S; float L = d.magnitude, a = Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg, len = Mathf.Clamp(L / 1.75f, .72f, 1.3f); var hn = by[hand].transform; hn.localPosition = H; hn.localRotation = Quaternion.Euler(0, 0, a * .8f); var sl = by[sleeve].transform; sl.localRotation = Quaternion.Euler(0, 0, a); sl.localScale = new Vector3(len, 1, 1); sl.localPosition = H - (L > .01f ? d / L : Vector3.left) * (1.62f * len); }
                Arm("hand", "sleeve", p.hx, p.hy, -.7f, 1.45f); Arm("hand2", "sleeve2", p.bx, p.by, -.6f, 2.5f); var nd = by["needle"].transform; nd.localPosition = by["hand"].transform.localPosition; nd.localRotation = untip * Quaternion.Euler(0, 0, -p.ang + (snag ? Sin(age * 44) * 1.6f * p.open : 0)); if (p.ang > 40 || p.ang < -35) by["hand"].transform.localRotation = Quaternion.Euler(0, 0, -p.ang);
            }
            Say(dt); Whirl(); hatPic.enabled = hat != null; if (hat != null) { hatPic.transform.position = U.W(hat.x, hat.y); hatPic.transform.rotation = Quaternion.Euler(0, 0, -hat.rot * Mathf.Rad2Deg); hatPic.sortingOrder = hat.held ? Art.Actor + 3 : Art.Actor + 2; if (hat.landed && Rnd() < dt * 5) fx.Spark(hat.x + Rand(-20, 20), hat.y - Rand(6, 40), 1, Gilt, 20, -1.57f, 1, .14f, .6f); }
            float up_ = Max(0, GY - By); shade.enabled = mode != "dying"; shade.transform.position = U.W(cx, GY + 1); shade.transform.localScale = new Vector3(1.7f, 1, 1) * Mathf.Lerp(curl ? .85f : 1.05f, .55f, up_ / 400); shade.color = Color.white.A(Mathf.Lerp(.9f, .5f, up_ / 400));
            bool dizzy = mode == "fight" && (stunned || p.open > .8f); for (int i = 0; i < 3; i++) { stars[i].enabled = dizzy; if (!dizzy) continue; float a = age * 5 + i * TAU / 3; stars[i].transform.position = U.W(Fwd(14) + Cos(a) * 50, By - (crownOn ? 176 : 150) * syr + Sin(a) * 11); stars[i].transform.rotation = Quaternion.Euler(0, 0, a * 40); stars[i].sortingOrder = Sin(a) > 0 ? Art.Actor + 9 : Art.Actor; }
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.t += dt; float f = m.t / m.life; if (f >= 1) { Kit.Kill(m.r.gameObject); marks.RemoveAt(i); continue; } m.r.color = Color.white.A(1 - f * f); m.r.transform.localScale = new Vector3(m.s.x * (1 + f * .06f), m.s.y * (1 - f * .5f), 1); }
        }
    }
}
