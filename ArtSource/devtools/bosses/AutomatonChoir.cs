using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unstrung
{
    /// The Tin Choir: seven thin tin singers in a gallery, kept in time by a metronome. Only the lead, let down on its screw, can be struck.
    /// Every blow lands on the beat, every phrase ends in a rest where the lead bows, and each seventh of its health silences a voice for good.
    [BossId("choir")]
    public class AutomatonChoir : Boss
    {
        class Singer
        {
            public int i, midi; public float x, y, ext, extTo, bow, bowTo, mouth, glow, sway, arms, armsTo, lift, liftTo, hush, hushTo, lids = 1, gone, fall = -1, vy, tip, crack; public bool alive = true; public Color c; public Transform root, headN, chestN; public float pt, ptT, point, turn = 1, side = 1, fb = 1, kb = -1, ff = 1, kf = 1; public Vector2 fh = new Vector2(-.4f, 3.4f), kh = new Vector2(-.6f, 3.3f); public Rig rig; public SpriteRenderer rod, plaque;
            public readonly Dictionary<string, SpriteRenderer> p = new Dictionary<string, SpriteRenderer>();
        }
        enum Kind { Shaft, String, Beam }
        class Sound { public Kind kind; public float x1, y1, x2, y2, w, warn, hold, live, dur; public int midi; public Color c; public Singer by; public Fx.LineWarning aim; public SpriteRenderer sheet; public LineRenderer cord, halo; }
        class Fan { public Singer by; public SpriteRenderer r; public float x, y, a, life, max; public Color c; } class Glyph { public SpriteRenderer r; public float x, y, vx, vy, life; }
        static readonly int[] Scale = { 50, 53, 55, 57, 60, 62, 65 }; static readonly string[] Cols = { "#d27a5a", "#d8a24a", "#b8c45a", "#6fc4a8", "#6aa6e0", "#9a86e0", "#e07ab8" }, Head = { "crest", "maw", "jaw", "face", "tears", "eyes.glow", "lids", "voice.glow", "cracks", "split" }, Chest = { "chest", "neck", "throat" }; static readonly float[] Skull = { 1.1f, 1, 1, 1.06f, 1, 1, 1.14f };
        readonly float mx, G, L0, L1, alcY, leadY, gap, baseSpeed; readonly Singer[] voices = new Singer[7]; readonly List<Sound> sounds = new List<Sound>(); readonly Fan[] fans = new Fan[3]; readonly Glyph[] glyphs = new Glyph[12]; readonly List<SpriteRenderer> hall = new List<SpriteRenderer>(), pipeGlow = new List<SpriteRenderer>(); SpriteRenderer restMat; readonly UnityEngine.Rendering.Universal.Light2D leadLamp, tockLamp; Transform armN; readonly Material cordMat, haloMat;
        Singer lead, pending; int silenced, songs, tick, woke = -1, glyphAt, fanAt; float clk, pulse, tempo = 1, gild, fury, clink, restX, restA, restTo, swing = .5f; bool chosen; readonly Vector3[] wp = new Vector3[24];

        public AutomatonChoir(Game g, Marker m) : base(g, m, new BossCfg { id = "choir", music = "boss_mid", w = 60, h = 128, air = true, noPhysics = true, glints = 160, introTime = 3, warn = new Color(1, .9f, .75f) })
        {
            if (dead) return; faceTurns = false; float X = m.tx * 32 + 16, probe = groundY - 144, l = X, r = X; while (l > 32 && !room.Blocked(l - 4, probe, 4, 4)) l -= 4; while (r < room.PxW - 32 && !room.Blocked(r, probe, 4, 4)) r += 4; float top = groundY - 144; while (top > 32 && !room.Blocked(X, top - 4, 4, 4)) top -= 4;
            G = groundY; L0 = l; L1 = r; mx = (l + r) / 2; arena = new Box(l, top, r - l, G - top); trigger = new Box(mx - 380, 0, 760, room.PxH); alcY = G - Min((G - top) * .6f, 316); leadY = G - 90; gap = (r - l) * .76f / 6; baseSpeed = speedMul;
            SpriteRenderer Q(string n, int o, float x, float y, float s = 1, bool lamp = true) => Art.Put(g.actors, "boss/choir." + n, o, U.W(x, y), s, 0, lamp); SpriteRenderer Hall(string n, int o, float x, float y, float s = 1) { var q = Q(n, o, x, y, s); q.color = new Color(.66f, .64f, .78f); hall.Add(q); return q; }
            for (int i = 0; i < 7; i++)
            {
                var s = voices[i] = new Singer { i = i, midi = Scale[i], c = Palette.Css(Cols[i]), x = l + (r - l) * .12f + i * gap, y = alcY, sway = Rnd() * TAU }; Hall("bay", -26, s.x, alcY + 44).transform.localScale = new Vector3(gap / 212, 1, 1); hall[hall.Count - 1].color = new Color(.95f, .9f, .98f); s.plaque = Q("plaque", -25, s.x, alcY + 44 - 171); s.rod = Q("rod", Art.Actor - 3, s.x, alcY + 44); s.rod.enabled = false;
                if (i % 3 != 0) { Hall("pipes", -29, s.x, alcY + 54); var pg = Q("pipes.glow", -28, s.x, alcY + 54, 1, false); pg.color = Color.clear; pipeGlow.Add(pg); } if (i == 0) Hall("post", -27, s.x - gap / 2, G); Hall("post", -27, s.x + gap / 2, G);
                s.root = Kit.Node("voice", g.actors); s.rig = new Rig(s.root, "boss/choir_" + i, Art.Actor - 1); s.chestN = Kit.Node("chestN", s.rig.root); s.headN = Kit.Node("headN", s.chestN);
                void Take(string n, Transform on) { var q = s.rig.Sprite(n); if (!q) return; s.p[n] = q; if (on) q.transform.SetParent(on, false); }
                foreach (var n in Head) Take(n, s.headN); foreach (var n in Chest) Take(n, s.chestN); Take("back", i == 3 ? null : i > 4 ? s.headN : s.chestN); foreach (var n in new[] { "aura.glow", "hoop", "base", "spindle", "skirt", "kup", "kfore", "fup", "ffore" }) Take(n, null); s.side = s.turn = s.x < mx ? -1 : 1;
            }
            for (int i = 0; i < fans.Length; i++) { fans[i] = new Fan { r = Q("fan", -21, 0, 0, 1, false) }; fans[i].r.color = Color.clear; } for (int i = 0; i < glyphs.Length; i++) { glyphs[i] = new Glyph { r = Q("note", -6, 0, 0, .5f) }; glyphs[i].r.color = Color.clear; } restMat = Q("rest", -7, mx, G); restMat.color = Color.clear;
            cordMat = Art.TexMat("boss/choir.string"); cordMat.mainTexture.wrapMode = TextureWrapMode.Repeat; haloMat = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/choir.band") }; leadLamp = Art.Lamp(g.actors, Color.white, 0, 8); tockLamp = Art.Lamp(g.actors, Palette.Candle, 0, 8, U.W(mx, G - 130)); Follow(1); Jumped(); if (rig == null) return;
            rig.root.GetComponent<SortingGroup>().sortingOrder = -24; armN = Kit.Node("armN", rig.root); foreach (var n in new[] { "arm", "weight", "wlids", "weyes.glow" }) rig[n].SetParent(armN, false); SortingGroup.UpdateAllSortingGroups();
        }
        public override void Gone()
        {
            if (mode == "dormant") g.cam.foe = null; foreach (var s in voices) if (s != null) { Drop(s.root); Drop(s.rod); Drop(s.plaque); } foreach (var q in hall) Drop(q); foreach (var q in pipeGlow) Drop(q); foreach (var f in fans) if (f != null) Drop(f.r); foreach (var q in glyphs) if (q != null) Drop(q.r); Drop(restMat); Drop(leadLamp); Drop(tockLamp); foreach (var s in sounds) Hush(s); sounds.Clear(); if (haloMat) Kit.Kill(haloMat);
        }
        static void Drop(Component c) { if (c) Kit.Kill(c.gameObject); } static void Hush(Sound s) { Drop(s.sheet); Drop(s.cord); Drop(s.halo); }

        // ================================================================= the beat
        float Beat => (phase > 2 ? .38f : phase > 1 ? .43f : .5f) * tempo; float B => Beat / speedMul; float Until(int n) => (n - clk) * B;   // real seconds to the n-th tick from now
        IEnumerator ToBeat() { int k = tick; while (tick == k) yield return null; }
        IEnumerator Beats(int n) { for (int i = 0; i < n; i++) yield return ToBeat(); }
        void Tone(int midi, float vol = .8f, string bell = "glint") => g.snd.Play(bell, vol, Mathf.Pow(2, (midi - 62) / 12f), 0);

        // ================================================================= who can be hit
        static float Size(Singer s) => .76f + s.ext * .44f; Box Rect(Singer s) { float k = Size(s); return new Box(s.x - 34, s.y + 44 - 196 * k, 68, 176 * k); } Box? LeadBox() => lead == null || !lead.alive || lead.ext < .75f ? (Box?)null : Rect(lead);
        protected override bool Solid => false;   // only the song hurts
        protected override IEnumerable<Box> Shape()
        {
            if (mode != "fight" || LeadBox() == null) yield break; var s = lead; float k = Size(s); Box At(Transform t, float X, float Y, float W, float H) { var q = Sim(t.TransformPoint(new Vector3(X / 160, -Y / 160))); return new Box(q.x - W * k / 2, q.y - H * k / 2, W * k, H * k); }
            yield return At(s.rig.root, 0, -340, 26, 36); yield return At(s.rig.root, 6, -170, 38, 36); yield return At(s.chestN, 0, -610, 30, 44); yield return At(s.headN, 0, -900, 38, 42);
        }
        public override IEnumerable<Box> HitBoxes() { if (dead || mode != "fight") yield break; foreach (var q in hits) yield return q; }
        public override void Hurt(float dmg, int dir, string src)
        {
            if (LeadBox() == null) return; int was = phase; base.Hurt(dmg, dir, src); if (mode != "fight") return; int n = Mathf.Min(6, Mathf.FloorToInt((1 - hp / maxHp) * 7)); if (silenced >= n) return; while (silenced < n) { silenced++; Silence(lead); }
            Interrupt(Regroup(phase != was));
        }
        List<Singer> Living() { var l = new List<Singer>(); foreach (var s in voices) if (s.alive) l.Add(s); return l; }
        void Break(Singer s, int n) { s.alive = false; s.extTo = s.bowTo = s.mouth = 0; s.crack = 1; fx.Bits(s.x, s.y - 40, n, Palette.Steel, 340, -1.57f, TAU, .3f, 1); fx.Spark(s.x, s.y - 40, n, Palette.Candle, 420); }
        void Silence(Singer s)
        {
            if (s == null || !s.alive) return; Break(s, 20); Sfx("glassHit"); Sfx("explode"); Shake(7, .4f); g.HitStop(.08f); fx.Ring(s.x, s.y - 40, 16, 200, .5f, s.c); Tone(s.midi - 12, 1, "bell"); lead = null; var l = Living(); l.Sort((a, b) => Abs(a.x - bead.cx).CompareTo(Abs(b.x - bead.cx))); pending = l.Count == 0 ? null : l[Mathf.Min(l.Count - 1, UnityEngine.Random.Range(1, 3))];
        }
        /// What is already sounding rings out; whatever was still to come is dropped.
        void Unsung(bool all = false) { for (int i = sounds.Count - 1; i >= 0; i--) if (all || sounds[i].live <= 0) { Hush(sounds[i]); sounds.RemoveAt(i); } foreach (var f in fans) f.life = 0; restTo = 0; }
        IEnumerator Regroup(bool key) { yield return .9f; if (key) yield return KeyChange(phase); if (pending != null && pending.alive) SetLead(pending); pending = null; yield return .9f; }
        void SetLead(Singer s) { if (lead != null) lead.extTo = 0; lead = s; songs = 0; if (s != null) { s.extTo = 1; s.bowTo = 0; Sfx("bell", .8f); Sfx("lever", .6f); } }
        protected override void OnInterrupt() { tempo = 1; Unsung(); tele = 0; foreach (var s in voices) { s.bowTo = s.armsTo = s.liftTo = s.hushTo = 0; } }
        protected override void OnPhase(int n) { speedMul = baseSpeed * (1 + .06f * (n - 1)); Interrupt(KeyChange(n)); }
        IEnumerator KeyChange(int n)
        {   // every voice left climbs into the new key; the masks weep gold, then crack
            Sfx("bossRoar", .9f); Shake(5, .6f); g.cam.Punch(1); foreach (var s in Living()) { s.glow = s.mouth = s.armsTo = 1; Tone(s.midi + 12 + (n - 1) * 2, .9f); Note(s); fx.Spark(s.x, s.y - 50, 6, s.c, 260); yield return .12f; }
            Sfx("phase"); if (n == 3) { Sfx("bell", 1.2f, .6f); Shake(7, .5f); fx.Ring(mx, G - 140, 10, 300, .8f, Palette.Candle); fx.Spark(mx, G - 140, 20, Palette.Candle, 420); } yield return .8f; foreach (var s in voices) s.armsTo = 0;
        }
        protected override IEnumerator Staggered() { stunned = true; Sfx("bossHit"); if (lead != null) { lead.bowTo = 1.6f; lead.hushTo = 1; } yield return 1.6f; stunned = false; if (lead != null) lead.bowTo = lead.hushTo = 0; yield return .3f; }
        protected override void OnDeath() { Unsung(true); foreach (var s in voices) { if (s.alive) { Break(s, 14); } s.extTo = s.ext; s.armsTo = s.hushTo = 0; } foreach (int m in new[] { 50, 57, 62, 65 }) Tone(m, .8f, m == 50 ? "bell" : "glint"); g.cam.focus = new Vector2(bead.cx, G - 190); }
        protected override void OnFinish() { g.cam.focus = null; foreach (var s in voices) { s.rig.Scatter(g, s.x, s.y, s.i < 3 ? -.6f : .6f); s.root.gameObject.SetActive(false); s.plaque.enabled = s.rod.enabled = false; } foreach (var q in hall) { fx.Scrap(q, 0); q.enabled = false; } Sfx("explode", 1.2f, .7f); fx.Dust(mx, G, 24, look.dust, 420); }

        // ================================================================= every step
        public override void Step(float dt)
        {
            bool sleeping = mode == "dormant"; base.Step(dt); if (dead) return; if (sleeping || mode == "dying" || mode == "intro") Animate(dt); if (sleeping && mode == "dormant") g.cam.foe = Abs(bead.cx - mx) < 760 ? new Vector2(mx, G - 460) : (Vector2?)null;   // look up: they are asleep in the gallery
            if (mode is "intro" or "fight") g.cam.foe = new Vector2(lead != null ? lead.x : mx, G - 460);
        }
        protected override void Think(float dt) => Animate(dt);
        protected override void IntroUpdate(float dt, float t)
        {   // they wake one after another, a rising arpeggio
            int k = Mathf.FloorToInt(t / .28f); if (k < 7 && woke != k) { woke = k; var s = voices[k]; s.mouth = s.glow = s.lids = 1; Tone(s.midi + 12, 1); Note(s); } if (t > 2.1f && !chosen) { chosen = true; SetLead(voices[3]); Tone(62, .8f); }
        }
        void Follow(float k) { var s = lead ?? pending; float X = s != null ? s.x : mx, Y = s != null ? s.y : alcY; x = Lerp(x, X - 30, k); y = Lerp(y, Y - 130, k); }
        void Animate(float dt)
        {
            bool fight = mode == "fight"; if (fight || mode == "intro") { clk += dt / B; while (clk >= 1) { clk--; tick++; pulse = 1; if (fight) g.snd.Play("tick", .5f, tick % 4 == 0 ? .8f : 1, 0); } } pulse = Max(0, pulse - dt * 4); gild = To(gild, phase > 1 ? 1 : 0, 2, dt); fury = To(fury, phase > 2 ? 1 : 0, 2, dt); clink -= dt; restA = To(restA, restTo, 9, dt); Follow(.12f);
            foreach (var s in voices)
            {
                s.ext = To(s.ext, s.extTo, 4, dt); s.bow = To(s.bow, s.bowTo, 5, dt); s.mouth = Max(0, s.mouth - dt * 2.2f); s.glow = Max(0, s.glow - dt * 1.8f); s.arms = To(s.arms, s.armsTo, 10, dt); s.lift = To(s.lift, s.liftTo, 14, dt); s.hush = To(s.hush, s.hushTo, 9, dt); s.gone = To(s.gone, s.alive ? 0 : 1, 4, dt); s.crack = Max(0, s.crack - dt * 1.5f); bool awake = mode != "dormant" && (mode != "intro" || s.i <= woke); s.lids = To(s.lids, !awake || s.hushTo > .5f ? 1 : 0, 12, dt);
                if (mode == "dying") { if (dieT > .25f + s.i * .17f && s.fall < 0) { s.fall = 0; Sfx("clink", .8f, .7f); } if (s.fall >= 0) { float floor = G - 72; if (s.y < floor) { s.vy += 1500 * dt; s.y = Min(floor, s.y + s.vy * dt); if (s.y >= floor) { Sfx("bonkWall", .8f, .8f); Shake(3, .1f); fx.Dust(s.x, G, 6, look.dust, 220); } } s.tip = To(s.tip, s.i % 2 > 0 ? 78 : -78, 5, dt); } }
                else { float k = s.ext < .5f ? 2 * s.ext * s.ext : 1 - 2 * (1 - s.ext) * (1 - s.ext); s.y = Lerp(alcY, Min(leadY + s.bow * 50, G - 64), k); }   // the kneel stops with its stand on the floor if (!s.alive && Rnd() < .03f) fx.Dust(s.x + Rand(-10, 10), s.y - 60, 1, Palette.Ink.To(Palette.Steel, .3f), 50, -1.57f, .5f, .7f, .8f);
            }
            foreach (var f in fans) f.life -= dt; foreach (var q in glyphs) { q.life -= dt; q.x += q.vx * dt; q.y += q.vy * dt; q.vx += Sin(q.life * 5) * 30 * dt; }
            for (int i = sounds.Count - 1; i >= 0; i--)
            {
                var s = sounds[i]; if (s.warn > 0) { if (s.kind == Kind.Beam && s.warn > s.hold) Aim(s); s.warn -= dt; if (s.warn <= 0) { s.live = s.dur; Strike(s); } } else s.live -= dt; if (s.warn <= 0 && s.live <= 0) { Hush(s); sounds.RemoveAt(i); continue; } if (s.warn > 0 || !fight) continue;
                if (s.kind == Kind.Shaft) hits.Add(new Box(s.x1 - s.w / 2 + 4, s.y1, s.w - 8, G - s.y1)); else if (s.kind == Kind.String) hits.Add(new Box(L0, s.y1 - 10, L1 - L0, 20)); else { float dx = s.x2 - s.x1, dy = s.y2 - s.y1; int n = Mathf.CeilToInt(Hypot(dx, dy) / 18); for (int k = 0; k <= n; k++) hits.Add(new Box(s.x1 + dx * k / n - s.w / 2, s.y1 + dy * k / n - s.w / 2, s.w, s.w)); }
            }
            foreach (var s in voices) { s.ptT -= dt; s.pt = To(s.pt, s.ptT > 0 && s.alive ? 1 : 0, 14, dt); if (s.ptT <= 0 && s.alive) { float d = (mode == "dormant" ? mx : bead.cx) - s.x; if (Abs(d) > 26) s.side = d < 0 ? 1 : -1; } s.turn = Mathf.MoveTowards(s.turn, s.side, dt * 8); }
            // striking a voice that is not leading only rings the tin
            var ab = fight && clink <= 0 ? bead.AttackBox() : null; if (ab != null) foreach (var s in voices) if (!(s == lead && LeadBox() != null) && Rect(s).Hits(ab.Value)) { clink = .3f; Sfx("clink"); fx.Spark(s.x, s.y - 20, 5, Palette.Steel, 200); break; }
        }
        static float To(float v, float to, float rate, float dt) => v + (to - v) * Mathf.Min(1, rate * dt);

        // ================================================================= the parts of a song
        void Sing(Singer s, float strength = 1, bool note = true) { s.mouth = 1; s.glow = Max(s.glow, strength); if (note) Tone(s.midi + 12 + (phase - 1) * 2); if (Rnd() < .6f) Note(s); }
        void Note(Singer s) { var q = glyphs[glyphAt++ % glyphs.Length]; var m = Mouth(s); q.x = m.x + Rand(-12, 12); q.y = m.y - 30; q.vx = Rand(-20, 20); q.vy = -Rand(40, 70); q.life = 1.4f; q.r.color = s.c; }
        Vector2 Mouth(Singer s) => s.headN ? Sim(s.headN.TransformPoint(new Vector3(-.36f, 5.17f))) : new Vector2(s.x, s.y + 44 - 165 * Size(s)); static void Point(Singer s, float a, float t) { s.point = a; s.ptT = t; }
        Sound Shaft(float X, float W, float t, Color c, float dur = .28f) { var s = new Sound { kind = Kind.Shaft, x1 = X, y1 = alcY + 58, w = W, warn = t, dur = dur, c = c }; sounds.Add(s); Warn(X - W / 2 + 4, s.y1, W - 8, G - s.y1, t * speedMul, c); return s; }
        void Staff(int k, float t, Singer v, int midi, float dur = .24f) { float Y = G - 14 - k * 58; sounds.Add(new Sound { kind = Kind.String, x1 = L0, x2 = L1, y1 = Y, y2 = Y, w = 20, warn = t, dur = dur, c = v.c, midi = midi, by = v }); Warn(L0, Y - 10, L1 - L0, 20, t * speedMul, v.c); }
        void Aim(Sound s) { var m = Mouth(s.by); float a = Atan2(bead.cy - m.y, bead.cx - m.x); Point(s.by, a, s.warn); float c = Cos(a), q = Sin(a), t = 1600; if (c > .001f) t = Min(t, (L1 - m.x) / c); if (c < -.001f) t = Min(t, (L0 - m.x) / c); if (q > .001f) t = Min(t, (G - m.y) / q); if (q < -.001f) t = Min(t, (arena.y - m.y) / q); s.x1 = m.x; s.y1 = m.y; s.x2 = m.x + c * t; s.y2 = m.y + q * t; if (s.aim != null) { s.aim.a = new Vector2(s.x1, s.y1); s.aim.b = new Vector2(s.x2, s.y2); } }
        void Strike(Sound s)
        {
            if (s.kind == Kind.Shaft) { s.sheet = Art.Put(g.actors, "boss/choir.shaft", Art.Actor - 4, U.W(s.x1, s.y1), 1, 0, false); s.sheet.transform.localScale = new Vector3((s.w - 8) / 64, (G - s.y1) / 128, 1); g.snd.Play("laser", .5f, .8f); fx.Dust(s.x1, G, 5, s.c, 260, -1.57f, 2.6f); return; }
            LineRenderer L(Material m, float w, int o) { var l = Art.Thread(g.actors, w, o); l.sharedMaterial = m; l.positionCount = wp.Length; return l; } s.halo = L(haloMat, .3f, Art.Actor + 4); s.halo.textureMode = LineTextureMode.Stretch; s.cord = L(cordMat, .2f, Art.Actor + 5); if (s.kind == Kind.String) { Tone(s.midi + 12, 1); g.snd.Play("whip", .35f); if (s.by != null && s.by.alive) s.by.mouth = 1; } else g.snd.Play("laser");
        }
        Shot Ring(Singer s, float ang, float speed, float life = 4.5f) { var m = Mouth(s); return Launch(new NoteShot(g, m.x, m.y, Cos(ang) * speed * Quick, Sin(ang) * speed * Quick, new Opt { art = "boss/choir.note", tint = Color.Lerp(s.c, Color.white, .3f), r = 7, life = life })); } float Quick => Mathf.Sqrt(speedMul); Shot Launch(NoteShot n) { g.Add(n); return n; }
        const int Slots = 22, Hole = 4;
        /// A ring of notes from the lead with four missing around angle `a`.
        void GapRing(Singer s, float a, int n, float speed) { float st = TAU / n; for (int k = 0; k < n; k++) { float d = Mathf.DeltaAngle(0, (k + .5f) * st * Mathf.Rad2Deg) * Mathf.Deg2Rad; if (Abs(d) >= Hole / 2f * st) Ring(s, a + d, speed); } var m = Mouth(s); fx.Ring(m.x, m.y, 8, 70, .3f, s.c); }
        void ShowGap(Singer s, float a, float t) { var m = Mouth(s); var f = fans[fanAt++ % fans.Length]; f.by = s; Point(s, a, t); f.x = m.x; f.y = m.y; f.a = a; f.life = f.max = t; f.c = s.c; WarnCircle(m.x, m.y, 60, t * speedMul, s.c); }
        IEnumerator Rest(int n) { var s = lead; if (s != null && s.alive) { s.bowTo = 1; s.armsTo = 0; } yield return Beats(n); if (s != null) s.bowTo = 0; }

        protected override IEnumerable<Attack> Attacks()
        {
            bool turn = lead == null || !lead.alive || songs >= 3; Attack N(string n, Func<IEnumerator> fn, float w, int from = 1) => new Attack(n, () => { songs++; return fn(); }, turn || phase < from ? 0 : w);
            yield return N("aria", Aria, 2.6f); yield return N("staff", StaffSong, 2.6f); yield return N("tutti", Tutti, 2.2f); yield return N("chord", Chord, 2.2f); yield return N("round", Round, 2.2f, 2); yield return N("response", Response, 2.4f, 2); yield return N("hymn", Hymn, 1.6f, 3); yield return new Attack("newlead", NewLead, turn ? 1 : 0);
        }
        IEnumerator NewLead()
        {
            var l = Living(); l.Remove(lead); songs = 0; if (l.Count == 0) { yield return .2f; yield break; } var s = pending != null && pending.alive && pending != lead ? pending : l[UnityEngine.Random.Range(0, l.Count)]; pending = null; if (lead != null) lead.extTo = 0; lead = null; yield return .45f; s.glow = 1; Sing(s); yield return .25f; SetLead(s); yield return .6f;
        }

        // ================================================================= 1. Aria: rings of notes with a hole. The lace fan shows it a beat ahead; it turns note by note
        IEnumerator Aria()
        {
            var s = lead; if (s == null) { yield return .3f; yield break; } int ph = phase; float turn = Pick(-1, 1) * (.42f + .08f * ph); yield return ToBeat(); var m = Mouth(s); float a = Atan2(bead.cy - m.y, bead.cx - m.x); int notes = ph > 1 ? 5 : 4; s.armsTo = .6f;
            for (int i = 0; i < notes; i++) { float t = Max(.36f, B); s.glow = 1; s.liftTo = 1; tele = .3f; ShowGap(s, a, B); yield return ToBeat(); if (!s.alive || lead != s) yield break; s.liftTo = 0; Sing(s); GapRing(s, a, Slots, 175); a += turn; }
            if (ph > 2) { float half = Beat * .5f; ShowGap(s, a, B); ShowGap(s, a + turn, B * 1.5f); s.glow = s.liftTo = 1; yield return Beat; for (int i = 0; i < 2; i++) { if (!s.alive || lead != s) yield break; Sing(s); GapRing(s, a + turn * i, Slots, 175); if (i == 0) yield return half; } s.liftTo = 0; }   // two quick ones to finish
            yield return Rest(2);
        }

        // ================================================================= 2. Sight-Reading: strings light by pitch. The low one skims the floor: jump. The others only catch you if you do
        IEnumerator StaffSong()
        {
            var l = Living(); int len = 5 + phase, prev = -1; int Line(Singer v) => Mathf.Min(4, v.i * 5 / 7); yield return ToBeat();
            for (int i = 0; i < len; i++)
            {
                if (i != 3) { var v = l[UnityEngine.Random.Range(0, l.Count)]; if (i % 3 == 2) v = l[0]; int k = Line(v); if (k == prev) { v = l[UnityEngine.Random.Range(0, l.Count)]; k = Line(v); } if (i % 3 == 2) k = 0; prev = k; Sing(v, .8f, false); Lift(v); float t = Until(2); Staff(k, t, v, v.midi); if (phase > 1 && k == 0 && Rnd() < .6f) Staff(3, t, v, v.midi + 12); } yield return ToBeat();
            }
            yield return Beats(1); foreach (var v in voices) v.liftTo = 0; yield return Rest(2);
        }
        void Lift(Singer v) { foreach (var q in voices) q.liftTo = q == v ? 1 : 0; }

        // ================================================================= 3. Tutti: every voice but one. Stand under the silent one, and follow the rest along the gallery. A skip of two lanes gets a beat more
        IEnumerator Tutti()
        {
            int ph = phase, chords = ph > 1 ? 5 : 4, r = 0; foreach (var s in voices) if (Abs(s.x - bead.cx) < Abs(voices[r].x - bead.cx)) r = s.i; int dir = r < 3 ? 1 : -1; yield return ToBeat();
            for (int c = 0; c < chords; c++)
            {
                int st = 1; if (c > 0) { st = ph > 1 && Rnd() < .35f ? 2 : 1; if (r + dir * st < 0 || r + dir * st > 6) dir = -dir; r = Mathf.Clamp(r + dir * st, 0, 6); } float t = (ph > 2 ? Until(1) + B * .5f : Until(2)) + (st > 1 ? B : 0); restX = Lane(r).x; restTo = 1;
                foreach (var s in voices) { bool rest = s.i == r; s.hushTo = rest ? 1 : 0; s.armsTo = s.liftTo = rest || !s.alive ? 0 : 1; if (rest || !s.alive) continue; var q = Lane(s.i); Shaft(q.x, q.y, t, s.c); } if (voices[r].alive) voices[r].glow = .5f;
                yield return t * speedMul; foreach (var s in voices) if (s.alive && s.i != r) { Sing(s, 1, false); s.liftTo = 0; } Tone(50 + (ph - 1) * 2, .8f, "bell"); Tone(57 + (ph - 1) * 2, .7f); Shake(3, .12f); yield return .1f;
            }
            restTo = 0; foreach (var s in voices) s.hushTo = s.armsTo = 0; yield return Rest(2);
        }
        /// x: the middle of a voice's lane, y: how wide it is. The posts stand on its edges.
        Vector2 Lane(int i) { float a = i == 0 ? L0 : voices[i].x - gap / 2, z = i == 6 ? L1 : voices[i].x + gap / 2; return new Vector2((a + z) / 2, z - a); }

        // ================================================================= 4. Chord: three voices sight along lines at Bead for two beats, hold, and sing on the fourth
        IEnumerator Chord()
        {
            var used = new List<Singer>(); yield return ToBeat();
            for (int k = 0; k < (phase > 2 ? 2 : 1); k++)
            {
                var l = Living(); l.RemoveAll(used.Contains); while (l.Count > 3) l.RemoveAt(UnityEngine.Random.Range(0, l.Count)); if (l.Count == 0) break; used.AddRange(l); float t = Until(4), hold = t - Until(2);
                foreach (var s in l) { Sing(s, 1, false); s.armsTo = s.liftTo = 1; var q = new Sound { kind = Kind.Beam, by = s, w = 26, warn = t, hold = hold, dur = .4f, c = s.c }; Aim(q); q.aim = WarnLine(q.x1, q.y1, q.x2, q.y2, 26, t * speedMul, s.c); sounds.Add(q); }
                Sfx("warn"); yield return Beats(2); foreach (var s in l) s.glow = 1; Tone(62, .8f, "bell"); yield return Beats(2); foreach (var s in l) { Sing(s); s.liftTo = s.armsTo = 0; }
            }
            yield return Beats(1); yield return Rest(2);
        }

        // ================================================================= 5. Round (phase 2): soft notes, handed from voice to voice. Bonk one and it flies home to the lead
        IEnumerator Round()
        {
            var l = Living(); if (bead.cx > mx) l.Reverse(); if (phase > 2) for (int i = l.Count - 2; i >= 0; i--) l.Add(l[i]); yield return ToBeat();
            foreach (var s in l)
            {
                if (!s.alive) continue; s.glow = 1; Lift(s); var m = Mouth(s); WarnCircle(m.x, m.y, 34, Max(.36f, Until(1)) * speedMul, s.c); yield return ToBeat(); Sing(s); m = Mouth(s); float a = Atan2(bead.cy - m.y, bead.cx - m.x);
                Launch(new NoteShot(g, m.x, m.y, Cos(a) * 230 * Quick, Sin(a) * 230 * Quick, new Opt { art = "boss/choir.softnote", tint = Color.Lerp(s.c, Color.white, .2f), r = 10, life = 4, parry = true, parryDmg = 14 }) { home = () => { var q = LeadBox(); return q == null ? (Vector2?)null : new Vector2(q.Value.cx, q.Value.y + 50); } });
            }
            foreach (var s in voices) s.liftTo = 0; yield return Beats(1); yield return Rest(2);
        }

        // ================================================================= 6. Call and Response (phase 2): the lead marks where Bead stands; the choir answers there, in the same rhythm
        IEnumerator Response()
        {
            var s = lead; if (s == null) { yield return .3f; yield break; } int n = phase > 2 ? 4 : 3; var rhythm = Pick(new[] { 1, 1, 1, 1f }, new[] { 1, .5f, .5f, 1 }, new[] { .5f, .5f, 1, 1 }); yield return ToBeat(); s.armsTo = 1;
            for (int i = 0; i < n; i++) { float X = Clamp(bead.cx, L0 + 50, L1 - 50); Sing(s); s.liftTo = i % 2; Shaft(X, 96, (n + 2) * B, s.c, .3f); { var m = Mouth(s); Point(s, Atan2(G - m.y, X - m.x), .3f); } fx.Ring(X, G - 6, 6, 50, .4f, s.c); if (rhythm[i] == 1) yield return ToBeat(); else yield return rhythm[i] * Beat; }
            s.armsTo = s.liftTo = 0; yield return Beats(2); for (int i = 0; i < n; i++) { foreach (var v in Living()) if (Rnd() < .5f) { Sing(v, .8f, false); v.armsTo = 1; } if (rhythm[i] == 1) yield return ToBeat(); else yield return rhythm[i] * Beat; } foreach (var v in voices) v.armsTo = 0; yield return Rest(2);
        }

        // ================================================================= 7. Hymn (phase 3): the metronome drives them faster, low and high by turns. Then everything holds, and the lead kneels
        IEnumerator Hymn()
        {
            var s = lead; if (s == null) { yield return .3f; yield break; } var l = Living(); Sfx("bell", 1.2f, .6f); Shake(4, .4f); tempo = 1.25f; yield return ToBeat(); const int len = 12;
            for (int i = 0; i < len; i++)
            {
                tempo = Lerp(1.25f, .72f, i / (len - 1f)); bool low = i % 2 == 0; var v = low ? l[0] : l[l.Count - 1]; if (i < len - 2) Staff(low ? 0 : i % 4 == 1 ? 3 : 2, Until(2), v, v.midi, .2f); Lift(v); var m = Mouth(s); if (i % 4 == 1) ShowGap(s, fansAim = Atan2(bead.cy - m.y, bead.cx - m.x), Max(.36f, Until(1)));
                if (i % 4 == 2) { Sing(s); GapRing(s, fansAim, 20, 160); } else Sing(v, .7f, false); yield return ToBeat(); if (!s.alive || lead != s) { tempo = 1; yield break; }
            }
            tempo = 1; Lift(null); s.bowTo = 1.6f; s.glow = 1; foreach (var v in Living()) { v.mouth = v.glow = 1; if (v != s) v.armsTo = 1; } foreach (int k in new[] { 54, 61, 66, 69 }) Tone(k, .8f, k == 54 ? "bell" : "glint"); yield return 1.8f; var w = Mouth(s); WarnCircle(w.x, w.y, 70, .6f, s.c); tele = .6f; yield return .6f;
            if (s.alive && lead == s) { Sfx("bell"); Shake(5, .3f); Sing(s); for (int k = 0; k < 18; k++) { float a = -PI / 2 + k * TAU / 18; if (Sin(a) <= .85f) Ring(s, a, 200, 4); } } s.bowTo = 0; foreach (var v in voices) v.armsTo = 0; yield return .8f;
        }
        float fansAim;

        // ================================================================= the puppets
        static void Around(Transform t, Vector2 pivot, float deg, Vector2 shift) { var q = Quaternion.Euler(0, 0, deg); t.localRotation = q; t.localPosition = (Vector3)(shift + pivot) - q * (Vector3)pivot; }
        protected override void Draw(float dt)
        {
            body.localScale = Vector3.one; body.localPosition = Vector3.zero; if (rig == null) return; rig.Paint(null); bool night = mode == "dormant"; var red = new Color(1, .42f, .3f); float loud = 0;
            // the metronome: at the end of its swing on every beat. In the last key it opens its eyes
            rig.root.position = U.W(mx, G); float to = night ? .42f : mode == "dying" ? .75f : Mathf.Cos(PI * (tick + clk)) * (.46f + fury * .08f); swing = Lerp(swing, to, U.Damp(night || mode == "dying" ? 3 : 40, dt)); Around(armN, new Vector2(0, .94f), -swing * Mathf.Rad2Deg, default); rig["wlids"].localScale = new Vector3(1, night ? 1 : 1 - fury, 1); rig["weight"].localScale = rig["wlids"].localScale.x * Vector3.one * (1 + pulse * .07f); rig.Sprite("weyes.glow").color = Color.white.A(fury * (.75f + .25f * pulse)); tockLamp.intensity = night ? .15f : .35f + pulse * .35f + fury * .3f; tockLamp.color = Color.Lerp(Palette.Candle, red, fury * .7f);
            foreach (var s in voices)
            {
                loud += s.mouth; float t = anim, live = 1 - s.gone, h = s.hush * live, nap = night ? 1 : s.lids * (1 - h) * live * (mode == "intro" ? 1 : 0), breath = Sin(t * (night ? 1.3f : 2.4f) + s.sway); bool isLead = s == lead && s.alive; var grey = Color.Lerp(Color.white, new Color(.5f, .47f, .56f), s.gone); var lit = Color.Lerp(s.c, Color.white, .45f); float k = Size(s), flat = Mathf.Abs(s.turn) < .2f ? .2f * (s.turn < 0 ? -1 : 1) : s.turn;
                s.root.position = U.W(s.x + (s.crack > .5f ? Sin(t * 90) * 3 : 0), s.y + 44); s.root.localRotation = Quaternion.Euler(0, 0, s.tip); s.root.localScale = new Vector3((isLead ? sx : 1) * flat, isLead ? sy : 1, 1) * k; s.rig.root.GetComponent<SortingGroup>().sortingOrder = s.ext > .05f || s.fall >= 0 ? Art.Actor + 2 : Art.Actor - 1; s.rig.Pose(dt); s.rig.Paint(isLead && flashT > 0 ? Art.Flash : null);
                var p = s.p; float bow = Mathf.Clamp(s.bow, 0, 1.6f), A = s.arms * live, M = Mathf.Pow(s.mouth, .55f) * live, Lf = s.lift * live;
                // the waist folds, the chest opens to sing, the head goes back with the note
                float chest = 2 + breath * (night ? .8f : 1.4f) - 7 * A - 6 * M - 5 * Lf + 40 * Mathf.Min(1.4f, bow) * live + 3 * h + 9 * nap + 58 * s.gone, dy = s.y - 100 - bead.cy, down = night ? 0 : Mathf.Clamp(Mathf.Atan2(-dy, Mathf.Abs(bead.cx - s.x) + 80) * Mathf.Rad2Deg * .32f, -10, 16), head = down * live * (1 - Mathf.Min(1, bow)) + breath * -1.2f * live - 18 * M - 5 * Lf + 16 * bow * live + 6 * h + 20 * nap + 26 * s.gone;
                Around(s.chestN, new Vector2(0, 2.9f), chest, new Vector2(-.02f * bow, breath * .015f + .03f * M)); { var q = Quaternion.Euler(0, 0, head); var pv = new Vector3(0, 4.86f); float hs = Skull[s.i]; s.headN.localRotation = q; s.headN.localScale = Vector3.one * hs; s.headN.localPosition = pv + new Vector3(0, M * .05f) - q * (pv * hs); }
                p["jaw"].transform.localRotation = Quaternion.Euler(0, 0, 38 * M + 22 * s.gone + (night ? Mathf.Max(0, breath) * 4 : 0)); if (s.i != 3) p["skirt"].transform.localScale = new Vector3(1 + M * .04f + A * .05f, 1 - bow * .05f, 1);
                Hands(s, dt, A, Lf, h, bow * live, nap, M, breath);
                foreach (var e in p) if (!e.Key.EndsWith("glow")) e.Value.color = grey; p["hoop"].color = Color.white.A(Mathf.Clamp01(isLead ? s.ext * 1.5f : s.alive ? s.ext - .3f : 0)); p["hoop"].transform.localRotation = Quaternion.Euler(0, 0, t * 5); p["hoop"].transform.localScale = Vector3.one * (1 + (isLead ? pulse * .04f : 0)); p["split"].color = Color.white.A(s.gone > .02f || !s.alive ? 1 : 0); p["tears"].color = grey.A(gild); p["cracks"].color = Color.white.A(fury * live);
                p["voice.glow"].color = lit.A(M * .8f); p["voice.glow"].transform.localScale = Vector3.one * (.5f + s.mouth * .7f); float blink = s.alive && (t + s.i * .73f) % 3.9f < .11f ? 1 : s.lids; p["lids"].transform.localScale = new Vector3(1, blink, 1);
                p["eyes.glow"].color = Color.Lerp(lit, red, fury * .6f).A((1 - blink) * live * (isLead || s.glow > .2f ? 1 : .7f)); p["aura.glow"].color = s.c.A(live * ((isLead ? .26f + .06f * Sin(t * 5) : .08f) + s.glow * .3f + pulse * .05f) * (night ? .15f : 1) * (1 - h * .8f)); s.plaque.color = Color.Lerp(Color.Lerp(s.c, new Color(.36f, .31f, .33f), s.gone), Color.white, (s.glow * .4f + pulse * .12f) * live);
                s.plaque.transform.localScale = Vector3.one * (1 + (pulse * .1f + s.glow * .25f) * live); float len = s.y - alcY; s.rod.enabled = len > 3 && s.fall < 0; s.rod.transform.position = U.W(s.x, s.y + 44); s.rod.transform.localScale = new Vector3(1, Mathf.Max(.02f, len / 128), 1);
            }
            foreach (var q in pipeGlow) if (q) q.color = Color.Lerp(Palette.Candle, red, fury * .6f).A(Mathf.Clamp01(loud * .16f)); var w = lead; leadLamp.transform.position = w != null ? U.W(w.x, w.y - 110) : U.W(mx, alcY); if (w != null) leadLamp.color = Color.Lerp(w.c, Color.white, .35f); leadLamp.intensity = w == null ? 0 : w.ext * (.7f + w.glow * .6f);
            foreach (var f in fans) { float k = f.max > 0 ? 1 - Mathf.Clamp01(f.life / f.max) : 0; f.r.color = f.life > 0 ? Color.Lerp(f.c, Color.white, .3f).A(.28f + .42f * k) : f.r.color.A(Mathf.Max(0, f.r.color.a - dt * 5)); if (f.by != null && f.life > 0) { var m = Mouth(f.by); f.x = m.x; f.y = m.y; } f.r.transform.position = U.W(f.x, f.y); f.r.transform.localRotation = Quaternion.Euler(0, 0, -f.a * Mathf.Rad2Deg); }
            foreach (var q in glyphs) { q.r.color = q.r.color.A(Mathf.Clamp01(q.life * 1.6f) * .55f); q.r.transform.position = U.W(q.x, q.y); q.r.transform.localRotation = Quaternion.Euler(0, 0, Sin(q.life * 4) * 14); }
            restMat.color = Palette.Bone.A(restA); restMat.transform.position = U.W(restX, G + 2); restMat.transform.localScale = Vector3.one * (1.15f + .1f * restA + pulse * .06f);
            foreach (var s in sounds)
            {
                if (s.live <= 0) continue; float a = Mathf.Clamp01(s.live / .1f), wob = Sin(age * 190); if (s.sheet) { s.sheet.color = Color.Lerp(s.c, Color.white, .35f).A(a); var q = s.sheet.transform.localScale; q.x = (s.w - 8) / 64 * (.92f + .08f * wob); s.sheet.transform.localScale = q; } if (!s.cord) continue;
                var d = new Vector2(s.x2 - s.x1, s.y2 - s.y1); var nrm = new Vector2(-d.y, d.x).normalized; for (int i = 0; i < wp.Length; i++) { float u = i / (wp.Length - 1f), o = Sin(u * PI * 9) * wob * 5 * a; wp[i] = U.W(s.x1 + d.x * u + nrm.x * o, s.y1 + d.y * u + nrm.y * o); } s.cord.SetPositions(wp); s.halo.SetPositions(wp); s.cord.widthMultiplier = .34f; s.halo.widthMultiplier = s.w / 32 * 2.3f; s.cord.startColor = s.cord.endColor = Color.Lerp(s.c, Color.white, .6f).A(a); s.halo.startColor = s.halo.endColor = Color.Lerp(s.c, Color.white, .25f).A(a);
            }
        }

        // ----- arms. Near hand f, far hand k, in the singer's own units; he is drawn facing left
        static float Hang(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
        void Hands(Singer s, float dt, float A, float Lf, float h, float bow, float nap, float M, float breath)
        {
            Vector2 Of(float X, float Y) => (Vector2)s.chestN.localPosition + (Vector2)(s.chestN.localRotation * new Vector3(X / 160, -Y / 160)); Vector2 sf = Of(48, -684), sk = Of(-52, -688), f = new Vector2(-.38f, 3.42f + breath * .03f), k = new Vector2(-.72f, 3.3f + breath * .03f);
            if (s.i == 3) { f = new Vector2(-1.0f - .35f * Mathf.Sin(PI * (tick + clk)), 4.3f + pulse * .5f); k = new Vector2(-.5f, 3.35f); } else if (s.i == 5) { f = new Vector2(-.5f, 3.5f); k = new Vector2(-1.05f, 3.6f); } else if (s.i == 6) { f = new Vector2(1.0f, 3.25f + breath * .06f); k = new Vector2(-1.1f, 3.2f + breath * .06f); } else if (s.i == 1) { f = new Vector2(.6f, 2.75f); k = new Vector2(-1.0f, 3.5f); }
            f += new Vector2(.5f, .45f) * M; k += new Vector2(-.55f, .5f) * M;
            f = Vector2.Lerp(f, new Vector2(1.95f, 5.15f + breath * .08f), A); k = Vector2.Lerp(k, new Vector2(-2.05f, 5.0f + breath * .08f), A); f = Vector2.Lerp(f, new Vector2(1.05f, 6.15f), Lf); k = Vector2.Lerp(k, new Vector2(-.8f, 4.42f), h); f = Vector2.Lerp(f, new Vector2(.35f, 3.35f), h);
            float b = Mathf.Min(1, bow); f = Vector2.Lerp(f, new Vector2(1.75f, 4.7f), b); k = Vector2.Lerp(k, new Vector2(-.15f, 3.0f), b); f = Vector2.Lerp(f, new Vector2(-.1f, 2.95f), nap); k = Vector2.Lerp(k, new Vector2(-.45f, 2.9f), nap);
            var d = new Vector2(Mathf.Cos(s.point) * s.side, -Mathf.Sin(s.point)) * 2.18f; if (d.x < .15f) k = Vector2.Lerp(k, sk + d, s.pt); else f = Vector2.Lerp(f, sf + d, s.pt);
            f = Vector2.Lerp(f, sf + new Vector2(.05f, -2.15f), s.gone); k = Vector2.Lerp(k, sk + new Vector2(-.05f, -2.15f), s.gone); float q = dt > 0 ? U.Damp(s.pt > .1f ? 22 : 13, dt) : 1; s.fh = Vector2.Lerp(s.fh, f, q); s.kh = Vector2.Lerp(s.kh, k, q);
            Reach(s.p["fup"].transform, s.p["ffore"].transform, sf, s.fh, 1, ref s.fb, ref s.ff, dt, s.i > 4); Reach(s.p["kup"].transform, s.p["kfore"].transform, sk, s.kh, -1, ref s.kb, ref s.kf, dt, s.i > 4);
        }
        static void Reach(Transform up, Transform fore, Vector2 s, Vector2 to, int side, ref float bow, ref float flip, float dt, bool cloth)
        {
            const float A = 1.156f, C = 1.094f; var v = to - s; bow += ((v.y > .1f ? -side : side) - bow) * U.Damp(12, dt); float d = Mathf.Clamp(v.magnitude, .3f, A + C - .01f), k = Mathf.Acos(Mathf.Clamp((A * A + d * d - C * C) / (2 * A * d), -1, 1)) * Mathf.Rad2Deg, a = Hang(v) + bow * k; up.localPosition = s; up.localRotation = Quaternion.Euler(0, 0, a); Vector2 e = s + (Vector2)(Quaternion.Euler(0, 0, a) * Vector3.down * A), w = s + v.normalized * d; float fa = Hang(w - e); fore.localPosition = e; fore.localRotation = Quaternion.Euler(0, 0, fa);
            if (cloth) { flip = Mathf.MoveTowards(flip, Mathf.Sin(fa * Mathf.Deg2Rad) * side < 0 ? -1 : 1, dt * 9); fore.localScale = new Vector3(Mathf.Abs(flip) < .15f ? .15f : flip, 1, 1); }   // a hanging sleeve always hangs
        }

        /// A sung note. It stays upright as it flies; a soft one that is sent back goes home to the lead.
        class NoteShot : Shot
        {
            public Func<Vector2?> home; bool turned; readonly float ph = U.Rand(0, 6);
            public NoteShot(Game g, float x, float y, float vx, float vy, Opt o) : base(g, x, y, vx, vy, o) { }
            public override void Step(float dt) { if (friendly && home != null) { if (!turned) { turned = true; life = 2.5f; g.snd.Play("bell"); } var q = home(); if (q != null) { float a = Atan2(q.Value.y - cy, q.Value.x - cx); vx = Cos(a) * 620; vy = Sin(a) * 620; } } base.Step(dt); }
            public override void Render(float a, float dt) { base.Render(a, dt); if (!tr || tr.childCount == 0) return; var q = tr.GetChild(0); q.localRotation = Quaternion.Euler(0, 0, Sin(age * 6 + ph) * 13); q.localScale = Vector3.one * (home != null ? 1.5f + Sin(age * 9) * .08f : 1.45f); }
        }
    }
}
