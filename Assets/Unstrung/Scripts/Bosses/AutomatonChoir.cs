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
            public int i, midi; public bool free, pin, wired; public float hx, ox, oy, tx, ty, rot, rotTo, rate = 6, wireK; public LineRenderer wire; public float x, y, ext, extTo, bow, bowTo, mouth, glow, sway, arms, armsTo, lift, liftTo, hush, hushTo, lids = 1, gone, fall = -1, vy, tip, crack; public bool alive = true; public Color c; public Transform root, headN, chestN; public float pt, ptT, point, turn = 1, side = 1, fb = 1, kb = -1, ff = 1, kf = 1; public Vector2 fh = new Vector2(-.4f, 3.4f), kh = new Vector2(-.6f, 3.3f); public Rig rig; public SpriteRenderer rod, plaque;
            public readonly Dictionary<string, SpriteRenderer> p = new Dictionary<string, SpriteRenderer>();
        }
        enum Kind { Shaft, String, Beam }
        class Sound { public Kind kind; public float x1, y1, x2, y2, w, warn, hold, live, dur; public int midi; public Color c; public Singer by; public Fx.LineWarning aim; public SpriteRenderer sheet; public LineRenderer cord, halo; }
        class Fan { public Singer by; public SpriteRenderer r; public float x, y, a, life, max; public Color c; } class Glyph { public SpriteRenderer r; public float x, y, vx, vy, life; }
        static readonly int[] Scale = { 50, 53, 55, 57, 60, 62, 65 }; static readonly string[] Cols = { "#d27a5a", "#d8a24a", "#b8c45a", "#6fc4a8", "#6aa6e0", "#9a86e0", "#e07ab8" }, Head = { "crest", "maw", "jaw", "face", "tears", "eyes.glow", "lids", "voice.glow", "cracks", "split" }, Chest = { "chest", "neck", "throat" }; static readonly float[] Skull = { 1.1f, 1, 1, 1.06f, 1, 1, 1.14f };
        readonly float mx, G, L0, L1, alcY, leadY, gap, baseSpeed; readonly Singer[] voices = new Singer[7]; readonly List<Sound> sounds = new List<Sound>(); readonly Fan[] fans = new Fan[3]; readonly Glyph[] glyphs = new Glyph[12]; readonly List<SpriteRenderer> hall = new List<SpriteRenderer>(), pipeGlow = new List<SpriteRenderer>(); SpriteRenderer restMat; readonly UnityEngine.Rendering.Universal.Light2D leadLamp, tockLamp; Transform armN; readonly Material cordMat, haloMat;
        Singer lead, pending; int silenced, songs, tick, woke = -1, glyphAt, fanAt; float clk, pulse, tempo = 1, gild, fury, clink, restX, restA, restTo, swing = .5f; bool chosen; readonly Vector3[] wp = new Vector3[24];

        public AutomatonChoir(Game g, Marker m) : base(g, m, new BossCfg { id = "choir", music = "boss_choir", w = 60, h = 128, air = true, noPhysics = true, glints = 160, introTime = 1.7f, staged = true, meet = 5.4f, warn = new Color(1, .9f, .75f) })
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
                foreach (var n in Head) Take(n, s.headN); foreach (var n in Chest) Take(n, s.chestN); Take("back", i == 3 ? null : i > 4 ? s.headN : s.chestN); foreach (var n in new[] { "aura.glow", "hoop", "base", "spindle", "skirt", "kup", "kfore", "fup", "ffore" }) Take(n, null); s.side = s.turn = s.x < mx ? -1 : 1; s.hx = s.x; s.wire = Art.Thread(g.actors, .06f, Art.Actor - 2, new Color(.86f, .84f, .95f)); s.wire.sharedMaterial = Art.TexMat("boss/choir.string"); s.wire.positionCount = 2; s.wire.enabled = false;
            }
            for (int i = 0; i < fans.Length; i++) { fans[i] = new Fan { r = Q("fan", -21, 0, 0, 1, false) }; fans[i].r.color = Color.clear; } for (int i = 0; i < glyphs.Length; i++) { glyphs[i] = new Glyph { r = Q("note", -6, 0, 0, .5f) }; glyphs[i].r.color = Color.clear; } restMat = Q("rest", -7, mx, G); restMat.color = Color.clear;
            cordMat = Art.TexMat("boss/choir.string"); cordMat.mainTexture.wrapMode = TextureWrapMode.Repeat; haloMat = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/choir.band") }; leadLamp = Art.Lamp(g.actors, Color.white, 0, 8); tockLamp = Art.Lamp(g.actors, Palette.Candle, 0, 8, U.W(mx, G - 130)); Follow(1); Jumped(); House(); if (rig == null) return;
            rig.root.GetComponent<SortingGroup>().sortingOrder = -24; armN = Kit.Node("armN", rig.root); foreach (var n in new[] { "arm", "weight", "wlids", "weyes.glow" }) rig[n].SetParent(armN, false); SortingGroup.UpdateAllSortingGroups();
        }
        public override void Gone()
        {
            if (mode == "dormant") g.cam.foe = null; foreach (var s in voices) if (s != null) { Drop(s.root); Drop(s.rod); Drop(s.plaque); } foreach (var s in voices) if (s != null) Drop(s.wire); foreach (var q in falls) Drop(q.r); foreach (var q in pelmets) Drop(q); foreach (var q in risers) Drop(q.r); Drop(shine); foreach (var q in hall) Drop(q); foreach (var q in pipeGlow) Drop(q); foreach (var f in fans) if (f != null) Drop(f.r); foreach (var q in glyphs) if (q != null) Drop(q.r); Drop(restMat); Drop(leadLamp); Drop(tockLamp); foreach (var s in sounds) Hush(s); sounds.Clear(); if (haloMat) Kit.Kill(haloMat);
        }
        static void Drop(Component c) { if (c) Kit.Kill(c.gameObject); } static void Hush(Sound s) { Drop(s.sheet); Drop(s.cord); Drop(s.halo); }

        // ================================================================= the beat
        float Beat => (phase > 2 ? .31f : phase > 1 ? .355f : .41f) * tempo; float B => Beat / speedMul; float Until(int n) => (n - clk) * B;   // real seconds to the n-th tick from now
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
            if (LeadBox() == null) return; int was = phase; base.Hurt(dmg * 1.15f, dir, src);   // tin is thin
             if (mode != "fight") return; int n = Mathf.Min(6, Mathf.FloorToInt((1 - hp / maxHp) * 7.7f)); if (silenced >= n) return; while (silenced < n) { silenced++; Silence(lead); }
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
        IEnumerator Regroup(bool key) { yield return key ? .5f : .8f; if (key) yield return KeyChange(phase); if (silenced >= 6 && !alone) { alone = true; yield return Alone(); yield break; } if (pending != null && pending.alive) SetLead(pending); pending = null; yield return .35f; if (phase >= 2) Figure(); LeadTo(Elsewhere()); yield return .55f; } bool alone;
        void SetLead(Singer s) { if (lead != null) lead.extTo = 0; lead = s; songs = 0; if (s != null) { s.extTo = 1; s.bowTo = 0; Sfx("bell", .8f); Sfx("lever", .6f); } }
        protected override void OnInterrupt() { tempo = 1; Unsung(); tele = 0; foreach (var s in voices) { s.bowTo = s.armsTo = s.liftTo = s.hushTo = 0; s.pin = false; if (s != lead) Home(s); } wheelAt = -9; hittable = mode == "fight"; if (lead != null && lead.free) LeadTo(lead.x); }
        protected override void OnPhase(int n) { speedMul = baseSpeed * (1 + .06f * (n - 1)); Interrupt(KeyChange(n)); } bool keyed2, keyed3;
        IEnumerator KeyChange(int n)
        {   // every voice left climbs into the new key; the masks weep gold, then crack
            hittable = false; AllHome(); if (n == 2 && !keyed2) { keyed2 = true; Mood("#c8b8ff", .74f, .8f); Rise(); Theme("boss_choir_2"); } if (n == 3 && !keyed3) { keyed3 = true; keyed2 = true; Mood("#ff9c90", .56f, .8f); foreach (var r in risers) if (r.k < 0) r.k = 0; } Sfx("bossRoar", .9f); Shake(5, .6f); g.cam.Punch(1); foreach (var s in Living()) { s.glow = s.mouth = s.armsTo = 1; Tone(s.midi + 12 + (n - 1) * 2, .9f); Note(s); fx.Spark(s.x, s.y - 50, 6, s.c, 260); yield return .12f; }
            Sfx("phase"); if (n == 3) { Sfx("bell", 1.2f, .6f); Shake(7, .5f); fx.Ring(mx, G - 140, 10, 300, .8f, Palette.Candle); fx.Spark(mx, G - 140, 20, Palette.Candle, 420); } yield return .8f; foreach (var s in voices) s.armsTo = 0; hittable = true;
        }
        protected override IEnumerator Staggered() { stunned = true; Sfx("bossHit"); if (lead != null) { lead.bowTo = 1.6f; lead.hushTo = 1; } yield return 1.6f; stunned = false; if (lead != null) lead.bowTo = lead.hushTo = 0; yield return .3f; }
        protected override void OnDeath() { Unsung(true); foreach (var s in voices) { if (s.alive) { Break(s, 14); } s.extTo = s.ext; s.armsTo = s.hushTo = 0; } foreach (int m in new[] { 50, 57, 62, 65 }) Tone(m, .8f, m == 50 ? "bell" : "glint"); g.cam.focus = new Vector2(bead.cx, G - 190); foreach (var s in voices) { s.hx = s.x; s.ox = s.oy = 0; s.free = s.pin = s.wired = false; s.rotTo = 0; } }
        protected override void OnFinish() { g.cam.focus = null; foreach (var s in voices) { s.rig.Scatter(g, s.x, s.y, s.i < 3 ? -.6f : .6f); s.root.gameObject.SetActive(false); s.plaque.enabled = s.rod.enabled = false; } foreach (var q in hall) { fx.Scrap(q, 0); q.enabled = false; } Sfx("explode", 1.2f, .7f); fx.Dust(mx, G, 24, look.dust, 420); foreach (var q in falls) { fx.Fluff(q.r.transform.position.x * 32, G - 240, 4, Palette.Css("#4d2560"), 200); q.r.enabled = false; } foreach (var q in pelmets) q.enabled = false; foreach (var q in risers) { if (q.r.enabled) fx.Dust(q.tx * 32 + 80, G, 14, look.dust, 260); q.r.enabled = false; } }

        // ================================================================= every step
        public override void Step(float dt)
        {
            bool sleeping = mode == "dormant"; base.Step(dt); if (dead) return; if (sleeping || mode == "dying" || mode == "intro") Animate(dt); if (sleeping && mode == "dormant") g.cam.foe = Abs(bead.cx - mx) < 760 ? new Vector2(mx, G - 330) : (Vector2?)null;   // look at the curtain
            if (mode is "intro" or "fight") g.cam.foe = new Vector2(lead != null ? lead.x : mx, G - 380);
        }
        protected override void Think(float dt) => Animate(dt);
        void Follow(float k) { var s = lead ?? pending; float X = s != null ? s.x : mx, Y = s != null ? s.y : alcY; x = Lerp(x, X - 30, k); y = Lerp(y, Y - 130, k); }
        void Animate(float dt)
        {
            HouseStep(dt); bool fight = mode == "fight"; if (fight || mode == "intro" && Revealed && curtTo > 0) { clk += dt / B; while (clk >= 1) { clk--; tick++; pulse = 1; if (fight) g.snd.Play("tick", .5f, tick % 4 == 0 ? .8f : 1, 0); } } pulse = Max(0, pulse - dt * 4); gild = To(gild, phase > 1 ? 1 : 0, 2, dt); fury = To(fury, phase > 2 ? 1 : 0, 2, dt); clink -= dt; restA = To(restA, restTo, 9, dt); Follow(.12f);
            foreach (var s in voices)
            {
                s.ext = To(s.ext, s.extTo, 4, dt); s.bow = To(s.bow, s.bowTo, 5, dt); s.mouth = Max(0, s.mouth - dt * 2.2f); s.glow = Max(0, s.glow - dt * 1.8f); s.arms = To(s.arms, s.armsTo, 10, dt); s.lift = To(s.lift, s.liftTo, 14, dt); s.hush = To(s.hush, s.hushTo, 9, dt); s.gone = To(s.gone, s.alive ? 0 : 1, 4, dt); s.crack = Max(0, s.crack - dt * 1.5f); bool awake = mode != "dormant" && (mode != "intro" || s.i <= woke); s.lids = To(s.lids, !awake || s.hushTo > .5f ? 1 : 0, 12, dt);
                if (mode == "dying") { if (dieT > .25f + s.i * .17f && s.fall < 0) { s.fall = 0; Sfx("clink", .8f, .7f); } if (s.fall >= 0) { float floor = G - 74 - 14 * s.ext; if (s.y < floor) { s.vy += 1500 * dt; s.y = Min(floor, s.y + s.vy * dt); if (s.y >= floor) { Sfx("bonkWall", .8f, .8f); Shake(3, .1f); fx.Dust(s.x, G, 6, look.dust, 220); } } s.rotTo = 0; s.rot = To(s.rot, 0, 6, dt); s.tip = To(s.tip, s.turn > 0 ? -78 : 78, 5, dt); } }
                else { float k = s.ext < .5f ? 2 * s.ext * s.ext : 1 - 2 * (1 - s.ext) * (1 - s.ext); s.y = Lerp(alcY, Min(leadY + s.bow * 50, G - 64), k); float ez = s.pin ? 1 : 1 - Mathf.Exp(-s.rate * dt); s.ox += ((s.free ? s.tx - s.hx : 0) - s.ox) * ez; s.oy += ((s.free ? s.ty + (s == lead && !s.pin ? Min(1, s.bow) * 26 : 0) - s.y : 0) - s.oy) * ez; s.rot = Mathf.LerpAngle(s.rot, s.rotTo, s.pin ? 1 : 1 - Mathf.Exp(-8 * dt)); s.x = s.hx + s.ox; s.y += s.oy; if (s.free && !s.pin && s.wired) s.y += Sin(age * 2.1f + s.i) * .5f; }   // the kneel stops with its stand on the floor if (!s.alive && Rnd() < .03f) fx.Dust(s.x + Rand(-10, 10), s.y - 60, 1, Palette.Ink.To(Palette.Steel, .3f), 50, -1.57f, .5f, .7f, .8f);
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
        IEnumerator Rest(int n) { var s = lead; if (s != null && s.alive) { s.bowTo = 1; s.armsTo = 0; } if (phase >= 2) Hum(); yield return Beats(n + (alone ? 4 : phase >= 3 ? 2 : 1)); if (s != null) s.bowTo = 0; }

        protected override IEnumerable<Attack> Attacks()
        {
            int n = Living().Count; bool turn = lead == null || !lead.alive || songs >= 3 && n > 1, solo = alone && n <= 1; Attack N(string n, Func<IEnumerator> fn, float w, int from = 1) => new Attack(n, () => { songs++; return fn(); }, turn || phase < from ? 0 : w);
            yield return N("wheel", Wheel, n >= 4 ? 3.4f : 0); yield return N("tower", Tower, n >= 3 ? 2.8f : 0); yield return N("crossing", Crossing, solo ? 3 : 0); yield return N("chase", Chase, solo ? 2.6f : n < 3 ? 1 : 0); yield return N("aria", Aria, solo ? 2 : 1.8f); yield return N("staff", StaffSong, solo ? 1 : 1.6f); yield return N("tutti", Tutti, n >= 3 ? 1.6f : 0); yield return N("chord", Chord, solo ? 1.2f : 2.4f); yield return N("round", Round, 1.8f, 2); yield return N("response", Response, 1.8f, 2); yield return N("hymn", Hymn, solo ? 0 : 1.6f, 3); yield return new Attack("newlead", NewLead, turn ? 1 : 0);
        }
        IEnumerator NewLead()
        {
            var l = Living(); l.Remove(lead); songs = 0; if (l.Count == 0) { yield return .2f; yield break; } if (lead != null) Home(lead); var s = pending != null && pending.alive && pending != lead ? pending : l[UnityEngine.Random.Range(0, l.Count)]; pending = null; if (lead != null) lead.extTo = 0; lead = null; yield return .45f; s.glow = 1; Sing(s); yield return .25f; SetLead(s); yield return .3f; if (phase >= 2) Figure(); LeadTo(Elsewhere()); yield return .4f;
        }

        // ================================================================= 1. Aria: rings of notes with a hole. The lace fan shows it a beat ahead; it turns note by note
        IEnumerator Aria()
        {
            var s = lead; if (s == null) { yield return .3f; yield break; } int ph = phase; float turn = Pick(-1, 1) * (.42f + .08f * ph); yield return ToBeat(); var m = Mouth(s); float a = Atan2(bead.cy - m.y, bead.cx - m.x); int notes = ph > 1 ? 5 : 4; s.armsTo = .6f; if (ph >= 2) Figure(); int way = s.x < mx ? 1 : -1;
            for (int i = 0; i < notes; i++) { float t = Max(.36f, B); s.glow = 1; s.liftTo = 1; tele = .3f; ShowGap(s, a, B); yield return ToBeat(); if (!s.alive || lead != s) yield break; s.liftTo = 0; Sing(s); GapRing(s, a, Slots, 175); a += turn; if (s.x + way * 200 > L1 - 90 || s.x + way * 200 < L0 + 90) way = -way; LeadTo(s.x + way * 200, i % 2 == 0 ? 120 : 44, 9); }
            if (ph > 2) { float half = Beat * .5f; ShowGap(s, a, B); ShowGap(s, a + turn, B * 1.5f); s.glow = s.liftTo = 1; yield return Beat; for (int i = 0; i < 2; i++) { if (!s.alive || lead != s) yield break; Sing(s); GapRing(s, a + turn * i, Slots, 175); if (i == 0) yield return half; } s.liftTo = 0; }   // two quick ones to finish
            Near(); yield return Rest(4);
        }

        // ================================================================= 2. Sight-Reading: strings light by pitch. The low one skims the floor: jump. The others only catch you if you do
        IEnumerator StaffSong()
        {
            var l = Living(); int len = 5 + phase, prev = -1; int Line(Singer v) => Mathf.Min(4, v.i * 5 / 7); yield return ToBeat();
            for (int i = 0; i < len; i++)
            {
                if (i != 3) { var v = l[UnityEngine.Random.Range(0, l.Count)]; if (i % 3 == 2) v = l[0]; int k = Line(v); if (i % 3 == 0) LeadTo(Elsewhere(), i == 0 ? 60 : 46, 4); if (k == prev) { v = l[UnityEngine.Random.Range(0, l.Count)]; k = Line(v); } if (i % 3 == 2) k = 0; prev = k; Sing(v, .8f, false); Lift(v); float t = Until(2); Staff(k, t, v, v.midi); if (phase > 1 && k == 0 && Rnd() < .6f) Staff(3, t, v, v.midi + 12); } yield return ToBeat();
            }
            yield return Beats(1); foreach (var v in voices) v.liftTo = 0; yield return Rest(2);
        }
        void Lift(Singer v) { foreach (var q in voices) q.liftTo = q == v ? 1 : 0; }

        // ================================================================= 3. Tutti: every voice but one. Stand under the silent one, and follow the rest along the gallery. A skip of two lanes gets a beat more
        IEnumerator Tutti()
        {
            int ph = phase, chords = ph > 1 ? 5 : 4, r = 0; foreach (var s in voices) if (Abs(s.hx - bead.cx) < Abs(voices[r].hx - bead.cx)) r = s.i; int dir = r < 3 ? 1 : -1; foreach (var s in voices) if (s != lead) Home(s); LeadTo(Elsewhere(), 300, 4); yield return ToBeat();
            for (int c = 0; c < chords; c++)
            {
                int st = 1; if (c > 0) { st = ph > 1 && Rnd() < .35f ? 2 : 1; if (r + dir * st < 0 || r + dir * st > 6) dir = -dir; r = Mathf.Clamp(r + dir * st, 0, 6); } float t = (ph > 2 ? Until(1) + B * .5f : Until(2)) + (st > 1 ? B : 0); restX = Lane(r).x; restTo = 1;
                foreach (var s in voices) { bool rest = s.i == r; s.hushTo = rest ? 1 : 0; s.armsTo = s.liftTo = rest || !s.alive ? 0 : 1; if (rest || !s.alive) continue; var q = Lane(s.i); Shaft(q.x, q.y, t, s.c); } if (voices[r].alive) voices[r].glow = .5f;
                yield return t * speedMul; foreach (var s in voices) if (s.alive && s.i != r) { Sing(s, 1, false); s.liftTo = 0; } Tone(50 + (ph - 1) * 2, .8f, "bell"); Tone(57 + (ph - 1) * 2, .7f); Shake(3, .12f); yield return .1f;
            }
            restTo = 0; foreach (var s in voices) s.hushTo = s.armsTo = 0; if (lead != null) Near(); yield return Rest(4);
        }
        /// x: the middle of a voice's lane, y: how wide it is. The posts stand on its edges.
        Vector2 Lane(int i) { float a = i == 0 ? L0 : voices[i].hx - gap / 2, z = i == 6 ? L1 : voices[i].hx + gap / 2; return new Vector2((a + z) / 2, z - a); }

        // ================================================================= 4. Chord: three voices sight along lines at Bead for two beats, hold, and sing on the fourth
        IEnumerator Chord()
        {
            var used = new List<Singer>(); yield return ToBeat();
            for (int k = 0; k < 2; k++)
            {
                var l = Living(); l.RemoveAll(used.Contains); while (l.Count > 3) l.RemoveAt(UnityEngine.Random.Range(0, l.Count)); if (l.Count == 0) { used.Clear(); l = Living(); } used.AddRange(l); Scatter(k); yield return Beats(2); float t = Until(4), hold = t - Until(2);
                foreach (var s in l) { Sing(s, 1, false); s.armsTo = s.liftTo = 1; var q = new Sound { kind = Kind.Beam, by = s, w = 26, warn = t, hold = hold, dur = .4f, c = s.c }; Aim(q); q.aim = WarnLine(q.x1, q.y1, q.x2, q.y2, 26, t * speedMul, s.c); sounds.Add(q); }
                Sfx("warn"); yield return Beats(2); foreach (var s in l) s.glow = 1; Tone(62, .8f, "bell"); yield return Beats(2); foreach (var s in l) { Sing(s); s.liftTo = s.armsTo = 0; }
            }
            if (lead != null) Near(); yield return Beats(1); yield return Rest(3);
        }
        /// Every voice to another corner of the house, some of them on their sides.
        void Scatter(int k)
        {
            var at = new List<Vector3> { new Vector3(L0 + 62, G - 230, -34), new Vector3(L1 - 62, G - 230, 34), new Vector3(mx - 330, G - 330, 0), new Vector3(mx + 330, G - 330, 0), new Vector3(L0 + 62, G - 60, 0), new Vector3(L1 - 62, G - 60, 0), new Vector3(mx, G - 350, 0) }; for (int i = at.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (at[i], at[j]) = (at[j], at[i]); }
            int q = 0; foreach (var s in Living()) { var v = at[q++ % at.Count]; Go(s, v.x, v.y, v.z, 7); } Sfx("whip", .8f);
        }

        // ================================================================= 5. Round (phase 2): soft notes, handed from voice to voice. Bonk one and it flies home to the lead
        IEnumerator Round()
        {
            var l = Living(); if (bead.cx > mx) l.Reverse(); if (phase > 2) for (int i = l.Count - 2; i >= 0; i--) l.Add(l[i]); Figure(); LeadTo(Elsewhere(), 46, 4); yield return ToBeat();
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
            var s = lead; if (s == null) { yield return .3f; yield break; } int n = phase > 2 ? 4 : 3; var rhythm = Pick(new[] { 1, 1, 1, 1f }, new[] { 1, .5f, .5f, 1 }, new[] { .5f, .5f, 1, 1 }); Figure(); LeadTo(Elsewhere(), 130, 4); yield return ToBeat(); s.armsTo = 1;
            for (int i = 0; i < n; i++) { float X = Clamp(bead.cx, L0 + 50, L1 - 50); Sing(s); s.liftTo = i % 2; Shaft(X, 96, (n + 2) * B, s.c, .3f); { var m = Mouth(s); Point(s, Atan2(G - m.y, X - m.x), .3f); } fx.Ring(X, G - 6, 6, 50, .4f, s.c); if (rhythm[i] == 1) yield return ToBeat(); else yield return rhythm[i] * Beat; }
            s.armsTo = s.liftTo = 0; yield return Beats(2); for (int i = 0; i < n; i++) { foreach (var v in Living()) if (Rnd() < .5f) { Sing(v, .8f, false); v.armsTo = 1; } if (rhythm[i] == 1) yield return ToBeat(); else yield return rhythm[i] * Beat; } foreach (var v in voices) v.armsTo = 0; Near(); yield return Rest(4);
        }

        // ================================================================= 7. Hymn (phase 3): the metronome drives them faster, low and high by turns. Then everything holds, and the lead kneels
        IEnumerator Hymn()
        {
            var s = lead; if (s == null) { yield return .3f; yield break; } var l = Living(); Sfx("bell", 1.2f, .6f); Shake(4, .4f); tempo = 1.25f; Figure(); LeadTo(Elsewhere(), 46, 4); yield return ToBeat(); const int len = 12;
            for (int i = 0; i < len; i++)
            {
                tempo = Lerp(1.25f, .72f, i / (len - 1f)); bool low = i % 2 == 0; var v = low ? l[0] : l[l.Count - 1]; if (i < len - 2) Staff(low ? 0 : i % 4 == 1 ? 3 : 2, Until(2), v, v.midi, .2f); Lift(v); var m = Mouth(s); if (i % 4 == 1) ShowGap(s, fansAim = Atan2(bead.cy - m.y, bead.cx - m.x), Max(.36f, Until(1)));
                if (i % 4 == 2) { Sing(s); GapRing(s, fansAim, 20, 160); } else Sing(v, .7f, false); yield return ToBeat(); if (!s.alive || lead != s) { tempo = 1; yield break; } if (i % 4 == 3) LeadTo(Elsewhere(), 46, 4);
            }
            tempo = 1; Lift(null); s.bowTo = 1.6f; s.glow = 1; foreach (var v in Living()) { v.mouth = v.glow = 1; if (v != s) v.armsTo = 1; } foreach (int k in new[] { 54, 61, 66, 69 }) Tone(k, .8f, k == 54 ? "bell" : "glint"); yield return 1.8f; var w = Mouth(s); WarnCircle(w.x, w.y, 70, .6f, s.c); tele = .6f; yield return .6f;
            if (s.alive && lead == s) { Sfx("bell"); Shake(5, .3f); Sing(s); for (int k = 0; k < 18; k++) { float a = -PI / 2 + k * TAU / 18; if (Sin(a) <= .85f) Ring(s, a, 200, 4); } } s.bowTo = 0; foreach (var v in voices) v.armsTo = 0; yield return .8f;
        }
        float fansAim;

        // ================================================================= off the gallery: anywhere in the air, on a wire
        static float High(Singer s) => 172 * Size(s);
        /// Sends a voice through the air: where its feet go, and how far it leans (degrees, counter-clockwise).
        void Go(Singer s, float X, float feetY, float rot = 0, float rate = 6, bool wire = true) { s.free = true; s.tx = X; s.ty = feetY - 44; s.rotTo = rot; s.rate = rate; s.pin = false; s.wired = wire; }
        void Pin(Singer s, float X, float feetY, float rot) { s.free = s.pin = true; s.tx = X; s.ty = feetY - 44; s.rotTo = rot; s.wired = false; }
        void Home(Singer s) { s.free = s.pin = s.wired = false; s.rotTo = 0; } void AllHome() { foreach (var s in voices) Home(s); }
        /// The lead takes another place on the stage, never the one it has.
        void LeadTo(float X, float up = 46, float rate = 5) { if (lead != null) Go(lead, Clamp(X, L0 + 70, L1 - 70), G - up, 0, rate); } /// Down beside Bead, within a jump: the chance to hit it.
        void Near() { if (lead == null) return; float d = lead.x < bead.cx ? -1 : 1; if (bead.cx + d * 125 < L0 + 80 || bead.cx + d * 125 > L1 - 80) d = -d; LeadTo(bead.cx + d * 125, 40, 7); } float Elsewhere() { float X = lead != null ? lead.x : mx; float a = Rand(L0 + 120, L1 - 120); for (int i = 0; i < 8 && (Abs(a - X) < 420 || Abs(a - bead.cx) < 150); i++) a = Rand(L0 + 120, L1 - 120); return a; }
        /// The others hang in a figure over the stage, another for every song.
        void Figure()
        {
            var l = Living(); l.Remove(lead); int n = l.Count; if (n == 0) return; int kind = figure = (figure + 1 + (int)(Rnd() * 2)) % 4; float c = mx + (kind == 3 ? 0 : (lead != null && lead.x < mx ? 1 : -1) * 150); l.Sort((a, b) => a.x.CompareTo(b.x));
            for (int i = 0; i < n; i++) { float u = n == 1 ? 0 : i / (n - 1f) * 2 - 1; switch (kind) { case 0: Go(l[i], c + u * 430, G - 290 - 90 * (1 - u * u), u * -14); break; case 1: Go(l[i], c + u * 400, G - 270 - 110 * Abs(u), u * 10); break; case 2: Go(l[i], c + u * 120 * (1 + n * .2f), G - 250 - (i % 2) * 128, 0); break; default: Go(l[i], i % 2 == 0 ? L0 + 90 : L1 - 90, G - 175 - i / 2 * 118, i % 2 == 0 ? 6 : -6); break; } }
        }
        /// While the lead rests, another voice sings one shaft where Bead stands: step out of it and carry on hitting.
        void Hum() { var l = Living(); if (l.Count > 1) l.Remove(lead); if (l.Count == 0) return; var v = l[UnityEngine.Random.Range(0, l.Count)]; g.After(.8f / speedMul, () => { if (mode == "fight" && v.alive) { Sing(v, 1); Shaft(Clamp(bead.cx, L0 + 50, L1 - 50), 84, .75f / speedMul, v.c, .2f); } }); }
        int figure; bool Solo => woke >= 6 && silenced >= 6;

        // ================================================================= 8. The Wheel: feet to the rim, heads to the hub. It rolls along the stage and a foot comes down on every beat: stand between the marks and let it go over
        IEnumerator Wheel()
        {
            var l = Living(); int n = l.Count; if (n < 4 || lead == null) { yield return .2f; yield break; } float R = Max(188, n * 170 / TAU), S = TAU * R / n; int bpt = S / Beat > 480 ? 2 : 1; int dir = bead.cx > mx ? -1 : 1; Sfx("bell", .9f, .8f); yield return ToBeat(); int passes = phase >= 3 ? 2 : 1; float C0 = dir > 0 ? L0 + R - 30 : L1 - R + 30;
            for (int p = 0; p < passes; p++)
            {
                float t0 = tick + (p == 0 ? 4 : 3), endD = L1 - L0 - 2 * R + 60; int last = Mathf.FloorToInt(endD / S), marked = 0; foreach (var s in l) { s.armsTo = .8f; s.glow = 1; } float lift = p == 0 ? 0 : 0;
                while (true)
                {
                    float el = tick + clk - t0, d = Max(0, el) / bpt * S; if (d >= last * S) { d = last * S; } float X = C0 + dir * d, ph = d / R;
                    while (marked <= last && (marked * bpt - el) * Beat <= Max(1.05f, 3 * Beat)) { float rem = Max(.35f, (marked * bpt - el) * Beat); float mxx = C0 + dir * marked * S; Warn(mxx - 30, G - 150, 60, 150, rem, l[marked % n].c); marked++; }
                    for (int i = 0; i < n; i++) { float a = dir * (i * S / R - ph), fx_ = X + R * Sin(a), fy = G - 6 - R + R * Cos(a); if (el < 0 && p == 0) Go(l[i], fx_, fy, a * Mathf.Rad2Deg, 7, false); else Pin(l[i], fx_, fy, a * Mathf.Rad2Deg); if (el >= 0 && fy > G - 120) hits.Add(new Box(fx_ - 21, fy - 128, 42, 128)); }
                    int now = el < 0 ? -1 : (int)(el / bpt); if (now != wheelAt) { wheelAt = now; if (now >= 0 && now <= last) { var s = l[now % n]; Sing(s, 1); Sfx("bonkWall", .7f, .7f); Shake(4, .15f); fx.Dust(C0 + dir * now * S, G, 7, look.dust, 230); } }
                    if (el / bpt >= last + .4f) break; yield return null;
                }
                C0 += dir * last * S; dir = -dir;
            }
            wheelAt = -9; foreach (var s in l) { if (s.pin) { s.pin = false; } s.armsTo = 0; if (s != lead) Home(s); } Near(); Sfx("clink", 1, .7f); yield return Rest(4);
        }
        int wheelAt = -9;

        // ================================================================= 9. The Tower: up on each other's shoulders, a sway, and down it comes. The lead is at the bottom
        IEnumerator Tower()
        {
            if (lead == null) { yield return .2f; yield break; } var l = Living(); l.Remove(lead); l.Sort((a, b) => Abs(a.x - bead.cx).CompareTo(Abs(b.x - bead.cx))); while (l.Count > 3) l.RemoveAt(l.Count - 1); l.Insert(0, lead); int n = l.Count, times = phase >= 2 ? 2 : 1;
            for (int q = 0; q < times; q++)
            {
                int dir = bead.cx < mx ? -1 : 1; float P = Clamp(bead.cx - dir * 300, L0 + 80, L1 - 80); if (Abs(P - bead.cx) < 130) { dir = -dir; P = Clamp(bead.cx - dir * 300, L0 + 80, L1 - 80); } var up = new float[n + 1]; for (int i = 0; i < n; i++) up[i + 1] = up[i] + High(l[i]) * (i == 0 ? .86f : .84f);
                yield return ToBeat(); foreach (var s in l) if (q > 0 && s != lead) Go(s, P - dir * 160, G - 260, 0, 7); for (int i = 0; i < n; i++) { Go(l[i], P, G - 8 - up[i], (i % 2 == 0 ? 3 : -3), 9, i > 0); Sing(l[i], 1); l[i].armsTo = 1; Sfx("clink", .5f, .9f + i * .12f); if (q > 0 && i % 2 == 0) continue; yield return ToBeat(); }
                float len = up[n] + 30, T = Max(.85f, 2 * Beat); foreach (var s in l) s.glow = 1; Warn(dir > 0 ? P - 40 : P - len, G - 78, len + 40, 78, T + .24f, lead.c); Sfx("hang", 1, .6f); Sfx("warn", .8f);
                for (float t = 0; t < T; t += speedMul / 60) { float a = -5 * Sin(t / T * PI) + Sin(t * 14) * .8f; Lean(l, up, P, dir, a); yield return null; }
                for (float t = 0; t < .24f; t += speedMul / 60) { float k = t / .24f; Lean(l, up, P, dir, 90 * k * k); yield return null; } Lean(l, up, P, dir, 88);
                { float x0 = Max(L0, dir > 0 ? P - 40 : P - len), x1 = Min(L1, dir > 0 ? P + len : P + 40); Zone(x0, G - 76, x1 - x0, 76, .12f); } Sfx("slam"); Sfx("clink", 1.2f, .5f); Shake(10, .4f); g.cam.Kick(0, 6); for (int i = 0; i < n; i++) { float X = P + dir * (up[i] + 60); fx.Dust(X, G, 8, look.dust, 260); fx.Spark(X, G - 20, 5, l[i].c, 260); l[i].armsTo = 0; l[i].mouth = 1; Note(l[i]); } foreach (int m in new[] { 50, 53, 56, 59 }) Tone(m, .6f, "bell");
                for (int i = 0; i < (phase >= 2 ? 5 : 3); i++) { float vx = (i - (phase >= 2 ? 2 : 1)) * 95 + Rand(-20, 20); Fire(P + dir * len * .5f, G - 70, vx, -560 - Rand(0, 90), new Opt { art = "boss/choir.note", tint = l[i % n].c, r = 9, life = 3, gravity = 900 }); } lead.hushTo = 1; yield return q < times - 1 ? 2.2f * Beat : .5f; lead.hushTo = 0;
            }
            foreach (var s in l) { s.pin = false; if (s != lead) Home(s); } yield return .25f; Near(); yield return Rest(3);
        }
        void Lean(List<Singer> l, float[] up, float P, int dir, float a) { float r = a * Mathf.Deg2Rad; for (int i = 0; i < l.Count; i++) { float sg = 1 + i * .012f * Mathf.Abs(a) / 90; Pin(l[i], P + dir * up[i] * Sin(r) * sg, G - 8 - up[i] * Cos(r) - (a > 60 ? 12 * (a - 60) / 30 : 0), -dir * a); } }

        // ================================================================= the last voice, alone
        /// It crosses the stage and every half beat a shaft falls under it. One is left out, and a mat shows where.
        IEnumerator Crossing()
        {
            var s = lead; if (s == null) { yield return .2f; yield break; } int dir = s.x < mx ? 1 : -1; Go(s, dir > 0 ? L0 + 60 : L1 - 60, G - 250, 0, 6); yield return Beats(2);
            for (int p = 0; p < 2; p++)
            {
                const int n = 12; float W = (L1 - L0) / n; int me = Mathf.Clamp((int)((bead.cx - L0) / W), 1, n - 2), hole = Mathf.Clamp(me + Pick(-2, -1, 1, 2), 1, n - 2); restX = L0 + (hole + .5f) * W; restTo = 1; float step = Beat * .5f, lead_ = Max(.6f, Beat * 1.6f); s.armsTo = 1; int laid = 0; for (float t = 0; t < n * step + lead_; t += speedMul / 60)
                { while (laid < n && t >= laid * step) { int k = dir > 0 ? laid : n - 1 - laid; if (k != hole) Shaft(L0 + (k + .5f) * W, W, lead_ / speedMul, s.c, .22f); laid++; } float u = Mathf.Clamp01((t - lead_) / (n * step)); Go(s, dir > 0 ? Lerp(L0 + 60, L1 - 60, u) : Lerp(L1 - 60, L0 + 60, u), G - 250 - Sin(u * PI) * 50, -dir * 13, 12); if (Rnd() < .1f) Note(s); s.mouth = Max(s.mouth, u > 0 && u < 1 ? .7f : 0); yield return null; }
                dir = -dir; restTo = 0;
            }
            Near(); s.armsTo = 0; yield return Rest(4);
        }
        /// The light looks for Bead: keep running.
        IEnumerator Chase()
        {
            var s = lead; if (s == null) { yield return .2f; yield break; } Go(s, mx, G - 270, 0, 5); s.armsTo = 1; yield return Beats(2); for (int i = 0; i < 7; i++) { Sing(s, 1); Shaft(Clamp(bead.cx + bead.m.vx * .12f, L0 + 50, L1 - 50), 104, .56f / speedMul, s.c, .2f); Go(s, Clamp(bead.cx, L0 + 200, L1 - 200), G - 270 + Sin(i * 1.3f) * 30, 0, 3); yield return Beat * .62f; } s.armsTo = 0; Near(); yield return Rest(4);
        }
        /// The curtain comes together behind the last voice.
        IEnumerator Alone()
        {
            AllHome(); hittable = false; Sfx("rustle", 1.4f, .6f); curtTo = 0; g.snd.Play("bell", .8f, .5f, 0); Mood("#8a7cd0", .24f, 1); yield return 1.1f; if (pending != null && pending.alive) { lead = null; SetLead(pending); } pending = null; if (lead == null) { var l = Living(); if (l.Count > 0) SetLead(l[0]); } if (lead == null) yield break; Go(lead, mx, G - 46, 0, 3); lead.glow = 1; yield return .9f; Theme("boss_choir_3"); Sing(lead); Tone(lead.midi, 1, "bell"); lead.armsTo = 1; Shake(4, .5f); fx.Ring(lead.x, G - 120, 20, 320, .9f, lead.c); hittable = true; yield return .7f; lead.armsTo = 0;
        }

        // ================================================================= the house
        class Fall { public SpriteRenderer r; public float x, w; public int i; } readonly List<Fall> falls = new List<Fall>(); readonly List<SpriteRenderer> pelmets = new List<SpriteRenderer>(); class Riser { public SpriteRenderer r; public int tx; public float k = -1; } readonly List<Riser> risers = new List<Riser>(); SpriteRenderer shine; float curt, curtTo, curtRate = 1.6f, walker, holdBeat; bool heldArm; int taps; float shade;
        void House()
        {
            const float sc = 1.22f; int n = Mathf.CeilToInt((L1 - L0) / (3.2f * sc * 32)); float w_ = (L1 - L0) / n; for (int i = 0; i < n; i++) falls.Add(new Fall { i = i, x = L0 + (i + .5f) * w_, w = w_ / (3.2f * 32), r = Art.Put(g.actors, "boss/choir.curtain", Art.Actor + 1, U.W(L0 + (i + .5f) * w_, G - 506), sc) });
            int m = Mathf.CeilToInt((L1 - L0) / (4.12f * 32)); for (int i = 0; i < m; i++) { float pw = (L1 - L0) / m; var q = Art.Put(g.actors, "boss/choir.pelmet", Art.Actor + 1, U.W(L0 + (i + .5f) * pw, G - 508), 1); q.transform.localScale = new Vector3(pw / (4.12f * 32), 1.05f, 1); q.color = new Color(.86f, .82f, .92f); pelmets.Add(q); }
            foreach (int tx in new[] { 15, 34 }) { var r = Art.Put(g.actors, "boss/choir.organ", -23, U.W(tx * 32 + 80, G), .96f); r.enabled = false; risers.Add(new Riser { r = r, tx = tx }); } shine = Art.Put(g.actors, "fx/soft", Art.Actor + 2, default, 11, 0, false); shine.color = Color.clear;
        }
        void HouseStep(float dt)
        {
            curt = Mathf.MoveTowards(curt, curtTo, dt * curtRate); float e = curt * curt * (3 - 2 * curt); bool front = mode is "dormant" || mode == "intro" && curt < 1; int half = falls.Count / 2; foreach (var q in falls)
            {
                bool left = q.i < half; int j = left ? q.i : falls.Count - 1 - q.i; float gx = left ? L0 - 8 + (j + .5f) * 17 : L1 + 8 - (j + .5f) * 17, X = Lerp(q.x, gx, e), near = Mathf.Exp(-(q.x - walker) * (q.x - walker) / 9000) * (mode == "dormant" ? 1 : 0), sway = Sin(age * 1.1f + q.i * .8f) * .006f + near * .05f + (curt > 0 && curt < 1 ? Sin(age * 9 + q.i) * .03f : 0); q.r.transform.position = U.W(X, G - 506); q.r.transform.localScale = new Vector3(q.w * Lerp(1 + near * .05f, .4f, e) * 1.02f, 1.22f * (1 + sway * .3f), 1); q.r.transform.localRotation = Quaternion.Euler(0, 0, sway * 40 * (left ? 1 : -1)); q.r.sortingOrder = front ? Art.Actor + 1 : -22; q.r.color = Color.Lerp(new Color(.92f, .88f, 1), new Color(.7f, .66f, .84f), front ? 0 : 1);
            }
            foreach (var q in pelmets) q.sortingOrder = front ? Art.Actor + 1 : -21; if (rig != null) rig.root.GetComponent<SortingGroup>().sortingOrder = front ? Art.Actor + 2 : -21;
            foreach (var r in risers) if (r.k >= 0 && r.k < 1) { if (r.k == 0) { if (new Box(r.tx * 32 - 4, G - 118, 168, 26).Hits(bead.m.b)) continue; Carve(r.tx, FloorTy - 3, 5, 1, '='); r.r.enabled = true; Sfx("lever"); Sfx("land", 1, .7f); fx.Dust(r.tx * 32 + 80, G, 14, look.dust, 240); } r.k = Min(1, r.k + dt * 4); r.r.transform.position = U.W(r.tx * 32 + 80, G + 98 * (1 - r.k)); }
            foreach (var s in voices) { if (!s.wire) continue; bool on = s.wired && s.alive && s.fall < 0 || s.free && s.alive && s.i == (lead?.i ?? -1) && !s.pin; s.wireK = Mathf.MoveTowards(s.wireK, on ? 1 : 0, dt * 5); s.wire.enabled = s.wireK > .02f; if (!s.wire.enabled) continue; var top = s.headN ? s.headN.TransformPoint(new Vector3(0, 5.9f)) : (Vector3)U.W(s.x, s.y - 130); s.wire.SetPosition(0, top); s.wire.SetPosition(1, new Vector3(Lerp(top.x, U.W(s.x, 0).x, .5f), U.W(0, G - 505).y, 0)); s.wire.startColor = s.wire.endColor = new Color(.86f, .84f, .95f, .75f * s.wireK); }
        }
        void Rise() { foreach (var r in risers) if (r.k < 0) { Warn(r.tx * 32, G - 96, 160, 96, 1.25f); } g.After(1.25f / speedMul, () => { if (mode == "fight") foreach (var r in risers) if (r.k < 0) r.k = 0; }); }
        /// Before the show: the curtain is shut, the metronome goes by itself, and somebody walks up and down behind.
        protected override void Idle(float dt)
        {
            if (!heldArm) { heldArm = true; Mood("#a090dc", .42f, .05f); } float t0 = age % 14; float was = walker; walker = mx + Sin(age * .45f) * 620; holdBeat += dt; if (holdBeat > 1.05f) { holdBeat = 0; if (Abs(bead.cx - mx) < 900) { g.snd.Play("tick", .3f, .8f, 0); if (Rnd() < .22f) Sfx("clink", .25f, .6f); } }
        }
        protected override void OnStart() { foreach (var s in voices) s.lids = 1; woke = -1; if (Met) curtRate = 3.2f; Mood("#8a7cd0", .2f, .4f); holdBeat = 1; }
        protected override void IntroUpdate(float dt, float t)
        {
            bool On(float T) => t >= T && t - dt < T; void Open()
            {
                curtTo = 1; woke = 6; holdBeat = 0; Reveal(); Mood("#ffeeda", 1.05f, .25f); Sfx("rustle", 1.4f, .8f); Shake(8, .7f); g.cam.Punch(1); foreach (var s in voices) { s.mouth = s.glow = 1; s.lids = 0; s.armsTo = 1; Tone(s.midi + 12, .8f); Note(s); fx.Spark(s.x, s.y - 60, 8, s.c, 320); } Tone(50, 1, "bell");
            }
            shine.color = shine.color.A(Mathf.MoveTowards(shine.color.a, curt < .1f && !Met && t > 2.45f && t < 3.5f ? .62f : 0, dt * 2.2f)); shade = Mathf.MoveTowards(shade, curt < .02f && !Met && t > 2.5f && t < 3.55f ? 1 : 0, dt * 4); g.cam.focusZoom = curtTo > 0 || t > 2.2f && !Met ? 1.24f : .9f; if (t < (Met ? 1.3f : 4.6f)) g.cam.focus = new Vector2(Met ? mx : t < 2.4f ? mx : mx, G - (curtTo > 0 ? 235 : t > 2.2f ? 265 : 150));
            if (Met) { if (On(.12f)) Open(); if (On(.95f)) { foreach (var s in voices) s.armsTo = 0; SetLead(voices[3]); } if (On(1.3f)) { g.cam.focus = null; Wide(1.24f); } return; }
            for (int i = 0; i < 3; i++) if (On(1.05f + i * .42f)) { taps++; pulse = 1; Sfx("tick", 1, 1); Sfx("clink", .5f, 1.4f); fx.Ring(mx, G - 150, 6, 60, .3f, Palette.Candle); swing = taps % 2 == 0 ? .3f : -.3f; }
            if (On(2.5f)) { var s = voices[3]; shine.transform.position = U.W(s.x, s.y - 60); shine.color = s.c.A(0); Tone(s.midi + 12, 1); } if (On(3.0f)) { Tone(voices[3].midi + 19, .9f); }
            if (On(3.75f)) Open(); if (On(4.75f)) { foreach (var s in voices) s.armsTo = 0; SetLead(voices[3]); } if (On(4.7f)) { g.cam.focus = null; Wide(1.24f); }
        }

        // ================================================================= the puppets
        static void Around(Transform t, Vector2 pivot, float deg, Vector2 shift) { var q = Quaternion.Euler(0, 0, deg); t.localRotation = q; t.localPosition = (Vector3)(shift + pivot) - q * (Vector3)pivot; }
        protected override void Draw(float dt)
        {
            body.localScale = Vector3.one; body.localPosition = Vector3.zero; if (rig == null) return; rig.Paint(null); bool night = mode == "dormant"; var red = new Color(1, .42f, .3f); float loud = 0;
            // the metronome: at the end of its swing on every beat. In the last key it opens its eyes
            rig.root.position = U.W(mx, G); float to = night ? .42f * Mathf.Cos(PI * age / 1.05f) : mode == "intro" && curtTo == 0 ? swing : mode == "dying" ? .75f : Mathf.Cos(PI * (tick + clk)) * (.46f + fury * .08f); swing = Lerp(swing, to, U.Damp(night || mode == "dying" ? 3 : 40, dt)); Around(armN, new Vector2(0, .94f), -swing * Mathf.Rad2Deg, default); rig["wlids"].localScale = new Vector3(1, night ? 1 : 1 - fury, 1); rig["weight"].localScale = rig["wlids"].localScale.x * Vector3.one * (1 + pulse * .07f); rig.Sprite("weyes.glow").color = Color.white.A(fury * (.75f + .25f * pulse)); tockLamp.intensity = night ? .15f : .35f + pulse * .35f + fury * .3f; tockLamp.color = Color.Lerp(Palette.Candle, red, fury * .7f);
            foreach (var s in voices)
            {
                loud += s.mouth; float t = anim, live = 1 - s.gone, h = s.hush * live, nap = night ? 1 : s.lids * (1 - h) * live * (mode == "intro" ? 1 : 0), breath = Sin(t * (night ? 1.3f : 2.4f) + s.sway); bool isLead = s == lead && s.alive; var grey = Color.Lerp(Color.white, new Color(.5f, .47f, .56f), s.gone); var lit = Color.Lerp(s.c, Color.white, .45f); float k = Size(s), flat = Mathf.Abs(s.turn) < .2f ? .2f * (s.turn < 0 ? -1 : 1) : s.turn;
                s.root.position = U.W(s.x + (s.crack > .5f ? Sin(t * 90) * 3 : 0), s.y + 44); s.root.localRotation = Quaternion.Euler(0, 0, s.tip + s.rot); s.root.localScale = new Vector3((isLead ? sx : 1) * flat, isLead ? sy : 1, 1) * k; s.rig.root.GetComponent<SortingGroup>().sortingOrder = s.ext > .05f || s.fall >= 0 || s.free || Abs(s.ox) > 4 ? Art.Actor + (isLead ? 3 : 2) : Art.Actor - 1; s.rig.Pose(dt); s.rig.Paint(isLead && flashT > 0 ? Art.Flash : null);
                var p = s.p; float bow = Mathf.Clamp(s.bow, 0, 1.6f), A = s.arms * live, M = Mathf.Pow(s.mouth, .55f) * live, Lf = s.lift * live;
                // the waist folds, the chest opens to sing, the head goes back with the note
                float chest = 2 + breath * (night ? .8f : 1.4f) - 7 * A - 6 * M - 5 * Lf + 40 * Mathf.Min(1.4f, bow) * live + 3 * h + 9 * nap + 58 * s.gone, dy = s.y - 100 - bead.cy, down = night ? 0 : Mathf.Clamp(Mathf.Atan2(-dy, Mathf.Abs(bead.cx - s.x) + 80) * Mathf.Rad2Deg * .32f, -10, 16), head = down * live * (1 - Mathf.Min(1, bow)) + breath * -1.2f * live - 18 * M - 5 * Lf + 16 * bow * live + 6 * h + 20 * nap + 26 * s.gone;
                Around(s.chestN, new Vector2(0, 2.9f), chest, new Vector2(-.02f * bow, breath * .015f + .03f * M)); { var q = Quaternion.Euler(0, 0, head); var pv = new Vector3(0, 4.86f); float hs = Skull[s.i]; s.headN.localRotation = q; s.headN.localScale = Vector3.one * hs; s.headN.localPosition = pv + new Vector3(0, M * .05f) - q * (pv * hs); }
                p["jaw"].transform.localRotation = Quaternion.Euler(0, 0, 38 * M + 22 * s.gone + (night ? Mathf.Max(0, breath) * 4 : 0)); if (s.i != 3) p["skirt"].transform.localScale = new Vector3(1 + M * .04f + A * .05f, 1 - bow * .05f, 1);
                Hands(s, dt, A, Lf, h, bow * live, nap, M, breath);
                foreach (var e in p) if (!e.Key.EndsWith("glow")) e.Value.color = grey; p["hoop"].color = Color.white.A(Mathf.Clamp01(isLead ? s.ext * 1.5f : s.alive ? s.ext - .3f : 0)); p["hoop"].transform.localRotation = Quaternion.Euler(0, 0, t * 5); p["hoop"].transform.localScale = Vector3.one * (1 + (isLead ? pulse * .04f : 0)); p["split"].color = Color.white.A(s.gone > .02f || !s.alive ? 1 : 0); p["tears"].color = grey.A(gild); p["cracks"].color = Color.white.A(fury * live);
                p["voice.glow"].color = lit.A(M * .8f); p["voice.glow"].transform.localScale = Vector3.one * (.5f + s.mouth * .7f); float blink = s.alive && (t + s.i * .73f) % 3.9f < .11f ? 1 : s.lids; p["lids"].transform.localScale = new Vector3(1, blink, 1);
                p["eyes.glow"].color = Color.Lerp(lit, red, fury * .6f).A((1 - blink) * live * (isLead || s.glow > .2f ? 1 : .7f)); p["aura.glow"].color = s.c.A(live * ((isLead ? .26f + .06f * Sin(t * 5) : .08f) + s.glow * .3f + pulse * .05f) * (night ? .15f : 1) * (1 - h * .8f)); s.plaque.color = Color.Lerp(Color.Lerp(s.c, new Color(.36f, .31f, .33f), s.gone), Color.white, (s.glow * .4f + pulse * .12f) * live);
                if (s.i == 3 && shade > .01f) { s.rig.root.GetComponent<SortingGroup>().sortingOrder = Art.Actor + 3; foreach (var e in p) e.Value.color = e.Key.EndsWith("glow") || e.Key == "hoop" || e.Key == "split" || e.Key == "cracks" || e.Key == "tears" ? Color.clear : new Color(.07f, .03f, .12f, .8f * shade); s.mouth = Max(s.mouth, .6f); } s.plaque.transform.localScale = Vector3.one * (1 + (pulse * .1f + s.glow * .25f) * live); float len = s.y - alcY; s.rod.enabled = len > 3 && s.fall < 0 && !s.free && Abs(s.ox) < 6 && Abs(s.oy) < 6; s.rod.transform.position = U.W(s.x, s.y + 44); s.rod.transform.localScale = new Vector3(1, Mathf.Max(.02f, len / 128), 1);
            }
            foreach (var q in pipeGlow) if (q) q.color = Color.Lerp(Palette.Candle, red, fury * .6f).A(Mathf.Clamp01(loud * .16f)); var w = lead; leadLamp.transform.position = w != null ? U.W(w.x, w.y - 110) : U.W(mx, alcY); if (w != null) leadLamp.color = Color.Lerp(w.c, Color.white, .35f); leadLamp.intensity = w == null ? 0 : w.ext * (.7f + w.glow * .6f) * (alone ? 2.2f : phase >= 3 ? 1.5f : 1);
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
