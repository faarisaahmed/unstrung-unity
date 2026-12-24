using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Who Writes Every Ending: a scribe bound into his own book, with a pen nib for a face and a feather as long as a spear.
    /// Every attack is writing. Strokes become blades, words fall and stand in the floor, footnotes burst, and at the last he
    /// writes the final page down over Bead, with one word left out of every line: that is where to stand.
    [BossId("quill")]
    public class ArchivistQuill : Boss
    {
        const string A_ = "boss/quill."; const float NibL = 109, Head = 5.73f; static readonly Color Lamp = new Color(.5f, .85f, 1), Page = new Color(.94f, .87f, .7f), Lilac = new Color(.66f, .6f, .94f), Ink = new Color(.05f, .04f, .1f);
        class Pose { public float hx = 46, hy = 92, ang = .95f, lean, bow, wings, lid = .36f, book, slump, open; }
        class Stroke { public LineRenderer l; public Vector2[] p; public float t, tele, live, th, hold = .5f; public bool deco, rang; }
        class Note { public SpriteRenderer r; public float x, y, t, tele; public bool boom; }
        class Line { public SpriteRenderer a, b, sa, sb; public TextMesh ta, tb; public float y, gap, gw, t, x0, x1; }
        class Glyph { public SpriteRenderer r; public Shot s; public float x, y, t; public bool stuck; }
        class Leaf { public SpriteRenderer r; public Vector2 p, v; public float spin, t, life, a; }
        readonly Pose p = new Pose(), q = new Pose(); readonly List<Stroke> strokes = new List<Stroke>(); readonly List<Note> notes = new List<Note>(); readonly List<Line> lines = new List<Line>(); readonly List<Glyph> glyphs = new List<Glyph>(); readonly List<Leaf> leaves = new List<Leaf>();
        float hover = 14, hoverT = 14, fold = 1, inkL, inkR, inkTarget, shake, top; Vector2? nib; Vector2 nibShown; float nibK; readonly Material inkMat; static Font font;
        readonly Transform streak; readonly SpriteRenderer[] flood = new SpriteRenderer[4]; readonly SpriteRenderer[] pages; readonly SpriteRenderer spot; readonly LineRenderer trail; int shown = 1;

        public ArchivistQuill(Game g, Marker m) : base(g, m, new BossCfg { id = "quill", music = "boss_keeper", w = 110, h = 236, glints = 340, introTime = 2.6f, noPhysics = true, stagger = 58, staggerWindow = 2.2f, staggerTime = 1.5f, warn = new Color(.72f, .91f, 1) })
        {
            if (dead) return; top = Max(arena.y, room.CeilingAbove(cx, groundY - 60)); y = groundY - h - hover; trigger = new Box(cx - 380, arena.y, 760, arena.h); inkMat = new Material(Art.Unlit) { mainTexture = Art.Tex(A_ + "stroke") }; if (!font) font = Resources.Load<Font>("Fonts/IMFeENrm28P");
            streak = Kit.Node("streak", g.actors); Art.Put(streak, A_ + "feather", Art.Actor + 9, default, 1.05f); { var f = Kit.Node("face", streak, new Vector2(.1f, .22f)); f.localScale = Vector3.one * .66f; f.localRotation = Rot(-90); Art.Put(f, A_ + "mask", Art.Actor + 10); Art.Put(f, A_ + "eyes.glow", Art.Actor + 11, default, 1, 0, false); Art.Put(f, A_ + "eye1", Art.Actor + 11, new Vector2(-.853f, 1.17f), 1, 0, false); Art.Put(f, A_ + "eye2", Art.Actor + 11, new Vector2(-.03f, 1.17f), 1, 0, false); Art.Put(f, A_ + "specs", Art.Actor + 12, new Vector2(-.4f, 1.17f)); } streak.gameObject.SetActive(false);
            for (int s = 0; s < 2; s++) { var f = flood[s] = Art.Put(g.actors, "fx/white", Art.Actor + 11, default, 1, 0, false); f.color = Ink; var e = flood[s + 2] = Art.Put(g.actors, A_ + "margin", Art.Actor + 12, default, 1, s == 0 ? -90 : 90, false); e.drawMode = SpriteDrawMode.Tiled; f.enabled = e.enabled = false; }
            spot = Art.Put(g.actors, A_ + "nib.glow", Art.Actor + 12, default, .8f, 0, false); spot.enabled = false; trail = Art.Thread(g.actors, .05f, Art.Actor + 9, new Color(.8f, .95f, 1, .7f)); trail.sharedMaterial = Art.Unlit; trail.positionCount = 10; trail.enabled = false;
            var l = new List<SpriteRenderer>(); if (rig != null) foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name.Contains(".page")) l.Add(r); pages = l.ToArray(); Lit(190, new Color(.62f, .82f, 1), .75f, new Vector2(0, 6)); Write(true); Copy();
        }
        void Copy() { p.hx = q.hx; p.hy = q.hy; p.ang = q.ang; p.lean = q.lean; p.bow = q.bow; p.wings = q.wings; p.lid = q.lid; p.book = q.book; }
        public override void Gone() { Wipe(); if (inkMat) Kit.Kill(inkMat); if (streak) Kit.Kill(streak.gameObject); foreach (var f in flood) if (f) Kit.Kill(f.gameObject); if (spot) Kit.Kill(spot.gameObject); if (trail) Kit.Kill(trail.gameObject); foreach (var l in leaves) Kit.Kill(l.r.gameObject); leaves.Clear(); }
        void Wipe() { foreach (var s in strokes) Kit.Kill(s.l.gameObject); foreach (var n in notes) Kit.Kill(n.r.gameObject); foreach (var l in lines) Drop(l); foreach (var c in glyphs) Kit.Kill(c.r.gameObject); strokes.Clear(); notes.Clear(); lines.Clear(); glyphs.Clear(); }
        void Drop(Line l) { foreach (var o in new Component[] { l.a, l.b, l.sa, l.sb, l.ta, l.tb }) if (o) Kit.Kill(o.gameObject); }

        // ================================================================= body
        float GY => groundY; float L0 => arena.x + inkL; float L1 => arena.x + arena.w - inkR; float In(float X, float pad) => L0 + pad > L1 - pad ? (L0 + L1) / 2 : Clamp(X, L0 + pad, L1 - pad); float Front(float w_, float gap = 20) => facing > 0 ? cx + gap : cx - gap - w_; float Foot => y + h; float Sunk => p.slump * 28;
        void To(float hx, float hy, float ang) { q.hx = hx; q.hy = hy; q.ang = ang; } void Rest() { To(46, 92, .95f); q.lean = q.bow = q.book = q.slump = q.open = 0; q.lid = .36f; q.wings = phase > 1 ? 1 : 0; } void Write(bool now) { To(92, 176 + (now ? 0 : 0), 1.98f); q.bow = .55f; q.lid = .7f; q.book = -.5f; }
        IEnumerator During(float sec, System.Action<float> fn) { float T = sec / speedMul; for (float t = 0; t < T; t += 1 / 60f) { fn(t / T); yield return null; } fn(1); }
        public override IEnumerable<Box> HurtBoxes() { if (fold < .5f || dead) yield break; float X = cx + p.lean * 20 * facing; yield return new Box(cx - 46, Foot - 168 + Sunk, 92, 164 - Sunk); yield return new Box(X - 42 + (p.bow * 14 + 4) * facing, Foot - 262 + Sunk + p.bow * 12, 84, 100); }
        public override IEnumerable<Box> HitBoxes() { if (fold > .6f && !stunned && p.open < .4f && mode == "fight") { yield return new Box(cx - 34, Foot - 160, 68, 146); yield return new Box(cx - 30, Foot - 246, 60, 90); } foreach (var b_ in hits) yield return b_; }

        public override void Step(float dt)
        {
            base.Step(dt); Fence(); if (dead) return; float k = U.Damp(13, dt), kh = U.Damp(20, dt); void E(ref float v, float to, float c) => v += (to - v) * c; E(ref p.hx, q.hx, kh); E(ref p.hy, q.hy, kh); E(ref p.ang, q.ang, kh); E(ref p.lean, q.lean, k); E(ref p.bow, q.bow, k); E(ref p.wings, q.wings, U.Damp(7, dt)); E(ref p.lid, q.lid, k); E(ref p.book, q.book, k); E(ref p.slump, q.slump, U.Damp(9, dt)); E(ref p.open, q.open, k);
            hover += (hoverT - hover) * U.Damp(6, dt); y = GY - h - hover - Sin(anim * 1.8f) * 4 * (1 - p.slump); shake = Max(0, shake - dt); nibK = Mathf.MoveTowards(nibK, nib != null ? 1 : 0, dt * 9); if (nib != null) nibShown = nib.Value; Advance(dt);
        }
        /// The hall's gates are three tiles high and open above: without this Bead can hop over one, through the door and out of the fight.
        void Fence() { if (!g.arenaLock || dead) return; float lo = arena.x, hi = arena.x + arena.w; foreach (var m in room.markers) if (m.kind == "gate") { if (m.tx * 64 < room.PxW) lo = Max(lo, m.tx * 32 + 33); else hi = Min(hi, m.tx * 32 - 1); } bead.m.b.x = Clamp(bead.m.b.x, lo, hi - bead.m.b.w); }
        protected override void Idle(float dt) { Write(false); float s = Sin(anim * 9) + Sin(anim * 14.3f); q.hx = 90 + s * 3 + Mathf.Repeat(anim * 9, 14); q.hy = 176 + Sin(anim * 17) * 2; }
        protected override void OnStart() => FacePlayer();
        protected override void IntroUpdate(float dt, float t)
        {   // he finishes the sentence first
            if (t < .75f) { Idle(dt); if (t < .5f) return; q.hx = 92; q.hy = 178; q.lid = .1f; q.bow = 0; if (t - dt < .5f) Sfx("tick", 1.4f, .8f); return; }
            Rest(); q.lid = .1f; if (t < 2.1f) { To(30, 226, -1.15f); q.bow = -.35f; q.wings = .75f; q.book = 1; } else q.wings = 0;
            if (t - dt < 1.05f && t >= 1.05f) { Sfx("rustle", 1.6f); Sfx("howl", .6f, .7f); Shake(7, .6f); g.cam.Punch(1); fx.Ring(cx, Foot - 210, 20, 300, .7f, Lamp); Scatter(cx, Foot - 170, 22, 420); }
        }
        void Scatter(float X, float Y, int n, float sp, Vector2 push = default) { while (n-- > 0 && leaves.Count < 90) { float a = Rand(-PI, 0), v = sp * Rand(.3f, 1); leaves.Add(new Leaf { r = Art.Put(g.actors, A_ + "leaf", Art.Actor + (n % 3 == 0 ? 13 : -1), U.W(X, Y), Rand(.45f, .85f), Rand(0, 360)), p = new Vector2(X + Rand(-40, 40), Y + Rand(-90, 90)), v = new Vector2(Cos(a) * v, Sin(a) * v) + push, spin = Rand(-300, 300), life = Rand(.9f, 1.9f), a = Rand(0, 6) }); } }
        protected override void OnInterrupt()
        {   // what is not yet inked is never written
            nib = null; fold = 1; noStagger = false; tele = 0; hoverT = 14; if (streak) streak.gameObject.SetActive(false); Rest(); foreach (var s in strokes) if (!s.deco && s.t < s.tele) { s.deco = true; s.t = s.tele + 9; } foreach (var n in notes) n.t = 99; for (int i = glyphs.Count - 1; i >= 0; i--) if (glyphs[i].s == null) { Kit.Kill(glyphs[i].r.gameObject); glyphs.RemoveAt(i); }
        }
        protected override void OnDeath() { OnInterrupt(); Wipe(); inkTarget = 0; q.slump = q.open = 1; q.bow = -.4f; q.lid = 0; q.lean = -.12f; To(40, 60, .5f); hoverT = 0; g.cam.focus = new Vector2(cx, GY - 130); g.cam.focusZoom = .85f; Scatter(cx, GY - 160, 34, 620); }
        protected override void OnFinish() { g.cam.focus = null; g.hud.Banner("The last page is blank", "He had written every ending. This was not one of them."); Scatter(cx, GY - 120, 26, 420); }
        protected override IEnumerator Staggered()
        {   // out of the air, spectacles askew
            stunned = true; Sfx("bossHit", 1.4f); g.SlowMo(.3f, .3f); Shake(7); hoverT = 0; q.slump = q.open = 1; q.bow = .5f; q.lid = .6f; q.lean = .1f; q.wings = phase > 1 ? .45f : 0; To(76, 62, .5f); Scatter(cx, Foot - 170, 16, 460); fx.Bits(cx, Foot - 190, 14, Palette.Gold, 380); yield return cfg.staggerTime; stunned = false; hoverT = 14; Rest(); yield return .3f;
        }
        protected override void OnPhase(int n) { if (n == 2) Interrupt(Revision()); else { inkTarget = Min(arena.w * .2f, Max(0, (arena.w - 620) / 2)); Interrupt(Ending()); } }
        IEnumerator Revision()
        {   // the torn pages stand up behind him like a peacock's tail
            noStagger = true; Sfx("bossRoar", 1.2f); Shake(7, .6f); tele = .9f; To(26, 228, -1.3f); q.book = 1; q.bow = -.4f; q.lid = 0; q.wings = -.12f; g.SlowMo(.3f, .4f); yield return .45f; q.wings = 1.08f; Sfx("rustle", 1.8f, .8f); Sfx("phase"); Shake(9, .6f); g.cam.Punch(1); Scatter(cx, Foot - 170, 30, 640); fx.Ring(cx, Foot - 180, 20, 330, .7f, Lamp); if (DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .75f; Rest(); noStagger = false; yield return .2f; Chain("footnote");
        }
        IEnumerator Ending()
        {   // "and then, the end." The margins of the page begin to flood
            noStagger = true; Sfx("bossRoar", 1.2f, .85f); Shake(7, .6f); q.lid = 0; float mid = (arena.x * 2 + arena.w) / 2 - w / 2; yield return During(.6f, _ => x = Lerp(x, mid, .12f)); fx.Bits(cx, Foot - 215, 16, Palette.Bone, 420); Sfx("glassHit", 1.3f, .7f); tele = 1.2f; q.book = 1; q.bow = -.2f; const string S = "and then, the end."; FacePlayer();
            for (int i = 0; i < S.Length; i++) { To(70 + i * 1.6f, 196 + (i % 2) * 10, -.55f + (i % 3) * .12f); if (S[i] != ' ') fx.Text(cx - 150 + i * 18, Foot - 300 + Sin(i) * 5, S[i].ToString(), new Color(.8f, .95f, 1), 30); if (i % 3 == 0) Sfx("tick", 1.2f); yield return .05f; }
            Sfx("splash", 1.3f, .7f); Shake(10, 1); g.hud.Flash(Ink.A(.6f), .5f); g.cam.Punch(1); To(20, 230, -1.5f); fx.Ring(cx, Foot - 210, 30, 420, .8f, Lamp); Scatter(cx, Foot - 170, 24, 560); yield return 1f; noStagger = false; Rest(); Chain("epilogue");
        }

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
            inkL = Mathf.MoveTowards(inkL, inkTarget, 60 * dt); inkR = Mathf.MoveTowards(inkR, inkTarget, 60 * dt);
            if (inkL > 4 && on && !bead.dead)
            {   // drowned in the margin: burnt, and washed back onto the page
                var b_ = bead.m.b; bool l = b_.x < L0 - 6, r = b_.x + b_.w > L1 + 6; if (l || r) { bead.Hurt(1, l ? arena.x - 100 : arena.x + arena.w + 100); if (!g.Locked) room.MoveX(ref bead.m.b, (l ? 1 : -1) * 260 * dt); } if (fold > .5f) x = Clamp(x, L0 + 10, L1 - w - 10); if (Rnd() < .2f) fx.Bits(Rnd() < .5f ? L0 : L1, Rand(top, GY), 1, Ink, 120);
            }
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); bool P2 = phase > 1, P3 = phase > 2;
            yield return new Attack("flourish", Flourish, d < 280 ? 4 : .3f); yield return new Attack("calligraph", Calligraph, 2.4f); yield return new Attack("strike", Strike, d > 300 ? 2.6f : 1.1f); yield return new Attack("word", Word, 2); yield return new Attack("turn", TurnPage, d > 420 ? 1.6f : 0);
            yield return new Attack("footnote", Footnotes, 2.2f, () => P2); yield return new Attack("epilogue", Epilogue, 1.1f, () => P3);
        }

        IEnumerator Flourish()
        {   // a low underline: jump it. A rising upstroke: stay down
            FacePlayer(); int f = facing; To(-22, 88, 2.55f); q.lean = -.09f; q.bow = .2f; q.lid = .15f; tele = .5f; Sfx("rustle"); float zx = Front(250, 10); Warn(zx, GY - 46, 250, 46, .5f); yield return .5f;
            To(94, 52, .28f); q.lean = .14f; Sfx("slash", 1.2f, .9f); yield return During(.1f, _ => x = Clamp(x + f * 5, L0, L1 - w)); Zone(Front(250, 10), GY - 46, 250, 46, .12f); float a = cx + f * 10; Draw(24, 0, 0, true, V(a - f * 40, GY - 34), V(a + f * 40, GY - 14), V(a + f * 160, GY - 13), V(a + f * 262, GY - 26)); fx.Bits(cx + f * 200, GY - 18, 8, Ink, 380, f > 0 ? -.3f : -2.8f, 1); Shake(3); yield return .16f;
            FacePlayer(); f = facing; To(58, 94, 1.2f); q.lean = .06f; q.bow = .3f; tele = .4f; float ux = Front(170, 16); Warn(ux, GY - 250, 170, 190, .4f); yield return .4f;
            To(78, 208, -1.35f); q.lean = -.1f; q.bow = -.25f; Sfx("slash", 1.2f, 1.1f); Zone(ux, GY - 250, 170, 190, .12f); float c = cx + f * 16; Draw(26, 0, 0, true, V(c, GY - 66), V(c + f * 96, GY - 76), V(c + f * 160, GY - 140), V(c + f * 150, GY - 222), V(c + f * 84, GY - 252), V(c + f * 44, GY - 214)); fx.Bits(cx + f * 130, GY - 230, 8, Ink, 380, -1.57f, 1.4f);
            if (phase > 1)
            {   // the full stop: he hangs over you with the nib, a breath too long
                yield return .15f; To(44, 238, 1.5f); q.lean = -.12f; q.lid = 0; tele = .75f; Sfx("charge"); float Px() => In(bead.cx, 50); var m = WarnCircle(Px(), GY - 40, 52, .75f); hoverT = 44; yield return During(.75f, k => { if (k < .6f) { m.x += Clamp(Px() - m.x, -14, 14); facing = m.x < cx ? -1 : 1; } float want = In(m.x - facing * 104, w / 2 + 4) - w / 2; x += Clamp(want - x, -9, 9); });
                To(94, 116, 1.45f); q.lean = .16f; hoverT = 6; Sfx("thrust", 1.3f); yield return .05f; Shake(9); g.cam.Kick(0, 5); g.HitStop(.04f); Zone(m.x - 50, GY - 92, 100, 92, .14f); Splash(m.x, 1); fx.Bits(m.x, GY - 10, 16, Ink, 460, -1.57f, 2.2f);
            }
            else yield return .1f;
            To(90, 84, 1.22f); q.lean = .1f; q.bow = .5f; q.open = 1; q.lid = .5f; hoverT = 6; shake = .9f; yield return .85f - phase * .1f; hoverT = 14; Rest(); yield return .2f;   // the nib is caught in the floorboards
        }
        void Splash(float X, float k) => leaves.Add(new Leaf { r = Art.Put(g.actors, A_ + "crown", Art.Actor + 8, U.W(X, GY), k, 0, false), p = V(X, GY), life = .5f, a = -99 });

        // letters as strokes in a unit box: x -1..1, y 0 (the top of the hall) .. 1 (the floor)
        static readonly float[][][] Two = { new[] { new[] { -1f, 0, 0, 1 }, new[] { 0f, 1, 1, 0 } }, new[] { new[] { -1f, 0, 1, 1 }, new[] { 1f, 0, -1, 1 } }, new[] { new[] { -1f, .04f, 1, .04f }, new[] { 0, .04f, 0, 1 } }, new[] { new[] { -.7f, 0, -.7f, 1 }, new[] { -.7f, 1, .95f, 1 } } };
        static readonly float[][][] Three = { new[] { new[] { -.95f, 1, 0, 0 }, new[] { 0f, 0, .95f, 1 }, new[] { -.5f, .58f, .5f, .58f } }, new[] { new[] { -.9f, .03f, .9f, .03f }, new[] { .9f, .03f, -.9f, 1 }, new[] { -.9f, 1, .9f, 1 } }, new[] { new[] { -.8f, 1, -.8f, 0 }, new[] { -.8f, 0, .8f, 1 }, new[] { .8f, 1, .8f, 0 } }, new[] { new[] { -.6f, 0, -.6f, 1 }, new[] { .85f, 0, -.6f, .55f }, new[] { -.6f, .55f, .85f, 1 } }, new[] { new[] { -.75f, 0, -.75f, 1 }, new[] { .75f, 0, .75f, 1 }, new[] { -.75f, .52f, .75f, .52f } } };
        /// Clip to the page; null if the stroke misses it.
        (Vector2, Vector2)? Clip(Vector2 a, Vector2 c, float x0, float x1) { if (a.x < x0 && c.x < x0 || a.x > x1 && c.x > x1) return null; Vector2 At(Vector2 o, Vector2 n) { if (o.x >= x0 && o.x <= x1) return o; float X = o.x < x0 ? x0 : x1; return V(X, Lerp(o.y, n.y, (X - o.x) / (n.x - o.x))); } var r = At(a, c); return (r, At(c, a)); }
        void PointAt(Vector2 v) { facing = v.x < cx ? -1 : 1; float a = Clamp(Atan2(v.y - (Foot - 165), Abs(v.x - cx)), -1.45f, 1.1f); nib = v; To(62 + Cos(a) * 26, 168 - Sin(a) * 40, a); q.bow = Sin(a) * .35f; }
        IEnumerator Calligraph()
        {   // sketches a letter as big as the hall, then inks it in the same order
            FacePlayer(); tele = .45f; Sfx("rustle"); To(74, 200, -.6f); q.book = .6f; q.lid = .12f; yield return .25f; bool P2 = phase > 1; var set = P2 ? Three : Two; var key = set[Random.Range(0, set.Length)]; float t0 = top + 16, bot = GY - 14, half = P2 ? 300 : 270, C = In(bead.cx + Rand(-60, 60), 140), step = P2 ? .26f : .3f, after = P2 ? .8f : .9f; int mir = Rnd() < .5f ? -1 : 1; var made = new List<(Vector2, Vector2)>(); foreach (var k in key) { var s = Clip(V(C + k[0] * mir * half, Lerp(t0, bot, k[1])), V(C + k[2] * mir * half, Lerp(t0, bot, k[3])), L0, L1); if (s != null) made.Add(s.Value); }
            foreach (var (a, c) in made)
            {
                Draw(26, after / speedMul, .38f, false, a, c); var ln = WarnLine(a.x, a.y, a.x, a.y + 1, 40, after); Sfx("tick", 1.2f, 1.2f); q.lean = .08f; yield return During(step, k => { ln.b = Vector2.Lerp(a, c, Max(.02f, k)); PointAt(ln.b); if (Rnd() < .5f) fx.Spark(ln.b.x, ln.b.y, 1, Lamp, 90); });
            }
            nib = null; q.lean = -.05f; To(60, 214, -1.1f); q.bow = -.1f; yield return Max(.1f, after - step + .1f); To(40, 104, .8f); q.bow = .45f; q.lid = .62f; q.open = 1; yield return .06f; fx.Dust(cx + facing * 60, Foot - 190, 5, Palette.Bone, 160, facing > 0 ? 0 : PI, .5f);   // he blows it dry, admiring
            if (P2 && Rnd() < .45f) { yield return .3f; Rest(); Chain("footnote"); yield break; } yield return .75f; Rest();
        }

        IEnumerator FoldUp(float t) { Sfx("rustle", 1.3f); tele = t; To(20, 170, 0); q.lid = 0; yield return During(t, k => fold = 1 - k * k); fold = 0; Scatter(cx, Foot - 130, 16, 380); fx.Ring(cx, Foot - 130, 60, 10, .3f, Lamp); }
        IEnumerator Unfold(float X) { x = Clamp(X, L0 + 10, L1 - w - 10); Jumped(); FacePlayer(); Rest(); Copy(); Scatter(cx, Foot - 130, 14, 320); Sfx("rustle", 1.2f, 1.2f); yield return During(.3f, k => fold = k); fold = 1; }
        /// He is his own quill: one line struck through the hall at height Y (0: at Bead's height, wherever that is).
        IEnumerator Pass(int dir, float Y, bool aim, float wait_)
        {
            float x0 = In(bead.cx - dir * 440, 20), x1 = Clamp(x0 + dir * 1000, L0 + 20, L1 - 20); x = Clamp(x0 - w / 2, L0, L1 - w); var ln = WarnLine(x0, Y, x1, Y, 34, wait_); streak.gameObject.SetActive(true); streak.localScale = new Vector3(-dir, 1, 1); Sfx("charge"); void At(float X, float j) { streak.position = U.W(X - dir * NibL * 1.05f, Y + j); }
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
            FacePlayer(); To(36, 226, -1.25f); q.book = 1; q.bow = -.3f; q.lid = .1f; tele = .6f; Sfx("rustle"); string word = Pick(Words[Mathf.Min(2, phase - 1)]); int n = word.Length; float tot = 76 * (n - 1), x0 = Clamp(bead.cx - tot / 2 + Rand(-30, 30), L0 + 40, Max(L0 + 40, L1 - 40 - tot)), air = Max(top + 50, GY - 396); const float G = 2600; float fall = Mathf.Sqrt(2 * (GY - 20 - air) / G), wait_ = .75f, step = phase > 2 ? .14f : .18f, life = phase > 1 ? 3.2f : 2.6f; var mine = new List<Glyph>();
            for (int i = 0; i < n; i++) { var c = new Glyph { x = x0 + i * 76, y = air, t = -i * .07f, r = Art.Put(g.actors, A_ + "c_" + word[i], Art.FrontGrass + 1, U.W(x0 + i * 76, air), 1.12f, 0, false) }; c.r.enabled = false; glyphs.Add(c); mine.Add(c); } if (facing < 0) mine.Reverse(); for (int i = 0; i < n; i++) WarnFloor(mine[i].x - 24, 48, wait_ + i * step + fall * speedMul, 40);
            yield return During(wait_, k => { q.ang = -1.25f + Sin(k * 40) * .22f; });
            for (int i = 0; i < n; i++)
            {
                var c = mine[i]; c.s = Fire(c.x, air, 0, 0, new Opt { art = "none", r = 18, life = 3, gravity = G, noScale = true, stick = true, stickLife = life, pogo = "yes", quiet = true, onStick = s => { c.stuck = true; c.t = 0; Sfx("clink", 1, .7f + Rnd() * .2f); Sfx("land", .8f); Shake(2, .1f); fx.Bits(s.cx, s.cy + 14, 5, Ink, 260, -1.57f, 1.6f); fx.Dust(s.cx, GY, 3, look.dust, 130); } }); Sfx("throw", .9f, .9f + i * .06f); q.ang = i % 2 == 0 ? -.75f : -1.35f; q.hy = i % 2 == 0 ? 206 : 226; yield return step;
            }
            Rest(); if (phase > 1 && Rnd() < .6f) { yield return .35f; Chain(HighStrike); yield break; }   // struck through at head height: keep low, between the letters
            q.open = 1; q.bow = .3f; yield return .8f; Rest();
        }

        IEnumerator TurnPage() { yield return FoldUp(.4f); yield return .3f; int side = bead.cx < (L0 + L1) / 2 ? 1 : -1; yield return Unfold(bead.cx + side * 190 - w / 2); Chain("flourish"); }

        IEnumerator Footnotes()
        {   // pinned where Bead was, one after another; they go off in the same order. Keep moving
            FacePlayer(); tele = .4f; To(66, 196, -.9f); q.book = .8f; q.lid = .1f; Sfx("rustle"); yield return .35f; int n = phase > 2 ? 5 : 4;
            for (int i = 0; i < n; i++) { float X = In(bead.cx, 30), Y = Clamp(bead.cy, top + 30, GY - 30); notes.Add(new Note { x = X, y = Y, tele = .78f / speedMul, r = Art.Put(g.actors, A_ + "aster", Art.Actor + 8, U.W(X, Y), .1f, Rand(0, 60), false) }); WarnCircle(X, Y, 50, .78f); Sfx("tick", 1.4f, 1 + i * .08f); PointAt(V(X, Y)); q.lean = .1f; yield return .1f; q.lean = -.02f; q.hx -= 18; yield return .24f; }
            nib = null; To(50, 210, -1.2f); yield return .6f; Rest(); q.open = 1; q.bow = .3f; q.lid = .6f; yield return .6f; Rest();
        }

        static readonly string[][] Last = { new[] { "and so the little", "rolled no further." }, new[] { "its thread came loose,", "one turn at a time," }, new[] { "until there was only", "where it had been." }, new[] { "The Archive kept it, with", "and all the rest," }, new[] { "and that was", "the end." } };
        IEnumerator Epilogue()
        {   // the last page comes down line by line. Each has a word missing: stand in it
            noStagger = true; Sfx("rustle", 1.4f, .8f); tele = .8f; float mid = (L0 + L1) / 2; hoverT = 172; q.wings = 1.1f; q.book = 1; q.lid = 0; To(34, 226, -1.3f); yield return During(.8f, _ => x = Lerp(x, mid - w / 2, .08f)); Sfx("bossRoar", 1, .8f); Shake(6, .6f); fx.Ring(cx, Foot - 200, 30, 340, .7f, Lamp); const float gw = 128; float gap = In(bead.cx + Rand(-120, 120), 90);
            for (int i = 0; i < 5; i++)
            {
                if (i > 0) { float d = Rand(150, 230), s = Rnd() < .5f ? -1 : 1; if (gap + s * d < L0 + 90 || gap + s * d > L1 - 90) s = -s; gap = In(gap + s * d, 90); } var l = NewLine(gap, gw, Last[i % Last.Length]); Warn(l.x0, l.y - 18, gap - gw / 2 - l.x0, 36, .55f); Warn(gap + gw / 2, l.y - 18, l.x1 - gap - gw / 2, 36, .55f); Sfx("tick", 1.3f); yield return During(.55f, k => PointAt(V(Lerp(l.x0, l.x1, k), l.y))); nib = null; yield return .5f;
            }
            To(40, 214, -1.1f); for (float t = 0; t < 4 && lines.Count > 0; t += 1 / 60f) yield return null; noStagger = false; hoverT = 0; q.slump = q.open = 1; q.wings = .35f; q.bow = .6f; q.lid = .8f; q.book = -.6f; To(74, 60, .6f); yield return .3f; Sfx("slam", 1.2f); Shake(7, .3f); fx.Dust(cx, GY, 16, look.dust, 260); Scatter(cx, Foot - 160, 12, 320); yield return 1.7f; hoverT = 14; Rest(); yield return .3f;   // spent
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
