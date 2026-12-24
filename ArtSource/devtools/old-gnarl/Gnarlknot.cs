using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Runs nested IEnumerators at the sim rate: yield a float to wait that many seconds, null for one step.
    public class Script
    {
        readonly Stack<IEnumerator> st = new Stack<IEnumerator>(); float wait; public bool Done => st.Count == 0;
        public void Start(IEnumerator e) { st.Clear(); st.Push(e); wait = 0; } public void Stop() => st.Clear();
        public void Step(float dt)
        {
            if ((wait -= dt) > 0) return; wait = 0;
            while (st.Count > 0) { var t = st.Peek(); if (!t.MoveNext()) { if (st.Count > 0 && st.Peek() == t) st.Pop(); continue; } if (t.Current is IEnumerator n) { st.Push(n); continue; } if (t.Current is float f) wait = f; return; }
        }
    }

    /// The Tangled Warden: the Fray's lost knitting, balled up around old needles and woken angry.
    /// It fights like a knitter: stabbing, throwing and reeling needles, a rope arm with a knot for a fist.
    public class Gnarlknot : Foe
    {
        public enum Mode { Asleep, Intro, Fight, Reeling, Dying } public Mode mode = Mode.Asleep; public int phase = 1; public string attack = ""; public readonly Dictionary<string, int> used = new Dictionary<string, int>();
        readonly Script script = new Script(); readonly Queue<string> chain = new Queue<string>(); readonly List<string> hist = new List<string>(); readonly List<Fx.Warning> warns = new List<Fx.Warning>(); class Zone { public Box b; public float t; } readonly List<Zone> zones = new List<Zone>(); class Snag { public DynTube t; public float x, top, life, max; public Zone z; } readonly List<Snag> snags = new List<Snag>();
        // pose, eased toward its targets
        float crouch, rear, open, jaw, lean, shrug, heap = 1, tCrouch, tRear, tOpen, tJaw, tLean, tShrug, tHeap = 1; bool holding, fistLock, hanging, moving; float needleAng, stagger, staggerT, walk; Vector2 fist, anchor; Vector2? fistRel, fistAt; float GY => groundY; float groundY, L0, L1;
        // model
        readonly Transform ball, patchT, jawT, heart, armNeedle, fistT; readonly Transform[] foot = new Transform[4], back = new Transform[4], holes; readonly Transform[] btn = new Transform[2]; readonly DynTube arm, armStripe; readonly Light eyeL, heartL; int torn; float spinV, spin;

        public Gnarlknot(Game g, Marker m) : base(g, MX(m, 130), MY(m, 116), 130, 116, 210, "gnarlknot")
        {
            weight = 99; glints = 40; yarn = Palette.Cloth; stuffing = Palette.Cotton; face = -1; groundY = b.y + b.h; L0 = 40; L1 = g.room.PxW - 40;
            ball = Kit.Node("ball", body, new Vector3(0, 2.05f, .4f)); Color c0 = Palette.Cloth.X(.95f), c1 = Palette.Dusk.X(1.7f), c2 = Palette.Felt.X(.8f);
            Kit.Put(ball, Kit.Cached("gkcore", q => { q.col = new Color(.35f, .5f, 0, 1); return q.Ball(Vector3.zero, new Vector3(1.8f, 1.72f, 1.5f), 26); }), Kit.Felt(Palette.Dusk));
            Kit.Put(ball, Kit.Cached("gkw0", q => q.Windings(Vector3.zero, new Vector3(1.84f, 1.76f, 1.54f), 11, 5, .1f, new System.Random(3), .7f, 1.2f, 40)), Kit.Yarn(c0)); Kit.Put(ball, Kit.Cached("gkw1", q => q.Windings(Vector3.zero, new Vector3(1.92f, 1.84f, 1.62f), 6, 4, .1f, new System.Random(8), .7f, 1.2f, 40)), Kit.Yarn(c1)); Kit.Put(ball, Kit.Cached("gkw2", q => q.Windings(Vector3.zero, new Vector3(1.98f, 1.9f, 1.68f), 3, 3, .09f, new System.Random(15), .8f, 1.2f, 40)), Kit.Yarn(c2)); Kit.Put(ball, Kit.Cached("gkw3", q => q.Windings(Vector3.zero, new Vector3(2.02f, 1.94f, 1.72f), 2, 1, .055f, new System.Random(21), 1, 1.1f, 40)), Kit.Yarn(Palette.Red));
            // loose ends
            Kit.Put(ball, Kit.Cached("gkloose", q => { var r = new System.Random(5); for (int i = 0; i < 16; i++) { float a = (float)r.NextDouble() * 6.28f, e = (float)r.NextDouble() * 1.4f - .2f; var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * .7f).normalized; var p = Vector3.Scale(d, new Vector3(1.85f, 1.8f, 1.55f)); q.Tube(Kit.Curve(p, p + d * .5f, p + d * .5f + new Vector3((float)r.NextDouble() - .5f, -.7f, 0), 8), f => .06f * (1.2f - f * .6f), 6, true, .8f); } return q; }), Kit.Yarn(c2));
            // face: a sewn patch and two button eyes, lit from inside
            patchT = Kit.Node("patch", body, new Vector3(0, 2.1f, -1.22f)); Kit.Put(patchT, Kit.Cached("gkpatch", q => { int st = q.v.Count; q.Slab(Vector3.zero, new Vector3(1.12f, .8f, .1f), .09f, null, 10); for (int i = st; i < q.v.Count; i++) { var v = q.v[i]; v.z += (v.x * v.x * .24f + v.y * v.y * .3f); q.v[i] = v; } return q; }), Kit.Weave(Palette.Bone.X(.92f), .7f)); Kit.Put(patchT, Kit.Cached("gkpst", q => { for (int i = 0; i < 26; i++) { float a = i / 26f * 6.283f, x = Mathf.Clamp(Mathf.Cos(a) * 1.45f, -1.1f, 1.1f), y = Mathf.Clamp(Mathf.Sin(a) * 1.15f, -.78f, .78f), z = x * x * .24f + y * y * .3f - .1f; var n = new Vector3(Mathf.Abs(x) > 1.05f ? Mathf.Sign(x) : 0, Mathf.Abs(y) > .75f ? Mathf.Sign(y) : 0, 0) * .13f; q.Tube(new[] { new Vector3(x, y, z) - n + Vector3.back * .02f, new Vector3(x, y, z - .1f), new Vector3(x, y, z + .08f) + n }, .04f, 6); } return q; }), Kit.Yarn(Palette.Red));
            holes = new Transform[2]; for (int i = 0; i < 2; i++) { btn[i] = Kit.Button(patchT, new Vector3(i == 0 ? -.45f : .47f, i == 0 ? .16f : .12f, -.06f), i == 0 ? .44f : .37f, Palette.Ink.To(Palette.Dusk, .4f), Palette.Danger.To(Palette.Candle, .5f), true); }
            jawT = Kit.Node("jaw", patchT, new Vector3(0, -.42f, -.03f)); Kit.Put(jawT, Kit.BallMesh, Kit.Felt(Palette.Ink), new Vector3(0, 0, .02f), new Vector3(.55f, .2f, .09f)); Kit.Put(jawT, Kit.Cached("gkteeth", q => { for (int i = -3; i <= 3; i++) q.Tube(new[] { new Vector3(i * .15f - .03f, .2f, -.08f), new Vector3(i * .15f + .03f, -.2f, -.08f) }, .03f, 5); return q; }), Kit.Yarn(Palette.Red)); eyeL = Kit.Lamp(patchT, Palette.Danger.To(Palette.Candle, .4f), 20, 7, new Vector3(0, 0, -1.2f));
            heart = Kit.Put(body, Kit.YarnBallMesh(77, 9, 4, .08f), Kit.Lit(Palette.Red, 1.5f), new Vector3(.1f, 1.85f, -1.15f), Vector3.one * .01f, null, false, "heart"); heartL = Kit.Lamp(heart, Palette.Red, 0, 9, new Vector3(0, 0, -1));
            for (int i = 0; i < 4; i++) { back[i] = Kit.Node("back", ball); var dirA = new[] { 38f, 14f, -12f, -40f }[i]; Kit.Needle(back[i], Quaternion.Euler(0, 0, dirA) * Vector3.up * .6f, 3.1f, .085f, i % 2 == 0 ? Palette.Red : Palette.Candle, i % 2 == 1, Quaternion.Euler(-14, 0, dirA + 180)); foot[i] = Kit.Put(tr, Kit.YarnBallMesh(50 + i % 2, 7, 5, .09f), Kit.Yarn(c1), default, new Vector3(.5f, .36f, .5f)); }
            armNeedle = Kit.Needle(g.actors, Vector3.zero, 3.9f, .085f, Palette.Red); arm = new DynTube(g.actors, Kit.Yarn(c0.X(1.1f)), 10); armStripe = new DynTube(g.actors, Kit.Yarn(Palette.Red), 6); fistT = Kit.Node("fist", g.actors); Kit.Put(fistT, Kit.YarnBallMesh(61, 8, 5, .1f), Kit.Yarn(c0.X(1.25f)), default, Vector3.one * .66f); Kit.Put(fistT, Kit.Cached("gkfistband", q => q.Windings(Vector3.zero, Vector3.one * .7f, 2, 2, .06f, new System.Random(6))), Kit.Yarn(Palette.Red));
            armNeedle.gameObject.SetActive(false); fist = RestFist(); Built(); foreach (var r in fistT.GetComponentsInChildren<MeshRenderer>()) { }
        }
        public override void Gone() { foreach (var t in new[] { armNeedle, arm.tr, armStripe.tr, fistT }) if (t) Object.Destroy(t.gameObject); foreach (var s in snags) Object.Destroy(s.t.tr.gameObject); }

        // ---------------------------------------------------------------- helpers
        float By => b.y + b.h - 62; Vector2 Loc(float x, float y) => new Vector2(cx + x * face, By + y); float Dist => Mathf.Abs(DX); int DirTo => To; float R(float a, float c) => U.Rand(a, c); float Clx(float x, float pad = 60) => Mathf.Clamp(x, L0 + pad, L1 - pad);
        Vector2 RestFist() => hanging ? new Vector2(cx + face * 54, By + 74 + Mathf.Sin(age * 2) * 5) : new Vector2(cx + face * (92 + (moving ? Mathf.Cos(walk) * 14 : Mathf.Sin(age * 1.6f) * 3)), GY - 17 - (moving ? Mathf.Max(0, Mathf.Sin(walk)) * 18 : 0));
        Fx.Warning Warn(float x, float y, float w, float h, float t) { var q = g.fx.Warn(new Box(x, y, w, h), t); warns.Add(q); return q; }
        Zone Hitbox(float x, float y, float w, float h, float t) { var z = new Zone { b = new Box(x, y, w, h), t = t }; zones.Add(z); return z; }
        void Snd(string s, float v = 1, float p = 1) => g.snd.Play(s, v, p); void Shake(float t) => g.cam.AddTrauma(t); void Face() => face = DirTo; void Puff(float x, float y, int n, float sp = 230) { g.fx.Dust(x, y, n, Palette.Felt, sp, -1.57f, 2.6f, .8f); g.fx.Fluff(x, y, n, Palette.Cotton, sp * 1.1f, -1.57f, 2); }
        public override IEnumerable<Box> Hurt { get { yield return heap > .5f ? new Box(b.x + 6, b.y + 34, b.w - 12, b.h - 34) : new Box(cx - 60, By - 58, 120, 116); if (mode == Mode.Fight) yield return new Box(fist.x - 22, fist.y - 22, 44, 44); } }
        public override IEnumerable<Box> Harm { get { if (mode != Mode.Fight) yield break; if (stunT <= 0 && open < .4f) yield return new Box(cx - 48, By - 44, 96, 100); foreach (var z in zones) yield return z.b; } }
        public override bool Hittable => mode == Mode.Fight || mode == Mode.Reeling || mode == Mode.Asleep;

        IEnumerator Lunge(int d, float dist, float time) { float x0 = b.x, x1 = Mathf.Clamp(b.x + d * dist, L0, L1 - b.w); for (float t = 0; t < time; t += U.DT) { float k = t / time; b.x = Mathf.Lerp(x0, x1, 1 - (1 - k) * (1 - k)); yield return null; } b.x = x1; }
        IEnumerator Glide(float x, float y, float time, bool accel) { float x0 = b.x, y0 = b.y; for (float t = 0; t < time; t += U.DT) { float k = t / time; k = accel ? k * k : k * k * (3 - 2 * k); b.x = Mathf.Lerp(x0, x, k); b.y = Mathf.Lerp(y0, y, k); yield return null; } b.x = x; b.y = y; }
        IEnumerator Leap(float x, float hgt, float time) { float x0 = b.x, y0 = b.y; gravity = 0; x = Mathf.Clamp(x - b.w / 2, L0, L1 - b.w); for (float t = 0; t < time; t += U.DT) { float k = t / time; b.x = Mathf.Lerp(x0, x, k); b.y = y0 - Mathf.Sin(k * Mathf.PI) * hgt; yield return null; } b.x = x; b.y = y0; gravity = 2000; Snd("land", 1.4f, .7f); Shake(.25f); Puff(cx, GY, 6); }

        // ---------------------------------------------------------------- flow
        public override void Step(float dt)
        {
            float k = U.Damp(13, dt); void E(ref float v, float t) => v += (t - v) * k; E(ref crouch, tCrouch); E(ref rear, tRear); E(ref open, tOpen); E(ref jaw, tJaw); E(ref lean, tLean); E(ref shrug, tShrug); E(ref heap, tHeap);
            stunT -= dt; tele -= dt; if ((staggerT -= dt) < 0) stagger = 0; for (int i = zones.Count - 1; i >= 0; i--) if ((zones[i].t -= dt) <= 0) zones.RemoveAt(i);
            float ox = b.x; if (mode == Mode.Asleep) { if (Dist < 330 && bead.m.grounded && !bead.dead) Begin(); }
            script.Step(dt); if (gravity > 0 && mode != Mode.Asleep) { b.x = Mathf.Clamp(b.x + vx * dt, L0, L1 - b.w); b.y = Mathf.Min(b.y + 900 * dt, GY - b.h); } moving = Mathf.Abs(vx) > 5; if (moving) walk += dt * 11; spinV = Mathf.Lerp(spinV, -(b.x - ox) / dt * .45f, U.Damp(8, dt)); spin += spinV * dt;
            if (!fistLock) { var to = fistAt ?? (fistRel != null ? Loc(fistRel.Value.x, fistRel.Value.y) : RestFist()); fist = Vector2.Lerp(fist, to, U.Damp(18, dt)); }
            if (mode == Mode.Fight && script.Done) Next(); if (torn >= 2 && U.Chance(14)) g.fx.Spark(cx + face * 20 + R(-20, 20), By + R(-10, 20), 1, Palette.Red, 60, -1.57f, 1, .12f, .7f);
            for (int i = snags.Count - 1; i >= 0; i--) { var s = snags[i]; s.life -= dt; if (s.life <= 0) { Object.Destroy(s.t.tr.gameObject); snags.RemoveAt(i); } }
        }
        void Begin() { mode = Mode.Intro; g.sealed_ = true; g.snd.Music("boss_gnarlknot"); script.Start(Intro()); }
        IEnumerator Intro()
        {
            bead.locked = true; g.cam.focus = new Vector2(cx - 40, By - 40); g.cam.focusZoom = .68f; Snd("rustle", 1.5f, .6f); yield return .45f; tHeap = 0; Snd("rustle", 1.6f, .8f); Puff(cx, GY, 10); yield return .55f; Face();
            Snd("bossRoar", 1.3f); Shake(.75f); g.cam.Punch(1); tRear = 1; tJaw = 1; fistRel = new Vector2(10, -140); g.fx.Ring(cx, By, 30, 340, .7f, Palette.Danger); g.hud.BossTitle("Gnarlknot", "The Tangled Warden"); for (float t = 0; t < .9f; t += U.DT) { if (U.Chance(40)) g.fx.Bits(cx + face * 30, By, 1, Palette.Felt, 420); yield return null; } tRear = tJaw = 0; fistRel = null; yield return .55f; bead.locked = false; g.cam.focus = null; g.hud.Boss(this); mode = Mode.Fight; yield return .25f;
        }
        void Next()
        {
            string a; if (chain.Count > 0) a = chain.Dequeue(); else
            {
                float d = Dist; bool above = bead.cy < b.y + 24 && d < 120; string l1 = hist.Count > 0 ? hist[hist.Count - 1] : "", l3 = hist.Count > 2 ? hist[hist.Count - 3] : "", l2 = hist.Count > 1 ? hist[hist.Count - 2] : "";
                var w = new Dictionary<string, float> { { "thrust", d < 340 ? 3.2f : .5f }, { "slam", d > 130 && d < 470 ? 2.7f : .7f }, { "toss", d > 250 ? 2.4f : 1 }, { "bristle", above ? 7 : d < 110 ? 1.6f : 0 }, { "snare", phase > 1 ? 1.9f : 0 }, { "rain", phase > 2 ? 1.6f : 0 }, { "approach", d > 380 ? 1.7f : 0 } };
                float sum = 0; foreach (var n in new List<string>(w.Keys)) { if (n == l1) w[n] *= n == "bristle" ? 0 : .12f; if (n == l2 && l1 == l3) w[n] *= .25f; sum += w[n]; } float r = UnityEngine.Random.value * sum; a = "thrust"; foreach (var q in w) if ((r -= q.Value) <= 0 && q.Value > 0) { a = q.Key; break; }
            }
            Do(a);
        }
        public void Do(string a) { attack = a; hist.Add(a); used[a] = used.TryGetValue(a, out var c) ? c + 1 : 1; script.Start(a switch { "thrust" => Thrust(), "slam" => Slam(), "toss" => Toss(), "bristle" => Bristle(), "snare" => Snare(), "rain" => Rain(), _ => Approach() }); }
        void Interrupt() { script.Stop(); foreach (var w in warns) w.dead = true; warns.Clear(); zones.Clear(); foreach (var s in snags) s.life = Mathf.Min(s.life, .2f); chain.Clear(); if (hanging) hanging = false; gravity = 2000; fistLock = false; fistAt = fistRel = null; holding = false; vx = 0; tele = 0; tCrouch = tRear = tLean = tJaw = tShrug = tOpen = 0; }

        public override bool Hit(float dmg, Vector2Int dir, bool heavy)
        {
            if (mode == Mode.Asleep) { Begin(); return true; } bool was = open > .4f; base.Hit(was ? dmg * 1.25f : dmg, dir, heavy); if (dead) return true; g.hud.BossHp(hp / maxHp); stagger += dmg; staggerT = 2.6f; if (was) g.fx.Fluff(cx, By, 8, Palette.Cotton, 330);
            int want = hp < maxHp * .33f ? 3 : hp < maxHp * .68f ? 2 : 1; if (want > phase && mode == Mode.Fight) { phase = want; Interrupt(); mode = Mode.Reeling; script.Start(Unwind(want)); } else if (stagger >= 52 && mode == Mode.Fight && !hanging) { Interrupt(); mode = Mode.Reeling; script.Start(Staggered()); } return true;
        }
        IEnumerator Staggered() { stagger = 0; Snd("bossHit", 1.5f); g.SlowMo(.3f, .35f); Shake(.5f); g.fx.Bits(cx, By, 26, Palette.Felt, 460); tCrouch = 1; tJaw = .6f; tOpen = 1; fistRel = new Vector2(66, 56); yield return 1.9f; tCrouch = tJaw = tOpen = 0; fistRel = null; stagger = 0; mode = Mode.Fight; yield return .15f; }
        IEnumerator Unwind(int n)
        {
            tRear = 1; tJaw = 1; fistRel = new Vector2(0, -150); Snd("bossRoar", 1.4f, n == 3 ? .85f : 1); Shake(.9f); g.SlowMo(.25f, .45f); g.cam.Punch(1); yield return .5f; torn = n - 1; var p = Loc(40, 0);
            g.fx.Bits(cx, By, 40, n == 2 ? Palette.Felt : Palette.Red, 560, -1.57f, 6.28f, .34f, 1.3f); g.fx.Fluff(cx, By, 26, Palette.Cotton, 420, -1.57f, 6.28f, .5f, 1.4f); g.fx.Ring(cx, By, 30, 300, .7f, n == 2 ? Palette.Moon : Palette.Red); Snd(n == 2 ? "phase" : "explode", 1.3f); if (bead.m.grounded == false || Dist < 150) { bead.m.vx = -DirTo * -420; bead.m.lockX = .15f; } yield return .7f; tRear = tJaw = 0; fistRel = null; mode = Mode.Fight; yield return .25f; if (n == 3) chain.Enqueue("rain"); else chain.Enqueue("snare");
        }
        protected override void Die() { if (mode == Mode.Dying) return; Interrupt(); mode = Mode.Dying; hp = 0; foreach (var e in g.ents) if (e is Shot) e.dead = true; script.Start(Dying()); }
        IEnumerator Dying()
        {
            g.hud.Boss(null); g.snd.Music(null); g.SlowMo(.12f, 1.1f); g.HitStop(.25f); Shake(1); g.cam.focus = new Vector2(cx, By); g.cam.focusZoom = .7f; g.cam.Punch(1); bead.invuln = 9; tCrouch = 1; tOpen = 1; tJaw = 1; fistRel = new Vector2(70, 60);
            for (float t = 0; t < 2.3f; t += U.DT) { spin += t * 5; if (U.Chance(26)) { g.fx.Bits(cx + R(-60, 60), By + R(-50, 50), 5, U.Rand(0, 1) < .5f ? Palette.Felt : Palette.Red, 520, -1.57f, 6.28f, .3f, 1.3f); Shake(.14f); } if (U.Chance(5)) Snd("hit", 1, .6f + t * .3f); yield return null; }
            Snd("bossDie", 1.4f); Snd("explode"); Shake(1); g.fx.Pop(cx, By, 700, Palette.Candle, .5f); g.fx.Ring(cx, By, 30, 560, 1, Palette.Cotton); g.fx.Bits(cx, By, 90, Palette.Felt, 800, -1.57f, 6.28f, .4f, 2.2f); g.fx.Bits(cx, By, 40, Palette.Red, 800, -1.57f, 6.28f, .4f, 2.2f); g.fx.Fluff(cx, By, 60, Palette.Cotton, 520, -1.57f, 6.28f, .7f, 2.2f); Glint.Burst(g, cx, By, glints); tr.gameObject.SetActive(false); fistT.gameObject.SetActive(false); arm.On = armStripe.On = false; armNeedle.gameObject.SetActive(false); g.save.Set("gnarlknot"); g.save.Write(); yield return 1.4f; g.cam.focus = null; g.sealed_ = false; g.snd.Play("unlock", 1.3f); g.hud.Banner("The Warden unravels", "Its thread was only ever trying to hold on."); g.snd.Music(room.music); dead = true;
        }

        // ---------------------------------------------------------------- moves
        IEnumerator Approach() { Face(); for (float t = 0; t < .85f && Dist > 220; t += U.DT) { vx = face * (210 + phase * 35); yield return null; } vx = 0; yield return .08f; if (Dist < 370) chain.Enqueue("thrust"); }

        IEnumerator Thrust()
        {   // a low stab: jump it. The needle snags in the floor.
            Face(); int f = face; holding = true; needleAng = 2; tCrouch = 1; tLean = -.7f; tJaw = .35f; fistRel = new Vector2(-14, 40); Snd("rustle"); float wind = phase > 1 ? .5f : .64f; tele = wind; float c1 = Mathf.Clamp(cx + f * 110, L0 + b.w / 2, L1 - b.w / 2), x0 = c1 + f * 44; const float reach = 205; float zx = f > 0 ? x0 : x0 - reach; Warn(zx, GY - 42, reach, 42, wind); yield return wind;
            Snd("thrust", 1.3f); tLean = .8f; tJaw = 0; fistRel = new Vector2(108, 42); Hitbox(zx, GY - 40, reach, 40, .2f); yield return Lunge(f, 110, .11f); g.fx.Spark(cx + f * 200, GY - 18, 12, Palette.Steel, 700, f > 0 ? 0 : Mathf.PI, .7f); g.cam.Kick(f * 4, 0); needleAng = -16; Shake(.25f); Snd("clink"); Puff(cx + f * 210, GY, 5);
            if (phase < 2) { tOpen = 1; yield return .85f; }
            else
            {
                yield return .28f; if (phase > 2 && DirTo != f)
                { face = -f; needleAng = 4; fistRel = new Vector2(10, 44); tele = .4f; Snd("rustle"); float bx = face > 0 ? cx + 40 : cx - 40 - 180; Warn(bx, GY - 46, 180, 46, .4f); yield return .4f; Snd("thrust", 1.2f, 1.1f); fistRel = new Vector2(108, 42); Hitbox(bx, GY - 44, 180, 44, .16f); yield return Lunge(face, 44, .08f); needleAng = -16; yield return .22f; }
                int h = face; tRear = .4f; tele = .45f; needleAng = -26; float rx = h > 0 ? cx + 40 : cx - 40 - 205; Warn(rx, GY - 225, 205, 182, .45f); yield return .45f;   // the rip: stay grounded
                Snd("slash", 1.3f); tRear = 1; fistRel = new Vector2(82, -100); needleAng = 66; Hitbox(rx, GY - 222, 205, 178, .15f); float sx = cx + h * 130; g.fx.Slash(() => new Vector2(sx, GY - 120), -.6f * h + (h < 0 ? Mathf.PI : 0), 250, Palette.Steel, .24f, h < 0); Shake(.25f); yield return .2f; tOpen = 1; tRear = 0; yield return .68f;
            }
            tOpen = tCrouch = tLean = tRear = 0; holding = false; fistRel = null; yield return .2f;
        }

        IEnumerator SlamOnce(bool quick)
        {
            Face(); tRear = .8f; tJaw = .7f; fistRel = new Vector2(-24, -160); Snd("rustle"); float T = quick ? .48f : .7f; tele = T; float Rx(float x) => Clx(Mathf.Clamp(x, cx - 470, cx + 470), 20); float tx = Rx(bead.cx); var w = Warn(tx - 58, GY - 170, 116, 170, T); for (float t = 0; t < T; t += U.DT) { if (t < T - .27f) tx += Mathf.Clamp(Rx(bead.cx + bead.m.vx * .1f) - tx, -4.4f, 4.4f); w.box.x = tx - 58; yield return null; }
            fistLock = true; var s = fist; for (float t = 0; t < .1f; t += U.DT) { float k = t / .1f; fist = new Vector2(Mathf.Lerp(s.x, tx, k), Mathf.Lerp(s.y, GY - 18, k * k)); yield return null; } fist = new Vector2(tx, GY - 18); Hitbox(tx - 54, GY - 160, 108, 160, .1f); Snd("slam", 1.3f); Shake(.65f); g.cam.Kick(0, 5); g.HitStop(.05f); tRear = tJaw = 0; tLean = .5f; tCrouch = .6f; Puff(tx - 26, GY, 9, 300); Puff(tx + 26, GY, 9, 300); g.fx.Ring(tx, GY - 6, 10, 130, .35f, Palette.Moon);
        }
        IEnumerator Slam()
        {
            yield return SlamOnce(false); if (phase > 2) { yield return .28f; fistLock = false; yield return SlamOnce(true); }
            if (phase < 2) { tOpen = 1; tLean = -.4f; float x = fist.x; for (float t = 0; t < .85f; t += U.DT) { fist.x = x + Mathf.Sin(t * 40) * 3; yield return null; } tOpen = 0; fistLock = false; yield return .3f; }
            else
            {   // it drags the knot home along the floor: jump it
                yield return .15f; float f0 = fist.x, home = cx + face * 84, D = Mathf.Abs(home - f0); int d = home > f0 ? 1 : -1; Warn(Mathf.Min(f0, home) - 22, GY - 38, D + 44, 38, .42f); tLean = -.5f; tele = .42f; yield return .42f; Snd("whip"); var z = Hitbox(0, 0, 44, 36, 9); float T = Mathf.Max(.2f, D / 900); for (float t = 0; t < T; t += U.DT) { fist = new Vector2(f0 + d * D * t / T, GY - 17); z.b = new Box(fist.x - 22, GY - 36, 44, 36); if (U.Chance(60)) Puff(fist.x, GY, 1, 150); yield return null; } z.t = 0; fistLock = false; tLean = 0; tOpen = 1; yield return .55f; tOpen = 0;
            }
            tCrouch = tLean = 0; fistRel = null; yield return .18f;
        }

        Shot Pin(float x, float y, float vx, float vy, float grav, float stick) { var s = new Shot(g, x, y, vx, vy, grav, 9, true, 3.1f, stick); g.Add(s); return s; }
        IEnumerator Toss()
        {
            Face(); if (Dist < 220) { tCrouch = 1; yield return .2f; tCrouch = 0; yield return Leap(cx - face * 200, 90, .42f); Face(); }
            int n = phase > 1 ? 3 : 2; bool reel = phase > 1; tRear = .6f; tJaw = .4f; fistRel = new Vector2(-34, -126); holding = true; needleAng = 110; tele = .52f; Snd("rustle"); var xs = new List<float>(); for (int i = 0; i < n; i++) xs.Add(Clx(bead.cx + (i - (n - 1) / 2f) * 165 + R(-15, 15), 10)); const float G = 1500, T = .74f; foreach (var x in xs) Warn(x - 14, GY - 74, 28, 74, .52f + T); yield return .52f;
            Snd("throw", 1.4f); tRear = 0; fistRel = new Vector2(60, -76); holding = false; var live = new List<Shot>(); foreach (var x in xs) { var p = Loc(20, -84); live.Add(Pin(p.x, p.y, (x - p.x) / T, (GY - 9 - p.y) / T - G * T / 2, G, reel ? 3.4f : 1.7f)); yield return .06f; } yield return T; tJaw = 0;
            if (!reel) { tOpen = 1; fistRel = new Vector2(84, 50); yield return .95f; tOpen = 0; }
            else
            {   // still on their thread: it braces, then reels them all home along the floor
                fistRel = new Vector2(86, 48); tLean = -.3f; yield return .4f; float home = cx + face * 70; live.RemoveAll(s => s.dead); foreach (var s in live) Warn(Mathf.Min(s.cx, home) - 10, GY - 32, Mathf.Abs(home - s.cx) + 20, 32, .5f); tele = .5f; tLean = -.7f; tCrouch = .6f; yield return .5f; Snd("whip", 1.3f); float longest = 0;
                foreach (var s in live) { if (s.dead) continue; s.dead = true; float D = Mathf.Abs(home - s.cx); int d = home > s.cx ? 1 : -1; var q = Pin(s.cx, GY - 15, d * 660, 0, 0, 0); q.through = true; q.life = D / 660; longest = Mathf.Max(longest, q.life); } yield return longest; tLean = tCrouch = 0; tOpen = 1; yield return .6f; tOpen = 0;
            }
            fistRel = null; yield return .2f;
        }
        IEnumerator Bristle()
        {   // answers Bead sitting on its back
            tShrug = 1; tCrouch = 1; tJaw = .5f; tele = .46f; Snd("rustle", 1.3f, 1.3f); Warn(cx - 105, b.y - 100, 210, 140, .46f); yield return .46f; tShrug = -.7f; tCrouch = 0; Snd("burst", 1.4f); Shake(.4f); Hitbox(cx - 100, b.y - 98, 200, 134, .14f); g.fx.Spark(cx, b.y + 10, 26, Palette.Steel, 900, -1.57f, 1.5f, .2f, .35f); if (phase > 1) foreach (int s in new[] { -1, 1 }) g.Add(new Shot(g, cx + s * 30, b.y + 6, s * 165, -620, 1300, 10, false)); yield return .3f; tShrug = tJaw = 0; tOpen = 1; yield return .45f; tOpen = 0; yield return .12f;
        }
        IEnumerator Snare()
        {   // strands from the roof cut the room into lanes, and it follows up while you're boxed in
            Face(); tRear = 1; tJaw = 1; fistRel = new Vector2(0, -166); tele = .6f; Snd("screech"); var xs = new List<float>(); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { float x = bead.cx + s * (108 + k * 200) + R(-12, 12); if (x > L0 + 10 && x < L1 - 10 && Mathf.Abs(x - cx) > 74) xs.Add(x); } var tops = new List<float>(); foreach (var x in xs) { float tp = room.CeilingAbove(x, GY - 60); tops.Add(tp); Warn(x - 13, tp, 26, GY - tp, .6f); } yield return .6f; Snd("whip", 1.4f); Shake(.3f); tRear = 0; tJaw = .3f; fistRel = new Vector2(40, -60); float life = phase > 2 ? 3.7f : 3.1f;
            for (int i = 0; i < xs.Count; i++) { var z = Hitbox(xs[i] - 8, tops[i], 16, GY - tops[i], life - .2f); snags.Add(new Snag { t = new DynTube(g.actors, Kit.Yarn(Palette.Red), 7), x = xs[i], top = tops[i], life = life, max = life, z = z }); Puff(xs[i], tops[i] + 8, 3, 100); } yield return .42f; tJaw = 0; fistRel = null; chain.Enqueue(Dist < 320 ? "thrust" : "toss");
        }
        IEnumerator Rain()
        {   // hauls itself up to the roof; two waves of needles with a moving gap; falls exhausted
            Face(); float top = room.CeilingAbove(cx, b.y); tRear = 1; tJaw = .8f; fistRel = new Vector2(10, -156); tele = .5f; Snd("rustle", 1.4f); yield return .5f; Snd("whip"); fistLock = true; var f0 = fist; float ax = cx + face * 10; for (float t = 0; t < .16f; t += U.DT) { fist = Vector2.Lerp(f0, new Vector2(ax, top + 10), t / .16f); yield return null; } fist = anchor = new Vector2(ax, top + 10); Shake(.2f); Puff(ax, top + 6, 5, 120); hanging = true; gravity = 0; yield return Glide(Mathf.Clamp(ax - b.w / 2, L0, L1 - b.w), Mathf.Max(top + 80, GY - 350), .5f, false); float gc = bead.cx;
            for (int w = 0; w < 2; w++)
            {
                const float gap = 146; gc = w == 0 ? gc + R(-120, 120) : gc + (UnityEngine.Random.value < .5f ? -1 : 1) * R(170, 230); gc = Clx(gc, 90); if (w == 1 && Mathf.Abs(gc - bead.cx) > 300) gc = bead.cx + Mathf.Sign(gc - bead.cx) * 260; var xs = new List<float>(); for (float x = L0 + 10; x < L1 - 10; x += 68) if (x + 18 < gc - gap / 2 || x - 18 > gc + gap / 2) xs.Add(x + R(-5, 5)); tShrug = 1; tele = .95f; Snd("charge"); foreach (var x in xs) { float tp = room.CeilingAbove(x, GY - 60); Warn(x - 14, tp, 28, GY - tp, .95f); } g.fx.Ring(gc, GY - 20, 60, 20, .9f, Palette.Moon); yield return .95f; tShrug = -.5f; Snd("burst", 1.2f); Shake(.45f); foreach (var x in xs) Pin(x, room.CeilingAbove(x, GY - 60) + 40, 0, 320, 1700, .55f); yield return .72f; tShrug = 0;
            }
            tJaw = .6f; Warn(b.x - 10, GY - 52, b.w + 20, 52, .42f); yield return .42f; hanging = false; fistLock = false; fistAt = null; yield return Glide(b.x, GY - b.h, .28f, true); gravity = 2000; Hitbox(b.x - 6, GY - 48, b.w + 12, 48, .1f); Snd("slam", 1.5f, .85f); Shake(.85f); g.cam.Kick(0, 6); Puff(cx - 50, GY, 12, 320); Puff(cx + 50, GY, 12, 320); fistRel = new Vector2(80, 54); tCrouch = 1; tOpen = 1; tJaw = .4f; yield return 1.75f; tCrouch = tOpen = tJaw = tRear = 0; fistRel = null; yield return .2f;
        }

        // ---------------------------------------------------------------- presentation
        readonly Vector3[] ap = new Vector3[16], sp = new Vector3[16], thread = new Vector3[12];
        public override void Render(float a, float dt)
        {
            base.Render(a, dt); float sg = -face, br = Mathf.Sin(age * 2.2f) * .03f * (1 - heap), yaw = body.localEulerAngles.y; if (yaw > 180) yaw -= 360; float drop = heap * .75f + crouch * .36f - rear * .3f - (hanging ? .2f : 0);
            ball.localPosition = new Vector3(0, 2.05f - drop, .4f); ball.localScale = new Vector3(1 + br + heap * .12f + crouch * .07f, 1 - br - heap * .3f - crouch * .14f + rear * .08f + shrug * .07f, 1); ball.localRotation = Quaternion.Euler(0, 0, spin * .2f % 360 + face * -lean * 9); patchT.localPosition = new Vector3(-face * lean * -.1f, 2.1f - drop * 1.05f, -1.24f); patchT.localRotation = Quaternion.Euler(rear * 16 - crouch * 8 + heap * 20, 0, -face * (lean * 7) + (torn > 1 ? 9 : 0)); patchT.localScale = new Vector3(1, torn > 1 ? .8f : 1, 1); jawT.localScale = new Vector3(1, .18f + jaw * 1.25f, 1);
            float lit = mode == Mode.Asleep ? 0 : 1 - heap; eyeL.intensity = lit * (tele > 0 ? 46 : 20) * (open > .5f ? .4f : 1); btn[1].localPosition = torn > 0 ? new Vector3(.62f + Mathf.Sin(age * 2) * .05f, -.72f, -.2f) : new Vector3(.47f, .12f, -.06f); btn[1].localRotation = torn > 0 ? Quaternion.Euler(0, 0, 50 + Mathf.Sin(age * 2.4f) * 14) : Quaternion.identity; btn[0].localScale = Vector3.one * .44f * (tele > 0 ? 1.14f : 1) * (lit < .5f ? .8f : 1); heart.localScale = Vector3.one * Mathf.Lerp(heart.localScale.x, torn > 1 ? .42f + Mathf.Pow(Mathf.Abs(Mathf.Sin(age * 3.4f)), 6) * .09f : .01f, U.Damp(5, dt)); heart.localPosition = new Vector3(-.5f, 1.5f - drop, -1.45f); heartL.intensity = torn > 1 ? 36 : 0;
            for (int i = 0; i < 4; i++) { back[i].localScale = Vector3.one * (1 + shrug * .2f); float ph = walk + i * 1.57f, x = (i - 1.5f) * .82f, up = moving ? Mathf.Max(0, Mathf.Sin(ph)) * .4f : 0; foot[i].localPosition = hanging ? new Vector3(x * .7f, .25f + Mathf.Sin(age * 3 + i) * .1f, i % 2 * .7f - .3f) : new Vector3(x + (moving ? Mathf.Cos(ph) * .22f * face : 0), .3f + up, i % 2 * .8f - .35f); }
            // arm
            var o = tr.localPosition; Vector3 sh = o + new Vector3(face * (.95f + lean * .15f), 1.5f - drop + rear * .5f, -.95f), fw = U.W(fist.x, fist.y, -.85f), mid = (sh + fw) / 2; float L = (fw - sh).magnitude; mid += new Vector3(face * .5f, Mathf.Max(0, 3.6f - L) * .34f, -.2f); for (int i = 0; i < 16; i++) { float t = i / 15f; ap[i] = Vector3.Lerp(Vector3.Lerp(sh, mid, t), Vector3.Lerp(mid, fw, t), t); float q = t * 26; sp[i] = ap[i] + new Vector3(Mathf.Cos(q) * .1f, Mathf.Sin(q) * .2f, -.2f); }
            arm.Set(ap, t => .27f - .05f * Mathf.Sin(t * 3.14f)); armStripe.Set(sp, _ => .045f); fistT.localPosition = fw; fistT.localRotation = Quaternion.Euler(0, 0, fist.x * -2.2f); if (armNeedle.gameObject.activeSelf != holding) armNeedle.gameObject.SetActive(holding); if (holding) { var dir = Quaternion.Euler(0, 0, face > 0 ? needleAng : 180 - needleAng) * Vector3.right; armNeedle.localPosition = fw + dir * 2.7f + Vector3.back * .3f; armNeedle.localRotation = Quaternion.FromToRotation(Vector3.up, dir); }
            foreach (var s in snags) { float k = Mathf.Clamp01((s.max - s.life) * 9), y0 = s.top, y1 = Mathf.Lerp(y0, GY, k), fade = Mathf.Clamp01(s.life * 5); for (int i = 0; i < 12; i++) { float t = i / 11f; thread[i] = U.W(s.x + Mathf.Sin(t * 9 + age * 30) * 5 * Mathf.Sin(t * 3.14f) * (1 - k * .8f), Mathf.Lerp(y0 - 20, y1, t), .1f); } s.t.Set(thread, _ => .1f * fade); }
        }
    }
}
