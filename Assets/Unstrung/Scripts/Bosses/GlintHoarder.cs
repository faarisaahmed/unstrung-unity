using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Glint Hoarder, Who Kept Everything: an old coin purse grown into a beast, asleep inside its own pile. Every coin it
    /// throws bites into the floor, and every coin it throws, it wants back.
    [BossId("hoarder")]
    public class GlintHoarder : Boss
    {
        const string A_ = "boss/hoarder."; static readonly Color Gold = Palette.Css("#f3c04a"), Pale = Palette.Css("#fff0b0"), Hide = Palette.Css("#3a7b72"), Rose = Palette.Css("#ff5a84");
        static readonly string Mimic = DB.Minion("{\"id\":\"hoard_mimic\",\"name\":\"Pinched Purse\",\"hp\":30,\"dmg\":1,\"size\":[40,34],\"behavior\":\"mimic\",\"params\":{\"wake\":400,\"vx\":220,\"vy\":560,\"interval\":1.0},\"weight\":1,\"journal\":\"Somebody's purse, once. The Hoarder swallowed it whole and it learned the trade from inside.\",\"kills\":10}");
        /// Pixels forward of and above its feet. h: hinge of the jaw. a: near wrist. b: far wrist.
        class Pose
        {
            public float hx = 104, hy = 74, ang, jaw, ax = 92, ay = 17, bx = 68, by = 18, rear, sq, eye, lid, sink, open, tail;
            public void Ease(Pose t, float k, float s) { void E(ref float v, float to, float q) => v += (to - v) * q; E(ref hx, t.hx, k); E(ref hy, t.hy, k); E(ref ang, t.ang, k); E(ref jaw, t.jaw, k); E(ref ax, t.ax, k); E(ref ay, t.ay, k); E(ref bx, t.bx, k); E(ref by, t.by, k); E(ref rear, t.rear, s); E(ref sq, t.sq, s); E(ref eye, t.eye, s); E(ref lid, t.lid, s); E(ref sink, t.sink, s); E(ref open, t.open, s); E(ref tail, t.tail, s); }
        }
        readonly Pose p = new Pose(), q = new Pose(); float rate = 12, barkT, blink, shakeT, walkPh, burn, grave, graveT, graveX; bool hidden, prowling;
        class Heap { public float x, rise, hop, peek, shake; public bool real; public SpriteRenderer pic, eyes, shade; } readonly List<Heap> heaps = new List<Heap>(); readonly SpriteRenderer lair, lairEyes, shade;
        class Mark { public SpriteRenderer r; public float t, life; public Vector3 s; } readonly List<Mark> marks = new List<Mark>(); readonly List<Coin> coins = new List<Coin>();
        readonly Dictionary<string, List<SpriteRenderer>> parts = new Dictionary<string, List<SpriteRenderer>>(); readonly List<GameObject> mine = new List<GameObject>(); readonly SpriteRenderer[] links = new SpriteRenderer[26], stars = new SpriteRenderer[3];
        readonly Mesh beamMesh; readonly MeshRenderer beam; readonly SpriteRenderer flare, flare2; Vector2 beamA, beamB; float beamT;

        public GlintHoarder(Game g, Marker m) : base(g, m, new BossCfg { id = "hoarder", music = "boss_optional", w = 180, h = 130, stagger = 70, staggerWindow = 2.4f, staggerTime = 1.6f, glints = 400, introTime = 2.6f, warn = new Color(1, .87f, .55f) })
        {
            if (dead) return; Flat(); trigger = new Box(cx - 420, arena.y, 840, arena.h); p.sink = q.sink = 1;
            lair = Own(A_ + "heap", Art.Actor + 7); lairEyes = Own(A_ + "peek", Art.Actor + 8); shade = Own(A_ + "shadow", Art.Actor - 2); for (int i = 0; i < 26; i++) links[i] = Own(A_ + "link", Art.Actor + 5); for (int i = 0; i < 3; i++) stars[i] = Own("shot/hoarder_star", Art.Actor + 9);
            flare = Own("fx/soft", Art.Actor + 17, false); flare2 = Own("fx/soft", Art.Actor + 17, false); Art.Tex("shot/hoarder_beam").wrapMode = TextureWrapMode.Repeat; beamMesh = new Mesh(); beamMesh.MarkDynamic(); beamMesh.vertices = new Vector3[4]; beamMesh.uv = new Vector2[4]; beamMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white }; beamMesh.triangles = new[] { 0, 1, 2, 2, 1, 3, 0, 2, 1, 2, 3, 1 }; beam = Art.Mesh(g.actors, beamMesh, Art.TexMat("shot/hoarder_beam"), Art.Actor + 16, "hoarder beam"); beam.enabled = false; mine.Add(beam.gameObject);
            if (rig != null) foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name.StartsWith(A_)) { string n = r.name.Substring(A_.Length); if (!parts.TryGetValue(n, out var l)) parts[n] = l = new List<SpriteRenderer>(); l.Add(r); }
        }
        SpriteRenderer Own(string n, int order, bool lit = true) { var r = Art.Put(g.actors, n, order, default, 1, 0, lit); r.enabled = false; mine.Add(r.gameObject); return r; }
        /// The fight happens on the level floor between the dune and the gate.
        void Flat()
        {
            int row = Mathf.RoundToInt(groundY / 32) - 1, a = Mathf.FloorToInt(cx / 32), b = a; bool Ok(int t) { char c = room.At(t, row); return t > 0 && t < room.w - 1 && !Room.Solid(c) && c != '/' && c != '\\' && !Room.Solid(room.At(t, row - 1)) && Room.Solid(room.At(t, row + 1)) && !room.markers.Exists(k => k.kind == "gate" && k.tx == t); }
            while (Ok(a - 1)) a--; while (Ok(b + 1)) b++; arena = new Box(a * 32, arena.y, (b - a + 1) * 32, groundY - arena.y);
        }
        public override void Gone() { Bury(); foreach (var o in mine) if (o) Kit.Kill(o); foreach (var m in marks) if (m.r) Kit.Kill(m.r.gameObject); }

        // ================================================================= body
        float GY => groundY; float By => y + h; float Lo => arena.x; float Hi => arena.x + arena.w; float F => speedMul / 60; float In(float X, float pad) => Clamp(X, Lo + pad, Hi - pad); static bool Roll(float chance) => Rnd() < chance; float Fwd(float d) => cx + facing * d;
        /// A box `w` wide that begins `d` px in front of its middle.
        Box Ahead(float d, float W, float up, float H) => new Box(facing > 0 ? cx + d : cx - d - W, GY - up, W, H); void Hit(Box r, float life, Opt o = null) => Zone(r.x, r.y, r.w, r.h, life, o); void Chalk(Box r, float life) => Warn(r.x, r.y, r.w, r.h, life);
        Vector2 OnHead(float f, float u) { float a = (p.ang + p.jaw * 18) * Mathf.Deg2Rad; return new Vector2(Fwd(p.hx + f * Cos(a) - u * Sin(a)), By - p.hy - f * Sin(a) - u * Cos(a)); } Vector2 Mouth => OnHead(62, -8); Vector2 Eye => OnHead(26, 20); float Pile => phase > 2 ? 30 : phase > 1 ? 70 : 105;
        TextMesh[] words; void Bark(string s, float size = 16)
        {
            if (words == null) { words = new TextMesh[5]; var font = Resources.Load<Font>("Fonts/IMFeENrm28P"); for (int i = 0; i < 5; i++) { var t = Kit.Node("bark", g.actors); mine.Add(t.gameObject); var m = t.gameObject.AddComponent<TextMesh>(); m.font = font; m.fontSize = 72; m.anchor = TextAnchor.MiddleCenter; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = Art.Front + (i == 4 ? 1 : 0); words[i] = m; } }
            foreach (var m in words) { m.text = s; m.characterSize = size * .0078f; } barkT = 1.2f;
        }
        void Say()
        {   // chalk with an ink shadow, or it is lost against the sky
            if (words == null) return; float a = Mathf.Clamp01(barkT * 3.2f), k = 1.2f - barkT; var at = U.W(Fwd(70), By - 182 - p.rear * 50 - k * 14); for (int i = 0; i < 5; i++) { var m = words[i]; m.gameObject.SetActive(barkT > 0); m.transform.position = at + (i < 4 ? new Vector3(i % 2 * .09f - .045f, i / 2 * .09f - .06f, 0) : Vector3.zero); m.transform.localScale = Vector3.one * (k < .1f ? .6f + k * 4.6f : 1); m.color = (i == 4 ? Pale : Palette.Css("#1a0a14")).A(a); }
        }
        void Spill(float X, float Y, int n, float sp = 320) { fx.Bits(X, Y, n, Gold, sp, -1.57f, 2.4f, .2f, .9f); fx.Spark(X, Y, n / 2, Pale, sp, -1.57f, 2.6f, .16f, .5f); }
        void Trail(string art, float X, float Y, Vector2 k, float rot, float life) { var r = Art.Put(g.actors, art, Art.Actor + 9, U.W(X, Y), 1, 0, false); r.transform.localScale = new Vector3(k.x * -facing, k.y, 1); r.transform.localRotation = Quaternion.Euler(0, 0, rot * -facing); marks.Add(new Mark { r = r, life = life, s = r.transform.localScale }); }
        public override IEnumerable<Box> HurtBoxes()
        {
            if (hidden || mode != "fight") yield break; float s = 1 - p.sq * .18f; yield return new Box(facing > 0 ? cx - 92 : cx - 70, By - (92 + Pile) * s, 162, (90 + Pile) * s); var c = OnHead(34, 4); yield return new Box(c.x - 46, c.y - 34, 92, 66);
        }
        public override IEnumerable<Box> HitBoxes() { if (!hidden && !stunned && p.open < .5f && p.sink < .4f && mode == "fight") yield return new Box(cx - 74, By - 92, 148, 88); foreach (var z in hits) yield return z; }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; rate += (12 - rate) * U.Damp(5, dt); p.Ease(q, U.Damp(rate, dt), U.Damp(11, dt)); barkT -= dt; blink -= dt; if (blink < -2.4f - Rnd() * 3) blink = .13f; shakeT -= dt; beamT -= dt; if (prowling) walkPh += dt * 11; burn = Mathf.MoveTowards(burn, phase > 2 || mode == "dying" ? 1 : 0, dt * 1.6f); coins.RemoveAll(c => c.dead); if (mode == "fight") x = Clamp(x, Lo + 30, Hi - w - 30);
        }
        protected override void Idle(float dt) { q.sink = 1; if (Roll(.05f)) fx.Spark(cx + Rand(-90, 90), GY - Rand(10, 130), 1, Pale, 14, -1.57f, 1, .14f, .7f); }
        protected override void OnStart() { FacePlayer(); shakeT = .5f; Sfx("clink", 1.2f, .7f); }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; if (t < .5f && Roll(.5f)) Spill(cx + Rand(-90, 90), GY - Rand(20, 120), 2, 200);
            if (At(.5f)) { q.sink = 0; q.sq = .3f; Sfx("rockBreak", 1.1f, .9f); Sfx("glint", 1.3f); Shake(8, .4f); Spill(cx, GY - 70, 44, 620); } if (At(1.15f)) { Roar(); Bark("WHO COUNTED MY GLINTS?", 17); Sfx("screech", 1.2f, .8f); Sfx("bossRoar", 1, .9f); Shake(8, .8f); g.cam.Punch(1); fx.Ring(Mouth.x, Mouth.y, 20, 320, .7f, Gold); } if (At(2.05f)) { Rest(); Sfx("clink", 1.1f, .8f); }
        }
        void Rest() { q.hx = 104; q.hy = 74; q.ang = q.jaw = q.rear = q.sq = q.eye = q.lid = q.open = q.tail = 0; q.ax = 92; q.ay = 17; q.bx = 68; q.by = 18; } void Roar() { q.rear = 1; q.jaw = 1; q.ang = 14; q.hx = 104; q.hy = 128; q.ax = 120; q.ay = 92; q.bx = 96; q.by = 120; q.eye = 1; q.sq = 0; q.lid = 0; q.tail = 1; } void Spent(float k = 1) { q.open = k; q.sq = .55f; q.hx = 118; q.hy = 50; q.ang = -4; q.jaw = .25f; q.lid = .6f; q.ax = 82; q.ay = 15; q.bx = 60; q.by = 15; q.rear = q.eye = q.tail = 0; }
        protected override void OnInterrupt() { Rest(); q.sink = 0; tele = 0; beamT = 0; prowling = false; noStagger = false; Bury(); if (hidden) { hidden = false; if (mode == "fight") hittable = harmful = true; } }
        void Bury() { foreach (var k in heaps) foreach (var r in new[] { k.pic, k.eyes, k.shade }) if (r) Kit.Kill(r.gameObject); heaps.Clear(); }
        protected override void OnPhase(int n) { speedMul *= 1.06f; Interrupt(n == 2 ? Thief() : Collapse()); if (n == 3) Chain("avalanche"); }
        protected override IEnumerator Staggered()
        {
            stunned = true; Sfx("bossHit", 1.5f); Sfx("clink", 1.4f, .7f); g.SlowMo(.3f, .3f); Shake(8); Spill(Fwd(-20), GY - 150, 26, 460); Spent(); q.jaw = .7f; q.ang = 12; q.lid = .8f; q.ax = 140; q.bx = 120; yield return cfg.staggerTime; stunned = false; Rest(); Squash(.92f, 1.1f); yield return .25f;
        }
        IEnumerator Thief()
        {   // shakes itself like a wet dog, and the coins stay where they fall
            noStagger = true; FacePlayer(); Roar(); tele = .9f; Bark("THIEF!", 24); Sfx("bossRoar", 1.3f); Shake(8, .8f); g.cam.Punch(1); if (DistX() < 170) bead.Knock(DirTo() * 420, .15f); yield return .5f; shakeT = 1.1f; Sfx("phase"); g.SlowMo(.35f, .3f); Spill(Fwd(-20), GY - 190, 40, 560); yield return Fling(Spots(5, false), .5f); yield return .7f; Rest(); noStagger = false; yield return .3f;
        }
        IEnumerator Collapse()
        {   // all of it slides off, and there is the thing it really keeps
            noStagger = true; FacePlayer(); Roar(); tele = 1; Bark("MY HOARD!!", 24); Sfx("bossRoar", 1.4f, .85f); Shake(12, 1.1f); g.cam.Punch(1); shakeT = 1; if (DistX() < 170) bead.Knock(DirTo() * 420, .15f); yield return .5f; Sfx("explode", 1.1f); g.SlowMo(.3f, .5f); Spill(Fwd(-20), GY - 170, 80, 700); fx.Ring(Fwd(-10), GY - 100, 30, 320, .8f, Rose); g.hud.Flash(Gold.A(.35f), .3f); yield return .8f; Rest(); noStagger = false; yield return .2f;
        }
        protected override void OnDeath() { Rest(); Roar(); Bury(); hidden = false; q.sink = 0; beamT = 0; shakeT = 2.2f; Bark("mine… mine…", 18); foreach (var m in marks) m.t = m.life; g.cam.focus = new Vector2(cx, By - 90); g.cam.focusZoom = .8f; }
        protected override void OnFinish() { g.cam.focus = null; Spill(cx, GY - 60, 90, 760); g.hud.Banner("The hoard is spent", "It rolls off in every direction. You'll be finding bits of it for weeks."); }
        protected override void Think(float dt)
        {
            foreach (var m in minions) if (!m.dead && m.age > 16) m.Die(); if (hidden) return; if (Roll(.08f)) fx.Spark(Fwd(Rand(-90, 40)), By - 95 - Rand(0, Pile), 1, Pale, 14, -1.57f, 1, .14f, .6f); if (phase > 2 && Roll(.14f)) fx.Spark(Fwd(-9 + Rand(-14, 14)), By - 104, 1, Rose, 80, -1.57f, .8f, .13f, .8f); if (shakeT > 0 && Roll(.4f)) Spill(Fwd(Rand(-90, 40)), By - 100 - Rand(0, Pile), 2, 260); if (prowling && Roll(.2f)) fx.Dust(Fwd(Rand(-60, 60)), GY, 1, look.dust, 140);
        }

        // ================================================================= money
        /// Falls where the chalk is, whatever platform is in the way, and bites into the floor. Springs a pounding Bead back up.
        class Coin : Shot
        {
            readonly GlintHoarder k; readonly float spin = Rand(300, 620); public bool keep, home; public Coin(GlintHoarder k, float x, float y, Vector2 v, float grav, bool keep, float r = 11) : base(k.g, x, y, v.x, v.y, new Opt { gravity = grav, r = r, life = 4, ignoreWalls = true, noScale = true, color = "#ffffff", pogo = "yes", art = Roll(.2f) ? "shot/hoarder_gem" + Random.Range(0, 2) : "shot/hoarder_coin" + Random.Range(0, 3) }) { this.k = k; this.keep = keep; }
            public override void Step(float dt)
            {
                base.Step(dt); if (dead || home || stuck || vy < 0 || cy < k.GY - 11) return; vx = vy = 0; b.y = k.GY - 11 - b.h / 2; g.snd.Play("clink", .5f, Rand(.85f, 1.2f)); g.fx.Bits(cx, k.GY - 4, 4, Gold, 200, -1.57f, 1.6f, .14f, .5f); g.fx.Dust(cx, k.GY, 2, k.look.dust, 120); if (!keep) { Die(false); return; } stuck = true; life = 11;
            }
            /// Off it goes, straight to where it belongs.
            public void Fly(Vector2 to, float sp) { home = true; stuck = false; hittable = false; o.gravity = 0; o.pogo = ""; o.pierce = true; var d = to - new Vector2(cx, cy); float L = Max(1, d.magnitude); vx = d.x / L * sp; vy = d.y / L * sp; life = L / sp; o.onDie = _ => { g.fx.Spark(cx, cy, 5, Pale, 200); g.snd.Play("glint", .7f, Rand(.9f, 1.2f)); }; }
            public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount == 0) return; var pic = tr.GetChild(0); pic.localRotation = Quaternion.Euler(0, 0, stuck ? 14 : -age * spin * (vx < 0 ? -1 : 1)); pic.localScale = new Vector3(stuck ? 1 : .35f + .65f * Abs(Cos(age * spin * .03f)), 1, 1); if (stuck && Rnd() < dt * 1.6f) g.fx.Spark(cx + 4, cy - 6, 1, Color.white, 14, 0, TAU, .13f, .3f); }
        }
        /// A breaker of loose change: hop it.
        class Ripple : Shot
        {
            readonly GlintHoarder k; readonly int d; public Ripple(GlintHoarder k, float X, int d) : base(k.g, X, k.GY - 17, d * 360, 0, new Opt { r = 17, life = 1.7f, ignoreWalls = true, pierce = true, noScale = true, color = "#ffffff", art = "shot/hoarder_wave" }) { this.k = k; this.d = d; }
            public override void Step(float dt) { base.Step(dt); if (cx < k.Lo || cx > k.Hi) Die(true); else if (life < .16f) harmful = false; if (Roll(.35f)) g.fx.Bits(cx - d * 14, k.GY - 8, 1, Gold, 240, -1.57f, 1.2f, .13f, .5f); }
            public override void Render(float a, float dt) { base.Render(a, dt); if (tr.childCount == 0) return; var pic = tr.GetChild(0); float v = Mathf.Clamp01(age * 7) * Mathf.Clamp01(life * 6); pic.localRotation = Quaternion.Euler(0, 0, Sin(age * 21) * 3); pic.localScale = new Vector3(-d * 1.3f, v * (1.3f + Sin(age * 24) * .07f), 1); pic.localPosition = new Vector3(0, -.05f - (1 - v) * .4f, 0); }
        }
        List<Coin> Stuck => coins.FindAll(c => !c.dead && c.stuck);
        List<float> Spots(int n, bool aimed)
        {
            var l = new List<float>(); if (aimed) l.Add(In(bead.cx, 40)); for (int tries = 0; l.Count < n && tries < 90; tries++) { float X = Rand(Lo + 50, Hi - 50); if (Abs(X - bead.cx) < 560 && Abs(X - cx) > 110 && l.TrueForAll(v => Abs(v - X) > 120)) l.Add(X); } return l;
        }
        IEnumerator Fling(List<float> xs, float wind)
        {
            const float T = .9f, G = 1300; foreach (var X in xs) WarnFloor(X - 20, 40, wind + T * speedMul, 30); yield return wind; Sfx("throw", 1.2f); Sfx("glint", .9f); float sx = Fwd(-14), sy = By - 100 - Pile; Spill(sx, sy, 10, 300); foreach (var X in xs) { var c = new Coin(this, sx, sy, ArcVel(sx, sy, X, GY - 11, T, G), G, true); coins.Add(c); g.Add(c); }
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = phase > 1; int n = Stuck.Count; yield return new Attack("rake", Rake, d < 300 ? 3.2f : .4f); yield return new Attack("toss", Toss, n < 3 ? 2.4f : .5f); yield return new Attack("recall", Recall, 3, () => Stuck.Count >= 2); yield return new Attack("gobble", Gobble, d > 200 ? 2 : 1); yield return new Attack("flop", Flop, d < 380 ? 2 : 1); yield return new Attack("shell", Shell, 1.6f);
            yield return new Attack("gaze", Gaze, 2.2f, () => P2); yield return new Attack("avalanche", Avalanche, 1.2f, () => phase > 2); yield return new Attack("prowl", Prowl, d > 360 ? 1.4f : 0); yield return new Attack("thief", Thief, 0); yield return new Attack("collapse", Collapse, 0); yield return new Attack("chomp", Chomp, 0);
        }
        IEnumerator Prowl() { FacePlayer(); prowling = true; q.sq = .25f; q.hy = 58; q.hx = 116; q.eye = .6f; for (float t = 0; t < .9f && DistX() > 250; t += 1 / 60f) { x = Clamp(x + facing * (240 + phase * 30) * F, Lo + 30, Hi - w - 30); yield return null; } prowling = false; Rest(); if (DistX() < 320) Chain("rake"); }

        IEnumerator Rake()
        {   // low along the floor, then up over the back of the hand
            FacePlayer(); q.ax = 34; q.ay = 58; q.sq = .35f; q.hy = 88; q.hx = 96; q.jaw = .2f; q.eye = .5f; tele = .5f; Sfx("rustle", 1, .8f); var low = Ahead(100, 200, 50, 50); Chalk(low, .5f); yield return .5f;
            rate = 46; q.ax = 232; q.ay = 16; q.hx = 128; q.hy = 66; q.sq = .1f; Sfx("slash", 1.2f, .8f); Sfx("clink", .7f); yield return Lunge(facing, 30, .07f); Hit(low, .12f); Trail("shot/hoarder_rake", low.cx, low.cy, new Vector2(.98f, .52f), 0, .2f); fx.Bits(low.cx + facing * 80, GY - 6, 12, look.dust, 320, -1.57f + facing * .5f, 1); g.cam.Kick(facing * 4, 0); yield return .2f;
            FacePlayer(); rate = 16; q.ax = 100; q.ay = 14; q.hx = 92; q.hy = 108; q.rear = .5f; tele = .42f; var high = Ahead(94, 170, 250, 190); Chalk(high, .42f); yield return .42f;
            rate = 44; q.ax = 214; q.ay = 172; q.rear = .7f; q.jaw = .5f; Sfx("slash", 1.2f, .95f); yield return Lunge(facing, 20, .06f); Hit(high, .12f); Trail("shot/hoarder_rake", high.cx, high.cy, new Vector2(.86f, .72f), -52, .22f); g.cam.Kick(facing * 3, -3); yield return .14f;
            if (phase > 1)
            {   // the hand comes off its wrist, on the end of a very long chain
                yield return .12f; FacePlayer(); rate = 14; float Y = Clamp(bead.cy, GY - 170, GY - 20), H = GY - Y, x0 = Fwd(70); int f = facing; float L = Clamp(f > 0 ? Hi + 10 - x0 : x0 - Lo + 10, 150, 330); q.rear = .15f; q.ax = 48; q.ay = H; q.hx = 96; q.hy = 92; q.jaw = .15f; q.eye = 1; tele = .7f; Sfx("charge"); WarnLine(x0, Y, x0 + f * L, Y, 40, .7f); yield return .7f;
                rate = 60; q.ax = 70 + L - 38; Sfx("whip", 1.3f, .8f); Sfx("clink", 1.2f, 1.2f); bool caught = false; Zone(f > 0 ? x0 : x0 - L, Y - 20, L, 40, .14f, new Opt { art = "none", onHit = _ => caught = true }); yield return .18f; if (caught) { Bark("MINE!", 22); rate = 26; q.ax = 120; Yank(cx, 620, -160); yield return .22f; Chain("chomp"); yield break; } yield return .14f; rate = 9; q.ax = 110; q.ay = 16; yield return .2f;
            }
            Spent(); Sfx("rockBreak", .7f, 1.2f); fx.Dust(Fwd(150), GY, 8, look.dust, 180); yield return .85f - phase * .08f; Rest(); yield return .15f;
        }
        Box Maw => Ahead(104, 160, 130, 130);
        IEnumerator Bite(Box r)
        {
            rate = 50; q.jaw = 0; q.hx = 172; q.hy = 52; q.ang = -6; q.rear = 0; Sfx("slam", 1.2f, 1.1f); Sfx("clink", 1.3f, .6f); Shake(7, .25f); g.cam.Kick(facing * 5, 2); Hit(r, .15f); fx.Spark(r.cx, GY - 60, 12, Pale, 380); yield return .24f;
        }
        IEnumerator Chomp() { FacePlayer(); q.jaw = 1; q.hx = 92; q.hy = 84; q.ang = 10; q.eye = 1; tele = .4f; var r = Maw; Chalk(r, .4f); Sfx("screech", .9f, .9f); yield return .4f; yield return Bite(r); Bark("nom.", 15); Spent(); yield return .9f; Rest(); yield return .1f; }

        IEnumerator Toss()
        {
            FacePlayer(); q.rear = .55f; q.hy = 104; q.jaw = .3f; q.ax = 30; q.ay = 150; q.bx = 10; q.by = 160; tele = .5f; Sfx("glint", 1.1f, .8f); yield return Fling(Spots(3 + phase, true), .5f); rate = 30; q.rear = 0; q.ax = 150; q.ay = 60; q.bx = 120; q.by = 50; q.hy = 66; yield return .4f; Rest(); q.open = 1; if (phase > 1 && Roll(.6f)) { yield return .7f; Chain("recall"); yield break; } yield return .7f; Rest(); yield return .15f;
        }
        IEnumerator Recall()
        {   // and it wants them all back
            var l = Stuck; if (l.Count == 0) { yield return .1f; yield break; } FacePlayer(); q.jaw = .9f; q.hx = 112; q.hy = 88; q.ang = 0; q.eye = 1; q.ax = 130; q.ay = 60; q.bx = 116; q.by = 84; tele = .75f; Bark(Pick("COME BACK!", "Mine, mine, MINE!", "I COUNTED those!"), 18); Sfx("howl", .8f, 1.3f); yield return .12f; var to = new Vector2(Fwd(112 + 58), By - 84); for (int i = 0; i < l.Count; i++) WarnLine(l[i].cx, l[i].cy, to.x, to.y, 24, .65f + i * .07f); yield return .65f;
            float far = 0; foreach (var c in l) { if (c.dead) { yield return .07f; continue; } far = Max(far, (to - new Vector2(c.cx, c.cy)).magnitude / 1000 * speedMul); c.Fly(to, 1000); Sfx("throw", .5f, 1.3f); yield return .07f; } yield return Max(.1f, far); rate = 40; q.jaw = 0; Sfx("clink", 1.3f, .6f); yield return .12f; Bark("nom nom", 15); Spent(); for (int i = 0; i < 3; i++) { q.jaw = .35f; yield return .15f; q.jaw = .05f; yield return .15f; } Rest(); yield return .12f;
        }
        IEnumerator Gobble()
        {   // breathes in. Coins it has left lying about go down too, and too many of them stick in its throat
            FacePlayer(); int f = facing; q.jaw = 1.15f; q.sq = .3f; q.hx = 106; q.hy = 70; q.ang = 4; q.eye = .7f; q.ax = 74; tele = .6f; Sfx("screech", 1, .7f); float dur = phase > 1 ? 1.7f : 1.4f; var maw = Maw; Chalk(maw, .6f + dur); yield return .6f; Sfx("howl", 1.2f); int fed = 0; bool caught = false;
            for (float t = 0; t < dur; t += F)
            {
                var m = Mouth; float d = m.x - bead.cx; if (Sign(-d) == f && Abs(d) < 720 && !bead.dead) room.MoveX(ref bead.m.b, Sign(d) * (phase > 2 ? 225 : 195) * (1 - Abs(d) / 860) / 60 * (g.stats["noKnock"] ? .6f : 1)); foreach (var c in Stuck) { float e = m.x - c.cx; if (Sign(-e) != f || Abs(e) > 640) continue; c.b.x += Sign(e) * 6; if (Abs(e) < 44) { fed++; c.Fly(m, 700); } } if (bead.m.b.Hits(maw)) { caught = true; break; }
                if (Roll(.8f)) { float X = m.x + f * Rand(80, 460), Y = GY - Rand(8, 230); fx.Spark(X, Y, 1, Palette.Css("#fff0d0"), 720, Atan2(m.y - Y, m.x - X), .08f, .1f, .5f); if (Roll(.3f)) fx.Dust(X, GY, 1, look.dust, 260, f > 0 ? PI : 0, .4f); } p.hx += Sin(age * 50) * .8f; if ((int)(t * 2) != (int)((t - F) * 2)) Sfx("howl", .6f, 1.2f); yield return null;
            }
            if (caught) yield return .1f; yield return Bite(maw); if (caught) Bark("MINE!", 22); Spent(); if (fed < 2) { for (int i = 0; i < 3; i++) { q.jaw = .35f; yield return .16f; q.jaw = .05f; yield return .16f; } } else { Bark("hhk—", 18); Sfx("buzz", 1.1f, .6f); q.lid = 0; for (int i = 0; i < 4; i++) { q.ang = 16; q.jaw = .5f; yield return .2f; q.ang = -8; Spill(Mouth.x, Mouth.y, 3, 240); Sfx("clink", .8f, 1.3f); yield return .22f; } } Rest(); yield return .12f;
        }
        IEnumerator Flop()
        {   // rears up and drops its whole belly; two ripples of loose change run out along the floor
            FacePlayer(); Roar(); q.jaw = .4f; q.eye = .5f; tele = .7f; Sfx("poundStart", 1.2f, .8f); var r = Ahead(-40, 230, 70, 70); Chalk(r, .7f); yield return .7f; rate = 40; Rest(); q.sq = .8f; q.hx = 130; q.hy = 40; q.ax = 134; q.bx = 116; p.rear = .2f; Sfx("slam", 1.6f, .8f); Shake(12, .4f); g.cam.Kick(0, 8); g.HitStop(.05f); Hit(r, .14f); Spill(Fwd(60), GY - 10, 34, 480); fx.Dust(Fwd(60), GY, 18, look.dust, 320); Squash(1.14f, .84f);
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < (phase > 2 ? 2 : 1); k++) g.Add(new Ripple(this, cx + s * (110 - k * 170), s)); yield return .2f; Spent(); q.sq = .7f; yield return .85f; Rest(); yield return .15f;
        }

        Heap Raise(float X, bool real) { var k = new Heap { x = X, real = real, pic = Art.Put(g.actors, A_ + "heap", Art.Actor + 1, default, 1), eyes = Art.Put(g.actors, A_ + "peek", Art.Actor + 2, default, 1), shade = Art.Put(g.actors, A_ + "shadow", Art.Actor - 1, default, 1) }; k.eyes.enabled = false; heaps.Add(k); return k; }
        IEnumerator Shell()
        {   // goes under, and comes up as two heaps, or three. Look for the eye
            FacePlayer(); q.sq = 1; q.hy = 40; q.jaw = 0; tele = .5f; Sfx("rustle", 1.2f, .7f); shakeT = .5f; yield return .3f; q.sink = 1; Bark("Which one? WHICH ONE?", 16); yield return .35f; hidden = true; grave = 1; graveT = age; graveX = cx; hittable = harmful = false; p.sink = 1; Sfx("glint"); Spill(cx, GY - 30, 24, 380);
            int n = phase > 1 ? 3 : 2; float gap = n > 2 ? 230 : 280, mid = In(bead.cx, gap * (n - 1) / 2 + 100); int real = Random.Range(0, n); for (int i = 0; i < n; i++) Raise(mid + (i - (n - 1) / 2f) * gap, i == real); var R = heaps[real]; x = R.x - w / 2; for (float t = 0; t < .45f; t += F) { foreach (var k in heaps) k.rise = t / .45f; if (Roll(.4f)) Spill(heaps[Random.Range(0, n)].x, GY - 8, 2, 200); yield return null; } foreach (var k in heaps) k.rise = 1; yield return .2f; R.peek = 1; Sfx("glint", 1.3f, 1.3f); fx.Spark(R.x - 14, GY - 46, 8, Palette.Css("#a8ff5a"), 160); yield return .55f; R.peek = 0; yield return .12f;
            if (phase > 1) for (int s = 0; s < 2; s++) { int i = Random.Range(0, n), j = (i + 1 + Random.Range(0, n - 1)) % n; var a = heaps[i]; var b_ = heaps[j]; float xa = a.x, xb = b_.x; Sfx("rustle", 1, 1.2f); for (float t = 0; t < .55f; t += F) { float k = Mathf.SmoothStep(0, 1, t / .55f); a.x = Lerp(xa, xb, k); b_.x = Lerp(xb, xa, k); a.hop = Sin(k * PI); b_.hop = a.hop * .25f; x = R.x - w / 2; if (Roll(.3f)) fx.Dust(a.x, GY, 1, look.dust, 140); yield return null; } a.x = xb; b_.x = xa; a.hop = b_.hop = 0; yield return .1f; }
            const float H = 220; foreach (var k in heaps) { k.shake = 1; Warn(k.x - 75, GY - H, 150, H, .65f); } Sfx("warn"); yield return .65f; Sfx("slam", 1.5f, .9f); Sfx("glint", 1.4f, .7f); Shake(10, .4f); g.cam.Kick(0, -7);
            foreach (var k in heaps) { Zone(k.x - 75, GY - H, 150, H, .18f); for (int i = 0; i < 3; i++) fx.Bits(k.x + (i - 1) * 40, GY - 30, 14, i == 1 ? Pale : Gold, 900 - i * 90, -1.57f, .5f, .24f, .8f); fx.Dust(k.x, GY, 10, look.dust, 260); if (!k.real && minions.FindAll(m => !m.dead).Count < 3) { var m = Summon(Mimic, Mathf.FloorToInt(In(k.x, 40) / 32), Mathf.FloorToInt((GY - 1) / 32)); if (m != null) { m.dormant = false; m.state = "tele"; m.t = 0; m.vy = -420; } } }
            x = Clamp(R.x - w / 2, Lo + 30, Hi - w - 30); Bury(); FacePlayer(); hidden = false; hittable = harmful = true; p.sink = .55f; q.sink = 0; Roar(); Bark("ME!", 22); Sfx("screech", 1.1f, .9f); yield return .4f; Spent(); q.sq = .3f; yield return .95f; Rest(); yield return .12f;
        }

        // ---- the look of wanting
        Vector2 End(Vector2 e, float a) { float dx = Cos(a), dy = Sin(a), t = 1500; if (dx > .001f) t = Min(t, (Hi + 30 - e.x) / dx); else if (dx < -.001f) t = Min(t, (Lo - 30 - e.x) / dx); if (dy > .001f) t = Min(t, (GY - e.y) / dy); else if (dy < -.001f) t = Min(t, (arena.y - e.y) / dy); return e + new Vector2(dx, dy) * Max(20, t); }
        float Aim(Vector2 e) { float a = Atan2(bead.cy - e.y, bead.cx - e.x), r = facing > 0 ? a : PI - a; r = Clamp(Mathf.DeltaAngle(0, r * Mathf.Rad2Deg) * Mathf.Deg2Rad, -1.1f, .9f); return facing > 0 ? r : PI - r; } static float Turned(float a, float to, float by) => Mathf.MoveTowardsAngle(a * Mathf.Rad2Deg, to * Mathf.Rad2Deg, by * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        IEnumerator Gaze()
        {
            FacePlayer(); q.eye = 1; q.lid = -.4f; q.rear = .35f; q.hx = 104; q.hy = 116; q.ang = 0; q.ax = 104; q.ay = 24; tele = .95f; Sfx("charge", 1.1f, 1.2f); yield return .1f; var e = Eye; float a = Aim(e); var m = WarnLine(e.x, e.y, e.x, e.y, 34, .85f); for (float t = 0; t < .85f; t += F) { e = Eye; if (t < .55f) a = Turned(a, Aim(e), 3f * F); m.a = e; m.b = End(e, a); if (Roll(.5f)) { float k = Rand(0, TAU); fx.Spark(e.x + Cos(k) * 60, e.y + Sin(k) * 60, 1, Pale, 260, k + PI, .1f, .1f, .22f); } yield return null; }
            Sfx("laser", 1.2f, .8f); Shake(5, .5f); bool sweep = phase > 2; for (float t = 0, n = sweep ? 1.05f : .5f; t < n; t += F) { e = Eye; if (sweep && t > .25f) a = Turned(a, Aim(e), 1.05f * F); beamA = e; beamB = End(e, a); beamT = .05f; var d = beamB - beamA; float L = d.magnitude; for (float k = 24; k < L; k += 26) hits.Add(new Box(e.x + d.x / L * k - 14, e.y + d.y / L * k - 14, 28, 28)); if (Roll(.6f)) fx.Spark(beamB.x, beamB.y, 2, Pale, 320, -1.57f, 2.6f, .15f, .4f); if (Roll(.3f)) fx.Dust(beamB.x, beamB.y, 1, look.dust, 160); q.hx = 100; yield return null; }
            beamT = 0; Spent(); q.lid = 1; Sfx("rustle", 1, 1.2f); yield return .9f; Rest(); yield return .12f;   // it smarts
        }
        IEnumerator Avalanche()
        {   // what it has not got on its back, it has above the ceiling
            FacePlayer(); Roar(); tele = .8f; Bark("ALL OF IT! MINE!", 20); Sfx("bossRoar", 1.2f); Shake(8, 1.1f); yield return .6f; const float gapW = 176, G = 1400, v0 = 480; float y0 = Max(arena.y + 26, GY - 560), fall = (-v0 + Mathf.Sqrt(v0 * v0 + 2 * G * (GY - 11 - y0))) / G, lo = Lo + gapW / 2 + 16, hi = Hi - gapW / 2 - 16, c = bead.cx;
            for (int v = 0; v < 3; v++)
            {
                if (v == 0) c = Clamp(c + Rand(-110, 110), lo, hi); else { int s = Pick(-1, 1); float d = Rand(200, 290); if (c + s * d < lo || c + s * d > hi) s = -s; c = Clamp(c + s * d, lo, hi); } float g0 = c - gapW / 2, g1 = c + gapW / 2; if (g0 - Lo > 4) Warn(Lo, y0, g0 - Lo, GY - y0, .8f + fall * speedMul); if (Hi - g1 > 4) Warn(g1, y0, Hi - g1, GY - y0, .8f + fall * speedMul); Sfx("warn"); q.ay = 60; q.by = 80; yield return .8f; q.ay = 120; q.by = 150;
                for (float X = Lo + 14; X < Hi - 6; X += 36) if (X < g0 - 8 || X > g1 + 8) g.Add(new Coin(this, X + Rand(-3, 3), y0 + Rand(-8, 8), new Vector2(0, v0), G, false)); Sfx("glint", 1.2f, .7f); Sfx("clink", 1.2f, .8f); Shake(5, .4f); yield return .75f;
            }
            Rest(); Bark("…all of it…", 14); Spent(); q.sq = .9f; q.lid = .9f; yield return 1.9f; Rest(); yield return .15f;   // spent
        }

        // ================================================================= the puppet
        Transform T(string n, int i = 0) => parts[n][i].transform; void Show(string n, bool on) { foreach (var r in parts[n]) r.enabled = on; } static Quaternion Rot(float a) => Quaternion.Euler(0, 0, a);
        protected override void Draw(float dt)
        {
            if (rig == null || parts.Count == 0) return; var root = rig.root; float br = Sin(age * 2.2f) * .014f, sink = p.sink; bool gone = hidden || sink > .8f; foreach (var kv in parts) foreach (var r in kv.Value) r.enabled = !gone; bool ribs = phase > 2 || mode == "dying"; if (!gone) { Show("hoard", phase < 2 && !ribs); Show("hoard2", phase == 2 && !ribs); Show("ribs", ribs); Show("gem", ribs); Show("gem.glow", ribs); }
            // body: rears about its hind feet
            float tilt = -p.rear * 17 + (shakeT > 0 ? Sin(age * 44) * 2.2f : 0), kx = (1 + p.sq * .08f - br) * (1 - sink * .5f), ky = (1 - p.sq * .2f + br) * (1 - sink * .6f); var rot = Rot(tilt); var hip = new Vector3(1.7f, 0, 0); root.localRotation = rot; root.localScale = new Vector3(kx, ky, 1); root.localPosition = hip - rot * new Vector3(hip.x * kx, 0, 0) + new Vector3(0, prowling ? Abs(Sin(walkPh)) * .07f : 0, 0); var un = Quaternion.Inverse(rot);
            Vector3 To(float X, float Y) { var v = un * (new Vector3(-X / 32, Y / 32, 0) - root.localPosition); v.x /= kx; v.y /= ky; return v; }
            float jig = shakeT > 0 ? Sin(age * 50) * .05f : tele > 0 ? Sin(age * 36) * .012f : 0; foreach (var n in new[] { "hoard", "hoard2", "ribs" }) { var t = T(n); t.localPosition += new Vector3(jig, Abs(jig) * .5f, 0); t.localRotation = Rot(Sin(age * 1.4f) * .7f + jig * 22 + p.rear * 5); t.localScale = new Vector3(1, 1 - br * 1.5f - p.sq * .05f, 1); } var glow = parts["gem.glow"][0]; glow.color = Color.white.A(burn * (.75f + Sin(age * 7) * .25f)); T("gem").localRotation = Rot(Sin(age * 2) * 8);
            // tail, and the key on the end of it
            for (int i = 0; i < 4; i++) { float w = Sin(age * (2 + p.tail * 5) - i * .8f), u = i / 3f; var t = T("tail", i); t.localPosition = new Vector3(2.55f + i * .56f, 1.32f - i * .19f + (w * .1f + p.tail * .5f + p.rear * .3f) * (i + 1) * .5f, 0); t.localRotation = Rot(-10 + w * 8 + p.tail * 14); if (i < 3) continue; var key = T("key"); key.localPosition = t.localPosition + t.localRotation * new Vector3(.42f, 0, 0); key.localRotation = t.localRotation * Rot(12 + w * 12); }
            if (prowling) { T("leg").localRotation = Rot(Sin(walkPh) * 15); T("leg2").localRotation = Rot(Sin(walkPh + PI) * 15); } else { T("leg").localRotation = Rot(-tilt * .8f); T("leg2").localRotation = Rot(-tilt * .8f); }
            // head at the end of its neck
            float sway = Sin(age * 1.9f) * 1.6f; var H = To(p.hx + Sin(age * 1.3f) * 1.5f, p.hy + sway); float open = Clamp(p.jaw + (barkT > .8f ? .3f : 0), 0, 1.2f), up = p.ang + open * 18, dn = p.ang - open * 27; var hq = un * Rot(-up); var jq = un * Rot(-dn); var S = new Vector3(-1.5f, 1.95f, 0); var nape = H + hq * new Vector3(.45f, .3f, 0); var mid = (S + nape) / 2 + new Vector3(.1f, .42f + (nape - S).magnitude * .1f, 0);
            for (int i = 0; i < 6; i++) { float u = (i + .3f) / 5.6f, v = 1 - u; var t = T("neck", i); t.localPosition = S * v * v + mid * 2 * u * v + nape * u * u; var d = (mid - S) * v + (nape - mid) * u; t.localRotation = Rot(Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg * .7f); t.localScale = Vector3.one * Lerp(1.12f, .84f, u); }
            void On(string n, Quaternion k, float X, float Y) { var t = T(n); t.localPosition = H + k * new Vector3(X, Y, 0); t.localRotation = k; } On("skull", hq, 0, 0); On("jaw", jq, 0, 0); On("maw", un * Rot(-(up + dn) / 2), 0, 0); T("maw").localScale = new Vector3(1, .25f + open * 1.05f, 1); On("horn2", hq, -.08f, 1.09f); On("horn", hq, .1f, .98f); T("horn2").localRotation *= Rot(9); On("eye.glow", hq, -.81f, .62f); On("eye", hq, -.81f, .62f); On("pupil", hq, -.81f, .62f); On("lid", hq, -.42f, .83f);
            var look_ = new Vector2((bead.cx - Eye.x) * -facing, Eye.y - bead.cy); look_ = look_.sqrMagnitude > 1 ? look_.normalized : look_; var pu = T("pupil"); pu.localPosition += new Vector3(look_.x * .1f, look_.y * .07f, 0); pu.localScale = new Vector3(Lerp(1, 1.5f, stunned ? 1 : 0) * (tele > 0 ? .7f : 1), 1, 1); float shut = Mathf.Clamp01(blink > 0 ? 1 : p.lid), wide = p.lid < 0 ? -p.lid : 0; T("eye").localScale = pu.localScale = new Vector3(pu.localScale.x * (1 + wide * .2f), 1 - shut * .86f + wide * .25f, 1); T("eye").localScale = new Vector3(1 + wide * .25f, pu.localScale.y, 1); T("lid").localPosition += new Vector3(0, -shut * .36f + wide * .14f, 0); T("lid").localRotation *= Rot(p.eye * 9 - shut * 10 + (tele > 0 ? 5 : 0)); parts["eye.glow"][0].color = Color.white.A((.35f + p.eye * .65f) * (1 - shut));
            var eyeTint = ribs ? Color.Lerp(Color.white, Palette.Css("#ffc04a"), burn) : Color.white; parts["eye"][0].color = eyeTint; if (ribs) parts["eye.glow"][0].color = eyeTint.A(parts["eye.glow"][0].color.a);
            // arms: a velvet sleeve, and past its end a chain
            float step = prowling ? Sin(walkPh) * 16 : 0, lift = prowling ? Max(0, Cos(walkPh)) * 12 : 0; int used = 0; void Arm(string arm, string claw, float X, float Y, Vector3 sh, bool chain) { var W = To(X, Y); var d = W - sh; float L = d.magnitude; var dir = L > .01f ? d / L : Vector3.left; float a = Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg, len = Mathf.Clamp(L / 1.75f, .62f, 1.12f); var ar = T(arm); ar.localPosition = sh; ar.localRotation = Rot(a); ar.localScale = new Vector3(len, 1, 1); var cl = T(claw); cl.localPosition = W; cl.localRotation = Y < 34 ? un * Rot(-4) : Rot(a * .85f); float from = 1.81f * len; if (chain && !gone) for (float k = from + .1f; k < L - .1f && used < links.Length; k += .34f) { var ln = links[used++]; ln.enabled = true; ln.transform.position = root.TransformPoint(sh + dir * k + new Vector3(0, Sin(k * 3 + age * 30) * .04f * Mathf.Clamp01(L - k), 0)); var wd = root.TransformVector(dir); ln.transform.rotation = Rot(Mathf.Atan2(wd.y, wd.x) * Mathf.Rad2Deg); ln.transform.localScale = new Vector3(1, used % 2 == 0 ? 1 : .62f, 1); } }
            Arm("arm", "claw", p.ax + step, p.ay + lift, new Vector3(-1.33f, 1.33f, 0), true); Arm("arm2", "claw2", p.bx - step, p.by + (prowling ? Max(0, -Cos(walkPh)) * 12 : 0), new Vector3(-.95f, 1.5f, 0), false); for (int i = used; i < links.Length; i++) links[i].enabled = false;
            Lair(sink); Heaps(); Say(); Glare();
            shade.enabled = !gone && mode != "dying"; shade.transform.position = U.W(cx, GY + 1); shade.transform.localScale = new Vector3(1.6f, 1, 1); bool dizzy = mode == "fight" && !hidden && (stunned || p.open > .8f); var hd = OnHead(20, 46); for (int i = 0; i < 3; i++) { stars[i].enabled = dizzy; if (!dizzy) continue; float a = age * 5 + i * TAU / 3; stars[i].transform.position = U.W(hd.x + Cos(a) * 40, hd.y + Sin(a) * 9); stars[i].sortingOrder = Sin(a) > 0 ? Art.Actor + 9 : Art.Actor; }
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.t += dt; float f = m.t / m.life; if (f >= 1) { Kit.Kill(m.r.gameObject); marks.RemoveAt(i); continue; } m.r.color = Color.white.A(1 - f * f); m.r.transform.localScale = new Vector3(m.s.x * (1 + f * .08f), m.s.y * (1 - f * .3f), 1); }
        }
        /// The pile it sleeps in, and dives back into.
        void Lair(float sink)
        {
            if (hidden) { grave -= Mathf.Max(0, age - graveT) * 2.6f; graveT = age; lairEyes.enabled = false; lair.enabled = grave > 0; if (grave <= 0) return; float v = Mathf.SmoothStep(0, 1.45f, grave * 1.2f); lair.transform.position = U.W(graveX + Sin(age * 50) * 3, GY + 2); lair.transform.localScale = new Vector3((1.45f + (1.45f - v) * .2f) * -facing, v, 1); return; } bool on = sink > .06f; lair.enabled = on; bool asleep = mode == "dormant" || mode == "intro" && sink > .8f; lairEyes.enabled = on && asleep; if (!on) return; float k = Mathf.SmoothStep(0, 1.45f, sink * 1.35f), jx = shakeT > 0 ? Sin(age * 50) * 3 : 0, br = Sin(age * 1.5f) * .02f; lair.transform.position = U.W(cx + jx, GY + 2); lair.transform.localScale = new Vector3(k * (1 + br) * -facing, k * (1 - br), 1); if (!asleep) return;
            bool near = mode == "intro" || DistX() < 520; float wide = mode == "intro" ? 1.15f : near ? .55f + Sin(age * .9f) * .12f : .12f; if (blink > 0) wide *= .2f; lairEyes.transform.position = U.W(cx + facing * 24 + jx, GY - 80); lairEyes.transform.localScale = new Vector3(1.15f * -facing, 1.15f * wide, 1);
        }
        void Heaps()
        {
            foreach (var k in heaps) { float jx = k.shake > 0 ? Sin(age * 52 + k.x) * 3 : 0, s = Mathf.SmoothStep(0, .98f, k.rise), Y = GY + 2 - k.hop * 46; k.pic.transform.position = U.W(k.x + jx, Y); k.pic.transform.localScale = new Vector3(s * (1 + k.hop * .05f), s * (1 + (k.shake > 0 ? Sin(age * 40) * .04f : 0)), 1); k.pic.transform.localRotation = Rot(k.hop * Sin(age * 20) * 4); k.eyes.enabled = k.peek > 0; k.eyes.transform.position = U.W(k.x, Y - 50); k.eyes.transform.localScale = new Vector3(.8f, .8f, 1); k.shade.transform.position = U.W(k.x, GY + 1); k.shade.transform.localScale = new Vector3(s, 1, 1); }
        }
        void Glare()
        {
            bool on = beamT > 0 && mode == "fight"; beam.enabled = flare2.enabled = on; bool wind = p.eye > .8f && tele > 0 && p.lid < -.1f; flare.enabled = on || wind; if (flare.enabled) { var e = Eye; flare.transform.position = U.W(e.x, e.y); flare.transform.localScale = Vector3.one * (on ? .85f + Sin(age * 60) * .12f : .6f + Sin(age * 30) * .15f); flare.color = Pale.A(on ? .75f : .5f); } if (!on) return;
            Vector3 a = U.W(beamA.x, beamA.y), b_ = U.W(beamB.x, beamB.y), d = b_ - a; a.z = b_.z = -.3f; float L = d.magnitude; var n = new Vector3(-d.y, d.x, 0) / L * (.78f + Sin(age * 55) * .07f); beamMesh.vertices = new[] { a + n * .6f, a - n * .6f, b_ + n, b_ - n }; float u = -age * 5; beamMesh.uv = new[] { new Vector2(u, 1), new Vector2(u, 0), new Vector2(u + L / 4, 1), new Vector2(u + L / 4, 0) }; beamMesh.RecalculateBounds(); flare2.transform.position = b_; flare2.transform.localScale = Vector3.one * (.9f + Sin(age * 47) * .2f); flare2.color = Pale.A(.7f);
        }
    }
}
