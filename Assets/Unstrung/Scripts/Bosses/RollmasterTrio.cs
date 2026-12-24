using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// Whirl, Carom and Vortice: three old masters, one shared life. Each examines Bead alone while the others look on from their cushions, then all
    /// three finish together. A master is a body with its own script; in the last round one leads, another covers, and two of them can join in one form.
    [BossId("rollmasters")]
    public class RollmasterTrio : Boss
    {
        const string B_ = "boss/rollmasters."; static readonly string[] Ids = { "spin", "rebound", "cyclone" }; static readonly float[] Rad = { 44, 40, 38 }; static readonly Color[] Col = { Css("#ffc86e"), Css("#aad7ff"), Css("#a0ffe1") }, Puff = { Css("#efe4cb"), Css("#c4daf0"), Css("#bfe8c0") };
        static readonly Color Hot = Css("#ff8c6e"), Ivory = Css("#f3e7cf"), Gold = Css("#ffe6a6"), Shade = Css("#7480a4");
        static readonly string[][] Lines = { new[] { "Whirl. Be still as the axle, and strike true.", "…a clean strike. You may pass." }, new[] { "Carom! Every wall in this dojo is a friend of mine!", "Ha! You bounce back like a proper ball!" }, new[] { "Vortice. Let the wind carry you, little bead.", "…the breeze yields." } };

        /// A strip of cloth that trails behind its knot. The last point carries Whirl's weight.
        class Sash { public LineRenderer l; public SpriteRenderer plumb; public readonly Vector3[] p = new Vector3[9]; public bool made; }
        class Master
        {
            public int k; public float x, y, vx, vy, r, px, py, spinV, studs, face, roll, proll, sq, sqShown, flash, tele, wait, bow, bowShown, depth, turn = 1, outTo, outNow, wing, wingShown, tilt, tiltTo, seed, benchX; public int facing = -1, stance; public string pose = "";
            public bool active, phys = true, drive, grounded = true, busy, guard, dash, dizzy, countered, sunk, roof, spun; public readonly Stack<IEnumerator> co = new Stack<IEnumerator>();
            public Transform node, flip; public Rig rig; public SortingGroup group; public readonly Dictionary<string, Transform> part = new Dictionary<string, Transform>(); public readonly Dictionary<string, SpriteRenderer> pic = new Dictionary<string, SpriteRenderer>(); public SpriteRenderer seat; public LineRenderer wake; public readonly List<Vector3> path = new List<Vector3>(); public readonly Sash[] sash = { new Sash(), new Sash() }; public readonly SpriteRenderer[] stars = new SpriteRenderer[3]; public readonly float[] fan = { 120, 7, -120, 7 };
            public Box Box { get { float q = r * .82f; return new Box(x - q, y - q, q * 2, q * 2); } }
        }
        class Toy { public Shot o; public SpriteRenderer r; public int kind; public float t, s; } class Funnel { public Master m; public float x, y, h, wide = 1; public bool on; public readonly SpriteRenderer[] f = new SpriteRenderer[9], b = new SpriteRenderer[9]; }
        readonly Master[] ms = { }; Master focus; Master W_ => ms[0]; Master C_ => ms[1]; Master V_ => ms[2]; readonly Funnel tw = new Funnel(); readonly List<Toy> toys = new List<Toy>(); readonly SpriteRenderer hoopF, hoopB, stance, hole; readonly Material wakeMat; float roof, hoopT, hoopX, holeT, holeX, stanceA; int leader = -1; string lastTeam = "";

        public RollmasterTrio(Game g, Marker m) : base(g, m, new BossCfg { id = "rollmasters", music = "boss_optional", w = 68, h = 68, air = true, noPhysics = true, glints = 300, introTime = 2.8f, stagger = 95, staggerWindow = 2.4f, staggerTime = 1.5f, phases = new[] { .8f, .6f, .4f } })
        {
            if (dead) return; faceTurns = false; roof = room.CeilingAbove(cx, groundY - 40); trigger = new Box(cx - 250, arena.y, 500, arena.h); wakeMat = new Material(Art.Unlit) { mainTexture = Art.Tex(B_ + "wake") }; wakeMat.mainTexture.wrapMode = TextureWrapMode.Repeat; ms = new Master[3];
            for (int i = 0; i < 3; i++)
            {
                var q = ms[i] = new Master { k = i, r = Rad[i], seed = Rand(0, 10), benchX = i == 0 ? Hi - 176 : i == 1 ? Lo + 66 : Hi - 66, depth = i == 0 ? 0 : 1, active = i == 0, spinV = 0, bow = .3f }; q.x = q.px = i == 0 ? cx : q.benchX; q.y = q.py = groundY - q.r; q.node = Kit.Node(Ids[i], tr); q.flip = Kit.Node("flip", q.node); q.rig = new Rig(q.flip, B_ + Ids[i], Art.Actor + 2 + i * 2); q.group = q.rig.root.GetComponent<SortingGroup>(); string pre = B_ + Ids[i] + "."; int fan = 0, back = 0, stud = 0, crest = 0;
                foreach (var s in q.rig.root.GetComponentsInChildren<SpriteRenderer>()) { string n = s.name.Substring(pre.Length); if (n == "fan0") { bool isBack = back < 5; n = isBack ? "back" + back++ : "fan" + fan++; } else if (n == "stud0") n += "_" + stud++; else if (n == "crest0") n += "_" + crest++; else if (q.part.ContainsKey(n)) n += "b"; q.part[n] = s.transform; q.pic[n] = s; }
                q.seat = Art.Put(g.actors, B_ + "seat_" + Ids[i], Art.Prop - 2, U.W(q.benchX, groundY + 2), .82f); q.seat.color = Color.Lerp(Color.white, Shade, .6f); q.wake = Art.Thread(g.actors, 1, Art.Actor + 1); q.wake.sharedMaterial = wakeMat; q.wake.textureScale = new Vector2(.31f, 1); q.wake.widthMultiplier = q.r / 32 * 1.7f; q.wake.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .25f)); q.wake.startColor = Puff[i].A(.85f); q.wake.endColor = Puff[i].A(0); q.wake.positionCount = 0;
                for (int j = 0; j < 2; j++) { var s = q.sash[j]; s.l = Art.Thread(g.actors, 1, Art.Actor + 1); s.l.sharedMaterial = Art.TexMat(B_ + "sash_" + Ids[i]); s.l.textureMode = LineTextureMode.Stretch; s.l.textureScale = Vector2.one; s.l.numCapVertices = 0; s.l.numCornerVertices = 4; s.l.widthMultiplier = i == 0 ? .34f : i == 1 ? .42f : .4f; s.l.positionCount = 9; if (i == 0) s.plumb = Art.Put(g.actors, B_ + "plumb", Art.Actor + 1, default, .9f); }
                if (i > 0) { var kn = Art.Put(q.rig.root, B_ + "knot_" + Ids[i], 60, i == 1 ? new Vector2(1.08f, .72f) : new Vector2(.93f, .56f), .9f, -24); q.part["knot"] = kn.transform; q.pic["knot"] = kn; }
                for (int j = 0; j < 3; j++) { q.stars[j] = Art.Put(g.actors, B_ + "star", Art.Actor + 9); q.stars[j].enabled = false; }
            }
            focus = ms[0]; for (int i = 0; i < 9; i++) { tw.b[i] = Art.Put(g.actors, B_ + "gustB", Art.Actor, default, 1, 0, false); tw.f[i] = Art.Put(g.actors, B_ + "gustF", Art.Actor + 9, default, 1, 0, false); tw.b[i].enabled = tw.f[i].enabled = false; }
            SpriteRenderer Loose(string a, int o, bool lit) { var q = Art.Put(g.actors, B_ + a, o, default, 1, 0, lit); q.enabled = false; return q; } hoopF = Loose("whirlF", Art.Actor + 9, false); hoopB = Loose("whirlB", Art.Actor + 1, false); stance = Loose("stance", Art.Actor + 9, false); hole = Loose("hole", Art.Actor + 7, true);
        }
        public override void Gone()
        {
            foreach (var m in ms) if (m != null) { if (m.seat) Kit.Kill(m.seat.gameObject); if (m.wake) Kit.Kill(m.wake.gameObject); foreach (var s in m.sash) { if (s.l) Kit.Kill(s.l.gameObject); if (s.plumb) Kit.Kill(s.plumb.gameObject); } foreach (var s in m.stars) if (s) Kit.Kill(s.gameObject); }
            foreach (var l in new[] { tw.f, tw.b }) foreach (var q in l) if (q) Kit.Kill(q.gameObject); foreach (var q in new[] { hoopF, hoopB, stance, hole }) if (q) Kit.Kill(q.gameObject);
        }

        // ================================================================= three bodies, one life
        float F => speedMul / 60; float GY => groundY; float Lo => arena.x; float Hi => arena.x + arena.w; float CX(Master m, float X) => Clamp(X, Lo + m.r, Hi - m.r); void Face(Master m) => m.facing = bead.cx < m.x ? -1 : 1;
        Master Nearest() { Master best = null; float bd = 1e9f; foreach (var m in ms) if (m.active) { float d = Hypot(m.x - bead.cx, m.y - bead.cy); if (d < bd) { bd = d; best = m; } } return best; }
        public override IEnumerable<Box> HurtBoxes() { foreach (var m in ms) if (m.active) yield return m.Box; }
        public override IEnumerable<Box> HitBoxes() { foreach (var m in ms) if (m.active && !m.dizzy && !stunned) { var q = m.Box; yield return new Box(q.x + 4, q.y + 4, q.w - 8, q.h - 8); } foreach (var q in hits) yield return q; }
        /// Whirl's guard turns blows aside; struck while he stands still, he answers.
        protected override bool Shielded(int dir) { var m = Nearest(); if (m == null) return false; if (m.stance == 1) { m.countered = true; return true; } return m.guard; }
        public override void Hurt(float dmg, int dir, string src)
        {
            if (!hittable || mode != "fight") return; var m = Nearest(); if (m == null || src == "pound" && Hypot(m.x - bead.cx, m.y - bead.cy) > 120) return; m.flash = .1f; m.sq += .3f; fx.Fluff(m.x, m.y, 4, Puff[m.k], 230); base.Hurt(dmg, dir, src);
        }
        void Run(Master m, float dt)
        {
            if (m.wait > 0) { m.wait -= dt; return; }
            for (int guard = 0; guard < 40 && m.co.Count > 0; guard++) { var top = m.co.Peek(); if (!top.MoveNext()) { if (m.co.Count > 0 && m.co.Peek() == top) m.co.Pop(); continue; } switch (top.Current) { case IEnumerator sub: m.co.Push(sub); continue; case float f: m.wait += f / speedMul; return; case int n: m.wait += n / speedMul; return; default: return; } }
        }
        void Body(Master m, float dt)
        {
            m.flash -= dt; if (m.tele > 0) m.tele -= dt; m.depth = Mathf.MoveTowards(m.depth, m.active ? 0 : 1, dt * 2.6f); m.sq *= Mathf.Pow(.004f, dt); bool fast = Abs(m.spinV) > 12; m.studs += Max(m.active && mode != "dormant" ? 2.4f : 0, m.spinV) * dt; if (fast) { m.face += m.spinV * dt; m.spun = true; } else if (m.spun) { float to = Mathf.Ceil(m.face / TAU) * TAU; m.face = Mathf.MoveTowards(m.face, to, 15 * dt); if (m.face >= to) { m.face = 0; m.spun = false; } }
            float sp = Hypot(m.vx, m.vy); if (m.k == 1) { if (m.dash && !m.roof) m.roll += (m.vx >= 0 ? 1 : -1) * Max(sp, 300) / m.r * dt; else { float to = Mathf.Round(m.roll / TAU) * TAU; m.roll += (to - m.roll) * Min(1, dt * 9); if (m.grounded && Abs(to - m.roll) < .02f && Abs(m.roll) > TAU) m.roll = m.proll = 0; } }
            if (m.dash) { m.path.Insert(0, U.W(m.x, m.y)); if (m.path.Count > 11) m.path.RemoveAt(11); } else if (m.path.Count > 0) m.path.RemoveAt(m.path.Count - 1);
            if (!m.active) { if (!m.phys) return; m.vx = m.vy = 0; m.x += (m.benchX - m.x) * Min(1, dt * 3); m.y += (GY - m.r - m.y) * Min(1, dt * 5); m.grounded = true; return; }
            if (m.k == 0 && m.spinV > 20 && m.y + m.r >= GY - 2 && Rnd() < .5f) fx.Spark(m.x + Rand(-6, 6), GY - 3, 1, Palette.Gold, 240, -1.57f, 2.6f, .1f, .3f); if (m.k == 2 && mode == "fight" && Rnd() < .05f) fx.Bits(m.x + Rand(-40, 40), m.y + Rand(-30, 30), 1, Puff[2], 60);
            if (!m.phys) return; bool flies = m.k == 2; if (!flies) m.vy = Min(m.vy + 2100 * dt, 1400); m.x += m.vx * dt; m.y += m.vy * dt; if (m.x != CX(m, m.x)) { m.x = CX(m, m.x); m.vx = 0; } if (m.y - m.r < roof) { m.y = roof + m.r; m.vy = Abs(m.vy) * .5f; }
            m.grounded = false; if (m.y + m.r >= GY) { if (m.vy > 320) m.sq = .3f; m.y = GY - m.r; m.vy = 0; m.grounded = true; if (!m.drive) m.vx *= Mathf.Pow(.004f, dt); } if (flies && !m.drive) { m.vx *= Mathf.Pow(.05f, dt); m.vy *= Mathf.Pow(.05f, dt); }
        }
        /// Between moves they keep a duelling distance.
        void Drift(Master m, float dt)
        {
            if (m.busy || !m.active || m.bow > 0 || !m.phys) return; float d = bead.cx - m.x, ad = Abs(d), want = ad < 150 ? -Sign(d) * 150 : ad > 430 ? Sign(d) * 150 : 0; if (phase > 3) foreach (var o in ms) if (o != m && o.active && Abs(o.x - m.x) < 120) want += (m.x < o.x ? -1 : 1) * 120;
            m.vx += (want - m.vx) * Min(1, dt * 4); if (m.k == 2) { float hy = GY - 150 + Sin(anim * 2 + m.seed) * 14; m.vy += ((hy - m.y) * 3 - m.vy) * Min(1, dt * 4); } if (ad > 30) m.facing = Sign(d);
        }
        public override void Step(float dt)
        {
            foreach (var m in ms) { m.px = m.x; m.py = m.y; m.proll = m.roll; } base.Step(dt); if (dead || ms.Length == 0) return; if (mode == "dying") { float mid = Clamp((W_.x + C_.x + V_.x) / 3, Lo + 190, Hi - 190); foreach (var m in ms) if (m.active) { m.x += (mid + (m.k == 0 ? 0 : m.k == 1 ? -132 : 138) - m.x) * U.Damp(5, dt); if (m.k == 2) { m.phys = false; m.vx = m.vy = 0; m.y += (GY - m.r - 16 - m.y) * U.Damp(5, dt); } } } foreach (var m in ms) { if (mode == "fight") { Run(m, dt); if (!stunned) Drift(m, dt); } Body(m, dt); }
            var L = focus != null && focus.active ? focus : W_.active ? W_ : C_.active ? C_ : V_; float k = phase > 3 ? U.Damp(9, dt) : 1; x += (L.x - w / 2 - x) * k; y += (Max(L.y, GY - 250) - h / 2 - y) * k; hoopT -= dt; holeT -= dt; if (hoopT > 0) hoopX = W_.x;
        }
        protected override void Idle(float dt) { foreach (var m in ms) m.bow = .3f; }
        protected override void OnStart() { foreach (var m in ms) Face(m); }
        protected override void IntroUpdate(float dt, float t)
        {   // the old top hums up off his side, then all three bow
            W_.spinV = t < .55f ? 26 : 5; foreach (var m in ms) { m.bow = t < .3f ? .3f * (1 - t / .3f) : t is > .7f and < 1.9f ? Sin((t - .7f) / 1.2f * PI) : 0; Face(m); } if (t - dt <= 0) { Sfx("rustle", 1.4f, .8f); fx.Dust(W_.x, GY, 12, look.dust, 220); fx.Text(W_.x, W_.y - 110, "Three masters. One duel. Bow, little bead.", Ivory); } if (t > 2.1f && t - dt <= 2.1f) { W_.tele = .5f; Sfx("clink", 1, .8f); fx.Ring(W_.x, W_.y, 20, 150, .5f, Col[0]); }
        }

        // ================================================================= the order of the examination
        void Rest(Master m)
        {
            m.co.Clear(); m.wait = 0; m.busy = m.drive = m.dash = m.guard = m.dizzy = m.countered = m.roof = false; m.phys = true; m.tele = 0; m.wing = 0; m.outTo = 0; m.stance = 0; m.tiltTo = 0; m.pose = ""; m.spinV = m.k == 0 ? 5 : 0; if (m.sunk) { m.sunk = false; m.y = GY - m.r; }
        }
        protected override void OnInterrupt() { foreach (var m in ms) Rest(m); tw.on = false; noPhysics = true; foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; }
        protected override void OnPhase(int n) { Sfx("bossRoar"); Shake(5, .5f); if (n > 3) speedMul *= 1.08f; Interrupt(Transition(n)); }
        IEnumerator Transition(int n)
        {
            hittable = false; bool In(Master m) => n > 3 || m.k == n - 1; foreach (var m in ms) if (m.active && !In(m)) { m.bow = 1; m.vx = 0; Face(m); focus = m; fx.Text(m.x, m.y - 84, Lines[m.k][1], Ivory, 13); } yield return .95f;
            foreach (var m in ms) if (m.active && !In(m)) { m.bow = 0; Sfx("leap", .8f); m.active = false; yield return Arc(m, m.benchX, GY - m.r, .6f, 150); Face(m); }
            int slot = 0; foreach (var m in ms) if (!m.active && In(m)) { m.active = true; focus = m; int side = bead.cx < Lo + arena.w / 2 ? 1 : -1; float tx = Clamp(bead.cx + side * (260 + slot * 140), Lo + 60, Hi - 60); Sfx("leap"); yield return Arc(m, tx, m.k == 2 ? GY - 150 : GY - m.r, .7f, 200); Face(m); m.sq = .4f; Sfx("land"); fx.Dust(tx, GY, 9, look.dust, 200); slot++; if (n < 4) fx.Text(m.x, m.y - 90, Lines[m.k][0], Ivory); }
            if (n > 3) { fx.Text(Lo + arena.w / 2, GY - 270, "Together, then, as it was always meant to end!", Gold, 15); foreach (var m in ms) fx.Ring(m.x, m.y, 20, 170, .7f, Col[m.k]); Sfx("phase", 1.3f); } foreach (var m in ms) if (m.active) m.bow = 1; yield return .9f; foreach (var m in ms) m.bow = 0; hittable = true; yield return .25f;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; hittable = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .35f); Shake(7); foreach (var m in ms) if (m.active) { m.dizzy = true; m.sq = .6f; m.vx = -m.facing * 160; m.pose = "woozy"; if (m.k == 2) { m.phys = false; float Y0 = m.y; for (float t = 0; t < .3f; t += 1 / 60f) { m.y = Lerp(Y0, GY - m.r, t * t / .09f); yield return null; } m.y = GY - m.r; m.sq = .5f; Sfx("land"); } fx.Fluff(m.x, m.y, 12, Puff[m.k], 380); } yield return cfg.staggerTime; stunned = false; foreach (var m in ms) if (m.active) Rest(m); yield return .2f;
        }
        protected override void OnDeath() { foreach (var m in ms) { Rest(m); m.bow = 1; Face(m); m.sq = 0; m.phys = true; var q = m; g.After(.15f + m.k * .75f, () => { if (!dead) fx.Text(q.x, q.y - 96, new[] { "…well struck.", "Ha! Magnificent!", "…the wind is yours." }[q.k], Ivory, 13); }); } tw.on = false; hoopT = 0; }
        protected override void OnFinish() { foreach (var m in ms) { fx.Fluff(m.x, m.y, 26, Puff[m.k], 420, 0, TAU, .6f, 1.3f); fx.Bits(m.x, m.y, 12, Col[m.k], 420); foreach (var n in new[] { "topknot", "knob", "cheek", "knot", "fan1", "fan3", "back2", "crest0_1", "crest0_3" }) if (m.pic.TryGetValue(n, out var s)) fx.Scrap(s, m.facing * -1); } g.hud.Banner("The masters yield", "They'd like a rematch. All three of them, at once, talking over each other."); }

        // ================================================================= what each may do
        bool Free(Master m) => m.active && !m.busy && m.co.Count == 0;
        Attack Of(string n, Master m, Func<Master, IEnumerator> f, float w) => new Attack(n, () => Lead(m, f), phase > 3 && leader == m.k ? w * .3f : w, () => Free(m));
        protected override IEnumerable<Attack> Attacks()
        {
            bool near = Abs(bead.cx - W_.x) < 300; if (W_.active) { yield return Of("guard", W_, Guard, near ? 3 : 1.2f); yield return Of("tops", W_, Tops, 2); yield return Of("drill", W_, Drill, 2); yield return Of("counter", W_, Counter, 1.5f); }
            if (C_.active) { yield return Of("bank", C_, Bank, 2.6f); yield return Of("trick", C_, Trick, 2.4f); yield return Of("dribble", C_, Dribble, 2); } if (V_.active) { yield return Of("gust", V_, Gust, 2); yield return Of("tornado", V_, Tornado, 2); yield return Of("fan", V_, FeatherFan, 2); yield return Of("dive", V_, Dive, 2); }
            if (phase > 3) { bool team = !lastTeam.StartsWith("!"); yield return new Attack("slingshot", Slingshot, lastTeam == "!s" ? .6f : team ? 5 : 3, () => Free(C_) && Free(V_)); yield return new Attack("eye", Eye, lastTeam == "!e" ? .6f : team ? 5 : 3, () => Free(W_) && Free(V_)); }
        }
        IEnumerator Lead(Master m, Func<Master, IEnumerator> f)
        {
            leader = m.k; if (phase > 3 && Rnd() < .6f) { var o = ms[(m.k + (Rnd() < .5f ? 1 : 2)) % 3]; if (Free(o)) { o.busy = true; o.co.Push(Do(o, o.k == 0 ? Tops : o.k == 1 ? Trick : FeatherFan)); o.wait = .45f; } }
            focus = m; yield return Do(m, f); yield return phase > 3 ? .4f : .25f;
        }
        IEnumerator Do(Master m, Func<Master, IEnumerator> f) { m.busy = true; yield return f(m); m.busy = m.drive = false; m.pose = ""; }

        // ---- getting about
        IEnumerator Arc(Master m, float tx, float ty, float time, float height) { m.phys = false; m.grounded = false; float x0 = m.x, y0 = m.y, T = time / speedMul; tx = CX(m, tx); for (float t = 0; t < T; t += 1 / 60f) { float k = t / T; m.vx = (tx - x0) / T; m.x = x0 + (tx - x0) * k; m.y = y0 + (ty - y0) * k - 4 * height * k * (1 - k); m.sq = -.22f * Abs(1 - 2 * k); yield return null; } m.x = tx; m.y = ty; m.vx = m.vy = 0; m.phys = true; }
        IEnumerator Move(Master m, float tx, float ty, float speed) { m.phys = false; m.grounded = false; for (int f = 0; f < 400; f++) { float dx = tx - m.x, dy = ty - m.y, d = Hypot(dx, dy), st = speed * F; if (d <= st) break; m.x += dx / d * st; m.y += dy / d * st; m.vx = dx / d * speed; m.vy = dy / d * speed; yield return null; } m.x = tx; m.y = ty; m.vx = m.vy = 0; m.phys = true; }
        IEnumerator Both(IEnumerator a, IEnumerator b) { bool da = false, db = false; while (true) { if (!da) da = !a.MoveNext(); if (!db) db = !b.MoveNext(); if (da && db) yield break; yield return null; } }
        /// The straight legs a ball of radius r would fly inside the dojo.
        List<Vector2> Path(float X, float Y, float VX, float VY, int legs, float r)
        {
            float l = Lo + r, R = Hi - r, T = roof + r, D = GY - r; var p = new List<Vector2> { new Vector2(X, Y) }; for (int i = 0; i < legs; i++) { float tx = VX > 0 ? (R - X) / VX : VX < 0 ? (l - X) / VX : 1e9f, ty = VY > 0 ? (D - Y) / VY : VY < 0 ? (T - Y) / VY : 1e9f, t = Max(0, Min(tx, ty)); X += VX * t; Y += VY * t; p.Add(new Vector2(X, Y)); if (tx < ty) VX = -VX; else VY = -VY; } if (Y < D - 1) p.Add(new Vector2(X, D)); return p;
        }
        void WarnPath(List<Vector2> p, float W, float t0, float each) { for (int i = 1; i < p.Count; i++) WarnLine(p[i - 1].x, p[i - 1].y, p[i].x, p[i].y, W, t0 + i * each, Col[1]); }
        IEnumerator Fly(Master m, List<Vector2> p, float speed) { m.dash = true; Sfx("dash"); for (int i = 1; i < p.Count; i++) { yield return Move(m, p[i].x, p[i].y, speed); m.phys = false; m.sq = .55f; Sfx("bonkWall", .7f); Shake(3, .12f); fx.Ring(m.x, m.y, 12, 72, .25f, Col[1]); fx.Dust(m.x, m.y, 4, look.dust, 160); } m.dash = false; m.phys = true; }
        IEnumerator Dizzy(Master m, float t) { m.dizzy = true; m.pose = "woozy"; yield return t; m.dizzy = false; m.pose = ""; }

        // ---- their toys: the shot is only its numbers, the drawing rides on it and stays upright
        Shot Dress(Shot s, int kind, string art, float size, float rot = 0) { var r = Art.Put(s.tr, "shot/rollmasters_" + art, Art.Actor + 8, default, size, rot); toys.Add(new Toy { o = s, r = r, kind = kind, t = Rnd() * 9, s = size }); return s; }
        Shot Top(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 12; o.color = "#dc9a5a"; return Dress(Fire(X, Y, VX, VY, o), 0, "top", 1.05f); }
        Shot Marble(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 9; o.color = "#7fb4f0"; o.parry = o.noScale = o.ignoreWalls = true; return Dress(Fire(X, Y, VX, VY, o), 1, "marble", 1); }
        Shot Feather(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 8; o.color = "#a9e2b4"; return Dress(Fire(X, Y, VX, VY, o), 2, "feather", .95f, -Atan2(VY, VX) * Mathf.Rad2Deg); }

        // ================================================================= WHIRL, the Axle
        IEnumerator Guard(Master m)
        {   // fast, fast... and late: read the third beat
            Face(m); m.drive = true; m.spinV = 14; for (int f = 0; f < 50 && Abs(bead.cx - m.x) > 120; f++) { m.vx = m.facing * 430; m.tiltTo = 10; yield return null; } m.vx = 0; m.drive = false; m.tiltTo = 0; m.guard = true;
            foreach (float q in phase > 3 ? new[] { .5f, .36f } : new[] { .5f, .36f, .8f })
            {
                m.tele = q; m.spinV = 30; m.outTo = .42f; m.sq = q > .6f ? .3f : .12f; Sfx("rustle", 1, q > .6f ? .8f : 1); Warn(m.x - 108, GY - 104, 216, 104, q, Col[0]); yield return q; Sfx("slash"); Sfx("whip", .6f); Shake(3, .15f); m.outTo = 1; hoopT = .24f; fx.Ring(m.x, m.y + 6, 30, 125, .3f, Col[0]); fx.Dust(m.x - 60, GY, 4, look.dust, 220); fx.Dust(m.x + 60, GY, 4, look.dust, 220);
                for (int f = 0; f < 10; f++) { hits.Add(new Box(m.x - 108, GY - 104, 216, 104)); yield return null; } m.spinV = 14; m.outTo = .42f; yield return .2f;
            }
            m.guard = false; m.outTo = 0; m.spinV = 3; yield return Dizzy(m, .95f); m.spinV = 5; yield return .15f;
        }
        IEnumerator Tops(Master m)
        {
            Face(m); m.tele = .45f; m.sq = .4f; m.tiltTo = -14; m.outTo = .2f; Sfx("rustle"); yield return .4f;
            foreach (bool low in phase > 3 ? new[] { true, false } : new[] { true, false, true })
            {
                Face(m); int f = m.facing; float x0 = m.x + f * (m.r + 6), T = .7f, G = 1500; m.tiltTo = -16; m.tele = .36f; float tx = Clamp(bead.cx, Lo + 30, Hi - 30);
                if (low) WarnFloor(f > 0 ? x0 : x0 - 560, 560, .36f, 26, Col[0]); else WarnFloor(tx - 32, 64, .36f + T, 44, Col[0]); yield return .36f; Sfx("throw"); m.tiltTo = 22; m.sq = -.15f; m.outTo = .6f;
                if (low) Top(x0, GY - 12, f * 420, 0, new Opt { bounce = 1, life = 3.2f }); else { var v = ArcVel(x0, m.y - 20, tx, GY - 12, T, G); Top(x0, m.y - 20, v.x, v.y, new Opt { gravity = G, life = 3, stick = true, stickLife = .9f, noScale = true }); } yield return .26f; m.outTo = .2f;
            }
            m.tiltTo = m.outTo = 0; yield return .55f;
        }
        IEnumerator Drill(Master m)
        {
            Face(m); m.sq = .7f; m.tele = .42f; m.spinV = 20; Sfx("rustle"); yield return .42f; Sfx("leap"); m.spinV = 30; m.outTo = .5f; yield return Arc(m, bead.cx, Max(roof + m.r + 26, GY - 340), .5f, 70); m.phys = false; const float T = .55f, lockT = .4f; var q = WarnLine(m.x, m.y + m.r, m.x, GY, 96, T + lockT, Col[0]);
            for (float t = 0; t < T; t += F) { m.x = CX(m, m.x + Clamp(bead.cx - m.x, -6, 6) * speedMul); m.vx = 0; q.a.x = q.b.x = m.x; q.a.y = m.y + m.r; yield return null; } m.tele = lockT; m.sq = .35f; Sfx("warn"); yield return lockT;
            m.dash = true; m.sq = -.4f; m.outTo = 0; while (m.y + m.r < GY) { m.y = Min(GY - m.r, m.y + 1300 * F); m.sq = -.4f; yield return null; } m.dash = false; Sfx("slam"); Sfx("rockBreak", .8f); Shake(9, .3f); g.cam.Kick(0, 5); g.HitStop(.05f);
            m.sunk = true; m.y = GY - m.r + 18; holeX = m.x; holeT = 1.7f; Zone(m.x - 62, GY - 40, 124, 40, .18f); fx.Spark(m.x, GY - 4, 20, Palette.Gold, 420, -1.57f, 2.2f); fx.Bits(m.x, GY - 6, 14, Palette.Wood, 380, -1.57f, 2.4f); m.dizzy = true; m.pose = "stuck";
            for (float t = 0; t < (phase > 3 ? .75f : 1); t += F) { if (Rnd() < .4f) fx.Spark(m.x + Rand(-8, 8), GY - 2, 1, Palette.Gold, 240, -1.57f, 2, .11f); m.spinV = 26 * (1 - t); yield return null; } m.sunk = m.dizzy = false; m.pose = ""; m.y = GY - m.r; m.phys = true; m.vy = -260; m.spinV = 5; Sfx("jump", .7f); yield return .25f;
        }
        IEnumerator Counter(Master m)
        {   // strike the still axle and it answers along a line; leave him be, and he lets out his breath
            Face(m); m.stance = 1; m.countered = false; m.spinV = 0; m.vx = 0; Sfx("warn"); fx.Text(m.x, m.y - 100, "Strike, then.", Palette.Gold, 13); for (float t = 0; t < 1.4f && !m.countered; t += F) yield return null;
            if (m.countered)
            {
                m.stance = 2; Face(m); int f = m.facing; float tx = CX(m, bead.cx + f * 150); WarnLine(m.x, m.y, tx, m.y, m.r * 2, .4f, Hot); m.tele = .4f; m.tiltTo = -20; m.outTo = .3f; Sfx("charge"); yield return .4f; Sfx("dash"); m.dash = true; m.stance = 0; m.spinV = 34; m.outTo = .55f; m.tiltTo = 26; yield return Move(m, tx, GY - m.r, 1500); m.dash = false; m.stance = 0; m.outTo = m.tiltTo = 0; fx.Ring(m.x, m.y, 20, 120, .3f, Hot); fx.Dust(m.x, GY, 8, look.dust, 240); m.spinV = 4; yield return Dizzy(m, .7f);
            }
            else { m.stance = 0; m.sq = .4f; fx.Dust(m.x + m.facing * 30, m.y, 6, look.dust, 120, m.facing > 0 ? 0 : PI, .8f); yield return Dizzy(m, .85f); }
            m.spinV = 5;
        }

        // ================================================================= CAROM, the Bank
        IEnumerator Bank(Master m)
        {
            Face(m); float e = Clamp(Atan2(m.y - bead.cy, Abs(bead.cx - m.x)), .4f, 1.15f); var p = Path(m.x, m.y, m.facing * Cos(e), -Sin(e), phase > 3 ? 3 : 4, m.r); WarnPath(p, m.r * 1.7f, .75f, .07f); m.tele = .75f; m.pose = "grin"; Sfx("charge"); for (float t = 0; t < .75f; t += F) { m.sq = .35f + t * .6f; yield return null; } m.sq = -.4f; fx.Dust(m.x, GY, 10, look.dust, 260); yield return Fly(m, p, 950); m.sq = 1; yield return Dizzy(m, .9f); yield return .15f;
        }
        IEnumerator Trick(Master m)
        {   // marbles banked off roof and walls; Bonk them back
            Face(m); m.tele = .6f; m.pose = "spit"; Sfx("rustle"); const float r = 9, sp = 720; float bx = bead.cx, by = bead.cy, top = roof + r, sx = m.x + m.facing * 12, sy = m.y - m.r * .3f; int n = phase > 3 ? 2 : 3; var kinds = Pick("cfc", "fcb", "cbf"); var shots = new List<(Vector2 v, float leg, bool roof)>();
            for (int i = 0; i < n; i++) { char k = kinds[i]; float wall = (k == 'f') == (m.facing > 0) ? Hi - r : Lo + r, mx = k == 'c' ? bx : 2 * wall - bx, my = k == 'c' ? 2 * top - by : by, dx = mx - sx, dy = my - sy, d = Max(1, Hypot(dx, dy)), t1 = k == 'c' ? (top - sy) / dy : (wall - sx) / dx; if (!(t1 > 0 && t1 < 1.01f)) continue; float hx = sx + dx * t1, hy = sy + dy * t1, life = .6f + i * .3f; shots.Add((new Vector2(dx / d * sp, dy / d * sp), t1 * d / sp, k == 'c')); WarnLine(sx, sy, hx, hy, 22, life, Col[1]); WarnLine(hx, hy, bx + (bx - hx) * .25f, by + (by - hy) * .25f, 22, life, Col[1]); }
            for (float t = 0; t < .6f; t += F) { m.sq = .2f + .3f * t; yield return null; }
            foreach (var q in shots)
            {
                Sfx("spit"); m.sq = -.25f; m.tiltTo = -10; var s = q; Marble(sx, sy, q.v.x, q.v.y, new Opt { life = q.leg, onDie = z => { if (z.life > 0 || z.friendly || mode != "fight") return; Sfx("bonkWall", .4f); fx.Spark(z.cx, z.cy, 5, Col[1], 200); Marble(z.cx, z.cy, s.roof ? z.vx : -z.vx, s.roof ? -z.vy : z.vy, new Opt { life = 2.2f }); } }); yield return .15f; m.tiltTo = 0; yield return .15f;
            }
            m.pose = "grin"; yield return .55f;
        }
        IEnumerator Dribble(Master m)
        {   // the rhythm says what is coming: up, up, up to the roof
            Face(m); foreach (float q in new[] { 50f, 100, 160 }) { m.sq = .7f; Sfx("rustle"); yield return .14f; Sfx("jump"); yield return Arc(m, m.x, GY - m.r, .25f + q / 600, q); m.sq = .7f; Sfx("land"); fx.Dust(m.x, GY, 5, look.dust, 180); }
            Sfx("leap"); m.sq = -.5f; yield return Move(m, m.x, roof + m.r, 1600); m.phys = false; m.roof = true; m.sq = .7f; Shake(4); fx.Dust(m.x, roof + 6, 8, look.dust, 160, 1.57f); var q_ = WarnFloor(m.x - 50, 100, 1.2f, 22, Col[1]); for (float t = 0; t < .8f; t += F) { m.x = CX(m, m.x + Clamp(bead.cx - m.x, -7, 7) * speedMul); m.sq = .6f; q_.box.x = m.x - 50; yield return null; } m.tele = .4f; Sfx("warn"); for (float t = 0; t < .4f; t += F) { m.sq = .6f + t; yield return null; }
            m.roof = false; m.dash = true; m.sq = -.5f; yield return Move(m, m.x, GY - m.r, 1500); m.dash = false; Land(); foreach (float q in new[] { 150f, 80 }) { int d = Sign(bead.cx - m.x); if (d == 0) d = m.facing; float tx = CX(m, m.x + d * 200); WarnFloor(tx - 48, 96, .45f, 30, Col[1]); yield return Arc(m, tx, GY - m.r, .45f, q); Land(); } m.sq = 1.2f; yield return Dizzy(m, 1.1f);
            void Land() { m.sq = .8f; Sfx("slam"); Shake(7, .25f); g.cam.Kick(0, 4); Zone(m.x - 56, GY - 34, 112, 34, .12f); fx.Dust(m.x - 24, GY, 7, look.dust, 280); fx.Dust(m.x + 24, GY, 7, look.dust, 280); fx.Ring(m.x, GY - 6, 10, 90, .3f, Col[1]); }
        }

        // ================================================================= VORTICE, the Gale
        IEnumerator Gust(Master m)
        {   // wind at your back or in your face, and feathers down one lit lane after another
            yield return Move(m, m.x, GY - 72, 420); m.phys = false; Face(m); int f = m.facing; m.tele = .6f; m.pose = "gust"; m.wing = 1; Sfx("rustle"); float X0 = m.x; float[] lanes = { GY - 14, GY - 64, GY - 118 }; var order = Pick(new[] { 0, 2, 1, 0, 1, 2, 0 }, new[] { 1, 0, 2, 0, 1, 0, 2 }); const float gap = .27f, ahead = .56f; float dur = phase > 3 ? 1.3f : 1.7f; int shot = 0, lit = 0, n = Mathf.CeilToInt(dur / gap); void Lane(int i) => Warn(f > 0 ? X0 : Lo, lanes[order[i % 7]] - 13, f > 0 ? Hi - X0 : X0 - Lo, 26, ahead, Col[2]);
            for (float t = -ahead; shot < n; t += F)
            {
                while (lit < n && t >= lit * gap - ahead) Lane(lit++); if (t >= shot * gap) { if (shot == 0) Sfx("howl"); Feather(X0 + f * 34, lanes[order[shot % 7]], f * 560, 0, new Opt { ignoreWalls = true, life = 3.2f }); Sfx("throw", .5f); shot++; }
                if (t > 0) { m.wing = 1.5f; if (Sign(bead.cx - m.x) == f && !bead.dead && !g.Locked) room.MoveX(ref bead.m.b, f * 240 / 60f); fx.Spark(m.x + f * Rand(30, 600), GY - Rand(5, 220), 1, Puff[2], 620, f > 0 ? 0 : PI, .02f, .1f, .4f); } yield return null;
            }
            m.wing = 0; m.pose = ""; m.phys = true; yield return .5f;
        }
        void Spin(Master m, float h) { tw.on = true; tw.m = m; tw.wide = 1; tw.h = h; }
        void Mark(float X, int d, float life) => WarnFloor(d > 0 ? X - 30 : Lo, d > 0 ? Hi - X + 30 : X - Lo + 30, life, 180, Col[2]);
        IEnumerator Tornado(Master m)
        {   // a marked pass: Bubble Hop over it
            yield return Move(m, m.x, GY - m.r, 600); Face(m); int dir = m.facing; const float H = 180; m.tele = .7f; m.pose = "twist"; Sfx("charge"); Mark(m.x, dir, .7f); for (float t = 0; t < .7f; t += F) { Spin(m, H * t / .7f); m.spinV = 6 + t * 26; yield return null; } Sfx("howl"); int passes = phase == 3 ? 2 : 1; m.phys = false;
            for (int p = 0; p < passes; p++)
            {
                for (int f = 0; f < 400; f++) { m.x += dir * 360 * F; if (m.x != CX(m, m.x)) { m.x = CX(m, m.x); break; } if ((m.x - bead.cx) * dir > 330) break; hits.Add(new Box(m.x - 30, GY - tw.h, 60, tw.h)); if (Rnd() < .5f) fx.Bits(m.x + Rand(-40, 40), GY - Rand(0, 180), 1, Puff[2], 260); yield return null; } dir = -dir; m.facing = dir;
                if (p < passes - 1) { m.tele = .5f; Mark(m.x, dir, .5f); for (float t = 0; t < .5f; t += F) { hits.Add(new Box(m.x - 30, GY - tw.h, 60, tw.h)); yield return null; } }
            }
            for (int i = 0; i < 20; i++) { tw.h = H * (1 - i / 20f); yield return null; } tw.on = false; m.spinV = 0; m.phys = false; m.y = GY - m.r; yield return Dizzy(m, .75f); yield return Move(m, m.x, GY - 150, 420); yield return .3f;
        }
        IEnumerator FeatherFan(Master m)
        {
            yield return Move(m, Clamp(m.x, Lo + 80, Hi - 80), Max(roof + 60, GY - 230), 520); m.phys = false; Face(m); for (int v = 0; v < (phase > 3 ? 1 : 2); v++)
            {
                float t0 = v > 0 ? .42f : .52f, a0 = Atan2(bead.cy - m.y, bead.cx - m.x) + (v > 0 ? .1f : 0); m.tele = t0; m.wing = 1; m.pose = "raise"; Sfx("rustle"); for (int i = 0; i < 5; i++) { float a = a0 + (i - 2) * .22f; WarnLine(m.x + Cos(a) * 40, m.y + Sin(a) * 40, m.x + Cos(a) * 460, m.y + Sin(a) * 460, 14, t0, Col[2]); } yield return t0;
                Sfx("throw"); m.pose = "flick"; m.sq = -.2f; for (int i = 0; i < 5; i++) { float a = a0 + (i - 2) * .22f; Feather(m.x + Cos(a) * 30, m.y + Sin(a) * 30, Cos(a) * 430, Sin(a) * 430, new Opt { life = 3 }); } yield return .28f;
            }
            m.wing = 0; m.pose = ""; m.phys = true; yield return .4f;
        }
        IEnumerator Dive(Master m)
        {
            yield return Move(m, m.x, Max(roof + 60, GY - 300), 560); m.phys = false; Face(m); float tx = CX(m, bead.cx); WarnLine(m.x, m.y, tx, GY - m.r, m.r * 1.8f, .55f, Col[2]); m.tele = .55f; m.wing = 1.2f; m.pose = "raise"; Sfx("screech"); m.tiltTo = Clamp((tx - m.x) * m.facing * .12f, -30, 50); yield return .55f; m.pose = "stoop"; m.dash = true; Sfx("dash"); yield return Move(m, tx, GY - m.r, 1000); m.dash = false; m.phys = false; m.sq = .7f; m.tiltTo = 0;
            Sfx("slam"); Shake(8, .3f); g.cam.Kick(0, 4); Zone(m.x - 50, GY - 40, 100, 40, .12f); fx.Bits(m.x, GY - 4, 16, Puff[2], 380, -1.57f, 2.6f); fx.Dust(m.x, GY, 12, look.dust, 280); for (int i = 0; i < 6; i++) { float a = -PI / 2 + (i - 2.5f) * .36f; Feather(m.x, m.y - 10, Cos(a) * 380, Sin(a) * 380, new Opt { life = 2.5f, gravity = 260 }); } m.wing = 0; yield return Dizzy(m, .7f); yield return Move(m, m.x, GY - 150, 360); yield return .25f;
        }

        // ================================================================= the forms they only perform together
        IEnumerator Slingshot()
        {   // Vortice hoists Carom on the wind and fires him along a drawn path
            lastTeam = "!s"; leader = 1; Master V = V_, C = C_; V.busy = C.busy = true; focus = C; int side = bead.cx < Lo + arena.w / 2 ? 1 : -1; float x0 = Clamp(bead.cx + side * 400, Lo + 120, Hi - 120); V.facing = C.facing = -side; yield return Both(Move(V, CX(V, x0 + side * 96), GY - 90, 900), Arc(C, x0, GY - C.r, .55f, 120)); V.phys = false; fx.Text((x0 + V.x) / 2, GY - 300, "Slingshot!", Gold); V.wing = 1.5f; V.tele = .9f; V.pose = "lift"; Sfx("howl"); C.phys = false;
            tw.on = true; tw.m = null; tw.x = x0; tw.wide = .8f; for (float t = 0; t < .45f; t += F) { C.y += (GY - 240 - C.y) * .13f; C.sq = -.3f; tw.h = Max(20, GY - C.y - C.r + 14); if (Rnd() < .6f) fx.Spark(C.x + Rand(-30, 30), GY - Rand(0, 60), 1, Puff[2], 420, -1.57f, .1f); yield return null; }
            float a = Atan2(bead.cy - C.y, bead.cx - C.x); var p = Path(C.x, C.y, Cos(a), Sin(a), 3, C.r); WarnPath(p, C.r * 1.7f, .7f, .06f); C.tele = .7f; C.pose = "grin"; Sfx("charge"); for (float t = 0; t < .7f; t += F) { C.sq = .3f + t * .7f; C.y += Sin(t * 50) * .6f; yield return null; } V.wing = 1.9f; V.pose = "flick"; tw.on = false; Sfx("throw", 1.3f); fx.Ring(C.x, C.y, 20, 130, .3f, Col[2]); p[0] = new Vector2(C.x, C.y); yield return Fly(C, p, 1250); V.wing = 0; V.phys = true; C.dizzy = V.dizzy = true; C.pose = V.pose = "woozy"; C.sq = 1; yield return .9f; C.dizzy = V.dizzy = false; C.pose = V.pose = ""; C.busy = V.busy = false; yield return .3f;
        }
        IEnumerator Eye()
        {   // Whirl spins in the eye of Vortice's twister and throws rollers out ahead of it
            lastTeam = "!e"; leader = 0; Master V = V_, S = W_; V.busy = S.busy = true; focus = S; int dir = bead.cx > Lo + arena.w / 2 ? 1 : -1; float sx = dir > 0 ? Lo + 90 : Hi - 90; V.facing = S.facing = dir; const float H = 210; yield return Both(Move(V, sx, GY - 130, 1000), Arc(S, sx, GY - S.r, .6f, 140)); V.phys = S.phys = false; fx.Text(sx, GY - 290, "Eye of the storm!", Gold); Mark(sx, dir, .7f); V.tele = S.tele = .7f; V.pose = "twist"; Sfx("charge");
            for (float t = 0; t < .7f; t += F) { Spin(V, H * t / .7f); S.spinV = 10 + t * 30; V.spinV = 6 + t * 26; yield return null; } Sfx("howl"); float next = .5f; Fx.Warning q = null; S.outTo = .3f;
            for (int f = 0; f < 500; f++)
            {
                V.x += dir * 360 * F; if (V.x != CX(V, V.x)) { V.x = CX(V, V.x); break; } S.x = V.x; V.vx = S.vx = dir * 360; S.y = GY - S.r - 6 + Sin(f * .4f) * 3; V.y = GY - 130 + Sin(f * .3f) * 5; hits.Add(new Box(V.x - 30, GY - 180, 60, 180)); next -= F; float x0 = S.x + dir * 50; if (q == null && next <= .38f) q = WarnFloor(dir > 0 ? x0 : x0 - 300, 300, .38f, 26, Col[0]); if (q != null) q.box.x = dir > 0 ? x0 : x0 - 300;
                if (next <= 0) { next = .72f; q = null; Sfx("throw"); Top(x0, GY - 12, dir * 560, 0, new Opt { life = 2.4f }); } if (Rnd() < .5f) fx.Bits(V.x + Rand(-40, 40), GY - Rand(0, 200), 1, Puff[2], 260); yield return null;
            }
            if (q != null) q.dead = true; V.vx = S.vx = 0; for (int i = 0; i < 20; i++) { tw.h = H * (1 - i / 20f); yield return null; } tw.on = false; V.spinV = 0; S.spinV = 4; S.outTo = 0; S.phys = true; S.dizzy = V.dizzy = true; S.pose = V.pose = "woozy"; float y0 = V.y; float vx = V.x - dir * 96; for (float t = 0; t < .25f; t += 1 / 60f) { V.y = Lerp(y0, GY - V.r, t * 4); V.x = Lerp(V.x, vx, .15f); yield return null; } V.sq = .5f; yield return .85f; S.dizzy = V.dizzy = false; S.pose = V.pose = ""; S.spinV = 5; V.phys = true; V.busy = S.busy = false; yield return .3f;
        }

        // ================================================================= the puppets
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); } static float Ease(float v, float a, float b) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        void Put(Master m, string n, Vector2 p, float r) { var t = m.part[n]; t.localPosition = p; t.localRotation = Quaternion.Euler(0, 0, r); } void Show(Master m, string n, bool on) { var s = m.pic[n]; if (s.enabled != on) s.enabled = on; }
        float renderA, clock; public override void Render(float a, float dt) { renderA = a; base.Render(a, dt); }
        float Between() { float b0 = b.x, p0 = px; px = 0; b.x = 1; float a = Shown(renderA).x; px = p0; b.x = b0; return a; }
        protected override void Draw(float dt)
        {
            if (ms.Length == 0) return; clock += dt; float a = Between(); foreach (var m in ms) Puppet(m, a, dt); float X = Lerp(W_.px, W_.x, a);
            hoopF.enabled = hoopB.enabled = hoopT > 0; if (hoopT > 0) { float k = 1 - hoopT / .24f, s = .82f + .18f * Mathf.Sqrt(k), al = 1 - k * k; foreach (var h_ in new[] { hoopF, hoopB }) { h_.transform.position = U.W(X, GY - 52); h_.transform.localScale = new Vector3(s * .95f * ((int)(clock * 30) % 2 == 0 ? 1 : -1), s * 1.12f, 1); h_.color = Color.white.A(al); } }
            stanceA = Mathf.MoveTowards(stanceA, W_.stance > 0 ? 1 : 0, dt * 7); stance.enabled = stanceA > 0; if (stanceA > 0) { stance.transform.position = U.W(X, Lerp(W_.py, W_.y, a)); stance.transform.localRotation = Quaternion.Euler(0, 0, clock * (W_.stance == 2 ? 200 : 40)); stance.transform.localScale = Vector3.one * (1.06f + (1 - stanceA) * .5f + .02f * Sin(clock * 10)); stance.color = (W_.stance == 2 ? Hot : Color.white).A(stanceA); }
            hole.enabled = holeT > 0; if (holeT > 0) { hole.transform.position = U.W(holeX, GY + 5); hole.transform.localScale = Vector3.one * Min(1, (1.7f - holeT) * 14); hole.color = Color.white.A(Mathf.Clamp01(holeT * 3)); }
            for (int i = 0; i < 9; i++) { bool on = tw.on && tw.h > i * 22; tw.f[i].enabled = tw.b[i].enabled = on; if (!on) continue; float k = i / 8f, tx = tw.m != null ? Lerp(tw.m.px, tw.m.x, a) : tw.x, wd = (24 + 42 * k) * tw.wide / 58, off = Sin(clock * 12 + i * .8f) * 7 * k; int fl = ((int)(clock * 14) + i) % 2 == 0 ? 1 : -1; foreach (var s in new[] { tw.f[i], tw.b[i] }) { s.transform.position = U.W(tx + off, GY - 8 - k * Max(0, tw.h - 12)); s.transform.localScale = new Vector3(wd * fl, wd * .95f, 1); s.transform.localRotation = Quaternion.Euler(0, 0, Sin(clock * 9 + i) * 5); } }
            for (int i = toys.Count - 1; i >= 0; i--) { var q = toys[i]; if (!q.r) { toys.RemoveAt(i); continue; } q.t += dt; if (q.kind == 0) { q.r.transform.localRotation = Quaternion.Euler(0, 0, Sin(q.t * 13) * 9); q.r.transform.localScale = new Vector3(q.s * ((int)(q.t * 16) % 2 == 0 ? 1 : -1), q.s * (1 + .04f * Sin(q.t * 40)), 1); } else if (q.kind == 1) q.r.transform.localRotation = Quaternion.Euler(0, 0, -q.t * 480); else { q.r.transform.localScale = new Vector3(q.s, q.s * (.8f + .3f * Sin(q.t * 24)), 1); q.r.transform.localRotation = Quaternion.Euler(0, 0, -Atan2(q.o.vy, q.o.vx) * Mathf.Rad2Deg); } }
            wakeMat.mainTextureOffset = new Vector2(clock * 1.5f, 0);
        }
        void Puppet(Master m, float a, float dt)
        {
            float X = Lerp(m.px, m.x, a), Y = Lerp(m.py, m.y, a), T = clock + m.seed, R = m.r / 32, back = Ease(m.depth, 0, 1), S = Lerp(1, .76f, back); bool bench = !m.active, asleep = mode == "dormant", fight = mode == "fight"; if (m.k == 1 && m.active && !m.busy && m.grounded && m.bow <= 0 && fight) Y -= Abs(Sin(T * 6)) * 8; m.bowShown += (m.bow - m.bowShown) * U.Damp(12, dt); m.tilt += (m.tiltTo - m.tilt) * U.Damp(16, dt); m.sqShown += (m.sq - m.sqShown) * U.Damp(38, dt); m.wingShown += (m.wing - m.wingShown) * U.Damp(14, dt); m.outNow += (m.outTo - m.outNow) * U.Damp(m.outTo > .9f ? 40 : 14, dt); float spin = Ease(Abs(m.spinV), 13, 25);
            float shx = 1 + m.sqShown * .35f, shy = 1 - m.sqShown * .3f; m.turn = Mathf.MoveTowards(m.turn, -m.facing, dt * 12); float fl = Abs(m.turn) < .2f ? .2f * (m.turn < 0 ? -1 : 1) : m.turn; if (m.k == 2 && m.pose == "twist") { fl = Cos(clock * m.spinV * .8f); if (Abs(fl) < .16f) fl = .16f; } float sgn = fl < 0 ? -1 : 1;
            m.node.position = U.W(X + (m.tele > 0 && !m.dash ? Sin(clock * 70) * 1.6f : 0) + (mode == "dying" ? Rand(-1.5f, 1.5f) : 0), Y + m.r - back * 17); int layer = m.depth > .5f ? Art.Prop - 1 : Art.Actor + 2 + m.k * 2; if (m.group.sortingOrder != layer) { m.group.sortingOrder = layer; SortingGroup.UpdateAllSortingGroups(); }
            // forward is where he faces: leaning and bowing turn about the foot for the top, about the belly for the round ones
            float z = m.bowShown * (m.k == 0 ? 24 : 20) + m.tilt + (m.dizzy ? Sin(T * 7) * (m.k == 0 ? 13 : 8) : 0) + (asleep && m.k == 0 ? 6 + Sin(T * 1.1f) * 2 : 0) + (m.k == 0 && m.active && m.grounded && spin < .1f && !m.dizzy ? Sin(T * 2.1f) * 2.4f : 0); z *= -m.facing; float mid = m.k == 0 && m.stance != 2 && !m.dash ? 0 : R; var c = Rot(new Vector2(0, mid), z); float up = m.roof ? 2 * R * (1 - shy) : 0; m.flip.localPosition = new Vector3(-c.x * S, (mid - c.y) * S + up, 0); m.flip.localRotation = Quaternion.Euler(0, 0, z); m.flip.localScale = new Vector3(fl * shx * S, shy * S, 1);
            bool shut = asleep || bench || m.bowShown > .35f || m.dizzy || mode == "dying"; m.rig.shut = shut; m.rig.look = Vector2.Lerp(m.rig.look, new Vector2(Clamp((bead.cx - m.x) / 160, -1, 1) * sgn, Clamp((m.y - bead.cy) / 160, -1, 1)), U.Damp(6, dt)); m.rig.Pose(dt); m.rig.Paint(m.flash > 0 ? Art.Flash : null); var tint = Color.Lerp(Color.white, Shade, back * .85f); m.rig.Tint(tint); if (m.pic.TryGetValue("knot", out var kn)) kn.color = tint;
            bool wild = phase > 3 && m.active && fight; Show(m, "aura", wild); if (wild) { var au = m.part["aura"]; au.localRotation = Quaternion.Euler(0, 0, -clock * 70 * sgn); au.localScale = Vector3.one * (1 + .035f * Sin(T * 7)); m.pic["aura"].color = Color.white.A(m.dizzy ? .25f : .75f); } bool worn = phase > m.k + 1;
            if (m.k == 0) Whirl(m, T, spin, shut, worn); else if (m.k == 1) Carom(m, T, sgn, shut, worn, a); else Vortice(m, T, dt, shut, worn);
            for (int j = 0; j < 2; j++) Tail(m, j, T, dt, X, Y + m.r, S, tint); m.wake.positionCount = m.path.Count < 2 ? 0 : m.path.Count; for (int i = 0; i < m.wake.positionCount; i++) m.wake.SetPosition(i, m.path[i]);
            for (int j = 0; j < 3; j++) { var s = m.stars[j]; s.enabled = m.dizzy && m.active; if (!s.enabled) continue; float t = clock * 5 + j * TAU / 3; s.transform.position = U.W(X + Cos(t) * m.r * .85f, Y - m.r - (m.k == 0 ? 6 : 14) + Sin(t) * 7); s.transform.localRotation = Quaternion.Euler(0, 0, clock * 160); s.transform.localScale = Vector3.one * (.95f + .15f * Sin(t)); s.sortingOrder = Art.Actor + (Sin(t) > 0 ? 9 : 1); }
        }
        /// Round his middle the studs keep turning under a steady face; at speed the face goes round too, and the paint runs into streaks.
        void Whirl(Master m, float T, float spin, bool shut, bool worn)
        {
            float fling = Max(spin, m.outNow * .6f), fury = m.tele > 0 ? 1 : 0; bool still = m.stance == 1; void Lon(string n, float x, float y, float r) { float lon = Mathf.Asin(x / 1.55f), t = lon + m.face, cs = Cos(t); bool on = cs > .1f; Show(m, n, on); if (!on) return; Put(m, n, new Vector2(Sin(t) * 1.55f, y), r); m.part[n].localScale = new Vector3(cs / Cos(lon), 1, 1); }
            float br = Sin(T * 2.2f) * .012f; Lon("browR", -.34f, 2.09f + br + fury * -.05f, shut ? -10 : -fury * 14); Lon("browL", -.49f, 2.09f + br + fury * -.05f, shut ? 10 : fury * 14); bool eyes = shut || still; Lon("shut", -.41f, 1.89f + br, 0); Lon("glare", -.41f, 1.88f + br, 0); if (eyes) Show(m, "glare", false); else Show(m, "shut", false); float sway = Sin(T * 1.7f) * 3 + (still ? 0 : Sin(T * 9) * 2 * spin);
            Lon("tashR", -.375f, 1.64f + br, sway + fling * 62); Lon("tashL", -.46f, 1.64f + br, -sway - fling * 62); Lon("nose", -.42f, 1.69f + br, 0); for (int i = 0; i < 7; i++) { string n = "stud0_" + i; float t = i * TAU / 7 + m.studs, cs = Cos(t); bool on = cs > .05f; Show(m, n, on); if (on) { Put(m, n, new Vector2(Sin(t) * 1.57f, 1.5f - .31f * cs), 0); m.part[n].localScale = new Vector3(.35f + .65f * cs, 1, 1); } }
            Show(m, "crack", worn); Show(m, "blur", spin > .02f); if (spin > .02f) { m.pic["blur"].color = Color.white.A(spin * .92f); m.part["blur"].localScale = new Vector3((int)(clock * 18) % 2 == 0 ? 1 : -1, 1, 1); } float hair = m.dash ? 1 : 0; m.part["topknot"].localRotation *= Quaternion.Euler(0, 0, -hair * 20 + Sin(T * 31) * 10 * spin);
        }
        void Carom(Master m, float T, float sgn, bool shut, bool worn, float a)
        {
            bool spit = m.pose == "spit" && !m.dizzy, woozy = m.dizzy; float fury = m.tele > 0 ? 1 : 0, br = Sin(T * 2.6f) * .012f; Show(m, "tear", worn); Show(m, "eyes", !shut); Show(m, "shut", shut); Show(m, "grin", !spit && !woozy); Show(m, "spit", spit); Show(m, "woozy", woozy); m.part["browR"].localPosition += new Vector3(-.02f * fury, br - .06f * fury + (shut ? .05f : 0), 0); m.part["browL"].localPosition += new Vector3(.02f * fury, br - .06f * fury + (shut ? .05f : 0), 0); m.part["browR"].localRotation = Quaternion.Euler(0, 0, -8 * fury + (shut ? -14 : 0)); m.part["browL"].localRotation = Quaternion.Euler(0, 0, 8 * fury + (shut ? 14 : 0)); m.part["grin"].localScale = new Vector3(1 + .08f * fury, (shut ? .7f : 1) + .14f * fury, 1); m.part["spit"].localScale = Vector3.one * (m.tele > 0 ? .7f + .12f * Sin(clock * 30) : 1.2f);
            float r = -Lerp(m.proll, m.roll, a) * Mathf.Rad2Deg * sgn; if (Abs(r) < .05f) return; var c = new Vector2(0, 202 / 160f); foreach (var p in m.part) { if (p.Key is "shade" or "aura") continue; p.Value.localPosition = c + Rot((Vector2)p.Value.localPosition - c, r); p.Value.localRotation = Quaternion.Euler(0, 0, r) * p.Value.localRotation; }
        }
        // front fan: which way, how wide; back fan the same. 0 is up, 90 ahead
        static readonly Dictionary<string, float[]> Fans = new Dictionary<string, float[]> { { "", new[] { 96f, 15, -96, 15 } }, { "gust", new[] { 84f, 21, 38, 17 } }, { "twist", new[] { 90f, 17, -90, 17 } }, { "raise", new[] { 18f, 22, -18, 22 } }, { "flick", new[] { 118f, 25, -52, 20 } }, { "stoop", new[] { 22f, 5, -22, 5 } }, { "lift", new[] { 34f, 23, 8, 20 } }, { "woozy", new[] { 108f, 6, -108, 6 } }, { "bench", new[] { 66f, 17, -122, 4 } }, { "dying", new[] { 76f, 4, -120, 4 } }, { "bow", new[] { 112f, 4, -112, 4 } } };
        void Vortice(Master m, float T, float dt, bool shut, bool worn)
        {
            bool bench = !m.active, calm = !shut && !m.busy && m.tele <= 0; var to = Fans[mode == "dying" ? "dying" : m.dizzy ? "woozy" : m.bowShown > .4f || mode == "dormant" ? "bow" : bench ? "bench" : Fans.ContainsKey(m.pose) ? m.pose : ""]; float k = U.Damp(m.pose is "flick" or "stoop" ? 30 : 13, dt); for (int i = 0; i < 4; i++) m.fan[i] += (to[i] - m.fan[i]) * k; bool aloft = m.active && !m.dizzy && m.pose == "" && m.bowShown < .3f && mode != "dormant"; float flap = aloft ? Sin(T * 7) * 20 : m.pose == "gust" ? Sin(clock * (m.wing > 1.2f ? 26 : 9)) * 20 : m.pose == "lift" ? Sin(clock * 20) * 14 : bench ? Sin(T * 3) * 7 : m.dizzy ? Sin(T * 7) * 4 : 0;
            for (int i = 0; i < 5; i++) { float u = i - 2; Put(m, "fan" + i, new Vector2(-.94f, 1.16f), m.fan[0] + flap + u * m.fan[1]); Put(m, "back" + i, new Vector2(.94f, 1.16f), m.fan[2] + (m.pose == "gust" ? flap * .8f : -flap) - u * m.fan[3]); var cr = m.part["crest0_" + i]; float w = m.wingShown + (m.tele > 0 ? .4f : 0); cr.localRotation = Quaternion.Euler(0, 0, 6 - i * (21 - (m.dizzy ? 4 : 0) + w * 3) - (m.dizzy || bench ? 24 : 0) + w * 16 - (m.dash ? 20 : 0) + Sin(T * 3.4f - i * .5f) * 4); }
            Show(m, "fray", worn); Show(m, "shut", shut || calm); Show(m, "glare", !shut && !calm); Show(m, "blush", !worn); if (aloft) foreach (var n in new[] { "body", "belt" }) m.part[n].localScale = new Vector3(1 - Sin(T * 7) * .015f, 1 + Sin(T * 7) * .02f, 1);
        }
        void Tail(Master m, int j, float T, float dt, float X, float foot, float S, Color tint)
        {
            var s = m.sash[j]; bool top = m.k == 0; int side = j == 0 ? -1 : 1; float len = (top ? Lerp(1.12f, 1.75f, m.outNow) : m.k == 1 ? 1.55f + j * .25f : 1.9f + j * .3f) * S; var at = m.flip.TransformPoint(top ? new Vector3(side * 1.42f * (1 - m.outNow * .75f), 1.32f, 0) : m.part["knot"].localPosition); float floor = U.W(0, GY).y + .06f; int ord = m.depth > .5f ? Art.Prop - 2 : Art.Actor + 1 + m.k * 2; Vector2 pull = top ? new Vector2(0, -15) : new Vector2(m.facing * -5 + (m.k == 2 ? Sin(T * 5 + j) * 2 : 0), -11 + Sin(T * 6 + j * 2) * 3); if (tw.on && m == tw.m) pull = new Vector2(Cos(clock * 20 + j * 2) * 16, 3);
            if (dt > .1f || !s.made || (s.p[0] - at).sqrMagnitude > 25) { s.made = true; for (int i = 0; i < 9; i++) s.p[i] = at + Vector3.down * len * i / 8; } s.p[0] = at; for (int i = 1; i < 9; i++) { var q = s.p[i] + (Vector3)pull * dt; var d = q - s.p[i - 1]; if (d.sqrMagnitude < 1e-6f) d = Vector3.down; q = s.p[i - 1] + d.normalized * (len / 8); if (q.y < floor) q.y = floor; q.z = 0; s.p[i] = q; }
            if (top && m.outNow > .12f)
            {   // the weights fly: out along a flat hoop, behind him and in front by turns
                float t = clock * 21 + j * PI, o = Ease(m.outNow, .1f, .4f), reach = 108 * Lerp(.62f, 1, Ease(m.outNow, .42f, 1)); var end = U.W(X + Cos(t) * reach, foot - 50 + Sin(t) * 24); for (int i = 1; i < 9; i++) { float u = i / 8f, tl = t - (1 - u) * .5f; var q = Vector3.Lerp(at, U.W(X + Cos(tl) * reach, foot - 50 + Sin(tl) * 24), u); if (i == 8) q = end; s.p[i] = Vector3.Lerp(s.p[i], q, o); } ord = Sin(t) > 0 ? Art.Actor + 7 : Art.Actor + 1;
            }
            s.l.SetPositions(s.p); s.l.sortingOrder = ord; s.l.startColor = s.l.endColor = tint; s.l.widthMultiplier = (top ? .34f : .42f) * S; if (top) { var e = s.p[8] - s.p[7]; s.plumb.transform.position = s.p[8]; s.plumb.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg + 90); s.plumb.transform.localScale = Vector3.one * .9f * S; s.plumb.sortingOrder = ord; s.plumb.color = tint; }
        }
    }
}
