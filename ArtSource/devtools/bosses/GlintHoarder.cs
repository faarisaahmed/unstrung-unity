using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Glint Hoarder, Who Kept Everything: a thin old crocodile that walks upright because everything it ever kept is roped
    /// to its back, and swims, because by now it owns enough to swim in. Every coin it throws bites into the floor, and every coin it throws, it wants back.
    [BossId("hoarder")]
    public class GlintHoarder : Boss
    {
        const string A_ = "boss/hoarder."; static readonly Color Gold = Palette.Css("#f3c04a"), Pale = Palette.Css("#fff0b0"), Hide = Palette.Css("#3a7b72"), Rose = Palette.Css("#ff5a84");
        static readonly string Mimic = DB.Minion("{\"id\":\"hoard_mimic\",\"name\":\"Pinched Purse\",\"hp\":30,\"dmg\":1,\"size\":[40,34],\"behavior\":\"mimic\",\"params\":{\"wake\":400,\"vx\":220,\"vy\":560,\"interval\":1.0},\"weight\":1,\"journal\":\"Somebody's purse, once. The Hoarder swallowed it whole and it learned the trade from inside.\",\"kills\":10}");
        /// Pixels forward of and above its feet. h: hinge of the jaw. a: near wrist. b: far wrist.
        class Pose
        {
            public float hx = 92, hy = 166, ang, jaw, ax = 44, ay = 92, bx = 60, by = 126, rear, sq, eye, lid, open, tail, fly, roll;
            public void Ease(Pose t, float k, float s) { void E(ref float v, float to, float q) => v += (to - v) * q; E(ref hx, t.hx, k); E(ref hy, t.hy, k); E(ref ang, t.ang, k); E(ref jaw, t.jaw, k); E(ref ax, t.ax, k); E(ref ay, t.ay, k); E(ref bx, t.bx, k); E(ref by, t.by, k); E(ref rear, t.rear, s); E(ref sq, t.sq, s); E(ref eye, t.eye, s); E(ref lid, t.lid, s); E(ref open, t.open, s); E(ref tail, t.tail, s); E(ref fly, t.fly, s); E(ref roll, t.roll, s); }
        }
        readonly Pose p = new Pose(), q = new Pose(); float rate = 12, barkT, blink, shakeT, walkPh, burn, lx, ly, spin, swim, swimTo, fin, finTo, heave, flood, drain, fallV, sunk; bool hidden, prowling, loose, soft, shy, finHot, grabbing, dimmed, riding; int stolen;
        class Heap { public float x, rise, hop, peek, shake; public bool real; public SpriteRenderer pic, eyes, shade; } readonly List<Heap> heaps = new List<Heap>(); readonly SpriteRenderer hill, jewel, bulge, finPic, shade, board; readonly List<SpriteRenderer> sea = new List<SpriteRenderer>(); UnityEngine.Rendering.Universal.Light2D heart;
        class Mark { public SpriteRenderer r; public float t, life; public Vector3 s; } readonly List<Mark> marks = new List<Mark>(); readonly List<Coin> coins = new List<Coin>();
        readonly Dictionary<string, List<SpriteRenderer>> parts = new Dictionary<string, List<SpriteRenderer>>(); readonly List<GameObject> mine = new List<GameObject>(); readonly SpriteRenderer[] links = new SpriteRenderer[26], stars = new SpriteRenderer[3];
        readonly Mesh beamMesh; readonly MeshRenderer beam; readonly SpriteRenderer flare, flare2; Vector2 beamA, beamB; float beamT;

        public GlintHoarder(Game g, Marker m) : base(g, m, new BossCfg { id = "hoarder", music = "boss_hoarder", w = 180, h = 130, stagger = 70, staggerWindow = 2.4f, staggerTime = 1.6f, glints = 400, introTime = 2, staged = true, meet = 7.4f, noPhysics = true, warn = new Color(1, .87f, .55f) })
        {
            if (dead) return; Flat(); cx0 = cx / 32; trigger = new Box(cx - 420, arena.y, 840, arena.h); loose = false;
            hill = Own(A_ + "hill", Art.Actor + 7); jewel = Own(A_ + "gem", Art.Actor + 8); finPic = Own(A_ + "fin", Art.Actor + 14); heart = Art.Lamp(g.actors, Gold, 0, 9); bulge = Own(A_ + "bulge", Art.Actor + 13); board = Own(A_ + "shield", Art.Actor + 2); for (float X = 0; X < g.room.w; X += 8) { var s = Own(A_ + "sea", Art.Actor + 12); sea.Add(s); } shade = Own(A_ + "shadow", Art.Actor - 2); for (int i = 0; i < 26; i++) links[i] = Own(A_ + "link", Art.Actor + 5); for (int i = 0; i < 3; i++) stars[i] = Own("shot/hoarder_star", Art.Actor + 9);
            flare = Own("fx/soft", Art.Actor + 17, false); flare2 = Own("fx/soft", Art.Actor + 17, false); Art.Tex("shot/hoarder_beam").wrapMode = TextureWrapMode.Repeat; beamMesh = new Mesh(); beamMesh.MarkDynamic(); beamMesh.vertices = new Vector3[4]; beamMesh.uv = new Vector2[4]; beamMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white }; beamMesh.triangles = new[] { 0, 1, 2, 2, 1, 3, 0, 2, 1, 2, 3, 1 }; beam = Art.Mesh(g.actors, beamMesh, Art.TexMat("shot/hoarder_beam"), Art.Actor + 16, "hoarder beam"); beam.enabled = false; mine.Add(beam.gameObject);
            if (rig != null) foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name.StartsWith(A_)) { string n = r.name.Substring(A_.Length); if (!parts.TryGetValue(n, out var l)) parts[n] = l = new List<SpriteRenderer>(); l.Add(r); r.sortingOrder *= 10; } if (rig != null) { int o = parts["body"][0].sortingOrder; neck = new Strip(this, "neck", 18, 1.875f, o + 5); tail = new Strip(this, "tail", 22, 2.03f, o - 5); }
        }
        SpriteRenderer Own(string n, int order, bool lit = true) { var r = Art.Put(g.actors, n, order, default, 1, 0, lit); r.enabled = false; mine.Add(r.gameObject); return r; }
        /// The fight happens on the whole floor of the hall, from wall to gate. Sand that lies in the way is shaken flat when the hill stands up.
        void Flat()
        {
            int row = FloorTy - 1, a = Tile(cx), b = a; bool Ok(int t) => t > 0 && t < room.w - 1 && !Room.Solid(room.At(t, row - 5)) && !room.markers.Exists(k => k.kind == "gate" && k.tx == t); while (Ok(a - 1)) a--; while (Ok(b + 1)) b++; arena = new Box(a * 32, arena.y, (b - a + 1) * 32, groundY - arena.y);
        }
        float roof;
        void Level()
        {
            roof = Max(arena.y, room.CeilingAbove(cx, GY - 40));             for (int X = Tile(Lo); X < Tile(Hi); X++) for (int Y = FloorTy - 5; Y < FloorTy; Y++) if (room.At(X, Y) is '#' or '/' or '\\') Carve(X, Y, 1, 1, ' '); for (int X = Tile(Lo); X < Tile(Hi); X++) if (room.At(X, FloorTy) != '#') Carve(X, FloorTy, 1, 1, '#');
            if (Tile(Hi) < room.w - 1) Carve(Tile(Hi), 1, room.w - 1 - Tile(Hi), FloorTy - 4, '#'); foreach (var e in g.ents) if (e is Pot o && o.x > Lo && o.x < Hi) o.b.y = GY - o.h;
        }
        class Dune { public float mid, top; public int h; public bool up; public float rise; public SpriteRenderer r; } readonly List<Dune> dunes = new List<Dune>();
        /// The surface of the treasure under X.
        float Ground(float X) { float up = 0; foreach (var d in dunes) if (d.up) up = Max(up, Clamp(d.h * 32 - Max(0, Abs(X - d.mid) - d.top / 2), 0, d.h * 32)); return GY - up; } float Stood(float X) => (Ground(X - 44) + Ground(X) + Ground(X + 44)) / 3; float Tilt(float X) => Atan2(Ground(X - 55) - Ground(X + 55), 110) * Mathf.Rad2Deg;
        public override void Gone() { if (stolen > 0) { if (bead.dead) save.tangleGlints += stolen; else save.glints += stolen; stolen = 0; } Bury(); if (heart) Kit.Kill(heart.gameObject); foreach (var c in pours) c.Free(); neck?.Free(); tail?.Free(); foreach (var o in mine) if (o) Kit.Kill(o); foreach (var m in marks) if (m.r) Kit.Kill(m.r.gameObject); }

        // ================================================================= body
        float GY => groundY; float By => y + h; float Lo => arena.x; float Hi => arena.x + arena.w; float F => speedMul / 60; float In(float X, float pad) => Clamp(X, Lo + pad, Hi - pad); static bool Roll(float chance) => Rnd() < chance; float Fwd(float d) => cx + facing * d;
        /// A box `w` wide that begins `d` px in front of its middle.
        /// On a dune a blow still reaches down to wherever the ground lies in front of it.
        Box Deep(Box r) { float lo = r.y + r.h, hi = r.y; for (int i = 0; i <= 6; i++) { float G_ = Ground(r.x + r.w * i / 6); lo = Max(lo, G_); hi = Min(hi, G_ - Min(r.h, 60)); } return new Box(r.x, hi, r.w, lo - hi); }
        Box Ahead(float d, float W, float up, float H) => new Box(facing > 0 ? cx + d : cx - d - W, By - up, W, H); void Hit(Box r, float life, Opt o = null) => Zone(r.x, r.y, r.w, r.h, life, o); void Chalk(Box r, float life) => Warn(r.x, r.y, r.w, r.h, life);
        Vector2 Of(string n, float f, float u) => parts.TryGetValue(n, out var l) ? Sim(l[0].transform.TransformPoint(new Vector3(-f / 32, u / 32))) : new Vector2(cx, cy); Vector2 Mouth => Of("skull", 62, -8); Vector2 Eye => Of("skull", 8, 19); float Pile => phase > 2 ? 30 : phase > 1 ? 60 : 130;
        TextMesh[] words; void Bark(string s, float size = 16)
        {
            if (words == null) { words = new TextMesh[5]; var font = Resources.Load<Font>("Fonts/IMFeENrm28P"); for (int i = 0; i < 5; i++) { var t = Kit.Node("bark", g.actors); mine.Add(t.gameObject); var m = t.gameObject.AddComponent<TextMesh>(); m.font = font; m.fontSize = 72; m.anchor = TextAnchor.MiddleCenter; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = Art.Front + (i == 4 ? 1 : 0); words[i] = m; } }
            foreach (var m in words) { m.text = s; m.characterSize = size * .0078f; } barkT = 1.2f;
        }
        void Say()
        {   // chalk with an ink shadow, or it is lost against the sky
            if (words == null) return; float a = Mathf.Clamp01(barkT * 3.2f), k = 1.2f - barkT; var at = surface == "floor" && !hidden ? U.W(Fwd(70), By - 246 - p.rear * 24 - k * 14) : U.W(Clamp(cx, Lo + 170, Hi - 170), hidden ? By - 130 - k * 14 : cy + 150 - k * 14); for (int i = 0; i < 5; i++) { var m = words[i]; m.gameObject.SetActive(barkT > 0); m.transform.position = at + (i < 4 ? new Vector3(i % 2 * .09f - .045f, i / 2 * .09f - .06f, 0) : Vector3.zero); m.transform.localScale = Vector3.one * (k < .1f ? .6f + k * 4.6f : 1); m.color = (i == 4 ? Pale : Palette.Css("#1a0a14")).A(a); }
        }
        void Spill(float X, float Y, int n, float sp = 320) { fx.Bits(X, Y, n, Gold, sp, -1.57f, 2.4f, .2f, .9f); fx.Spark(X, Y, n / 2, Pale, sp, -1.57f, 2.6f, .16f, .5f); }
        void Trail(string art, float X, float Y, Vector2 k, float rot, float life) { var r = Art.Put(g.actors, art, Art.Actor + 9, U.W(X, Y), 1, 0, false); r.transform.localScale = new Vector3(k.x * -facing, k.y, 1); r.transform.localRotation = Quaternion.Euler(0, 0, rot * -facing); marks.Add(new Mark { r = r, life = life, s = r.transform.localScale }); }
        /// Thin back, long neck, long head, near thigh and the root of the tail. There is air under the chin and between the legs, and Bead may use it.
        protected override IEnumerable<Box> Shape()
        {
            if (mode != "fight" || neck == null) yield break; if (hidden) { if (fin > .5f) yield return new Box(cx - 40, By - 84, 80, 84); yield break; } foreach (var q in Limb("body", 0, .1f, -.12f, 2, 19)) yield return q; foreach (var q in Limb("skull", .2f, .32f, -3.2f, .16f, 14)) yield return q; if (p.jaw > .2f) foreach (var q in Limb("jaw", -.6f, -.3f, -3.1f, -.25f, 10)) yield return q; foreach (var q in Limb("thigh", 0, 0, -.9f, 0, 15)) yield return q;
            for (int i = 3; i < neck.at.Length - 2; i += 3) yield return On(neck.at[i], 15); for (int i = 3; i < 9; i += 3) yield return On(tail.at[i], 14);
        }
        Box On(Vector2 v, float r) { var c = Sim(rig.root.TransformPoint(v)); return new Box(c.x - r, c.y - r, 2 * r, 2 * r); }
        /// Its shins and its luggage can be hit too, but they do not hurt to touch.
        public override IEnumerable<Box> HurtBoxes() { foreach (var q in Shape()) yield return q; if (hidden || mode != "fight") yield break; foreach (var q in Limb("shin", 0, 0, -1.1f, 0, 11)) yield return q; if (phase < 3) yield return Lump(phase > 1 ? "hoard2" : "hoard", .4f, .6f, 72, 88); }
        protected override bool Solid => mode == "fight" && !shy && (hidden ? finHot : !stunned && !soft && p.open < .5f);

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; rate += (12 - rate) * U.Damp(5, dt); p.Ease(q, U.Damp(rate, dt), U.Damp(11, dt)); barkT -= dt; blink -= dt; if (blink < -2.4f - Rnd() * 3) blink = .13f; shakeT -= dt; beamT -= dt; burn = Mathf.MoveTowards(burn, phase > 2 || mode == "dying" ? 1 : 0, dt * 1.6f); coins.RemoveAll(c => c.dead);
            float went = Hypot(x - lx, y - ly); lx = x; ly = y; if (prowling) walkPh += Min(went, 20) * .036f; spin += dt * 17 * p.roll; swim = Mathf.MoveTowards(swim, hidden ? swimTo : 0, dt * 5); fin = Mathf.MoveTowards(fin, hidden ? finTo : 0, dt * 6); heave = Mathf.Lerp(heave, Mathf.Clamp01(went / 9), U.Damp(8, dt)); if (flood > 0 && flood < 3) flood += dt; foreach (var d in dunes) if (d.rise < 1 && d.r.enabled) d.rise = Min(1, d.rise + dt * 1.7f);
            if (mode == "fight") { hittable = !shy && (!hidden || fin > .5f); harmful = hidden ? finHot : !shy; if (!loose && surface == "floor") { x = Clamp(x, Lo + 30, Hi - w - 30); y = Stood(cx) - h; feet = hidden ? 0 : Tilt(cx); } }
            if (mode == "dying") { drain += dt * .5f; feet = 0; float gy = Stood(cx) - h; if (y < gy) y = Min(gy, y + (fallV += 2600 * dt) * dt); else y = Max(gy, y - 700 * dt); }
        }
        // ---- the hill, and what gets up out of it
        float clinkT = 2, lookT; bool stood; float raised;
        protected override void Idle(float dt)
        {
            if ((clinkT -= dt) < 0) { clinkT = Rand(1.6f, 4); float X = cx + Rand(-70, 70); fx.Bits(X, GY - Rand(70, 130), 2, Gold, 90, X < cx ? PI : 0, 1, .2f, 1); if (Abs(bead.cx - cx) < 700) g.snd.Play("clink", .3f, Rand(1.1f, 1.5f)); } if (Roll(.06f)) fx.Spark(cx + Rand(-150, 150), GY - Rand(10, 110), 1, Pale, 14, -1.57f, 1, .14f, .7f); lookT = blink > 0 ? 0 : Mathf.Clamp01(1.4f - DistX() / 560);
        }
        protected override void OnStart() { speedMul *= 1.1f; Wide(1.14f); FacePlayer(); Rest(); q.sq = p.sq = 1; }
        protected override void IntroUpdate(float dt, float t)
        {   // a hill of money, a jewel on it that looks back, and then the hill gets up on two legs
            bool At(float s) => t >= s && t - dt < s; float up = Met ? .1f : 3.5f, burst = Met ? .75f : 5.2f;
            if (!Met) { lookT = t < 1.1f ? 0 : blink > 0 ? .05f : t < 2.6f ? .8f : 1.25f; if (At(.45f) || At(1) || At(1.7f)) { fx.Bits(cx - 60, GY - 120, 3, Gold, 160, PI, .8f, .22f, 1.2f); Sfx("clink", .6f, 1.3f); } if (At(1.1f)) Sfx("glint", .7f, .8f); if (At(1.85f) || At(2.15f)) blink = .12f; if (At(2.6f)) { Sfx("rustle", 1.2f, .5f); Shake(3, .3f); shakeT = .5f; Spill(cx, GY - 120, 8, 220); } }
            if (At(up)) { stood = true; q.sq = .1f; Sfx("rockBreak", 1, .6f); Shake(6, .8f); shakeT = Met ? .3f : .8f; } if (raised < 2) raised = Mathf.SmoothStep(0, 1, (t - up) / (Met ? .5f : 1)); if (stood && t < burst && Roll(.5f)) Spill(cx + Rand(-150, 150), GY - 60 - raised * 60, 2, 160); if (At(up + 1.1f) && t < burst) Sfx("clink", 1, .6f);
            if (At(burst)) { raised = 2; stood = false; Level(); flood = .01f; Roar(); Reveal(null, .7f); if (!Met) Bark("WHO COUNTED MY GLINTS?", 17); Sfx("slam", 1.3f, .7f); Spill(cx, GY - 190, 70, 760); Spill(cx - 90, GY - 100, 30, 560); Spill(cx + 90, GY - 100, 30, 560); g.cam.Punch(1); fx.Ring(cx, GY - 170, 30, 420, .8f, Gold); } if (t > burst && t < burst + .8f && Roll(.8f)) { float X = cx + Pick(-1, 1) * (t - burst) * 900; Spill(In(X, 10), GY, 5, 320); } if (At(burst + 1.15f)) { Rest(); Sfx("clink", 1.1f, .8f); }
        }
        void Rest() { q.hx = 90; q.hy = 166; q.ang = q.jaw = q.rear = q.sq = q.eye = q.lid = q.open = q.tail = q.fly = q.roll = 0; q.ax = 44; q.ay = 92; q.bx = 60; q.by = 126; } void Roar() { q.rear = 1; q.jaw = 1; q.ang = 22; q.hx = 66; q.hy = 208; q.ax = 38; q.ay = 164; q.bx = 34; q.by = 194; q.eye = 1; q.sq = 0; q.lid = 0; q.tail = 1; } void Spent(float k = 1) { q.open = k; q.sq = .82f; q.hx = 124; q.hy = 34; q.ang = -3; q.jaw = .25f; q.lid = .6f; q.ax = 58; q.ay = 18; q.bx = 78; q.by = 18; q.rear = q.eye = q.tail = q.fly = q.roll = 0; }
        void Low() { Rest(); q.sq = 1; q.hy = 62; q.hx = 136; q.jaw = .15f; q.ax = 66; q.ay = 20; q.bx = 84; q.by = 22; q.eye = .6f; } void Reach_() { Low(); q.fly = 1; q.hy = 74; q.hx = 150; q.ax = 96; q.ay = 40; q.bx = 108; q.by = 52; q.jaw = .7f; q.tail = 1; }
        protected override void OnInterrupt()
        {
            Rest(); if (hidden) y = Stood(cx) - h + 140; loose = true; sunk = 0; hidden = prowling = soft = shy = finHot = grabbing = riding = noStagger = false; swimTo = finTo = tele = beamT = 0; feetRate = 9; Bury(); if (dimmed) Light(); Lens(); if (mode == "fight") hittable = harmful = true;
        }
        /// The roof is a long way up: step back to see it.
        void Lens(bool up = false) => Wide(up ? 1.36f : phase > 1 ? 1.26f : 1.14f);
        void Light(float sec = .8f) { dimmed = false; if (phase == 1) Unmood(sec); else if (phase == 2) Mood("#ffd890", 1.12f, sec, .1f); else Mood("#ff9a78", .74f, sec, -.04f); } void Dim(float sec = .5f) { dimmed = true; if (phase > 2) Mood("#b06a98", .4f, sec, -.1f); else Mood("#d08a4a", .5f, sec, -.1f); }
        void Bury() { foreach (var k in heaps) foreach (var r in new[] { k.pic, k.eyes, k.shade }) if (r) Kit.Kill(r.gameObject); heaps.Clear(); }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? Vault() : Collapse()); Chain(n == 2 ? "surf" : "pinball"); }
        protected override IEnumerator Staggered()
        {
            stunned = true; yield return Land(); Sfx("bossHit", 1.5f); Sfx("clink", 1.4f, .7f); g.SlowMo(.3f, .3f); Shake(8); Spill(Fwd(-20), GY - 150, 26, 460); Spent(); q.jaw = .7f; q.ang = 12; q.lid = .8f; q.hy = 44; q.ax = 66; q.bx = 84; yield return cfg.staggerTime; stunned = false; Rest(); Squash(.92f, 1.1f); yield return .25f;
        }
        class Pour { public MeshRenderer r; public Mesh m; public float x, t, life; public void Free() { if (r) Kit.Kill(r.gameObject); if (m) Object.Destroy(m); } } readonly List<Pour> pours = new List<Pour>();
        void Open_(float X, float life) { Art.Tex("shot/hoarder_pour").wrapMode = TextureWrapMode.Repeat; var m = new Mesh(); m.MarkDynamic(); m.vertices = new Vector3[4]; m.uv = new Vector2[4]; m.colors = new[] { Color.white, Color.white, Color.white, Color.white }; m.triangles = new[] { 0, 1, 2, 2, 1, 3, 0, 2, 1, 2, 3, 1 }; pours.Add(new Pour { m = m, x = X, life = life, r = Art.Mesh(g.actors, m, Art.TexMat("shot/hoarder_pour"), Art.Actor + 9, "pour") }); }
        IEnumerator Vault()
        {   // up to the roof with it, to tear it open. All it ever hid up there comes down, and the floor stops being flat
            noStagger = shy = true; yield return Land(); FacePlayer(); Roar(); tele = .5f; Bark("THIEF!", 24); Sfx("bossRoar", 1.3f); Shake(8, .8f); g.cam.Punch(1); if (DistX() < 170) bead.Knock(DirTo() * 420, .15f); yield return .55f; float mid = Lo + arena.w / 2, L = arena.w; yield return ToCeil(mid, .5f); shakeT = .5f; Sfx("rockBreak", 1.4f, .6f); Shake(12, .8f); Light(1.2f); Sfx("phase");
            foreach (var (at, top, n) in new[] { (.18f, 4, 3), (.5f, 8, 2), (.82f, 4, 3) }) { int c0 = Mathf.RoundToInt((Lo + L * at) / 32 - top / 2f) - n; var d = new Dune { mid = (c0 + n + top / 2f) * 32, top = top * 32, h = n, r = Own(A_ + "dune" + n, Art.Actor + 11) }; dunes.Add(d); Open_(d.mid, 1.9f); Warn(c0 * 32, GY - n * 32, (top + 2 * n) * 32, n * 32, 1.2f); } Sfx("howl", .7f, .6f);
            for (float t = 0; t < 1.2f; t += F) { foreach (var d in dunes) Spill(d.mid + Rand(-60, 60), GY - 10, 2, 420); if (t > .7f) foreach (var d in dunes) d.r.enabled = true; yield return null; } foreach (var d in dunes) { d.r.enabled = true; d.up = true; d.rise = Max(d.rise, .8f); int c0 = Mathf.RoundToInt((d.mid - d.top / 2) / 32) - d.h, W = Mathf.RoundToInt(d.top / 32) + 2 * d.h; for (int r = 0; r < d.h; r++) { int Y = FloorTy - 1 - r; Carve(c0 + r, Y, 1, 1, '/'); Carve(c0 + W - 1 - r, Y, 1, 1, '\\'); Carve(c0 + r + 1, Y, W - 2 - 2 * r, 1, '#'); } }
            float up = Ground(bead.cx) - bead.m.b.h; if (bead.m.b.y > up - 2 && Ground(bead.cx) < GY) { bead.m.b.y = up - 3; bead.m.vy = -200; } Sfx("slam", 1.2f, .7f); Shake(8, .5f); yield return .3f; yield return Fall(-1, .34f); shy = noStagger = false; yield return .1f;
        }
        IEnumerator Collapse()
        {   // all of it slides off, and there is the thing it really keeps
            noStagger = shy = true; yield return Land(); FacePlayer(); Roar(); tele = 1; Bark("MY HOARD!!", 24); Sfx("bossRoar", 1.4f, .85f); Shake(12, 1.1f); g.cam.Punch(1); shakeT = 1; if (DistX() < 170) bead.Knock(DirTo() * 420, .15f); yield return .5f; Sfx("explode", 1.1f); g.SlowMo(.3f, .5f); Spill(Fwd(-20), By - 170, 80, 700); fx.Ring(Fwd(-10), By - 100, 30, 320, .8f, Rose); g.hud.Flash(Gold.A(.35f), .3f); Light(1.4f); yield return .9f; Rest(); shy = noStagger = false; yield return .1f;
        }
        protected override void OnDeath() { OnInterrupt(); Roar(); beamT = 0; shakeT = 2.2f; feet = 0; surface = "floor"; Bark("mine… mine…", 18); foreach (var m in marks) m.t = m.life; g.cam.focus = new Vector2(cx, Stood(cx) - 130); foreach (var n in new[] { "hoard", "hoard2" }) foreach (var r in parts[n]) r.sprite = null; g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; if (stolen > 0) { Glint.Burst(g, cx, cy, stolen); stolen = 0; } Spill(cx, GY - 60, 90, 760); g.hud.Banner("The hoard is spent", "It rolls off in every direction. You'll be finding bits of it for weeks."); }
        protected override void Think(float dt)
        {
            foreach (var m in minions) if (!m.dead && m.age > 16) m.Die(); heart.color = phase > 2 ? Rose : Pale; heart.intensity = Mathf.MoveTowards(heart.intensity, phase > 2 ? 2.6f : dimmed ? fin * 3.2f : 0, dt * 9); heart.transform.position = hidden ? U.W(cx, By - 40) : U.W(Of("gem", 0, 0).x, Of("gem", 0, 0).y); if (hidden) { if (swim > .3f && Roll(.25f + heave * .6f)) { float X = cx + Rand(-60, 60); Spill(X, Ground(X) - 14, 2, 200 + heave * 160); } return; } if (surface != "floor" || loose) return; if (Roll(.08f)) fx.Spark(Fwd(Rand(-100, -20)), By - 120 - Rand(0, Pile), 1, Pale, 14, -1.57f, 1, .14f, .6f); if (phase > 2 && Roll(.14f)) fx.Spark(Fwd(-44 + Rand(-14, 14)), By - 150, 1, Rose, 80, -1.57f, .8f, .13f, .8f); if (shakeT > 0 && Roll(.4f)) Spill(Fwd(Rand(-100, -20)), By - 120 - Rand(0, Pile), 2, 260); if (prowling && Roll(.2f)) fx.Dust(Fwd(Rand(-60, 60)), GY, 1, look.dust, 140);
        }

        // ================================================================= money
        /// Falls where the chalk is, whatever platform is in the way, and bites into the floor. Springs a pounding Bead back up.
        class Coin : Shot
        {
            readonly GlintHoarder k; readonly float spin = Rand(300, 620); public bool keep, home; public Coin(GlintHoarder k, float x, float y, Vector2 v, float grav, bool keep, float r = 11) : base(k.g, x, y, v.x, v.y, new Opt { gravity = grav, r = r, life = 4, ignoreWalls = true, noScale = true, color = "#ffffff", pogo = "yes", art = Roll(.2f) ? "shot/hoarder_gem" + Random.Range(0, 2) : "shot/hoarder_coin" + Random.Range(0, 3) }) { this.k = k; this.keep = keep; }
            public override void Step(float dt)
            {
                base.Step(dt); if (dead || home || stuck || vy < 0 || cy < k.Ground(cx) - 11) return; vx = vy = 0; b.y = k.Ground(cx) - 11 - b.h / 2; g.snd.Play("clink", .5f, Rand(.85f, 1.2f)); g.fx.Bits(cx, cy + 7, 4, Gold, 200, -1.57f, 1.6f, .14f, .5f); g.fx.Dust(cx, cy + 11, 2, k.look.dust, 120); if (!keep) { Die(false); return; } stuck = true; life = 11;
            }
            /// Off it goes, straight to where it belongs.
            public void Fly(Vector2 to, float sp) { home = true; stuck = false; hittable = false; o.gravity = 0; o.pogo = ""; o.pierce = true; var d = to - new Vector2(cx, cy); float L = Max(1, d.magnitude); vx = d.x / L * sp; vy = d.y / L * sp; life = L / sp; o.onDie = _ => { g.fx.Spark(cx, cy, 5, Pale, 200); g.snd.Play("glint", .7f, Rand(.9f, 1.2f)); }; }
            public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount == 0) return; var pic = tr.GetChild(0); pic.localRotation = Quaternion.Euler(0, 0, stuck ? 14 : -age * spin * (vx < 0 ? -1 : 1)); pic.localScale = new Vector3(stuck ? 1 : .35f + .65f * Abs(Cos(age * spin * .03f)), 1, 1); if (stuck && Rnd() < dt * 1.6f) g.fx.Spark(cx + 4, cy - 6, 1, Color.white, 14, 0, TAU, .13f, .3f); }
        }
        /// A breaker of loose change: hop it.
        class Ripple : Shot
        {
            readonly GlintHoarder k; readonly int d; public Ripple(GlintHoarder k, float X, int d) : base(k.g, X, k.Ground(X) - 17, d * 360, 0, new Opt { r = 17, life = 1.7f, ignoreWalls = true, pierce = true, noScale = true, color = "#ffffff", art = "shot/hoarder_wave" }) { this.k = k; this.d = d; }
            public override void Step(float dt) { base.Step(dt); b.y = k.Ground(cx) - 17 - b.h / 2; if (cx < k.Lo || cx > k.Hi) Die(true); else if (life < .16f) harmful = false; if (Roll(.35f)) g.fx.Bits(cx - d * 14, cy + 9, 1, Gold, 240, -1.57f, 1.2f, .13f, .5f); }
            public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount == 0) return; var pic = tr.GetChild(0); float v = Mathf.Clamp01(age * 7) * Mathf.Clamp01(life * 6); pic.localRotation = Quaternion.Euler(0, 0, Sin(age * 21) * 3); pic.localScale = new Vector3(-d * 1.3f, v * (1.3f + Sin(age * 24) * .07f), 1); pic.localPosition = new Vector3(0, -.05f - (1 - v) * .4f, 0); }
        }
        List<Coin> Stuck => coins.FindAll(c => !c.dead && c.stuck);
        /// One coin, from where it is now to a chalked place on the floor.
        void Toss(float X, float sx, float sy, float T = .95f, bool keep = true, float G = 1300) { X = In(X, 24); float gy = Ground(X); Warn(X - 20, gy - 30, 40, 30, T * speedMul); var c = new Coin(this, sx, sy, ArcVel(sx, sy, X, gy - 11, T, G), G, keep); coins.Add(c); g.Add(c); }

        // ================================================================= getting about
        /// Whatever it was doing, back on its feet first.
        IEnumerator Land() { float v = 60; feet = 0; for (int i = 0; i < 90; i++) { float gy = Stood(cx) - h; if (y > gy + 1) y = Max(gy, y - 15); else if (y < gy - 1) { v += 46; y = Min(gy, y + v / 60); } else break; yield return null; } y = Stood(cx) - h; if (v > 400) { Squash(1.14f, .86f); fx.Dust(cx, By, 8, look.dust, 180); } loose = false; }
        System.Func<IEnumerator> From(System.Func<IEnumerator> move) => () => After(move); IEnumerator After(System.Func<IEnumerator> move) { if (loose || surface != "floor") yield return Land(); yield return move(); }
        /// On all fours, low and quick. Unless it means it (hot), it will not hurt to be brushed by.
        IEnumerator Gallop(float X, float speed, bool hot = false) { X = In(X, 125); if (Abs(X - cx) < 12) yield break; facing = X > cx ? 1 : -1; Low(); prowling = true; soft = !hot; for (int i = 0; i < 400 && Abs(X - cx) > 8; i++) { x += Clamp(X - cx, -speed * F, speed * F); if (Roll(.3f)) Spill(Fwd(-60), By, 1, 200); yield return null; } prowling = soft = false; }
        /// A leap on an arc, nose first, body following the curve.
        IEnumerator Fly(float X, float peak, float T, System.Action<float> along = null)
        {
            loose = true; X = In(X, 100); T /= speedMul; float x0 = cx, y0 = y, y1 = Stood(X) - h, lx_ = cx, ly_ = y; if (Abs(X - x0) > 8) facing = X > x0 ? 1 : -1; surface = "floor"; Reach_(); feetRate = 14; for (float t = 1 / 60f; ; t += 1 / 60f) { float k = Min(1, t / T); x = x0 + (X - x0) * k - w / 2; y = Lerp(y0, y1, k) - 4 * peak * k * (1 - k); feet = facing * Clamp(Atan2(ly_ - y, Max(4, Abs(cx - lx_))) * Mathf.Rad2Deg, -68, 74); lx_ = cx; ly_ = y; along?.Invoke(k); if (k >= 1) break; yield return null; }
            feet = 0; feetRate = 9; loose = false; Rest(); Squash(1.18f, .82f); Sfx("land", 1.1f, .7f); fx.Dust(cx, By, 10, look.dust, 220); Spill(cx, By - 6, 10, 320);
        }
        /// Nose down into the money and gone.
        IEnumerator Dive(int dir = 0)
        {
            if (dir != 0) facing = dir; Low(); q.hy = 40; Sfx("poundStart", .7f, 1.1f); yield return .1f; loose = true; soft = true; Reach_(); q.jaw = .1f; feetRate = 16; float x0 = cx, T = .4f / speedMul; bool wet = false; for (float t = 1 / 60f; ; t += 1 / 60f)
            {
                float k = Min(1, t / T); x = In(x0 + facing * 170 * k, 100) - w / 2; y = Stood(cx) - h - 84 * Sin(PI * Min(1, k / .62f)) + 300 * Mathf.Pow(Max(0, (k - .42f) / .58f), 1.5f); { float most = Stood(cx) - h + 140; sunk = Max(0, y - most); y = Min(y, most); } feet = facing * Lerp(34, -66, Mathf.Clamp01(k * 1.5f)); if (!wet && k > .55f) { wet = true; Sfx("splash", .8f, .7f); Sfx("glint", 1.1f, .7f); Spill(Fwd(70), Ground(Fwd(70)) - 6, 30, 520); Shake(4, .2f); } if (k >= 1) break; yield return null;
            }
            hidden = true; sunk = 0; soft = loose = false; feet = 0; feetRate = 9; Rest(); swimTo = 1; y = Stood(cx) - h;
        }
        IEnumerator Swim(float X, float speed) { X = In(X, 60); if (Abs(X - cx) > 4) facing = X > cx ? 1 : -1; for (int i = 0; i < 400 && Abs(X - cx) > 5; i++) { x += Clamp(X - cx, -speed * F, speed * F); y = Stood(cx) - h; yield return null; } }
        /// Under the floor after Bead, until it is there or has had enough.
        IEnumerator Stalk(float speed, float most) { for (float t = 0; t < most; t += F) { float X = In(bead.cx + bead.m.vx * .14f, 60), d = X - cx; if (Abs(d) < 12 && t > .22f) break; if (Abs(d) > 20) facing = d > 0 ? 1 : -1; x += Clamp(d, -speed * F, speed * F); y = Stood(cx) - h; yield return null; } }
        /// Head and shoulders up through the money, where it is.
        IEnumerator Rise() { hidden = false; soft = true; loose = true; swimTo = finTo = 0; finHot = false; float T = .2f; Spill(cx, Ground(cx), 34, 620); Sfx("splash", .8f, .6f); Sfx("glint", 1.2f, .8f); Shake(5, .3f); for (float t = 0; t < T; t += F) { y = Stood(cx) - h + 140 * (1 - t / T) * (1 - t / T); yield return null; } y = Stood(cx) - h; loose = soft = false; }
        IEnumerator ToWall(string side, float up, float T = .42f) => Cling(side, new Vector2(side == "left" ? Lo + h / 2 : Hi - h / 2, GY - up), T); IEnumerator ToCeil(float X, float T = .5f) => Cling("ceil", new Vector2(In(X, 120), roof + h / 2), T);
        IEnumerator Cling(string side, Vector2 to, float T)
        {
            if (side == "ceil") Lens(true); loose = true; float x0 = cx, y0 = cy; T /= speedMul; if (Abs(to.x - x0) > 8) facing = to.x > x0 ? 1 : -1; Reach_(); feetRate = 13; Sfx("leap", 1, .7f); Squash(.84f, 1.18f); for (float t = 1 / 60f; ; t += 1 / 60f) { float k = Min(1, t / T), e = 1 - (1 - k) * (1 - k); x = Lerp(x0, to.x, side == "ceil" ? k : k * (.4f + .6f * k)) - w / 2; y = Lerp(y0, to.y, e) - h / 2; feet = k > .55f ? FeetOn(side) : facing * 60; if (k >= 1) break; yield return null; }
            surface = side; feet = FeetOn(side); Low(); Sfx("land", 1.2f, .6f); Shake(5, .2f); Spill(cx, cy, 12, 300); if (side == "ceil") facing = bead.cx > cx ? -1 : 1; else facing = side == "right" ? -1 : 1; Squash(1.12f, .88f);
        }
        /// Lets go of wherever it hangs and comes down on its belly.
        IEnumerator Fall(float X, float T, float hurt = 0, int waves = 0)
        {
            loose = true; surface = "floor"; feet = 0; feetRate = 20; Reach_(); q.hy = 50; float x0 = cx, x1 = X < 0 ? cx : In(X, 100), y0 = y; T /= speedMul; for (float t = 1 / 60f; ; t += 1 / 60f) { float k = Min(1, t / T); x = Lerp(x0, x1, k) - w / 2; y = Lerp(y0, Stood(cx) - h, k * k); if (k >= 1) break; yield return null; } Belly(hurt, waves);
        }
        void Belly(float hurt, int waves)
        {
            loose = false; Lens(); feet = 0; feetRate = 9; Spent(); q.sq = 1; rate = 40; Sfx("slam", 1.5f, .8f); Shake(11, .4f); g.cam.Kick(0, 8); g.HitStop(.05f); Spill(cx, By - 10, 40, 620); fx.Dust(cx, By, 18, look.dust, 340); Squash(1.24f, .74f); if (hurt > 0) Hit(new Box(cx - hurt, By - 74, hurt * 2, 78), .14f); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < waves; k++) g.Add(new Ripple(this, cx + s * (hurt * .8f - k * 170), s));
        }
        /// Chalk along the ground, following it up and down.
        void Path(float a, float b_, float H, float life) { a = Clamp(a, Lo, Hi); b_ = Clamp(b_, Lo, Hi); int s = a < b_ ? 1 : -1; Vector2 from = new Vector2(a, Ground(a)), last = from; float slope = 99; for (float X = a; ;) { float nx = s > 0 ? Min(X + 16, b_) : Max(X - 16, b_); if (nx == X) break; var p_ = new Vector2(nx, Ground(nx)); float m = Mathf.Round((p_.y - last.y) / Max(1, Abs(nx - X)) * 2) / 2; if (slope != 99 && m != slope) { WarnLine(from.x, from.y - H / 2, last.x, last.y - H / 2, H, life); from = last; } slope = m; last = p_; X = nx; } WarnLine(from.x, from.y - H / 2, last.x, last.y - H / 2, H, life); }
        int Room_(int want, float need) => want > 0 && Hi - cx < need ? -1 : want < 0 && cx - Lo < need ? 1 : want;

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P1 = phase == 1, P2 = phase > 1, P3 = phase > 2; int n = Stuck.Count;
            yield return new Attack("snap", From(Snap), d < 420 ? 2.6f : .6f); yield return new Attack("rake", From(Rake), P3 ? 0 : d < 320 ? 1.8f : 0); yield return new Attack("breach", From(Breach), P3 ? 1.6f : 3); yield return new Attack("deathroll", From(DeathRoll), 3); yield return new Attack("climb", From(Climb), P3 ? 1.4f : 2.6f); yield return new Attack("scatter", From(Scatter), P3 ? .6f : n < 3 ? 2 : .5f); yield return new Attack("recall", From(Recall), 1.5f, () => Stuck.Count >= 3);
            yield return new Attack("gobble", From(Gobble), P3 ? 0 : .6f); yield return new Attack("shell", From(Shell), P3 ? 0 : .8f); yield return new Attack("surf", From(Surf), P3 ? 1.6f : 2.6f, () => P2 && dunes.Count > 0); yield return new Attack("hunt", From(Hunt), 2.6f, () => P2); yield return new Attack("gaze", From(Gaze), 1.6f, () => P2);
            yield return new Attack("pinball", From(Pinball), 3, () => P3); yield return new Attack("snatch", From(Snatch), 2.6f, () => P3); yield return new Attack("avalanche", From(Avalanche), 1.3f, () => P3); yield return new Attack("vault", From(Vault), 0); yield return new Attack("collapse", From(Collapse), 0); yield return new Attack("popped", From(Popped), 0);
        }
        Box Maw => Ahead(70, 190, 110, 110);
        IEnumerator Bite(Box r, float reach = 0)
        {
            rate = 50; q.jaw = 0; q.hx = 164; q.hy = 50; q.ang = -5; q.rear = 0; q.sq = .72f; q.ax = 40; q.ay = 34; q.bx = 60; q.by = 40; if (reach > 0) yield return Lunge(facing, reach, .09f); Sfx("slam", 1.1f, 1.2f); Sfx("clink", 1.3f, .6f); Shake(6, .22f); g.cam.Kick(facing * 5, 2); Hit(r, .13f); fx.Spark(r.cx, By - 50, 12, Pale, 380); yield return .16f;
        }
        IEnumerator Snap()
        {   // over your head first, as often as not. Then bite, bite, … and the tail comes round
            if (DistX() < 330 && Roll(.65f) || DistX() > 460) { int s = DistX() > 460 ? DirTo() : Room_(DirTo(), DistX() + 260); soft = true; yield return Fly(In(DistX() > 460 ? bead.cx - s * 230 : bead.cx + s * 250, 125), 190, .55f); soft = false; }
            for (int i = 0; i < (phase > 2 ? 3 : 2); i++) { FacePlayer(); int f = facing; float go = Clamp(DistX() - 110, 60, 330); if (f > 0) go = Min(go, Hi - 125 - cx); else go = Min(go, cx - Lo - 125); go = Max(0, go); q.fly = 0; q.jaw = 1; q.hx = 70; q.hy = 118; q.ang = 10; q.sq = .55f; q.eye = 1; q.ax = 44; q.ay = 60; float wind = i == 0 ? .48f : .36f; tele = wind; var r = Deep(new Box(f > 0 ? cx + 40 : cx - 40 - go - 220, By - 104, go + 220, 104)); Chalk(r, wind + .06f); Sfx("rustle", 1, .9f); yield return wind; yield return Bite(r, go); }
            FacePlayer(); Low(); q.tail = 1; q.sq = .6f; q.hx = 96; tele = .55f; yield return phase > 1 ? .3f : .14f; var low = Deep(new Box(cx - 235, By - 52, 470, 54)); Chalk(low, .52f); Sfx("charge", .8f, .8f); yield return .52f; Sfx("whip", 1.4f, .7f); rate = 40; for (int i = 0; i < 2; i++) { facing = -facing; Trail("shot/hoarder_rake", cx - facing * 130, By - 26, new Vector2(.95f, .4f), 0, .2f); if (i == 0) Hit(low, .16f); fx.Bits(cx + facing * 150, By - 6, 8, Gold, 380, -1.57f + facing * .5f, 1); yield return .1f; } Spent(); yield return 1.25f - phase * .06f; Rest();
        }
        IEnumerator Rake()
        {   // low along the floor, then up over the back of the hand
            FacePlayer(); q.ax = -34; q.ay = 128; q.sq = .3f; q.hy = 140; q.hx = 82; q.jaw = .2f; q.eye = .5f; tele = .5f; Sfx("rustle", 1, .8f); var low = Deep(Ahead(100, 230, 50, 50)); Chalk(low, .5f); yield return .5f;
            rate = 46; q.ax = 232; q.ay = 18; q.hx = 124; q.hy = 96; q.sq = .55f; Sfx("slash", 1.2f, .8f); Sfx("clink", .7f); yield return Lunge(facing, 60, .07f); Hit(low, .12f); Trail("shot/hoarder_rake", low.cx, low.cy, new Vector2(.98f, .52f), 0, .2f); fx.Bits(low.cx + facing * 80, By - 6, 12, look.dust, 320, -1.57f + facing * .5f, 1); g.cam.Kick(facing * 4, 0); yield return .18f;
            FacePlayer(); rate = 16; q.ax = 24; q.ay = 58; q.hx = 74; q.hy = 158; q.sq = .1f; q.rear = .4f; tele = .42f; var high = Ahead(94, 170, 250, 190); high.y += Max(0, Max(Ground(high.x), Ground(high.x + high.w)) - By); Chalk(high, .42f); yield return .42f;
            rate = 44; q.ax = 214; q.ay = 172; q.rear = .7f; q.jaw = .5f; Sfx("slash", 1.2f, .95f); yield return Lunge(facing, 40, .06f); Hit(high, .12f); Trail("shot/hoarder_rake", high.cx, high.cy, new Vector2(.86f, .72f), -52, .22f); g.cam.Kick(facing * 3, -3); yield return .14f;
            if (phase > 1)
            {   // the hand comes off its wrist, on the end of a very long chain
                yield return .12f; FacePlayer(); rate = 14; float Y = Clamp(bead.cy, By - 170, By - 20), H = By - Y, x0 = Fwd(70); int f = facing; float L = Clamp(f > 0 ? Hi + 10 - x0 : x0 - Lo + 10, 150, 330); q.rear = .15f; q.ax = -6; q.ay = Lerp(H, 110, .5f); q.hx = 78; q.hy = 156; q.jaw = .15f; q.eye = 1; tele = .7f; Sfx("charge"); WarnLine(x0, Y, x0 + f * L, Y, 40, .7f); yield return .7f;
                rate = 60; q.ay = H; q.sq = .3f; q.hy = 130; q.hx = 104; q.ax = 70 + L - 38; Sfx("whip", 1.3f, .8f); Sfx("clink", 1.2f, 1.2f); bool caught = false; Zone(f > 0 ? x0 : x0 - L, Y - 20, L, 40, .14f, new Opt { art = "none", onHit = _ => caught = true }); yield return .18f; if (caught) { Bark("MINE!", 22); rate = 26; q.ax = 60; Yank(cx, 620, -160); yield return .22f; Chain("snap"); yield break; } yield return .14f; rate = 9; q.ax = 60; q.ay = 40; yield return .2f;
            }
            if (Roll(.5f)) { Chain("breach"); yield break; } Spent(); Sfx("rockBreak", .7f, 1.2f); fx.Dust(Fwd(150), By, 8, look.dust, 180); yield return 1.3f; Rest();
        }
        IEnumerator Breach()
        {   // under, after you, and out through the floor. Once, twice, … and once more when you have started to breathe
            int n = phase > 1 ? 3 : 2; for (int i = 0; i < n; i++)
            {
                yield return Dive(i == 0 ? DirTo() : 0); finTo = 1; yield return Stalk(640, 1); finTo = 0; if (n == 3 && i == 2) { swimTo = .25f; yield return .5f; yield return Stalk(500, .4f); swimTo = 1; } float X = cx, top = Ground(X) - Clamp(GY - bead.cy + 60, 290, 460); shakeT = .55f; Sfx("rustle", 1.2f, .6f); Warn(X - 78, top, 156, Ground(X) - top, .5f); for (float t = 0; t < .5f; t += F) { if (Roll(.5f)) Spill(X + Rand(-60, 60), Ground(X) - 16, 2, 260); yield return null; }
                int dir = Room_(DirTo(), 430); float to = In(X + dir * 380, 110); hidden = false; y = Stood(X) - h + 140; feet = dir * 74; facing = dir; swimTo = 0; Sfx("splash", 1.1f, .6f); Sfx("glint", 1.3f, .7f); Sfx("leap", 1.1f, .6f); Shake(9, .35f); g.cam.Kick(0, -7); Spill(X, Ground(X) - 8, 54, 860); Zone(X - 78, top, 156, Ground(X) - top, .16f); float H = Ground(X) - top; Warn(to - 135, Ground(to) - 74, 270, 78, .86f); if (phase > 1) for (int k = -1; k < 2; k += 2) Toss(X - dir * (140 + 90 * k), X, Ground(X) - 60); yield return Fly(to, H + 60, .86f, k => q.jaw = k < .55f ? 1 : .2f); Belly(135, 1); yield return i == n - 1 ? .05f : .12f;
            }
            yield return 1.1f; Rest();
        }
        IEnumerator DeathRoll()
        {   // takes hold of nothing at all and rolls the length of the hall with it
            int n = phase > 1 ? 2 : 1; FacePlayer(); int f = Room_(facing, 340); for (int i = 0; i < n; i++)
            {
                facing = f; float X = f > 0 ? Hi - 125 : Lo + 125; Low(); q.jaw = 1; q.hx = 120; tele = .6f; Sfx("charge", 1, .7f); shakeT = .5f; Path(cx + f * 60, X + f * 120, 74, i == 0 ? .6f : .45f); yield return i == 0 ? .6f : .45f; Low(); q.fly = 1; q.roll = 1; q.hy = 52; q.hx = 150; q.jaw = .5f; soft = true; Sfx("dash", 1.2f, .6f); float next = 0, sp = 420; for (float t = 0; Abs(X - cx) > 8 && t < 6; t += F)
                { sp = Min(sp + 1200 * F, 700 + phase * 30); x += Clamp(X - cx, -sp * F, sp * F); hits.Add(new Box(cx - 145, Stood(cx) - 70, 290, 70)); if ((next -= F) < 0) { next = .24f; Sfx("clink", .6f, Rand(.8f, 1.2f)); Toss(cx + Rand(-300, 200) * f, cx, Stood(cx) - 60, .95f); Shake(3, .12f); } if (Roll(.7f)) Spill(cx - f * 90, Ground(cx) - 6, 2, 420); yield return null; }
                q.roll = 0; soft = false; Sfx("slam", 1.3f, .9f); Shake(9, .35f); g.cam.Kick(f * 8, 0); Spill(cx + f * 60, By - 60, 30, 520); Squash(.8f, 1.2f); f = -f; yield return .1f;
            }
            if (Roll(phase > 1 ? .55f : .4f)) { Rest(); Chain("climb"); yield break; } Spent(); yield return 1.35f; Rest();
        }
        IEnumerator Climb()
        {   // up the wall with everything it owns, over your head, and then down with everything it owns
            string side = cx > Lo + arena.w / 2 ? "right" : "left"; float ceil = roof; yield return Gallop(side == "right" ? Hi : Lo, 760); Lens(true); loose = true; prowling = true; Low(); soft = true; yield return Crawl("ceil", Clamp(bead.cx, cx - 700, cx + 700), 760, ceil, side == "right" ? 1 : -1); surface = "ceil"; feet = 180; float drop = .15f;
            for (float t = 0; t < 1.5f; t += F) { float d = In(bead.cx, 130) - cx; if (Abs(d) < 26 && t > .5f) break; if (Abs(d) > 8) facing = d > 0 ? -1 : 1; x += Clamp(d, -420 * F, 420 * F); if ((drop -= F) < 0) { drop = .3f; Toss(cx + Rand(-30, 30), cx, cy + 90, .85f); Sfx("clink", .5f, 1.2f); } yield return null; }
            prowling = false; float X = cx; q.jaw = 1; q.hx = 90; shakeT = .6f; tele = .6f; Sfx("poundStart", 1.2f, .7f); Warn(X - 150, cy + 40, 300, Ground(X) - cy - 40, .58f + .3f); Bark(Pick("CATCH!", "HEAVY, ISN'T IT!", "ALL MINE!"), 18); yield return .58f; soft = false; yield return Fall(X, .3f, 150, phase > 2 ? 2 : 1); for (int i = -1; i < 2; i++) Toss(cx + i * 190 + Rand(-40, 40), cx, By - 120, 1); yield return 1.15f; Rest();
        }
        IEnumerator Scatter()
        {   // over your head, throwing small change
            FacePlayer(); int f = Room_(facing, 300); facing = f; q.sq = .8f; q.hy = 70; q.ax = -40; q.ay = 60; q.bx = -30; tele = .35f; Sfx("glint", 1.1f, .8f); yield return .35f; float to = In(cx + f * Clamp(DistX() + 300, 420, 760), 110); int n = 4 + phase, at = 0; var xs = new List<float> { bead.cx }; for (int i = 1; i < n; i++) xs.Add(In(bead.cx + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * Rand(125, 165), 30)); Sfx("leap", 1, .7f); soft = true; Warn(to - 120, Ground(to) - 70, 240, 70, .95f);
            yield return Fly(to, 250, .95f, k => { if (at < n && k > .12f + at * .5f / n) { Toss(xs[at++], cx, cy - 40, 1); Sfx("throw", .6f, Rand(.9f, 1.2f)); } }); soft = false; Belly(120, 0); yield return .7f; Rest(); if (Roll(.35f + phase * .15f)) { Chain("recall"); yield break; } yield return .55f;
        }
        IEnumerator Recall()
        {   // and it wants them all back
            var l = Stuck; if (l.Count == 0) { yield return .05f; yield break; } if (DistX() < 380) { int s = Room_(-DirTo(), 420); soft = true; yield return Fly(cx + s * 440, 120, .5f); soft = false; } FacePlayer(); q.jaw = .9f; q.hx = 104; q.hy = 100; q.ang = 0; q.eye = 1; q.sq = .4f; q.ax = 58; q.ay = 62; q.bx = 72; q.by = 80; tele = .75f; Bark(Pick("COME BACK!", "Mine, mine, MINE!", "I COUNTED those!"), 18); Sfx("howl", .8f, 1.3f); yield return .12f; var to = new Vector2(Fwd(104 + 60), By - 100); for (int i = 0; i < l.Count; i++) WarnLine(l[i].cx, l[i].cy, to.x, to.y, 24, .65f + i * .07f); yield return .65f;
            float far = 0; foreach (var c in l) { if (c.dead) { yield return .07f; continue; } far = Max(far, (to - new Vector2(c.cx, c.cy)).magnitude / 1000 * speedMul); c.Fly(to, 1000); Sfx("throw", .5f, 1.3f); yield return .07f; } yield return Max(.1f, far); rate = 40; q.jaw = 0; Sfx("clink", 1.3f, .6f); yield return .12f; Bark("nom nom", 15); Spent(); for (int i = 0; i < 3; i++) { q.jaw = .35f; yield return .15f; q.jaw = .05f; yield return .15f; } Rest();
        }
        IEnumerator Gobble()
        {   // gets away from you, then breathes in. Coins it has left lying about go down too, and too many of them stick in its throat
            if (DistX() < 300) { int s = Room_(-DirTo(), 460); soft = true; yield return Fly(cx + s * 480, 130, .55f); soft = false; } FacePlayer(); int f = facing; q.jaw = 1.15f; q.sq = .55f; q.hx = 108; q.hy = 76; q.ang = 4; q.eye = .7f; q.ax = 52; q.ay = 24; q.bx = 70; q.by = 30; tele = .55f; Sfx("screech", 1, .7f); const float dur = 1.4f; var maw = Ahead(104, 160, 130, 130); Chalk(maw, .55f + dur); yield return .55f; Sfx("howl", 1.2f); int fed = 0; bool caught = false;
            for (float t = 0; t < dur; t += F)
            {
                x += f * 70 * F; maw = Ahead(104, 160, 130, 130); var m = Mouth; float d = m.x - bead.cx; if (Sign(-d) == f && Abs(d) < 720 && !bead.dead) room.MoveX(ref bead.m.b, Sign(d) * 195 * (1 - Abs(d) / 860) / 60 * (g.stats["noKnock"] ? .6f : 1), 8); foreach (var c in Stuck) { float e = m.x - c.cx; if (Sign(-e) != f || Abs(e) > 640) continue; c.b.x += Sign(e) * 6; c.b.y = Ground(c.cx) - 11 - c.b.h / 2; if (Abs(e) < 44) { fed++; c.Fly(m, 700); } } if (bead.m.b.Hits(maw)) { caught = true; break; }
                if (Roll(.8f)) { float X = m.x + f * Rand(80, 460), Y = GY - Rand(8, 230); fx.Spark(X, Y, 1, Palette.Css("#fff0d0"), 720, Atan2(m.y - Y, m.x - X), .08f, .1f, .5f); if (Roll(.3f)) fx.Dust(X, Ground(X), 1, look.dust, 260, f > 0 ? PI : 0, .4f); } p.hx += Sin(age * 50) * .8f; if ((int)(t * 2) != (int)((t - F) * 2)) Sfx("howl", .6f, 1.2f); yield return null;
            }
            if (caught) yield return .1f; yield return Bite(maw); if (caught) Bark("MINE!", 22); Spent(); if (fed < 2) yield return 1.3f; else { Bark("hhk—", 18); Sfx("buzz", 1.1f, .6f); q.lid = 0; for (int i = 0; i < 4; i++) { q.ang = 16; q.jaw = .5f; yield return .2f; q.ang = -8; Spill(Mouth.x, Mouth.y, 3, 240); Sfx("clink", .8f, 1.3f); yield return .22f; } } Rest();
        }

        Heap Raise(float X, bool real) { var k = new Heap { x = X, real = real, pic = Art.Put(g.actors, A_ + "heap", Art.Actor + 1, default, 1), eyes = Art.Put(g.actors, A_ + "peek", Art.Actor + 2, default, 1), shade = Art.Put(g.actors, A_ + "shadow", Art.Actor - 1, default, 1) }; k.eyes.enabled = false; heaps.Add(k); return k; }
        IEnumerator Shell()
        {   // goes under, and comes up as two heaps, or three. Look for the eye
            yield return Dive(DirTo()); swimTo = 0; Bark("Which one? WHICH ONE?", 16);
            int n = phase > 1 ? 3 : 2; float gap = n > 2 ? 230 : 280, mid = In(bead.cx, gap * (n - 1) / 2 + 100); int real = Random.Range(0, n); for (int i = 0; i < n; i++) Raise(mid + (i - (n - 1) / 2f) * gap, i == real); var R = heaps[real]; x = R.x - w / 2; for (float t = 0; t < .4f; t += F) { foreach (var k in heaps) k.rise = t / .4f; if (Roll(.4f)) Spill(heaps[Random.Range(0, n)].x, GY - 8, 2, 200); yield return null; } foreach (var k in heaps) k.rise = 1; yield return .1f; R.peek = 1; Sfx("glint", 1.3f, 1.3f); fx.Spark(R.x - 14, Ground(R.x) - 46, 8, Palette.Css("#a8ff5a"), 160); yield return .5f; R.peek = 0; yield return .1f;
            for (int s = 0; s < 1 + phase; s++) { int i = Random.Range(0, n), j = (i + 1 + Random.Range(0, n - 1)) % n; var a = heaps[i]; var b_ = heaps[j]; float xa = a.x, xb = b_.x; Sfx("rustle", 1, 1.2f); for (float t = 0; t < .5f; t += F) { float k = Mathf.SmoothStep(0, 1, t / .5f); a.x = Lerp(xa, xb, k); b_.x = Lerp(xb, xa, k); a.hop = Sin(k * PI); b_.hop = a.hop * .25f; x = R.x - w / 2; if (Roll(.3f)) fx.Dust(a.x, Ground(a.x), 1, look.dust, 140); yield return null; } a.x = xb; b_.x = xa; a.hop = b_.hop = 0; yield return .06f; }
            const float H = 220; foreach (var k in heaps) { k.shake = 1; Warn(k.x - 75, Ground(k.x) - H, 150, H, .62f); } Sfx("warn"); yield return .62f; Sfx("slam", 1.5f, .9f); Sfx("glint", 1.4f, .7f); Shake(10, .4f); g.cam.Kick(0, -7);
            foreach (var k in heaps) { float gy = Ground(k.x); Zone(k.x - 75, gy - H, 150, H, .18f); for (int i = 0; i < 3; i++) fx.Bits(k.x + (i - 1) * 40, gy - 30, 14, i == 1 ? Pale : Gold, 900 - i * 90, -1.57f, .5f, .24f, .8f); fx.Dust(k.x, gy, 10, look.dust, 260); if (!k.real && minions.FindAll(m => !m.dead).Count < 3) { var m = Summon(Mimic, Mathf.FloorToInt(In(k.x, 40) / 32), Mathf.FloorToInt((gy - 1) / 32)); if (m != null) { m.dormant = false; m.state = "tele"; m.t = 0; m.vy = -420; } } }
            x = Clamp(R.x - w / 2, Lo + 30, Hi - w - 30); Bury(); FacePlayer(); yield return Rise(); Roar(); Bark("ME!", 22); Sfx("screech", 1.1f, .9f); yield return .35f; Spent(); yield return 1.35f; Rest();
        }
        /// Somebody has hit it on the crown.
        IEnumerator Popped() { Bark(phase > 2 ? "OW! MY HORN!" : "OW! MY CROWN!", 20); Sfx("screech", 1.2f, 1.2f); Sfx("clink", 1.4f, .8f); g.HitStop(.08f); Shake(8, .3f); Spill(cx, By - 60, 40, 700); hidden = false; soft = true; y = Stood(cx) - h + 60; int s = Room_(-DirTo(), 200); yield return Fly(cx + s * 170, 190, .6f, k => { q.jaw = 1; feet = -s * 360 * k; }); feet = 0; Belly(0, 0); soft = false; q.lid = .8f; yield return 2.4f; Rest(); }

        // ---- phase two: the room is full of gold and it knows every inch
        /// One run on the shield: speed goes into the rises and comes out as flight.
        List<Vector3> Ride(float X, int dir, float v)
        {
            var l = new List<Vector3>(); float Y = Ground(X), last = Y, vy_ = 0; bool air_ = false; for (int i = 0; i < 400; i++) { X += dir * v / 60; if (X < Lo + 100 || X > Hi - 100) break; v = Min(v + 6, 800); float gy = Ground(X); if (air_ || gy > last + vy_ / 60 + 1 && vy_ < -200) { air_ = true; vy_ += 1500 / 60f; Y += vy_ / 60; if (Y >= gy) { Y = gy; air_ = false; vy_ = 0; } } else { vy_ = (gy - last) * 60; Y = gy; } last = Y; l.Add(new Vector3(X, Y, air_ ? 1 : 0)); } return l;
        }
        IEnumerator Surf()
        {   // the biggest shield in the vault, and the longest way down
            int dir = bead.cx > Lo + arena.w / 2 ? 1 : -1; var top = dir > 0 ? dunes[0] : dunes[dunes.Count - 1]; yield return Dive(top.mid > cx ? 1 : -1); finTo = 0; yield return Swim(top.mid - dir * 40, 980); facing = dir; riding = true; Low(); q.ax = 100; q.ay = 50; q.bx = -30; q.by = 70; q.tail = 1; yield return Rise(); Bark("OUT OF MY WAY!", 20); Sfx("clink", 1.4f, .5f);
            for (int n = 0; n < 2; n++)
            {
                facing = dir; var l = Ride(cx, dir, n == 0 ? 380 : 560); if (l.Count < 4) break; for (int i = 0; i < l.Count - 1; i += 9) { var a = l[i]; var b_ = l[Mathf.Min(l.Count - 1, i + 9)]; WarnLine(a.x, a.y - 44, b_.x, b_.y - 44, 88, .7f); } tele = .7f; Sfx("charge", 1, .8f); yield return .7f; Low(); q.ax = 110; q.ay = 60; q.bx = -40; q.by = 80; q.jaw = .6f; q.tail = 1; soft = loose = true; feetRate = 13; Sfx("dash", 1.3f, .6f); Vector3 was_ = l[0];
                for (float i = 0; i < l.Count; i += speedMul) { var o = l[(int)i]; x = o.x - w / 2; y = o.y - h; if (i > 0) feet = Clamp(Atan2(was_.y - o.y, Abs(o.x - was_.x) + .01f) * Mathf.Rad2Deg, -50, 50) * dir; if (o.z > 0 && was_.z == 0) { Sfx("leap", 1.2f, .7f); Spill(o.x, o.y, 24, 520); } if (o.z == 0 && was_.z > 0) { Sfx("slam", 1.2f, 1.1f); Shake(7, .25f); Spill(o.x, o.y, 24, 520); Squash(1.2f, .8f); } was_ = o; hits.Add(new Box(o.x - 78, o.y - 86, 156, 88)); if (o.z == 0 && Roll(.8f)) Spill(o.x - dir * 60, o.y - 4, 2, 460); yield return null; }
                feet = 0; loose = false; feetRate = 9; Sfx("slam", 1.2f); Shake(8, .3f); g.cam.Kick(dir * 8, 0); Spill(cx + dir * 60, By - 40, 26, 520); dir = -dir; yield return n == 0 ? .16f : .02f;
            }
            riding = soft = false; Trail("boss/hoarder.shield", cx, By - 60, new Vector2(1, 1), 40, .5f); yield return Fly(cx + (cx > Lo + arena.w / 2 ? -150 : 150), 110, .5f, k => feet = 360 * k * -facing); feet = 0; Belly(0, 0); yield return 1.8f; Rest();
        }
        IEnumerator Hunt()
        {   // the lights go down and there is a crown in the money, going round you
            yield return Dive(DirTo()); Dim(); Bark("…", 14); int s = bead.cx > cx ? -1 : 1, n = phase > 2 ? 3 : 2; for (int i = 0; i < n; i++)
            {
                float from = bead.cx + s * 430; if (from < Lo + 70 || from > Hi - 70) { s = -s; from = bead.cx + s * 430; } finHot = false; finTo = 0; swimTo = .5f; yield return Swim(from, 1000); facing = -s; finTo = 1; swimTo = 1; float to = In(bead.cx - s * 430, 60); Path(cx - s * 30, to, 70, .55f); Sfx("rustle", 1.1f, .5f); tele = .5f; yield return .55f; finHot = true; Sfx("dash", 1.1f, .5f); for (int k = 0; k < 200 && Abs(to - cx) > 9; k++) { x += Clamp(to - cx, -860 * F, 860 * F); if (Roll(.45f)) Spill(cx + s * 40, Ground(cx) - 8, 2, 420); yield return null; } finHot = false; s = -s; yield return .06f;
            }
            finTo = 0; swimTo = 0; Sfx("howl", .3f, .6f); yield return .8f; for (int i = 0; i < (phase > 2 ? 2 : 1); i++)
            {
                if (i > 0) { yield return Dive(); swimTo = .4f; } yield return Swim(bead.cx + bead.m.vx * .1f, 1400); float X = cx, H = Clamp(GY - bead.cy + 70, 300, 470); swimTo = .35f; shakeT = .7f; WarnCircle(X, Ground(X) - 40, 92, .68f); Warn(X - 92, Ground(X) - H, 184, H, .68f); Sfx("warn"); for (float t = 0; t < .68f; t += F) { swimTo = .35f + t; if (Roll(.6f)) Spill(X + Rand(-80, 80), Ground(X) - 8, 1, 200 + t * 400); yield return null; }
                int dir = Room_(DirTo(), 420); hidden = false; swimTo = 0; y = Stood(X) - h + 140; feet = facing = dir; feet = dir * 80; Sfx("slam", 1.5f, .7f); Sfx("splash", 1.2f, .5f); Shake(13, .5f); g.cam.Punch(1); Spill(X, Ground(X) - 8, 70, 980); Zone(X - 92, Ground(X) - H, 184, H, .18f, new Opt { art = "none", dmg = 2 }); Light(.6f); float to = In(X + dir * 330, 110); Warn(to - 135, Ground(to) - 74, 270, 78, .95f); yield return Fly(to, H + 60, .95f, k => q.jaw = k < .3f ? 1.2f : 0); Belly(135, 1); yield return .1f;
            }
            yield return 1.3f; Rest();
        }

        // ---- the look of wanting
        Vector2 End(Vector2 e, float a) { float dx = Cos(a), dy = Sin(a); var v = e; for (int i = 0; i < 90; i++) { v += new Vector2(dx, dy) * 24; if (v.x < Lo - 20 || v.x > Hi + 20 || v.y > Ground(v.x) || v.y < arena.y - 10) break; } return v; } float Aim(Vector2 e) => Atan2(bead.cy - e.y, bead.cx - e.x);
        static float Turned(float a, float to, float by) => Mathf.MoveTowardsAngle(a * Mathf.Rad2Deg, to * Mathf.Rad2Deg, by * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        IEnumerator Gaze()
        {   // up a wall, or the roof, upside down, and it looks at what you are carrying. Twice, … and again
            string side = "ceil"; foreach (var (s, W_) in new[] { ("left", Lo), ("right", Hi) }) if (Abs(W_ - bead.cx) is > 300 and < 780) side = s; if (side == "ceil") yield return ToCeil(bead.cx + (bead.cx > Lo + arena.w / 2 ? -390 : 390), .6f); else { float wl = side == "right" ? Hi : Lo; if (Abs(wl - cx) < 560) yield return Gallop(wl, 760); yield return ToWall(side, 330, Clamp(Abs(wl - cx) / 900, .4f, .85f)); } int n = phase > 2 ? 4 : 3; for (int i = 0; i < n; i++)
            {
                q.eye = 1; q.lid = -.4f; q.sq = .8f; q.hx = 120; q.hy = 110; q.jaw = .2f; float wind = i == 0 ? .85f : i == 2 ? .95f : .5f; tele = wind + .1f; Sfx("charge", 1.1f, 1.2f + i * .06f); if (i == 2 && surface != "ceil") { prowling = true; float up = Rand(200, 260); for (float t = 0; t < .4f && y + h / 2 < GY - up; t += F) { y += 260 * F; yield return null; } prowling = false; } var e = Eye; float a = Aim(e); var m = WarnLine(e.x, e.y, e.x, e.y, 34, wind); for (float t = 0; t < wind; t += F) { e = Eye; if (t < wind - .3f) a = Turned(a, Aim(e), 5 * F); m.a = e; m.b = End(e, a); if (Roll(.5f)) { float k = Rand(0, TAU); fx.Spark(e.x + Cos(k) * 60, e.y + Sin(k) * 60, 1, Pale, 260, k + PI, .1f, .1f, .22f); } yield return null; }
                Sfx("laser", 1.1f, .8f + i * .05f); Shake(5, .3f); for (float t = 0; t < .3f; t += F) { e = Eye; beamA = e; beamB = End(e, a); beamT = .05f; var d = beamB - beamA; float L = d.magnitude; for (float k = 24; k < L; k += 26) hits.Add(new Box(e.x + d.x / L * k - 14, e.y + d.y / L * k - 14, 28, 28)); if (Roll(.6f)) fx.Spark(beamB.x, beamB.y, 2, Pale, 320, -1.57f, 2.6f, .15f, .4f); yield return null; } beamT = 0; yield return .08f;
            }
            q.lid = 1; float X = In(bead.cx, 110); X = cx + Clamp(X - cx, -620, 620); Warn(X - 135, Ground(X) - 74, 270, 78, .72f); yield return Fly(X, 60, .72f); Belly(135, 1); q.lid = 1; yield return 1.1f; Rest();   // it smarts
        }

        // ---- the last of it: nothing left to carry, so it is quick
        IEnumerator Pinball()
        {   // off the wall, off the other wall, … and off the ceiling
            string side = cx > Lo + arena.w / 2 ? "right" : "left"; for (int i = 0; i < 3; i++)
            {
                bool last = i == 2; float edge = side == "right" ? Hi : Lo; if (last) { yield return ToCeil(Clamp(cx + (edge > cx ? 260 : -260), Lo + 200, Hi - 200), .4f); yield return .45f; } else { float want = Clamp(bead.cx + (side == "right" ? 520 : -520), Lo, Hi); if (Abs(want - edge) > 60 && Abs(edge - bead.cx) > 760) { yield return ToCeil(want, .42f); } else yield return ToWall(side, Rand(300, 380), .42f); } yield return .06f; FacePlayer(); var P = new Vector2(cx, cy); var T = new Vector2(bead.cx + bead.m.vx * .12f, bead.cy); var d = (T - P).normalized; if (d.y < .22f) d = new Vector2(d.x < 0 ? -1 : 1, .24f).normalized; float L = 0; Vector2 e = P; while (L < 1700) { L += 12; e = P + d * L; if (e.y > Stood(e.x) - h / 2 || e.x < Lo + 100 && d.x < 0 || e.x > Hi - 100 && d.x > 0) break; }
                facing = d.x > 0 ? 1 : -1; Reach_(); q.jaw = 1; feet = facing * Clamp(-Atan2(d.y, Abs(d.x)) * Mathf.Rad2Deg, -80, 0); feetRate = 16; surface = "floor"; tele = .42f; Sfx("charge", 1, 1.2f); WarnLine(P.x, P.y, e.x, e.y + 20, 104, last ? .5f : .42f); yield return last ? .5f : .42f; Sfx("dash", 1.3f, .7f); for (float k = 0; k < L; k += 1250 * F) { var v = P + d * k; x = v.x - w / 2; y = v.y - h / 2; if (Roll(.7f)) fx.Spark(cx, cy, 2, Rose, 200); yield return null; } x = Clamp(e.x, Lo + 90, Hi - 90) - w / 2; Belly(last ? 140 : 0, last ? 2 : 0); if (!last) { q.fly = 0; yield return .1f; } side = facing > 0 ? "right" : "left";
            }
            yield return 1.3f; Rest();
        }
        IEnumerator Snatch()
        {   // straight at your purse. What it takes you can knock out of it again
            for (int i = 0; i < 3; i++)
            {
                FacePlayer(); int f = facing; float to = In(bead.cx + f * 300, 125); if (Abs(to - cx) < 160) { f = -f; facing = f; to = In(cx + f * 420, 125); } Low(); q.jaw = 1; q.ax = 120; q.ay = 40; q.bx = 130; q.by = 50; float wind = i == 2 ? .75f : .42f; tele = wind; if (i == 2) { soft = true; yield return Fly(cx - f * 120, 60, .3f); soft = false; FacePlayer(); Low(); q.ax = 120; q.ay = 40; } Path(cx + f * 40, to + f * 110, 84, wind); Sfx("rustle", 1, 1.3f); yield return wind; prowling = true; grabbing = true; soft = true; Sfx("dash", 1.1f, .8f); for (int k = 0; k < 200 && Abs(to - cx) > 9; k++) { x += Clamp(to - cx, -980 * F, 980 * F); hits.Add(new Box(cx - 60 + f * 40, Stood(cx) - 82, 150, 80)); if (Roll(.6f)) Spill(cx - f * 60, Ground(cx), 1, 300); yield return null; } prowling = grabbing = soft = false; q.ax = 60; yield return .08f;
            }
            if (stolen > 0) { Bark("Hee. Mine now.", 16); } Spent(); yield return 1.35f; Rest();
        }
        public override void OnHitPlayer() { if (!grabbing || save.glints <= 0) return; int n = Mathf.Min(save.glints, 30); save.glints -= n; stolen += n; Bark("MINE!", 22); Sfx("glint", 1.4f, 1.2f); fx.Spark(bead.cx, bead.cy, 14, Gold, 420); }
        protected override void OnHurt(float dmg, string src) { if (!hidden && p.open > .5f) { hp -= dmg * 1.1f; vsx += 2; fx.Bits(Clamp(bead.cx, x, x + w), Clamp(bead.cy, y, y + h), 7, Gold, 420, -1.57f, 1.2f); Sfx("clink", .9f, 1.3f); } if (stolen > 0) { int n = Mathf.Min(stolen, 6); stolen -= n; Glint.Burst(g, cx, cy, n); } if (hidden && fin > .5f && hp > dmg) Interrupt(Popped()); }
        IEnumerator Avalanche()
        {   // what it has not got on its back, it has above the ceiling. Stand under it. Until it lets go
            FacePlayer(); Roar(); tele = .4f; Bark("ALL OF IT! MINE!", 20); yield return .4f; const float gapW = 190, G = 1400, v0 = 480; float y0 = Max(arena.y + 26, GY - 600), lo = Lo + gapW / 2 + 40, hi = Hi - gapW / 2 - 40, c = Clamp(bead.cx + Rand(-110, 110), lo, hi); yield return ToCeil(c, .5f); Sfx("bossRoar", 1, 1.1f); Shake(8, 1.1f);
            for (int v = 0; v < 3; v++)
            {
                if (v > 0) { int s = Pick(-1, 1); float d = Rand(200, 280); if (c + s * d < lo || c + s * d > hi) s = -s; c = Clamp(c + s * d, lo, hi); facing = c > cx ? -1 : 1; } float g0 = c - gapW / 2, g1 = c + gapW / 2, fall = (-v0 + Mathf.Sqrt(v0 * v0 + 2 * G * (GY - 11 - y0))) / G; if (g0 - Lo > 4) Warn(Lo, y0, g0 - Lo, GY - y0, .85f + fall * speedMul); if (Hi - g1 > 4) Warn(g1, y0, Hi - g1, GY - y0, .85f + fall * speedMul); Sfx("warn"); prowling = true; for (float t = 0; t < .85f; t += F) { x += Clamp(c - cx, -520 * F, 520 * F); y = roof; yield return null; } prowling = false; shakeT = .5f; q.jaw = 1;
                for (float X = Lo + 14; X < Hi - 6; X += 40) if (X < g0 - 8 || X > g1 + 8) g.Add(new Coin(this, X + Rand(-3, 3), y0 + Rand(-8, 8), new Vector2(0, v0), G, false)); Sfx("glint", 1.2f, .7f); Sfx("clink", 1.2f, .8f); Shake(5, .4f); yield return v == 2 ? .35f : .72f;
            }
            Warn(cx - 150, cy + 40, 300, GY - cy - 40, .85f); Bark("…and me!", 18); shakeT = .8f; yield return .6f; yield return Fall(cx, .3f, 150, 1); q.lid = .9f; yield return 1.7f; Rest();   // spent
        }

        // ================================================================= the puppet
        Strip neck, tail; float lastTh, lag; static Vector2 P2(float X, float Y) => new Vector2(X, Y); static Vector2 Turn2(Vector2 v, float a) { float c = Cos(a * Mathf.Deg2Rad), s_ = Sin(a * Mathf.Deg2Rad); return new Vector2(v.x * c - v.y * s_, v.x * s_ + v.y * c); } static Vector2 Cubic(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) { float m = 1 - t; return a * (m * m * m) + b * (3 * m * m * t) + c * (3 * m * t * t) + d * (t * t * t); }
        void Set(string n, Vector2 at, float rot, float k = 1) { var t = parts[n][0].transform; t.localPosition = at; t.localRotation = Quaternion.Euler(0, 0, rot); t.localScale = new Vector3(k, k, 1); }
        /// A limb is drawn pointing left from its joint: turn it and stretch it to reach. Returns its angle.
        float Bone(string n, Vector2 a, Vector2 b_, float len) { var d = b_ - a; float r = Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg; Set(n, a, r); parts[n][0].transform.localScale = new Vector3(d.magnitude / len, 1, 1); return r; }
        static Vector2 Joint(Vector2 a, Vector2 c, float l1, float l2, float side) { var d = c - a; float D = d.magnitude, st = Mathf.Max(1, D / (l1 + l2) * 1.002f); l1 *= st; l2 *= st; D = Mathf.Max(D, Mathf.Abs(l1 - l2) + .05f); float w = Mathf.Acos(Mathf.Clamp((D * D + l1 * l1 - l2 * l2) / (2 * D * l1), -1, 1)) * Mathf.Rad2Deg; return a + Turn2(d.normalized * l1, w * side); }
        /// A long painted strip bent along a line of points. Its back is uppermost: side -1 when it runs forward, 1 when it runs behind.
        class Strip
        {
            public readonly Vector2[] at; readonly GlintHoarder k; readonly Mesh mesh = new Mesh(); readonly MeshRenderer r; readonly Material paint, flash; readonly Vector3[] v; readonly float wide;
            public Strip(GlintHoarder k, string art, int n, float wide, int order)
            {
                this.k = k; this.wide = wide; at = new Vector2[n]; v = new Vector3[n * 3]; var uv = new Vector2[n * 3]; var col = new Color[n * 3]; var tri = new List<int>(); for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) { int q = i * 3 + j; uv[q] = new Vector2(i / (n - 1f), 1 - j / 2f); col[q] = Color.white; if (i < n - 1 && j < 2) tri.AddRange(new[] { q, q + 3, q + 1, q + 1, q + 3, q + 4 }); }
                mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri.ToArray(); paint = Art.TexMat(A_ + art); flash = new Material(Art.Flash) { mainTexture = paint.mainTexture }; r = Art.Mesh(k.rig.root, mesh, paint, order, art);
            }
            public void Lay(float side) { r.sharedMaterial = k.flashT > 0 ? flash : paint; int n = at.Length; for (int i = 0; i < n; i++) { var d = (at[Mathf.Min(n - 1, i + 1)] - at[Mathf.Max(0, i - 1)]).normalized; var o = new Vector2(-d.y, d.x) * side * wide / 2; for (int j = 0; j < 3; j++) v[i * 3 + j] = at[i] + o * (1 - j); } mesh.vertices = v; mesh.RecalculateBounds(); }
            public void Show(bool on) => r.enabled = on; public void Free() { if (r) Kit.Kill(r.gameObject); Object.Destroy(mesh); Object.Destroy(flash); }
        }
        Transform T(string n, int i = 0) => parts[n][i].transform; void Show(string n, bool on) { foreach (var r in parts[n]) r.enabled = on; } static Quaternion Rot(float a) => Quaternion.Euler(0, 0, a);
        protected override void Draw(float dt)
        {
            if (rig == null || parts.Count == 0) return; tr.localPosition += Vector3.down * sunk / 32; var root = rig.root; float br = Sin(age * 2.2f) * .014f, fly = p.fly; bool under = mode == "dormant" || mode == "intro" && raised < 2, gone = hidden || under && !stood; foreach (var kv in parts) foreach (var r in kv.Value) r.enabled = !gone; bool ribs = phase > 2 || mode == "dying"; if (!gone) { Show("hoard", phase < 2 && !ribs); Show("hoard2", phase == 2 && !ribs); Show("ribs", ribs); Show("gem", ribs); Show("gem.glow", ribs); } neck.Show(!gone); tail.Show(!gone);
            float shk = shakeT > 0 ? Sin(age * 44) : 0; if (under && !gone) { foreach (var n in new[] { "hoard", "skull", "jaw", "maw", "horn", "horn2", "eye", "eye.glow", "uarm", "farm", "claw", "uarm2", "farm2", "claw2" }) Show(n, false); neck.Show(false); } float wound = Cos(spin) * p.roll + 1 - p.roll, flat = Sign(wound) * Max(.34f, Abs(wound)), mid = 1.3f; root.localRotation = Quaternion.identity; root.localScale = new Vector3(1, flat == 0 ? 1 : flat, 1); root.localPosition = new Vector3(shk * .03f, (prowling ? Abs(Sin(walkPh)) * .1f : 0) + mid * (1 - root.localScale.y), 0);
            // the back: hinged at the hip, upright when it rears, level when it goes down on its hands
            float low = Mathf.Clamp01(p.sq), th = Lerp(29, 79, low) - p.rear * 23 + br * 60 + shk * 2 + fly * 6; var hip = P2(.95f + low * .3f - p.rear * .1f, Lerp(2.62f, 1.25f, low) + p.rear * .16f + br); var up = P2(-Sin(th * Mathf.Deg2Rad), Cos(th * Mathf.Deg2Rad)); var back = P2(up.y, -up.x); Set("body", hip, th); var S = hip + up * 2.12f;
            // the hoard rides on it and always lags a little; what is left of it, and the gem
            float jig = shakeT > 0 ? Sin(age * 50) * .05f : tele > 0 ? Sin(age * 36) * .012f : 0, vel = Mathf.Clamp((th - lastTh) / Max(dt, .008f), -260, 260); lastTh = th; lag = Mathf.Lerp(lag, vel * -.045f, Mathf.Clamp01(dt * 9)); var seat = hip + up * 1.22f + back * .52f + P2(jig, Abs(jig) * .5f); float lean = th * .42f - 25 + lag + Sin(age * 1.4f) * 1.1f + jig * 26; foreach (var n in new[] { "hoard", "hoard2", "ribs" }) Set(n, seat, lean);
            var gemAt = seat + Turn2(P2(.36f, 1.05f), lean); Set("gem", gemAt, lean * .5f + Sin(age * 2) * 7, 1 + Sin(age * 7) * .04f); Set("gem.glow", gemAt, 0); var glow = parts["gem.glow"][0]; glow.color = Color.white.A(burn * (.75f + Sin(age * 7) * .25f));
            // hind legs
            float st = prowling ? 1 : 0; var f1 = P2(Lerp(.12f, 0, low) + Sin(walkPh) * .55f * st, .42f + Max(0, Cos(walkPh)) * .4f * st); var f2 = P2(Lerp(1.78f, 1.95f, low) - Sin(walkPh) * .55f * st, .42f + Max(0, -Cos(walkPh)) * .4f * st); f1 = Vector2.Lerp(f1, hip + P2(1.7f, -.95f + Sin(age * 9) * .12f), fly); f2 = Vector2.Lerp(f2, hip + P2(2.05f, -.45f - Sin(age * 9) * .12f), fly); var h1 = hip + P2(-.06f, -.08f); var h2 = hip + P2(.22f, 0); var k1 = Joint(h1, f1, 1.32f, 1.28f, -1); var k2 = Joint(h2, f2, 1.32f, 1.28f, -1); if (fly < .5f) { k1.y = Max(k1.y, .4f); k2.y = Max(k2.y, .4f); }
            Bone("thigh", h1, k1, 1.15f); Bone("shin", k1, f1, 1.12f); Set("foot", f1, -Max(0, Cos(walkPh)) * 24 * st + fly * 120); Bone("thigh2", h2, k2, 1.15f); Bone("shin2", k2, f2, 1.12f); Set("foot2", f2, -Max(0, -Cos(walkPh)) * 24 * st + fly * 120);
            // tail: down, along the floor, and up again, with the key on the end of it
            float w1 = Sin(age * (1.6f + p.tail * 4)), w2 = Sin(age * (1.6f + p.tail * 4) - 1.3f); var t0 = hip - up * .3f + back * .12f; var t1 = t0 + P2(1.3f, -.75f + p.rear * .1f); var t2 = P2(hip.x + 2.5f, .1f + w1 * .1f); var t3 = P2(hip.x + 4.1f - low * .2f, 1.25f + p.tail * .8f + w2 * .22f); t1 = Vector2.Lerp(t1, hip + P2(1.5f, .1f + w1 * .1f), fly); t2 = Vector2.Lerp(t2, hip + P2(2.9f, .25f + w1 * .25f), fly); t3 = Vector2.Lerp(t3, hip + P2(4.3f, .35f + w2 * .5f), fly); for (int i = 0; i < tail.at.Length; i++) { float u = i / (tail.at.Length - 1f); var v = Cubic(t0, t1, t2, t3, u); if (fly < .5f) v.y = Max(v.y, Lerp(.6f, .12f, u)); tail.at[i] = v; } tail.Lay(1); { int n = tail.at.Length; var d = tail.at[n - 1] - tail.at[n - 2]; Set("key", tail.at[n - 1] + d.normalized * .12f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + w2 * 9); }
            // head at the end of its neck
            float sway = Sin(age * 1.9f) * 1.6f; var H = P2(-(p.hx + Sin(age * 1.3f) * 1.5f) / 32, (p.hy + sway) / 32); float open = Clamp(p.jaw + (barkT > .8f ? .3f : 0), 0, 1.2f), hi = -(p.ang + open * 18), dn = -(p.ang - open * 27); var nape = H + Turn2(P2(.5f, .3f), hi); var c1 = S + up * (.5f + (nape - S).magnitude * .22f); var c2 = nape + Turn2(P2(1.05f, .12f), hi); for (int i = 0; i < neck.at.Length; i++) neck.at[i] = Cubic(S - up * .35f, c1, c2, H + Turn2(P2(.1f, .28f), hi), i / (neck.at.Length - 1f)); neck.Lay(-1);
            void At(string n, float k, float X, float Y) => Set(n, H + Turn2(P2(X, Y), k), k); At("skull", hi, 0, 0); At("jaw", dn, 0, 0); At("maw", (hi + dn) / 2, 0, 0); T("maw").localScale = new Vector3(1, .1f + Mathf.Tan(open * 22.5f * Mathf.Deg2Rad) * 5.2f, 1); At("horn2", hi, .02f, .88f); At("horn", hi, .22f, .8f); T("horn2").localRotation *= Rot(9); At("eye.glow", hi, 0, .55f); At("eye", hi, -.2f, .6f);
            float shut = Mathf.Clamp01(blink > 0 ? 1 : p.lid), wide = p.lid < 0 ? -p.lid : 0; T("eye").localScale = new Vector3(1 + wide * .15f, 1 - shut * .8f + wide * .4f, 1); parts["eye.glow"][0].color = Color.white.A((.3f + p.eye * .7f) * (1 - shut));
            // arms: elbow and wrist; and past the cuff of the near one, a chain
            int used = 0; void Arm(string up_, string fore, string hand, Vector2 sh, float X, float Y, bool chain)
            {
                const float l1 = .97f, l2 = .92f; var W = P2(-X / 32, Y / 32); var d = W - sh; float L = d.magnitude, full = l1 + l2; if (!chain && L > full * 1.1f) { W = sh + d / L * full * 1.1f; L = full * 1.1f; } bool far = L > full * 1.12f; var dir = d / Max(.01f, d.magnitude); var end = far ? sh + dir * full * 1.05f : W; var el = Joint(sh, end, l1, l2, 1); Bone(up_, sh, el, l1); float a = Bone(fore, el, end, l2); Set(hand, W, Y < 26 ? 4 : a * .7f - 6 + Sin(age * 2.3f + X) * 3);
                if (far && !gone) for (float k = full * 1.05f + .1f; k < L - .1f && used < links.Length; k += .34f) { var ln = links[used++]; ln.enabled = true; var at = sh + dir * k; ln.transform.position = root.TransformPoint(new Vector3(at.x, at.y + Sin(k * 3 + age * 30) * .04f * Mathf.Clamp01(L - k), 0)); var wd = root.TransformVector(dir); ln.transform.rotation = Rot(Mathf.Atan2(wd.y, wd.x) * Mathf.Rad2Deg); ln.transform.localScale = new Vector3(1, used % 2 == 0 ? 1 : .62f, 1); }
            }
            float sw = prowling ? Sin(walkPh) * (low > .7f ? 26 : 8) : 0, li = prowling && low > .7f ? 18 : 0; Arm("uarm", "farm", "claw", hip + up * 1.78f - back * .1f, p.ax - sw, p.ay + Max(0, -Cos(walkPh)) * li, true); Arm("uarm2", "farm2", "claw2", hip + up * 1.84f - back * .34f, p.bx + sw, p.by + Max(0, Cos(walkPh)) * li, false); for (int i = used; i < links.Length; i++) links[i].enabled = false;
            Hill(under); Treasure(dt); Heaps(); Say(); Glare();
            shade.enabled = !gone && mode != "dying" && !loose && surface == "floor"; shade.transform.position = U.W(cx, By + 1); shade.transform.localRotation = Rot(feet); shade.transform.localScale = new Vector3(1.6f, 1, 1); bool dizzy = mode == "fight" && !hidden && (stunned || p.open > .8f); var hd = Of("skull", -4, 48); for (int i = 0; i < 3; i++) { stars[i].enabled = dizzy; if (!dizzy) continue; float a = age * 5 + i * TAU / 3; stars[i].transform.position = U.W(hd.x + Cos(a) * 40, hd.y + Sin(a) * 9); stars[i].sortingOrder = Sin(a) > 0 ? Art.Actor + 9 : Art.Actor; }
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.t += dt; float f = m.t / m.life; if (f >= 1) { Kit.Kill(m.r.gameObject); marks.RemoveAt(i); continue; } m.r.color = Color.white.A(1 - f * f); m.r.transform.localScale = new Vector3(m.s.x * (1 + f * .08f), m.s.y * (1 - f * .3f), 1); }
        }
        void Hill(bool under)
        {
            hill.enabled = jewel.enabled = under; if (!under) return; float jx = shakeT > 0 ? Sin(age * 50) * 3 : 0, br = Sin(age * 1.3f) * .012f + (mode == "intro" ? .02f : 0) * Sin(age * 3), Y = GY + 6 - raised * 92 - (stood ? Abs(Sin(age * 9)) * 4 : 0); hill.transform.position = U.W(cx + jx, Y); hill.transform.localScale = new Vector3(1 + br, 1 - br, 1); hill.transform.localRotation = Rot(stood ? Sin(age * 5) * 1.6f : 0);
            jewel.transform.position = U.W(cx + jx - 74, Y - 74 - br * 80); float open = Mathf.Clamp(lookT, .05f, 1.3f); jewel.transform.localScale = new Vector3(.62f, .62f * Mathf.Min(1, .12f + open), 1); jewel.color = Color.Lerp(new Color(.62f, .5f, .6f), Color.white, open); if (open > .9f && Rnd() < .04f) fx.Spark(cx - 80, Y - 90, 1, Rose, 20, -1.57f, 2, .16f, .5f);
        }
        /// The money it swims in, the hump it makes, the crown it shows, the shield it rides.
        void Treasure(float dt)
        {
            for (int i = 0; i < sea.Count; i++) { var s = sea[i]; float X = i * 8, k = flood <= 0 ? 0 : Mathf.SmoothStep(0, 1, (flood - Mathf.Abs(X + 4 - cx0) * .035f) * 1.8f) - Mathf.Clamp01(drain); s.enabled = k > 0; if (k > 0) s.transform.position = new Vector3(X, -GY / 32 - (1 - k) * 1.3f, 0); }
            foreach (var d in dunes) if (d.r.enabled) d.r.transform.position = U.W(d.mid, GY + (1 - Mathf.SmoothStep(0, 1, d.rise) + drain * .3f) * (d.h * 32 + 20));
            float gy = Stood(cx); bulge.enabled = swim > .03f; if (bulge.enabled) { float j = shakeT > 0 ? Sin(age * 55) * 3 : 0; bulge.transform.position = U.W(cx + j, gy + 6); bulge.transform.localRotation = Rot(Tilt(cx)); bulge.transform.localScale = new Vector3((.7f + swim * .25f + heave * .12f) * -facing, swim * (.72f + heave * .3f + (shakeT > 0 ? Abs(Sin(age * 40)) * .22f : 0) + Sin(age * 14) * .04f * heave), 1); }
            finPic.enabled = fin > .03f; if (finPic.enabled) { bool bare = phase > 2; if (bare != finBare) { finBare = bare; finPic.sprite = Art.Get(A_ + (bare ? "horn" : "fin")); } finPic.transform.position = U.W(cx + facing * 4, gy + (1 - fin) * 80 - (bare ? 20 : 26)); finPic.transform.localRotation = Rot(Tilt(cx) + (bare ? facing * 14 : -facing * (finHot ? 16 : 4)) + Sin(age * 11) * 3); finPic.transform.localScale = new Vector3(-facing, 1, 1) * (bare ? 1.3f : 1.3f); }
            board.enabled = riding && !hidden; if (board.enabled) { board.transform.position = body.TransformPoint(new Vector3(.1f, .12f, 0)); board.transform.rotation = body.rotation; }
            for (int i = pours.Count - 1; i >= 0; i--) { var c = pours[i]; c.t += dt; if (c.t > c.life) { c.Free(); pours.RemoveAt(i); continue; } float top = 0, bot = Mathf.Lerp(top, Ground(c.x) + 20, Mathf.Clamp01(c.t * 3)), head = Mathf.Lerp(top, bot, Mathf.Clamp01((c.t - c.life + .4f) * 2.6f)), W = 1.5f + Mathf.Sin(age * 20 + c.x) * .06f; Vector3 a = U.W(c.x, head), b_ = U.W(c.x, bot); c.m.vertices = new[] { a + Vector3.right * W * .8f, a - Vector3.right * W * .8f, b_ + Vector3.right * W, b_ - Vector3.right * W }; float u = -c.t * 2.6f, L = (bot - head) / 32 / 8; c.m.uv = new[] { new Vector2(u, 1), new Vector2(u, 0), new Vector2(u + L, 1), new Vector2(u + L, 0) }; c.m.RecalculateBounds(); }
        }
        bool finBare; float cx0 = 29;
        void Heaps()
        {
            foreach (var k in heaps) { float jx = k.shake > 0 ? Sin(age * 52 + k.x) * 3 : 0, s = Mathf.SmoothStep(0, .98f, k.rise), Y = Ground(k.x) + 2 - k.hop * 46; k.pic.transform.position = U.W(k.x + jx, Y); k.pic.transform.localScale = new Vector3(s * (1 + k.hop * .05f), s * (1 + (k.shake > 0 ? Sin(age * 40) * .04f : 0)), 1); k.pic.transform.localRotation = Rot(k.hop * Sin(age * 20) * 4); k.eyes.enabled = k.peek > 0; k.eyes.transform.position = U.W(k.x, Y - 50); k.eyes.transform.localScale = new Vector3(.8f, .8f, 1); k.shade.transform.position = U.W(k.x, Ground(k.x) + 1); k.shade.transform.localScale = new Vector3(s, 1, 1); }
        }
        void Glare()
        {
            bool on = beamT > 0 && mode == "fight"; beam.enabled = flare2.enabled = on; bool wind = p.eye > .8f && tele > 0 && p.lid < -.1f; flare.enabled = on || wind; if (flare.enabled) { var e = Eye; flare.transform.position = U.W(e.x, e.y); flare.transform.localScale = Vector3.one * (on ? .85f + Sin(age * 60) * .12f : .6f + Sin(age * 30) * .15f); flare.color = Pale.A(on ? .75f : .5f); } if (!on) return;
            Vector3 a = U.W(beamA.x, beamA.y), b_ = U.W(beamB.x, beamB.y), d = b_ - a; a.z = b_.z = -.3f; float L = d.magnitude; var n = new Vector3(-d.y, d.x, 0) / L * (.78f + Sin(age * 55) * .07f); beamMesh.vertices = new[] { a + n * .6f, a - n * .6f, b_ + n, b_ - n }; float u = -age * 5; beamMesh.uv = new[] { new Vector2(u, 1), new Vector2(u, 0), new Vector2(u + L / 4, 1), new Vector2(u + L / 4, 0) }; beamMesh.RecalculateBounds(); flare2.transform.position = b_; flare2.transform.localScale = Vector3.one * (.9f + Sin(age * 47) * .2f); flare2.color = Pale.A(.7f);
        }
    }
}
