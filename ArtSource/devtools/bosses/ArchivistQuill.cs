using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Who Writes Every Ending: a scribe bound into his own book, with a pen nib for a face and a feather as long as a spear.
    /// Before the fight there is only a feather in the air, and it writes down what Bead does. Every attack is writing. He rides the library ladder along its rail
    /// with the nib on the floor, hangs from the rail to write a word, throws a sentence that stays in the air as a ledge, and when he turns the page the room is
    /// drawn again. At the last he crosses pieces of the floor out, and brings the final page down with one word missing from every line: that is where to stand.
    [BossId("quill")]
    public class ArchivistQuill : Boss
    {
        const string A_ = "boss/quill."; const float NibL = 109, Head = 5.73f, HP = 950; static readonly Color Lamp = new Color(.5f, .85f, 1), Page = new Color(.94f, .87f, .7f), Lilac = new Color(.66f, .6f, .94f), Ink = new Color(.05f, .04f, .1f);
        class Pose { public float hx = 46, hy = 92, ang = .95f, lean, bow, wings, lid = .36f, book, slump, open; }
        class Stroke { public LineRenderer l; public Vector2[] p; public float t, tele, live, th, hold = .5f; public bool deco, rang; }
        class Note { public SpriteRenderer r; public float x, y, t, tele; public bool boom; }
        class Line { public SpriteRenderer a, b, sa, sb; public TextMesh ta, tb; public float y, gap, gw, t, x0, x1; }
        class Glyph { public SpriteRenderer r; public Shot s; public float x, y, t; public bool stuck; }
        class Say { public SpriteRenderer band; public TextMesh m; public string s; public float x, y, up, w, t, per, life; public float Pen => x + w * Mathf.Clamp01(t / per); }
        class Bar { public SpriteRenderer band; public TextMesh m; public float x, y, v, to, t; public bool stuck; public int tx, ty; public char[] was; }
        class Sketch { public LineRenderer l; public Box b; public float t, dur; }
        class Hole { public int tx; public float t; public char[] was; public bool warned; }
        class Leaf { public SpriteRenderer r; public Vector2 p, v; public float spin, t, life, a; }
        readonly Pose p = new Pose(), q = new Pose(); readonly List<Stroke> strokes = new List<Stroke>(); readonly List<Note> notes = new List<Note>(); readonly List<Line> lines = new List<Line>(); readonly List<Glyph> glyphs = new List<Glyph>(); readonly List<Leaf> leaves = new List<Leaf>();
        readonly List<Say> tale = new List<Say>(); readonly List<Bar> bars = new List<Bar>(); readonly List<Sketch> sketches = new List<Sketch>(); readonly List<Hole> holes = new List<Hole>(); readonly List<RectInt> first = new List<RectInt>(); readonly HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
        readonly SpriteRenderer ladder, rail, sheet; readonly Transform face; float ladX, ladV, tilt, tiltTo, railY, sheetX, sheetK, pageT = 8; int pageNo; bool loose, ram, hang;
        float hover = 14, hoverT = 14, fold = 1, inkL, inkR, inkTarget, shake, top; Vector2? nib; Vector2 nibShown; float nibK; readonly Material inkMat; static Font font;
        readonly Transform streak; readonly SpriteRenderer[] flood = new SpriteRenderer[4]; readonly SpriteRenderer[] pages; readonly SpriteRenderer spot; readonly LineRenderer trail; int shown = 1;

        public ArchivistQuill(Game g, Marker m) : base(g, m, new BossCfg { id = "quill", music = "boss_keeper", w = 110, h = 236, glints = 340, introTime = 2.2f, staged = true, meet = 6.7f, hp = HP, noPhysics = true, stagger = 58, staggerWindow = 2.2f, staggerTime = 1.5f, warn = new Color(.72f, .91f, 1) })
        {
            if (dead) return; top = Max(arena.y, room.CeilingAbove(cx, groundY - 60)); y = groundY - h - hover; trigger = new Box(cx - 380, arena.y, 760, arena.h); inkMat = new Material(Art.Unlit) { mainTexture = Art.Tex(A_ + "stroke") }; if (!font) font = Resources.Load<Font>("Fonts/IMFeENrm28P");
            streak = Kit.Node("streak", g.actors); Art.Put(streak, A_ + "feather", Art.Actor + 9, default, 1.05f); { var f = face = Kit.Node("face", streak, new Vector2(.1f, .22f)); f.localScale = Vector3.one * .66f; f.localRotation = Rot(-90); Art.Put(f, A_ + "mask", Art.Actor + 10); Art.Put(f, A_ + "eyes.glow", Art.Actor + 11, default, 1, 0, false); Art.Put(f, A_ + "eye1", Art.Actor + 11, new Vector2(-.853f, 1.17f), 1, 0, false); Art.Put(f, A_ + "eye2", Art.Actor + 11, new Vector2(-.03f, 1.17f), 1, 0, false); Art.Put(f, A_ + "specs", Art.Actor + 12, new Vector2(-.4f, 1.17f)); } streak.gameObject.SetActive(false);
            for (int s = 0; s < 2; s++) { var f = flood[s] = Art.Put(g.actors, "fx/white", Art.Actor + 11, default, 1, 0, false); f.color = Ink; var e = flood[s + 2] = Art.Put(g.actors, A_ + "margin", Art.Actor + 12, default, 1, s == 0 ? -90 : 90, false); e.drawMode = SpriteDrawMode.Tiled; f.enabled = e.enabled = false; }
            spot = Art.Put(g.actors, A_ + "nib.glow", Art.Actor + 12, default, .8f, 0, false); spot.enabled = false; trail = Art.Thread(g.actors, .05f, Art.Actor + 9, new Color(.8f, .95f, 1, .7f)); trail.sharedMaterial = Art.Unlit; trail.positionCount = 10; trail.enabled = false;
            var l = new List<SpriteRenderer>(); if (rig != null) foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name.Contains(".page")) l.Add(r); pages = l.ToArray(); Lit(190, new Color(.62f, .82f, 1), .75f, new Vector2(0, 6)); Write(true); Copy();
            railY = Max(top + 42, GY - 510); rail = Art.Put(g.actors, A_ + "rail", Art.Deco + 2, U.W(arena.x, railY)); rail.drawMode = SpriteDrawMode.Tiled; rail.size = new Vector2(arena.w / 32, 1.3f); ladX = arena.x + arena.w * .86f; ladder = Art.Put(g.actors, "shot/quill_ladder", Art.Deco + 3, U.W(ladX, railY)); ladder.transform.localScale = new Vector3(1, (GY - railY - 12) / 32 / 14.4f, 1); sheet = Art.Put(g.actors, "shot/quill_page", Art.Deco + 4); sheet.enabled = false;
            int y0 = Tile(arena.y), x0 = Tile(arena.x), x1 = Tile(arena.x + arena.w - 1); for (int ty = y0; ty < FloorTy; ty++) for (int tx = x0; tx <= x1; tx++) if (room.At(tx, ty) == '=') { int n = 1; while (tx + n <= x1 && room.At(tx + n, ty) == '=') n++; first.Add(new RectInt(tx, ty, n, 1)); tx += n; }
            fold = 0; quillAt = new Vector2(cx, GY - 210);
        }
        void Copy() { p.hx = q.hx; p.hy = q.hy; p.ang = q.ang; p.lean = q.lean; p.bow = q.bow; p.wings = q.wings; p.lid = q.lid; p.book = q.book; }
        public override void Gone() { Wipe(); if (inkMat) Kit.Kill(inkMat); if (streak) Kit.Kill(streak.gameObject); foreach (var f in flood) if (f) Kit.Kill(f.gameObject); if (spot) Kit.Kill(spot.gameObject); if (trail) Kit.Kill(trail.gameObject); foreach (var l in leaves) Kit.Kill(l.r.gameObject); leaves.Clear(); foreach (var o in new[] { ladder, rail, sheet }) if (o) Kit.Kill(o.gameObject); }
        void Wipe() { foreach (var s in strokes) Kit.Kill(s.l.gameObject); foreach (var n in notes) Kit.Kill(n.r.gameObject); foreach (var l in lines) Drop(l); foreach (var c in glyphs) Kit.Kill(c.r.gameObject); foreach (var o in tale) { Kit.Kill(o.m.gameObject); Kit.Kill(o.band.gameObject); } foreach (var o in bars) Drop(o); foreach (var o in sketches) Kit.Kill(o.l.gameObject); strokes.Clear(); notes.Clear(); lines.Clear(); glyphs.Clear(); tale.Clear(); bars.Clear(); sketches.Clear(); } void Drop(Bar o) { if (o.band) Kit.Kill(o.band.gameObject); if (o.m) Kit.Kill(o.m.gameObject); }
        void Drop(Line l) { foreach (var o in new Component[] { l.a, l.b, l.sa, l.sb, l.ta, l.tb }) if (o) Kit.Kill(o.gameObject); }

        // ================================================================= body
        float GY => groundY; float L0 => arena.x + inkL; float L1 => arena.x + arena.w - inkR; float In(float X, float pad) => L0 + pad > L1 - pad ? (L0 + L1) / 2 : Clamp(X, L0 + pad, L1 - pad); float Front(float w_, float gap = 20) => facing > 0 ? cx + gap : cx - gap - w_; float Foot => y + h; float Sunk => p.slump * 28;
        void To(float hx, float hy, float ang) { q.hx = hx; q.hy = hy; q.ang = ang; } void Rest() { To(46, 92, .95f); q.lean = q.bow = q.book = q.slump = q.open = 0; q.lid = .36f; q.wings = phase > 1 ? 1 : 0; } void Write(bool now) { To(92, 176 + (now ? 0 : 0), 1.98f); q.bow = .55f; q.lid = .7f; q.book = -.5f; }
        IEnumerator During(float sec, System.Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += 1 / 60f) { fn(t / T); yield return null; } fn(1); }
        /// A box of the upright figure, turned with it when it hangs from the rail.
        Box Turn(float X, float Y, float W_, float H_) { if (feet == 0) return new Box(X, Y, W_, H_); float a = feet * Mathf.Deg2Rad, c = Cos(a), n = Sin(a), dx = X + W_ / 2 - cx, dy = Y + H_ / 2 - cy, mx = cx + dx * c + dy * n, my = cy + dy * c - dx * n; return new Box(mx - W_ / 2, my - H_ / 2, W_, H_); }
        public override IEnumerable<Box> HurtBoxes() { if (fold < .5f || dead) yield break; float X = cx + p.lean * 20 * facing; yield return Turn(cx - 46, Foot - 168 + Sunk, 92, 164 - Sunk); yield return Turn(X - 42 + (p.bow * 14 + 4) * facing, Foot - 262 + Sunk + p.bow * 12, 84, 100); }
        /// Standing beside him is safe. The nib is not, nor is he when he comes at you.
        public override IEnumerable<Box> HitBoxes() { if (ram && fold > .6f && !stunned && mode == "fight") yield return Turn(cx - 34, Foot - 200, 68, 186); foreach (var b_ in hits) yield return b_; }

        public override void Step(float dt)
        {
            base.Step(dt); Fence(); if (dead) return; float k = U.Damp(13, dt), kh = U.Damp(20, dt); void E(ref float v, float to, float c) => v += (to - v) * c; E(ref p.hx, q.hx, kh); E(ref p.hy, q.hy, kh); E(ref p.ang, q.ang, kh); E(ref p.lean, q.lean, k); E(ref p.bow, q.bow, k); E(ref p.wings, q.wings, U.Damp(7, dt)); E(ref p.lid, q.lid, k); E(ref p.book, q.book, k); E(ref p.slump, q.slump, U.Damp(9, dt)); E(ref p.open, q.open, k);
            hover += (hoverT - hover) * U.Damp(6, dt); if (!loose) y = GY - h - hover - Sin(anim * 1.8f) * 4 * (1 - p.slump); pageT += dt; tilt += (tiltTo - tilt) * U.Damp(9, dt); if (Abs(ladV) > 1) { ladX = Clamp(ladX + ladV * dt, arena.x + 70, arena.x + arena.w - 70); ladV *= Mathf.Exp(-2.4f * dt); } shake = Max(0, shake - dt); nibK = Mathf.MoveTowards(nibK, nib != null ? 1 : 0, dt * 9); if (nib != null) nibShown = nib.Value; Advance(dt);
        }
        /// The hall's gates are three tiles high and open above: without this Bead can hop over one, through the door and out of the fight.
        void Fence() { if (!g.arenaLock || dead) return; float lo = arena.x, hi = arena.x + arena.w; foreach (var m in room.markers) if (m.kind == "gate") { if (m.tx * 64 < room.PxW) lo = Max(lo, m.tx * 32 + 33); else hi = Min(hi, m.tx * 32 - 1); } bead.m.b.x = Clamp(bead.m.b.x, lo, hi - bead.m.b.w); }
        // ---- before the fight: a feather, and what it writes
        Say gone1; Stroke gone2; Vector2 quillAt; string lastSaid = ""; float still, gone_, sayT = .6f, walked, lastX = -1; int lastFace; bool up_, came;
        void Tell(string s, float X, float Y, float per = -1, float life = 3.4f)
        {
            foreach (var o in tale) o.up -= 48; var m = Kit.Node("say", g.actors).gameObject.AddComponent<TextMesh>(); m.font = font; m.text = s; m.fontSize = 80; m.characterSize = .15f; m.fontStyle = FontStyle.Italic; m.anchor = TextAnchor.MiddleLeft; m.color = new Color(.95f, .97f, 1); var q_ = m.GetComponent<MeshRenderer>(); q_.sharedMaterial = font.material; q_.sortingOrder = Art.Actor + 12; float w_ = Max(60, q_.bounds.size.x * 32); m.text = ""; var bd = Art.Put(g.actors, A_ + "line", Art.Actor + 11, default, 1, 0, false); bd.drawMode = SpriteDrawMode.Tiled; tale.Add(new Say { band = bd, m = m, s = s, w = w_, x = Clamp(X - w_ / 2, arena.x + 30, arena.x + arena.w - 30 - w_), y = Y, per = per < 0 ? s.Length * .045f : per, life = life }); lastSaid = s;
        }
        void Feather(float dt, Vector2 pen, float a = 40)
        {
            quillAt += (pen - quillAt) * U.Damp(14, dt); if (!streak.gameObject.activeSelf) streak.gameObject.SetActive(true); face.gameObject.SetActive(false); streak.localScale = Vector3.one; float r_ = a * Mathf.Deg2Rad; streak.position = U.W(quillAt.x + Cos(r_) * 114, quillAt.y - Sin(r_) * 114); streak.localRotation = Rot(a + Sin(anim * 21) * 3 * (Writing ? 1 : .2f));
        }
        bool Writing => tale.Count > 0 && tale[tale.Count - 1].t < tale[tale.Count - 1].per;
        protected override void Idle(float dt)
        {   // nobody here. A feather in the air writes down everything Bead does
            fold = 0; Advance(dt); if (lastX < 0) { lastX = bead.cx; lastFace = bead.m.facing; } float dx = Abs(bead.cx - lastX); walked += dx; lastX = bead.cx; still = dx < .3f && bead.m.grounded ? still + dt : 0; if (!bead.m.grounded && bead.m.vy < -120) up_ = true; sayT -= dt; float X = Lerp(bead.cx, cx, .35f), Y = Clamp(bead.cy - 150, railY + 60, GY - 165);
            if (sayT <= 0 && !Writing)
            {
                string s = null; if (!came) { came = true; s = "The bead came in."; } else if (up_) s = "It jumped."; else if (bead.m.facing != lastFace) s = "It turned round."; else if (still > .8f && lastSaid != "It stood still.") s = "It stood still."; else if (walked > 260) s = "It came closer.";
                if (s != null) { Tell(s, X, Y); up_ = false; walked = 0; lastFace = bead.m.facing; sayT = 1.1f; Sfx("rustle", .3f, 1.5f); }
            }
            var pen = Writing ? new Vector2(tale[tale.Count - 1].Pen, tale[tale.Count - 1].y + 6) : new Vector2(X + 90, Y + 20 + Sin(anim * 2) * 8); Feather(dt, pen);
        }
        protected override void OnStart() { Wide(1.12f); FacePlayer(); sayT = 0; }
        protected override void IntroUpdate(float dt, float t)
        {
            bool On(float q_) => t >= q_ && t - dt < q_; float open = Met ? .6f : 4.75f, X = In(bead.cx + (bead.cx < arena.x + arena.w / 2 ? 1 : -1) * 250, 120), Y = GY - 175;
            if (!Met)
            {   // it writes what happens next, does not care for it, and writes something else
                if (On(.35f)) { Tell("Then it went home.", bead.cx, Y, .95f, 9); Sfx("rustle", .4f, 1.5f); } if (On(1.85f) && tale.Count > 0) { var o = tale[tale.Count - 1]; var s = Draw(20, 0, 0, true, V(o.x - 14, o.y + 3), V(o.x + o.w + 14, o.y - 3)); s.hold = 2.4f; s.l.sortingOrder = Art.Actor + 13; o.life = 3.4f; (gone1, gone2) = (o, s); Sfx("slash", .8f, .9f); Shake(2, .1f); }
                if (On(2.7f)) { Tell("It never left.", bead.cx, Y, .8f, 9); Sfx("rustle", .4f, 1.3f); } if (On(3.75f)) { Mood("#8f9be0", .42f, .6f); Sfx("lever", .6f, .6f); foreach (var o in tale) o.life = Min(o.life, o.t + 1); }
            }
            if (gone2 != null) { gone2.p[0].y = gone1.y + 3; gone2.p[1].y = gone1.y - 3; }
            if (t < open) { x = X - w / 2; if (t > open - .95f) { for (int i = 0; i < 2 && leaves.Count < 80; i++) { float a = Rand(0, TAU), d = Rand(170, 330); leaves.Add(new Leaf { r = Art.Put(g.actors, A_ + "leaf", Art.Actor + 13, U.W(X, GY - 150), Rand(.45f, .85f), Rand(0, 360)), p = new Vector2(X + Cos(a) * d, GY - 150 + Sin(a) * d * .7f), v = new Vector2(-Cos(a) * d * 2.9f - Sin(a) * 260, -Sin(a) * d * 2 + Cos(a) * 200), spin = Rand(-300, 300), life = .5f, a = Rand(0, 6) }); } } }   // loose pages come from all over the hall
            if (t < open) { bool to = t > open - .95f || Met; Feather(dt, to ? new Vector2(X, GY - 170) : Writing ? new Vector2(tale[tale.Count - 1].Pen, tale[tale.Count - 1].y + 6) : new Vector2(bead.cx + 150, Y + 10), to ? 40 + (t - open + .95f) * 720 : 40); return; }
            if (On(open)) { streak.gameObject.SetActive(false); face.gameObject.SetActive(true); x = X - w / 2; Jumped(); FacePlayer(); Rest(); q.lid = .1f; To(30, 226, -1.15f); q.bow = -.35f; q.wings = .75f; q.book = 1; Copy(); Reveal(); Sfx("rustle", 1.6f); Shake(7, .6f); g.cam.Punch(1); fx.Ring(cx, Foot - 210, 20, 340, .8f, Lamp); Scatter(cx, Foot - 170, 30, 560); g.hud.Flash(new Color(.8f, .9f, 1, .5f), .35f); Unmood(.7f); }
            fold = Mathf.Clamp01((t - open) / .28f); if (On(open + .95f)) { Rest(); q.lid = .1f; ladV = (cx - ladX) * 2.4f; tiltTo = ladV > 0 ? -4 : 4; Sfx("lever", .8f, .8f); } if (On(open + 1.5f)) tiltTo = 0;   // and calls the ladder over
        }
        void Scatter(float X, float Y, int n, float sp, Vector2 push = default) { while (n-- > 0 && leaves.Count < 90) { float a = Rand(-PI, 0), v = sp * Rand(.3f, 1); leaves.Add(new Leaf { r = Art.Put(g.actors, A_ + "leaf", Art.Actor + (n % 3 == 0 ? 13 : -1), U.W(X, Y), Rand(.45f, .85f), Rand(0, 360)), p = new Vector2(X + Rand(-40, 40), Y + Rand(-90, 90)), v = new Vector2(Cos(a) * v, Sin(a) * v) + push, spin = Rand(-300, 300), life = Rand(.9f, 1.9f), a = Rand(0, 6) }); } }
        protected override void OnInterrupt()
        {   // what is not yet inked is never written
            nib = null; fold = 1; ram = hang = busy = false; pest = 1.2f; tiltTo = 0; if (sheet) sheet.enabled = false; Land(); foreach (var o in sketches) o.t = 99; foreach (var s in strokes) if (s.hold > 8) { s.t = .2f; s.hold = .5f; } foreach (var o in bars) if (o.v == 0) o.t = -99; noStagger = false; tele = 0; hoverT = 14; if (streak) streak.gameObject.SetActive(false); Rest(); foreach (var s in strokes) if (!s.deco && s.t < s.tele) { s.deco = true; s.t = s.tele + 9; } foreach (var n in notes) n.t = 99; for (int i = glyphs.Count - 1; i >= 0; i--) if (glyphs[i].s == null) { Kit.Kill(glyphs[i].r.gameObject); glyphs.RemoveAt(i); }
        }
        protected override void OnDeath() { OnInterrupt(); foreach (var o in holes) Fill(o); holes.Clear(); Wipe(); Unmood(1.4f); inkTarget = 0; q.slump = q.open = 1; q.bow = -.4f; q.lid = 0; q.lean = -.12f; To(40, 60, .5f); hoverT = 0; g.cam.focus = new Vector2(cx, GY - 130); g.cam.focusZoom = .85f; Scatter(cx, GY - 160, 34, 620); }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The last page is blank", "He turns it over, just to check."); Scatter(cx, GY - 120, 26, 420); }
        protected override IEnumerator Staggered()
        {   // out of the air, spectacles askew
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); hoverT = 0; q.slump = q.open = 1; q.bow = .5f; q.lid = .6f; q.lean = .1f; q.wings = phase > 1 ? .45f : 0; To(76, 62, .5f); Scatter(cx, Foot - 170, 16, 460); fx.Bits(cx, Foot - 190, 14, Palette.Gold, 380); yield return cfg.staggerTime; stunned = false; hoverT = 14; Rest(); yield return .3f;
        }
        protected override void OnPhase(int n) { if (n == 2) Interrupt(Revision()); else { inkTarget = Min(arena.w * .1f, Max(0, (arena.w - 900) / 2)); Interrupt(Ending()); } }
        IEnumerator Revision()
        {   // the torn pages stand up behind him like a peacock's tail, and he turns over to a worse page
            noStagger = true; hittable = false; Sfx("bossRoar", 1.2f); Shake(7, .6f); tele = .9f; To(26, 228, -1.3f); q.book = 1; q.bow = -.4f; q.lid = 0; q.wings = -.12f; g.SlowMo(.3f, .4f); yield return .4f; q.wings = 1.08f; Mood("#b9a4ff", .72f, 1.2f); Sfx("rustle", 1.8f, .8f); Sfx("phase"); Shake(9, .6f); g.cam.Punch(1); Scatter(cx, Foot - 170, 30, 640); fx.Ring(cx, Foot - 180, 20, 330, .7f, Lamp); if (DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .35f; pageNo = 2; yield return TurnPage(); hittable = true; noStagger = false; Chain("ladder");
        }
        IEnumerator Ending()
        {   // "and then, the end." The lamps go down, the margins flood, and he begins to cross things out
            noStagger = true; hittable = false; Sfx("bossRoar", 1.2f, .85f); Shake(7, .6f); q.lid = 0; float mid = (arena.x * 2 + arena.w) / 2; yield return Fly(mid, GY - 170 - h / 2, .55f); fx.Bits(cx, Foot - 215, 16, Palette.Bone, 420); Sfx("glassHit", 1.3f, .7f); Mood("#a59cf4", .5f, 1.1f); tele = 1.2f; q.book = 1; q.bow = -.2f; const string S = "and then, the end."; FacePlayer();
            for (int i = 0; i < S.Length; i++) { To(70 + i * 1.6f, 196 + (i % 2) * 10, -.55f + (i % 3) * .12f); if (S[i] != ' ') fx.Text(cx - 150 + i * 18, Foot - 300 + Sin(i) * 5, S[i].ToString(), new Color(.8f, .95f, 1), 30); if (i % 3 == 0) Sfx("tick", 1.2f); yield return .045f; }
            Sfx("splash", 1.3f, .7f); Shake(10, 1); g.hud.Flash(Ink.A(.6f), .5f); g.cam.Punch(1); Wide(1.24f); To(20, 230, -1.5f); fx.Ring(cx, Foot - 210, 30, 420, .8f, Lamp); Scatter(cx, Foot - 170, 24, 560); pageNo = 4; yield return TurnPage(); hittable = true; noStagger = false; Chain("cross", "epilogue");
        }

        // ================================================================= getting about
        bool Safe(float X, float half) { for (float u = X - half; u <= X + half; u += 16) { int tx = Tile(u); if (!Room.Solid(room.At(tx, FloorTy)) || room.At(tx, FloorTy - 1) == '^') return false; } return true; }
        void FaceX(float X) { if (Abs(X - cx) > 12) facing = X < cx ? -1 : 1; }
        /// Through the air to where its middle should be. arc lifts the path.
        IEnumerator Fly(float X, float Y, float sec, float arc = 0, System.Action<float> each = null, bool turn_ = true)
        {
            loose = true; X = In(X, w / 2 + 6); if (turn_) FaceX(X); float ax = cx, ay = cy, T = Max(1 / 60f, sec / speedMul), way = Abs(X - ax) / T; for (float t = 1 / 60f; ; t += 1 / 60f) { float k = Min(1, t / T), e = k * k * (3 - 2 * k); x = Lerp(ax, X, e) - w / 2; y = Lerp(ay, Y, e) - arc * 4 * k * (1 - k) - h / 2; q.lean = Clamp(way / 3600, 0, .26f) * Sin(k * PI) * (hang ? -1 : 1); each?.Invoke(k); if (Rnd() < .16f) Scatter(cx, cy, 1, 90); if (k >= 1) break; yield return null; } q.lean = 0;
        }
        void Land() { if (loose) { loose = false; hover = GY - h - y; } hoverT = 14; feet = 0; hang = false; }
        /// Skates to X, skirts just off the floor.
        IEnumerator Glide(float X) { X = In(X, 70); float d = Abs(X - cx); if (d < 40 && !loose) yield break; Sfx("rustle", .5f, 1.3f); hang = false; feet = 0; yield return Fly(X, GY - h / 2 - 14, Clamp(d / 1050, .2f, .6f)); loose = false; hover = hoverT = 14; FacePlayer(); }
        /// Rides to `to` with the nib on the floor (low) or held out at head height.
        IEnumerator Ride(float to, bool low, float wait_)
        {
            to = In(to, 76); int d = to < cx ? -1 : 1; facing = d; float Y = low ? GY - 14 : GY - 138, th_ = low ? 44 : 58, x0_ = x, y0 = y, y1 = GY - (low ? 58 : 132) - h; if (low) To(84, 34, 1.32f); else To(100, 8, .02f); q.lean = -.08f; q.lid = .1f; tele = wait_; float n0 = cx + d * 60, n1 = to + d * 118; Warn(Min(n0, n1), low ? GY - 44 : Y - 29, Abs(n1 - n0), th_, wait_); Sfx("lever", .5f, .7f); yield return During(wait_, k => { y = Lerp(y0, y1, Min(1, k * 2.2f)); x = Clamp(x0_ - d * 54 * k * (2 - k), L0, L1 - w); ladX = cx + Sin(anim * 60) * k * 1.6f; }); Sfx("dash", 1, .9f);
            float T = Abs(to - cx) / 1180 / speedMul, a = cx; tiltTo = -d * 7; q.lean = .16f; var s = Draw(low ? 22 : 24, 0, 0, true, V(n0, Y), V(n0 + d, Y)); s.hold = 9; for (float t = 1 / 60f; ; t += 1 / 60f) { float k = Min(1, t / T), e = k < .15f ? k * k / .255f : k > .85f ? 1 - (1 - k) * (1 - k) / .255f : (k - .075f) / .85f; x = Lerp(a, to, e) - w / 2; ladX = cx; float nx = cx + d * 100; s.p[1] = V(nx, Y); hits.Add(new Box(nx - 46, low ? GY - 42 : Y - 26, 92, low ? 42 : 52)); if (Rnd() < .6f) fx.Bits(nx, Y, 1, Ink, 240, d > 0 ? PI + .4f : -.4f, 1); if (Rnd() < .4f) fx.Spark(cx, railY, 1, Palette.Gold, 200, 1.57f, 2); if (k >= 1) break; yield return null; } s.t = .2f; s.hold = .7f; tiltTo = 0; q.lean = -.1f; Shake(4, .12f); Sfx("clink", .8f, .8f);
        }
        /// Hangs over you a breath too long, and puts the full stop.
        IEnumerator Stop(float wait_ = .8f)
        {
            To(44, 238, 1.5f); q.lean = -.12f; q.lid = 0; tele = wait_; Sfx("charge"); loose = true; float Px() => In(bead.cx, 50); var m = WarnCircle(Px(), GY - 40, 56, wait_); yield return During(wait_, k => { if (k < .6f) { m.x += Clamp(Px() - m.x, -14, 14); FaceX(m.x); } float X = In(m.x - facing * 104, w / 2 + 4), Y = GY - 190 - h / 2; x += Clamp(X - cx, -14, 14); y += Clamp(Y - cy, -11, 11); });
            To(94, 116, 1.45f); q.lean = .16f; float y0 = y; Sfx("thrust", 1.3f); yield return During(.07f, k => y = Lerp(y0, GY - h - 6, k)); loose = false; hover = hoverT = 6; Shake(9); g.cam.Kick(0, 5); g.HitStop(.04f); Zone(m.x - 54, GY - 92, 108, 92, .14f); Splash(m.x, 1); fx.Bits(m.x, GY - 10, 16, Ink, 460, -1.57f, 2.2f); if (phase > 1) for (int i = -1; i <= 1; i += 2) { float X = m.x; Fire(X + i * 40, GY - 13, i * 330, 0, new Opt { art = "shot/inkwraith_drop", r = 12, life = 1.1f, tint = new Color(.8f, .76f, 1), noScale = true, parry = true }); }
            To(90, 84, 1.22f); q.lean = .1f; q.bow = .5f; q.open = 1; q.lid = .5f; shake = 1; yield return 1.25f; hoverT = 14; Rest(); yield return .1f;   // the nib is caught in the floorboards
        }

        // ---- the hall joins in: books shaken off the shelves, and from the second page on an asterisk where you stand
        float pest = 1.5f; int pests; bool busy; protected override void Think(float dt)
        {
            if (mode != "fight" || busy || stunned || q.open > .3f || noStagger || !hittable) return; if ((pest -= dt * speedMul) > 0) return; pest = phase == 1 ? 1.05f : phase == 2 ? .75f : .62f; pests++;
            if (phase > 1 && pests % 3 == 0) { float X = In(bead.cx, 30), Y = Clamp(bead.cy, top + 30, GY - 30); notes.Add(new Note { x = X, y = Y, tele = .75f / speedMul, r = Art.Put(g.actors, A_ + "aster", Art.Actor + 8, U.W(X, Y), .1f, Rand(0, 60), false) }); WarnCircle(X, Y, 50, .75f); Sfx("tick", .8f, 1.1f); return; }
            const float G = 1500; float B = In(bead.cx + Clamp(bead.m.vx * .45f, -110, 110) + (pests % 2 == 0 ? 0 : Rand(-60, 60)), 30), Y0 = railY + 10, fall = Mathf.Sqrt(2 * (GY - 20 - Y0) / G); WarnFloor(B - 26, 52, fall * speedMul, 34); Fire(B, Y0, 0, 0, new Opt { art = "shot/quill_book", r = 17, life = 2, gravity = G, noScale = true, parry = true, parryDmg = 12, pogo = "yes", onDie = s => { fx.Bits(s.cx, s.cy, 6, Palette.Bone, 280, -1.57f, 2); fx.Dust(s.cx, GY, 3, look.dust, 140); } }); fx.Dust(B, Y0, 3, look.dust, 90, 1.57f, 1); Sfx("rustle", .4f, .8f);
        }

        // ================================================================= the page is turned: what the room is made of
        List<(int x, int y, int w, int h, char c)> Plan(int n)
        {
            var l = new List<(int, int, int, int, char)>(); int F = FloorTy, a = Tile(arena.x), W_ = Mathf.RoundToInt(arena.w / 32); void Put(float u, int up_, int wd, char c = '=', int ht = 1) => l.Add((a + Mathf.RoundToInt(u * W_) - wd / 2, F - up_, wd, ht, c));
            switch (n % 5)
            {
                case 0: foreach (var q_ in first) l.Add((q_.x, q_.y, q_.width, 1, '=')); break;
                case 1: Put(.13f, 4, 7); Put(.3f, 7, 7); Put(.5f, 4, 9); Put(.7f, 7, 7); Put(.87f, 4, 7); break;                                          // stairs
                case 2: foreach (float u in new[] { .2f, .5f, .8f }) { Put(u, 1, 4, '^'); Put(u, 4, 7); } break;                                       // three beds of pins, a shelf over each
                case 3: Put(.26f, 2, 2, '#', 2); Put(.74f, 2, 2, '#', 2); Put(.12f, 5, 6); Put(.5f, 5, 10); Put(.88f, 5, 6); Put(.5f, 1, 3, '^'); break;   // two blocks and a bed of pins
                default: Put(.2f, 4, 8); Put(.5f, 4, 8); Put(.8f, 4, 8); break;                                                                       // three low shelves
            }
            return l;
        }
        IEnumerator TurnPage()
        {
            busy = true; pageT = 0; foreach (var o in bars) if (o.stuck) Unstick(o); var plan = Plan(++pageNo); float hinge = In(cx, 330), W_ = 455; FacePlayer(); To(30, 226, -1.15f); q.book = 1; q.bow = -.3f; q.lid = .1f; tele = .5f; Sfx("rustle", 1.2f, .7f); sheet.enabled = true; sheetX = hinge; sheetK = .02f; ram = false; yield return Fly(hinge + W_ * .8f, GY - 200 - h / 2, .4f, 0, k => sheetK = Max(.02f, k), false);
            foreach (var c in plan) { bool sharp = c.c != '='; var b_ = new Box(c.x * 32, c.y * 32 + (c.c == '=' ? 6 : 0), c.w * 32, c.c == '=' ? 18 : c.h * 32); if (c.c == '=' && room.At(c.x + c.w / 2, c.y) == '=') continue; Pencil(b_, .9f); if (sharp) Warn(b_.x, b_.y, b_.w, b_.h, 1.25f); }
            facing = -1; Sfx("rustle", 1.8f, .6f); yield return During(1.1f, k => { float a = PI * (k * k * (3 - 2 * k)); sheetK = Cos(a); x = In(hinge + Cos(a) * W_ * .8f, 60) - w / 2; y = GY - 200 - h - Sin(a) * 60; nib = k < .9f ? new Vector2(cx - 60 + Sin(anim * 23) * 60, cy + 40) : (Vector2?)null; if (Rnd() < .3f) Scatter(cx, cy, 1, 260); }); nib = null; Sfx("slam", 1, .8f); Shake(8, .4f); g.cam.Punch(1); yield return Rewrite(plan); yield return During(.22f, k => sheetK = -1 + k); sheet.enabled = false; Land(); Rest(); busy = false;
        }
        IEnumerator Rewrite(List<(int x, int y, int w, int h, char c)> plan)
        {
            var want = new Dictionary<Vector2Int, char>(); foreach (var c in plan) for (int i = 0; i < c.w; i++) for (int j = 0; j < c.h; j++) want[new Vector2Int(c.x + i, c.y + j)] = c.c; int y0 = Tile(arena.y), x0 = Tile(arena.x), x1 = Tile(arena.x + arena.w - 1);
            for (int ty = y0; ty < FloorTy; ty++) for (int tx = x0; tx <= x1; tx++)
            {
                bool Old(int X) { var v = new Vector2Int(X, ty); char o = room.At(X, ty); return (o == '=' || o == '^' || walls.Contains(v)) && (!want.TryGetValue(v, out char c) || c != o); } if (!Old(tx)) continue; int n = 1; while (tx + n <= x1 && Old(tx + n)) n++; Carve(tx, ty, n, 1, ' '); for (int i = 0; i < n; i++) walls.Remove(new Vector2Int(tx + i, ty)); fx.Bits((tx + n / 2f) * 32, ty * 32 + 10, 8, Ink, 260); tx += n; yield return null;
            }
            foreach (var c in plan) { bool all = true; for (int i = 0; i < c.w; i++) all &= room.At(c.x + i, c.y) == c.c; if (all) continue; Carve(c.x, c.y, c.w, c.h, c.c); if (c.c == '#') { for (int i = 0; i < c.w; i++) for (int j = 0; j < c.h; j++) walls.Add(new Vector2Int(c.x + i, c.y + j)); Eject(); } fx.Fluff((c.x + c.w / 2f) * 32, c.y * 32 + 8, 10, Page, 240); yield return null; }
        }
        void Eject() { var m = bead.m; for (int i = 0; i < 40 && room.Blocked(m.b.x, m.b.y, m.b.w, m.b.h); i++) m.b.y -= 8; }
        void Pencil(Box b_, float sec) { var l = Art.Thread(g.actors, .09f, Art.Actor + 6, new Color(.86f, .84f, 1, .95f)); l.sharedMaterial = Art.Unlit; l.positionCount = 21; sketches.Add(new Sketch { l = l, b = b_, dur = sec }); }

        // ================================================================= what is on the page
        Stroke Draw(float th, float tele_, float live, bool deco, params Vector2[] pts)
        {
            var l = Art.Thread(g.actors, 1, Art.Actor + 7); l.sharedMaterial = inkMat; l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; l.numCapVertices = 0; l.numCornerVertices = 2; l.widthMultiplier = th / 32 * 1.55f; l.enabled = false; var s = new Stroke { l = l, p = pts, tele = tele_, live = deco ? .14f : live, th = th, deco = deco }; strokes.Add(s); return s;
        }
        static Vector2 V(float a, float b) => new Vector2(a, b);
        static float SegDist(float X, float Y, Vector2 a, Vector2 c) { var d = c - a; float k = Mathf.Clamp01(((X - a.x) * d.x + (Y - a.y) * d.y) / Max(1, d.sqrMagnitude)); return Hypot(X - a.x - d.x * k, Y - a.y - d.y * k); }
        void Advance(float dt)
        {
            bool on = mode == "fight"; float bx = bead.cx, by = bead.cy;
            for (int i = strokes.Count - 1; i >= 0; i--)
            {
                var s = strokes[i]; s.t += dt; if (s.t > s.tele + s.live + s.hold) { Kit.Kill(s.l.gameObject); strokes.RemoveAt(i); continue; } if (s.deco || s.t < s.tele) continue; if (!s.rang) { s.rang = true; Sfx("slash", 1.1f, .85f); Shake(4, .12f); var m = (s.p[0] + s.p[1]) / 2; for (int n = 0; n < 5; n++) { var o = Vector2.Lerp(s.p[0], s.p[1], (n + .5f) / 5); fx.Bits(o.x, o.y, 2, Ink, 200); } }
                if (on && s.t < s.tele + s.live && SegDist(bx, by, s.p[0], s.p[1]) < s.th / 2 + 8) bead.Hurt(1, (s.p[0].x + s.p[1].x) / 2);
            }
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                var n = notes[i]; n.t += dt; if (n.t > n.tele + .45f) { Kit.Kill(n.r.gameObject); notes.RemoveAt(i); continue; } if (n.t < n.tele) continue; if (!n.boom) { n.boom = true; n.r.sprite = Art.Get(A_ + "burst"); Sfx("burst", 1, 1.2f); Shake(4, .15f); fx.Spark(n.x, n.y, 9, Lamp, 420); fx.Bits(n.x, n.y, 6, Ink, 320); }
                if (on && n.t < n.tele + .14f && Hypot(bx - n.x, by - n.y) < 56) bead.Hurt(1, n.x);
            }
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i]; l.t += dt; if (l.t > .55f / speedMul) l.y += 205 * speedMul * dt; if (l.y > GY - 6) { fx.Bits(l.gap - 150, GY - 6, 8, Ink, 260); fx.Bits(l.gap + 150, GY - 6, 8, Ink, 260); Sfx("splash", .5f, 1.3f); Drop(l); lines.RemoveAt(i); continue; }
                var hb = bead.m.b; if (on && l.t > .55f / speedMul && Abs(by - l.y) < 22 && !(hb.x >= l.gap - l.gw / 2 - 2 && hb.x + hb.w <= l.gap + l.gw / 2 + 2)) bead.Hurt(1, l.gap);
            }
            for (int i = glyphs.Count - 1; i >= 0; i--) { var c = glyphs[i]; c.t += dt; if (c.s != null && c.s.dead || c.t > 9) { Kit.Kill(c.r.gameObject); glyphs.RemoveAt(i); } }
            for (int i = leaves.Count - 1; i >= 0; i--) { var l = leaves[i]; if ((l.t += dt) > l.life) { Kit.Kill(l.r.gameObject); leaves.RemoveAt(i); continue; } l.v *= Mathf.Exp(-2.6f * dt); l.v.y += 170 * dt; if (l.p.y > GY - 5 && l.a > -90) { l.p.y = GY - 5; l.v = default; l.spin = 0; l.life = Max(l.life, 1.4f); continue; } l.p += l.v * dt; l.p.x += Sin(l.t * 4 + l.a) * 50 * dt; }
            for (int i = tale.Count - 1; i >= 0; i--) { var o = tale[i]; o.t += dt; o.y += o.up * U.Damp(8, dt); o.up *= 1 - U.Damp(8, dt); if (o.t > o.life) { Kit.Kill(o.m.gameObject); Kit.Kill(o.band.gameObject); tale.RemoveAt(i); } }
            for (int i = sketches.Count - 1; i >= 0; i--) { var o = sketches[i]; o.t += dt; if (o.t > o.dur + .5f) { Kit.Kill(o.l.gameObject); sketches.RemoveAt(i); } }
            for (int i = bars.Count - 1; i >= 0; i--)
            {   // a sentence on its way, or one that has stayed
                var o = bars[i]; o.t += dt; if (o.stuck) { if (o.t > 9 || !on) { Unstick(o); Drop(o); bars.RemoveAt(i); } continue; } if (o.v == 0) { if (o.t < -50) { Drop(o); bars.RemoveAt(i); } continue; } o.x += o.v * dt; if (on && Abs(bx - o.x) < BarW / 2 + 8 && Abs(by - o.y) < 25) bead.Hurt(1, o.x); if (Rnd() < .3f) fx.Bits(o.x - Sign(o.v) * BarW / 2, o.y, 1, Ink, 100);
                bool there = (o.x - o.to) * o.v >= 0; if (!there) continue; Shake(4, .12f); Sfx("thrust", .8f, .8f); if (o.ty < 0) { fx.Bits(o.x, o.y, 14, Ink, 380); Sfx("splash", .5f, 1.3f); Drop(o); bars.RemoveAt(i); continue; } o.x = o.to; o.stuck = true; o.t = 0; o.was = new char[BarN]; for (int n = 0; n < BarN; n++) { o.was[n] = room.At(o.tx + n, o.ty); if (o.was[n] == ' ') Carve(o.tx + n, o.ty, 1, 1, '='); }
            }
            for (int i = holes.Count - 1; i >= 0; i--) { var o = holes[i]; o.t += dt; if (o.t > 6.2f && !o.warned) { o.warned = true; Pencil(new Box(o.tx * 32, GY + 4, HoleN * 32, 26), .8f); } if (o.t > 7.4f || !on) { Fill(o); holes.RemoveAt(i); } }
            inkL = Mathf.MoveTowards(inkL, inkTarget, 60 * dt); inkR = Mathf.MoveTowards(inkR, inkTarget, 60 * dt);
            if (inkL > 4 && on && !bead.dead)
            {   // drowned in the margin: burnt, and washed back onto the page
                var b_ = bead.m.b; bool l = b_.x < L0 - 6, r = b_.x + b_.w > L1 + 6; if (l || r) { bead.Hurt(1, l ? arena.x - 100 : arena.x + arena.w + 100); if (!g.Locked) room.MoveX(ref bead.m.b, (l ? 1 : -1) * 260 * dt); } if (fold > .5f) x = Clamp(x, L0 + 10, L1 - w - 10); if (Rnd() < .2f) fx.Bits(Rnd() < .5f ? L0 : L1, Rand(top, GY), 1, Ink, 120);
            }
        }

        const int BarN = 9, HoleN = 5; const float BarW = BarN * 32; void Unstick(Bar o) { if (o.was == null) return; for (int n = 0; n < BarN; n++) if (o.was[n] == ' ' && room.At(o.tx + n, o.ty) == '=') Carve(o.tx + n, o.ty, 1, 1, ' '); o.was = null; o.t = 99; fx.Bits(o.x, o.y, 14, Ink, 220); }
        void Fill(Hole o) { if (o.was == null) return; for (int n = 0; n < HoleN; n++) { Carve(o.tx + n, FloorTy, 1, 1, o.was[n]); Carve(o.tx + n, FloorTy + 1, 1, 1, o.was[HoleN + n]); } o.was = null; Eject(); fx.Fluff(o.tx * 32 + HoleN * 16, GY, 12, Page, 260); }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = phase > 1, P3 = phase > 2;
            yield return new Attack("ladder", Ladder, 3); yield return new Attack("flourish", Flourish, 1.6f); yield return new Attack("calligraph", Calligraph, 2.2f); yield return new Attack("strike", Strike, d > 300 ? 2.4f : 1.4f); yield return new Attack("word", Word, 2.4f); yield return new Attack("sentence", Sentence, 2.4f, () => bars.Count == 0); yield return new Attack("turn", Turn_, pageT > 17 && holes.Count == 0 ? 9 : 0);
            yield return new Attack("footnote", Footnotes, 2.2f, () => P2); yield return new Attack("cross", Cross, 3, () => P3 && holes.Count < 2); yield return new Attack("epilogue", Epilogue, 1.3f, () => P3 && holes.Count == 0);
        }

        IEnumerator Turn_() { yield return TurnPage(); Chain("ladder"); }
        IEnumerator Ladder()
        {   // the ladder comes, he steps on, and off it goes. Nib on the floor: jump it. Held out: stay down. Then a breath, and the full stop
            int d = bead.cx > cx ? 1 : -1; float X0 = In(bead.cx - d * 420, 90), from = ladX; if (Abs(X0 - bead.cx) < 240) { d = -d; X0 = In(bead.cx - d * 420, 90); } Rest(); Sfx("lever", .8f); tiltTo = X0 > ladX ? -5 : 5; yield return Fly(X0, GY - 58 - h / 2, .45f, 50, k => ladX = Lerp(from, X0, k)); ladV = 0; var low = phase == 1 ? new[] { true, true } : phase == 2 ? new[] { true, false, true } : new[] { false, true, true }; for (int i = 0; i < low.Length; i++) { float to = In(bead.cx + d * 420, 90); if (Abs(to - cx) < 330) { d = -d; to = In(bead.cx + d * 420, 90); } yield return Ride(to, low[i], i == 0 ? .62f : phase == 1 ? .5f : .42f); d = -d; }
            Rest(); To(40, 226, -1.2f); FacePlayer(); yield return Fly(cx, GY - 210 - h / 2, .34f, 0, _ => ladX = cx, false); ladV = -facing * 260; yield return Stop(.75f);
        }
        static readonly string[] Sayings = { "and it rolled away", "it was very small", "nobody saw it go", "it did not say why", "the door was shut", "the thread ran out" };
        int saying; IEnumerator Sentence()
        {   // writes a line and throws it. The first goes by along the floor; the others stay up where they stop, and you can stand on them
            int d = bead.cx > cx ? 1 : -1; if (Abs(In(bead.cx - d * 400, 80) - bead.cx) < 260) d = -d; yield return Glide(bead.cx - d * 400); facing = d; int n = phase > 1 ? 3 : 2; for (int i = 0; i < n; i++)
            {
                facing = bead.cx < cx ? -1 : 1; d = facing; int ty = i == 0 ? -1 : FloorTy - (i == 1 ? 4 : 7); float Y = i == 0 ? GY - 20 : ty * 32 + 14, tl = i == 0 ? .7f : i == 1 ? .55f : .8f; if (i > 0) { float X2 = In(bead.cx + d * 390, 80); if (Abs(X2 - bead.cx) < 200) X2 = cx; Sfx("rustle", .5f, 1.4f); yield return Fly(X2, Clamp(Y + 40, railY + h / 2, GY - h / 2 - 14), .4f, Abs(X2 - cx) > 60 ? 120 : 0); FacePlayer(); d = facing; } int tx = Tile(bead.cx + (i == 2 ? d * 230 : 0)) - BarN / 2; tx = Mathf.Clamp(tx, Tile(L0) + 2, Tile(L1) - 2 - BarN); float to = i == 0 ? d > 0 ? L1 - BarW / 2 : L0 + BarW / 2 : tx * 32 + BarW / 2; if (i > 0 && (to - cx) * d < 60) d = to < cx ? -1 : 1; facing = d;
                var o = new Bar { x = cx + d * 50, y = Y, to = to, tx = tx, ty = ty }; o.band = Art.Put(g.actors, A_ + "line", Art.Actor + 8, default, 1, 0, false); o.band.drawMode = SpriteDrawMode.Tiled; o.m = Script(Sayings[saying++ % Sayings.Length], TextAnchor.MiddleCenter); bars.Add(o); To(-10, 214, -.5f); q.bow = -.2f; q.book = .7f; q.lean = -.1f; tele = tl; float n0 = cx - d * BarW / 2; Warn(Min(n0, to + d * BarW / 2), Y - 17, Abs(to + d * BarW / 2 - n0), 34, tl); Sfx("tick", .8f, 1.1f); float bx_ = x; yield return During(tl, k => { x = Clamp(bx_ - d * 70 * k * (2 - k), L0, L1 - w); o.x = cx - d * 20 * k; o.t = 0; });
                To(104, 168, -.05f); q.lean = .18f; Sfx("throw", 1.2f, .8f); o.v = d * 1050 * speedMul; Shake(3, .1f); yield return i == 0 ? .3f : .45f;
            }
            if (phase > 1) { yield return Stop(.7f); yield break; } Land(); To(80, 84, 1.05f); q.open = 1; q.bow = .4f; q.lid = .6f; yield return 1; Rest();
        }
        TextMesh Script(string t, TextAnchor a) { var m = Kit.Node("line", g.actors).gameObject.AddComponent<TextMesh>(); m.font = font; m.text = t; m.fontSize = 72; m.characterSize = .115f; m.fontStyle = FontStyle.Italic; m.anchor = a; m.color = new Color(.86f, .94f, 1); var r = m.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = Art.Actor + 9; return m; }
        IEnumerator Cross()
        {   // two strokes through a piece of the floor. It is gone for seven seconds, and there are pins where it was
            int F = FloorTy, tx = Mathf.Clamp(Tile(bead.cx) - HoleN / 2, Tile(L0) + 3, Tile(L1) - 3 - HoleN); bool Free(int X) { foreach (var o in holes) if (Mathf.Abs(o.tx - X) < HoleN + 5) return false; for (int i = 0; i < HoleN; i++) if (!Room.Solid(room.At(X + i, F)) || room.At(X + i, F - 1) != ' ') return false; return true; } for (int i = 1; i < 30 && !Free(tx); i++) { int c = tx + (i % 2 == 0 ? i / 2 : -i / 2); if (c > Tile(L0) + 2 && c < Tile(L1) - 2 - HoleN && Free(c)) tx = c; } if (!Free(tx)) yield break;
            float X0 = tx * 32 - 24, X1 = (tx + HoleN) * 32 + 24, Y0 = GY - 210, Y1 = GY - 6; int d = cx < X0 ? 1 : -1; if (d < 0) (X0, X1) = (X1, X0); FacePlayer(); yield return Fly(X0 - d * 96, Y0 + 30, .35f, 30); facing = d; const float wait_ = 1.05f; Warn(tx * 32, GY - 4, HoleN * 32, 40, wait_ + .35f); Draw(30, wait_ / speedMul, .3f, false, V(X0, Y0), V(X1, Y1)); Draw(30, (wait_ + .3f) / speedMul, .3f, false, V(X1, Y0), V(X0, Y1)); WarnLine(X0, Y0, X1, Y1, 40, wait_); WarnLine(X1, Y0, X0, Y1, 40, wait_ + .3f); tele = wait_; To(60, 200, -.4f); q.lid = 0; Sfx("charge", .8f); yield return Fly(X1 + d * 90, Y0 - 20, wait_ * .5f, 40); yield return Fly(X0 - d * 96, Y0 + 30, wait_ * .5f, 40); facing = d;
            To(96, 60, .9f); yield return Fly(X1, GY - h / 2 - 40, .16f, 0, null, false); yield return Fly(X1 + d * 60, Y0 + 10, .14f, 0, null, false); facing = -d; To(96, 60, .9f); yield return Fly(X0 + d * 30, GY - h / 2 - 40, .16f, 0, null, false); var h_ = new Hole { tx = tx, was = new char[HoleN * 2] }; for (int i = 0; i < HoleN; i++) { h_.was[i] = room.At(tx + i, F); h_.was[HoleN + i] = room.At(tx + i, F + 1); } holes.Add(h_); Carve(tx, F, HoleN, 1, ' '); Carve(tx, F + 1, HoleN, 1, '^'); Shake(8, .4f); Sfx("rockBreak", .8f, .8f); fx.Bits((X0 + X1) / 2, GY, 26, Ink, 460, -1.57f, 2); yield return Glide(cx - d * 150); q.open = .5f; yield return .35f; Rest();
        }

        IEnumerator Flourish()
        {   // a low underline: jump it. A rising upstroke: stay down
            yield return Glide(bead.cx + (Rnd() < .35f ? DirTo() : -DirTo()) * 185);
            FacePlayer(); int f = facing; To(-22, 88, 2.55f); q.lean = -.09f; q.bow = .2f; q.lid = .15f; tele = .5f; Sfx("rustle"); float zx = Front(250, 10); Warn(zx, GY - 46, 250, 46, .5f); yield return .5f;
            To(94, 52, .28f); q.lean = .14f; Sfx("slash", 1.2f, .9f); yield return During(.1f, _ => x = Clamp(x + f * 5, L0, L1 - w)); Zone(Front(250, 10), GY - 46, 250, 46, .12f); float a = cx + f * 10; Draw(24, 0, 0, true, V(a - f * 40, GY - 34), V(a + f * 40, GY - 14), V(a + f * 160, GY - 13), V(a + f * 262, GY - 26)); fx.Bits(cx + f * 200, GY - 18, 8, Ink, 380, f > 0 ? -.3f : -2.8f, 1); Shake(3); yield return .16f;
            FacePlayer(); f = facing; To(58, 94, 1.2f); q.lean = .06f; q.bow = .3f; tele = .4f; float ux = Front(170, 16); Warn(ux, GY - 250, 170, 190, .4f); yield return .4f;
            To(78, 208, -1.35f); q.lean = -.1f; q.bow = -.25f; Sfx("slash", 1.2f, 1.1f); Zone(ux, GY - 250, 170, 190, .12f); float c = cx + f * 16; Draw(26, 0, 0, true, V(c, GY - 66), V(c + f * 96, GY - 76), V(c + f * 160, GY - 140), V(c + f * 150, GY - 222), V(c + f * 84, GY - 252), V(c + f * 44, GY - 214)); fx.Bits(cx + f * 130, GY - 230, 8, Ink, 380, -1.57f, 1.4f);
            yield return .2f; FacePlayer(); yield return Stop(phase > 1 ? .7f : .85f);
        }
        void Splash(float X, float k) => leaves.Add(new Leaf { r = Art.Put(g.actors, A_ + "crown", Art.Actor + 8, U.W(X, GY), k, 0, false), p = V(X, GY), life = .5f, a = -99 });

        // letters as strokes in a unit box: x -1..1, y 0 (the top of the hall) .. 1 (the floor)
        static readonly float[][][] Two = { new[] { new[] { -1f, 0, 0, 1 }, new[] { 0f, 1, 1, 0 } }, new[] { new[] { -1f, 0, 1, 1 }, new[] { 1f, 0, -1, 1 } }, new[] { new[] { -1f, .04f, 1, .04f }, new[] { 0, .04f, 0, 1 } }, new[] { new[] { -.7f, 0, -.7f, 1 }, new[] { -.7f, 1, .95f, 1 } } };
        static readonly float[][][] Three = { new[] { new[] { -.95f, 1, 0, 0 }, new[] { 0f, 0, .95f, 1 }, new[] { -.5f, .58f, .5f, .58f } }, new[] { new[] { -.9f, .03f, .9f, .03f }, new[] { .9f, .03f, -.9f, 1 }, new[] { -.9f, 1, .9f, 1 } }, new[] { new[] { -.8f, 1, -.8f, 0 }, new[] { -.8f, 0, .8f, 1 }, new[] { .8f, 1, .8f, 0 } }, new[] { new[] { -.6f, 0, -.6f, 1 }, new[] { .85f, 0, -.6f, .55f }, new[] { -.6f, .55f, .85f, 1 } }, new[] { new[] { -.75f, 0, -.75f, 1 }, new[] { .75f, 0, .75f, 1 }, new[] { -.75f, .52f, .75f, .52f } } };
        /// Clip to the page; null if the stroke misses it.
        (Vector2, Vector2)? Clip(Vector2 a, Vector2 c, float x0, float x1) { if (a.x < x0 && c.x < x0 || a.x > x1 && c.x > x1) return null; Vector2 At(Vector2 o, Vector2 n) { if (o.x >= x0 && o.x <= x1) return o; float X = o.x < x0 ? x0 : x1; return V(X, Lerp(o.y, n.y, (X - o.x) / (n.x - o.x))); } var r = At(a, c); return (r, At(c, a)); }
        void PointAt(Vector2 v) { facing = v.x < cx ? -1 : 1; float a = Clamp(Atan2(v.y - (Foot - 165), Abs(v.x - cx)), -1.45f, 1.1f); nib = v; To(62 + Cos(a) * 26, 168 - Sin(a) * 40, a); q.bow = Sin(a) * .35f; }
        /// Goes where the nib goes, an arm's length off.
        void Follow(Vector2 v, float most) { loose = true; float X = In(v.x - (v.x < cx ? -1 : 1) * 150, w / 2 + 6), Y = Clamp(v.y + 40, railY + h / 2 - 10, GY - h / 2 - 14); x += Clamp((X - cx) * .2f, -most, most); y += Clamp((Y - cy) * .2f, -most, most); }
        IEnumerator Calligraph()
        {   // sketches a letter as big as the hall, then inks it in the same order
            FacePlayer(); tele = .45f; Sfx("rustle"); To(74, 200, -.6f); q.book = .6f; q.lid = .12f; yield return .25f; bool P2 = phase > 1; var set = P2 ? Three : Two; var key = set[Random.Range(0, set.Length)]; float t0 = top + 16, bot = GY - 14, half = P2 ? 300 : 270, C = In(bead.cx + Rand(-60, 60), 140), step = P2 ? .26f : .3f, after = P2 ? .7f : .85f; int mir = Rnd() < .5f ? -1 : 1; var made = new List<(Vector2, Vector2)>(); foreach (var k in key) { var s = Clip(V(C + k[0] * mir * half, Lerp(t0, bot, k[1])), V(C + k[2] * mir * half, Lerp(t0, bot, k[3])), L0, L1); if (s != null) made.Add(s.Value); }
            foreach (var (a, c) in made)
            {
                Draw(26, after / speedMul, .38f, false, a, c); var ln = WarnLine(a.x, a.y, a.x, a.y + 1, 40, after); Sfx("tick", 1.2f, 1.2f); q.lean = .08f; yield return During(step, k => { ln.b = Vector2.Lerp(a, c, Max(.02f, k)); PointAt(ln.b); Follow(ln.b, 19); if (Rnd() < .5f) fx.Spark(ln.b.x, ln.b.y, 1, Lamp, 90); });
            }
            nib = null; q.lean = -.05f; To(60, 214, -1.1f); q.bow = -.1f; int away = cx < bead.cx ? -1 : 1; yield return Fly(In(bead.cx + away * 230, 80), GY - h / 2 - 14, Max(.1f, after - step + .1f)); Land(); FacePlayer(); To(40, 104, .8f); q.bow = .45f; q.lid = .62f; q.open = 1; yield return .06f; fx.Dust(cx + facing * 60, Foot - 190, 5, Palette.Bone, 160, facing > 0 ? 0 : PI, .5f);   // he blows it dry, admiring
            if (P2 && Rnd() < .45f) { yield return .3f; Rest(); Chain("footnote"); yield break; } yield return .95f; Rest();
        }

        IEnumerator FoldUp(float t) { Sfx("rustle", 1.3f); tele = t; To(20, 170, 0); q.lid = 0; yield return During(t, k => fold = 1 - k * k); fold = 0; Scatter(cx, cy, 16, 380); fx.Ring(cx, cy, 60, 10, .3f, Lamp); loose = hang = false; hover = hoverT = 14; feet = 0; }
        IEnumerator Unfold(float X) { x = Clamp(X, L0 + 10, L1 - w - 10); Jumped(); FacePlayer(); Rest(); Copy(); Scatter(cx, Foot - 130, 14, 320); Sfx("rustle", 1.2f, 1.2f); yield return During(.3f, k => fold = k); fold = 1; }
        /// He is his own quill: one line struck through the hall at height Y (0: at Bead's height, wherever that is).
        IEnumerator Pass(int dir, float Y, bool aim, float wait_)
        {
            float x0 = In(bead.cx - dir * 440, 20), x1 = Clamp(x0 + dir * 1000, L0 + 20, L1 - 20); face.gameObject.SetActive(true); streak.localRotation = Quaternion.identity; x = Clamp(x0 - w / 2, L0, L1 - w); var ln = WarnLine(x0, Y, x1, Y, 34, wait_); streak.gameObject.SetActive(true); streak.localScale = new Vector3(-dir, 1, 1); Sfx("charge"); void At(float X, float j) { streak.position = U.W(X - dir * NibL * 1.05f, Y + j); }
            yield return During(wait_, k => { if (aim && k < .55f) { Y = Clamp(bead.cy, top + 40, GY - 16); ln.a.y = ln.b.y = Y; } At(x0 - dir * (10 + k * 26), Sin(k * 90) * 2 * k); streak.localScale = new Vector3(-dir * Min(1, k * 6), 1, 1); }); Sfx("thrust", 1.4f); var s = Draw(24, 0, 0, true, V(x0, Y), V(x0 + dir, Y)); s.hold = 9;
            for (float X = x0; ; ) { X += dir * 25 * speedMul; bool done = dir > 0 ? X >= x1 : X <= x1; if (done) X = x1; At(X, 0); s.p[1] = V(X, Y); hits.Add(new Box(dir > 0 ? X - 130 : X, Y - 17, 130, 34)); if (Rnd() < .5f) Scatter(X - dir * 120, Y, 1, 120); if (done) break; yield return null; }
            s.t = .2f; s.hold = .75f; Shake(5, .15f); fx.Bits(x1, Y, 10, Ink, 420); streak.gameObject.SetActive(false); struck = x1; x = Clamp(x1 - w / 2, L0, L1 - w);
        }
        float struck;
        IEnumerator Strike()
        {   // he strikes you out. Low: jump. From the second phase he comes back the other way, at the other height
            FacePlayer(); yield return FoldUp(.35f); int dir = bead.cx > cx ? 1 : -1; bool low = bead.cy > GY - 44; yield return Pass(dir, low ? GY - 16 : Clamp(bead.cy, top + 40, GY - 16), !low, .8f); if (phase > 1) { yield return .12f; dir = -dir; yield return Pass(dir, low ? GY - 76 : GY - 16, false, .6f); }
            yield return Unfold(struck - w / 2 - dir * 40); q.open = 1; q.slump = .45f; q.bow = .5f; q.lid = .6f; To(80, 74, 1.05f); hoverT = 6; yield return .9f; hoverT = 14; Rest(); yield return .15f;
        }
        IEnumerator HighStrike() { FacePlayer(); yield return FoldUp(.3f); int dir = bead.cx > cx ? 1 : -1; yield return Pass(dir, GY - 76, false, .75f); yield return Unfold(struck - w / 2 - dir * 40); q.open = 1; q.slump = .45f; q.bow = .5f; To(80, 74, 1.05f); yield return .85f; Rest(); }

        static readonly string[][] Words = { new[] { "HUSH", "READ", "LOST", "MUTE" }, new[] { "ERASE", "BOUND", "BLOT", "STILL" }, new[] { "THEEND", "FINIS", "AMEN" } };
        IEnumerator Word()
        {   // written in the air; falls in reading order, and stands in the floor like blades. A Bonk downward bounces off them
            string word = Pick(Words[Mathf.Min(2, phase - 1)]); int n = word.Length; float tot = 76 * (n - 1), x0 = Clamp(bead.cx - tot / 2 + Rand(-30, 30), L0 + 40, Max(L0 + 40, L1 - 40 - tot)), air = Max(top + 50, GY - 396), rowY = railY + h / 2; const float G = 2600; float fall = Mathf.Sqrt(2 * (GY - 20 - air) / G), wait_ = .6f, step = phase > 2 ? .14f : .18f, life = phase > 1 ? 3.2f : 2.6f, pen = phase > 1 ? .11f : .14f; var mine = new List<Glyph>();
            int run = Abs(cx - x0) < Abs(cx - x0 - tot) ? 1 : -1; Rest(); Sfx("rustle"); yield return Fly(run > 0 ? x0 - 70 : x0 + tot + 70, rowY, .5f, 0, k => { if (k > .3f) { feet = 180; hang = true; } }); feet = 180; hang = true; Sfx("clink", .8f, .7f); facing = -run; To(70, 214, -.9f); q.bow = -.2f; q.lid = .1f; tele = .8f;
            for (int i = 0; i < n; i++) { int k = run > 0 ? i : n - 1 - i; var c = new Glyph { x = x0 + k * 76, y = air, t = -99, r = Art.Put(g.actors, A_ + "c_" + word[k], Art.FrontGrass + 1, U.W(x0 + k * 76, air), 1.12f, 0, false) }; c.r.enabled = false; glyphs.Add(c); mine.Add(c); }
            foreach (var c in mine) { float a = cx; nib = new Vector2(c.x, air); yield return During(pen, k => x = In(Lerp(a, c.x + run * 40, k), 60) - w / 2); c.t = 0; Sfx("tick", 1, 1.1f); } nib = null; for (int i = 0; i < n; i++) WarnFloor(mine[i].x - 24, 48, wait_ + i * step + fall * speedMul, 40);
            facing = run; To(36, 226, -1.25f); yield return During(wait_, k => { q.ang = -1.25f + Sin(k * 40) * .22f; });   // walks back along the rail, letting them go
            for (int i = 0; i < n; i++)
            {
                var c = mine[i]; c.s = Fire(c.x, air, 0, 0, new Opt { art = "none", r = 18, life = 3, gravity = G, noScale = true, stick = true, stickLife = life, pogo = "yes", quiet = true, onStick = s => { c.stuck = true; c.t = 0; Sfx("clink", 1, .7f + Rnd() * .2f); Sfx("land", .8f); Shake(2, .1f); fx.Bits(s.cx, s.cy + 14, 5, Ink, 260, -1.57f, 1.6f); fx.Dust(s.cx, GY, 3, look.dust, 130); } }); Sfx("throw", .9f, .9f + i * .06f); q.ang = i % 2 == 0 ? -.75f : -1.35f; q.hy = i % 2 == 0 ? 206 : 226; float b0 = cx, b1 = In(b0 - run * 60, 60); yield return During(step, k => x = Lerp(b0, b1, k) - w / 2);
            }
            Rest(); if (phase > 1 && Rnd() < .6f) { yield return .2f; Chain(HighStrike); yield break; }   // struck through at head height: keep low, between the letters
            yield return .25f; feet = 0; hang = false; yield return Stop(.8f);
        }

        IEnumerator Footnotes()
        {   // pinned where Bead was, one after another; they go off in the same order. Keep moving
            busy = true; int n = phase > 2 ? 6 : 5, d = bead.cx > cx ? 1 : -1; float X0 = In(bead.cx - d * 380, 90), X1 = In(bead.cx + d * 380, 90), from = ladX, at = 0, Tn = n * .34f; Sfx("lever", .8f); yield return Fly(X0, GY - 190 - h / 2, .42f, 30, k => ladX = Lerp(from, X0, k)); ladV = 0; tele = .4f; To(66, 196, -.9f); q.book = .8f; q.lid = .1f; tiltTo = -d * 4; IEnumerator On(float sec) => During(sec, _ => { at += 1 / 60f * speedMul; float e = Mathf.Clamp01(at / Tn); x = Lerp(X0, X1, e * e * (3 - 2 * e)) - w / 2; ladX = cx; });
            for (int i = 0; i < n; i++) { float X = In(bead.cx, 30), Y = Clamp(bead.cy, top + 30, GY - 30); notes.Add(new Note { x = X, y = Y, tele = .78f / speedMul, r = Art.Put(g.actors, A_ + "aster", Art.Actor + 8, U.W(X, Y), .1f, Rand(0, 60), false) }); WarnCircle(X, Y, 50, .78f); Sfx("tick", 1.4f, 1 + i * .08f); PointAt(V(X, Y)); q.lean = .1f; yield return On(.1f); q.lean = -.02f; q.hx -= 18; yield return On(.24f); }
            nib = null; tiltTo = 0; To(50, 210, -1.2f); yield return .3f; busy = false; yield return Stop(.75f);
        }

        static readonly string[][] Last = { new[] { "and so the little", "rolled no further." }, new[] { "its thread came loose,", "one turn at a time," }, new[] { "until there was only", "where it had been." }, new[] { "The Archive kept it, with", "and all the rest," }, new[] { "and that was", "the end." } };
        IEnumerator Epilogue()
        {   // the last page comes down line by line. Each has a word missing: stand in it
            noStagger = true; Sfx("rustle", 1.4f, .8f); tele = .8f; float mid = (L0 + L1) / 2; q.wings = 1.1f; q.book = 1; q.lid = 0; To(34, 226, -1.3f); yield return Fly(L0 + 100, railY + h / 2, .7f, 0, k => { if (k > .35f) { feet = 180; hang = true; } }); feet = 180; hang = true; Sfx("bossRoar", 1, .8f); Shake(6, .6f); fx.Ring(cx, Foot - 200, 30, 340, .7f, Lamp); const float gw = 128; float gap = In(bead.cx + Rand(-120, 120), 90);
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) { float d = Rand(150, 230), s = Rnd() < .5f ? -1 : 1; if (gap + s * d < L0 + 90 || gap + s * d > L1 - 90) s = -s; gap = In(gap + s * d, 90); } for (int k = 0; k < 40 && !Safe(gap, gw / 2); k++) gap = In(gap + (k % 2 == 0 ? 1 : -1) * k * 24, 90); var l = NewLine(gap, gw, Last[i % Last.Length]); Warn(l.x0, l.y - 18, gap - gw / 2 - l.x0, 36, .55f); Warn(gap + gw / 2, l.y - 18, l.x1 - gap - gw / 2, 36, .55f); Sfx("tick", 1.3f); bool back = i % 2 == 1; float a0 = cx, a1 = back ? L0 + 100 : L1 - 100; facing = back ? 1 : -1; To(80, 200, -.7f); yield return During(.95f, k => { x = Lerp(a0, a1, k * k * (3 - 2 * k)) - w / 2; nib = k < .57f ? V(Lerp(l.x0, l.x1, k / .57f), l.y) : (Vector2?)null; if (Rnd() < .2f) Scatter(cx, cy, 1, 160); }); nib = null; yield return .08f;
            }
            To(40, 214, -1.1f); for (float t = 0; t < 4 && lines.Count > 0; t += 1 / 60f) yield return null; noStagger = false; Land(); hoverT = 0; q.slump = q.open = 1; q.wings = .35f; q.bow = .6f; q.lid = .8f; q.book = -.6f; To(74, 60, .6f); yield return .3f; Sfx("slam", 1.2f); Shake(7, .3f); fx.Dust(cx, GY, 16, look.dust, 260); Scatter(cx, Foot - 160, 12, 320); yield return 1.7f; hoverT = 14; Rest(); yield return .3f;   // spent
        }
        Line NewLine(float gap, float gw, string[] s)
        {
            var l = new Line { y = top + 30, gap = gap, gw = gw, x0 = L0, x1 = L1 }; SpriteRenderer Band() { var r = Art.Put(g.actors, A_ + "line", Art.Actor + 8, default, 1, 0, false); r.drawMode = SpriteDrawMode.Tiled; r.enabled = false; return r; } SpriteRenderer Stop(float k) { var r = Art.Put(g.actors, A_ + "stop", Art.Actor + 10, default, 1, 0, false); r.transform.localScale = new Vector3(k, 1, 1); return r; } l.a = Band(); l.b = Band(); l.sa = Stop(-1); l.sb = Stop(1);
            TextMesh Say(string t, TextAnchor a) { var m = Kit.Node("line", g.actors).gameObject.AddComponent<TextMesh>(); m.font = font; m.text = t; m.fontSize = 72; m.characterSize = .115f; m.fontStyle = FontStyle.Italic; m.anchor = a; m.color = new Color(.86f, .94f, 1); var r = m.GetComponent<MeshRenderer>(); r.sharedMaterial = font.material; r.sortingOrder = Art.Actor + 9; return m; }
            l.ta = Say(s[0], TextAnchor.MiddleRight); l.tb = Say(s[1], TextAnchor.MiddleLeft); lines.Add(l); return l;
        }

        // ================================================================= the puppet
        static readonly string[] Drips = { "drip0", "drip1", "drip2", "drip3", "drip4" }, Upper = { "hoop", "hoop.glow", "collar", "farm", "book", "book.glow", "pot", "cape", "arm1" }, Face = { "hood", "mask", "eyes.glow", "eye1", "eye2", "lid1", "lid2", "specs", "tears", "crack.glow" }; readonly Vector3[] th = new Vector3[14], tl = new Vector3[10];
        static Quaternion Rot(float a) => Quaternion.Euler(0, 0, a);
        // the rig finds a part by comparing names, which is slow every frame: remember them
        readonly Dictionary<string, Transform> parts_ = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> pics_ = new Dictionary<string, SpriteRenderer>();
        Transform Part(string n) { if (!parts_.TryGetValue(n, out var t)) parts_[n] = t = rig[n]; return t; } SpriteRenderer Pic(string n) { if (!pics_.TryGetValue(n, out var r)) pics_[n] = r = rig.Sprite(n); return r; }
        protected override void Draw(float dt)
        {
            if (rig == null) return; if (mode == "dormant") rig.shut = false; var root = rig.root; bool gone = fold < .04f; if (root.gameObject.activeSelf == gone) root.gameObject.SetActive(!gone);
            if (fold < 1) { var s = body.localScale; body.localScale = new Vector3(s.x * Max(.02f, fold), s.y * (1 + (1 - fold) * .22f), 1); } root.localRotation = Rot(p.lean * 57); float br = Sin(anim * 1.8f) * .012f, sq = 1 - p.slump * .165f + br, drop = (1 - sq) * 5.35f; root.localPosition = new Vector3(0, -p.slump * .04f, 0);
            Part("robe").localScale = new Vector3(1 + p.slump * .1f - br, sq, 1); foreach (var n in Upper) Part(n).localPosition += Vector3.down * drop; for (int i = 0; i < 5; i++) { var d = Part(Drips[i]); d.localScale = new Vector3(1, Clamp(hover / 14, .15f, 1.25f), 1); }
            // pages: a cape while he is calm, a peacock's tail when he is not
            if (phase > 2 && shown < 3 && mode != "dormant") { shown = 3; for (int i = 0; i < pages.Length; i++) pages[i].sprite = Art.Get(A_ + "burnt" + (i % 3 + 1)); }
            for (int i = 0; i < pages.Length; i++) { float u = i / 8f, a = Lerp(-104 - u * 74, 92 - u * 216, p.wings) + Sin(anim * 1.6f + i * .8f) * (1.5f + p.wings * 2) + p.lean * 40; var t = pages[i].transform; t.localPosition = new Vector3(.36f + (1 - Mathf.Clamp01(p.wings)) * .25f, 4.93f - drop, 0); t.localRotation = Rot(a); t.localScale = new Vector3(1, .82f + p.wings * .26f + (i % 2) * .05f, 1); }
            // head, turned about the neck
            var nk = new Vector3(0, Head, 0); float ha = p.bow * 26 + (stunned ? Sin(anim * 7) * 3 : 0); var hr = Rot(ha); var hs = new Vector3(-p.bow * .5f, -drop - Abs(p.bow) * .16f + Sin(anim * 1.8f + 1) * .05f, 0); foreach (var n in Face) { var t = Part(n); t.localPosition = nk + hr * (t.localPosition - nk) + hs; t.localRotation = hr; } foreach (var n in new[] { "hoop", "hoop.glow" }) Part(n).localPosition += new Vector3(-p.bow * .3f, -Abs(p.bow) * .1f, 0);
            float lid = stunned ? .55f : p.lid * (tele > 0 ? .4f : 1); Part("lid1").localScale = new Vector3(1, Clamp(lid + (stunned ? .3f : .05f), .02f, 1), 1); Part("lid2").localScale = new Vector3(1, Clamp(lid, .02f, 1), 1); if (stunned || mode == "dying") { var s = Part("specs"); s.localRotation = hr * Rot(15); s.localPosition += new Vector3(.06f, -.2f, 0); }
            float lit = stunned ? .25f : mode == "dormant" ? .35f : tele > 0 ? 1 : .6f; Pic("eyes.glow").color = Color.white.A(lit * (.9f + Sin(anim * 7) * .1f)); Pic("hoop.glow").color = Color.white.A(phase > 2 ? .75f + Sin(anim * 5) * .15f : tele > 0 ? .5f : .22f); Pic("tears").enabled = phase > 1; var ck = Pic("crack.glow"); ck.enabled = phase > 2; ck.color = Color.white.A(.75f + Sin(anim * 8) * .25f);
            // the far arm swings with the book
            var fs = new Vector3(-.467f, 4.867f - drop, 0); float fa = -p.book * 20 + Sin(anim * 1.4f) * 2; var fr = Rot(fa); Part("farm").localRotation = fr; foreach (var n in new[] { "book", "book.glow" }) { var t = Part(n); t.localPosition = fs + fr * (t.localPosition - fs); t.localRotation = Rot(fa * .3f + Sin(anim * 1.4f) * 2); } Pic("book.glow").color = Color.white.A(.25f + Max(0, p.book) * .6f + (mode == "dormant" ? .35f : 0));
            // the writing arm: shoulder, elbow, wrist
            float tug = shake > 0 ? Sin(anim * 46) * 3 : 0; Vector2 S = new Vector2(.56f, 4.8f - drop), H = new Vector2(-(p.hx + tug) / 32, p.hy / 32 - drop * .3f), D = H - S; const float a1 = 1.6f, a2 = 1.86f; float len = Clamp(D.magnitude, .5f, a1 + a2 - .02f); D = D.normalized; H = S + D * len; float ca = Clamp((a1 * a1 + len * len - a2 * a2) / (2 * a1 * len), -1, 1), ea = Mathf.Acos(ca) * Mathf.Rad2Deg; Vector2 e = S + (Vector2)(Rot(ea) * (Vector3)D * a1); float Ang(Vector2 v) => Atan2(v.y, v.x) * Mathf.Rad2Deg - 180;
            Set("arm1", S, Ang(e - S)); Set("arm2", e, Ang(H - e)); float qa = p.ang * Mathf.Rad2Deg; Set("feather", H, qa); Set("hand", H, qa); Part("feather").localScale = new Vector3(1, 1 + Sin(anim * 3) * .02f, 1); Vector3 tip = (Vector3)H + Rot(qa) * new Vector3(-3.42f, 0, 0); Set("nib.glow", tip, 0); Pic("nib.glow").color = Color.white.A(mode == "dormant" ? .3f : Max(nibK, tele > 0 ? .8f : .12f)); void Set(string n, Vector2 at, float r) { var t = Part(n); t.localPosition = at; t.localRotation = Rot(r); }
            // the ink flying from the nib to where he is writing
            spot.enabled = trail.enabled = nibK > .02f && !gone; if (spot.enabled) { var a = root.TransformPoint(tip); var c = U.W(nibShown.x, nibShown.y); spot.transform.position = c; spot.color = Color.white.A(nibK); var m = (a + c) / 2 + Vector3.up * .8f; for (int i = 0; i < 10; i++) { float t = i / 9f; tl[i] = Vector3.Lerp(Vector3.Lerp(a, m, t), Vector3.Lerp(m, c, t), t) + Vector3.up * (Sin(anim * 30 + i * 2) * .04f); } trail.SetPositions(tl); trail.startColor = trail.endColor = new Color(.8f, .95f, 1, .75f * nibK); }
            Marks();
        }
        void Marks()
        {
            if (ladder) { ladder.transform.position = U.W(ladX, railY - 3); ladder.transform.localRotation = Rot(tilt); } if (sheet && sheet.enabled) { sheet.transform.position = U.W(sheetX, GY + 4); sheet.transform.localScale = new Vector3((Abs(sheetK) < .02f ? .02f : sheetK) * 1.25f, 1, 1); float q_ = .62f + .3f * Abs(sheetK); sheet.color = new Color(q_, q_, q_ + .06f, 1); }
            foreach (var o in tale) { int n = Mathf.Clamp((int)(o.s.Length * o.t / o.per), 0, o.s.Length); if (o.m.text.Length != n) o.m.text = o.s.Substring(0, n); o.m.transform.position = U.W(o.x, o.y); float f_ = Mathf.Clamp01((o.life - o.t) * 1.6f), bw = 26 + o.Pen - o.x; o.m.color = o.m.color.A(f_); o.band.color = Color.white.A(f_ * .92f); o.band.size = new Vector2(bw / 32, 1.64f); o.band.transform.position = U.W(o.x - 13 + bw / 2, o.y); }
            foreach (var o in sketches) { float k = Mathf.Clamp01(o.t / o.dur), P_ = 2 * (o.b.w + o.b.h) * k; for (int i = 0; i <= 20; i++) { float u = P_ * i / 20; Vector2 a; if (u < o.b.w) a = V(o.b.x + u, o.b.y); else if ((u -= o.b.w) < o.b.h) a = V(o.b.x + o.b.w, o.b.y + u); else if ((u -= o.b.h) < o.b.w) a = V(o.b.x + o.b.w - u, o.b.y + o.b.h); else a = V(o.b.x, o.b.y + o.b.h - (u - o.b.w)); o.l.SetPosition(i, U.W(a.x + Sin(i * 5.1f + (int)(anim * 8)) * 1.3f, a.y + Cos(i * 3.7f + (int)(anim * 8)) * 1.3f)); } o.l.startColor = o.l.endColor = new Color(.86f, .84f, 1, Mathf.Clamp01((o.dur + .5f - o.t) * 2.5f)); }
            foreach (var o in bars) { float k = o.v == 0 ? Mathf.Clamp01(o.t * 6 + .75f) : 1, wob = o.stuck ? Mathf.Exp(-o.t * 6) * Sin(o.t * 50) * 4 : 0, f = o.stuck ? Mathf.Clamp01((9 - o.t) * 1.5f) * (o.t > 7.6f ? .75f + .25f * Sin(anim * 24) : 1) : 1; o.band.size = new Vector2(BarW / 32, 210 / 128f); o.band.transform.position = U.W(o.x, o.y + wob); o.band.color = Color.white.A(k * f); o.m.transform.position = U.W(o.x, o.y + wob); o.m.color = o.m.color.A(f); }
            foreach (var s in strokes)
            {
                float t = s.t - s.tele; s.l.enabled = t >= 0; if (t < 0) continue; float k = Clamp(t / .07f, .06f, 1); int n = s.p.Length < 3 ? 6 : th.Length; for (int i = 0; i < n; i++) { float u = i / (n - 1f) * k * (s.p.Length - 1); int j = Mathf.Min((int)u, s.p.Length - 2); u -= j; Vector2 a = s.p[Mathf.Max(0, j - 1)], b_ = s.p[j], c = s.p[j + 1], d = s.p[Mathf.Min(s.p.Length - 1, j + 2)]; var o = .5f * (2 * b_ + (c - a) * u + (2 * a - 5 * b_ + 4 * c - d) * u * u + (3 * b_ - a - 3 * c + d) * u * u * u); th[i] = U.W(o.x, o.y); }
                s.l.positionCount = n; s.l.SetPositions(th); float f = Mathf.Clamp01(1 - (t - s.live) / s.hold); s.l.startColor = s.l.endColor = Color.white.A(t < s.live ? 1 : f); s.l.widthMultiplier = s.th / 32 * 1.55f * (t < s.live ? 1 + .25f * Mathf.Exp(-t * 22) : .55f + .45f * f);
            }
            foreach (var n in notes) { float k = Mathf.Clamp01(n.t / n.tele); if (!n.boom) { n.r.transform.localScale = Vector3.one * (.45f + .4f * k + .5f * Mathf.Exp(-n.t * 14)); n.r.transform.localRotation = Rot(n.t * 90 + (k > .75f ? Sin(anim * 60) * 8 : 0)); n.r.color = Color.Lerp(Color.white, Lamp, k > .75f ? .5f + .5f * Sin(anim * 50) : 0); } else { float b_ = Mathf.Clamp01((n.t - n.tele) / .45f); n.r.color = Color.white.A(1 - b_ * b_); n.r.transform.localScale = Vector3.one * (.75f + .35f * (1 - (1 - b_) * (1 - b_))); } }
            foreach (var c in glyphs)
            {
                c.r.enabled = c.t >= 0 || c.s != null; if (!c.r.enabled) continue; if (c.s == null) { float k = Mathf.Clamp01(c.t * 5); c.r.transform.position = U.W(c.x, c.y - (1 - k) * 26 + Sin(anim * 6 + c.x) * 3); c.r.transform.localScale = Vector3.one * 1.22f * (.6f + .4f * k); c.r.color = Color.white.A(k); continue; }
                var s = c.s; float w_ = c.stuck ? Mathf.Exp(-c.t * 7) : 0, f = c.stuck ? Mathf.Clamp01(s.life / .4f) : 1; c.r.transform.position = U.W(s.cx, GY < s.cy + 30 && c.stuck ? GY - 15 + (1 - f) * 22 : s.cy); c.r.transform.localRotation = Rot(c.stuck ? Sin(c.t * 44) * 9 * w_ + (c.x % 7 - 3) * 1.6f : 0); c.r.transform.localScale = c.stuck ? new Vector3(1.22f + .3f * w_, 1.22f - .3f * w_, 1) : new Vector3(1.06f, 1.4f, 1); c.r.color = Color.white.A(f);
            }
            foreach (var l in leaves) { float k = l.t / l.life; l.r.color = Color.white.A(Mathf.Clamp01((1 - k) * 3)); if (l.a < -90) { float s = 1 - Mathf.Exp(-l.t * 26); l.r.transform.localScale = new Vector3(.75f + .3f * s, .9f * s * (1 - k * k * .7f), 1); continue; } l.r.transform.position = U.W(l.p.x, l.p.y); l.r.transform.localRotation = Rot(l.spin * l.t); }
            foreach (var l in lines)
            {
                float k = Mathf.Clamp01(l.t / (.55f / speedMul)), xe = Lerp(l.x0, l.x1, k), g0 = l.gap - l.gw / 2, g1 = l.gap + l.gw / 2; void Band(SpriteRenderer r, float a, float c) { r.enabled = c > a + 4; if (!r.enabled) return; r.size = new Vector2((c - a) / 32, 210 / 128f); r.transform.position = U.W((a + c) / 2, l.y); r.color = Color.white.A(k < 1 ? .6f : 1); }
                Band(l.a, l.x0, Min(xe, g0)); Band(l.b, g1, xe); float bob = Sin(anim * 8) * 2; l.sa.transform.position = U.W(g0 + 4 + bob, l.y); l.sb.transform.position = U.W(g1 - 4 - bob, l.y); l.sa.enabled = xe > g0; l.sb.enabled = xe > g1; l.ta.transform.position = U.W(g0 - 16, l.y); l.tb.transform.position = U.W(g1 + 16, l.y); l.ta.color = l.ta.color.A(xe >= g0 ? 1 : 0); l.tb.color = l.tb.color.A(Mathf.Clamp01((xe - g1) / 160));
            }
            for (int s = 0; s < 2; s++)
            {
                float wd = s == 0 ? inkL : inkR; var f = flood[s]; var e = flood[s + 2]; f.enabled = e.enabled = wd > 1; if (wd <= 1) continue; float edge = (s == 0 ? L0 : L1) + Sin(anim * 1.7f + s) * 3, wall = s == 0 ? arena.x : arena.x + arena.w, len = (GY - top) / 32, ins = Min(wd + 0, 72); int sd = s == 0 ? 1 : -1;
                f.transform.position = U.W((wall + edge - sd * ins) / 2, (top + GY) / 2); f.transform.localScale = new Vector3(Max(.01f, Abs(edge - sd * ins - wall) / 32), len, 1); e.size = new Vector2(len, 3.3f); e.transform.position = U.W(edge - sd * 23, s == 0 ? top : GY);
            }
        }
    }
}
