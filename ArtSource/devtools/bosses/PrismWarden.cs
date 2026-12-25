using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Keeper of the Many Lights: a knight of jet glass with a lighthouse lens for a face, seen first only in the mirrors.
    /// Alone it is white: it goes in at one glass and out at another, runs up the walls and hangs under a road made of its own light.
    /// Hurt, it splits: four glass knights, one colour each, who fight as a team and turn a wheel of light round the inside of the room.
    /// At the end it is white again, and the colours follow it, each repeating what it did a beat later.
    [BossId("prismwarden")]
    public class PrismWarden : Boss
    {
        const string A = "boss/prismwarden."; static readonly Color Rose = Palette.Css("#ff8fc4"), Sun = Palette.Css("#ffd874"), Mint = Palette.Css("#9ff0d6"), Sky = Palette.Css("#9ccbff"), Pale = Palette.Css("#fbeefc"), Jet = Palette.Css("#33235a"); static readonly Color[] Spec = { Rose, Sun, Mint, Sky }, Glaze = { Palette.Css("#ff86bd"), Palette.Css("#ffcf5e"), Palette.Css("#7feac8"), Palette.Css("#86bdff") }; static Color Hue() => Spec[UnityEngine.Random.Range(0, 4)];
        class Mirror { public float x, y, glow, from, t = 9; public bool high, gone; public SpriteRenderer pic, gleam; public float Y => t >= .6f ? y : Mathf.Lerp(from, y, 1 - (1 - t / .6f) * (1 - t / .6f)); }
        class Prism { public float x, cy, r = 24, grow, t, life = 15, lit, flash, seed; public int hp = 3; public bool dead; public SpriteRenderer pic, chip, halo; }
        class Ray { public List<Vector4> segs = new List<Vector4>(); public float w = 20, t, gone = -1; public bool on, soft; public int order = 9; public Color tint = Color.white; public Func<List<Vector4>> calc; public readonly List<Fx.LineWarning> chalk = new List<Fx.LineWarning>(); public readonly List<LineRenderer> l = new List<LineRenderer>(); public readonly List<SpriteRenderer> stars = new List<SpriteRenderer>(); }
        class Mark { public string kind; public float x, y, age, life, form; public SpriteRenderer pic; }
        readonly List<Mirror> mirrors = new List<Mirror>(); readonly List<Prism> prisms = new List<Prism>(); readonly List<Ray> rays = new List<Ray>(); readonly List<Mark> marks = new List<Mark>(); readonly List<(float t, Action fn)> timers = new List<(float, Action)>(); readonly List<SpriteRenderer> shelves = new List<SpriteRenderer>();
        /// One knight: the white one (which is the boss itself) or one of its four colours. Position is the middle of the body.
        class Body
        {
            readonly PrismWarden o; public readonly bool white; public readonly int hue; public Pose p = Pose.Rest, to = Pose.Rest; public Puppet me; public Swoosh trail; public UnityEngine.Rendering.Universal.Light2D lamp; public SpriteMask pane; public float a, flash, flow, fall, ox, oy, turn, small = 1; public bool stuck, floats; public Color tint = Color.white; float X, Y, Feet; int F = -1; readonly Stack<IEnumerator> co = new Stack<IEnumerator>(); float wait;
            public Body(PrismWarden o, int hue) { this.o = o; this.hue = hue; white = hue < 0; }
            public float x { get => white ? o.cx : X; set { if (white) o.x = value - o.w / 2; else X = value; } } public float y { get => white ? o.cy : Y; set { if (white) o.y = value - o.h / 2; else Y = value; } } public float feet { get => white ? o.feet : Feet; set { if (white) o.feet = value; else Feet = value; } } public int f { get => white ? o.facing : F; set { if (white) o.facing = value; else F = value; } }
            public bool Here => a > .5f; public bool Busy => co.Count > 0; public Ray ray; public void Run(IEnumerator s) { co.Clear(); wait = 0; o.Off(ray); ray = null; if (s != null) co.Push(s); }
            /// A point of the puppet (its own units, foot at 0,0, facing left) in the room.
            public Vector2 At(Vector2 v) { float vx = (f < 0 ? 1 : -1) * v.x, vy = v.y - 2.75f, r = feet * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(x + (vx * c - vy * s) * 32, y - (vx * s + vy * c) * 32); }
            public Vector2 Lens => At(Puppet.LensAt(p)); public Vector2 Tip => At(Puppet.TipAt(p));
            public Box Rect { get { float d = p.Drop * 32, L = 180 - d; int s = Mathf.RoundToInt(Mathf.Repeat(feet, 360) / 90) % 4; return s == 0 ? new Box(x - 33, y + 88 - L, 66, L) : s == 2 ? new Box(x - 33, y - 88, 66, L) : s == 1 ? new Box(x + 88 - L, y - 33, L, 66) : new Box(x - 88, y - 33, L, 66); } }
            public void Look(float tx, float ty) { int s = Mathf.RoundToInt(Mathf.Repeat(feet, 360) / 90) % 4; float d = s == 0 ? tx - x : s == 2 ? x - tx : s == 1 ? y - ty : ty - y; if (Mathf.Abs(d) > 6) f = d > 0 ? 1 : -1; }
            public void Settle() { to.sword = .9f; to.crouch = to.lean = to.arm = to.open = to.kneel = to.air = 0; to.lens = white ? o.Rest : .5f; to.fan = .8f; stuck = false; }
            public void Think(float dt)
            {
                if (wait > 0) wait -= dt; else for (int guard = 0; guard < 60 && co.Count > 0; guard++) { var top = co.Peek(); bool more = top.MoveNext(); if (co.Count == 0 || co.Peek() != top) break; if (!more) { co.Pop(); continue; } if (top.Current is IEnumerator sub) { co.Push(sub); continue; } if (top.Current is float t) wait += t / o.speedMul; break; }
                float k = U.Damp(12, dt); void E(ref float v, float t, float r = 0) => v += (t - v) * (r > 0 ? U.Damp(r, dt) : k); flash -= dt; var was = p; E(ref p.sword, to.sword, to.sword < was.sword && was.sword - to.sword > .3f || to.sword - was.sword > 1.5f ? 34 : 17); E(ref p.crouch, to.crouch); E(ref p.lean, to.lean); E(ref p.arm, to.arm); E(ref p.lens, to.lens); E(ref p.open, to.open); E(ref p.kneel, to.kneel); E(ref p.air, to.air); E(ref p.fan, to.fan, 9);
                float vx = x - ox, vy = y - oy, r = feet * Mathf.Deg2Rad, along = vx * Mathf.Cos(r) - vy * Mathf.Sin(r); if (Mathf.Abs(vx) + Mathf.Abs(vy) > 120) along = vx = vy = 0; ox = x; oy = y; E(ref flow, Mathf.Clamp(along * f * 7, -50, 70), 7); E(ref fall, feet == 0 ? Mathf.Clamp(vy * 9, -20, 120) : 0, 9); p.floor = feet == 0 ? (y + 88 - o.GY) / 32 : 0; p.ph += Mathf.Abs(along) * .034f; E(ref p.run, floats || p.air > .5f || p.kneel > .5f ? 0 : Mathf.Clamp01((Mathf.Abs(along) - 1.5f) / 5), 14);
                if (Here && trail != null && !o.inMirror) trail.Add(was.sword, p, At, dt); else trail?.Fade();
            }
        }
        Body W; readonly Body[] four = new Body[4]; Body lead; ref Pose p => ref W.p; ref Pose to => ref W.to; float gemA, gemT, star, starTo; Vector2? gem; readonly SpriteRenderer gemPic, starPic; readonly LineRenderer gemLine; readonly Material silk; bool guarded, split; int beat; readonly List<Shelf> glassy = new List<Shelf>(); class Shelf { public int tx, ty; public SpriteRenderer pic; public float t; }

        public PrismWarden(Game g, Marker m) : base(g, m, new BossCfg { id = "prismwarden", music = "boss_prismwarden", w = 96, h = 176, glints = 280, introTime = 1.9f, staged = true, meet = 7.6f, noPhysics = true, phases = new[] { .72f, .36f }, stagger = 60, staggerWindow = 2.4f, staggerTime = 1.5f, warn = new Color(1, .84f, .96f) })
        {
            if (dead) return; speedMul *= 1.2f; foreach (var q in room.markers) if (q.kind == "gate") { float X = q.tx * 32; if (X < cx && X + 32 > L0) arena = new Box(X + 32, arena.y, L1 - X - 32, arena.h); else if (X > cx && X < L1) arena = new Box(L0, arena.y, X - L0, arena.h); }   // the fight is between the gates
            x = Mid - w / 2; px = x; trigger = new Box(Mid - 330, arena.y, 660, arena.h); Hang(L0 + 74, GY, false); Hang(L1 - 74, GY, false); Hang(L0 + arena.w * .28f, HighY, true); Hang(L0 + arena.w * .72f, HighY, true);
            silk = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/prismwarden.beam") }; gemPic = Art.Put(g.actors, A + "pendant", Art.Actor + 7); gemLine = Art.Thread(g.actors, .06f, Art.Actor + 6, Rose); gemPic.enabled = gemLine.enabled = false; starPic = Art.Put(g.actors, A + "burst", Art.Actor + 12, default, 1, 0, false); starPic.enabled = false;
            W = lead = new Body(this, -1); if (rig != null) { W.me = new Puppet(rig); W.lamp = Art.Lamp(tr, Palette.Css("#ffd9e8"), .5f, 6, new Vector2(0, 5.5f)); } W.trail = new Swoosh(g.actors, silk); W.p.lens = W.to.lens = 0; W.ox = W.x; W.oy = W.y;
            for (int i = 0; i < 4; i++)
            {   // before the fight the four are only what the mirrors show
                var b = four[i] = new Body(this, i) { tint = Glaze[i] }; string r = "boss/prismwarden_g"; if (!Rig.Exists(r)) r = "boss/prismwarden"; b.me = new Puppet(new Rig(g.actors, r, Art.Actor - 1), r + "."); b.trail = new Swoosh(g.actors, silk); b.lamp = Art.Lamp(b.me.r.root, Spec[i], .7f, 6, new Vector2(0, 4)); b.pane = Kit.Node("pane", b.me.r.root).gameObject.AddComponent<SpriteMask>(); b.pane.sprite = Art.Get(A + "gleam"); b.pane.alphaCutoff = .1f; b.p.lens = b.to.lens = 0; b.p.sword = b.to.sword = 1.4f; b.p.fan = b.to.fan = .2f;
                Glass(b, true);
            }
            inMirror = true;
        }
        void Hang(float X, float Y, bool high) { var q = new Mirror { x = X, y = Y, high = high }; q.pic = Art.Put(g.actors, A + (high ? "mirrorh" : "mirror"), Art.Prop, U.W(X, Y)); q.gleam = Art.Put(g.actors, A + "gleam", Art.Prop + 1, U.W(X, high ? Y : Y - 112), 1, 0, false); q.gleam.transform.localScale = PaneSize(q); mirrors.Add(q); } static Vector3 PaneSize(Mirror q) => q.high ? new Vector3(.85f, .86f, 1) : new Vector3(1.06f, 1.38f, 1);
        void Glass(Body b, bool on) { foreach (var s in b.me.r.root.GetComponentsInChildren<SpriteRenderer>(true)) s.maskInteraction = on ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None; b.pane.enabled = on; var sg = b.me.r.root.GetComponent<UnityEngine.Rendering.SortingGroup>(); if (sg) sg.sortingOrder = on ? Art.Prop + 1 : Art.Actor - 1; }
        bool inMirror;
        public override void Gone() { foreach (var q in mirrors) { Kill(q.pic); Kill(q.gleam); } foreach (var q in prisms) Drop(q); foreach (var b in rays) Drop(b); foreach (var k in marks) Kill(k.pic); foreach (var s in glassy) Kill(s.pic); W?.trail?.Kill(); foreach (var b in four) if (b != null) { b.trail?.Kill(); b.me?.Kill(); } Kill(gemPic); Kill(starPic); Kill(aura); if (gemLine) Kit.Kill(gemLine.gameObject); }
        static void Kill(SpriteRenderer s) { if (s) Kit.Kill(s.gameObject); } static void Drop(Prism q) { Kill(q.pic); Kill(q.chip); Kill(q.halo); } static void Drop(Ray b) { foreach (var l in b.l) if (l) Kit.Kill(l.gameObject); foreach (var s in b.stars) Kill(s); foreach (var c in b.chalk) c.dead = true; }

        // ================================================================= measures
        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float Mid => arena.cx; float F => speedMul / 60; float Clx(float X, float pad) => Clamp(X, L0 + pad, L1 - pad); void After(float t, Action fn) => timers.Add((t / speedMul, fn));
        /// The road of light it hangs from: under the lowest stretch of the real ceiling.
        float RoadY => Max(CeilY(400), GY - 400); float HighY => Max(arena.y + 90, GY - 300); float Edge => phase > 1 ? 152 : 92; float Rest => phase > 1 ? .5f : .34f; void Settle() => W.Settle(); float Front(float W_, float reach = 24) => facing > 0 ? cx + reach : cx - reach - W_;
        public override IEnumerable<Box> HurtBoxes() { if (W == null) yield break; if (W.Here) yield return W.Rect; if (split) foreach (var b in four) if (b.Here) yield return b.Rect; foreach (var q in prisms) if (!q.dead && q.grow >= 1) yield return PrismBox(q); }
        public override IEnumerable<Box> HitBoxes() { foreach (var q in hits) yield return q; } protected override Box BodyBox() => lead != null ? lead.Rect : b;
        void Shards(float X, float Y, int n, float sp, float ang = -1.57f, float spread = TAU) { for (int i = 0; i < n; i++) fx.Bits(X, Y, 1, Color.Lerp(Hue(), Color.white, .45f), sp, ang, spread, .2f, .7f); }

        // ================================================================= the entrance: it is in the mirrors, and not in the room
        protected override void Idle(float dt) { for (int i = 0; i < 4; i++) { var b = four[i]; var m = mirrors[i]; b.to.lens = Abs(bead.cx - m.x) < 200 ? .5f : .16f; Reflect(b, m); } }
        void Reflect(Body b, Mirror m) { b.small = m.high ? .66f : .8f; b.x = m.x; b.y = m.high ? m.y + 14 : GY - 112; b.a = 1; b.Look(bead.cx, bead.cy); }
        Vector2 Star => new Vector2(Mid, GY - 300);
        protected override void OnStart() { y = GY - h; Wide(1.2f); if (Met) { ToTheRoom(); Darken(.05f); return; } g.cam.focusZoom = 1.02f; Wide(1.3f); Darken(.9f); Sfx("rustle", .6f, .6f); }
        void Darken(float s) => Mood("#6f62b8", .2f, s); bool heard(float t, float dt, float s) => t >= s && t - dt < s;
        void ToTheRoom() { inMirror = false; foreach (var b in four) { b.a = 0; b.small = 1; Glass(b, false); b.Settle(); } }
        void Appear() { W.a = 1; W.x = Star.x; W.y = Star.y; W.to = Pose.Rest; W.to.sword = -1.55f; W.to.air = 1; W.to.arm = .8f; W.to.lens = W.to.fan = 1; W.p = W.to; starTo = 0; if (room.In(Tile(Mid), Tile(GY - 288))) foreach (var t in Ledge(Tile(Mid), Tile(GY - 288))) Carve(t.x, t.y, 1, 1, ' '); Unmood(.5f); g.hud.Flash(Color.white.A(.75f), .5f); g.cam.Punch(1); Shake(9, .8f); Sfx("crystalBreak", 1.3f); Shards(Star.x, Star.y, 40, 640); foreach (var c in Spec) fx.Ring(Star.x, Star.y, 20, Rand(260, 460), .9f, c); foreach (var m in mirrors) m.glow = 1.6f; }
        /// The unbroken run of ledge a cell belongs to.
        List<Vector2Int> Ledge(int tx, int ty) { var l = new List<Vector2Int>(); if (!room.In(tx, ty) || room.g[tx, ty] != '=') return l; int a = tx, c = tx; while (room.In(a - 1, ty) && room.g[a - 1, ty] == '=') a--; while (room.In(c + 1, ty) && room.g[c + 1, ty] == '=') c++; for (int i = a; i <= c; i++) l.Add(new Vector2Int(i, ty)); return l; }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => heard(t, dt, s); FacePlayer(); if (Met) { if (At(.25f)) { starTo = 1; Sfx("charge", .8f, 1.3f); } if (At(.7f)) Appear(); if (t > 1.05f) Come(t, dt, 1.05f); return; }
            if (t < 4.7f) for (int i = 0; i < 4; i++)
            {
                var b = four[i]; Reflect(b, mirrors[i]); b.Look(Mid, 0); if (At(1.1f + i * .38f)) { Sfx("glint", .7f, .55f + i * .06f); mirrors[i].glow = .7f; } if (t > 1.1f + i * .38f) b.to.lens = .6f; if (At(2.9f)) { b.to.sword = -1.5f; b.to.lens = 1; b.to.fan = 1; b.to.arm = .7f; if (i == 0) Sfx("charge", .8f, .7f); }
                if (At(3.35f + i * .22f)) { int k = i; mirrors[i].glow = 1.2f; Sfx("laser", .6f, .8f + i * .12f); var r = AddRay(13, () => { var l = Glimpse(four[k]); return new List<Vector4> { new Vector4(l.x, l.y, Star.x, Star.y) }; }, 0); r.on = r.soft = true; r.tint = Color.Lerp(Color.white, Spec[i], .25f); starTo = .25f * (i + 1); Shake(3, .2f); }
            }
            if (t > 3.4f && t < 4.6f && Rnd() < .5f) { float a = Rand(0, TAU); fx.Spark(Star.x + Cos(a) * 130, Star.y + Sin(a) * 130, 1, Hue(), 420, a + PI, 0, .15f, .28f); }
            if (At(4.7f)) { foreach (var r in rays) Off(r); ToTheRoom(); foreach (var m in mirrors) { m.glow = 0; Shards(m.x, m.high ? m.y : GY - 110, 6, 200); } Sfx("glassHit", .8f, .7f); starTo = .3f; Mood("#4a3f90", .07f, .25f); }   // everything goes out but the one spark
            if (At(5.35f)) { Appear(); Reveal(); Wide(1.2f); } if (t > 6.05f) Come(t, dt, 6.05f);
        }
        Vector2 Glimpse(Body b) { var q = b.At(Puppet.LensAt(b.p)); return new Vector2(b.x + (q.x - b.x) * b.small, b.y + (q.y - b.y) * b.small); }
        void Come(float t, float dt, float s)
        {   // down out of the light, blade first
            float k = Min(1, (t - s) / .34f); W.to.sword = 1.4f; W.y = Lerp(Star.y, GY - 88, k * k); if (heard(t, dt, s)) Sfx("dash", .8f, .7f); if (heard(t, dt, s + .34f)) { W.y = GY - 88; W.to.air = 0; W.to.crouch = 1; W.to.arm = 0; Sfx("slam", 1.2f); Shake(9, .3f); g.cam.Kick(0, 6); fx.Dust(cx, GY, 14, look.dust, 300); Shards(cx, GY, 18, 420, -1.57f, 2.2f); } if (t > s + .75f) Settle();
        }

        // ================================================================= every frame
        bool AnyHere => W.Here || split && Array.Exists(four, b => b.Here);
        public override void Step(float dt)
        {
            base.Step(dt); if (dead || W == null) return; if (stunned) { W.to.kneel = 1; W.to.lens = 0; } W.Think(dt); foreach (var b in four) b.Think(dt); if (lead != W) { x = lead.x - w / 2; y = lead.y - h / 2; } hittable = mode == "fight" && !guarded && AnyHere; harmful = mode == "fight"; star += (starTo - star) * U.Damp(starTo == 0 ? 9 : 5, dt);
            foreach (var m in mirrors) { m.glow = Max(0, m.glow - dt * 1.5f); m.t += dt; } foreach (var s in glassy) s.t += dt; for (int i = marks.Count - 1; i >= 0; i--) if ((marks[i].age += dt) > marks[i].life) { Kill(marks[i].pic); marks.RemoveAt(i); }
            for (int i = rays.Count - 1; i >= 0; i--) { var b = rays[i]; b.t += dt; if (b.calc != null && b.gone < 0) b.segs = b.calc(); if (b.gone >= 0 && (b.gone += dt) > .12f) { Drop(b); rays.RemoveAt(i); } } if (mode == "dying" && Rnd() < .7f) { fx.Bits(cx + Rand(-30, 30), cy + Rand(-80, 60), 1, Hue(), 320); fx.Spark(cx, y, 1, Hue(), 420); }
        }
        protected override void Think(float dt)
        {
            for (int i = 0; i < timers.Count; i++) { var q = timers[i]; q.t -= dt; timers[i] = q; if (q.t > 0) continue; timers.RemoveAt(i--); q.fn(); if (mode != "fight") return; }
            foreach (var q in prisms) { q.grow = Min(1, q.grow + dt * 9); q.t += dt; q.lit = Max(0, q.lit - dt * 3); q.flash -= dt; if (q.t > q.life) Break(q, false); } prisms.RemoveAll(q => { if (q.dead) Drop(q); return q.dead; });
            foreach (var b in rays)
            {
                if (b.gone >= 0 || b.soft) continue; if (!b.on) { for (int i = 0; i < b.chalk.Count; i++) { var c = b.chalk[i]; if (i < b.segs.Count) { var s = b.segs[i]; c.a = new Vector2(s.x, s.y); c.b = new Vector2(s.z, s.w); } else c.a = c.b = Vector2.zero; } continue; }
                float e = b.w / 2 - 2; foreach (var s in b.segs) { float L = Hypot(s.z - s.x, s.w - s.y); int n = Mathf.CeilToInt(L / 12); for (int i = 0; i <= n; i++) { float X = Lerp(s.x, s.z, i / (float)Max(1, n)), Y = Lerp(s.y, s.w, i / (float)Max(1, n)); if (Abs(X - bead.cx) < 170 && Abs(Y - bead.cy) < 170) hits.Add(new Box(X - e, Y - e, 2 * e, 2 * e)); } } if (b.segs.Count > 0 && Rnd() < .6f) { var s = b.segs[b.segs.Count - 1]; fx.Spark(s.z, s.w, 2, Hue(), 260); }
            }
            if (gem != null) gemA = Min(1, gemA + dt * 4); gemT += dt; if (Rnd() < .16f && AnyHere) fx.Spark(cx + Rand(-40, 40), y + Rand(10, h - 20), 1, Hue(), 40, -1.57f, 1, .1f, .8f); if (phase > 2 && Rnd() < .3f && W.Here) fx.Spark(cx + Rand(-14, 14), y + 44, 1, Rose, 90, -1.57f, 1, .13f, .6f);
        }

        // ================================================================= light
        /// March a ray through the room: walls and ceilings mirror it while it has bounces left, floors drink it, prisms split it in three.
        List<Vector4> Trace(float X, float Y, float ang, int bounces = 0, int splits = 0, List<Vector4> o = null, int depth = 0)
        {
            o = o ?? new List<Vector4>(); bool Solid(float a, float b) => a < L0 || a > L1 || b < arena.y || b > GY || room.Blocked(a - 1, b - 1, 2, 2); float dx = Cos(ang), dy = Sin(ang); X = Clamp(X, L0 + 2, L1 - 2); Y = Clamp(Y, arena.y + 2, GY - 2); float sx = X, sy = Y;
            for (int i = 0; i < 1500; i++)
            {
                float nx = X + dx * 4, ny = Y + dy * 4;
                if (splits > 0 && depth == 0) foreach (var q in prisms) { if (q.dead || q.grow < 1 || (nx - q.x) * (nx - q.x) + (ny - q.cy) * (ny - q.cy) >= q.r * q.r || Hypot(sx - q.x, sy - q.cy) <= q.r + 2) continue; o.Add(new Vector4(sx, sy, q.x, q.cy)); q.lit = 1; for (int n = -1; n <= 1; n++) { float a = Atan2(dy, dx) + n * .6f; Trace(q.x + Cos(a) * (q.r + 4), q.cy + Sin(a) * (q.r + 4), a, 0, 0, o, 1); } return o; }
                if (Solid(nx, ny)) { o.Add(new Vector4(sx, sy, X, Y)); bool hx = Solid(nx, Y), hy = Solid(X, ny), fx_ = hx || !hy, fy = hy || !hx; if (fy && dy > 0 || bounces-- <= 0 || o.Count > 12) return o; if (fx_) dx = -dx; if (fy) dy = -dy; sx = X; sy = Y; continue; }
                X = nx; Y = ny;
            }
            o.Add(new Vector4(sx, sy, X, Y)); return o;
        }
        /// A beam that is only chalk for `aim` seconds; the script turns it on.
        Ray AddRay(float W_, Func<List<Vector4>> calc, float aim, int lines = 6) { var b = new Ray { w = W_, calc = calc }; for (int i = 0; i < lines && aim > 0; i++) b.chalk.Add(WarnLine(0, 0, 0, 0, W_, aim)); if (calc != null) b.segs = calc(); for (int i = 0; i < b.chalk.Count; i++) if (i < b.segs.Count) { var s = b.segs[i]; b.chalk[i].a = new Vector2(s.x, s.y); b.chalk[i].b = new Vector2(s.z, s.w); } rays.Add(b); return b; }
        void Light(Ray b, float vol = 1) { b.on = true; b.t = 0; foreach (var c in b.chalk) c.dead = true; Sfx("laser", vol); } void Off(Ray b) { if (b != null && b.gone < 0) b.gone = 0; }
        float Ceil(float X) => Max(arena.y, room.CeilingAbove(X, GY - 60)); static Vector2 Pane(Mirror m) => new Vector2(m.x, m.high ? m.Y : m.y - 112);
        /// From the lens to one or two mirrors and out of the last one through the target: beams turn corners.
        List<Mirror> Way(Vector2 from, Vector2 at, int n)
        {
            var way = new List<Mirror>(); for (int k = 0; k < n; k++) { var c = mirrors.FindAll(m => !m.gone && !way.Contains(m) && (Pane(m) - from).magnitude > 260 && (Pane(m) - at).magnitude > 210); if (c.Count == 0) break; var q = c[UnityEngine.Random.Range(0, c.Count)]; way.Add(q); from = Pane(q); } return way;
        }
        List<Vector4> Bent(Vector2 from, List<Mirror> way, Vector2 at, int splits) { var o = new List<Vector4>(); foreach (var m in way) { var q = Pane(m); o.Add(new Vector4(from.x, from.y, q.x, q.y)); from = q; } Trace(from.x, from.y, Atan2(at.y - from.y, at.x - from.x), 0, splits, o); return o; }

        // ================================================================= prisms
        Mark AddMark(string kind, string art, float X, float Y, float life, float form = 0) { var k = new Mark { kind = kind, x = X, y = Y, life = life / speedMul, form = form / speedMul, pic = Art.Put(g.actors, A + art, Art.Actor - 1, U.W(X, Y)) }; marks.Add(k); return k; }
        void Plant(float X, float warn)
        {
            X = Clx(X, phase > 1 ? 130 : 60); foreach (var q in prisms) if (Abs(q.x - X) < 70) return; Warn(X - 30, GY - 100, 60, 100, warn); AddMark("bud", "prism", X, GY, warn);
            After(warn, () =>
            {
                while (prisms.Count >= 4) { Break(prisms[0], false); Drop(prisms[0]); prisms.RemoveAt(0); } Zone(X - 28, GY - 100, 56, 100, .18f); var at = U.W(X, GY); prisms.Add(new Prism { x = X, cy = GY - 48, seed = Rnd() * 10, halo = Art.Put(g.actors, "fx/soft", Art.Actor - 3, U.W(X, GY - 62), 3.4f, 0, false), pic = Art.Put(g.actors, A + "prism", Art.Actor - 2, at), chip = Art.Put(g.actors, A + "chip1", Art.Actor - 1, at) }); Sfx("crystalBreak"); Shake(3, .15f); Shards(X, GY, 10, 330, -1.57f, 1.2f);
            });
        }
        Box PrismBox(Prism q) => new Box(q.x - 22, GY - 96, 44, 96);
        void Break(Prism q, bool byBead) { if (q.dead) return; q.dead = true; Sfx("crystalBreak"); Shards(q.x, q.cy, 22, 400); fx.Ring(q.x, q.cy, 10, 80, .35f, Rose); if (byBead) g.HitStop(.05f); }
        void Chip(Prism q) { q.hp--; q.flash = .1f; Sfx("glassHit"); Shards(q.x, q.cy, 6, 260); if (q.hp <= 0) Break(q, true); else q.chip.sprite = Art.Get(A + (q.hp == 2 ? "chip1" : "chip2")); }
        void Spike(float X) { Zone(X - 22, GY - 140, 44, 140, .4f); AddMark("spike", "spike", X, GY, .62f); Sfx("crystalBreak", .9f, Rand(.9f, 1.15f)); Shards(X, GY, 8, 360, -1.57f, 1); foreach (var q in prisms) if (Abs(q.x - X) < 40) Break(q, false); }
        Shot Splinter(float X, float Y, float VX, float VY, float grav, float stick, float r) { var s = Fire(X, Y, VX, VY, new Opt { art = A + "shard", r = r, gravity = grav, life = 3, stick = true, stickLife = stick, pogo = "yes", noScale = true, tint = Color.white, color = null }); s.tr.localScale = Vector3.one * 1.8f; s.o.onStick = q => { Shards(q.cx, q.cy + 8, 3, 200, -1.57f, 1.6f); q.harmful = false; }; return s; }

        // ================================================================= getting about: these work for the white one and for each colour
        Vector2 Spot(string side, float at) => Perch(side, at, RoadY);
        IEnumerator Fold(Body b, float rate = .11f) { Sfx("phase", .7f); fx.Spark(b.x, b.y, 12, b.white ? Rose : Spec[b.hue], 320); for (; b.a > 0; b.a -= rate * speedMul) yield return null; b.a = 0; if (b.white) { b.Settle(); b.p = b.to; } }
        void Set(Body b, string side, float at) { var q = Spot(side, at); b.x = q.x; b.y = q.y; b.feet = FeetOn(side); b.ox = b.x; b.oy = b.y; b.p.air = b.to.air = 0; b.floats = false; }
        IEnumerator Unfold(Body b) { fx.Ring(b.x, b.y, 90, 8, .3f, b.white ? Pale : Spec[b.hue]); for (; b.a < 1; b.a += .15f * speedMul) yield return null; b.a = 1; }
        /// Its middle to X, Y in T seconds, thrown `arc` px up on the way. Lands on `side`, if one is given, turning over in the air.
        IEnumerator Fly(Body b, float X, float Y, float T, float arc = 0, string ease = "inout", string side = null)
        {
            float x0 = b.x, y0 = b.y; bool turned = side == null; for (float t = F; ; t += F) { float k = Min(1, t / T), e = ease == "out" ? 1 - (1 - k) * (1 - k) : ease == "in" ? k * k : ease == "line" ? k : k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); b.x = x0 + (X - x0) * e; b.y = y0 + (Y - y0) * e - arc * 4 * k * (1 - k); if (!turned && k > .4f) { turned = true; b.feet = FeetOn(side); } if (k >= 1) yield break; yield return null; }
        }
        /// Runs along floor, wall and ceiling to a place on another side, the short way.
        IEnumerator Go(Body b, string side, float at, float speed)
        {
            var order = new[] { "floor", "right", "ceil", "left" }; int i = Mathf.RoundToInt(Mathf.Repeat(b.feet, 360) / 90) % 4, j = Array.IndexOf(order, side), n = (j - i + 4) % 4, d = n == 3 || n == 2 && b.x < Mid ? -1 : 1; n = n == 3 ? 1 : n; b.to.air = 0;
            for (int k = 0; k < n; k++) { string a = order[i], c = order[(i + d + 4) % 4]; bool right = a == "right" || c == "right", up = a == "ceil" || c == "ceil"; yield return Leg(b, right ? L1 - 88 : L0 + 88, up ? RoadY + 88 : GY - 88, speed); i = (i + d + 4) % 4; b.feet = FeetOn(c); } var q = Spot(side, at); yield return Leg(b, q.x, q.y, speed);
        }
        IEnumerator Leg(Body b, float X, float Y, float speed) { b.Look(X, Y); while (true) { float dx = X - b.x, dy = Y - b.y, d = Hypot(dx, dy), s = speed * F; if (d <= s) { b.x = X; b.y = Y; yield break; } b.x += dx / d * s; b.y += dy / d * s; yield return null; } }
        /// Lets go of whatever it stands on and comes down on its feet.
        IEnumerator Land(Body b, float X = -1, float T = .34f) { if (b.feet == 0 && b.y > GY - 92) { b.y = GY - 88; b.to.air = 0; yield break; } b.to.air = 1; b.to.crouch = .5f; yield return Fly(b, Clx(X < 0 ? b.x : X, Edge), GY - 88, T, 0, "in", "floor"); b.to.air = 0; fx.Dust(b.x, GY, 10, look.dust, 200); Sfx("land", .8f); }

        // ---- the colours come apart and together again
        IEnumerator Split(params (string side, float at)[] to4)
        {
            yield return Land(W); g.hud.Flash(Color.white.A(.18f), .15f); Sfx("crystalBreak", .8f, 1.2f); Sfx("phase"); fx.Ring(cx, cy, 20, 240, .4f, Pale); Shards(cx, cy, 12, 380); split = true; for (int i = 0; i < to4.Length; i++) { var b = four[i]; b.x = b.ox = W.x; b.y = b.oy = W.y; b.feet = b.turn = 0; b.f = W.f; b.a = 1; b.flash = .12f; b.Settle(); b.p = W.p; b.floats = false; b.to.air = 1; b.to.fan = 1; b.Run(Fan(b, to4[i].side, to4[i].at)); } W.a = 0; lead = four[0]; yield return .52f;
        }
        IEnumerator Fan(Body b, string side, float at) { var q = Spot(side, at); if (side == "mirror") { q = Pane(mirrors[(int)at]); q.y += 14; b.floats = true; } else if (side == "floor") q.x = Clx(q.x, Edge); yield return Fly(b, q.x, q.y, .46f, side == "ceil" ? 0 : 70, "inout", side == "mirror" ? "floor" : side); b.to.air = side == "mirror" ? 1 : 0; b.Look(bead.cx, bead.cy); }
        /// All of them run into one place and are white again, on their knees for `open` seconds.
        IEnumerator Join(float X, float open)
        {
            X = Clx(X, Edge); foreach (var b in four) if (b.a > 0) { b.to.air = 1; b.stuck = false; b.Run(Into(b, X)); } var bright = four[0]; yield return .3f; W.x = X; W.y = GY - 88; W.feet = 0; lead = W; W.a = 1; split = false; foreach (var b in four) { b.a = 0; b.Run(null); b.floats = false; } Settle(); to.kneel = to.open = 1; to.sword = 1.4f; to.lens = .1f; open *= 1.35f; p = to; g.hud.Flash(Color.white.A(.2f), .15f); Sfx("crystalBreak", .8f, .8f); Shards(cx, cy, 16, 420); fx.Ring(cx, cy, 200, 20, .35f, Pale); Shake(5, .2f); W.stuck = true; yield return open; Settle(); yield return .2f;
        }
        IEnumerator Into(Body b, float X) { yield return Fly(b, X, GY - 88, .28f, 40, "in", "floor"); b.a = 0; }

        // ================================================================= what any of them can do
        /// Straight along the room at one height, blade first, from where it stands to X. Jump a low one, stay down for a high one.
        IEnumerator Lane(Body b, float X, float T, bool warn = true)
        {
            int d = X > b.x ? 1 : -1; b.f = d; b.to.sword = .1f; b.to.lean = -1; b.to.crouch = b.to.air > .5f ? .4f : 1.1f; b.to.lens = 1; float Y = b.y + (b.to.air > .5f ? -14 : 50); if (warn) { Sfx("charge", .8f); WarnLine(b.x, Y, X + d * 60, Y, 54, T); } if (b.white) tele = T; yield return T;
            b.to.lean = 1.2f; b.to.sword = b.to.air > .5f ? .12f : .3f; Sfx("thrust", 1.2f); Sfx("dash", .6f); g.cam.Kick(d * 4, 0); float x0 = b.x; var r = Streak(b); while (true) { float s = 1480 * F; bool end = Abs(X - b.x) <= s; b.x = end ? X : b.x + d * s; r.segs[0] = new Vector4(Max(Min(x0, b.x), b.x - 420), Y, Min(Max(x0, b.x), b.x + 420), Y); hits.Add(new Box(d > 0 ? b.x - 40 : b.x - 180, Y - 25, 220, 50)); fx.Spark(b.x + d * Rand(40, 180), Y + Rand(-20, 20), 1, b.white ? Hue() : Spec[b.hue], 300, d > 0 ? PI : 0, .4f, .16f); foreach (var q in prisms) if (Abs(q.x - b.x) < 50 && Y > GY - 100) Break(q, false); if (end) break; yield return null; } Off(r); Shake(3, .12f); b.to.lean = .3f; b.to.sword = .7f;
        }
        Ray Streak(Body b) { var r = new Ray { w = 26, on = true, soft = true, order = -2, tint = b.white ? Color.white : Spec[b.hue] }; r.segs.Add(new Vector4(b.x, b.y, b.x + 1, b.y)); rays.Add(r); b.ray = r; return r; }
        /// From wherever it hangs, down on Bead: the line follows, then stays. The sword sticks in the floor.
        IEnumerator Dive(Body b, float T, int glass, float stay)
        {
            b.feet = 0; b.to.air = 1; b.to.sword = 1.57f; b.to.crouch = .6f; b.to.lens = .9f; if (b.white) tele = T; Sfx("warn", .8f); float tx = Clx(bead.cx, Edge - 30); var ln = WarnLine(b.x, b.y, tx, GY, 56, T); var ld = Warn(tx - 76, GY - 50, 152, 50, T); for (float t = 0; t < T; t += F) { if (t < T - .3f) tx = Clx(bead.cx, Edge - 30); ln.a = new Vector2(b.x, b.y); ln.b = new Vector2(tx, GY); ld.box.x = tx - 76; b.Look(tx, 0); yield return null; }
            Sfx("dash"); b.to.crouch = 0; float x0 = b.x, y0 = b.y, D = Max(.16f, Hypot(tx - x0, GY - 88 - y0) / 1400); for (float t = F; t < D; t += F) { float k = t / D; b.x = x0 + (tx - x0) * k; b.y = y0 + (GY - 88 - y0) * k * k; hits.Add(new Box(b.x - 22, b.y + 10, 44, 100)); yield return null; } b.x = tx; b.y = GY - 88;
            b.to.air = 0; b.to.crouch = 1; b.to.sword = 1.5f; b.to.lens = .2f; Shake(b.white ? 10 : 7, .35f); if (b.white) g.HitStop(.04f); g.cam.Kick(0, 6); Sfx("slam"); Sfx("crystalBreak", .8f); if (b.white) Squash(1.15f, .84f); Zone(tx - 76, GY - 50, 152, 50, .13f); Shards(tx, GY, 18, 460, -1.57f, 2.4f); fx.Dust(tx, GY, 12, look.dust, 300); fx.Ring(tx, GY - 6, 10, 150, .4f, b.white ? Rose : Spec[b.hue]); foreach (var q in prisms) if (Abs(q.x - tx) < 100) Break(q, false);
            for (int i = 0; i < glass; i++) { int s = i % 2 > 0 ? 1 : -1, k = i / 2; float lx = Clx(tx + s * (150 + k * 116 + Rand(-20, 20)), 20), T2 = .85f + k * .1f; var v = ArcVel(tx + s * 20, GY - 30, lx, GY - 8, T2, 1400); Warn(lx - 22, GY - 26, 44, 26, T2); Splinter(tx + s * 20, GY - 30, v.x, v.y, 1400, .4f, 9); } b.to.open = .8f; b.stuck = true; yield return stay; b.stuck = false; b.Settle();
        }
        /// One beam, bent through mirrors. The whole path is drawn while it aims; lit, its end creeps after Bead, slower than Bead runs.
        IEnumerator Beam(Body b, float T, int via, float burn = .34f)
        {
            b.Look(bead.cx, bead.cy); b.to.lens = b.to.arm = b.to.fan = 1; b.to.lean = -.35f; b.to.sword = b.feet == 0 ? .75f : .5f; Sfx("charge", .8f); if (b.white) tele = T * .7f; var at = new Vector2(bead.cx, bead.cy); var way = Way(b.Lens, at, via); foreach (var m in way) m.glow = 1.2f; int sp = phase > 1 ? 1 : 0; var ray = AddRay(20, () => Bent(b.Lens, way, at, sp), T); b.ray = ray; ray.tint = b.white ? Color.white : Color.Lerp(Color.white, Spec[b.hue], .6f);
            for (float q = 0; q < T; q += F) { if (q < T - .36f) { at = new Vector2(bead.cx, bead.cy); b.Look(bead.cx, bead.cy); } if (Rnd() < .5f) { var l = b.Lens; float a = Rand(0, TAU); fx.Spark(l.x + Cos(a) * 60, l.y + Sin(a) * 60, 1, b.white ? Hue() : Spec[b.hue], 260, a + PI, 0, .13f, .22f); } yield return null; }
            Light(ray); foreach (var m in way) { m.glow = 1.6f; var q = Pane(m); fx.Spark(q.x, q.y, 10, Pale, 360); } Shake(4, .2f); b.to.lean = -.9f; for (float q = 0; q < burn + .3f; q += F) { at.x += Mathf.MoveTowards(0, bead.cx - at.x, 172 * F); yield return null; } Off(ray); b.to.lean = 0; b.to.lens = .3f; b.to.arm = 0;
        }
        /// Hanging from the road, at a run from one end to the other; glass drops from it behind, except over one marked place.
        IEnumerator Rain(Body b, int dir, float speed, float gap)
        {
            float X1 = dir > 0 ? L1 - 100 : L0 + 100, last = b.x; b.to.sword = .3f; b.to.lean = .8f; b.to.fan = 1; b.Look(X1, 0); fx.Ring(gap, GY - 20, 80, 30, 1.2f, Mint); int k = 0; float ring = .7f;
            while (Abs(X1 - b.x) > speed * F) { b.x += dir * speed * F; if ((ring -= F) < 0) { ring = .7f; fx.Ring(gap, GY - 20, 80, 30, .7f, Mint); } if (Abs(b.x - last) >= 66) { last = b.x; if (Abs(last - gap) > 84) Icicle(last, .5f, k++ % 3 == 0); } yield return null; } b.x = X1; b.to.lean = 0;
        }
        void Icicle(float X, float form, bool loud) { float y0 = RoadY + 22; AddMark("hang", "shard", X, y0, form, form); Warn(X - 9, y0, 18, GY - y0, form + (GY - y0) / 1000); After(form, () => { Splinter(X, y0, 0, 1000, 0, .35f, 9); if (loud) Sfx("shard"); }); }
        Ray Road(float T) { var r = AddRay(12, null, 0); r.segs = new List<Vector4> { new Vector4(L0, RoadY, L1, RoadY) }; r.chalk.Add(WarnLine(L0, RoadY, L1, RoadY, 12, T)); After(T, () => { if (r.gone < 0) Light(r, .6f); }); return r; }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); if (phase == 3) { int n = beat % 4; yield return new Attack("column", Column, 1, () => n == 0); yield return new Attack("rainfall", Rainfall, 1, () => n == 1); yield return new Attack("crossfire", Crossfire, 1, () => n == 2); yield return new Attack("lastwheel", LastWheel, 1, () => n == 3); yield break; }
            if (phase == 1) { yield return new Attack("sweep", Sweep, d < 420 ? 2.6f : 1.4f); yield return new Attack("glass", ThroughTheGlass, 2.2f); yield return new Attack("lances", Lances, 2.2f); yield return new Attack("road", HighRoad, 2.2f); yield return new Attack("bloom", Bloom, prisms.Count > 2 ? .5f : 1.6f); yield break; }
            yield return new Attack("cross", Cross, 2.4f); yield return new Attack("rainwalk", RainWalk, 2.2f); yield return new Attack("turns", Turns, 2.2f); yield return new Attack("wheel", Wheel, 2.4f); yield return new Attack("sweep", Sweep, 1.2f); yield return new Attack("bloom", Bloom, 1);
        }
        // ---- white
        IEnumerator Sweep()
        {   // low (jump), up (stay out of the air), and up it goes with its own sword; a breath; down
            yield return Land(W); FacePlayer(); if (DistX() > 190) { float X = Clx(bead.cx - facing * 140, 60); to.lean = .9f; Sfx("rustle"); yield return Fly(W, X, GY - 88, Clamp(Abs(X - cx) / 950, .16f, .7f), 0, "out"); to.lean = 0; FacePlayer(); }
            to.sword = 2.7f; to.crouch = .9f; to.lean = -.6f; tele = .44f; Sfx("charge"); float x0 = Front(230); Warn(x0, GY - 56, 230, 56, .44f); yield return .44f;
            to.sword = .24f; to.lean = 1; Sfx("slash"); Sfx("whip", .6f, .7f); Zone(x0, GY - 56, 230, 56, .12f); g.cam.Kick(facing * 3, 0); yield return .18f;
            FacePlayer(); to.sword = 1.25f; to.crouch = 1; to.lean = .2f; tele = .43f; x0 = Front(160, 10); Warn(x0, GY - 250, 160, 230, .43f); yield return .43f;
            to.sword = -1.45f; to.crouch = 0; to.lean = .3f; to.air = 1; Sfx("slash", 1, 1.15f); Sfx("leap", .8f); Zone(x0, GY - 250, 160, 230, .12f); Shards(cx + facing * 90, GY - 190, 6, 300); yield return Fly(W, Clx(cx + facing * 90, 90), GY - 88 - 236, .36f, 0, "out"); yield return .12f; yield return Dive(W, .46f, 6, 1.3f);
        }
        IEnumerator ThroughTheGlass()
        {   // in at one mirror and out at the far one: across low, back across high, a breath, down from the hanging glass
            yield return Land(W); int s = bead.cx < Mid ? 1 : -1; yield return Fold(W); Mirror near(float X) { Mirror q = null; foreach (var m in mirrors) if (!m.gone && (q == null || Abs(m.x - X) < Abs(q.x - X))) q = m; return q; } float A0 = s > 0 ? L1 - 110 : L0 + 110, B0 = s > 0 ? L0 + 110 : L1 - 110;
            Set(W, "floor", A0); near(A0).glow = 1.8f; W.f = -s; W.Run(Unfold(W)); yield return Lane(W, B0, .6f); near(B0).glow = 1.8f; yield return Fold(W, .2f);
            Set(W, "floor", B0); W.y = GY - 152; to.air = p.air = 1; W.floats = true; W.f = s; W.Run(Unfold(W)); near(B0).glow = 1.6f; yield return Lane(W, A0, .6f); near(A0).glow = 1.8f; yield return Fold(W, .2f); W.floats = false; yield return .15f;
            var h_ = mirrors[2]; foreach (var m in mirrors) if (m.high && !m.gone && Abs(m.x - bead.cx) < Abs(h_.x - bead.cx)) h_ = m; h_.glow = 1.8f; WarnCircle(h_.x, h_.y + 10, 74, .35f); yield return .2f; Set(W, "floor", h_.x); W.y = h_.y + 20; to.air = p.air = 1; FacePlayer(); W.Run(Unfold(W)); yield return Dive(W, .58f, 6, 1.4f);
        }
        IEnumerator Lances()
        {   // up one wall, a beam by way of a mirror; over to the other wall, another
            yield return Land(W); string a = cx < Mid ? "left" : "right", b = a == "left" ? "right" : "left"; Sfx("rustle"); to.lean = .7f; yield return Go(W, a, 210, 900); to.lean = 0; yield return Beam(W, .85f, 1); yield return .12f;
            to.air = 1; to.crouch = .6f; Sfx("leap"); var q = Spot(b, 250); yield return Fly(W, q.x, q.y, .62f, 60, "inout", b); to.air = to.crouch = 0; Sfx("bonkWall", .7f); Shake(4, .15f); yield return Beam(W, .72f, 1); yield return .1f;
            to.air = 1; W.floats = true; Sfx("leap", .7f); yield return Fly(W, Clx(bead.cx + (cx < bead.cx ? -190 : 190), 120), GY - 270, .55f, 60, "inout", "floor"); yield return Beam(W, .55f, 0); W.floats = false; yield return Land(W, -1, .24f); Settle(); to.lens = .08f; to.crouch = .5f; to.open = 1; to.fan = .3f; yield return 1.35f; Settle();   // and a third from the air, near by. Then the lens has to cool
        }
        IEnumerator HighRoad()
        {   // it lays a beam from wall to wall and runs along the underside of it, dropping glass; then down
            yield return Land(W); FacePlayer(); to.sword = -1.5f; to.lens = to.fan = 1; tele = .4f; Sfx("charge"); var road = Road(.75f); yield return .4f; string s = cx < Mid ? "left" : "right"; int dir = cx < Mid ? 1 : -1; to.sword = .6f; to.lean = .7f; yield return Go(W, "ceil", dir > 0 ? L0 + 100 : L1 - 100, 1050); yield return Rain(W, dir, 640, Clx(bead.cx + (Rnd() < .5f ? -1 : 1) * Rand(110, 200), 130)); FacePlayer(); yield return .1f;
            W.Look(bead.cx, 0); float X = Clx(bead.cx, 130); if (Abs(X - cx) > 330) { to.lean = .8f; yield return Leg(W, X + Sign(cx - X) * 300, cy, 1000); to.lean = 0; } Off(road); yield return Dive(W, .52f, 6, 1.35f);
        }
        IEnumerator Bloom()
        {   // a long leap; where the sword goes in, crystal comes up on both sides
            yield return Land(W); FacePlayer(); to.crouch = 1; to.sword = -1.6f; to.fan = 1; to.lens = .8f; tele = .4f; Sfx("charge"); yield return .3f; float X = Clx(bead.cx + facing * Rand(-40, 40), Edge); Warn(X - 80, GY - 60, 160, 60, .8f); to.air = 1; to.crouch = 0; Sfx("leap"); yield return Fly(W, X, GY - 88, .8f, 210, "line");
            to.air = 0; to.sword = 1.5f; to.crouch = 1; Sfx("slam"); Shake(8, .3f); g.cam.Kick(0, 6); Zone(X - 80, GY - 60, 160, 60, .13f); fx.Ring(X, GY - 8, 8, 170, .4f, Rose); Shards(X, GY, 14, 360, -1.57f, 1.8f); Plant(X - 170, .5f); Plant(X + 170, .5f); Plant(X - 350, .68f); Plant(X + 350, .68f); to.open = .7f; yield return .8f;
            if (phase >= 2)
            {   // and every crystal goes up in a pillar of light, one after another
                to.open = 0; to.lens = to.arm = 1; Sfx("warn"); var l = new List<Prism>(prisms); l.Sort((a, b) => a.x.CompareTo(b.x)); if (bead.cx < cx) l.Reverse(); for (int i = 0; i < l.Count; i++) { var q = l[i]; float T = .6f + i * .25f, top = Ceil(q.x); Warn(q.x - 16, top, 32, GY - top, T); After(T, () => { if (q.dead) return; q.lit = 1.4f; var r = AddRay(30, null, 0); r.segs = Trace(q.x, GY - 4, -PI / 2); Light(r, .9f); After(.38f, () => { Off(r); Break(q, false); }); }); } yield return .6f + l.Count * .25f; to.arm = 0; to.open = 1; to.lens = .2f; yield return .6f;
            }
            Settle(); yield return .15f;
        }

        // ---- four colours, one each: Rose the long thrust, Sun the beam, Mint the rain, Sky the dive
        IEnumerator Cross()
        {
            bool l = bead.cx > Mid; string s = l ? "left" : "right", o = l ? "right" : "left"; float A0 = l ? L0 + 150 : L1 - 150, B0 = l ? L1 - 150 : L0 + 150; yield return Split(("floor", A0), (o, 260), ("floor", B0), ("ceil", Mid)); var (r, sun, m, sky) = (four[0], four[1], four[2], four[3]);
            r.Run(Lane(r, B0 + (l ? -60 : 60), .7f)); lead = r; yield return .75f; m.Run(Lane(m, A0 + (l ? 60 : -60), .62f)); yield return .4f; lead = m; yield return .55f; sun.Run(Beam(sun, .8f, 2)); lead = sun; yield return 1.05f; sky.Run(Dive(sky, .62f, 4, 1)); lead = sky; r.Run(Lane(r, A0, .8f)); yield return .55f; sun.Run(Beam(sun, .7f, 1)); yield return .5f; yield return Join(sky.x, 1.4f);
        }
        IEnumerator RainWalk()
        {   // one on the ceiling, one on the floor: keep to the dry place, and jump there
            bool l = bead.cx > Mid; float A0 = l ? L0 + 150 : L1 - 150, B0 = l ? L1 - 150 : L0 + 150; int d = l ? 1 : -1; var road = Road(.6f); yield return Split(("floor", A0), (l ? "right" : "left", 250), ("ceil", l ? L0 + 100 : L1 - 100), ("ceil", l ? L1 - 100 : L0 + 100)); var (r, sun, m, sky) = (four[0], four[1], four[2], four[3]); float gap = Clx(bead.cx - d * Rand(60, 160), 200);
            m.Run(Rain(m, d, 640, gap)); lead = m; After(.9f, () => { if (split) sun.Run(Beam(sun, .75f, 1)); }); yield return Abs(gap - m.x) / 640 + .1f; r.Run(Lane(r, B0, .7f)); yield return 1.2f; m.Run(Fold(m)); lead = sky; gap = Clx(gap + (gap < Mid ? 1 : -1) * Rand(200, 260), 200); sky.Run(Rain(sky, -d, 700, gap)); yield return Abs(gap - sky.x) / 700 + .1f; r.Run(Lane(r, A0, .7f)); yield return 1.1f; Off(road); sky.Run(Dive(sky, .6f, 0, 1)); yield return .95f; yield return Join(sky.x, 1.35f);
        }
        IEnumerator Turns()
        {   // one in each hanging mirror; they fire in turn, then come down in the same order
            var at = mirrors.FindAll(m => m.high && !m.gone); while (at.Count > 4) at.RemoveAt(UnityEngine.Random.Range(0, at.Count)); at.Sort((a, b) => a.x.CompareTo(b.x)); if (Rnd() < .5f) at.Reverse(); var spots = new (string, float)[4]; for (int i = 0; i < 4; i++) { var m = at[i % at.Count]; spots[i] = ("mirror", mirrors.IndexOf(m)); m.glow = 1.6f; } yield return Split(spots); yield return .15f;
            for (int i = 0; i < 4; i++) { four[i].Run(Beam(four[i], .72f, i % 2, .26f)); lead = four[i]; yield return .5f; } yield return .75f; for (int i = 0; i < 4; i++) { four[i].floats = false; four[i].Run(Dive(four[i], .6f, 0, i == 3 ? 1.2f : .55f)); lead = four[i]; yield return i == 1 ? .95f : .55f; } yield return .4f; yield return Join(four[3].x, 1.3f);
        }
        /// Four spokes of light from a pendant, each carried round the inside of the room by a knight at a run. Keep between them; it turns back.
        IEnumerator Spin(float X, float Y, (float turn, float speed)[] swings)
        {
            var hub = new Vector2(X, Y); gem = hub; gemA = 0; float a0 = Atan2(bead.cy - Y, bead.cx - X); a0 = Clamp(a0, PI / 2 - .5f, PI / 2 + .5f); float turn = a0 + PI / 4; var all = new List<Ray>(); for (int i = 0; i < 4; i++) { var b = four[i]; int k = i; b.to.sword = -1.5f; b.to.lens = b.to.fan = 1; b.to.lean = .3f; b.to.air = 0; b.floats = false; var r = AddRay(20, () => { float a = turn + k * PI / 2; return Trace(X + Cos(a) * 26, Y + Sin(a) * 26, a); }, 1.1f, 1); r.tint = Color.Lerp(Color.white, Spec[i], .55f); r.order = -2; all.Add(r); }
            void Carry(float ease, int dir) { for (int i = 0; i < 4; i++) { var b = four[i]; float a = turn + i * PI / 2, dx = Cos(a), dy = Sin(a), kx = dx > 0 ? (L1 - X) / dx : dx < 0 ? (L0 - X) / dx : 1e9f, ky = dy > 0 ? (GY - Y) / dy : dy < 0 ? (RoadY - 40 - Y) / dy : 1e9f; string side = ky < kx ? dy > 0 ? "floor" : "ceil" : dx > 0 ? "right" : "left"; float px = X + dx * Min(kx, ky), py = Y + dy * Min(kx, ky); var q = side == "floor" || side == "ceil" ? new Vector2(Clx(px, 50), side == "floor" ? GY - 88 : RoadY + 48) : new Vector2(side == "left" ? L0 + 88 : L1 - 88, Clamp(py, RoadY + 90, GY - 60)); b.feet = FeetOn(side); b.x += (q.x - b.x) * ease; b.y += (q.y - b.y) * ease; if (dir != 0) b.f = -dir; } }   // clockwise on the screen is to the left along the floor
            foreach (var m in mirrors) m.glow = .8f; Sfx("charge"); for (float t = 0; t < 1.1f; t += F) { Carry(U.Damp(9, 1 / 60f), 0); yield return null; } foreach (var r in all) Light(r, .5f); Shake(6, .4f); Sfx("laser", 1.2f);
            foreach (var (by, speed) in swings) { float left = Abs(by), sp = 0; int d = by > 0 ? 1 : -1; while (left > 0) { sp = Min(speed, sp + speed * 3 * F); float q = Min(left, Min(sp, .12f + left * 3) * F); left -= q; turn += d * q; Carry(U.Damp(22, 1 / 60f), d); yield return null; } foreach (var r in all) r.t = 0; Sfx("tick", 1, .6f); fx.Ring(X, Y, 20, 120, .35f, Pale); for (float t = 0; t < .38f; t += F) { Carry(.3f, 0); yield return null; } }
            foreach (var r in all) Off(r); gem = null; Sfx("crystalBreak"); Shards(X, Y, 24, 420);
        }
        IEnumerator Wheel()
        {
            float X = Clamp(bead.cx, L0 + 420, L1 - 420); yield return Split(("floor", X - 260), ("left", 200), ("ceil", X), ("floor", X + 260)); int d = Rnd() < .5f ? -1 : 1; lead = four[0]; yield return Spin(X, GY - 312, new[] { (d * .5f, .45f), (-d * 1.05f, .55f), (d * .95f, .62f) }); float best = 1e9f; Body last = four[0]; foreach (var b in four) { b.Look(bead.cx, bead.cy); b.to.air = 1; if (Abs(b.x - X) < best) { best = Abs(b.x - X); last = b; } } yield return Join(X, 1.7f);
        }

        // ================================================================= the last act: always the same round, and the colours say everything again after it
        IEnumerator Column()
        {   // one, two; three, four: from the same wall, along the same line
            beat++; yield return Land(W); bool l = bead.cx > Mid; float A0 = l ? L0 + 150 : L1 - 150, B0 = l ? L1 - 150 : L0 + 150; int d = l ? 1 : -1; yield return Fold(W, .16f); split = true; for (int i = 0; i < 3; i++) { var b = four[i]; Set(b, "floor", A0 - d * (24 + i * 24)); b.f = d; b.a = 0; b.Settle(); b.to.sword = .1f; b.to.crouch = 1; b.Run(Unfold(b)); } Set(W, "floor", A0); W.f = d; W.Run(Unfold(W)); lead = W;
            var at = new[] { .68f, .68f + .7f, .68f + 1.75f, .68f + 2.45f }; WarnLine(A0, GY - 38, B0, GY - 38, 54, .68f); Sfx("charge"); for (int i = 0; i < 3; i++) { var b = four[i]; After(at[i + 1] - .66f, () => { if (!split) return; WarnLine(b.x, GY - 38, B0, GY - 38, 54, .66f); b.Run(Lane(b, B0 + d * (i_(b) * 20), .66f, false)); if (W.a <= 0) lead = b; }); } yield return Lane(W, B0, .68f, false); yield return .1f; yield return Fold(W, .2f); yield return at[3] - .68f - .7f + 1.2f;
            foreach (var b in four) if (b.a > 0) b.Run(Fold(b)); lead = W; Set(W, "floor", B0); yield return Unfold(W); split = false; Settle(); to.open = .7f; to.lens = .1f; yield return .75f; Settle();
        }
        int i_(Body b) => b.hue;
        IEnumerator Rainfall()
        {   // it runs the road; its colours let go of it one at a time, over Bead
            beat++; yield return Land(W); var road = Road(.6f); int dir = cx < Mid ? 1 : -1; to.lean = .8f; yield return Go(W, "ceil", dir > 0 ? L0 + 100 : L1 - 100, 1200); split = true; W.Run(Rain(W, dir, 520, -999)); yield return .25f;
            for (int i = 0; i < 4; i++) { var b = four[i]; b.a = 0; Set(b, "ceil", Clx(bead.cx, 130)); b.Settle(); b.Run(Fallen(b)); yield return i == 1 ? .95f : .62f; } while (W.Busy) yield return null; Off(road); yield return .2f; W.Look(bead.cx, 0); float X = Clx(bead.cx, 130); if (Abs(X - cx) > 320) yield return Leg(W, X + Sign(cx - X) * 290, cy, 1150); yield return Dive(W, .55f, 4, 1.15f); split = false; foreach (var b in four) b.a = 0;
        }
        IEnumerator Fallen(Body b) { b.a = 1; b.flash = .1f; Sfx("phase", .6f); yield return Dive(b, .6f, 0, .5f); yield return Fold(b); }
        IEnumerator Crossfire()
        {   // two on each wall; four beams, a beat apart, by way of the mirrors, and the white one overhead all the while
            beat++; yield return Land(W); split = true; Set(four[0], "left", 330); Set(four[1], "right", 170); Set(four[2], "left", 170); Set(four[3], "right", 330); var row = new[] { four[1], four[2], four[3], four[0] }; foreach (var b in row) { b.a = 0; b.Settle(); b.Run(Unfold(b)); } var road = Road(.5f); int dir = cx < Mid ? 1 : -1; to.lean = .8f; W.Run(Across(dir)); yield return .3f;
            for (int i = 0; i < 4; i++) { row[i].Run(Beam(row[i], .68f, 1 + i % 2, .28f)); yield return i == 1 ? .85f : .5f; } yield return .78f; foreach (var b in row) b.Run(Fold(b)); while (W.Busy) yield return null; Off(road); yield return Dive(W, .5f, 4, 1.15f); split = false;
        }
        IEnumerator Across(int dir) { yield return Go(W, "ceil", dir > 0 ? L0 + 100 : L1 - 100, 1000); W.to.lean = .8f; yield return Go(W, "ceil", dir > 0 ? L1 - 300 : L0 + 300, 420); W.Look(bead.cx, 0); W.to.lean = 0; }
        IEnumerator LastWheel()
        {   // the same wheel, quicker, with the white one for a hub; then the hub falls
            beat++; float X = Clamp(bead.cx, L0 + 420, L1 - 420), Y = GY - 330; yield return Split(("floor", X - 260), ("left", 200), ("ceil", X), ("floor", X + 260)); lead = W; W.feet = 0; W.floats = true; W.x = X; W.y = Y; Settle(); to.air = p.air = 1; to.sword = p.sword = 1.57f; to.lens = to.fan = 1; W.Run(Unfold(W)); int d = Rnd() < .5f ? -1 : 1; yield return Spin(X, Y, new[] { (d * .52f, .5f), (-d * 1.05f, .62f), (d * 1.05f, .72f) }); foreach (var b in four) b.Run(Fold(b)); W.floats = false; yield return Dive(W, .6f, 6, 0); split = false; to.kneel = to.open = 1; to.sword = 1.4f; W.stuck = true; yield return 2.1f; Settle(); yield return .2f;
        }

        // ================================================================= phases
        protected override void OnPhase(int n) { if (n == 2) { Interrupt(Awaken()); Chain("cross"); } if (n == 3) { speedMul *= 1.05f; beat = 0; Interrupt(Shatter()); } }
        IEnumerator Awaken()
        {   // the light goes out of the room and into it; it opens like a hand of cards; the standing mirrors fall to thorns and new ones come down
            guarded = noStagger = true; yield return Land(W); to.kneel = 1; to.sword = 1.4f; to.lens = 0; Sfx("crystalBreak"); Shake(6, .6f); g.SlowMo(.3f, .4f); Mood("#5a4fb0", .12f, .7f); int l = Tile(L0), r = Tile(L1 - 1), ty = FloorTy - 1; Warn(L0, GY - 26, 96, 26, 1.7f); Warn(L1 - 96, GY - 26, 96, 26, 1.7f); if (cx < L0 + 260 || cx > L1 - 260) { to.kneel = 0; yield return Fly(W, Clx(cx, 260), GY - 88, .4f, 50); } yield return .7f;
            to.kneel = 0; to.lens = to.arm = to.fan = 1; to.sword = -1.6f; lookPhase = 2; Sfx("charge", 1.2f); yield return .45f; split = true; for (int i = 0; i < 4; i++) { var b = four[i]; b.x = b.ox = cx; b.y = b.oy = cy; b.feet = b.turn = 0; b.f = W.f; b.a = 1; b.Settle(); b.p = b.to = p; float s = i < 2 ? i - 2 : i - 1; b.Run(Fly(b, Clx(cx + s * 92, 60), cy - Abs(s) * 6, .4f, 20, "out")); }
            Sfx("bossRoar", 1.4f); Sfx("laser"); Shake(10, .8f); g.cam.Punch(1); g.hud.Flash(Color.white.A(.5f), .4f); var q = W.Lens; foreach (var c in Spec) fx.Ring(q.x, q.y, 10, Rand(260, 420), .8f, c); Shards(q.x, q.y, 26, 520); Mood("#b9aef6", .74f, 1); Wide(1.28f); yield return .55f;
            foreach (var m in mirrors) if (!m.high) { m.gone = true; m.pic.enabled = m.gleam.enabled = false; Shards(m.x, GY - 130, 34, 420); } Sfx("crystalBreak", 1.3f, .8f); Carve(l, ty, 3, 1, '^'); Carve(r - 2, ty, 3, 1, '^'); foreach (float X in new[] { .1f, .5f, .9f }) { Hang(L0 + arena.w * X, X == .5f ? HighY - 26 : HighY + 34, true); var m = mirrors[mirrors.Count - 1]; m.from = arena.y - 200; m.t = 0; } Shelve(); yield return .7f; foreach (var b in four) b.Run(Fold(b)); yield return .2f; split = false; foreach (var b in four) b.a = 0; Settle(); guarded = noStagger = false;
        }
        void Shelve()
        {   // the wood is gone; two panes of glass hang lower and nearer the middle
            for (int X = Tile(L0); X <= Tile(L1 - 1); X++) for (int Y = Tile(RoadY); Y < FloorTy - 1; Y++) if (room.In(X, Y) && room.g[X, Y] == '=') Carve(X, Y, 1, 1, ' '); int n = Tile(arena.w); foreach (float k in new[] { .3f, .7f }) { int tx = Tile(L0) + Mathf.RoundToInt(n * k) - 2, ty = FloorTy - 4; Carve(tx, ty, 5, 1, '='); glassy.Add(new Shelf { tx = tx, ty = ty, pic = Art.Put(g.actors, A + "shelf", Art.Prop + 3, U.W(tx * 32 + 80, ty * 32 + 10)) }); }
        }
        IEnumerator Shatter()
        {   // all four back into one, too much for it; the armour goes, and the only light in the room is its heart
            guarded = noStagger = true; if (phase < 3 || lookPhase < 2) { lookPhase = 2; } yield return Land(W); split = true; for (int i = 0; i < 4; i++) { var b = four[i]; Set(b, "floor", Clx(cx + new[] { -430, -240, 240, 430 }[i], 60)); b.y -= i is 1 or 2 ? 170 : 40; b.a = 0; b.Settle(); b.to.air = 1; b.Run(Unfold(b)); } to.lens = to.arm = to.fan = 1; to.sword = -1.6f; to.lean = -.5f; Sfx("charge", 1.3f, .7f); tele = .9f; yield return .4f; foreach (var b in four) b.Run(Into(b, cx)); Mood("#ffffff", 1.4f, .3f, .4f); yield return .32f;
            split = false; lookPhase = 3; Sfx("bossRoar", 1.4f, .9f); Sfx("crystalBreak", 1.3f); Sfx("explode"); Shake(12, 1); g.SlowMo(.3f, .5f); fx.Bits(cx, y + 50, 40, Jet, 620, -1.57f, TAU, .4f, 1.3f); Shards(cx, y + 50, 40, 600); foreach (var c in Spec) fx.Ring(cx, y + 50, 20, Rand(300, 480), .9f, c); g.hud.Flash(Color.white.A(.8f), .5f); g.cam.Punch(1); if (DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .35f; Mood("#a79df0", .4f, 1.2f); yield return .55f; Settle(); guarded = noStagger = false; yield return .15f;
        }
        int lookPhase = 1;
        protected override void OnInterrupt()
        {
            if (W == null) return; foreach (var b in rays) Off(b); gem = null; timers.Clear(); foreach (var k in marks) if (k.kind != "spike") k.life = 0; foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; if (split || lead != W) foreach (var b in four) if (b.Here) Shards(b.x, b.y, 10, 360);
            if (lead != W) { W.x = lead.x; W.y = lead.y; W.feet = lead.feet; lead = W; } split = false; foreach (var b in four) { b.Run(null); b.a = 0; b.floats = b.stuck = false; } W.Run(null); W.a = 1; W.floats = false; guarded = noStagger = false; noPhysics = true; tele = 0; Settle(); W.x = Clx(W.x, 50); W.y = Clamp(W.y, RoadY + 48, GY - 88);
        }
        protected override IEnumerator Staggered() { stunned = true; to.kneel = to.open = 1; to.sword = 1.45f; to.lens = 0; Sfx("bossHit", 1.4f); Sfx("crystalBreak"); g.SlowMo(.3f, .35f); Shake(8); Shards(cx, y + 30, 20, 460); if (y + h < GY - 4 || feet != 0) yield return Fly(W, Clx(cx, Edge), GY - 88, .3f, 0, "in", "floor"); stunned = true; yield return cfg.staggerTime; stunned = false; Settle(); yield return .25f; }
        protected override void OnDeath()
        {   // one at a time the colours get up out of it and go
            OnInterrupt(); hittable = false; foreach (var q in prisms) { Break(q, false); Drop(q); } prisms.Clear(); feet = 0; W.x = Clx(W.x, 120); W.y = GY - 88; to.kneel = to.open = to.lens = to.fan = 1; to.sword = 1.45f; g.cam.focus = new Vector2(cx, cy - 60); g.cam.focusZoom = .8f; for (int i = 0; i < 4; i++) { var b = four[i]; b.x = W.x; b.y = W.y; b.feet = 0; b.f = W.f; b.a = 0; b.Settle(); b.to.lens = 0; b.to.sword = 1.2f; b.Run(Leave(b, .25f + i * .42f, (i - 1.5f) * 130)); } Unmood(2);
        }
        IEnumerator Leave(Body b, float t, float dx) { yield return t; b.a = 1; b.flash = .1f; b.to.air = 1; b.floats = true; Sfx("glint", 1, .7f + b.hue * .12f); fx.Ring(b.x, b.y, 20, 160, .5f, Spec[b.hue]); yield return Fly(b, b.x + dx, b.y - 330, 1.05f, 0, "in"); b.a = 0; Shards(b.x, b.y, 16, 300); }
        protected override void OnFinish() { g.cam.focus = null; Shards(cx, cy, 60, 700); foreach (var c in Spec) fx.Ring(cx, cy, 30, Rand(240, 460), 1.1f, c); Sfx("crystalBreak", 1.4f); g.hud.Banner("The Many Lights go free", "They leave through the cracks, a few at a time."); }

        // ================================================================= what the blow lands on
        Body Struck(Box q) { if (W.Here && q.Hits(W.Rect)) return W; if (split) foreach (var b in four) if (b.Here && q.Hits(b.Rect)) return b; return null; } Prism HitPrism(Box q) { if (Struck(q) != null) return null; foreach (var r in prisms) if (!r.dead && r.grow >= 1 && q.Hits(PrismBox(r))) return r; return null; }
        public override bool OnBonk(float dmg, int dir) { var a = bead.AttackBox(); if (a != null && mode == "fight") { var q = HitPrism(a.Value); if (q != null) { Chip(q); return true; } var b = Struck(a.Value); if (b != null) b.flash = .1f; } return hittable && base.OnBonk(dmg, dir); }
        public override bool Hittable => hittable || prisms.Count > 0 && mode == "fight";
        public override void Hurt(float dmg, int dir, string src)
        {
            if (mode != "fight") return; Box? b = null; if (src is "comet" or "pound") b = bead.m.b; else if (src == "spell") foreach (var e in g.ents) if (e is Shot s && s.friendly && !s.dead && HitPrism(s.Rect()) != null) { b = s.Rect(); break; }
            if (b != null) { var q = HitPrism(b.Value); if (q != null) { Chip(q); if (src == "comet") Break(q, true); return; } } if (hittable) base.Hurt(W.stuck || split && Array.Exists(four, q => q.stuck && q.flash > 0) ? dmg * 1.6f : dmg, dir, src);   // on its knees it breaks more easily
        }

        // ================================================================= the puppet
        /// How it stands. sword: blade angle, 0 straight ahead, + down. floor: how far the ground is below its feet, in units (negative). run, ph: how much it is running, and where in the stride.
        struct Pose { public float sword, crouch, lean, arm, lens, open, kneel, air, fan, floor, run, ph; public static readonly Pose Rest = new Pose { sword = .9f, lens = .34f, fan = .8f }; public float Drop => crouch * .5f + kneel * 1.02f + open * .1f; }
        class Puppet
        {
            public readonly Rig r; readonly Dictionary<string, Transform> t = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> s = new Dictionary<string, SpriteRenderer>(); readonly Transform[] rays = new Transform[7]; readonly float[] rayK = new float[7]; string lid = "";
            static readonly float[] RA = { -66, -40, -14, 14, 42, 70, 98 }; static readonly int[] RI = { 3, 0, 1, 2, 4, 5, 6 };
            readonly string art; public Puppet(Rig r, string art = A) { this.r = r; this.art = art; int n = 0; foreach (Transform c in r.root) { string k = c.name.Substring(c.name.LastIndexOf('.') + 1); if (c.name.EndsWith("heart.glow")) k = "heartglow"; if (c.name.EndsWith("lens.glow")) k = "lensglow"; if (k.StartsWith("ray") && n < 7) { rayK[RI[n]] = n == 5 ? .86f : 1; rays[RI[n++]] = c; } else { t[k] = c; s[k] = c.GetComponent<SpriteRenderer>(); } } }
            public void Kill() { if (r.root) Kit.Kill(r.root.gameObject); }
            static Vector2 Rot(Vector2 v, float d) { float a = d * Mathf.Deg2Rad, c = Mathf.Cos(a), q = Mathf.Sin(a); return new Vector2(v.x * c - v.y * q, v.x * q + v.y * c); }
            static readonly Vector2 Hip = new Vector2(0, 2.7f), Neck = new Vector2(-.067f, 4.77f), LensC = new Vector2(-.373f, 5.547f), FS = new Vector2(-.827f, 4.56f), BS = new Vector2(.613f, 4.56f);
            static float LeanDeg(in Pose p) => p.lean * 11 + p.kneel * 9 + p.open * 6; static float HeadDeg(in Pose p) => LeanDeg(p) * .4f + p.open * 13 + p.kneel * 6 - p.lens * 3; static Vector2 HipAt(in Pose p) => Hip + new Vector2(-p.lean * .16f + p.kneel * .1f, -p.Drop); static Vector2 Up(in Pose p, Vector2 v) => HipAt(p) + Rot(v - Hip, LeanDeg(p)); static Vector2 Head(in Pose p, Vector2 v) => Up(p, Neck) + Rot(v - Neck, HeadDeg(p));
            public static Vector2 LensAt(in Pose p) => Head(p, LensC);
            static Vector2 Hand(in Pose p) { float a = p.sword, ha = a * .8f + .5f, k = Mathf.InverseLerp(1.15f, 1.45f, a) * Mathf.InverseLerp(2.2f, 1.7f, a) * (1 - p.air); ha = Mathf.Lerp(ha, .42f, k); float d = 1.32f + .42f * Mathf.Clamp01(p.lean) * (1 - k); return Up(p, FS) + new Vector2(-Mathf.Cos(ha), -Mathf.Sin(ha)) * d; }
            const float Blade = 4.8f; static float Short(in Pose p, Vector2 hand) { float dn = Mathf.Sin(p.sword) * Blade; return dn <= .1f ? 1 : Mathf.Clamp((hand.y - p.floor + .12f) / dn, .5f, 1); }
            public static Vector2 GripAt(in Pose p) => Hand(p); public static Vector2 TipAt(in Pose p) { var q = Hand(p); return q + new Vector2(-Mathf.Cos(p.sword), -Mathf.Sin(p.sword)) * Blade * Short(p, q); }
            void Put(string n, Vector2 at, float rot) { if (!t.TryGetValue(n, out var q)) return; q.localPosition = at; q.localRotation = Quaternion.Euler(0, 0, rot); }
            static float Down(Vector2 d) => Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;
            /// Two bones from a towards b, the joint pushed to one side. Returns where the end really is.
            Vector2 Limb(string up, string lo, Vector2 a, Vector2 b, float l1, float l2, float bend) { var d = b - a; float L = Mathf.Clamp(d.magnitude, .3f, l1 + l2 - .01f); d = d.normalized; b = a + d * L; float c = (l1 * l1 + L * L - l2 * l2) / (2 * L), hh = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - c * c)); var j = a + d * c + new Vector2(-d.y, d.x) * hh * bend; Put(up, a, Down(j - a)); Put(lo, j, Down(b - j)); return b; }
            void Swap(string n, string pic) { var q = Art.Get(art + pic); if (s.TryGetValue(n, out var z) && z.sprite != q) z.sprite = q; } void Show(string n, bool on) { if (s.TryGetValue(n, out var z)) z.enabled = on; }
            public void Set(Pose p, int look, float flow, float fall, float time, Vector2 eye, bool shut, bool ghost)
            {
                float br = Mathf.Sin(time * 2.1f) * (1 - p.air); p.lean += br * .035f; var hip = HipAt(p); float lean = LeanDeg(p), sway = Mathf.Sin(time * 1.6f);
                Put("torso", hip, lean); Put("skirt", hip + new Vector2(0, .02f), lean * .4f + sway * .8f - flow * .12f); Put("heartglow", Up(p, new Vector2(-.04f, 3.97f)), lean); Put("heart", Up(p, new Vector2(-.04f, 3.97f)), lean); if (t.TryGetValue("heart", out var ht)) ht.localScale *= 1.25f;
                // legs: planted feet on the ground, trailing ones in the air
                float wide = p.crouch * .34f + Mathf.Abs(p.lean) * .3f; Vector2 ff = new Vector2(-.36f - wide - p.kneel * .5f, .24f), bf = new Vector2(.42f + wide * 1.1f + p.kneel * 1.05f, .24f); var af = hip + new Vector2(-.1f - p.crouch * .25f, -2.0f + p.crouch * .5f) + Rot(new Vector2(flow * .006f, 0), 0); var ab = hip + new Vector2(.72f + flow * .008f, -1.95f + p.crouch * .3f); ff = Vector2.Lerp(ff, af, p.air); bf = Vector2.Lerp(bf, ab, p.air);
                if (p.run > .01f) { Vector2 Step(float a) => new Vector2(-Mathf.Sin(a) * .95f - .1f, .24f + Mathf.Max(0, Mathf.Cos(a)) * .62f); ff = Vector2.Lerp(ff, Step(p.ph), p.run); bf = Vector2.Lerp(bf, Step(p.ph + Mathf.PI) + new Vector2(.12f, 0), p.run); }   // at a run
                ff = Limb("thigh", "shin", hip + new Vector2(-.307f, -.06f), ff, 1.187f, 1.213f, -1); bf = Limb("thigh2", "shin2", hip + new Vector2(.347f, -.06f), bf, 1.187f, 1.213f, -1); Put("foot", ff, p.air * 24); Put("foot2", bf, p.air * 38 + p.kneel * 42);
                // the cape
                float len = Mathf.Clamp((Up(p, BS).y - p.floor) / 4.62f, .5f, 1); Vector2 cp = Up(p, new Vector2(.44f, 4.6f)); Put("cape1", cp, 3 + sway * 2 + flow * .8f + fall + p.crouch * 14 + p.kneel * 16); Put("cape2", cp + new Vector2(-.08f, 0), sway * 1.4f + Mathf.Sin(time * 2.3f + 1) * 1.5f + flow * .55f + fall * .8f + p.crouch * 5 + p.kneel * 5); if (t.TryGetValue("cape1", out var c1)) c1.localScale = new Vector3(1, len, 1); if (t.TryGetValue("cape2", out var c2)) c2.localScale = new Vector3(1, len, 1);
                // far arm and its mirror
                var bs = Up(p, BS); float ar = p.arm; var hand = bs + Rot(new Vector2(Mathf.Lerp(.5f, -1.75f, ar), Mathf.Lerp(-1.45f, .3f, ar) + sway * .03f), lean * .5f); hand = Limb("upper2", "fore2", bs, hand, .933f, .92f, 1); Put("buck", hand, Mathf.Lerp(196 + sway * 2, 42, Mathf.SmoothStep(0, 1, ar))); Put("paul2", bs + new Vector2(.09f, .04f), lean + ar * 10);
                // head: hood, lens, iris, shutters, crown
                float hd = HeadDeg(p) + br * .6f; Put("hood", Head(p, Neck), hd); var lc = LensAt(p); Put("lens", lc, hd); Put("crack", lc, hd); Put("lensglow", lc, 0); Put("lid", lc, hd); if (t.TryGetValue("iris", out var ir)) { ir.localPosition = lc + eye * (.24f * (1 - p.lens * .4f)); ir.localRotation = Quaternion.Euler(0, 0, hd); ir.localScale = new Vector3(1 + p.lens * .1f, 1, 1) * (1.05f - Mathf.Clamp01(p.lens - .6f) * .9f); }
                string want = shut || p.lens < .08f ? "lid0" : p.lens < .26f ? "lid1" : p.lens < .68f ? look > 1 && p.lens > .42f ? "" : "lid" : ""; if (want != lid) { lid = want; Show("lid", want != ""); if (want != "") Swap("lid", want); } Show("iris", want != "lid0"); Show("crack", look > 1 && want != "lid0"); if (s.TryGetValue("lensglow", out var lg)) lg.color = Color.white.A(Mathf.Clamp01(p.lens * p.lens * .9f) * (ghost ? .5f : 1)); if (s.TryGetValue("heartglow", out var hg)) hg.color = Color.white.A(ghost ? .2f : look > 2 ? .85f : look > 1 ? .5f : .22f + p.lens * .25f);
                var cc = Head(p, new Vector2(-.227f, 5.587f)); for (int i = 0; i < 7; i++) { if (!rays[i]) continue; float a = Mathf.Lerp(62 + i * 9, RA[i] * Mathf.Lerp(.86f, 1.06f, p.fan), Mathf.Clamp01(p.fan * 1.6f)) + Mathf.Sin(time * 1.3f + i) * 1.4f, q = -a + hd; rays[i].localPosition = cc + Rot(new Vector2(0, .5f + p.fan * .13f + (p.fan > .9f ? Mathf.Sin(time * 30 + i * 2) * .012f : 0)), q); rays[i].localRotation = Quaternion.Euler(0, 0, q); rays[i].localScale = Vector3.one * rayK[i] * (look > 2 && i % 3 == 1 ? .55f : 1); rays[i].gameObject.SetActive(!(look > 2 && i == 5)); }
                // sword arm
                var fs = Up(p, FS); var h = Hand(p); h = Limb("upper", "fore", fs, h, .933f, .92f, 1); float sd = p.sword * Mathf.Rad2Deg; Put("sword", h, sd); Put("fist", h, sd * .8f - 20); if (t.TryGetValue("sword", out var sw)) sw.localScale = new Vector3(Short(p, h), 1, 1); Put("paul", fs + new Vector2(-.013f, .053f), lean + Mathf.Clamp(-p.sword, 0, 1.6f) * -9);
                Swap("torso", look > 2 ? "torso3" : "torso"); Swap("paul", look > 2 ? "paulb" : "paul"); Swap("cape1", look > 2 ? "cape3" : "cape1"); Show("heart", look > 2); Show("cape2", look < 3);
            }
        }
        /// The sword's own path over the last tenth of a second, as a ribbon of colours.
        class Swoosh
        {
            const int N = 48; struct S { public Vector3 a, b; public float t, k; } readonly S[] q = new S[N]; readonly Mesh m = new Mesh(); readonly MeshRenderer r; readonly Vector3[] v = new Vector3[N * 2]; readonly Color[] c = new Color[N * 2]; readonly Vector2[] uv = new Vector2[N * 2]; float now;
            public Swoosh(Transform parent, Material mat) { m.MarkDynamic(); var tri = new int[(N - 1) * 6]; for (int i = 0; i < N - 1; i++) { int a = i * 2, o = i * 6; tri[o] = a; tri[o + 1] = a + 1; tri[o + 2] = a + 2; tri[o + 3] = a + 1; tri[o + 4] = a + 3; tri[o + 5] = a + 2; uv[a] = new Vector2(i * .1f, .04f); uv[a + 1] = new Vector2(i * .1f, .98f); } uv[N * 2 - 2] = new Vector2(N * .1f, .04f); uv[N * 2 - 1] = new Vector2(N * .1f, .98f); m.vertices = v; m.uv = uv; m.colors = c; m.triangles = tri; r = Art.Mesh(parent, m, mat, Art.Actor + 3, "swoosh"); }
            public void Kill() { if (r) Kit.Kill(r.gameObject); }
            public void Fade() { for (int i = 0; i < N; i++) q[i].k = 0; }
            public void Add(float was, Pose p, Func<Vector2, Vector2> at, float dt) { float to = p.sword, d = Mathf.Abs(to - was); now += dt; int n = d > .02f ? 5 : 1; for (int j = 1; j <= n; j++) { for (int i = N - 1; i > 0; i--) q[i] = q[i - 1]; p.sword = Mathf.Lerp(was, to, j / (float)n); Vector2 h = Puppet.GripAt(p), e = Puppet.TipAt(p), a = at(Vector2.Lerp(h, e, .42f)), b = at(e); q[0] = new S { a = U.W(a.x, a.y), b = U.W(b.x, b.y), t = now, k = Mathf.Clamp01((d - .1f) * 5) }; } }
            public void Show(float age) { bool on = false; for (int i = 0; i < N; i++) { float k = q[i].k * Mathf.Clamp01(1 - (now - q[i].t) / .13f); on |= k > .01f; v[i * 2] = q[i].a; v[i * 2 + 1] = q[i].b; c[i * 2] = Color.white.A(k * .35f); c[i * 2 + 1] = Color.white.A(k * .95f); } r.enabled = on; if (!on) return; m.vertices = v; m.colors = c; m.RecalculateBounds(); }
        }
        float blinkT = 3; SpriteRenderer aura;
        void Show(Body b, float dt)
        {
            var r = b.me.r; bool on = b.a > .01f; if (r.root.gameObject.activeSelf != on) r.root.gameObject.SetActive(on); if (!on) { b.turn = b.feet; return; } b.turn = Mathf.LerpAngle(b.turn, b.feet, U.Damp(14, dt)); r.Pose(dt); var q = Quaternion.Euler(0, 0, b.turn); float e = Mathf.Clamp01(b.a); r.root.localRotation = q; r.root.position = (Vector3)U.W(b.x, b.y) - q * new Vector3(0, 2.75f * b.small, 0); r.root.localScale = new Vector3((b.f < 0 ? 1 : -1) * Mathf.Max(.03f, e), 1 + (1 - e) * .12f, 1) * b.small;
            r.Tint(inMirror ? Color.Lerp(new Color(.5f, .48f, .74f), Color.Lerp(Color.white, Spec[b.hue], .3f), b.p.lens) : b.tint); r.Paint(b.flash > .03f || e < .8f ? Art.Flash : inMirror && b.p.lens < .35f ? null : Art.Unlit); b.me.Set(b.p, 1, b.flow, b.fall, age + b.hue * 3, Eye(b), blinkT < 0 && b.p.lens < .5f, false); if (b.lamp) { b.lamp.intensity = inMirror ? b.p.lens > .3f ? .3f + b.p.lens * 1.1f : .1f : .3f + b.p.lens * .5f; b.lamp.pointLightOuterRadius = inMirror ? 3.4f : 6; }
            if (b.pane.enabled) { var m = mirrors[b.hue]; b.pane.transform.position = U.W(m.x, m.high ? m.Y : GY - 112); b.pane.transform.rotation = m.pic.transform.rotation; var s = PaneSize(m) * .97f; var z = r.root.lossyScale; b.pane.transform.localScale = new Vector3(s.x / Mathf.Abs(z.x), s.y / z.y, 1); }
        }
        Vector2 Eye(Body b) { var l = b.Lens; float dx = (bead.cx - l.x) / 200, dy = (l.y - bead.cy) / 260, r = -b.feet * Mathf.Deg2Rad, X = dx * Mathf.Cos(r) - dy * Mathf.Sin(r), Y = dx * Mathf.Sin(r) + dy * Mathf.Cos(r); return new Vector2(Mathf.Clamp(X * (b.f < 0 ? 1 : -1), -1, 1), Mathf.Clamp(Y, -1, 1)); }
        protected override void Draw(float dt)
        {
            if (W?.me == null) return; bool on = W.a > .01f; if (rig.root.gameObject.activeSelf != on) rig.root.gameObject.SetActive(on); blinkT -= dt; if (blinkT < -.1f) blinkT = Rand(1.6f, 5); float e = Mathf.Clamp01(W.a); body.localScale = Vector3.Scale(body.localScale, new Vector3(Mathf.Max(.03f, e), 1 + (1 - e) * .12f, 1)); if (e < 1 && on) rig.Paint(Art.Flash); else if (phase > 2 && flashT <= 0) rig.Paint(Art.Unlit); if (!aura) aura = Art.Put(g.actors, "fx/soft", Art.Actor - 2, default, 5.4f, 0, false); aura.enabled = on && lookPhase > 2; if (aura.enabled) { var l = W.At(new Vector2(-.04f, 3.97f)); aura.transform.position = U.W(l.x, l.y); aura.color = Pale.A(.17f + .04f * Sin(age * 5) + W.p.lens * .12f); }
            W.me.Set(W.p, lookPhase, W.flow, W.fall, age, Eye(W), blinkT < 0 && W.p.lens < .6f, false); if (W.lamp) { var l = W.Lens; W.lamp.transform.position = U.W(l.x, l.y); W.lamp.intensity = on ? (phase > 2 ? .8f : .25f) + W.p.lens * .9f : 0; W.lamp.pointLightOuterRadius = phase > 2 ? 9 : 6; } foreach (var b in four) Show(b, dt);
            foreach (var m in mirrors) { m.gleam.color = Color.white.A(Mathf.Clamp01(m.glow * .8f)); if (!m.high) continue; float s = Sin(age * 1.3f + m.x) * 1.6f; m.pic.transform.localRotation = Quaternion.Euler(0, 0, s); m.pic.transform.position = m.gleam.transform.position = U.W(m.x, m.Y); }
            foreach (var s in glassy) s.pic.transform.localScale = new Vector3(Mathf.Min(1, s.t * 5), Mathf.Min(1, s.t * 4), 1); starPic.enabled = star > .02f; if (starPic.enabled) { starPic.transform.position = U.W(Star.x, Star.y); starPic.transform.localRotation = Quaternion.Euler(0, 0, age * 140); starPic.transform.localScale = Vector3.one * (star * (2.3f + .2f * Sin(age * 30))); }
            foreach (var q in prisms) { float k = q.grow < 1 ? q.grow * 1.1f : 1, sh = q.flash > 0 ? Sin(age * 90) * .05f : 0, old = q.life - q.t < 1.5f ? .55f + .45f * Sin(age * 20) : 1; q.pic.transform.position = q.chip.transform.position = U.W(q.x, GY + 2) + Vector3.right * sh; q.pic.transform.localScale = new Vector3(.8f + .2f * k, k, 1); q.pic.sharedMaterial = q.flash > .04f || q.lit > 1.05f ? Art.Flash : Art.Lit; q.pic.color = Color.white.A(old); q.chip.enabled = q.hp < 3; q.halo.color = Color.Lerp(Rose, Mint, .5f + .5f * Sin(age * 2 + q.seed)).A(.2f + q.lit * .4f); }
            foreach (var m in marks) { float k = Mathf.Clamp01(m.age / m.life); var z = m.pic.transform; if (m.kind == "bud") { z.localScale = new Vector3(.35f + .3f * k, .1f + .14f * k, 1); z.position = U.W(m.x + Sin(age * 60) * k, GY + 2); } else if (m.kind == "spike") { float up = Mathf.Min(1, m.age / .06f), dn = Mathf.InverseLerp(1, .72f, k); z.localScale = new Vector3(1, up * dn, 1); } else { float f = Mathf.Clamp01(m.age / Mathf.Max(.01f, m.form)); z.localRotation = Quaternion.Euler(0, 0, -90); z.localScale = new Vector3(.3f + .7f * f, .3f + .7f * f, 1); z.position = U.W(m.x + (f >= 1 ? Sin(age * 70) * 1.4f : 0), m.y + 8 * f); m.pic.color = Color.white.A(.35f + .65f * f); } }
            bool gm = gem != null; gemPic.enabled = gemLine.enabled = gm; if (gm) { var v = gem.Value; float top = Ceil(v.x), Y = Lerp(top - 40, v.y, 1 - (1 - gemA) * (1 - gemA)); gemPic.enabled = !(W.Here && W.floats); gemPic.transform.position = U.W(v.x, Y); gemPic.transform.localRotation = Quaternion.Euler(0, 0, Sin(gemT * 1.4f) * 8); gemPic.transform.localScale = new Vector3(.75f + .25f * Abs(Cos(gemT * 2.2f)), 1, 1); gemLine.positionCount = 2; gemLine.SetPosition(0, U.W(v.x, top - 30)); gemLine.SetPosition(1, U.W(v.x, Y - 32)); }
            W.trail?.Show(age); foreach (var b in four) b.trail?.Show(age); silk.mainTextureOffset = new Vector2(-age * 3, 0); foreach (var b in rays) DrawRay(b);
        }
        void DrawRay(Ray b)
        {
            bool on = b.on; int n = on ? b.segs.Count : 0; float k = b.gone >= 0 ? 1 - b.gone / .12f : Mathf.Min(1, b.t * 16) * (1 + Mathf.Max(0, .5f - b.t * 5)), W = b.w / 32 * 1.35f * k * (1 + Sin(age * 60) * .07f);
            while (b.l.Count < n) { var l = Art.Thread(g.actors, .3f, Art.Actor + b.order); l.startColor = l.endColor = b.tint; l.sharedMaterial = silk; l.textureScale = new Vector2(.3f, 1); l.positionCount = 2; l.numCapVertices = 4; b.l.Add(l); } while (b.stars.Count < n) b.stars.Add(Art.Put(g.actors, A + "burst", Art.Actor + b.order + 1, default, 1, 0, false));
            for (int i = 0; i < b.l.Count; i++) { bool s = i < n; b.l[i].enabled = b.stars[i].enabled = s; if (!s) continue; var q = b.segs[i]; b.l[i].widthMultiplier = W; b.l[i].SetPosition(0, U.W(q.x, q.y)); b.l[i].SetPosition(1, U.W(q.z, q.w)); var z = b.stars[i].transform; z.position = U.W(q.z, q.w); z.localRotation = Quaternion.Euler(0, 0, age * 300 + i * 40); z.localScale = Vector3.one * (b.w / 22 * .8f * k * (1 + Sin(age * 50 + i) * .15f)); }
        }
    }
}
