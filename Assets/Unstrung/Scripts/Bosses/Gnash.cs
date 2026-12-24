using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// Queen of the Warrens. The hive is her body: she digs it, breeds it, reaps whatever crawls into it, and when it is threatened she takes to the air.
    /// She swallowed a great bead to keep it from thieves; it is still shining in there.
    [BossId("gnash")]
    public class Gnash : Boss
    {
        static readonly Color Lime = Palette.Css("#d8ff5a"), Honey = Palette.Css("#ffcf54"), Velvet = Palette.Css("#743c69"); const string A_ = "boss/gnash.";
        const string DroneJ = "{\"id\":\"gnash_drone\",\"name\":\"Brood Drone\",\"hp\":22,\"dmg\":1,\"size\":[30,26],\"behavior\":\"swarm\",\"params\":{\"speed\":150,\"accel\":520,\"sight\":2000},\"weight\":1.2}", LarvaJ = "{\"id\":\"gnash_larva\",\"name\":\"Brood Larva\",\"hp\":20,\"dmg\":1,\"size\":[34,22],\"behavior\":\"hopper\",\"params\":{\"interval\":1.1,\"vx\":170,\"vy\":520},\"weight\":1}";
        // the pose eases toward its targets. Arms: degrees below straight ahead, upper arm then blade; the folded blade lies at -188, back under the chest.
        const int Rear = 0, Mand = 1, Swell = 2, Throat = 3, Fly = 4, Crouch = 5, Reach = 6, Tail = 7, Open = 8, N1 = 9, N2 = 10, F1 = 11, F2 = 12, Count = 13; readonly float[] now = new float[Count], want = new float[Count];
        static readonly Vector2 Fold = new Vector2(14, -188), Raise = new Vector2(-64, -128), High = new Vector2(-92, -104), Swept = new Vector2(24, 13), Stuck = new Vector2(27, 9), Limp = new Vector2(52, 8), Plunge = new Vector2(40, 66);
        float sink, walk, ox, shiver, wake, strikeT; bool flying, frenzy; int airN; float moundX = -1, moundK; readonly List<Egg> eggs = new List<Egg>(); readonly SpriteRenderer mound, fissure; readonly SortingGroup order; readonly UnityEngine.Rendering.Universal.Light2D lamp;

        public Gnash(Game g, Marker m) : base(g, m, new BossCfg { id = "gnash", music = "boss_keeper", w = 190, h = 124, glints = 300, introTime = 2.4f, stagger = 80, staggerWindow = 2.4f, staggerTime = 1.4f, scale = .95f, warn = new Color(1, .82f, .4f) })
        {
            if (dead) return; ox = x; DB.Minion(DroneJ); DB.Minion(LarvaJ); trigger = new Box(cx - 430, arena.y, 860, arena.h); Rest(); want[Crouch] = 1.5f; for (int i = 0; i < Count; i++) now[i] = want[i];
            mound = Art.Put(g.actors, A_ + "mound", Art.Actor + 3); fissure = Art.Put(g.actors, A_ + "fissure.glow", Art.Actor + 4, default, 1, 0, false); mound.enabled = fissure.enabled = false; if (rig == null) return; order = rig.root.GetComponent<SortingGroup>(); lamp = Art.Lamp(body, Honey, .8f, 7.5f, new Vector2(2.3f, 2.4f));
            string[] names = { "wingB", "wing2B", "fem0", "tib0", "fem1", "tib1", "armB", "bladeB", "sting", "belly", "rip", "belly.glow", "wing2", "wing", "thorax", "ruff", "ant1", "ant2", "throat", "jawL", "jawU", "head", "eyes.glow", "eyes", "hot", "fem2", "tib2", "fem3", "tib3", "arm", "blade" };
            for (int i = 0; i < names.Length && i < rig.root.childCount; i++) { var t = rig.root.GetChild(i); part[names[i]] = t; pic[names[i]] = t.GetComponent<SpriteRenderer>(); } far = new[] { "wingB", "wing2B", "fem0", "tib0", "fem1", "tib1", "armB", "bladeB" };
        }
        public override void Gone() { if (mound) Kit.Kill(mound.gameObject); if (fissure) Kit.Kill(fissure.gameObject); foreach (var s in smears) if (s.r) Kit.Kill(s.r.gameObject); smears.Clear(); }

        // ================================================================= body
        float GY => groundY; float F => speedMul / 60; float Lo => arena.x; float Hi => arena.x + arena.w; float FlyY => Max(arena.y + 80, GY - h - 200); float ClampX(float X) => Clamp(X, Lo + 40, Hi - w - 40); float Front(float W, float gap) => facing > 0 ? cx + gap : cx - gap - W;
        Vector2 Mouth => new Vector2(cx + facing * (118 - now[Rear] * 16 + now[Reach] * 26), y + h - 66 - now[Rear] * 44 + now[Crouch] * 14); Vector2 Belly => new Vector2(cx - facing * 78, y + h - 84); Vector2 Tip => new Vector2(Clamp(cx - facing * 178, Lo + 30, Hi - 30), y + h - 92 - now[Swell] * 10);
        void Near(Vector2 v) { want[N1] = v.x; want[N2] = v.y; } void Far_(Vector2 v) { want[F1] = v.x; want[F2] = v.y; } void Both(Vector2 v) { Near(v); Far_(v); }
        void Rest() { for (int i = 0; i < N1; i++) want[i] = 0; want[Mand] = .15f; Both(Fold); }
        void Dirt(float X, int n, float sp = 190) { fx.Dust(X, GY, (n + 1) / 2, look.dust, sp, -1.57f, 2.2f, .5f); fx.Bits(X, GY - 4, n + n / 2, Palette.Css("#8d7a33"), sp * 1.6f, -1.57f, 1.8f, .2f, .6f); }
        void Ichor(Vector2 p, int n, float sp = 200, float ang = -1.57f, float spread = TAU) => fx.Bits(p.x, p.y, n, Lime, sp, ang, spread, .18f, .5f);
        protected override Box BodyBox() => sink > .5f ? new Box(-9999, -9999, 1, 1) : new Box(x + 14, y + 10 + sink * h, w - 28, h - 10 - sink * h * .9f);
        public override IEnumerable<Box> HitBoxes() { if (dead || mode != "fight") yield break; if (!stunned && sink <= .5f) yield return new Box(cx - 58, y + 30, 116, h - 34); foreach (var q in hits) yield return q; }   // touching her hurts at the chest, not at the lace or under the chin
        public override IEnumerable<Box> HurtBoxes()
        {
            var q = BodyBox(); yield return q; if (dead || sink > .5f) yield break; var m = Mouth; float a = cx + facing * 40, b1 = m.x + facing * 14; yield return new Box(Min(a, b1), m.y - 74, Abs(b1 - a), 100); yield return new Box(facing > 0 ? cx - 168 : cx + 60, y + 14, 108, 88);
        }
        protected override void Idle(float dt) { want[Crouch] = 1.5f; Ease(dt); }
        protected override void IntroUpdate(float dt, float t)
        {
            if (t < .3f) return; wake = Mathf.MoveTowards(wake, 1, dt * 3); if (t - dt <= .3f) { Sfx("rustle", 1.4f, .7f); Dirt(cx, 8); }
            if (t < 1.75f) { want[Crouch] = 0; want[Rear] = t > .7f ? 1 : .2f; want[Swell] = 1; want[Fly] = t > .7f ? .8f : 0; want[Mand] = t > .7f ? .7f + Sin(t * 34) * .3f : .2f; if (t > .5f) { Near(High); Far_(Raise); } if (t > .75f) shiver = .1f; } else Rest();
            if (t > .75f && t - dt <= .75f) { Sfx("screech", 1.3f, .8f); Shake(9, 1); g.cam.Punch(1); var m = Mouth; fx.Ring(m.x, m.y, 30, 380, .8f, Lime); }
        }
        protected override void OnInterrupt()
        {
            foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly && !(z is Pool)) z.dead = true; moundX = -1; sink = 0; flying = false; noStagger = false; tele = 0; hittable = harmful = mode == "fight"; Rest();
        }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(Roar(n)); }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.5f); Sfx("screech", .8f, 1.3f); g.SlowMo(.3f, .35f); Shake(8); var b0 = Belly; Ichor(b0, 16, 380); fx.Bits(cx, cy, 16, Velvet, 420); want[Crouch] = want[Open] = 1; want[Mand] = .7f; Near(Limp); Far_(Stuck); shiver = .4f; for (float t = 0; t < 1.2f && !grounded; t += 1 / 60f) yield return null; yield return cfg.staggerTime; stunned = false; Rest(); yield return .25f;
        }
        IEnumerator Roar(int n)
        {
            noStagger = true; for (float t = 0; t < 1.2f && !grounded; t += 1 / 60f) yield return null; FacePlayer(); want[Rear] = want[Mand] = want[Swell] = 1; want[Fly] = .7f; Both(High); tele = .7f; yield return .35f; Sfx("screech", 1.3f, .8f); Sfx("bossRoar"); Shake(10, .9f); g.cam.Punch(1); g.SlowMo(.25f, .45f); shiver = .9f; var m = Mouth; fx.Ring(m.x, m.y, 20, 340, .7f, Lime); cracked = n - 1;
            fx.Bits(m.x - facing * 40, m.y - 60, 18, Palette.Bone, 460); if (n > 2) { frenzy = true; Sfx("burst", 1.4f, .7f); g.hud.Flash(Honey.A(.35f), .5f); var a = Belly; fx.Spark(a.x, a.y, 30, Honey, 520); fx.Bits(a.x, a.y, 26, Velvet, 520, -1.57f, TAU, .3f, 1); fx.Fluff(a.x, a.y, 14, Palette.Cotton, 360); fx.Ring(a.x, a.y, 20, 260, .6f, Honey); }
            yield return .6f; if (n == 2) for (int i = 0; i < 2; i++) { Drone(); yield return .2f; } Rest(); yield return .5f; noStagger = false; if (n > 2) Chain("takeoff");
        }
        int cracked;
        protected override void OnDeath() { OnInterrupt(); foreach (var e in eggs.ToArray()) e.Pop(); want[Crouch] = 1.4f; want[Open] = 1; want[Mand] = .5f; Both(Limp); cracked = 2; g.cam.focus = new Vector2(cx, cy); g.cam.focusZoom = .85f; }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The Broodmother lies still", "The eggs at the back are warm. Leave them be."); }

        float fallV;
        void Ease(float dt)
        {
            for (int i = 0; i < Count; i++) now[i] += (want[i] - now[i]) * U.Damp(i >= N1 ? strikeT > 0 ? 48 : 11 : i == Mand || i == Reach || i == Tail ? 22 : 12, dt); if (shiver > 0) shiver -= dt; if (strikeT > 0) strikeT -= dt; float d = Abs(x - ox); ox = x; if (d < 60) walk += d * .055f; moundK += ((moundX >= 0 ? 1 : 0) - moundK) * U.Damp(14, dt);
            eggs.RemoveAll(e => e.dead); if (mode == "dying") { if (y < GY - h - 1) { fallV = Min(fallV + 1500 * dt, 1200); vy = 0; y = Min(y + fallV * dt, GY - h); if (y >= GY - h) { grounded = true; Shake(9); Dirt(cx, 16); Sfx("slam", 1.2f, .8f); } } g.cam.focus = new Vector2(cx, cy); }
        }
        protected override void Think(float dt)
        {
            if (sink > .3f) return; if (Rnd() < dt * (frenzy ? 5 : 1.6f)) { var m = Mouth; fx.Bits(m.x, m.y + 10, 1, Lime, 30, 1.57f, .4f, .15f, .7f); } if (frenzy && Rnd() < dt * 9) { var a = Belly; fx.Spark(a.x + Rand(-46, 46), a.y + 12, 1, Honey, 70, 1.57f, 1, .13f, .8f); }
        }
        public override void Step(float dt) { base.Step(dt); if (dead) return; if (mode != "dormant") Ease(dt); }

        class Smear { public SpriteRenderer r; public float t, max; } readonly List<Smear> smears = new List<Smear>();
        /// The torn-paper trail of a blade, centred at X, Y, W by H pixels.
        void Trail(string art, float X, float Y, float W, float H, float life = .2f) { var r = Art.Put(g.actors, A_ + art, Art.Actor + 6, U.W(X, Y), 1, 0, false); var b = r.sprite.bounds.size; r.transform.localScale = new Vector3(W / 32 / b.x * -facing, H / 32 / b.y, 1); smears.Add(new Smear { r = r, max = life }); }
        // ================================================================= the brood
        /// A stocking toe with somebody in it. Bonk it before it hatches.
        class Egg : Mob
        {
            readonly Gnash q; float hatch, flash; bool landed; readonly float whole; readonly SpriteRenderer pic, crack;
            public Egg(Gnash q, float X, float Y, Vector2 v) : base(q.g, X - 17, Y - 22, 34, 44, "egg") { this.q = q; vx = v.x; vy = v.y; harmful = false; hp = maxHp = Mathf.Round(16 * (q.echo ? 1.4f : 1)); hatch = whole = q.phase > 2 ? 4.2f : 5.2f; pic = Art.Put(tr, A_ + "egg", Art.Actor + 2, new Vector2(0, -.06f)); crack = Art.Put(tr, A_ + "eggcrack", Art.Actor + 3, new Vector2(0, -.06f)); crack.enabled = false; q.eggs.Add(this); }
            public override float Weight => 3; public override void Step(float dt)
            {
                flash -= dt; var r = Physics(dt, 1500, 1100); if (r.hitX) vx = 0; if (r.floor && !landed) { landed = true; vx = 0; g.snd.Play("drop"); g.fx.Bits(cx, y + h, 6, Honey, 180, -1.57f, 2.4f); } if ((hatch -= dt) <= 0) Hatch();
            }
            public override bool OnBonk(float dmg, int dir) { Hurt(dmg, dir, "bonk"); return true; }
            public override void Hurt(float dmg, int dir, string src) { if (dead) return; hp -= dmg; flash = .1f; g.snd.Play("hit"); g.fx.Bits(cx, cy, 5, Honey, 220); if (hp <= 0) Pop(); }
            public void Pop() { if (dead) return; dead = true; g.snd.Play("potBreak"); g.fx.Bits(cx, cy, 14, Honey, 320); g.fx.Fluff(cx, cy, 8, Palette.Cotton, 240); g.fx.Pop(cx, cy, 90, Palette.Bone); }
            void Hatch()
            {
                dead = true; g.snd.Play("burst", .8f); g.fx.Bits(cx, cy, 14, Honey, 300, -1.57f, 2.6f); g.fx.Fluff(cx, cy, 5, Palette.Cotton, 200); if (q.dead || q.mode != "fight" || q.minions.FindAll(m => !m.dead && m.def.id == "gnash_larva").Count >= 4) return;
                var e = q.Summon("gnash_larva", Mathf.FloorToInt(cx / 32), Mathf.RoundToInt((y + h) / 32) - 1); if (e != null) { e.x = cx - e.w / 2; e.facing = bead.cx < e.cx ? -1 : 1; e.t = .6f; e.Jumped(); }
            }
            public override void Render(float a, float dt) { base.Render(a, dt); float u = Mathf.Clamp01(1 - hatch / whole), beat = Sin(age * (5 + u * 16)) * (.03f + u * .06f); pic.transform.localScale = crack.transform.localScale = new Vector3(1 + beat, 1 - beat, 1); tr.localRotation = Quaternion.Euler(0, 0, landed ? u > .6f ? Sin(age * 44) * u * 5 : 0 : -age * 500 * Sign(vx)); crack.enabled = u > .5f; crack.color = Color.white.A((u - .5f) * 2); pic.sharedMaterial = flash > 0 ? Art.Flash : Art.Lit; }
        }
        void Lay(float X, float T) { var p = Tip; X = Clamp(X, Lo + 60, Hi - 60); WarnFloor(X - 20, 40, T * speedMul, 50); g.Add(new Egg(this, p.x, p.y, ArcVel(p.x, p.y, X, GY - 22, T, 1500))); Sfx("throw"); Ichor(p, 6, 160); }
        void Drone() { var p = Tip; Sfx("buzz"); var e = Summon("gnash_drone", (int)(p.x / 32), (int)(p.y / 32)); if (e != null) { e.vx = -facing * 200; e.vy = -220; } Ichor(p, 8, 200); }
        int Brooding => eggs.Count + minions.FindAll(m => m.def.id == "gnash_larva").Count;

        /// Bile that landed: it lies there and stings for a second.
        class Pool : Shot
        {
            readonly Transform t; readonly SpriteRenderer s; readonly float whole; public Pool(Game g, float X, float Y, float life) : base(g, X, Y - 6, 0, 0, new Opt { art = "none", life = life, r = 0, boxW = 68, boxH = 12 }) { whole = life; s = Art.Put(tr, A_ + "pool", Art.Actor + 7, new Vector2(0, -.2f), .1f); t = s.transform; }
            public override void Render(float a, float dt) { base.Render(a, dt); float up = Mathf.Clamp01(age / .11f), end = Mathf.Clamp01(life / .25f); t.localScale = new Vector3(.76f * up, (.8f + Sin(age * 11) * .08f) * up * end, 1); s.color = Color.white.A(end); if (U.Chance(14)) g.fx.Bits(cx + Rand(-26, 26), cy, 1, Lime, 90, -1.57f, .5f, .12f, .5f); }
        }
        void Acid(float X, float Y, float VX, float VY, float grav) { var s = Fire(X, Y, VX, VY, new Opt { gravity = grav, art = A_ + "acid", r = 11, color = "#f2ffc4", noScale = true, onDie = p => { if (mode != "fight" || p.cy < GY - 60) return; g.Add(new Pool(g, p.cx, GY, 1.05f)); Sfx("splash", .5f, 1.2f); Ichor(new Vector2(p.cx, GY - 6), 6, 220, -1.57f, 2.4f); } }); }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool behind = (bead.cx - cx) * facing < -30 && d < 290; int p = phase;
            if (p > 2)
            {
                yield return new Attack("strafe", Strafe, 3, () => flying); yield return new Attack("dive", Dive, 3, () => flying); yield return new Attack("bombs", Bombs, 1.6f, () => flying && Brooding < 3 && airN < 3); yield return new Attack("land", Crash, airN >= 3 ? 100 : 0, () => flying && airN > 0);
                yield return new Attack("takeoff", Takeoff, 4, () => !flying); yield return new Attack("reap", Reap, d < 260 ? 2 : 0, () => !flying); yield return new Attack("sting", Sting, behind ? 3 : 0, () => !flying); yield break;
            }
            yield return new Attack("reap", Reap, behind ? 1 : d < 260 ? 4 : .2f); yield return new Attack("sting", Sting, behind ? 5 : 0); yield return new Attack("burrow", Burrow, 2.2f); yield return new Attack("mortar", Mortar, d > 220 ? 2.6f : 1.2f); yield return new Attack("brood", Brood, p > 1 ? 1.6f : 1.2f, () => Brooding < 3); yield return new Attack("skitter", Skitter, d > 320 ? 1.4f : 0); yield return new Attack("vault", Vault, p > 1 ? 2.4f : 0);
        }
        IEnumerator Skitter() { FacePlayer(); Near(Raise); want[Crouch] = .4f; Sfx("rustle", 1.2f, 1.2f); for (float t = 0; t < .7f && DistX() > 210 && !hitWall; t += 1 / 60f) { vx = facing * 380 * speedMul; if (Rnd() < .3f) Dirt(cx - facing * 60, 1, 100); yield return null; } vx = 0; want[Crouch] = 0; Chain("reap"); }

        IEnumerator Reap()
        {   // low blade (jump it), a snap of the jaws at head height (stay down), and from phase 2 both blades held high, then brought down
            FacePlayer(); int f = facing; Near(Raise); want[Crouch] = .5f; want[Reach] = -.5f; tele = .5f; Sfx("rustle"); float x1 = Front(236, 26); Warn(x1, GY - 52, 236, 52, .5f); yield return .5f;
            strikeT = .3f; Near(Swept); want[Reach] = 1.2f; want[Crouch] = .9f; Sfx("slash", 1.2f, .85f); Zone(x1, GY - 52, 236, 52, .12f); Trail("sweep", cx + f * 146, GY - 28, 246, 56); fx.Spark(cx + f * 240, GY - 8, 8, Palette.Bone, 420, f > 0 ? -.5f : PI + .5f, 1); Dirt(cx + f * 150, 5); yield return .22f;
            FacePlayer(); f = facing; Near(Fold); want[Rear] = .5f; want[Mand] = 1; want[Crouch] = 0; want[Reach] = -.9f; tele = .42f; Sfx("screech", .9f, 1.1f); float x2 = Front(170, 60) + f * 80; Warn(x2, GY - 150, 170, 110, .42f); yield return .42f;
            want[Rear] = -.15f; want[Reach] = 3.4f; Sfx("slash"); yield return Lunge(f, 80, .12f); want[Mand] = 0; Zone(Front(170, 60), GY - 150, 170, 110, .12f); Sfx("clink", 1, .7f); Shake(3); var m = Mouth; fx.Spark(m.x + f * 50, m.y, 9, Palette.Bone, 420); yield return .1f;
            if (phase > 1)
            {
                yield return .1f; FacePlayer(); f = facing; Both(High); want[Rear] = 1; want[Mand] = .5f; want[Reach] = -.4f; want[Fly] = .5f; tele = .8f; Sfx("charge"); float x3 = Front(250, 20); Warn(x3, GY - 130, 250, 130, .8f); yield return .8f;
                strikeT = .3f; Both(Stuck); want[Rear] = -.3f; want[Crouch] = 1; want[Reach] = 1.2f; want[Fly] = 0; Sfx("slam", 1.2f); Shake(9, .3f); g.HitStop(.05f); g.cam.Kick(0, 6); Zone(x3, GY - 130, 250, 130, .14f); Trail("arc", cx + f * 162, GY - 76, 256, 152, .24f); Dirt(x3 + 125, 14, 260);
            }
            else yield return .1f;
            strikeT = .1f; Both(Stuck); want[Rear] = 0; want[Mand] = .3f; want[Crouch] = want[Open] = 1; want[Reach] = .8f; shiver = .3f; yield return .85f - (phase - 1) * .08f; Rest(); yield return .2f;   // the blades are in the floor
        }

        IEnumerator Sting()
        {   // for whoever hides behind her: the needle comes down out of the brood sac and leaves a puddle
            int f = facing; want[Tail] = 1; want[Swell] = .6f; want[Crouch] = .3f; tele = .5f; Sfx("rustle", 1, 1.3f); float x0 = f > 0 ? cx - 262 : cx + 62; Warn(x0, GY - 84, 200, 84, .5f); yield return .5f; want[Tail] = -1; want[Swell] = 0; Sfx("thrust", 1.3f, .9f); Zone(x0, GY - 84, 200, 84, .13f); yield return .06f; Shake(5); float tx = Clamp(cx - f * 198, Lo + 34, Hi - 34); Dirt(tx, 7); Ichor(new Vector2(tx, GY - 10), 8, 260, -1.57f, 2); g.Add(new Pool(g, tx, GY, .9f)); want[Open] = 1; yield return .6f; Rest(); yield return .2f;
        }

        IEnumerator Mortar()
        {   // the throat fills, globs arc onto marked floor and burn there; from phase 2 a second volley, aimed again
            for (int v = 0, vs = phase > 1 ? 2 : 1; v < vs; v++)
            {
                FacePlayer(); want[Rear] = .8f; want[Mand] = 1; want[Throat] = 1; tele = .55f; Sfx("charge", .8f, .7f); int n = phase > 1 ? 5 : 4; const float T = .95f, G = 1300; float px = bead.cx + Rand(-30, 30); var xs = new float[n]; for (int i = 0; i < n; i++) { xs[i] = Clamp(px + (i - (n - 1) / 2f) * 140, Lo + 30, Hi - 30); WarnFloor(xs[i] - 34, 68, .55f + .05f * i + T * speedMul, 20); } yield return .55f;
                want[Rear] = .2f; Shake(3, .2f); foreach (var X in xs) { var m = Mouth; var a = ArcVel(m.x, m.y, X, GY - 10, T, G); Acid(m.x, m.y, a.x, a.y, G); Sfx("spit", .8f, Rand(.9f, 1.1f)); Ichor(m, 3, 260, Atan2(a.y, a.x), 1); want[Reach] = want[Reach] > 0 ? 0 : .5f; yield return .05f; } want[Reach] = want[Throat] = 0; yield return .75f;
            }
            want[Rear] = 0; want[Mand] = .4f; want[Crouch] = .7f; want[Open] = 1; shiver = .5f; yield return .7f; Rest();   // coughing
        }

        IEnumerator Burrow()
        {   // down into the hive; a heap with her crown in it hunts you, the floor cracks, and she comes up blades first
            FacePlayer(); want[Rear] = 1; want[Mand] = .8f; Both(High); tele = .5f; Sfx("screech", 1, .9f); yield return .5f; strikeT = .3f; want[Rear] = -.4f; want[Crouch] = 1; Both(Stuck); Sfx("rockBreak", 1.2f); Shake(5, .4f); for (int f = 0; f <= 24; f++) { sink = f / 24f; if (f % 3 == 0) Dirt(cx + Rand(-90, 90), 3); yield return null; }
            hittable = harmful = false; moundX = cx; float hunt = phase > 1 ? 1.05f : 1.3f, sp = (phase > 1 ? 360 : 300) * speedMul; float rum = 0; for (float t = 0; t < hunt; t += 1 / 60f) { moundX = Clamp(moundX + Clamp(bead.cx - moundX, -sp / 60, sp / 60), Lo + w / 2, Hi - w / 2); if (Rnd() < .35f) Dirt(moundX + Rand(-40, 40), 1); if ((rum -= 1 / 60f) < 0) { rum = .22f; Sfx("rustle", .8f, .6f); Shake(2, .1f); } x = moundX - w / 2; yield return null; }
            float ex = moundX; Sfx("warn"); Shake(3, .5f); Warn(ex - 72, GY - 250, 144, 250, .55f); fissure.enabled = true; x = ex - w / 2; FacePlayer(); Both(High); want[Rear] = 1.3f; want[Mand] = 1; want[Crouch] = 0; yield return .55f;
            Sfx("burst", 1.3f, .8f); Sfx("screech"); Shake(10, .45f); g.cam.Kick(0, -8); Zone(ex - 72, GY - 250, 144, 250, .3f); Dirt(ex, 22, 420); fx.Bits(ex, GY, 14, Palette.Bone, 460, -1.57f, 1.6f); fissure.enabled = false; moundX = -1; for (int f = 0; f <= 10; f++) { sink = 1 - f / 10f; if (f > 2) hits.Add(BodyBox()); yield return null; }
            sink = 0; hittable = harmful = true; Squash(.9f, 1.12f); yield return .1f; Rest(); if (phase > 1) { yield return .25f; Chain(DistX() < 240 ? "reap" : "mortar"); yield break; } want[Open] = want[Crouch] = .8f; shiver = .6f; yield return .95f; Rest(); yield return .1f;
        }

        IEnumerator Brood()
        {
            FacePlayer(); want[Swell] = 1; want[Rear] = .3f; want[Tail] = .5f; tele = .55f; Sfx("rustle", 1, .8f); yield return .55f; int n = phase > 1 ? 3 : 2; for (int i = 0; i < n; i++) { Lay(bead.cx + (i - (n - 1) / 2f) * 200 + Rand(-40, 40), .9f); want[Swell] = .2f; want[Tail] = .9f; yield return .22f; want[Swell] = 1; want[Tail] = .5f; yield return .1f; }
            if (phase > 1) for (int i = minions.FindAll(m => m.def.id == "gnash_drone").Count; i < 2; i++) { Drone(); yield return .2f; } Rest(); want[Open] = .6f; yield return .8f; Rest();
        }

        IEnumerator Vault()
        {   // up into the hive roof; her shadow hunts you; she folds and drops, blades down
            FacePlayer(); want[Fly] = 1; want[Crouch] = .6f; tele = .5f; Sfx("buzz", 1.4f, .7f); yield return .45f; noPhysics = flying = true; want[Crouch] = 0; Dirt(cx, 12); yield return GlideTo(ClampX(x), FlyY, .7f); noPhysics = true; const float T = 1.3f; var sh = Warn(cx - 110, GY - 70, 220, 70, T + .68f); for (float t = 0; t < T; t += F) { float to = ClampX(bead.cx - w / 2), sp = 340 * F; x += Clamp(to - x, -sp, sp); FacePlayer(); sh.box.x = cx - 110; if ((int)(t * 4) != (int)((t - F) * 4)) Sfx("buzz", .6f, .7f); yield return null; }
            want[Fly] = 0; want[Rear] = -.7f; Both(Plunge); want[Mand] = 1; tele = .4f; Sfx("screech", 1, 1.1f); yield return .4f; yield return GlideTo(x, GY - h, .26f, "in"); noPhysics = flying = false; vy = 0; Sfx("slam", 1.4f, .8f); Shake(11, .4f); g.HitStop(.05f); g.cam.Kick(0, 7); strikeT = .3f; Both(Stuck); want[Crouch] = 1.2f; want[Open] = 1; want[Rear] = -.3f; want[Reach] = .8f; Squash(1.2f, .8f); Zone(cx - 110, GY - 70, 220, 70, .14f); Dirt(cx - 70, 12, 300); Dirt(cx + 70, 12, 300);
            for (int i = 0; i < 4; i++) { float X = Clamp(bead.cx + (i - 1.5f) * 170 + Rand(-30, 30), Lo + 40, Hi - 40), y0 = room.CeilingAbove(X, GY - 60) + 16; WarnFloor(X - 22, 44, speedMul, 26); var s = Fire(X, y0, 0, 0, new Opt { gravity = 2 * (GY - 10 - y0), art = A_ + "clod", r = 11, noScale = true, life = 2, color = "#fff6d8" }); fx.Dust(X, y0, 3, look.dust, 90, 1.57f, 1); }   // clods of comb shaken loose
            shiver = .8f; yield return 1.1f; Rest(); yield return .2f;   // her face is in the floor
        }

        // ---- phase 3: the nuptial flight
        IEnumerator Takeoff() { FacePlayer(); want[Fly] = 1; want[Crouch] = .8f; tele = .45f; Sfx("buzz", 1.4f, .7f); yield return .45f; noPhysics = flying = true; airN = 0; want[Crouch] = 0; want[Rear] = .4f; Dirt(cx, 14, 260); yield return GlideTo(ClampX(x), FlyY, .6f, "out"); noPhysics = true; want[Rear] = 0; }
        IEnumerator Strafe()
        {   // one pass along the roof, laying bile on marked spots with gaps between
            airN++; int s = bead.cx < arena.cx ? 1 : -1; float x0 = s > 0 ? Lo + 60 : Hi - w - 60, x1 = s > 0 ? Hi - w - 60 : Lo + 60; facing = x0 < x ? -1 : 1; yield return GlideTo(x0, FlyY, Max(.5f, Abs(x - x0) / 1000)); noPhysics = true; facing = s; want[Throat] = want[Mand] = 1; want[Rear] = -.5f; tele = .5f; Sfx("charge", .9f, .7f); const float sp = 460; float dist = Abs(x1 - x0), y0 = y + h - 40, fall = Mathf.Sqrt(2 * (GY - 11 - y0) / 1500);
            float Drop(int i) => 70 + i * 140; for (int i = 0; Drop(i) < dist; i++) { float X = x0 + w / 2 + s * Drop(i) + s * 60; WarnFloor(X - 34, 68, .5f + Drop(i) / sp + fall * speedMul, 20); } yield return .5f; int k = 0; for (float t = 0; ; t += F) { float moved = Min(dist, t * sp); x = x0 + s * moved; while (Drop(k) < dist && moved >= Drop(k)) { Acid(x0 + w / 2 + s * (Drop(k) + 60), y0, 0, 0, 1500); Sfx("spit", .7f, Rand(.9f, 1.1f)); k++; } if (moved >= dist) break; yield return null; }
            want[Throat] = want[Rear] = 0; want[Mand] = .15f; yield return .5f;
        }
        IEnumerator Dive()
        {   // down a shown line, jaws first; she skids, lies open a moment, and climbs
            airN++; FacePlayer(); want[Mand] = 1; Both(Raise); want[Rear] = .5f; tele = .6f; Sfx("screech"); float Aim() => Clamp(bead.cx, Lo + w / 2 + 40, Hi - w / 2 - 40); float tx = Aim(), y1 = GY - 40; var l = WarnLine(cx, cy, tx, y1, 90, .65f); for (float t = 0; t < .65f; t += F) { if (t < .42f) tx = Aim(); facing = tx < cx ? -1 : 1; l.a = new Vector2(cx, cy); l.b = new Vector2(tx, y1); yield return null; }
            Sfx("leap", 1.2f, .7f); want[Fly] = .35f; want[Rear] = -.6f; Both(Plunge); var it = GlideTo(tx - w / 2, GY - h, Max(.25f, Hypot(tx - cx, GY - cy) / 1150), "in"); while (it.MoveNext()) { var m = Mouth; hits.Add(new Box(facing > 0 ? m.x - 20 : m.x - 70, m.y - 34, 90, 64)); yield return null; } noPhysics = true;
            Sfx("slam", 1.2f); Shake(8, .3f); g.cam.Kick(facing * 5, 5); strikeT = .3f; Both(Stuck); want[Mand] = .2f; want[Crouch] = want[Open] = 1; want[Rear] = -.2f; want[Reach] = .8f; want[Fly] = 0; Zone(cx - 100, GY - 60, 200, 60, .14f); Dirt(cx, 14, 280); for (float t = 0; t < .25f; t += 1 / 60f) { x = ClampX(x + facing * 5 * (1 - t / .25f)); yield return null; } yield return .75f; Rest(); want[Fly] = 1; Sfx("buzz", 1.2f, .7f); yield return .25f; yield return GlideTo(ClampX(x), FlyY, .55f, "out"); noPhysics = true;
        }
        IEnumerator Bombs() { airN++; FacePlayer(); want[Swell] = 1; want[Tail] = -.6f; tele = .5f; Sfx("rustle"); yield return .5f; for (int i = 0; i < 2; i++) { Lay(bead.cx + (i > 0 ? 1 : -1) * Rand(80, 200), .8f); want[Swell] = .2f; yield return .15f; want[Swell] = 1; yield return .15f; } want[Swell] = want[Tail] = 0; yield return .5f; }
        IEnumerator Crash()
        {   // three passes and she is spent
            noStagger = true; want[Fly] = .2f; want[Rear] = -.4f; Both(Limp); Sfx("screech", 1, .7f); tele = .4f; Warn(x - 10, GY - 60, w + 20, 60, .72f); yield return .35f; yield return GlideTo(x, GY - h, .4f, "in"); noPhysics = flying = false; vy = 0; airN = 0; Zone(x - 6, GY - 56, w + 12, 56, .1f); Sfx("slam", 1.4f, .8f); Shake(10, .4f); g.cam.Kick(0, 6); Dirt(cx - 60, 12, 280); Dirt(cx + 60, 12, 280); Ichor(Belly, 14, 360); noStagger = false; want[Fly] = 0; want[Crouch] = 1.3f; want[Open] = 1; Squash(1.2f, .8f); shiver = 1.6f; yield return 1.7f; Rest(); yield return .25f;
        }

        // ================================================================= the puppet
        readonly Dictionary<string, Transform> part = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> pic = new Dictionary<string, SpriteRenderer>(); readonly string[] far = { }; int shown; float flap;
        static readonly string[] HeadParts = { "ant1", "ant2", "throat", "jawL", "jawU", "head", "eyes.glow", "eyes", "hot" }, BellyParts = { "sting", "belly", "rip", "belly.glow" }, Upper = { "wingB", "wing2B", "sting", "belly", "rip", "belly.glow", "wing2", "wing", "thorax", "ruff", "ant1", "ant2", "throat", "jawL", "jawU", "head", "eyes.glow", "eyes", "hot" };
        static readonly Vector2 Neck = new Vector2(-1.75f, 3.05f), Hips = new Vector2(1, 1.8f), Waist = new Vector2(.35f, 2.9f); static readonly Vector2[] Hip = { new Vector2(.1f, 1.9f), new Vector2(-.6f, 1.9f), new Vector2(1.1f, 1.8f), new Vector2(-.1f, 1.8f) }, Foot = { new Vector2(1.5f, .06f), new Vector2(-2.1f, .06f), new Vector2(2.5f, 0), new Vector2(-1.35f, 0) };
        static Vector2 Spun(Vector2 p, Vector2 c, float deg) { float r = deg * Mathf.Deg2Rad, s = Mathf.Sin(r), k = Mathf.Cos(r); p -= c; return new Vector2(c.x + p.x * k - p.y * s, c.y + p.x * s + p.y * k); }
        void Spin(string[] names, Vector2 pivot, float deg, Vector2 by) { var q = Quaternion.Euler(0, 0, deg); foreach (var n in names) { var t = part[n]; t.localPosition = Spun(t.localPosition, pivot, deg) + by; t.localRotation = q * t.localRotation; } }
        void Turn(string n, float deg) => part[n].localRotation *= Quaternion.Euler(0, 0, deg);
        void Arm(string arm, string blade, Vector2 sh, float a1, float a2, float k) { var t = part[arm]; t.localPosition = sh; t.localRotation = Quaternion.Euler(0, 0, a1); float r = a1 * Mathf.Deg2Rad, L = 1.87f * k; var b = part[blade]; var el = sh + new Vector2(-Mathf.Cos(r) * L, -Mathf.Sin(r) * L); b.localPosition = el; if (!flying && sink <= 0 && a2 > -20 && a2 < 80) a2 = Min(a2, Mathf.Asin(Mathf.Clamp((el.y + .1f) / (4.8f * k), -.2f, 1)) * Mathf.Rad2Deg - 2); b.localRotation = Quaternion.Euler(0, 0, a2); }
        void Leg(int i, Vector2 hip, Vector2 foot, float k)
        {
            float a = 1.48f * k, b = 2.52f * k; var d = foot - hip; float D = Mathf.Clamp(d.magnitude, b - a + .05f, a + b - .02f), dir = Mathf.Atan2(d.y, d.x), bend = Mathf.Acos(Mathf.Clamp((a * a + D * D - b * b) / (2 * a * D), -1, 1)) * (d.x > 0 ? 1 : -1), h1 = dir + bend; var knee = hip + new Vector2(Mathf.Cos(h1), Mathf.Sin(h1)) * a; var e = foot - knee; var f = part["fem" + i]; f.localPosition = hip; f.localRotation = Quaternion.Euler(0, 0, h1 * Mathf.Rad2Deg); var t = part["tib" + i]; t.localPosition = knee; t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg);
        }
        protected override void Draw(float dt)
        {
            if (rig == null || part.Count < 31) return; bool asleep = mode == "dormant", air = flying || mode == "dying" && !grounded; float br = Sin(age * (asleep ? 1.5f : 2.4f)), fly = now[Fly], open = now[Open]; flap += dt * (4 + 40 * fly);
            rig.root.localPosition = new Vector3(shiver > 0 ? Sin(anim * 80) * .06f : 0, (sink >= 1 ? -40 : -sink * 7.4f) + (flying ? Sin(anim * 5) * .16f : 0), 0); int ord = sink > .02f ? Art.Fill - 1 : Art.Actor + 1; if (order.sortingOrder != ord) { order.sortingOrder = ord; SortingGroup.UpdateAllSortingGroups(); }
            // the abdomen, from the waist
            float sw = 1 + now[Swell] * .09f + br * .012f, tail = now[Tail]; foreach (var n in BellyParts) { var t = part[n]; if (n == "sting") { t.localPosition += new Vector3((sw - 1) * 4.6f + Max(0, -tail) * -.2f, 0, 0); continue; } t.localScale *= sw; } Turn("sting", tail > 0 ? tail * 16 : tail * 12); Spin(BellyParts, Waist, br * .8f + fly * -6 + (tail > 0 ? tail * 17 : tail * 14) - open * 5, new Vector2(0, -open * .12f));
            // wings: a mantle at rest, a blur in the air
            float fl = Sin(flap); void Wing(string n, float up, float amp) { Turn(n, up * fly + fl * (1.2f + amp * fly) - now[Crouch] * 5 * (1 - fly)); var t = part[n]; t.localScale = Vector3.Scale(t.localScale, new Vector3(1, 1 - fly * .25f + fly * Cos(flap) * .12f, 1)); } Wing("wing", 42, 20); Wing("wing2", 26, 24); Wing("wingB", 58, 20); Wing("wing2B", 48, 24);
            // the head: neck, jaws, antennae
            float look_ = asleep ? 0 : rig.look.y * 5 * (1 - Abs(now[Rear]) * .5f), hd = -now[Rear] * 13 + now[Crouch] * 9 + open * 5 + (asleep ? 1 : 0) - look_ + Sin(age * 1.7f) * 1.5f; Turn("jawU", -now[Mand] * 30 + 6); Turn("jawL", now[Mand] * 28 - 4); Turn("ant1", -now[Rear] * 8 + open * 24); Turn("ant2", -now[Rear] * 8 + open * 18); Spin(HeadParts, Neck, hd, new Vector2(-now[Reach] * .42f, -Abs(now[Reach]) * .05f - open * .1f)); part["ruff"].localPosition += new Vector3(-now[Reach] * .24f, 0, 0);
            // everything above the hips tips together
            float tip = -now[Rear] * 13 + now[Crouch] * 2.5f + (flying ? -4 : 0); var by = new Vector2(-now[Reach] * .3f, -now[Crouch] * .42f + br * .035f); Spin(Upper, Hips, tip, by); part["thorax"].localScale *= 1 + br * .01f;
            float low = part["jawL"].localPosition.y - .78f; if (low < .04f && !flying && sink <= 0) foreach (var n in HeadParts) part[n].localPosition += new Vector3(0, .04f - low, 0);
            Arm("arm", "blade", Spun(new Vector2(-.95f, 2.05f), Hips, tip) + by, now[N1] + br * 1.2f, now[N2] + br, 1); Arm("armB", "bladeB", Spun(new Vector2(-1.15f, 2.2f), Hips, tip) + by, now[F1] - br * 1.2f, now[F2] - br, .92f);
            for (int i = 0; i < 4; i++) { var hp_ = Spun(Hip[i], Hips, tip * .6f) + by; float ph = walk * 2 + i * 2.2f + (i > 1 ? PI : 0), go = rig.going * (air ? 0 : 1); var ft = air || sink > 0 ? hp_ + new Vector2((i % 2 == 0 ? .9f : -.6f) + Sin(anim * 7 + i) * .12f, -1.75f + Sin(anim * 9 + i * 2) * .14f) : Foot[i] + new Vector2(Cos(ph) * .42f * go + (i % 2 == 0 ? .25f : -.25f) * now[Crouch], Max(0, Sin(ph)) * .4f * go); Leg(i, hp_, ft, i < 2 ? .9f : 1); }
            for (int i = smears.Count - 1; i >= 0; i--) { var s = smears[i]; s.t += dt; float k = s.t / s.max; if (k >= 1) { Kit.Kill(s.r.gameObject); smears.RemoveAt(i); } else s.r.color = Color.white.A(Mathf.Clamp01((1 - k) * 1.8f)); }
            // light and wear
            if (shown != cracked) { shown = cracked; pic["head"].sprite = Art.Get(A_ + (cracked > 1 ? "head3" : "head2")); } float lit = asleep || mode == "dying" ? 0 : mode == "intro" ? wake : stunned ? .25f : 1; bool hot = cracked > 1 || tele > 0 && lit > .5f; pic["eyes"].color = Color.white.A(hot ? 0 : lit); pic["hot"].color = Color.white.A(hot ? lit : 0); pic["eyes.glow"].color = (hot ? new Color(1, .7f, .35f) : Color.white).A(lit * (tele > 0 ? 1 : .55f)); pic["throat"].color = Color.white.A(now[Throat] * (.8f + .2f * Sin(anim * 24)));
            pic["rip"].enabled = cracked > 1; float glow_ = (asleep ? .35f : .6f) + now[Swell] * .5f + (frenzy ? .3f : 0) + br * .06f; if (mode == "dying") glow_ = 1.2f; pic["belly.glow"].color = Color.white.A(Mathf.Clamp01(glow_)); lamp.intensity = sink > .4f ? 0 : .3f + glow_ * .7f; foreach (var n in far) pic[n].color = new Color(.56f, .5f, .62f, 1);
            // the hunting heap
            bool on = moundK > .02f; mound.enabled = on; if (on) { float k = moundK, sh = fissure.enabled ? Sin(anim * 70) * .07f : Sin(anim * 26) * .02f; if (moundX >= 0) moundAt = Lerp(moundAt <= 0 ? moundX : moundAt, moundX, U.Damp(40, dt)); mound.transform.position = U.W(moundAt, GY + 3) + new Vector3(sh, 0, 0); mound.transform.localScale = new Vector3(.78f + (1 - k) * .3f, k * (fissure.enabled ? .92f : .74f) + sh, 1); } else moundAt = 0; if (fissure.enabled) { fissure.transform.position = U.W(moundX, GY - 2); fissure.color = Color.white.A(.75f + .25f * Sin(anim * 30)); }
        }
        float moundAt;
    }
}
