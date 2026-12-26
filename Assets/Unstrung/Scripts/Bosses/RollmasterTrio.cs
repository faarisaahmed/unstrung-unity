using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// Whirl, Carom and Vortice: a fencer, a wrestler and a dancer, one shared life. They stand up to strike and fold up to roll. Each examines Bead alone while the others look on from their cushions, then all
    /// three finish together, in forms that need all of them: they pass Carom along, throw Bead up, cross the hall. Never more than two dangers at once.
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
            public bool active, phys = true, drive, grounded = true, busy, guard, dash, dizzy, countered, sunk, roof, spun, tuck; public Pose at; public float curl, bob; public Vector2 h1, h2, waist, top; public readonly Stack<IEnumerator> co = new Stack<IEnumerator>();
            public Transform node, flip; public Rig rig; public SortingGroup group; public readonly Dictionary<string, Transform> part = new Dictionary<string, Transform>(); public readonly Dictionary<string, SpriteRenderer> pic = new Dictionary<string, SpriteRenderer>(); public SpriteRenderer seat; public LineRenderer wake; public readonly List<Vector3> path = new List<Vector3>(); public readonly Sash[] sash = { new Sash(), new Sash() }; public readonly SpriteRenderer[] stars = new SpriteRenderer[3]; 
            public Box Box { get { float q = r * .82f; return new Box(x - q, y - q, q * 2, q * 2); } }
        }
        class Toy { public Shot o; public SpriteRenderer r; public int kind; public float t, s; } class Funnel { public Master m; public float x, y, h, wide = 1; public bool on; public readonly SpriteRenderer[] f = new SpriteRenderer[9], b = new SpriteRenderer[9]; }
        readonly Master[] ms = { }; Master focus; Master W_ => ms[0]; Master C_ => ms[1]; Master V_ => ms[2]; readonly Funnel tw = new Funnel(); readonly List<Toy> toys = new List<Toy>(); readonly SpriteRenderer hoopF, hoopB, stance, hole; readonly Material wakeMat; float roof, hoopT, hoopX, holeT, holeX, stanceA; 

        public RollmasterTrio(Game g, Marker m) : base(g, m, new BossCfg { id = "rollmasters", music = "boss_rollmasters", w = 68, h = 68, air = true, noPhysics = true, glints = 300, introTime = 1.7f, staged = true, meet = 7.6f, stagger = 95, staggerWindow = 2.4f, staggerTime = 1.5f, phases = new[] { .8f, .6f, .4f } })
        {
            if (dead) return; faceTurns = false; roof = room.CeilingAbove(cx, groundY - 40); trigger = new Box(cx - 250, arena.y, 500, arena.h); wakeMat = new Material(Art.Unlit) { mainTexture = Art.Tex(B_ + "wake") }; wakeMat.mainTexture.wrapMode = TextureWrapMode.Repeat; ms = new Master[3];
            for (int i = 0; i < 3; i++)
            {
                var q = ms[i] = new Master { k = i, r = Rad[i], seed = Rand(0, 10), benchX = i == 0 ? Hi - 176 : i == 1 ? Lo + 66 : Hi - 66, depth = i == 0 ? 0 : 1, active = i == 0, spinV = 0, bow = .3f }; q.x = q.px = i == 0 ? cx : q.benchX; q.y = q.py = groundY - q.r; q.node = Kit.Node(Ids[i], tr); q.flip = Kit.Node("flip", q.node); q.rig = new Rig(q.flip, B_ + Ids[i], Art.Actor + 2 + i * 2); q.group = q.rig.root.GetComponent<SortingGroup>(); string pre = B_ + Ids[i] + "."; q.at = new Pose(0, 0, 1, default, default, default, default); q.at.Ease(Stand[i][i == 0 ? "sleep" : "sit"], 1);
                foreach (var s in q.rig.root.GetComponentsInChildren<SpriteRenderer>()) { string n = s.name.Substring(pre.Length), n0 = n; for (int c = 2; q.part.ContainsKey(n); c++) n = n0 + c; q.part[n] = s.transform; q.pic[n] = s; }
                q.seat = Art.Put(g.actors, B_ + "seat_" + Ids[i], Art.Prop - 2, U.W(q.benchX, groundY + 2), .82f); q.seat.color = Color.Lerp(Color.white, Shade, .6f); q.wake = Art.Thread(g.actors, 1, Art.Actor + 1); q.wake.sharedMaterial = wakeMat; q.wake.textureScale = new Vector2(.31f, 1); q.wake.widthMultiplier = q.r / 32 * 1.7f; q.wake.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .25f)); q.wake.startColor = Puff[i].A(.85f); q.wake.endColor = Puff[i].A(0); q.wake.positionCount = 0;
                for (int j = 0; j < 2; j++) { var s = q.sash[j]; s.l = Art.Thread(g.actors, 1, Art.Actor + 1); s.l.sharedMaterial = Art.TexMat(B_ + "sash_" + Ids[i]); s.l.textureMode = LineTextureMode.Stretch; s.l.textureScale = Vector2.one; s.l.numCapVertices = 0; s.l.numCornerVertices = 4; s.l.widthMultiplier = i == 0 ? .34f : i == 1 ? .42f : .4f; s.l.positionCount = 9; if (i == 0) s.plumb = Art.Put(g.actors, B_ + "plumb", Art.Actor + 1, default, .9f); }
                if (i > 0) { var kn = Art.Put(q.rig.root, B_ + "knot_" + Ids[i], 60, i == 1 ? new Vector2(1.08f, .72f) : new Vector2(.93f, .56f), .9f, -24); q.part["knot"] = kn.transform; q.pic["knot"] = kn; }
                for (int j = 0; j < 3; j++) { q.stars[j] = Art.Put(g.actors, B_ + "star", Art.Actor + 9); q.stars[j].enabled = false; }
            }
            Furnish(); focus = ms[0]; for (int i = 0; i < 9; i++) { tw.b[i] = Art.Put(g.actors, B_ + "gustB", Art.Actor, default, 1, 0, false); tw.f[i] = Art.Put(g.actors, B_ + "gustF", Art.Actor + 9, default, 1, 0, false); tw.b[i].enabled = tw.f[i].enabled = false; }
            SpriteRenderer Loose(string a, int o, bool lit) { var q = Art.Put(g.actors, B_ + a, o, default, 1, 0, lit); q.enabled = false; return q; } hoopF = Loose("whirlF", Art.Actor + 9, false); hoopB = Loose("whirlB", Art.Actor + 1, false); stance = Loose("stance", Art.Actor + 9, false); hole = Loose("hole", Art.Actor + 7, true);
        }
        public override void Gone()
        {
            foreach (var m in ms) if (m != null) { if (m.seat) Kit.Kill(m.seat.gameObject); if (m.wake) Kit.Kill(m.wake.gameObject); foreach (var s in m.sash) { if (s.l) Kit.Kill(s.l.gameObject); if (s.plumb) Kit.Kill(s.plumb.gameObject); } foreach (var s in m.stars) if (s) Kit.Kill(s.gameObject); }
            foreach (var l in new[] { tw.f, tw.b }) foreach (var q in l) if (q) Kit.Kill(q.gameObject); foreach (var q in new[] { hoopF, hoopB, stance, hole }) if (q) Kit.Kill(q.gameObject); foreach (var q in decor) if (q) Kit.Kill(q);
        }

        // ================================================================= three bodies, one life
        float F => speedMul / 60; float GY => groundY; float Lo => arena.x; float Hi => arena.x + arena.w; float CX(Master m, float X) => Clamp(X, Lo + m.r, Hi - m.r); void Face(Master m) => m.facing = bead.cx < m.x ? -1 : 1;
        Master Nearest() { Master best = null; float bd = 1e9f; foreach (var m in ms) if (m.active) { float d = Hypot(m.x - bead.cx, m.y - bead.cy); if (d < bd) { bd = d; best = m; } } return best; }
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
            if (!dead) Room(dt); var L = focus != null && focus.active ? focus : W_.active ? W_ : C_.active ? C_ : V_; float k = phase > 3 ? U.Damp(9, dt) : 1; x += (L.x - w / 2 - x) * k; y += (Max(L.y, GY - 250) - h / 2 - y) * k; hoopT -= dt; holeT -= dt; if (hoopT > 0) hoopX = W_.x;
        }
        // ================================================================= the dojo, and how they come into it
        readonly List<GameObject> decor = new List<GameObject>(); readonly SpriteRenderer[] lantern = new SpriteRenderer[3]; readonly UnityEngine.Rendering.Universal.Light2D[] glow = new UnityEngine.Rendering.Universal.Light2D[3]; readonly float[] lit = new float[3], swing = new float[3]; SpriteRenderer gong; float gongX, gongA, gongV; int side = 1; bool wide; readonly Vector2[] from = new Vector2[3];
        void Furnish()
        {
            gongX = cx; T Own<T>(T o) where T : Component { decor.Add(o.gameObject); return o; } Own(Art.Put(g.actors, B_ + "gongframe", Art.Prop - 6, U.W(gongX, groundY + 3), 1.05f)).color = Color.Lerp(Color.white, Shade, .35f); gong = Own(Art.Put(g.actors, B_ + "gong", Art.Prop - 5, U.W(gongX, groundY - 167), .98f)); gong.color = Color.Lerp(Color.white, Shade, .2f);
            for (int i = 0; i < 3; i++) { lantern[i] = Own(Art.Put(g.actors, B_ + "lantern_" + Ids[i], Art.Prop - 4, U.W(LX(i), LY), .95f, 0, false)); var l = Own(Art.Thread(g.actors, .07f, Art.Prop - 5)); l.sharedMaterial = Art.TexMat(B_ + "sash_spin"); l.positionCount = 2; l.SetPosition(0, U.W(LX(i), roof - 8)); l.SetPosition(1, U.W(LX(i), LY + 6)); l.startColor = l.endColor = Color.Lerp(Color.white, Shade, .7f); glow[i] = Own(Art.Lamp(g.actors, Col[i], 0, 7, U.W(LX(i), LY + 74))); }
        }
        float LY => Max(roof - 2, GY - 345); float LX(int i) => Lo + arena.w * (i == 0 ? .5f : i == 1 ? .24f : .76f);
        /// The gong and the lanterns, once a frame. A lantern burns while its master is up.
        void Room(float dt)
        {
            if (!wide && mode == "fight") { wide = true; Wide(1.16f); } gongV += (-gongA * 60 - gongV * 1.6f) * dt; gongA += gongV * dt; gong.transform.localRotation = Quaternion.Euler(0, 0, gongA); gong.transform.localScale = Vector3.one * (.98f + Abs(gongV) * .0004f);
            for (int i = 0; i < 3; i++) { bool on = mode == "intro" ? lit[i] > 0 : mode == "fight" || mode == "dying" ? ms[i].active : false; float to = on ? 1 + (phase > 3 ? .25f : 0) : 0; lit[i] = mode == "intro" ? (on ? Mathf.MoveTowards(lit[i], 1, dt * 3) : 0) : Mathf.MoveTowards(lit[i], to, dt * 1.5f); swing[i] = Sin(anim * 1.1f + i * 2) * 2 + gongA * .3f; lantern[i].transform.localRotation = Quaternion.Euler(0, 0, swing[i]); lantern[i].color = Color.Lerp(new Color(.3f, .27f, .4f), Color.white, lit[i]); glow[i].intensity = lit[i] * (1.15f + .1f * Sin(anim * 8 + i * 2)); }
        }
        void Strike(int i) { gongV = (i % 2 == 0 ? 1 : -1) * 90; Sfx("bell", 1.3f, .5f + i * .06f); fx.Ring(gongX, GY - 100, 40, 220, .7f, Palette.Gold); g.cam.AddTrauma(.18f); lit[i] = .01f; }
        float Spot(int k) => Clamp(gongX + side * (k == 0 ? -30 : k == 1 ? 118 : 262), Lo + 70, Hi - 70);
        protected override void Idle(float dt) { foreach (var m in ms) m.bow = .3f; }
        protected override void OnStart()
        {
            side = bead.cx < gongX ? 1 : -1; foreach (var m in ms) { Face(m); from[m.k] = new Vector2(m.x, m.y); if (Met) lit[m.k] = 1; } if (Met) { foreach (var m in ms) { m.active = true; m.phys = false; m.depth = 0; } return; }
            Mood("#c8c0e8", .95f, .5f); g.cam.focus = new Vector2((gongX + bead.cx) / 2 + side * 130, GY - 170); g.cam.focusZoom = 1.06f;
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s_) => t >= s_ && t - dt < s_; float K(float a, float b_) { float v = Mathf.Clamp01((t - a) / (b_ - a)); return v * v * (3 - 2 * v); } float Ln(float a, float b_) => Mathf.Clamp01((t - a) / (b_ - a));
            foreach (var m in ms) { m.vx = m.vy = 0; if (t > .1f && m.active) m.facing = side < 0 ? 1 : -1; } Vector2 Bow_(Vector2 a, Vector2 b_, float h_, float k) => new Vector2(Lerp(a.x, b_.x, k), Lerp(a.y, b_.y, k) - 4 * h_ * k * (1 - k)); void Set(Master m, Vector2 v) { m.x = v.x; m.y = v.y; } void Call(Master m) { m.active = true; m.phys = false; m.bow = 0; m.tuck = true; focus = m; }
            if (Met)
            {   // they know the way: in, one short bow, begin
                for (int i = 0; i < 3; i++) { var m = ms[i]; var to = new Vector2(Spot(i), GY - m.r); m.tuck = t < .42f; Set(m, Bow_(from[i], to, 130, Ln(0, .42f))); m.bow = t > .5f && t < 1.05f ? 1 : 0; } if (At(.42f)) { Sfx("land", 1.2f); Shake(5, .2f); foreach (var m in ms) { m.sq = .4f; fx.Dust(m.x, GY, 6, look.dust, 180); } } if (At(.5f)) Strike(0); if (t > 1.1f) Home(Ln(1.1f, 1.62f)); if (At(1.62f)) Done(); return;
            }
            W_.spinV = t < .5f ? 0 : t < 1.55f ? 34 : 0; if (t < .5f) W_.bow = .3f;
            // one stroke, one master. The old top wakes where he stands
            if (At(.45f)) { Strike(0); Call(W_); fx.Dust(W_.x, GY, 8, look.dust, 200); } if (t > .45f && t < 1.6f) { Set(W_, Bow_(from[0], new Vector2(Spot(0), GY - W_.r), 170, Ln(.5f, 1.05f))); if (t > 1.05f && Rnd() < .7f) fx.Spark(W_.x, GY - 3, 1, Palette.Gold, 260, -1.57f, 2.6f, .1f, .3f); }
            if (At(1.05f)) { Sfx("clink", 1, .8f); W_.sq = .3f; } if (At(1.55f)) { W_.tuck = false; W_.pose = "guard"; W_.sq = -.3f; Sfx("whip", .8f); fx.Ring(W_.x, GY - 60, 20, 150, .4f, Col[0]); fx.Text(W_.x, GY - 200, "Whirl", Gold, 17); }
            // the ball comes off his cushion by way of the roof
            if (At(2.05f)) { Strike(1); Call(C_); C_.depth = 0; } if (t > 2.05f && t < 3.2f) { float k = Ln(2.25f, 3.1f); Vector2 a = from[1], z = new Vector2(Spot(1), GY - C_.r), p1 = new Vector2(Lerp(a.x, z.x, .3f), roof + C_.r), p2 = new Vector2(Lerp(a.x, z.x, .66f), GY - C_.r); Set(C_, k < .36f ? Vector2.Lerp(a, p1, k / .36f) : k < .72f ? Vector2.Lerp(p1, p2, (k - .36f) / .36f) : Bow_(p2, z, 120, (k - .72f) / .28f)); C_.dash = k > 0 && k < 1; C_.vx = side * 600; if (At(2.25f)) Sfx("dash"); if (At(2.556f) || At(2.862f)) { Sfx("bonkWall", 1); Shake(4, .15f); C_.sq = .6f; fx.Ring(C_.x, C_.y, 12, 80, .25f, Col[1]); } }
            if (At(3.1f)) { C_.dash = C_.tuck = false; C_.pose = "grin"; C_.sq = .8f; C_.roll = C_.proll = 0; Sfx("slam", .8f); Shake(6, .2f); fx.Dust(C_.x, GY, 14, look.dust, 260); fx.Text(C_.x, GY - 160, "Carom", Col[1], 17); }
            // and the dancer on a wind of his own
            if (At(3.6f)) { Strike(2); Call(V_); V_.tuck = false; V_.pose = "twist"; Sfx("howl", .8f, 1.2f); } if (t > 3.6f && t < 4.9f) { float k = K(3.7f, 4.6f), up = Ln(3.7f, 4.0f) * (1 - Ln(4.6f, 4.9f)); Set(V_, new Vector2(Lerp(from[2].x, Spot(2), k), GY - V_.r - 96 * up)); V_.spinV = 26 * up; tw.on = up > .05f; tw.m = V_; tw.wide = .9f; tw.h = 150 * up; if (Rnd() < .7f) fx.Bits(V_.x + Rand(-50, 50), V_.y + Rand(-40, 90), 1, Puff[2], 240); }
            if (At(4.9f)) { tw.on = false; V_.spinV = 0; V_.pose = "raise"; V_.wing = 1.2f; V_.y = GY - V_.r; Sfx("whip", .7f, 1.2f); fx.Bits(V_.x, GY - 90, 18, Puff[2], 320); fx.Text(V_.x, GY - 210, "Vortice", Col[2], 17); }
            // all three, down to the floor, and up again
            if (At(5.55f)) { foreach (var m in ms) { m.bow = 1; m.pose = ""; m.wing = 0; } Sfx("rustle", 1, .8f); fx.Text(955, GY - 282, "Three masters. One duel. Bow, little bead.", Ivory); }
            if (At(6.45f)) { Reveal(); Mood("#fff0d8", 1, .6f); gongV = 160; Sfx("bell", 1.5f, .45f); Shake(6, .4f); foreach (var m in ms) { m.bow = 0; m.sq = -.2f; fx.Ring(m.x, m.y, 24, 190, .6f, Col[m.k]); } W_.pose = "guard"; C_.pose = "grin"; V_.pose = "raise"; V_.wing = 1.2f; }
            if (At(6.95f)) foreach (var m in ms) from[m.k] = new Vector2(m.x, m.y); if (t > 6.95f) Home(Ln(6.95f, 7.5f)); if (At(7.5f)) Done();
            void Home(float k) { for (int i = 1; i < 3; i++) { var m = ms[i]; m.tuck = k > 0 && k < 1; m.pose = ""; m.wing = 0; Set(m, Bow_(new Vector2(Spot(i), GY - m.r), new Vector2(m.benchX, GY - m.r), 160, k)); } }
            void Done() { foreach (var m in ms) { Rest(m); m.vx = m.vy = 0; if (m.k > 0) m.active = false; m.bow = 0; } focus = W_; W_.tele = .4f; Sfx("clink", 1, .8f); g.cam.focus = null; Unmood(1); }
        }

        // ================================================================= the order of the examination
        void Rest(Master m)
        {
            m.co.Clear(); m.wait = 0; m.busy = m.drive = m.dash = m.guard = m.dizzy = m.countered = m.roof = false; m.phys = true; m.tele = 0; m.wing = 0; m.outTo = 0; m.stance = 0; m.tiltTo = 0; m.tuck = false; m.pose = ""; m.spinV = m.k == 0 ? 5 : 0; if (m.sunk) { m.sunk = false; m.y = GY - m.r; }
        }
        protected override void OnInterrupt() { foreach (var m in ms) Rest(m); tw.on = false; noPhysics = true; foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; }
        protected override void OnPhase(int n) { Sfx("bossRoar"); Shake(5, .5f); Interrupt(Transition(n)); }
        IEnumerator Transition(int n)
        {
            hittable = false; bool In(Master m) => n > 3 || m.k == n - 1; foreach (var m in ms) if (m.active && !In(m)) { m.bow = 1; m.vx = 0; Face(m); focus = m; fx.Text(m.x, m.y - 190, Lines[m.k][1], Ivory, 13); } gongV = 90; Sfx("bell", .9f, .6f); yield return .8f;
            foreach (var m in ms) if (m.active && !In(m)) { m.bow = 0; Sfx("leap", .8f); m.active = false; yield return Arc(m, m.benchX, GY - m.r, .6f, 150); Face(m); }
            int slot = 0; foreach (var m in ms) if (!m.active && In(m)) { m.active = true; focus = m; int side = bead.cx < Lo + arena.w / 2 ? 1 : -1; float tx = Clamp(bead.cx + side * (260 + slot * 140), Lo + 60, Hi - 60); Sfx("leap"); yield return Arc(m, tx, m.k == 2 ? GY - 150 : GY - m.r, .7f, 200); Face(m); m.sq = .4f; Sfx("land"); fx.Dust(tx, GY, 9, look.dust, 200); slot++; if (n < 4) fx.Text(m.x, m.y - 200, Lines[m.k][0], Ivory); }
            if (n > 3) { fx.Text(Lo + arena.w / 2, GY - 270, "All three of us, then!", Gold, 17); gongV = 170; Sfx("bell", 1.5f, .45f); Mood("#ffe6c4", 1.12f, 1); Wide(1.26f); foreach (var m in ms) fx.Ring(m.x, m.y, 20, 170, .7f, Col[m.k]); Sfx("phase", 1.3f); } foreach (var m in ms) if (m.active) m.bow = 1; yield return .7f; foreach (var m in ms) m.bow = 0; hittable = true; yield return .25f;
        }
        protected override IEnumerator Staggered()
        {
            stunned = true; hittable = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .35f); Shake(7); foreach (var m in ms) if (m.active) { m.dizzy = true; m.sq = .6f; m.vx = -m.facing * 160; m.pose = "woozy"; if (m.k == 2) { m.phys = false; float Y0 = m.y; for (float t = 0; t < .3f; t += 1 / 60f) { m.y = Lerp(Y0, GY - m.r, t * t / .09f); yield return null; } m.y = GY - m.r; m.sq = .5f; Sfx("land"); } fx.Fluff(m.x, m.y, 12, Puff[m.k], 380); } yield return cfg.staggerTime; stunned = false; foreach (var m in ms) if (m.active) Rest(m); yield return .2f;
        }
        protected override void OnDeath() { foreach (var m in ms) { Rest(m); m.bow = 1; Face(m); m.sq = 0; m.phys = true; var q = m; g.After(.15f + m.k * .75f, () => { if (!dead) fx.Text(q.x, q.y - 170, new[] { "…well struck.", "Ha! Magnificent!", "…the wind is yours." }[q.k], Ivory, 13); }); } tw.on = false; hoopT = 0; }
        protected override void OnFinish() { foreach (var m in ms) { fx.Fluff(m.x, m.y, 26, Puff[m.k], 420, 0, TAU, .6f, 1.3f); fx.Bits(m.x, m.y, 12, Col[m.k], 420); foreach (var n in new[] { "head", "vest", "hand2", "knot", "quill6", "quill2", "plume2", "plume4", "plume6", "skirt" }) if (m.pic.TryGetValue(n, out var s) && s.enabled) fx.Scrap(s, m.facing * -1); } g.hud.Banner("The masters yield", "They'd like a rematch. All three of them, at once, talking over each other."); }

        // ================================================================= what each may do
        bool Free(Master m) => m.active && !m.busy && m.co.Count == 0;
        Attack Of(string n, Master m, Func<Master, IEnumerator> f, float w) => new Attack(n, () => Lead(m, f), w, () => Free(m));
        protected override IEnumerable<Attack> Attacks()
        {
            if (phase > 3) { bool All() => Free(W_) && Free(C_) && Free(V_); yield return new Attack("pass", Pass, 3, All); yield return new Attack("volley", Volley, 2.6f, All); yield return new Attack("scissors", Scissors, 2.8f, All); yield return new Attack("slingshot", Slingshot, 2, All); yield return new Attack("eye", Eye, 2, All); yield break; }
            bool near = Abs(bead.cx - W_.x) < 300; if (W_.active) { yield return Of("guard", W_, Guard, near ? 3 : 1.2f); yield return Of("tops", W_, Tops, 2); yield return Of("drill", W_, Drill, 2); yield return Of("counter", W_, Counter, 1.5f); }
            if (C_.active) { yield return Of("bank", C_, Bank, 2.6f); yield return Of("trick", C_, Trick, 2.4f); yield return Of("dribble", C_, Dribble, 2); } if (V_.active) { yield return Of("gust", V_, Gust, 2); yield return Of("tornado", V_, Tornado, 2); yield return Of("fan", V_, FeatherFan, 2); yield return Of("dive", V_, Dive, 2); }
        }
        IEnumerator Lead(Master m, Func<Master, IEnumerator> f)
        {
            focus = m; yield return Do(m, f); yield return .25f;
        }
        IEnumerator Do(Master m, Func<Master, IEnumerator> f) { m.busy = true; yield return f(m); m.busy = m.drive = false; m.pose = ""; }

        // ---- getting about
        IEnumerator Arc(Master m, float tx, float ty, float time, float height, bool stay = false) { m.phys = false; m.tuck = true; m.grounded = false; float x0 = m.x, y0 = m.y, T = time / speedMul; tx = CX(m, tx); for (float t = 0; t < T; t += 1 / 60f) { float k = t / T; m.vx = (tx - x0) / T; m.x = x0 + (tx - x0) * k; m.y = y0 + (ty - y0) * k - 4 * height * k * (1 - k); m.sq = -.22f * Abs(1 - 2 * k); yield return null; } m.x = tx; m.y = ty; m.vx = m.vy = 0; m.phys = true; m.tuck = stay; }
        IEnumerator Move(Master m, float tx, float ty, float speed) { m.phys = false; m.grounded = false; for (int f = 0; f < 400; f++) { float dx = tx - m.x, dy = ty - m.y, d = Hypot(dx, dy), st = speed * F; if (d <= st) break; m.x += dx / d * st; m.y += dy / d * st; m.vx = dx / d * speed; m.vy = dy / d * speed; yield return null; } m.x = tx; m.y = ty; m.vx = m.vy = 0; m.phys = true; }
        IEnumerator Both(IEnumerator a, IEnumerator b) { bool da = false, db = false; while (true) { if (!da) da = !a.MoveNext(); if (!db) db = !b.MoveNext(); if (da && db) yield break; yield return null; } }
        /// The straight legs a ball of radius r would fly inside the dojo.
        List<Vector2> Path(float X, float Y, float VX, float VY, int legs, float r)
        {
            float l = Lo + r, R = Hi - r, T = roof + r, D = GY - r; var p = new List<Vector2> { new Vector2(X, Y) }; for (int i = 0; i < legs; i++) { float tx = VX > 0 ? (R - X) / VX : VX < 0 ? (l - X) / VX : 1e9f, ty = VY > 0 ? (D - Y) / VY : VY < 0 ? (T - Y) / VY : 1e9f, t = Max(0, Min(tx, ty)); X += VX * t; Y += VY * t; p.Add(new Vector2(X, Y)); if (tx < ty) VX = -VX; else VY = -VY; } if (Y < D - 1) p.Add(new Vector2(X, D)); return p;
        }
        void WarnPath(List<Vector2> p, float W, float t0, float each) { for (int i = 1; i < p.Count; i++) WarnLine(p[i - 1].x, p[i - 1].y, p[i].x, p[i].y, W, t0 + i * each, Col[1]); }
        IEnumerator Fly(Master m, List<Vector2> p, float speed) { m.dash = m.tuck = true; Sfx("dash"); for (int i = 1; i < p.Count; i++) { yield return Move(m, p[i].x, p[i].y, speed); m.phys = false; m.sq = .55f; Sfx("bonkWall", .7f); Shake(3, .12f); fx.Ring(m.x, m.y, 12, 72, .25f, Col[1]); fx.Dust(m.x, m.y, 4, look.dust, 160); } m.dash = m.tuck = false; m.phys = true; }
        IEnumerator Dizzy(Master m, float t) { m.dizzy = true; m.pose = "woozy"; yield return t; m.dizzy = false; m.pose = ""; }

        // ---- their toys: the shot is only its numbers, the drawing rides on it and stays upright
        Shot Dress(Shot s, int kind, string art, float size, float rot = 0) { var r = Art.Put(s.tr, "shot/rollmasters_" + art, Art.Actor + 8, default, size, rot); toys.Add(new Toy { o = s, r = r, kind = kind, t = Rnd() * 9, s = size }); return s; }
        Shot Top(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 12; o.color = "#dc9a5a"; return Dress(Fire(X, Y, VX, VY, o), 0, "top", 1.05f); }
        Shot Marble(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 9; o.color = "#7fb4f0"; o.parry = o.noScale = o.ignoreWalls = true; return Dress(Fire(X, Y, VX, VY, o), 1, "marble", 1); }
        Shot Feather(float X, float Y, float VX, float VY, Opt o) { o.art = "none"; o.r = 8; o.color = "#a9e2b4"; return Dress(Fire(X, Y, VX, VY, o), 2, "feather", .95f, -Atan2(VY, VX) * Mathf.Rad2Deg); }

        // ================================================================= WHIRL, the Axle
        IEnumerator Guard(Master m)
        {   // fast, fast... and late: read the third beat
            Face(m); m.drive = true; m.spinV = 9; m.pose = "step"; for (int f = 0; f < 50 && Abs(bead.cx - m.x) > 120; f++) { m.vx = m.facing * 430; m.tiltTo = 10; yield return null; } m.vx = 0; m.drive = false; m.tiltTo = 0; m.guard = true;
            foreach (float q in new[] { .5f, .46f, .8f })
            {
                m.pose = "guard"; m.tele = q; m.spinV = 30; m.outTo = .42f; m.sq = q > .6f ? .3f : .12f; Sfx("rustle", 1, q > .6f ? .8f : 1); Warn(m.x - 108, GY - 104, 216, 104, q, Col[0]); yield return q; Sfx("slash"); Sfx("whip", .6f); Shake(3, .15f); m.outTo = 1; hoopT = .24f; fx.Ring(m.x, m.y + 6, 30, 125, .3f, Col[0]); fx.Dust(m.x - 60, GY, 4, look.dust, 220); fx.Dust(m.x + 60, GY, 4, look.dust, 220);
                for (int f = 0; f < 10; f++) { hits.Add(new Box(m.x - 108, GY - 104, 216, 104)); yield return null; } m.spinV = 14; m.outTo = .42f; yield return .2f;
            }
            m.guard = false; m.pose = ""; m.outTo = 0; m.spinV = 3; yield return Dizzy(m, .95f); m.spinV = 5; yield return .15f;
        }
        IEnumerator Hop(Master m, float X, float height) { float to = CX(m, X); if (Abs(to - bead.cx) < 130) to = CX(m, bead.cx + (bead.cx < Lo + arena.w / 2 ? 1 : -1) * 240); yield return Arc(m, to, GY - m.r, .34f + Abs(to - m.x) / 1700, height, true); m.tuck = false; m.sq = .35f; Sfx("land", .7f); fx.Dust(m.x, GY, 5, look.dust, 180); }
        IEnumerator Tops(Master m)
        {
            m.spinV = 30; Sfx("leap", .8f); yield return Hop(m, bead.cx - Sign(bead.cx - m.x) * 300, 110); Face(m); m.tele = .45f; m.pose = "wind"; m.spinV = 0; m.sq = .4f; m.tiltTo = -14; m.outTo = .2f; Sfx("rustle"); yield return .4f;
            foreach (bool low in new[] { true, false, true })
            {
                if (!low) { m.spinV = 30; m.outTo = 0; m.tiltTo = 0; Sfx("leap"); yield return Hop(m, bead.cx + (m.x < bead.cx ? 1 : -1) * 240, 230); m.spinV = 0; } Face(m); int f = m.facing; float x0 = m.x + f * (m.r + 6), T = .7f, G = 1500; m.tiltTo = -16; m.pose = "wind"; m.tele = .46f; float tx = Clamp(bead.cx, Lo + 30, Hi - 30);
                if (low) WarnFloor(f > 0 ? x0 : x0 - 560, 560, .48f, 26, Col[0]); else WarnFloor(tx - 32, 64, .46f + T, 44, Col[0]); yield return .48f; Sfx("throw"); m.pose = "throw"; m.tiltTo = 22; m.sq = -.15f; m.outTo = .6f;
                if (low) Top(x0, GY - 12, f * 420, 0, new Opt { bounce = 1, life = 3.2f }); else { var v = ArcVel(x0, m.y - 20, tx, GY - 12, T, G); Top(x0, m.y - 20, v.x, v.y, new Opt { gravity = G, life = 3, stick = true, stickLife = .9f, noScale = true }); } yield return .26f; m.outTo = .2f;
            }
            m.tiltTo = m.outTo = 0; yield return .2f; m.pose = ""; m.spinV = 5; yield return .35f;
        }
        IEnumerator Drill(Master m)
        {
            Face(m); m.pose = "guard"; m.sq = .7f; m.tele = .42f; m.spinV = 20; Sfx("rustle"); yield return .42f; Sfx("leap"); m.spinV = 30; m.outTo = .5f; yield return Arc(m, bead.cx, Max(roof + m.r + 26, GY - 340), .5f, 70, true); m.phys = false; const float T = .55f, lockT = .48f; var q = WarnLine(m.x, m.y + m.r, m.x, GY, 96, T + lockT, Col[0]);
            for (float t = 0; t < T; t += F) { m.x = CX(m, m.x + Clamp(bead.cx - m.x, -6, 6) * speedMul); m.vx = 0; q.a.x = q.b.x = m.x; q.a.y = m.y + m.r; yield return null; } m.tele = lockT; m.sq = .35f; Sfx("warn"); yield return lockT;
            m.dash = true; m.sq = -.4f; m.outTo = 0; while (m.y + m.r < GY) { m.y = Min(GY - m.r, m.y + 1300 * F); m.sq = -.4f; yield return null; } m.dash = false; Sfx("slam"); Sfx("rockBreak", .8f); Shake(9, .3f); g.cam.Kick(0, 5); g.HitStop(.05f);
            m.sunk = true; m.y = GY - m.r + 18; holeX = m.x; holeT = 1.7f; Zone(m.x - 62, GY - 40, 124, 40, .18f); fx.Spark(m.x, GY - 4, 20, Palette.Gold, 420, -1.57f, 2.2f); fx.Bits(m.x, GY - 6, 14, Palette.Wood, 380, -1.57f, 2.4f); m.dizzy = true; m.pose = "stuck"; m.tuck = true;
            for (float t = 0; t < (phase > 3 ? .75f : 1); t += F) { if (Rnd() < .4f) fx.Spark(m.x + Rand(-8, 8), GY - 2, 1, Palette.Gold, 240, -1.57f, 2, .11f); m.spinV = 26 * (1 - t); yield return null; } m.sunk = m.dizzy = m.tuck = false; m.pose = ""; m.y = GY - m.r; m.phys = true; m.vy = -260; m.spinV = 5; Sfx("jump", .7f); yield return .25f;
        }
        IEnumerator Counter(Master m)
        {   // strike the still axle and it answers along a line; leave him be, and he lets out his breath
            m.spinV = 30; Sfx("leap", .8f); yield return Hop(m, bead.cx - Sign(bead.cx - m.x) * 170, 120); m.spinV = 0; Face(m); m.pose = "still"; m.stance = 1; m.countered = false; m.spinV = 0; m.vx = 0; Sfx("warn"); fx.Text(m.x, m.y - 200, "Strike, then.", Palette.Gold, 13); for (float t = 0; t < 1.4f && !m.countered; t += F) yield return null;
            if (m.countered)
            {
                m.stance = 2; m.pose = "coil"; Face(m); int f = m.facing; float tx = CX(m, bead.cx + f * 150); WarnLine(m.x, m.y, tx, m.y, m.r * 2, .5f, Hot); m.tele = .5f; m.tiltTo = -20; m.outTo = .3f; Sfx("charge"); yield return .5f; Sfx("dash"); m.dash = true; m.stance = 0; m.pose = "lunge"; m.spinV = 4; m.outTo = .3f; m.tiltTo = 10; yield return Move(m, tx, GY - m.r, 1500); m.dash = false; m.stance = 0; m.outTo = m.tiltTo = 0; fx.Ring(m.x, m.y, 20, 120, .3f, Hot); fx.Dust(m.x, GY, 8, look.dust, 240); m.spinV = 4; yield return .16f; yield return Dizzy(m, .7f);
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
            Face(m); m.tele = .6f; m.pose = "wind"; Sfx("rustle"); const float r = 9, sp = 720; float bx = bead.cx, by = bead.cy, top = roof + r, sx = Clamp(m.x + m.facing * 66, Lo + r + 2, Hi - r - 2), sy = GY - 88; int n = phase > 3 ? 2 : 3; var kinds = Pick("cfc", "fcb", "cbf"); var shots = new List<(Vector2 v, float leg, bool roof)>();
            for (int i = 0; i < n; i++) { char k = kinds[i]; float wall = (k == 'f') == (m.facing > 0) ? Hi - r : Lo + r, mx = k == 'c' ? bx : 2 * wall - bx, my = k == 'c' ? 2 * top - by : by, dx = mx - sx, dy = my - sy, d = Max(1, Hypot(dx, dy)), t1 = k == 'c' ? (top - sy) / dy : (wall - sx) / dx; if (!(t1 > 0 && t1 < 1.01f)) continue; float hx = sx + dx * t1, hy = sy + dy * t1, life = .6f + i * .3f; shots.Add((new Vector2(dx / d * sp, dy / d * sp), t1 * d / sp, k == 'c')); WarnLine(sx, sy, hx, hy, 22, life, Col[1]); WarnLine(hx, hy, bx + (bx - hx) * .25f, by + (by - hy) * .25f, 22, life, Col[1]); }
            for (float t = 0; t < .6f; t += F) { m.sq = .2f + .3f * t; yield return null; }
            foreach (var q in shots)
            {
                Sfx("spit"); m.pose = "flick"; m.sq = -.25f; m.tiltTo = 6; var s = q; Marble(sx, sy, q.v.x, q.v.y, new Opt { life = q.leg, onDie = z => { if (z.life > 0 || z.friendly || mode != "fight") return; Sfx("bonkWall", .4f); fx.Spark(z.cx, z.cy, 5, Col[1], 200); Marble(z.cx, z.cy, s.roof ? z.vx : -z.vx, s.roof ? -z.vy : z.vy, new Opt { life = 2.2f }); } }); yield return .15f; m.tiltTo = 0; m.pose = "wind"; yield return .15f;
            }
            m.pose = "grin"; yield return .55f;
        }
        IEnumerator Dribble(Master m)
        {   // the rhythm says what is coming: up, up, up to the roof
            Face(m); m.pose = "hop"; yield return .12f; foreach (float q in new[] { 50f, 100, 160 }) { m.sq = .7f; Sfx("rustle"); yield return .14f; Sfx("jump"); yield return Arc(m, m.x, GY - m.r, .25f + q / 600, q, true); m.sq = .7f; Sfx("land"); fx.Dust(m.x, GY, 5, look.dust, 180); }
            Sfx("leap"); m.sq = -.5f; yield return Move(m, m.x, roof + m.r, 1600); m.phys = false; m.roof = true; m.tuck = false; m.sq = .7f; Shake(4); fx.Dust(m.x, roof + 6, 8, look.dust, 160, 1.57f); var q_ = WarnFloor(m.x - 50, 100, 1.2f, 22, Col[1]); for (float t = 0; t < .8f; t += F) { m.x = CX(m, m.x + Clamp(bead.cx - m.x, -7, 7) * speedMul); m.sq = .6f; q_.box.x = m.x - 50; yield return null; } m.tele = .4f; Sfx("warn"); for (float t = 0; t < .4f; t += F) { m.sq = .6f + t; yield return null; }
            m.roof = false; m.dash = m.tuck = true; m.sq = -.5f; yield return Move(m, m.x, GY - m.r, 1500); m.dash = false; Land(); foreach (float q in new[] { 150f, 80 }) { int d = Sign(bead.cx - m.x); if (d == 0) d = m.facing; float tx = CX(m, m.x + d * 200); WarnFloor(tx - 48, 96, .5f, 30, Col[1]); yield return Arc(m, tx, GY - m.r, .5f, q, true); Land(); } m.tuck = false; m.sq = 1.2f; yield return Dizzy(m, 1.1f);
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
            yield return Move(m, Clamp(m.x, Lo + 80, Hi - 80), Max(roof + 110, GY - 215), 520); m.phys = false; Face(m); for (int v = 0; v < (phase > 3 ? 1 : 2); v++)
            {
                float t0 = v > 0 ? .5f : .55f, a0 = Atan2(bead.cy - m.y, bead.cx - m.x) + (v > 0 ? .1f : 0); m.tele = t0; m.wing = 1; m.pose = "raise"; Sfx("rustle"); for (int i = 0; i < 5; i++) { float a = a0 + (i - 2) * .22f; WarnLine(m.x + Cos(a) * 40, m.y + Sin(a) * 40, m.x + Cos(a) * 460, m.y + Sin(a) * 460, 14, t0, Col[2]); } yield return t0;
                Sfx("throw"); m.pose = "flick"; m.sq = -.2f; for (int i = 0; i < 5; i++) { float a = a0 + (i - 2) * .22f; Feather(m.x + Cos(a) * 30, m.y + Sin(a) * 30, Cos(a) * 430, Sin(a) * 430, new Opt { life = 3 }); } yield return .28f;
            }
            m.wing = 0; m.pose = ""; m.phys = true; yield return .4f;
        }
        IEnumerator Dive(Master m)
        {
            yield return Move(m, m.x, Max(roof + 110, GY - 260), 560); m.phys = false; Face(m); float tx = CX(m, bead.cx); WarnLine(m.x, m.y, tx, GY - m.r, m.r * 1.8f, .55f, Col[2]); m.tele = .55f; m.wing = 1.2f; m.pose = "raise"; Sfx("screech"); m.tiltTo = Clamp((tx - m.x) * m.facing * .12f, -30, 50); yield return .55f; m.pose = "stoop"; m.dash = true; Sfx("dash"); yield return Move(m, tx, GY - m.r, 1000); m.dash = false; m.phys = false; m.sq = .7f; m.tiltTo = 0;
            Sfx("slam"); Shake(8, .3f); g.cam.Kick(0, 4); Zone(m.x - 50, GY - 40, 100, 40, .12f); fx.Bits(m.x, GY - 4, 16, Puff[2], 380, -1.57f, 2.6f); fx.Dust(m.x, GY, 12, look.dust, 280); for (int i = 0; i < 6; i++) { float a = -PI / 2 + (i - 2.5f) * .36f; Feather(m.x, m.y - 10, Cos(a) * 380, Sin(a) * 380, new Opt { life = 2.5f, gravity = 260 }); } m.wing = 0; yield return Dizzy(m, .7f); yield return Move(m, m.x, GY - 150, 360); yield return .25f;
        }

        // ================================================================= the forms they only perform together
        void Send(Master m, IEnumerator s_) { m.co.Clear(); m.wait = 0; m.busy = true; m.co.Push(s_); } bool Busy => W_.co.Count + C_.co.Count + V_.co.Count > 0;
        void Loose_() { tw.on = false; foreach (var m in ms) { Rest(m); m.vx = m.vy = 0; } }
        IEnumerator Woozy(float t, params Master[] who) { foreach (var m in who) { m.dizzy = true; m.dash = m.tuck = false; m.pose = "woozy"; m.phys = m.k != 2; if (m.k == 2) Send(m, Move(m, m.x, GY - m.r, 420)); } focus = who[0]; yield return .3f; foreach (var m in who) m.phys = false; yield return t - .3f; Loose_(); }
        IEnumerator Pass()
        {   // Carom goes from hand to hand, off the floor where Bead stands, along the boards, off the roof. The last one nobody catches
            int s = bead.cx < Lo + arena.w / 2 ? 1 : -1; var hands = new Dictionary<Master, Vector2> { { W_, new Vector2(s > 0 ? Hi - 96 : Lo + 96, GY - 96) }, { V_, new Vector2(s > 0 ? Lo + 96 : Hi - 96, GY - 190) } }; focus = C_; fx.Text(hands[W_].x, GY - 250, "To you!", Gold, 15); Send(W_, Arc(W_, s > 0 ? Hi - 50 : Lo + 50, GY - W_.r, .5f, 130)); Send(V_, Move(V_, s > 0 ? Lo + 44 : Hi - 44, GY - 190, 1100)); Send(C_, Arc(C_, hands[W_].x, hands[W_].y, .55f, 170, true)); while (Busy) yield return null; C_.phys = V_.phys = false; W_.facing = -s; V_.facing = s;
            string plan = Pick("blb", "lrb", "rlb"); for (int i = 0; i < plan.Length; i++)
            {
                Master a = i % 2 == 0 ? W_ : V_, z = i % 2 == 0 ? V_ : W_; Vector2 A = new Vector2(C_.x, C_.y), Z = hands[z]; bool last = i == plan.Length - 1; int d = Sign(Z.x - A.x); float bx = Clamp(bead.cx, Lo + 150, Hi - 150), D = GY - C_.r; var p = new List<Vector2> { A }; if (plan[i] == 'b') p.Add(new Vector2(bx, D)); else if (plan[i] == 'l') { p.Add(new Vector2(A.x + d * 60, D)); p.Add(new Vector2(Z.x - d * 40, D)); } else { p.Add(new Vector2(Lerp(A.x, bx, .55f), roof + C_.r)); p.Add(new Vector2(bx, D)); } if (last) { p.Add(new Vector2(d > 0 ? Hi - C_.r : Lo + C_.r, GY - 150)); p.Add(new Vector2(In_(Z.x - d * 150, C_), D)); } else p.Add(Z);
                float warn = i == 0 ? .72f : .58f; WarnPath(p, C_.r * 1.7f, warn, .07f); a.tele = warn; a.pose = a.k == 0 ? "wind" : "raise"; a.wing = 1; Sfx("charge", .7f, 1 + i * .08f); for (float t = 0; t < warn; t += F) { C_.sq = .2f + t * .8f; C_.x = A.x + Sin(t * 60); yield return null; } C_.x = A.x;
                a.pose = a.k == 0 ? "throw" : "flick"; Sfx("whip", 1, .9f + i * .08f); Sfx("throw"); fx.Ring(A.x, A.y, 12, 90, .25f, Col[a.k]); a.outTo = a.k == 0 ? .5f : 0; yield return Fly(C_, p, 1080); C_.phys = false; C_.tuck = !last; a.pose = ""; a.wing = a.outTo = 0; if (!last) { z.sq = .4f; z.pose = z.k == 0 ? "guard" : "lift"; Sfx("land", .8f, 1.2f); fx.Dust(Z.x, Z.y, 5, look.dust, 160); yield return .08f; }
            }
            Shake(7, .25f); Sfx("slam", .8f); fx.Text(C_.x, GY - 170, "…you had him.", Ivory, 14); yield return Woozy(1.45f, C_, plan.Length % 2 == 0 ? W_ : V_);
        }
        float In_(float X, Master m) => CX(m, X);
        IEnumerator Volley()
        {   // the wind takes Bead up, which hurts nobody; Carom crosses where she would hang, Whirl comes down where she would land
            int s = bead.cx < Lo + arena.w / 2 ? 1 : -1; focus = V_; float hy = Max(roof + 70, GY - 205); Send(V_, Move(V_, s > 0 ? Hi - 150 : Lo + 150, GY - 170, 900)); Send(C_, Arc(C_, s > 0 ? Hi - 50 : Lo + 50, hy, .6f, 40, true)); Send(W_, Arc(W_, s > 0 ? Lo + 60 : Hi - 60, GY - W_.r, .6f, 230)); while (Busy) yield return null; C_.phys = V_.phys = false; V_.facing = -s; fx.Text(V_.x, GY - 270, "Up!", Col[2], 17);
            float X = Clamp(bead.cx, Lo + 80, Hi - 80); Warn(X - 62, GY - 250, 124, 250, .6f, Col[2]); V_.pose = "raise"; V_.wing = 1.4f; V_.tele = .6f; Sfx("charge", .8f, 1.3f); for (float t = 0; t < .6f; t += F) { if (Rnd() < .6f) fx.Spark(X + Rand(-50, 50), GY - 4, 1, Puff[2], 300, -1.57f, .3f, .1f, .4f); yield return null; }
            Sfx("howl"); V_.pose = "lift"; tw.on = true; tw.m = null; tw.x = X; tw.wide = 1.15f; var lane = Warn(Lo, hy - 36, arena.w, 72, .62f, Col[1]); C_.tele = .62f; for (float t = 0; t < .62f; t += F) { tw.h = 230 * Min(1, t * 6) * Mathf.Clamp01((.62f - t) * 8); if (t < .34f && Abs(bead.cx - X) < 62 && !bead.dead && bead.m.b.y > GY - 220) { bead.m.vy = -430; bead.m.grounded = false; } C_.sq = .2f + t; yield return null; } tw.on = false;
            float cx1 = s > 0 ? Lo + C_.r : Hi - C_.r; Sfx("dash", 1.2f); C_.dash = true; focus = C_; float dn = Clamp(bead.cx, Lo + 90, Hi - 90), Tw = .72f; float go = 0; bool w1 = false; Send(C_, Hurl()); IEnumerator Hurl() { yield return Move(C_, cx1, hy, 1350); C_.phys = false; C_.dash = false; C_.sq = .6f; Sfx("bonkWall"); Shake(5, .2f); yield return Move(C_, C_.x, GY - C_.r, 700); C_.dizzy = true; C_.pose = "woozy"; C_.tuck = false; C_.phys = false; }
            for (float t = 0; t < .5f; t += F) { go += F; yield return null; } if (!w1) { dn = Clamp(bead.cx, Lo + 90, Hi - 90); WarnFloor(dn - 78, 156, Tw, 60, Col[0]); W_.tele = .2f; focus = W_; Sfx("leap"); W_.spinV = 34; yield return Arc(W_, dn, GY - W_.r, Tw, 250, true); } W_.phys = false; Sfx("slam"); Sfx("rockBreak", .8f); Shake(9, .3f); g.cam.Kick(0, 5); Zone(dn - 74, GY - 46, 148, 46, .14f); fx.Spark(dn, GY - 4, 18, Palette.Gold, 420, -1.57f, 2.2f); W_.sunk = true; W_.y = GY - W_.r + 18; holeX = dn; holeT = 1.9f; W_.dizzy = true; W_.pose = "stuck"; W_.tuck = true; V_.wing = 0; V_.pose = "";
            for (float t = 0; t < 1.35f; t += F) { W_.spinV = 24 * (1 - t / 1.35f); yield return null; } Loose_(); W_.vy = -240; yield return .15f;
        }
        IEnumerator Scissors()
        {   // low from one side, high from the other, low again; and then all three on one spot
            int s = cx < Lo + arena.w / 2 ? -1 : 1; if (Abs(bead.cx - (s > 0 ? Hi : Lo)) < 260) s = -s; float E(int d, Master m) => d > 0 ? Hi - m.r : Lo + m.r; float high = GY - 158; focus = W_; Send(W_, Arc(W_, E(s, W_), GY - W_.r, .55f, 200)); Send(C_, Arc(C_, E(-s, C_), high, .6f, 60, true)); Send(V_, Move(V_, E(s, V_), GY - 230, 1000)); while (Busy) yield return null; C_.phys = V_.phys = false; W_.facing = -s; C_.facing = s; V_.facing = -s; fx.Text(Lo + arena.w / 2, GY - 212, "Mind your feet! And your head!", Gold, 15); yield return .1f;
            void Low(Master m) { Warn(Lo, GY - m.r * 1.75f, arena.w, m.r * 1.75f, .62f, Col[m.k]); m.tele = .62f; Sfx("charge", .8f); } W_.pose = "coil"; Low(W_); yield return .62f; W_.pose = "lunge"; W_.spinV = 4; W_.dash = true; Sfx("dash"); Send(W_, Move(W_, E(-s, W_), GY - W_.r, 1150)); Warn(Lo, high - 36, arena.w, 72, .62f, Col[1]); C_.tele = .62f; yield return .62f; Sfx("dash", 1, 1.2f); C_.dash = true; focus = C_; Send(C_, Move(C_, E(s, C_), high, 1250)); yield return .3f; V_.pose = "raise"; V_.wing = 1; Send(V_, Move(V_, E(s, V_), GY - V_.r, 1100)); Low(V_); yield return .64f; W_.dash = C_.dash = false; W_.pose = ""; C_.phys = false; Sfx("screech", .8f); V_.pose = "stoop"; V_.dash = true; focus = V_; Send(V_, Move(V_, E(-s, V_), GY - V_.r, 1150)); while (Busy) yield return null; V_.dash = false; V_.wing = 0; V_.phys = C_.phys = false; Sfx("bonkWall", .8f);
            yield return .2f; float X = Clamp(bead.cx, Lo + 170, Hi - 170); WarnFloor(X - 140, 280, .95f, 70, Gold); Sfx("warn"); fx.Text(X, GY - 250, "Together!", Gold, 18); foreach (var m in ms) { m.tele = .3f; m.sq = .5f; } yield return .25f; Sfx("leap", 1.2f); W_.spinV = 34; Send(W_, Arc(W_, X, GY - W_.r, .7f, 270, true)); Send(C_, Arc(C_, X - 84 * (C_.x < V_.x ? 1 : -1), GY - C_.r, .7f, 200, true)); Send(V_, Arc(V_, X + 84 * (C_.x < V_.x ? 1 : -1), GY - V_.r, .7f, 230, true)); while (Busy) yield return null;
            Sfx("slam", 1.4f); Sfx("rockBreak"); Shake(12, .4f); g.cam.Kick(0, 8); g.HitStop(.05f); Zone(X - 134, GY - 60, 268, 60, .14f); fx.Dust(X, GY, 26, look.dust, 400); for (int i = 0; i < 3; i++) fx.Ring(ms[i].x, GY - 20, 20, 170, .5f, Col[i]); gongV = 120; yield return Woozy(1.7f, W_, C_, V_);
        }
        IEnumerator Slingshot()
        {   // Vortice hoists Carom on the wind and fires him along a drawn path
            Master V = V_, C = C_; V.busy = C.busy = true; focus = C; int side = bead.cx < Lo + arena.w / 2 ? 1 : -1; Send(W_, Arc(W_, side > 0 ? Hi - 60 : Lo + 60, GY - W_.r, .6f, 230)); float x0 = Clamp(bead.cx + side * 400, Lo + 120, Hi - 120); V.facing = C.facing = -side; yield return Both(Move(V, CX(V, x0 + side * 96), GY - 90, 900), Arc(C, x0, GY - C.r, .55f, 120)); V.phys = false; fx.Text((x0 + V.x) / 2, GY - 300, "Slingshot!", Gold); V.wing = 1.5f; V.tele = .9f; V.pose = "lift"; Sfx("howl"); C.phys = false; C.pose = "hoist";
            tw.on = true; tw.m = null; tw.x = x0; tw.wide = .8f; for (float t = 0; t < .45f; t += F) { C.y += (GY - 240 - C.y) * .13f; C.sq = -.3f; tw.h = Max(20, GY - C.y - C.r + 14); if (Rnd() < .6f) fx.Spark(C.x + Rand(-30, 30), GY - Rand(0, 60), 1, Puff[2], 420, -1.57f, .1f); yield return null; }
            float a = Atan2(bead.cy - C.y, bead.cx - C.x); var p = Path(C.x, C.y, Cos(a), Sin(a), 3, C.r); WarnPath(p, C.r * 1.7f, .7f, .06f); C.tele = .7f; C.pose = "hoist"; Sfx("charge"); for (float t = 0; t < .7f; t += F) { C.sq = .3f + t * .7f; C.y += Sin(t * 50) * .6f; yield return null; } V.wing = 1.9f; V.pose = "flick"; tw.on = false; Sfx("throw", 1.3f); fx.Ring(C.x, C.y, 20, 130, .3f, Col[2]); p[0] = new Vector2(C.x, C.y); yield return Fly(C, p, 1250); V.wing = 0; V.phys = true; C.dizzy = V.dizzy = true; C.pose = V.pose = "woozy"; C.sq = 1; yield return .9f; yield return .4f; Loose_(); yield return .2f;
        }
        IEnumerator Eye()
        {   // Whirl spins in the eye of Vortice's twister and throws rollers out ahead of it
            Master V = V_, S = W_; V.busy = S.busy = true; focus = S; int dir = bead.cx > Lo + arena.w / 2 ? 1 : -1; float sx = dir > 0 ? Lo + 90 : Hi - 90; Send(C_, Arc(C_, dir > 0 ? Lo + 60 : Hi - 60, GY - C_.r, .6f, 230)); V.facing = S.facing = dir; const float H = 210; yield return Both(Move(V, sx, GY - 130, 1000), Arc(S, sx, GY - S.r, .6f, 140, true)); V.phys = S.phys = false; fx.Text(sx, GY - 290, "Eye of the storm!", Gold); Mark(sx, dir, .7f); V.tele = S.tele = .7f; V.pose = "twist"; Sfx("charge");
            for (float t = 0; t < .7f; t += F) { Spin(V, H * t / .7f); S.spinV = 10 + t * 30; V.spinV = 6 + t * 26; yield return null; } Sfx("howl"); float next = .62f; Fx.Warning q = null; S.outTo = .3f;
            for (int f = 0; f < 500; f++)
            {
                V.x += dir * 360 * F; if (V.x != CX(V, V.x)) { V.x = CX(V, V.x); break; } S.x = V.x; V.vx = S.vx = dir * 360; S.y = GY - S.r - 6 + Sin(f * .4f) * 3; V.y = GY - 130 + Sin(f * .3f) * 5; hits.Add(new Box(V.x - 30, GY - 180, 60, 180)); next -= F; float x0 = S.x + dir * 50; if (q == null && next <= .5f) q = WarnFloor(dir > 0 ? x0 : x0 - 300, 300, .5f, 26, Col[0]); if (q != null) q.box.x = dir > 0 ? x0 : x0 - 300;
                if (next <= 0) { next = .85f; q = null; Sfx("throw"); Top(x0, GY - 12, dir * 560, 0, new Opt { life = 2.4f }); } if (Rnd() < .5f) fx.Bits(V.x + Rand(-40, 40), GY - Rand(0, 200), 1, Puff[2], 260); yield return null;
            }
            if (q != null) q.dead = true; V.vx = S.vx = 0; for (int i = 0; i < 20; i++) { tw.h = H * (1 - i / 20f); yield return null; } tw.on = false; V.spinV = 0; S.spinV = 4; S.outTo = 0; S.phys = true; S.tuck = false; S.dizzy = V.dizzy = true; S.pose = V.pose = "woozy"; float y0 = V.y; float vx = V.x - dir * 96; for (float t = 0; t < .25f; t += 1 / 60f) { V.y = Lerp(y0, GY - V.r, t * 4); V.x = Lerp(V.x, vx, .15f); yield return null; } V.sq = .5f; yield return .85f; yield return .4f; Loose_(); yield return .2f;
        }

        // ================================================================= the puppets
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); } static float Ease(float v, float a, float b) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        void Show(Master m, string n, bool on) { var s = m.pic[n]; if (s.enabled != on) s.enabled = on; }
        float renderA, clock; public override void Render(float a, float dt) { renderA = a; base.Render(a, dt); }
        float Between() { float b0 = b.x, p0 = px; px = 0; b.x = 1; float a = Shown(renderA).x; px = p0; b.x = b0; return a; }
        protected override void Draw(float dt)
        {
            if (ms.Length == 0) return; clock += dt; float a = Between(); foreach (var m in ms) Puppet(m, a, dt); float X = Lerp(W_.px, W_.x, a);
            hoopF.enabled = hoopB.enabled = hoopT > 0; if (hoopT > 0) { float k = 1 - hoopT / .24f, s = .82f + .18f * Mathf.Sqrt(k), al = 1 - k * k; foreach (var h_ in new[] { hoopF, hoopB }) { h_.transform.position = U.W(X, GY - 52); h_.transform.localScale = new Vector3(s * .95f * ((int)(clock * 30) % 2 == 0 ? 1 : -1), s * 1.12f, 1); h_.color = Color.white.A(al); } }
            stanceA = Mathf.MoveTowards(stanceA, W_.stance > 0 ? 1 : 0, dt * 7); stance.enabled = stanceA > 0; if (stanceA > 0) { stance.transform.position = U.W(X, Lerp(W_.py, W_.y, a) - 46); stance.transform.localRotation = Quaternion.Euler(0, 0, clock * (W_.stance == 2 ? 200 : 40)); stance.transform.localScale = Vector3.one * (1.35f + (1 - stanceA) * .5f + .02f * Sin(clock * 10)); stance.color = (W_.stance == 2 ? Hot : Color.white).A(stanceA); }
            hole.enabled = holeT > 0; if (holeT > 0) { hole.transform.position = U.W(holeX, GY + 5); hole.transform.localScale = Vector3.one * Min(1, (1.7f - holeT) * 14); hole.color = Color.white.A(Mathf.Clamp01(holeT * 3)); }
            for (int i = 0; i < 9; i++) { bool on = tw.on && tw.h > i * 22; tw.f[i].enabled = tw.b[i].enabled = on; if (!on) continue; float k = i / 8f, tx = tw.m != null ? Lerp(tw.m.px, tw.m.x, a) : tw.x, wd = (24 + 42 * k) * tw.wide / 58, off = Sin(clock * 12 + i * .8f) * 7 * k; int fl = ((int)(clock * 14) + i) % 2 == 0 ? 1 : -1; foreach (var s in new[] { tw.f[i], tw.b[i] }) { s.transform.position = U.W(tx + off, GY - 8 - k * Max(0, tw.h - 12)); s.transform.localScale = new Vector3(wd * fl, wd * .95f, 1); s.transform.localRotation = Quaternion.Euler(0, 0, Sin(clock * 9 + i) * 5); } }
            for (int i = toys.Count - 1; i >= 0; i--) { var q = toys[i]; if (!q.r) { toys.RemoveAt(i); continue; } q.t += dt; if (q.kind == 0) { q.r.transform.localRotation = Quaternion.Euler(0, 0, Sin(q.t * 13) * 9); q.r.transform.localScale = new Vector3(q.s * ((int)(q.t * 16) % 2 == 0 ? 1 : -1), q.s * (1 + .04f * Sin(q.t * 40)), 1); } else if (q.kind == 1) q.r.transform.localRotation = Quaternion.Euler(0, 0, -q.t * 480); else { q.r.transform.localScale = new Vector3(q.s, q.s * (.8f + .3f * Sin(q.t * 24)), 1); q.r.transform.localRotation = Quaternion.Euler(0, 0, -Atan2(q.o.vy, q.o.vx) * Mathf.Rad2Deg); } }
            wakeMat.mainTextureOffset = new Vector2(clock * 1.5f, 0);
        }
        /// How a master stands. Units from the ground under him: -x ahead, +y up. Arms: where they point (0 ahead, 90 down, less than 0 up), how far they reach, how the hand turns. Feet: where, 0 being on the floor.
        class Pose { public float lean, hx, hy, nod, fan, tail, train; public Vector3 af, ab; public Vector2 ff, fb; public Pose(float lean, float hx, float hy, Vector3 af, Vector3 ab, Vector2 ff, Vector2 fb, float nod = 0, float fan = 0, float tail = 0, float train = 0) { this.lean = lean; this.hx = hx; this.hy = hy; this.af = af; this.ab = ab; this.ff = ff; this.fb = fb; this.nod = nod; this.fan = fan; this.tail = tail; this.train = train; } public void Ease(Pose t, float k) { void E(ref float v, float to) => v += (to - v) * k; E(ref lean, t.lean); E(ref hx, t.hx); E(ref hy, t.hy); E(ref nod, t.nod); E(ref fan, t.fan); E(ref tail, t.tail); E(ref train, t.train); af = Vector3.Lerp(af, t.af, k); ab = Vector3.Lerp(ab, t.ab, k); ff = Vector2.Lerp(ff, t.ff, k); fb = Vector2.Lerp(fb, t.fb, k); } }
        static Vector3 V3(float a, float b, float c = 0) => new Vector3(a, b, c); static Vector2 V2(float a, float b) => new Vector2(a, b);
        static readonly Dictionary<string, Pose>[] Stand = {
            new Dictionary<string, Pose> {   // the fencer: one point on the floor, whatever else he does
                { "", new Pose(-4, 0, 2.86f, V3(122, 2.2f, 10), V3(50, 2.15f, -10), V2(.55f, 1.0f), V2(-.03f, 0)) }, { "sleep", new Pose(5, 0, 2.8f, V3(66, 1.5f, 40), V3(58, 1.45f, -30), V2(.45f, 1.1f), V2(0, 0), 20) }, { "sit", new Pose(3, .25f, .95f, V3(52, 1.9f, 30), V3(44, 1.9f, 30), V2(-.75f, 0), V2(-1.05f, 0), 6) },
                { "bow", new Pose(44, .2f, 2.7f, V3(100, 2.1f), V3(88, 2.1f), V2(.4f, 0), V2(-.15f, 0), 14) }, { "guard", new Pose(-2, 0, 2.88f, V3(174, 2.42f, 0), V3(6, 2.42f, 0), V2(.6f, 1.25f), V2(0, 0)) }, { "step", new Pose(16, -.1f, 2.7f, V3(150, 2.2f), V3(20, 2.2f), V2(1.0f, .5f), V2(-.35f, 0)) },
                { "wind", new Pose(-20, .25f, 2.7f, V3(-132, 2.3f, -20), V3(8, 2.3f, 0), V2(1.0f, 0), V2(-.35f, .25f)) }, { "throw", new Pose(26, -.25f, 2.55f, V3(12, 2.42f, 0), V3(166, 2.2f, 0), V2(1.5f, .7f), V2(-.45f, 0), -6) },
                { "still", new Pose(0, 0, 2.88f, V3(40, 1.35f, -70), V3(34, 1.4f, -60), V2(.4f, 1.45f), V2(0, 0)) }, { "coil", new Pose(-16, .55f, 2.05f, V3(-150, 2.2f, 0), V3(26, 1.9f, 0), V2(1.25f, 0), V2(-.55f, 0), 4) }, { "lunge", new Pose(34, -.3f, 1.75f, V3(172, 2.4f, 0), V3(2, 2.44f, 0), V2(1.75f, 0), V2(-1.55f, 0), -10) },
                { "woozy", new Pose(22, 0, 2.45f, V3(98, 2.3f), V3(86, 2.3f), V2(.75f, 0), V2(-.6f, 0), 24) } },
            new Dictionary<string, Pose> {   // the wrestler: low, wide, knuckles near the boards
                { "", new Pose(12, .1f, 1.42f, V3(92, 1.95f, 6), V3(70, 1.9f, 6), V2(.75f, 0), V2(-.55f, 0)) }, { "sit", new Pose(6, .35f, .72f, V3(62, 1.7f, 10), V3(50, 1.7f, 10), V2(-.65f, 0), V2(-1.0f, 0)) }, { "bow", new Pose(46, .45f, 1.35f, V3(96, 1.9f), V3(84, 1.9f), V2(.7f, 0), V2(-.3f, 0), 10) },
                { "grin", new Pose(30, .35f, 1.0f, V3(168, 2.0f, 20), V3(150, 1.9f, 20), V2(1.05f, 0), V2(-.55f, 0), -14) }, { "wind", new Pose(-14, .3f, 1.3f, V3(-142, 1.9f, -20), V3(10, 2.0f, 0), V2(.85f, 0), V2(-.6f, 0)) }, { "flick", new Pose(22, -.05f, 1.3f, V3(6, 2.1f, 0), V3(120, 1.9f, 0), V2(1.0f, 0), V2(-.7f, 0), -6) },
                { "hop", new Pose(30, .2f, .95f, V3(100, 1.6f), V3(80, 1.6f), V2(.8f, 0), V2(-.6f, 0)) }, { "hoist", new Pose(-8, 0, 1.5f, V3(-162, 2.05f), V3(-16, 2.05f), V2(.85f, -.1f), V2(-.75f, 0)) }, { "woozy", new Pose(-16, .55f, .7f, V3(74, 2.0f, 10), V3(48, 1.9f, 10), V2(-.75f, .05f), V2(-1.15f, 0), 22) } },
            new Dictionary<string, Pose> {   // the dancer: a quill fan in either hand, and the train that says how he feels
                { "", new Pose(16, 0, 2.55f, V3(152, 2.0f), V3(26, 2.0f), V2(.55f, 0), V2(-.1f, 0), 0, 15, -112, 9) }, { "sit", new Pose(-4, .3f, .8f, V3(20, 1.35f, -60), V3(60, 1.6f, 0), V2(-.8f, 0), V2(-1.15f, 0), 0, 17, -98, 5) }, { "bow", new Pose(48, .4f, 2.4f, V3(168, 2.0f), V3(40, 1.9f), V2(.9f, 0), V2(-.35f, 0), 10, 12, -84, 13) },
                { "gust", new Pose(24, .1f, 2.4f, V3(18, 2.0f), V3(-8, 2.05f), V2(1.0f, 0), V2(-.3f, 0), 0, 20, -66, 15) }, { "twist", new Pose(0, 0, 2.6f, V3(176, 2.05f), V3(4, 2.05f), V2(.35f, .9f), V2(0, 0), 0, 17, -92, 13) }, { "raise", new Pose(-16, .15f, 2.5f, V3(-104, 2.05f), V3(-66, 2.05f), V2(.6f, 0), V2(-.3f, .3f), 4, 22, -6, 23) },
                { "flick", new Pose(30, -.15f, 2.3f, V3(24, 2.06f), V3(8, 2.06f), V2(1.4f, .3f), V2(-.3f, 0), -6, 24, -34, 19) }, { "stoop", new Pose(84, 0, 1.7f, V3(176, 2.05f), V3(168, 2.05f), V2(1.6f, 2.6f), V2(1.4f, 2.9f), -46, 5, -40, 4) }, { "lift", new Pose(-6, .1f, 2.5f, V3(-46, 2.05f), V3(-72, 2.05f), V2(.7f, 0), V2(-.2f, 0), -4, 22, -52, 17) },
                { "woozy", new Pose(24, .1f, 2.15f, V3(100, 2.0f), V3(84, 1.9f), V2(.7f, 0), V2(-.5f, 0), 26, 5, -118, 3) } } };
        static readonly float[][] Bones = { new[] { 1.2f, 1.25f, 1.28f, 1.12f, .5f }, new[] { 1.1f, 1.05f, .78f, .72f, .24f }, new[] { 1.05f, 1.05f, 1.3f, 1.3f, .13f } };   // upper arm, forearm, thigh, shin, ankle off the floor
        static readonly Vector2[] SFar = { V2(-.52f, 1.36f), V2(-1.0f, 1.62f), V2(-.24f, 1.02f) }, SNear = { V2(.46f, 1.46f), V2(.5f, 1.76f), V2(.14f, 1.0f) }, Nape = { V2(-.06f, 1.7f), V2(-.98f, 1.9f), V2(-.08f, 1.08f) };
        static Vector2 Dir(float a) => new Vector2(-Cos(a * Mathf.Deg2Rad), -Sin(a * Mathf.Deg2Rad)); static float Ang(Vector2 d) => Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg;
        bool Up(Master m) => mode != "dormant" && !m.dizzy; float Aloft(Master m) => m.k == 2 ? Mathf.Clamp01((GY - m.r - m.y) / 50) : 0;
        /// Where the hips are, above the point the script calls his foot. In the air the dancer hangs from his fans instead of standing.
        Vector2 Hips(Master m) { var p = m.at; float a = Aloft(m); return V2(p.hx, Lerp(p.hy, 1.35f, a) + m.bob); } Vector2 On(Master m, Vector2 v) => Hips(m) + Rot(v, m.at.lean);
        Vector2 Sim(Master m, Vector2 v) { if (m.roof) v.y = 2 * m.r / 32 - v.y; return new Vector2(m.x - m.facing * v.x * 32, m.y + m.r - v.y * 32); } static Box Sq(Vector2 c, float w, float h) => new Box(c.x - w / 2, c.y - h / 2, w, h);
        IEnumerable<Box> Trunk(Master m)
        {
            if (m.curl > .5f || m.dash) { yield return m.Box; yield break; } if (mode == "dormant" && m.k > 0) yield break;
            if (m.k == 0) { yield return Sq(Sim(m, On(m, V2(0, .3f))), 32, 40); yield return Sq(Sim(m, On(m, V2(0, 1.2f))), 54, 34); yield return Sq(Sim(m, On(m, V2(-.1f, 2.3f))), 30, 38); }
            else if (m.k == 1) { yield return Sq(Sim(m, On(m, V2(0, .3f))), 50, 36); yield return Sq(Sim(m, On(m, V2(-.1f, 1.4f))), 74, 46); yield return Sq(Sim(m, On(m, V2(-1.05f, 2.35f))), 38, 38); }
            else { yield return Sq(Sim(m, On(m, V2(0, .2f))), 26, 34); yield return Sq(Sim(m, On(m, V2(-.05f, 1.0f))), 30, 30); yield return Sq(Sim(m, On(m, V2(.1f, 1.8f))), 20, 32); yield return Sq(Sim(m, On(m, V2(-.3f, 2.6f))), 36, 26); }
        }
        IEnumerable<Box> Legs(Master m) { if (m.curl > .5f || m.dash || mode == "dormant" && m.k > 0) yield break; var h = Hips(m); float w = m.k == 1 ? 50 : 26; if (Aloft(m) < .5f && h.y > .9f) for (int i = 0; i < 2; i++) yield return Sq(Sim(m, V2(h.x * .6f, h.y * (.25f + i * .5f) - .1f)), w, h.y * 16); }
        /// Trunk, head and legs can all be struck; only trunk and head, or the whole of a rolling ball, do harm. Fans, trains and moustaches are nothing.
        protected override int Most => 6;
        protected override IEnumerable<Box> Shape() { foreach (var m in ms) if (m.active) { foreach (var q in Trunk(m)) yield return q; foreach (var q in Legs(m)) yield return q; } }
        public override IEnumerable<Box> HitBoxes() { if (mode == "fight" && !stunned) foreach (var m in ms) if (m.active && !m.dizzy) foreach (var q in Trunk(m)) yield return new Box(q.x + 4, q.y + 4, q.w - 8, q.h - 8); foreach (var q in hits) yield return q; }

        void Put(Master m, string n, Vector2 p, float r, float kx = 1, float ky = 1) { var t = m.part[n]; t.localPosition = p; t.localRotation = Quaternion.Euler(0, 0, r); t.localScale = new Vector3(kx, ky, 1); }
        Vector2 Two(Master m, string a, string b, Vector2 s, Vector2 w, float la, float lb, int bend, out float end) { var d = w - s; float q = Clamp(d.magnitude, Abs(la - lb) + .2f, la + lb - .01f), be = Ang(d), A = Mathf.Acos(Clamp((la * la + q * q - lb * lb) / (2 * la * q), -1, 1)) * Mathf.Rad2Deg; var el = s + Dir(be + A * bend) * la; var e = s + Dir(be) * q; end = Ang(e - el); Put(m, a, s, be + A * bend - 90); Put(m, b, el, end - 90); return e; }
        void Limbs(Master m, string far, Vector2 sh, Vector3 arm, Vector2 hip, Vector2 foot, float T)
        {
            var L = Bones[m.k]; var h = sh + Dir(arm.x) * arm.y; h.y = Max(h.y, m.k == 1 ? .95f : .7f); var e = Two(m, "upper" + far, "fore" + far, sh, h, L[0], L[1], 1, out float fa); float turn = Lerp(fa, arm.x, .5f) + arm.z; Put(m, "hand" + far, e, turn - 90); if (m.k == 2) { float hang = Mathf.DeltaAngle(0, fa - 90); Put(m, "cuff" + far, e + Dir(fa) * -.85f, hang * .45f + Sin(T * 2 + sh.x) * 3 - m.vx * m.facing * -.04f); } if (far == "") m.h1 = e + Dir(turn) * .3f; else m.h2 = e + Dir(turn) * .3f;
            float a = Aloft(m); var f = foot + V2(0, L[4]); if (a > 0) f = Vector2.Lerp(f, hip + (far == "" ? V2(1.35f, -1.75f) : V2(1.0f, -2.25f)) + V2(Sin(T * 2.4f + (far == "" ? 1 : 0)) * .12f, 0), a); var k = Two(m, "thigh" + far, "shin" + far, hip, f, L[2], L[3], -1, out float sa); Put(m, "foot" + far, k, m.k == 0 ? (foot.y > .2f ? sa - 90 : 0) : Lerp(foot.y > .2f ? 30 : 0, 62, a));
        }
        string Now(Master m)
        {
            var d = Stand[m.k]; if (mode == "dying" || m.bow > .35f) return "bow"; if (!m.active && m.depth > .6f) return "sit"; if (mode == "dormant") return m.k == 0 ? "sleep" : "sit"; if (m.dizzy) return "woozy"; return d.ContainsKey(m.pose) ? m.pose : "";
        }
        void Puppet(Master m, float a, float dt)
        {
            float X = Lerp(m.px, m.x, a), Y = Lerp(m.py, m.y, a), T = clock + m.seed, R = m.r / 32, back = Ease(m.depth, 0, 1), S = Lerp(1, .8f, back); bool bench = !m.active, asleep = mode == "dormant", fight = mode == "fight"; string pose = Now(m); var to = Stand[m.k][pose]; m.at.Ease(to, U.Damp(pose is "throw" or "flick" or "lunge" or "guard" or "stoop" ? 26 : 12, dt)); m.curl = Mathf.MoveTowards(m.curl, m.tuck ? 1 : 0, dt * 11); bool ball = m.curl > .5f; m.tilt += (m.tiltTo - m.tilt) * U.Damp(16, dt); m.sqShown += (m.sq - m.sqShown) * U.Damp(38, dt); m.wingShown += (m.wing - m.wingShown) * U.Damp(14, dt); m.outNow += (m.outTo - m.outNow) * U.Damp(m.outTo > .9f ? 40 : 14, dt); float spin = Ease(Abs(m.spinV), 13, 25), sq = m.sqShown * (ball ? 1 : .45f);
            float shx = 1 + sq * .35f, shy = 1 - sq * .3f; m.turn = Mathf.MoveTowards(m.turn, -m.facing, dt * 12); float fl = Abs(m.turn) < .2f ? .2f * (m.turn < 0 ? -1 : 1) : m.turn; if (!ball && (m.k == 2 && m.pose == "twist" || m.k == 0 && spin > .05f && !m.dizzy)) { fl = Cos(clock * Max(12, m.spinV) * .8f); if (Abs(fl) < .22f) fl = fl < 0 ? -.22f : .22f; } float sgn = fl < 0 ? -1 : 1;
            m.node.position = U.W(X + (m.tele > 0 && !m.dash ? Sin(clock * 70) * 1.6f : 0) + (mode == "dying" ? Rand(-1.5f, 1.5f) : 0), Y + m.r - back * 14); int layer = m.depth > .5f ? Art.Prop - 1 : Art.Actor + 2 + m.k * 2; if (m.group.sortingOrder != layer) { m.group.sortingOrder = layer; SortingGroup.UpdateAllSortingGroups(); }
            float z = ball ? (m.tilt + (m.pose == "stuck" ? Sin(T * 9) * 6 : 0)) * -m.facing : 0, mid = ball && m.k > 0 ? R : 0; var c = Rot(new Vector2(0, mid), z); m.flip.localPosition = new Vector3(-c.x * S, (mid - c.y) * S + (m.roof ? 2 * R : 0), 0); m.flip.localRotation = Quaternion.Euler(0, 0, z); m.flip.localScale = new Vector3(fl * shx * S, shy * S * (m.roof ? -1 : 1), 1);
            var tint = Color.Lerp(Color.white, Shade, back * .8f); m.rig.Pose(0); m.rig.Paint(m.flash > 0 ? Art.Flash : null); m.rig.Tint(tint); var dim = tint * new Color(.66f, .62f, .78f, 1); foreach (var n in new[] { "upper", "fore", "hand", "thigh", "shin", "foot", "cuff", "quill", "quill2", "quill3", "quill4" }) if (m.pic.TryGetValue(n, out var s)) s.color = dim; if (m.pic.TryGetValue("knot", out var kn)) kn.color = tint;
            foreach (var kv in m.pic) kv.Value.enabled = (kv.Key is "ball" or "blur" or "shade") == ball && kv.Key != "aura"; bool wild = phase > 3 && m.active && fight; m.pic["aura"].enabled = wild; bool shut = asleep || bench || m.bow > .35f || m.dizzy || mode == "dying" || m.stance == 1, worn = phase > m.k + 1;
            if (ball)
            {
                if (m.k == 0) { float k = 88 / 32f / 3.3f; Put(m, "ball", Vector2.zero, 0, k, k); Put(m, "blur", Vector2.zero, 0, (int)(clock * 18) % 2 == 0 ? k : -k, k); m.pic["blur"].color = tint.A(Mathf.Clamp01(Abs(m.spinV) / 20) * .92f); }
                else { float r = -Lerp(m.proll, m.roll, a) * Mathf.Rad2Deg * sgn, k = m.k == 1 ? .985f : .92f; if (m.k == 2) r = -clock * 500; float pop = Mathf.Clamp01((m.curl - .5f) * 2) * .25f + .75f; Put(m, "ball", V2(0, R), r, k * pop, k * pop); if (m.k == 1) Put(m, "shade", V2(0, R), 0, k * pop, k * pop); }
                Put(m, "aura", V2(0, R), -clock * 70, .85f, .85f); m.pic["aura"].color = Color.white.A(.75f); m.h1 = V2(-.6f, R); m.h2 = V2(.6f, R); m.waist = V2(.4f, R); m.top = V2(0, 2 * R);
            }
            else Figure(m, T, dt, shut, worn, sgn);
            for (int j = 0; j < 2; j++) Tail(m, j, T, dt, X, Y + m.r, S, tint); m.wake.positionCount = m.path.Count < 2 ? 0 : m.path.Count; for (int i = 0; i < m.wake.positionCount; i++) m.wake.SetPosition(i, m.path[i]);
            var crown = m.flip.TransformPoint(m.top); for (int j = 0; j < 3; j++) { var s = m.stars[j]; s.enabled = m.dizzy && m.active; if (!s.enabled) continue; float t = clock * 5 + j * TAU / 3; s.transform.position = crown + new Vector3(Cos(t) * .95f, -Sin(t) * .22f); s.transform.localRotation = Quaternion.Euler(0, 0, clock * 160); s.transform.localScale = Vector3.one * (.95f + .15f * Sin(t)); s.sortingOrder = Art.Actor + (Sin(t) > 0 ? 9 : 1); }
        }
        void Figure(Master m, float T, float dt, bool shut, bool worn, float sgn)
        {
            var p = m.at; float air = Aloft(m), calm = Up(m) && m.active ? 1 : .5f, br = Sin(T * (m.k == 1 ? 2.6f : 2f)); m.bob = br * .03f * calm - m.curl * .9f + (m.k == 1 && m.active && !m.busy && m.grounded && m.bow <= 0 && mode == "fight" ? Abs(Sin(T * 6)) * .14f : 0); float walk = m.active && m.grounded && !m.busy ? Mathf.Clamp01(Abs(m.vx) / 90) : 0;
            float lean = p.lean + m.tilt * .5f + br * .8f + (m.dizzy ? Sin(T * 5) * 7 : 0) + Clamp(-m.vx * -m.facing * .02f, -10, 10); var hip = Hips(m); Vector2 At(float x, float y) => hip + Rot(V2(x, y), lean); var sf = SNear[m.k]; var sb = SFar[m.k]; var np = Nape[m.k];
            // the fencer hops on his point; the others step
            float ph = T * (m.k == 1 ? 12 : 9); Vector2 ff = p.ff, fb = p.fb; if (walk > 0) { if (m.k == 0) { float hop = Abs(Sin(T * 9)) * .3f * walk; hip.y += hop; fb.y += hop; ff.y += hop; } else { ff += V2(Sin(ph) * .4f, Max(0, Cos(ph)) * .35f) * walk; fb += V2(-Sin(ph) * .4f, Max(0, -Cos(ph)) * .35f) * walk; } }
            bool beats = m.k == 2 && !m.dizzy && m.bow < .3f && mode != "dormant"; float flap = !beats ? 0 : m.pose == "gust" ? Sin(clock * (m.wing > 1.2f ? 24 : 9)) * 22 : m.pose == "lift" ? Sin(clock * 20) * 16 : m.pose == "" ? Sin(T * 5) * (m.active ? 20 * air + 3 : 6) : 0; Vector3 af = p.af + V3(flap, 0), ab = p.ab + V3(m.pose == "" ? -flap : flap * .8f, 0); if (m.k == 0 && m.active) { af.x += br * 3; ab.x -= br * 3; }
            Limbs(m, "", At(sb.x, sb.y), ab, hip + V2(-.14f, -.05f), fb, T); Limbs(m, "2", At(sf.x, sf.y), af, hip + V2(m.k == 1 ? .3f : .14f, -.05f), ff, T); Put(m, "torso", hip, lean, 1 - br * .008f, 1 + br * .012f); m.waist = At(m.k == 1 ? .62f : .32f, -.05f); var nape = At(np.x, np.y); float hd = lean * (m.k == 2 ? .28f : .42f) + p.nod + br * 1.2f + (m.dizzy ? Sin(T * 5 + 1) * 8 : 0); m.top = nape + Rot(V2(-.1f, m.k == 2 ? 2.2f : m.k == 1 ? 1.3f : 1.6f), hd);
            foreach (var n in new[] { "head", "shut", m.k == 1 ? "eyes" : "glare" }) Put(m, n, nape, hd); Show(m, "shut", shut); Show(m, m.k == 1 ? "eyes" : "glare", !shut); m.pic["aura"].color = Color.white.A(m.dizzy ? .2f : .55f); Put(m, "aura", At(0, m.k == 1 ? 1.3f : 1.1f), -clock * 70 * sgn);
            float rush = Clamp(m.vx * m.facing * .05f, -25, 45), fury = m.tele > 0 ? 1 : 0;
            if (m.k == 0)
            {
                float fling = Max(Ease(Abs(m.spinV), 13, 25), m.outNow * .6f); Put(m, "skirt", hip, lean * .35f + rush * .3f + Sin(T * 1.6f) * 1.5f, 1 + fling * .42f, 1 - fling * .3f); Put(m, "vest", hip, lean, 1 + br * .01f, 1); Put(m, "crack", hip, lean); Show(m, "crack", worn);
                float sw = Sin(T * 1.7f) * 4 + rush; Put(m, "tash", nape + Rot(V2(-.42f, .28f), hd), hd * .4f - 8 + sw - fling * 50); Put(m, "tash2", nape + Rot(V2(-.26f, .24f), hd), hd * .4f + 12 + sw + fling * 40, 1.05f, 1.05f); Put(m, "brow", nape + Rot(V2(-.42f, .66f), hd), hd - 160 + fury * 10 + sw * .3f, .8f, -.8f); Put(m, "brow2", nape + Rot(V2(-.14f, .66f), hd), hd + 4 - fury * 12 + sw * .4f, 1, 1);
            }
            else if (m.k == 1) { Put(m, "tear", hip, lean); Show(m, "tear", worn); bool glad = !m.dizzy && !shut && (m.pose is "grin" or "flick" or "wind" or "hoist" || !m.busy); Put(m, "grin", nape, hd); Put(m, "set", nape, hd); Show(m, "grin", glad); Show(m, "set", !glad); }
            else
            {
                Put(m, "fray", hip, lean); Show(m, "fray", worn); Put(m, "skirt", hip, lean * .5f - 6 + Sin(T * 2) * 3 + rush * .3f + air * 34); float spread = p.fan * (1 + fury * .1f);
                for (int i = 0; i < 8; i++) Put(m, "quill" + (i == 0 ? "" : (i + 1).ToString()), i < 4 ? m.h1 : m.h2, (i < 4 ? ab.x : af.x) + 90 + (i % 4 - 1.5f) * spread, i < 4 ? .92f : 1, i < 4 ? .92f : 1);
                float wg = m.wingShown; for (int i = 0; i < 7; i++) { string n = "plume" + (i == 0 ? "" : (i + 1).ToString()); float o = i - 3, ang = p.tail + o * (p.train + wg * 1.5f) + Sin(T * 1.8f - i * .5f) * 2.5f + (m.pose == "" ? air * -14 : 0) + lean * .3f; var root = At(.16f, .12f); float len = 3.1f * (1 - Abs(o) * .035f); if (air < .5f && !m.roof) for (int g_ = 0; g_ < 12 && root.y + Mathf.Cos(ang * Mathf.Deg2Rad) * len < .08f; g_++) ang += ang < 0 ? 6 : -6; Put(m, n, root, ang, 1 - Abs(o) * .035f, 1 - Abs(o) * .035f); }
                for (int i = 0; i < 5; i++) Put(m, "crest" + (i == 0 ? "" : (i + 1).ToString()), nape + Rot(V2(-.12f + i * .035f, 1.7f), hd), hd + 14 - i * (17 + wg * 5 + fury * 4 - (m.dizzy ? 9 : 0)) - (m.dizzy ? 40 : 0) - (m.dash ? 50 : 0) + Sin(T * 3.2f - i * .5f) * 4);
            }
            if (m.part.ContainsKey("knot")) Put(m, "knot", m.waist, lean - 24, .9f, .9f);
        }
        void Tail(Master m, int j, float T, float dt, float X, float foot, float S, Color tint)
        {
            var s = m.sash[j]; bool top = m.k == 0; int side = j == 0 ? -1 : 1; float len = (top ? Lerp(1.3f, 1.75f, m.outNow) : m.k == 1 ? 1.55f + j * .25f : 1.9f + j * .3f) * S; var at = m.flip.TransformPoint(top ? j == 0 ? m.h1 : m.h2 : m.waist); float floor = U.W(0, GY).y + .06f; int ord = m.depth > .5f ? Art.Prop - 2 : Art.Actor + 1 + m.k * 2; Vector2 pull = top ? new Vector2(0, -15) : new Vector2(m.facing * -5 + (m.k == 2 ? Sin(T * 5 + j) * 2 : 0), -11 + Sin(T * 6 + j * 2) * 3); if (tw.on && m == tw.m) pull = new Vector2(Cos(clock * 20 + j * 2) * 16, 3);
            if (dt > .1f || !s.made || (s.p[0] - at).sqrMagnitude > 25) { s.made = true; for (int i = 0; i < 9; i++) s.p[i] = at + Vector3.down * len * i / 8; } s.p[0] = at; for (int i = 1; i < 9; i++) { var q = s.p[i] + (Vector3)pull * dt; var d = q - s.p[i - 1]; if (d.sqrMagnitude < 1e-6f) d = Vector3.down; q = s.p[i - 1] + d.normalized * (len / 8); if (q.y < floor) q.y = floor; q.z = 0; s.p[i] = q; }
            if (top && m.outNow > .12f)
            {   // the weights fly: out along a flat hoop, behind him and in front by turns
                float t = clock * 21 + j * PI, o = Ease(m.outNow, .1f, .4f), reach = 108 * Lerp(.62f, 1, Ease(m.outNow, .42f, 1)); var end = U.W(X + Cos(t) * reach, foot - 50 + Sin(t) * 24); for (int i = 1; i < 9; i++) { float u = i / 8f, tl = t - (1 - u) * .5f; var q = Vector3.Lerp(at, U.W(X + Cos(tl) * reach, foot - 50 + Sin(tl) * 24), u); if (i == 8) q = end; s.p[i] = Vector3.Lerp(s.p[i], q, o); } ord = Sin(t) > 0 ? Art.Actor + 7 : Art.Actor + 1;
            }
            s.l.SetPositions(s.p); s.l.sortingOrder = ord; s.l.startColor = s.l.endColor = tint; s.l.widthMultiplier = (top ? .34f : .42f) * S; if (top) { var e = s.p[8] - s.p[7]; s.plumb.transform.position = s.p[8]; s.plumb.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg + 90); s.plumb.transform.localScale = Vector3.one * .9f * S; s.plumb.sortingOrder = ord; s.plumb.color = tint; }
        }
    }
}
