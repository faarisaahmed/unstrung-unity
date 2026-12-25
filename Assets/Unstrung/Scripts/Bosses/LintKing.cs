using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Lint King: what was swept under the rug, and grew. A stooped tyrant of matted felt and wet hair on a frame of coat hangers, with pins driven into his scalp
    /// for a crown and moths in his ribs. Slow, then sudden. He never speaks.
    /// Four acts: the hall; the carpet pulled away and the drift under it; all of the drift drawn up into him; and the wire that was inside.
    /// Skeleton: two-bone arms with four needles to a hand, two-bone legs; the train and the back are paintings on soft meshes, so that things can move under the skin.
    [BossId("lintking")]
    public class LintKing : Boss
    {
        const string A_ = "boss/lintking."; static readonly Color Lint = Palette.Css("#8f857c"), Dark = Palette.Css("#3a3034"), Acid = Palette.Css("#cfe83a"), Silver = Palette.Css("#dfe0da"), Rust = Palette.Css("#a8562c");
        static readonly string Page = DB.Minion("{\"id\":\"lk_courtier\",\"name\":\"Lint Courtier\",\"hp\":18,\"dmg\":1,\"size\":[30,28],\"behavior\":\"hopper\",\"params\":{\"interval\":1.0,\"vx\":200,\"vy\":560,\"sight\":900},\"weight\":1,\"journal\":\"A knot of the Lint King's hair that crawled out from under his skin. It stands on three bent pins.\",\"kills\":10}");
        /// Hands are pixels forward of and above his feet. `lean` tips the back forward (degrees), `sq` crouches, `head` lifts it, `ribs` opens them, `grip`/`grip2` close the fingers.
        class Pose { public float hx = 66, hy = 22, bx = 100, by = 26, lean, sq, head, ribs, grip = .3f, grip2 = .3f, wrist, wrist2, flare; public void Ease(Pose t, float k, float slow) { void E(ref float v, float to, float q) => v += (to - v) * q; E(ref hx, t.hx, k); E(ref hy, t.hy, k); E(ref bx, t.bx, k); E(ref by, t.by, k); E(ref wrist, t.wrist, k); E(ref wrist2, t.wrist2, k); E(ref grip, t.grip, k); E(ref grip2, t.grip2, k); E(ref lean, t.lean, k); E(ref head, t.head, slow); E(ref sq, t.sq, slow); E(ref ribs, t.ribs, slow); E(ref flare, t.flare, slow); } }
        readonly Pose p = new Pose(), q = new Pose(); float rate = 9, slow = 7;
        readonly Dictionary<string, List<SpriteRenderer>> parts = new Dictionary<string, List<SpriteRenderer>>();
        /// Everything of his that lives in the room and not on his own puppet. Gone() takes all of it away.
        readonly List<GameObject> mine = new List<GameObject>();
        bool gone = true, soft, bare, air_; int host = -1;

        public LintKing(Game g, Marker m) : base(g, m, new BossCfg { id = "lintking", music = "boss_optional", w = 84, h = 176, stagger = 72, staggerWindow = 2.4f, staggerTime = 1.9f, glints = 220, introTime = 1.7f, staged = true, meet = 8.2f, phases = new[] { .74f, .48f, .25f }, warn = new Color(.9f, .96f, .55f) })
        {
            if (dead) return; Flat(); trigger = new Box(cx - 420, arena.y, 840, arena.h);
            if (rig != null) foreach (var r in rig.root.GetComponentsInChildren<SpriteRenderer>(true)) { string n = r.name.Substring(A_.Length); if (!parts.TryGetValue(n, out var l)) parts[n] = l = new List<SpriteRenderer>(); l.Add(r); r.sortingOrder *= 10; }
            Hall(); if (rig == null) return; train = new Cloth(this, "train", 20, 16); back = new Cloth(this, "back", 18, 20);
        }
        /// The fight happens on the level floor: the dune at the end of the room is out of bounds for him.
        void Flat()
        {
            int row = Mathf.RoundToInt(groundY / 32) - 1, a = Mathf.FloorToInt(cx / 32), b = a; bool Ok(int t) { char c = room.At(t, row); return t > 0 && t < room.w - 1 && !Room.Solid(c) && c != '/' && c != '\\' && !Room.Solid(room.At(t, row - 1)) && Room.Solid(room.At(t, row + 1)) && !room.markers.Exists(k => k.kind == "gate" && k.tx == t); }
            while (Ok(a - 1)) a--; while (Ok(b + 1)) b++; arena = new Box(a * 32, arena.y, (b - a + 1) * 32, groundY - arena.y);
        }
        public override void Gone() { base.Gone(); foreach (var o in mine) if (o) Kit.Kill(o); foreach (var m in marks) if (m.r) Kit.Kill(m.r.gameObject); foreach (var h in hands) if (h.t) Kit.Kill(h.t.gameObject); mine.Clear(); marks.Clear(); hands.Clear(); train?.Kill(); back?.Kill(); }

        // ================================================================= measures
        float GY => groundY; float By => y + h; float Lo => arena.x; float Hi => arena.x + arena.w; float Mid => arena.x + arena.w / 2; float F => speedMul / 60; float Top => Max(arena.y + 10, GY - 470); float In(float X, float pad) => Clamp(X, Lo + pad, Hi - pad); float BodyY => By - 110;
        static bool Roll(float chance) => Rnd() < chance; float Fwd(float d) => cx + facing * d; float Px(int s) => s < 0 ? Lo + 60 : Hi - 60; static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
        void Fuzz(float X, float Y, int n, float sp = 300, float ang = -1.57f, float spread = TAU) { fx.Fluff(X, Y, n, Lint, sp, ang, spread, .4f, .9f); fx.Bits(X, Y, n / 2, Pick(Dark, Lint, Rust), sp, ang, spread, .16f, .8f); }
        /// Back, hips and head: three shapes, no arms and no hair.
        protected override IEnumerable<Box> Shape()
        {
            if (rig == null || parts.Count == 0) { yield return b; yield break; } if (gone) yield break; yield return Lump("back", .1f, 2.2f, bare ? 72 : 92, 96); yield return Lump("back", .1f, .5f, 66, 78); yield return Lump("head", -.4f, -.25f, 46, 74);
        }
        protected override bool Solid => !soft && !gone && !stunned && mode == "fight";
        class Mark { public SpriteRenderer r; public float t, life; public Vector3 s; } readonly List<Mark> marks = new List<Mark>();
        void Trail(string art, float X, float Y, float k, float life, float rot = 0) { var r = Art.Put(g.actors, art, Art.Actor + 9, U.W(X, Y), k, facing > 0 ? -rot : rot, false); if (facing > 0) r.flipX = true; marks.Add(new Mark { r = r, life = life, s = r.transform.localScale }); }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; rate += (9 - rate) * U.Damp(4, dt); slow += (7 - slow) * U.Damp(3, dt); p.Ease(q, U.Damp(rate, dt), U.Damp(slow, dt)); if (gone && under > .9f && mode == "fight") x = humpX[0] - w / 2; if (mode == "fight") x = Clamp(x, Lo, Hi - w); Swarm(dt); Rope(dt); Crowned(dt);
            for (int i = hands.Count - 1; i >= 0; i--) { var o = hands[i]; o.age += dt; if (o.age > o.life) { Kit.Kill(o.t.gameObject); hands.RemoveAt(i); } }
        }

        // ================================================================= his hall
        SpriteRenderer heapPic, roll, shade, crownPic; readonly SpriteRenderer[] lids = new SpriteRenderer[2]; LineRenderer rug, driftA, driftB; UnityEngine.Rendering.Universal.Light2D gleam; bool wide;
        float heapK = 1, heapTo = 1, rugA, rugB, rugLift, rollK, driftK, driftTo, lidK, sink, swell = 1, swellTo = 1; readonly float[] humpX = new float[3], humpH = new float[3], humpTo = new float[3];
        SpriteRenderer Own(string n, int order, Vector2 at = default, bool lit = true) { var r = Art.Put(g.actors, n, order, at, 1, 0, lit); mine.Add(r.gameObject); return r; }
        void Hall()
        {
            Own(A_ + "pillar", Art.Prop - 3, U.W(Lo - 6, GY + 4)); Own(A_ + "pillar2", Art.Prop - 3, U.W(Hi + 6, GY + 4)); crownPic = Own(A_ + "crown", Art.Actor); heapPic = Own(A_ + "heap", Art.Actor + 2, U.W(cx, GY + 4)); for (int i = 0; i < 2; i++) { lids[i] = Own(A_ + "eye" + (i + 1), Art.Actor + 3, default, false); lids[i].enabled = false; } roll = Own(A_ + "rugroll", Art.Prop + 1); shade = Own(A_ + "shadow", Art.Actor - 2); shade.enabled = false;
            LineRenderer Band(string art, float scale, float w_, int order, int n) { var l = Art.Thread(g.actors, 1, order); l.sharedMaterial = new Material(Art.TexMat(A_ + art)); l.sharedMaterial.mainTexture.wrapMode = TextureWrapMode.Repeat; l.textureMode = LineTextureMode.Tile; l.textureScale = new Vector2(scale, 1); l.widthMultiplier = w_; l.numCapVertices = 0; l.numCornerVertices = 2; l.positionCount = n; l.enabled = false; mine.Add(l.gameObject); return l; }
            rug = Band("carpet", 150 / 512f, 96 / 150f, Art.Prop, 90); driftA = Band("drift", 150 / 768f, 190 / 150f, Art.Actor - 3, 70); driftB = Band("drift", 150 / 768f, 190 / 150f, Art.Hero + 5, 70); rugA = rugB = cx; rollK = 1;
            for (int i = 0; i < ropes.Length; i++) ropes[i] = new Line { r = Band("rope", 150 / 512f, 34 / 150f, Art.Actor + 7, Line.N) };
            for (int i = 0; i < moths.Length; i++) { var o = Own("shot/lintking_moth", Art.Actor + 8, default, false); o.enabled = false; moths[i] = new Moth { r = o, seed = i * 1.7f }; }
            for (int i = 0; i < hairs.Length; i++) { hairs[i] = Own(A_ + "hair", Art.Actor + 6); hairs[i].enabled = false; }
            gleam = Art.Lamp(g.actors, Palette.Css("#c8e84a"), 0, 6); mine.Add(gleam.gameObject);
        }
        float Hump(float X) { float s = 0; for (int i = 0; i < 3; i++) if (humpH[i] > .5f) { float d = (X - humpX[i]) / 44; s += humpH[i] * Mathf.Exp(-d * d); } return s; }
        /// Everything here that is only scenery, once a frame.
        void Scenery(float dt)
        {
            if (!wide && mode == "fight") { wide = true; base.Wide(1.32f); }
            heapK += (heapTo - heapK) * U.Damp(6, dt); swell += (swellTo - swell) * U.Damp(2, dt); heapPic.enabled = heapK > .05f; if (heapPic.enabled) { float br = Sin(age * 1.5f) * .03f; heapPic.transform.position = U.W(cx, GY + 4); heapPic.transform.localScale = new Vector3(heapK * (1 - br) * .92f, heapK * (1 + br * 1.4f), 1); }
            crownPic.enabled = loose || gone && mode is "dormant" or "intro" && gone; if (loose) { crownPic.transform.position = U.W(crX, crY); crownPic.transform.rotation = Quaternion.Euler(0, 0, crRot); } else if (crownPic.enabled) { crownPic.transform.position = U.W(cx - 4, GY - 118 * heapK - 8 + sink); crownPic.transform.rotation = Quaternion.Euler(0, 0, -5 + Sin(age * 1.5f) * 1.5f); }
            for (int i = 0; i < 2; i++) { lids[i].enabled = lidK > .02f; if (lidK > .02f) { lids[i].transform.position = U.W(cx + facing * (i == 0 ? 25 : 9), GY - 88 * heapK); lids[i].transform.localScale = new Vector3(1.25f, 1.25f * lidK, 1); } }
            for (int i = 0; i < 3; i++) humpH[i] += (humpTo[i] - humpH[i]) * U.Damp(9, dt);
            rug.enabled = Abs(rugB - rugA) > 12; if (rug.enabled) for (int i = 0; i < 90; i++) { float u = i / 89f, X = Lerp(Min(rugA, rugB), Max(rugA, rugB), u); rug.SetPosition(i, U.W(X, GY - 2 - Hump(X) - rugLift * (1 + Sin(u * 14 + age * 11) * .25f))); }
            roll.enabled = rollK > .05f; if (roll.enabled) { float rr = 34 * rollK; roll.transform.position = U.W(rugB, GY - rr + 4 - rugLift); roll.transform.localScale = Vector3.one * rollK; roll.transform.localRotation = Quaternion.Euler(0, 0, -rugB / Max(12, rr) * Mathf.Rad2Deg); }
            driftK += (driftTo - driftK) * U.Damp(2.6f, dt); driftA.enabled = driftB.enabled = driftK > .02f; if (driftA.enabled) for (int i = 0; i < 70; i++) { float X = Lerp(Lo - 26, Hi + 26, i / 69f), w1 = Abs(Sin(X * .021f)) * 15 + Abs(Sin(X * .047f + 1)) * 7, w2 = Abs(Sin(X * .027f + 2)) * 9 + Sin(X * .06f + age) * 1.5f, hh = Hump(X) * 1.15f; driftA.SetPosition(i, U.W(X, GY + 34 - (24 + w1) * driftK - hh)); driftB.SetPosition(i, U.W(X, GY + 36 - (12 + w2) * driftK - hh * .5f)); }
            foreach (var o in hands) { float k = o.age < o.up ? Ease(o.age / o.up) : 1 - Ease((o.age - o.life + .3f) / .3f), shut = Mathf.Clamp01((o.age - o.up) / .14f); o.t.position = U.W(o.x, GY + 6); o.t.localScale = new Vector3(o.flip * (1.25f - .25f * k), Max(.02f, k), 1); for (int i = 0; i < o.claws.Length; i++) { float u = i - 1.5f; o.claws[i].localRotation = Quaternion.Euler(0, 0, -90 - u * Lerp(24, 9, shut) + Sin(age * 40 + i) * 2 * (1 - shut)); } }
            float lamp = bare ? 1.5f : p.ribs * 1.7f + .25f; if (gone || mode == "dormant" || mode == "intro" && !Revealed) lamp = 0; gleam.intensity += (lamp * (1 + Sin(age * 7) * .12f) - gleam.intensity) * U.Damp(8, dt); gleam.transform.position = U.W(Fwd(-10), By - 118 + p.sq * 26);
        }

        // ================================================================= moths: one flock, told where to be
        class Moth { public SpriteRenderer r; public float seed, k; public Vector2 at, v; public bool on; } readonly Moth[] moths = new Moth[96]; System.Func<int, Vector2?> flock; float stiff = 60;
        Vector2 Chest => new Vector2(Fwd(4), By - 112 + p.sq * 28);
        void Swarm(float dt)
        {
            for (int i = 0; i < moths.Length; i++)
            {
                var m = moths[i]; Vector2? to = flock?.Invoke(i); bool idle = to == null, about = mode == "dormant" ? i < 4 : !gone && i < 7 && mode != "dying" && Revealed; if (idle && about) { float a = age * (.9f + i * .13f) + m.seed * 2; to = new Vector2(cx + Cos(a) * (70 + i * 13), By - 150 - i * 13 + Sin(a * 1.7f) * 46); }
                if (to == null) { m.k = Mathf.MoveTowards(m.k, 0, dt * 3); if (m.k <= 0) { m.on = false; m.at = Chest; m.v = default; } else m.v.y -= 260 * dt; }
                else { if (!m.on) { m.on = true; m.at = Chest; m.v = new Vector2(Rand(-200, 200), Rand(-240, 60)); } m.k = Mathf.MoveTowards(m.k, 1, dt * 6); float s = idle ? 14 : stiff; m.v += ((to.Value - m.at) * s - m.v * 2 * Mathf.Sqrt(s) * .8f) * dt; m.v += new Vector2(Sin(age * 9 + m.seed * 5), Cos(age * 11 + m.seed * 3)) * 280 * dt; }
                m.at += m.v * dt;
            }
        }
        void Bite(float r = 8) { foreach (var m in moths) if (m.on && m.k > .7f) hits.Add(new Box(m.at.x - r, m.at.y - r, 2 * r, 2 * r)); }

        // ================================================================= ropes of his hair, strung across the hall
        class Line { public const int N = 26; public LineRenderer r; public Vector2 a, b; public float t = -1, taut, warn, fade, reach; public bool snapped; } readonly Line[] ropes = new Line[7];
        readonly SpriteRenderer[] hairs = new SpriteRenderer[14];
        /// A strand from a to b: slack and harmless for `warn` seconds, then pulled tight for a moment, then slack again until it is let go.
        void String(int i, Vector2 a, Vector2 b, float warn) { var l = ropes[i]; l.a = a; l.b = b; l.t = 0; l.warn = warn / speedMul; l.snapped = false; l.fade = 0; l.taut = 0; WarnLine(a.x, a.y, b.x, b.y, 24, warn); Sfx("throw", .6f, .7f); }
        void Let() { foreach (var l in ropes) if (l != null && l.t >= 0 && l.fade <= 0) l.fade = .001f; }
        void Rope(float dt)
        {
            foreach (var l in ropes)
            {
                if (l.t < 0) { l.r.enabled = false; continue; } l.t += dt; l.reach = Mathf.Clamp01(l.t / .2f); if (l.fade > 0 && (l.fade += dt * 2.4f) >= 1) { l.t = -1; l.r.enabled = false; continue; }
                if (!l.snapped && l.t >= l.warn && l.fade <= 0) { l.snapped = true; Sfx("whip", 1, .8f + Rnd() * .2f); g.cam.AddTrauma(.12f); for (int i = 1; i < 9; i++) { var c = Vector2.Lerp(l.a, l.b, i / 9f); fx.Bits(c.x, c.y, 1, Dark, 160); fx.Fluff(c.x, c.y, 1, Lint, 60, 0, TAU, .2f, .6f); } }
                bool hot = l.snapped && l.t < l.warn + .2f && l.fade <= 0; l.taut = hot ? 1 : Mathf.MoveTowards(l.taut, l.snapped ? .55f : 0, dt * 3); if (hot && mode == "fight") { int n = Mathf.CeilToInt((l.b - l.a).magnitude / 24); for (int i = 0; i <= n; i++) { var c = Vector2.Lerp(l.a, l.b, i / (float)n); hits.Add(new Box(c.x - 10, c.y - 10, 20, 20)); } }
                l.r.enabled = true; for (int i = 0; i < Line.N; i++) { float u = i / (Line.N - 1f); var c = Vector2.Lerp(l.a, l.b, u * l.reach); float sag = Sin(u * PI) * (1 - l.taut) * 46, wob = hot ? Sin(u * 30 + age * 90) * 4 : Sin(u * 9 + age * 3) * 5 * (1 - l.taut); c.y = Min(GY - 3, c.y + sag + wob + l.fade * l.fade * 260 * (.3f + Sin(u * PI))); l.r.SetPosition(i, U.W(c.x, c.y)); } l.r.widthMultiplier = 34 / 150f * (hot ? 1.5f : 1) * (1 - l.fade * .7f); l.r.startColor = l.r.endColor = Color.white.A(1 - l.fade);
            }
        }
        // the crown, once it has come off
        bool loose; float crX, crY, crVx, crVy, crRot; void Crowned(float dt) { if (!loose || crVy == 0 && crVx == 0) return; crVy += 1300 * dt; crX += crVx * dt; crY += crVy * dt; crRot += crVx * dt * .7f; if (crY < GY - 6) return; crY = GY - 6; Sfx("clink", .8f, .7f); fx.Spark(crX, crY, 5, Silver, 240); if (crVy > 200) { crVy *= -.38f; crVx *= .5f; } else { crVx = crVy = 0; crRot = -14; } }

        // ================================================================= the entrance
        protected override void Idle(float dt) { gone = true; if (Roll(.02f)) { float X = Rand(Lo, Hi); fx.Fluff(X, GY - 3, 1, Lint, 70, X < cx ? 0 : PI, .3f, .2f, 1.8f); } }
        protected override void OnStart()
        {
            FacePlayer(); host = facing; if (Met) { rugA = Lo; rugB = Hi; rollK = 0; return; } rugA = rugB = cx + host * 70; g.cam.focus = new Vector2((cx + bead.cx) / 2, GY - 120); g.cam.focusZoom = .92f;
        }
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float s) => t >= s && t - dt < s; float K(float a, float b) => Ease((t - a) / (b - a));
            if (Met) { if (t <= dt) { lidK = 1; Sfx("rustle", 1, .6f); Fuzz(cx, GY - 40, 10, 260); } if (At(.3f)) { Rise(); slow = 9; } if (At(1.1f)) Rest(); return; }
            // the carpet unrolls itself as far as Bead's feet
            float reach = Clamp(bead.cx - host * 26, Lo + 20, Hi - 20); if (t < 1.7f) { rugB = Lerp(cx + host * 70, reach, K(.35f, 1.6f)); rollK = Lerp(1.25f, .5f, K(.35f, 1.6f)); if (Roll(.3f) && t > .4f) fx.Dust(rugB, GY, 1, look.dust, 90); } if (At(.35f)) Sfx("rustle", 1.2f, .7f); if (At(.9f)) Sfx("rustle", .8f, .8f); if (At(1.55f)) { Sfx("land", .7f, 1.2f); bead.Impulse(1.2f, .8f); }
            // three things under it run back to the heap, and it swells with each
            for (int i = 0; i < 3; i++) { float a = 2.05f + i * .42f, z = a + .75f; if (t > a && t < z) { float u = (t - a) / (z - a); humpX[i] = Lerp(reach, cx + host * 60, u * u); humpTo[i] = 22 + i * 7; if (Roll(.5f)) fx.Dust(humpX[i], GY - 12, 1, look.dust, 70); } if (At(a)) Sfx("rustle", .8f, 1.1f - i * .16f); if (At(z)) { humpTo[i] = 0; Sfx("drop", .8f, .8f - i * .1f); heapTo = heapK = heapK + .06f; Fuzz(cx + host * 70, GY - 50, 6, 180); g.cam.AddTrauma(.08f); } }
            // a hand of needles comes over the top, finds the crown, and pushes it in. Twice
            if (At(4.05f)) { over = new Over(this); Sfx("rustle", .8f, .7f); } if (over != null) { float up = K(4.05f, 4.45f), a1 = K(4.75f, 4.88f) * (1 - K(5f, 5.2f)), a2 = K(5.25f, 5.36f); over.Pose(cx + 40, GY - 60 * heapK, cx + 34 - 30 * K(4.45f, 4.7f), GY - 118 * heapK - 96 * up + 18 * K(4.5f, 4.7f) + 30 * a1 + 42 * a2, up); sink = 12 * K(4.8f, 4.88f) + 16 * a2; if (At(4.86f) || At(5.34f)) { Sfx("clink", 1.1f, .6f); Sfx("land", .8f, .6f); g.cam.AddTrauma(.16f); fx.Spark(cx, GY - 118 * heapK, 6, Rust, 200); heapK *= .96f; } }
            if (At(5.75f)) Sfx("tick", 1, .6f); if (t > 5.75f && t < 6.4f) lidK = K(5.75f, 5.95f);
            if (At(6.4f)) { over?.Kill(); over = null; Rise(); Reveal(); g.cam.focus = new Vector2(cx + host * 60, GY - 170); g.cam.focusZoom = .84f; flock = i => i < 40 ? new Vector2(cx + Cos(i * 2.4f + age * 3) * (60 + (age - risen) * 260), BodyY - 40 - (age - risen) * 160 + Sin(i * 2.4f + age * 3) * 90) : (Vector2?)null; } if (t > 6.4f) { rugB = Lerp(reach, host < 0 ? Lo : Hi, K(6.4f, 7)); rugA = Lerp(cx + host * 70, host < 0 ? Hi : Lo, K(6.4f, 7)); rollK = .5f * (1 - K(6.4f, 7)); }
            if (At(7.45f)) flock = null; if (At(7.6f)) { Rest(); rate = 16; } if (At(7.8f)) { Sfx("slam", .9f, .8f); Shake(5, .3f); fx.Dust(Fwd(80), GY, 8, look.dust, 200); g.cam.focus = null; }
        }
        float risen; Over over;
        /// The arm that comes out of the heap: shoulder, wrist, four fingers.
        class Over
        {
            readonly SpriteRenderer arm, palm; readonly SpriteRenderer[] c = new SpriteRenderer[4]; readonly LintKing k; public Over(LintKing k) { this.k = k; arm = k.Own(A_ + "farm", Art.Actor + 1); palm = k.Own(A_ + "palm", Art.Actor + 4); for (int i = 0; i < 4; i++) c[i] = k.Own(A_ + "claw", Art.Actor + 5); }
            public void Pose(float X0, float Y0, float X, float Y, float shut) { var a = U.W(X0, Y0); var b = U.W(X, Y); var d = b - a; float r = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 180; arm.transform.position = a; arm.transform.rotation = Quaternion.Euler(0, 0, r); arm.transform.localScale = new Vector3(d.magnitude / 2.4f, 1, 1); palm.transform.position = b; palm.transform.rotation = Quaternion.Euler(0, 0, 40); for (int i = 0; i < 4; i++) { c[i].transform.position = U.W(X - 10 + i * 5, Y + 6); c[i].transform.rotation = Quaternion.Euler(0, 0, 30 + i * 19 + (1 - shut) * 30 + Mathf.Sin(k.age * 9 + i) * 5); c[i].transform.localScale = new Vector3(.85f, .85f, 1); } }
            public void Kill() { Kit.Kill(arm.gameObject); Kit.Kill(palm.gameObject); foreach (var r in c) Kit.Kill(r.gameObject); }
        }
        /// The heap draws itself together and stands up, and goes on standing up.
        void Rise() { gone = false; heapTo = 0; lidK = 0; risen = age; Shake(7, .8f); fx.Ring(cx, GY - 100, 30, 340, .8f, Lint); Fuzz(cx, GY - 60, 34, 480); p.sq = 1.9f; p.lean = 26; p.head = -1; p.hx = 90; p.bx = 120; p.hy = p.by = 14; q.sq = -.22f; q.lean = -13; q.head = 1; q.hx = 104; q.hy = 150; q.bx = 128; q.by = 168; q.grip = q.grip2 = -.6f; q.ribs = .8f; rate = 3.4f; slow = 3.2f; }

        void Rest() { q.hx = 66; q.hy = 22; q.bx = 100; q.by = 26; q.lean = q.sq = q.head = q.ribs = q.wrist = q.wrist2 = q.flare = 0; q.grip = q.grip2 = .3f; if (bare) { q.sq = .35f; q.lean = 10; q.hx = 84; q.bx = 116; } }
        protected override void OnInterrupt() { noStagger = soft = gone = air_ = false; under = lumps = 0; stiff = 60; flock = null; Let(); for (int i = 0; i < 3; i++) humpTo[i] = 0; foreach (var r in hairs) if (r) r.enabled = false; heapTo = 0; tele = 0; if (mode == "fight") hittable = harmful = true; Rest(); }
        protected override void OnPhase(int n) { Interrupt(n == 2 ? Rage() : n == 3 ? Gather() : Bared()); Chain(n == 2 ? "under" : n == 3 ? "hand" : "fling"); }
        IEnumerator Reel() => base.Staggered();
        protected override IEnumerator Staggered()
        {   // down on his elbows, his chest hanging open
            Sfx("land", 1.2f, .7f); Fuzz(cx, BodyY, 22, 380); rate = 14; slow = 12; q.sq = 1.1f; q.lean = 24; q.head = -1; q.ribs = 1.1f; q.hx = 130; q.hy = 14; q.bx = 150; q.by = 14; q.grip = q.grip2 = 1; y = GY - h; yield return Reel(); Rest(); yield return .1f;
        }
        IEnumerator Rage()
        {   // he takes hold of the carpet, and it goes, and Bead with it. Under it lies everything that was ever swept there
            noStagger = true; hittable = false; soft = true; int s = bead.cx < Mid ? 1 : -1; Sfx("bossRoar", 1.3f); yield return Leap(s > 0 ? Hi - 90 : Lo + 90, .6f, 150);
            facing = -s; soft = true; q.sq = .9f; q.lean = 22; q.hx = 120; q.hy = 6; q.bx = 140; q.by = 6; q.grip = q.grip2 = 1.2f; rugA = s > 0 ? Lo : Hi; rugB = s > 0 ? Hi : Lo; Sfx("rustle", 1.3f, .7f); yield return .5f; Sfx("whip", 1.4f, .6f); Shake(6, .5f); rate = 18; slow = 14; q.sq = -.1f; q.lean = -20; q.hx = 20; q.hy = 170; q.bx = 50; q.by = 190; bead.m.vy = Min(bead.m.vy, bead.m.grounded ? -330 : 0); bead.Impulse(1.3f, .75f); float a0 = rugA;
            for (float t = 0; t < .85f; t += 1 / 60f) { float k = t / .85f; humpX[0] = Lerp(rugB, rugA, Min(1, k * 1.3f)); humpTo[0] = k < .75f ? 44 : 0; rugA = Lerp(a0, rugB, k * k); rollK = k * 1.3f; if (t < .5f && bead.m.b.y + bead.m.b.h > GY - 70 && !bead.dead) room.MoveX(ref bead.m.b, s * 230 / 60f); if (Roll(.6f)) fx.Dust(rugA + s * Rand(0, 80), GY, 2, look.dust, 160); yield return null; }
            rugA = rugB; driftTo = 1; Mood("#c2b9a4", .93f, 1.4f); Sfx("howl", .8f, .7f); Sfx("phase"); for (float t = 0; t < .75f; t += 1 / 60f) { rugLift = t * t * 1200; for (int i = 0; i < 2; i++) fx.Fluff(Rand(Lo, Hi), GY - 4, 1, Lint, 260, -1.57f, .8f, .4f, 1.2f); yield return null; } rollK = 0; rugLift = 0; rugA = rugB = 0; Rest(); soft = noStagger = false; hittable = true; yield return .2f;
        }
        IEnumerator Gather()
        {   // the ribs open and he breathes all of it in
            noStagger = true; hittable = false; soft = true; Sfx("bossRoar", 1.3f, .8f); yield return Leap(Mid, .6f, 130); foreach (var m in minions) if (!m.dead) m.Die(); soft = true; tele = 1.4f; slow = 4; q.lean = -20; q.sq = -.2f; q.head = 1; q.ribs = 1.5f; q.hx = 90; q.hy = 190; q.bx = 130; q.by = 200; q.grip = q.grip2 = -.8f; Sfx("howl", 1.3f, .6f); rugA = rugB = 0; rollK = 0; driftTo = 0; Mood("#b9bb98", .94f, 1.6f); Shake(5, 1.4f); swellTo = 1.1f;
            for (float t = 0; t < 1.7f; t += 1 / 60f) { for (int i = 0; i < 3; i++) { float X = Rand(Lo, Hi); var c = Chest; fx.Fluff(X, GY - Rand(0, 30), 1, Lint, 760, Atan2(c.y - GY, c.x - X), .15f, .34f, .7f); } yield return null; }
            Sfx("slam", 1.2f, .6f); Shake(8, .4f); q.ribs = 0; q.sq = .5f; q.lean = 10; rate = 14; slow = 12; fx.Ring(cx, BodyY, 30, 380, .7f, Acid); yield return .35f; Rest(); soft = noStagger = false; hittable = true;
        }
        IEnumerator Bared()
        {   // the hide splits and comes off. There is only wire inside, and what lives in it
            noStagger = true; hittable = false; soft = true; Sfx("bossRoar", 1.4f, .8f); yield return Leap(Mid, .5f, 100); soft = true; slow = 5; q.sq = 1; q.lean = 26; q.head = -1; q.hx = 60; q.hy = 90; q.bx = 40; q.by = 110; q.grip = q.grip2 = 1; Sfx("rustle", 1.4f, .5f); for (float t = 0; t < 1; t += 1 / 60f) { swellTo = swell = 1.1f + t * .14f + Sin(t * 50) * .012f; g.cam.AddTrauma(.02f); if (Roll(.6f)) fx.Bits(cx + Rand(-60, 60), BodyY + Rand(-70, 60), 2, Pick(Dark, Lint), 300); yield return null; }
            g.HitStop(.12f); g.SlowMo(.35f, .5f); Sfx("burst", 1.6f, .7f); Shake(12, .7f); for (int i = 0; i < 4; i++) Fuzz(cx + Rand(-60, 60), GY - 50 - i * 44, 30, 720); fx.Ring(cx, GY - 110, 30, 460, .9f, Acid); bare = true; swell = swellTo = 1; Mood("#b2bba6", .9f, .8f); risen = age; flock = i => new Vector2(cx + Cos(i * 2.4f) * (40 + (age - risen) * 620), GY - 120 - (age - risen) * 260 + Sin(i * 2.4f) * (40 + (age - risen) * 420));
            rate = 14; slow = 12; q.sq = -.25f; q.lean = -16; q.head = 1; q.ribs = .8f; q.hx = 120; q.hy = 180; q.bx = 150; q.by = 196; q.grip = q.grip2 = -.8f; Sfx("screech", 1.2f, .7f); yield return 1.05f; flock = null; Rest(); yield return .2f; soft = noStagger = false; hittable = true;
        }
        protected override void OnDeath()
        {   // everything that lived in him leaves
            OnInterrupt(); y = GY - h; hittable = harmful = false; driftTo = 0; slow = 3; rate = 4; q.ribs = 1.6f; q.head = 1; q.lean = -14; q.sq = .1f; q.hx = 60; q.hy = 210; q.bx = 110; q.by = 220; q.grip = q.grip2 = -.7f; loose = true; crX = Fwd(30); crY = By - 215; crVx = facing * -190; crVy = -420; Sfx("clink", 1.2f, .7f); risen = age; flock = i => { float u = age - risen - i * .02f; if (u < 0) return null; float a = i * 2.4f + u * 3.4f; return new Vector2(cx + Cos(a) * (30 + u * 120), GY - 130 - u * 190 + Sin(a) * 40); };
            // what falls apart at the end is what was still on him
            foreach (var n in bare ? new[] { "back", "train", "skirt", "crown" } : new[] { "frame", "crown" }) parts[n][0].sprite = null;
            g.cam.focus = new Vector2(cx, By - 110); g.cam.focusZoom = .8f;
        }
        protected override void OnFinish() { flock = null; g.cam.focus = null; Fuzz(cx, By - 70, 60, 620); g.hud.Banner("The Lint King is gone", "Somebody will have to sweep up."); }

        protected override void Think(float dt)
        {
            foreach (var m in minions) if (!m.dead && m.age > 14) m.Die(); { int o = bead.cx < Lo - 14 ? 1 : bead.cx > Hi + 14 ? -1 : 0; if (o != 0 && !bead.dead) { room.MoveX(ref bead.m.b, o * 170 * dt); if (Roll(.6f)) fx.Fluff(bead.cx - o * Rand(40, 160), bead.cy - Rand(-10, 60), 1, Lint, 420, o > 0 ? 0 : PI, .2f, .26f, .6f); } }
            if (gone) return; if (Roll(.07f)) fx.Bits(Fwd(Rand(20, 60)), By - Rand(60, 110), 1, Dark, 20, 1.57f, .3f, .14f, .8f); if (Roll(phase > 1 ? .08f : .04f)) fx.Fluff(cx + Rand(-60, 60), BodyY + Rand(-60, 50), 1, Lint, 40, -1.57f, 2, .16f, 1.5f);
        }

        // ================================================================= getting about
        /// Knuckles and feet, no hurry.
        IEnumerator Stalk(float X, float speed, float most = 2) { X = In(X, w / 2 + 4); for (float t = 0; t < most && Abs(X - cx) > 5; t += F) { x += Clamp(X - cx, -speed * F, speed * F); yield return null; } }
        /// All at once: low, on hands and feet, to X.
        IEnumerator Rush(float X, float speed) { X = In(X, w / 2 + 4); facing = X < cx ? -1 : 1; soft = true; q.sq = .75f; q.lean = 22; rate = 14; Sfx("dash", .8f, .7f); while (Abs(X - cx) > 5) { x += Clamp(X - cx, -speed * F, speed * F); if (Roll(.5f)) fx.Dust(cx, GY, 1, look.dust, 200); yield return null; } soft = false; Rest(); }
        IEnumerator Leap(float X, float T, float arc)
        {
            X = In(X, w / 2 + 4); float x0 = cx, y0 = By; if (Abs(X - x0) > 30) facing = X < x0 ? -1 : 1; noPhysics = air_ = soft = true; rate = 14; q.lean = 16; q.sq = .3f; q.hx = 110; q.hy = 130; q.bx = 130; q.by = 150; q.grip = q.grip2 = -.4f; Sfx("leap", .8f, .7f); Fuzz(cx, GY - 10, 8, 240, -1.57f, 2); Squash(.86f, 1.14f); for (float t = 0; t < T; t += F) { float k = Min(1, t / T); x = Lerp(x0, X, k) - w / 2; y = Lerp(y0, GY, k) - 4 * arc * k * (1 - k) - h; yield return null; }
            x = X - w / 2; Land();
        }
        void Land(float loud = 1) { y = GY - h; vy = 0; noPhysics = air_ = soft = false; Squash(1.2f, .8f); Sfx("land", loud, .7f); fx.Dust(cx, GY, 10, look.dust, 220); Shake(3 * loud, .2f); Rest(); }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            int n = phase; if (n == 4) { yield return new Attack("fling", () => On(Fling), 3); yield return new Attack("rake", () => On(Rake), 2.6f); yield return new Attack("strings", () => On(Strings), 2); yield return new Attack("under", () => On(Under), 1.8f); yield return new Attack("pounce", () => On(Pounce), 2); yield break; }
            yield return new Attack("rake", () => On(Rake), DistX() < 420 ? 3 : 1.8f); yield return new Attack("pounce", () => On(Pounce), 2.4f); yield return new Attack("strings", () => On(Strings), 2.2f); yield return new Attack("under", () => On(Under), 2.2f); if (n < 3) yield return new Attack("moths", () => On(Moths), 2.2f); yield return new Attack("shed", () => On(Shed), 1.4f, () => Court < (n > 1 ? 2 : 1));
            if (n > 1) yield return new Attack("hand", () => On(Hand), 2.8f); if (n > 2) yield return new Attack("curtain", () => On(Curtain), 2.8f);
        }
        int Court => minions.FindAll(m => !m.dead).Count;
        /// Between moves: a slow step or two with his eyes on Bead, or gone to the other side before you have seen him go.
        IEnumerator On(System.Func<IEnumerator> move)
        {
            FacePlayer(); if (DistX() < 110 || Roll(phase == 4 ? .7f : .6f)) { int s = bead.cx < Mid ? 1 : -1; yield return Leap(In(bead.cx + s * Rand(230, 340), 80), .5f, Rand(110, 170)); } FacePlayer(); int f = facing; yield return Stalk(cx + f * (phase == 4 ? 90 : 100), phase == 4 ? 260 : 200, phase == 4 ? .35f : .5f); FacePlayer(); yield return move();
        }

        IEnumerator Rake()
        {   // one hand along the floor (jump it), the other straight down (step out from under it); then again, quicker
            if (DistX() > 270) yield return Rush(bead.cx - DirTo() * 200, 760); int n = phase == 1 ? 2 : phase == 4 ? 4 : 3;
            for (int i = 0; i < n; i++)
            {
                FacePlayer(); int f = facing; float T = i == 0 ? .7f : phase == 4 ? .5f : .56f; tele = T; rate = 7;
                if (i % 2 == 0)
                {   // low: the arm goes a long way back first
                    float go = Min(70, f > 0 ? Hi - w / 2 - cx : cx - Lo - w / 2), x0 = cx, near = x0 + f * 34, far = near + f * (190 + go); Warn(Min(near, far), GY - 56, Abs(far - near), 56, T); q.hx = -92; q.hy = 118; q.grip = -.7f; q.wrist = -30; q.lean = -12; q.head = .5f; Sfx("rustle", .9f, .6f); yield return T; rate = 40; q.hx = 176; q.hy = 24; q.wrist = 6; q.lean = 22; q.sq = .6f; slow = 20; Sfx("slash", 1.1f, .7f); Trail("shot/lintking_rake", x0 + f * (120 + go * .6f), GY - 34, .33f, .3f, 3);
                    for (float t = 0; t < .16f; t += F) { float k = t / .16f; x = Clamp(x0 + f * go * (1 - (1 - k) * (1 - k)) - w / 2, Lo, Hi - w); hits.Add(new Box(Min(near, far), GY - 48, Abs(far - near), 48)); fx.Dust(Lerp(near, far, k), GY, 2, look.dust, 260); yield return null; } g.cam.Kick(f * 4, 0); yield return .12f;
                }
                else
                {   // high: it hangs over him for a moment
                    float X = Clamp(bead.cx, Min(cx + f * 60, cx + f * 190), Max(cx + f * 60, cx + f * 190)); Warn(X - 42, GY - 190, 84, 190, T); q.bx = 74; q.by = 262; q.grip2 = -.8f; q.wrist2 = -46; q.lean = -14; q.sq = -.1f; q.head = .6f; q.hx = 40; q.hy = 40; yield return T; rate = 44; q.bx = Abs(X - cx); q.by = 26; q.grip2 = .1f; q.wrist2 = 30; q.lean = 24; q.sq = .7f; slow = 20; Sfx("slam", 1.1f, .8f); Shake(6, .25f); g.cam.Kick(0, 5); Trail("shot/lintking_rake", X, GY - 100, .3f, .28f, 88); fx.Dust(X, GY, 10, look.dust, 300); fx.Bits(X, GY - 4, 8, Lint, 340, -1.57f, 1.6f);
                    for (float t = 0; t < .14f; t += F) { hits.Add(new Box(X - 38, GY - 186, 76, 186)); yield return null; } yield return .1f;
                }
                q.wrist = q.wrist2 = q.head = 0; q.sq = .2f; q.lean = 6;
            }
            // the needles have gone into the floor, and he has to work them out
            q.sq = .75f; q.lean = 20; q.head = -.6f; q.hx = 120; q.hy = 14; q.bx = 140; q.by = 14; yield return phase == 4 ? .75f : .95f; Rest(); yield return .1f;
        }

        IEnumerator Pounce()
        {   // down on his haunches, hair on end; then he is where you were
            int n = phase == 1 ? 1 : phase == 4 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                FacePlayer(); float T = i == 0 ? .75f : .5f; tele = T; slow = 6; q.sq = 1.15f; q.lean = 14; q.head = .4f; q.hx = 30; q.hy = 10; q.bx = 70; q.by = 10; q.flare = 1; Sfx("rustle", 1, .55f); for (float t = 0; t < T; t += F) { FacePlayer(); yield return null; }
                float X = In(bead.cx, 70), x0 = cx, up = 190; const float hang = .62f; WarnFloor(X - 96, 192, hang, 54); facing = X < cx ? -1 : 1; noPhysics = air_ = soft = true; q.flare = 0; q.sq = .2f; q.lean = 20; q.hx = 90; q.hy = 210; q.bx = 120; q.by = 220; q.grip = q.grip2 = -.8f; rate = 16; Sfx("leap", 1.1f, .6f); Sfx("dash", .7f, .6f); Fuzz(cx, GY - 10, 14, 320, -1.57f, 2); Squash(.8f, 1.2f);
                for (float t = 0; t < hang; t += F) { float k = t / hang, e = Mathf.Pow(k, .85f); x = Lerp(x0, X, e) - w / 2; y = GY - h - 4 * up * k * (1 - k); if (k > .62f) { q.hx = 80; q.hy = 20; q.bx = 100; q.by = 20; q.lean = 30; rate = 30; } yield return null; }
                x = X - w / 2; y = GY - h; vy = 0; noPhysics = air_ = soft = false; Sfx("slam", 1.4f, .7f); Shake(9, .35f); g.cam.Kick(0, 7); g.HitStop(.04f); Zone(X - 92, GY - 50, 184, 50, .12f); Squash(1.3f, .72f); q.sq = 1; q.lean = 26; q.grip = q.grip2 = .2f; slow = 18; fx.Dust(X - 50, GY, 12, look.dust, 340); fx.Dust(X + 50, GY, 12, look.dust, 340); Fuzz(X, GY - 16, 16, 420, -1.57f, 2.4f); if (phase > 1 && (i == n - 1 || phase == 3)) foreach (int s in new[] { -1, 1 }) Shockwave(X + s * 90, s, 330, 28, new Opt { color = "#8f857c", life = 1.4f }); yield return .3f;
            }
            yield return .75f; Rest(); yield return .1f;
        }

        IEnumerator Strings()
        {   // he throws his own hair over the hall, strand by strand, and pulls each one tight. They come down where Bead stands: step out from under
            FacePlayer(); int side = cx < Mid ? -1 : 1; if (Abs(cx - Px(side)) > 160) yield return Leap(Px(side) - side * 60, .5f, 140); facing = -side; tele = .4f; q.head = 1; q.lean = -14; q.hx = 40; q.hy = 220; q.bx = 70; q.by = 236; q.grip = q.grip2 = 1; yield return .4f; int n = phase == 1 ? 4 : phase == 4 ? 6 : 5; float gap = phase == 4 ? .38f : phase == 1 ? .5f : .44f, warn = phase == 4 ? .72f : .8f; int from = side;
            for (int i = 0; i < n; i++) { float X = In(bead.cx + bead.m.vx * .12f, 40), top = GY - Rand(290, 400); String(i, new Vector2(from < 0 ? Lo : Hi, top), new Vector2(X, GY - 8), warn); fx.Dust(X, GY, 3, look.dust, 120); rate = 24; if (i % 2 == 0) { q.hx = 150; q.hy = 170; q.bx = 30; q.by = 236; } else { q.bx = 170; q.by = 176; q.hx = 10; q.hy = 220; } from = -from; if (i == n / 2 - 1) { yield return Leap(Px(-side) + side * 60, Max(.42f, gap), 190); facing = side; q.head = 1; q.lean = -14; q.grip = q.grip2 = 1; } else yield return gap; }
            q.hx = q.bx = 50; q.hy = 200; q.by = 210; yield return Max(.1f, warn - gap + .2f);
            // and everything he has hung up comes down with him when he pulls
            Let(); rate = 20; slow = 14; q.sq = .8f; q.lean = 24; q.hx = 110; q.hy = 20; q.bx = 130; q.by = 20; Sfx("rustle", 1.2f, .6f); yield return .95f; Rest(); yield return .1f;
        }

        // ----------------------------------------------------------------- what lives in him
        IEnumerator Moths()
        {   // the ribs open. A file of moths comes out bounding: it touches the floor here and there, and between those places it goes over your head
            FacePlayer(); int side = cx < bead.cx ? -1 : 1; if (Abs(cx - Px(side)) > 120) yield return Leap(Px(side) - side * 40, .5f, 150); facing = -side; int f = facing, n = phase == 1 ? 2 : 3; q.lean = -18; q.head = .8f; q.ribs = 1.3f; q.hx = 20; q.hy = 100; q.bx = 60; q.by = 130; q.grip = q.grip2 = -.6f; const float span = 236, sp = 560; const int N = 28; stiff = 260; Sfx("howl", .7f, .7f);
            for (int v = 0; v < n; v++)
            {
                float down = In(bead.cx, 20), X0 = Fwd(20), warn = v == 0 ? .95f : .7f; tele = warn; for (float X = down - 8 * span; X < Hi; X += span) if (X > Lo + 10 && (X - X0) * f > 50) WarnFloor(X - 34, 68, warn, 50); float Path(float X) { float up = 26 + 150 * Abs(Sin(PI * (X - down) / span)), near = Mathf.Clamp01(Abs(X - X0) / 90); return Lerp(BodyY, GY - up, Ease(near)); }
                int off = v % 2 * N; float launch = age + warn / speedMul; var old = flock; flock = i => { int k = i - off; if (k < 0 || k >= N) return old?.Invoke(i); float s = (age - launch) * sp - k * 17; if (s < 0) return age > launch - .5f ? Chest + new Vector2(Cos(i * 2.4f + age * 4) * 26, Sin(i * 2.4f + age * 4) * 30) : (Vector2?)null; float X = X0 + f * s; return X < Lo - 60 || X > Hi + 60 ? (Vector2?)null : new Vector2(X, Path(X)); };
                for (float t = 0; t < warn; t += F) { if (v > 0) Bite(); yield return null; } Sfx("buzz", 1, .8f); float T = Min(((f > 0 ? Hi - X0 : X0 - Lo) + N * 17) / sp, v == n - 1 ? 9 : .95f); for (float t = 0; t < T; t += 1 / 60f) { Bite(); yield return null; }
            }
            flock = null; stiff = 60; q.ribs = .7f; q.sq = .8f; q.lean = 18; q.head = -.6f; q.hx = 90; q.hy = 16; q.bx = 116; q.by = 16; yield return .9f; Rest(); yield return .1f;
        }
        static readonly Vector2[] Fist = MakeHand();
        /// 96 places in the shape of a hand with its fingers down: four fingers of seventeen, a palm of twenty-eight. x in finger-gaps, y in px above the fingertips.
        static Vector2[] MakeHand() { var o = new Vector2[96]; for (int i = 0; i < 68; i++) { int f = i / 17, k = i % 17; o[i] = new Vector2(f - 1.5f + (k == 0 ? 0 : (k % 2 * 2 - 1) * .1f), k * 12.5f + (f == 1 || f == 2 ? 0 : 14)); } for (int i = 0; i < 28; i++) { float a = i * 2.4f, r = Mathf.Sqrt((i + .5f) / 28); o[68 + i] = new Vector2(Mathf.Cos(a) * r * 1.7f, 244 + Mathf.Sin(a) * r * 44); } return o; }
        IEnumerator Hand()
        {   // the whole swarm makes a hand as big as the hall, and does what his does. The gaps between its fingers are wide enough to stand in
            FacePlayer(); int side = cx < Mid ? -1 : 1; yield return Leap(Px(side) - side * 30, .5f, 150); facing = -side; q.ribs = 1.4f; q.lean = -16; q.head = 1; q.hx = 60; q.hy = 230; q.grip = -.8f; q.bx = 60; q.by = 30; rate = 6; Sfx("howl", 1, .6f); const float gap = 132; float hx = In(bead.cx, 200), up = 210; flock = i => new Vector2(hx + Fist[i].x * gap, GY - 12 - up - Fist[i].y); stiff = 46; int n = phase == 2 ? 2 : 3;
            for (float t = 0; t < .8f; t += F) { hx = Lerp(hx, In(bead.cx, 200), .06f); yield return null; }
            for (int i = 0; i < n; i++)
            {
                float T = i == 0 ? .8f : .66f, X0 = hx, X1 = Clamp(bead.cx + (Roll(.5f) ? .5f : -.5f) * gap, Lo + 1.5f * gap - 30, Hi - 1.5f * gap + 30); tele = T; for (int k = 0; k < 4; k++) Warn(X1 + (k - 1.5f) * gap - 27, GY - 230, 54, 230, T); Sfx("warn", .8f); q.hy = 246; q.wrist = -40; q.grip = -1; stiff = 90; for (float t = 0; t < T; t += F) { float k = t / T; hx = Lerp(X0, X1, Ease(k * 1.6f)); up = 210 + 40 * Ease(k); if (DistX() > 230) x += DirTo() * 190 * F; yield return null; }
                rate = 40; slow = 18; q.hx = 130; q.hy = 20; q.wrist = 24; q.grip = .1f; q.lean = 22; q.sq = .6f; stiff = 700; Sfx("dash", 1.1f, .6f); for (float t = 0; t < .13f; t += F) { up = Lerp(250, 0, t / .13f); yield return null; } up = 0; Sfx("slam", 1.5f, .7f); Shake(11, .35f); g.cam.Kick(0, 8); for (int k = 0; k < 4; k++) { float X = X1 + (k - 1.5f) * gap; fx.Dust(X, GY, 8, look.dust, 320); fx.Bits(X, GY - 6, 5, Pick(Lint, Acid), 300, -1.57f, 1.4f); }
                for (float t = 0; t < .2f; t += F) { for (int k = 0; k < 4; k++) hits.Add(new Box(X1 + (k - 1.5f) * gap - 23, GY - 226, 46, 226)); yield return null; }
                rate = 9; slow = 7; stiff = 80; q.hx = 60; q.hy = 230; q.wrist = 0; q.grip = -.8f; q.lean = -16; q.sq = 0; for (float t = 0; t < .34f; t += F) { up = 210 * Ease(t / .34f); if (DistX() > 230) x += DirTo() * 190 * F; yield return null; }
            }
            flock = null; stiff = 60; q.ribs = .8f; q.sq = .9f; q.lean = 22; q.head = -.8f; q.hx = 110; q.hy = 14; q.bx = 130; q.by = 14; yield return 1.15f; Rest(); yield return .1f;
        }

        // ----------------------------------------------------------------- under the rug
        class Arm { public Transform t; public Transform[] claws; public float x, age, up, life, flip; } readonly List<Arm> hands = new List<Arm>(); float under;
        void Up(float X) { var t = Kit.Node("reach", g.actors); var r = new Rig(t, "boss/lintking.reach", Art.Actor + 1); var l = new List<Transform>(); foreach (var s in r.root.GetComponentsInChildren<SpriteRenderer>()) if (s.name.EndsWith("claw")) l.Add(s.transform); t.localScale = new Vector3(1, .02f, 1); t.position = U.W(X, GY + 6); hands.Add(new Arm { t = t, flip = Pick(-1, 1), claws = l.ToArray(), x = X, up = .11f, life = .85f }); Sfx("burst", .9f, .8f); Sfx("slash", .7f, .7f); Shake(5, .2f); fx.Dust(X, GY, 10, look.dust, 320); Fuzz(X, GY - 10, 10, 420, -1.57f, 1); }
        IEnumerator Under()
        {   // lets himself down through the floor. A swelling runs under it to where Bead is, and a hand comes up out of the swelling
            FacePlayer(); slow = 9; q.sq = 2.4f; q.lean = 28; q.head = -1; q.hx = 60; q.bx = 90; q.hy = q.by = 4; soft = true; Sfx("rustle", 1.2f, .5f); humpX[0] = cx; humpTo[0] = 30; for (float t = 0; t < .5f; t += F) { if (Roll(.7f)) fx.Dust(cx + Rand(-60, 60), GY, 1, look.dust, 160); under = Ease(t / .5f); yield return null; } gone = true; hittable = harmful = false; int n = phase == 1 ? 3 : 4;
            for (int i = 0; i < n; i++)
            {
                float hunt = i == 0 ? .6f : .36f; humpTo[0] = 30; for (float t = 0; t < hunt || Abs(bead.cx - humpX[0]) > 70 && t < hunt + .7f; t += F) { float sp = 470 * F; humpX[0] = In(humpX[0] + Clamp(bead.cx + bead.m.vx * .15f - humpX[0], -sp, sp), 40); if (Roll(.5f)) fx.Dust(humpX[0], GY - 14, 1, look.dust, 90); if ((int)(t * 8) != (int)((t - F) * 8)) Sfx("rustle", .5f, .7f); yield return null; }
                float X = humpX[0], T = phase == 4 ? .46f : .54f; bool three = phase > 1 && i % 2 == 1; bool Fits(float at) => at > Lo + 30 && at < Hi - 30; Warn(X - 40, GY - 150, 80, 150, T); if (three) foreach (int s in new[] { -1, 1 }) if (Fits(X + s * 150)) Warn(X + s * 150 - 40, GY - 150, 80, 150, T); humpTo[0] = 46; for (float t = 0; t < T; t += F) { humpX[0] = X + Sin(t * 60) * 2; yield return null; }
                humpTo[0] = 12; Up(X); if (three) foreach (int s in new[] { -1, 1 }) if (Fits(X + s * 150)) Up(X + s * 150); for (float t = 0; t < .2f; t += F) { foreach (var o in hands) if (o.age < .3f) hits.Add(new Box(o.x - 34, GY - 142, 68, 142)); yield return null; }
            }
            // and then the rest of him
            float to = In(bead.cx + (bead.cx < Mid ? 1 : -1) * 170, 90); humpTo[0] = 34; while (Abs(to - humpX[0]) > 6) { humpX[0] += Clamp(to - humpX[0], -620 * F, 620 * F); if (Roll(.6f)) fx.Dust(humpX[0], GY - 14, 1, look.dust, 90); yield return null; }
            Warn(to - 66, GY - 200, 132, 200, .6f); humpTo[0] = 56; Sfx("rustle", 1.2f, .45f); yield return .6f; humpTo[0] = 0; x = to - w / 2; y = GY - h; FacePlayer(); gone = false; under = 0; p.sq = 2; p.lean = 0; p.hx = 40; p.hy = 120; p.bx = 60; p.by = 130; rate = 20; slow = 16; q.sq = -.25f; q.lean = -16; q.head = 1; q.hx = 90; q.hy = 236; q.bx = 120; q.by = 246; q.grip = q.grip2 = -.8f; Sfx("burst", 1.3f, .7f); Shake(9, .35f); Fuzz(cx, GY - 20, 30, 560, -1.57f, 1.4f); Squash(.75f, 1.25f);
            for (float t = 0; t < .16f; t += F) { hits.Add(new Box(cx - 60, GY - 196, 120, 196)); yield return null; } soft = false; hittable = harmful = true; yield return .3f; slow = 9; q.sq = .8f; q.lean = 22; q.head = -.5f; q.hx = 110; q.hy = 14; q.bx = 130; q.by = 14; yield return .9f; Rest(); yield return .1f;
        }

        float lumps; IEnumerator Shed()
        {   // lumps run down under his skin and out at the hand
            FacePlayer(); q.head = -.6f; q.lean = 12; q.hx = -60; q.hy = 130; q.grip = 1; rate = 6; lumps = 1; Sfx("rustle", 1.1f, .6f); tele = .7f; yield return .7f; int n = phase == 1 ? 3 : 4; rate = 34; q.hx = 170; q.hy = 170; q.grip = -1; q.lean = 14; Sfx("throw", 1.2f, .7f); lumps = 0; bool born = false; float X0 = Fwd(90), Y0 = By - 190; const float G = 1100;
            for (int i = 0; i < n; i++) { float X = In(bead.cx + (i - (n - 1) / 2f) * 130, 30), T = .85f + i * .1f; var v = ArcVel(X0, Y0, X, GY - 14, T, G); WarnFloor(X - 26, 52, T * speedMul, 32); bool page = !born && Court < (phase > 1 ? 2 : 1) && Abs(X - bead.cx) > 60; if (page) born = true; Fire(X0, Y0, v.x, v.y, new Opt { gravity = G, art = "shot/lintking_clot", r = 15, life = 3, noScale = true, color = "#ffffff", onDie = s => { Fuzz(s.cx, GY - 12, 8, 260, -1.57f, 2); Sfx("drop", .6f, .8f); if (page && mode == "fight") { var m = Summon(Page, Mathf.FloorToInt(In(s.cx, 30) / 32), Mathf.FloorToInt((GY - 1) / 32)); if (m != null) m.facing = DirTo(); } } }); }
            yield return .5f; Rest(); yield return .35f;
        }

        IEnumerator Curtain()
        {   // goes up into the dark, and lets his hair down: first one half of the hall, then the other. Then himself
            FacePlayer(); slow = 9; q.sq = 1; q.lean = 10; q.hy = q.by = 10; tele = .5f; yield return .5f; noPhysics = air_ = soft = true; Sfx("leap", 1.2f, .6f); q.hx = 60; q.hy = 250; q.bx = 90; q.by = 260; q.sq = -.2f; q.lean = -6; Fuzz(cx, GY - 10, 18, 380, -1.57f, 2); float y0 = y, yT = Top - 230; for (float t = 0; t < .42f; t += F) { y = Lerp(y0, yT, Ease(t / .42f)); yield return null; } gone = true; hittable = harmful = false; Sfx("rustle", 1.2f, .5f);
            const float lane = 104; int L = Mathf.Min(hairs.Length, Mathf.FloorToInt(arena.w / lane)); float start = Mid - (L - 1) * lane / 2, drop = GY - Top, full = drop / 256; for (int v = 0; v < 3; v++)
            {
                float T = v == 0 ? .95f : .75f; for (int i = v % 2; i < L; i += 2) Warn(start + i * lane - 25, Top, 50, drop, T); Sfx("warn", .8f); for (float t = 0; t < T; t += F) { for (int i = v % 2; i < L; i += 2) { hairs[i].enabled = true; hairs[i].transform.position = U.W(start + i * lane + Sin(age * 5 + i) * 3, Top - 6); hairs[i].transform.localScale = new Vector3(1.3f, full * .16f * Ease(t / T), 1); } yield return null; }
                Sfx("whip", 1.2f, .6f); Sfx("slam", .8f, 1.1f); Shake(6, .25f); bool hit = false; for (float t = 0; t < .5f; t += F) { float k = t < .1f ? t / .1f : 1 - Ease((t - .24f) / .26f); bool now = !hit && t > .08f; hit |= now; for (int i = v % 2; i < L; i += 2) { float X = start + i * lane; hairs[i].transform.position = U.W(X + Sin(t * 30 + i) * 3 * (1 - t), Top - 6); hairs[i].transform.localScale = new Vector3(1.3f, full * Max(.02f, k), 1); if (t < .26f) hits.Add(new Box(X - 19, Top, 38, drop * k)); if (now) fx.Dust(X, GY, 4, look.dust, 220); } yield return null; } for (int i = v % 2; i < L; i += 2) hairs[i].enabled = false;
            }
            float tx = In(bead.cx, 90); var mark = Warn(tx - 90, GY - 70, 180, 70, 1); for (float t = 0; t < .6f; t += F) { tx = In(Lerp(tx, bead.cx, .12f), 90); mark.box.x = tx - 90; yield return null; } yield return .2f; gone = false; x = tx - w / 2; q.sq = .3f; q.lean = 26; q.hx = 90; q.hy = 10; q.bx = 110; q.by = 10; p.hy = p.by = 10; FacePlayer(); for (float t = 0; t < .2f; t += F) { float k = t / .2f; y = Lerp(yT, GY - h, k * k); yield return null; }
            y = GY - h; vy = 0; noPhysics = air_ = false; Sfx("slam", 1.6f, .7f); Shake(12, .4f); g.cam.Kick(0, 9); g.HitStop(.05f); Zone(tx - 86, GY - 66, 172, 66, .13f); fx.Dust(tx - 50, GY, 14, look.dust, 380); fx.Dust(tx + 50, GY, 14, look.dust, 380); Fuzz(tx, GY - 20, 24, 480, -1.57f, 2.6f); Squash(1.35f, .65f); soft = false; hittable = harmful = true; slow = 18; q.sq = 1.1f; q.lean = 28; q.head = -1; q.hx = 130; q.bx = 150; yield return 1.2f; Rest(); yield return .1f;
        }

        // ----------------------------------------------------------------- the last act
        IEnumerator Fling()
        {   // from pillar to pillar through the place where Bead is, claws first
            int s = cx < bead.cx ? -1 : 1; for (int i = 0; i < 3; i++)
            {
                float up = i == 1 ? 200 : 150, x0 = cx, b0 = By, X = Px(s) - s * 10; noPhysics = air_ = soft = true; facing = Abs(X - cx) > 30 ? (X < cx ? -1 : 1) : -s; rate = 16; q.lean = 14; q.sq = .3f; q.hx = 110; q.hy = 170; q.bx = 130; q.by = 180; Sfx("leap", .8f, .8f); for (float t = 0; t < .36f; t += F) { float k = t / .36f; x = Lerp(x0, X, k) - w / 2; y = Lerp(b0, GY - up, k) - 160 * k * (1 - k) - h; yield return null; }
                facing = -s; x = Clamp(X - w / 2, Lo, Hi - w); y = GY - up - h; Sfx("clink", .8f, .7f); fx.Dust(X, By - 80, 4, look.dust, 120); int f = facing; float T = i == 0 ? .66f : .54f; var A = new Vector2(cx, By); var to = new Vector2(In(bead.cx + f * 120, 60), GY); if ((to.x - A.x) * f < 200) to.x = In(A.x + f * 200, 60); tele = T; WarnLine(A.x, A.y - 60, to.x, GY - 34, 78, T); q.lean = -18; q.sq = .9f; q.head = .7f; q.hx = -60; q.hy = 150; q.bx = -20; q.by = 190; q.grip = q.grip2 = -.8f; for (float t = 0; t < T; t += F) { x = A.x - w / 2 + Sin(t * 60); yield return null; }
                Sfx("dash", 1.2f, .8f); Sfx("slash", 1, .7f); rate = 44; slow = 18; q.lean = 32; q.sq = .4f; q.head = -.2f; q.hx = 170; q.hy = 90; q.bx = 176; q.by = 110; q.grip = q.grip2 = -.2f; g.cam.Kick(f * 5, 0); float D = (to - A).magnitude, dur = D / 1150; for (float t = 0; t < dur; t += F) { float k = t / dur; x = Lerp(A.x, to.x, k) - w / 2; y = Lerp(A.y, to.y, k) - h; hits.Add(new Box(cx - 40 + f * 30, By - 104, 80, 92)); if (Roll(.7f)) fx.Fluff(cx - f * 50, By - 70, 1, Lint, 160, f > 0 ? PI : 0, .8f, .3f, .7f); yield return null; }
                Trail("shot/lintking_rake", cx + f * 40, GY - 50, .34f, .3f, 10); x = to.x - w / 2; Land(.9f); q.sq = .7f; q.lean = 22; q.hx = 130; q.hy = 14; q.bx = 140; q.by = 14; yield return i == 2 ? .85f : .16f; s = f;
            }
            Rest(); yield return .08f;
        }

        // ================================================================= the puppet
        /// A painting on a soft sheet: whoever draws it says where each point of the cloth goes. Points are in units from its pivot, as drawn.
        class Cloth
        {
            readonly Mesh mesh; readonly MeshRenderer r; readonly Vector3[] rest, now; readonly Material paint, flash;
            public Cloth(LintKing k, string name, int nx, int ny)
            {
                var src = k.parts[name][0]; var sp = src.sprite; float ppu = sp.pixelsPerUnit, W = sp.rect.width / ppu, H = sp.rect.height / ppu, X = sp.pivot.x / ppu, Y = sp.pivot.y / ppu; rest = new Vector3[(nx + 1) * (ny + 1)]; now = new Vector3[rest.Length]; var uv = new Vector2[rest.Length]; var col = new Color[rest.Length]; var tri = new List<int>();
                for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { int v = j * (nx + 1) + i; uv[v] = new Vector2(i / (float)nx, j / (float)ny); rest[v] = new Vector3(uv[v].x * W - X, uv[v].y * H - Y); col[v] = Color.white; if (i < nx && j < ny) tri.AddRange(new[] { v, v + nx + 1, v + 1, v + 1, v + nx + 1, v + nx + 2 }); }
                mesh = new Mesh(); mesh.MarkDynamic(); mesh.vertices = rest; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri.ToArray(); paint = Art.TexMat(A_ + name); flash = new Material(Art.Flash) { mainTexture = paint.mainTexture }; r = Art.Mesh(k.rig.root, mesh, paint, src.sortingOrder, "cloth"); src.enabled = false;
            }
            public void Show(bool on, bool lit) { if (r.enabled != on) r.enabled = on; r.sharedMaterial = lit ? flash : paint; }
            public void Bend(System.Func<Vector3, Vector3> f) { for (int i = 0; i < rest.Length; i++) now[i] = f(rest[i]); mesh.vertices = now; mesh.RecalculateBounds(); }
            public void Kill() { if (r) Kit.Kill(r.gameObject); Object.Destroy(mesh); Object.Destroy(flash); }
        }
        readonly Cloth train, back; float drag, rise, px_, py_, dragV;
        static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        static Vector2 P2(float X, float Y) => new Vector2(X, Y);
        void Set(string n, int i, Vector2 at, float rot, float kx = 1, float ky = 1) { var t = parts[n][i].transform; t.localPosition = at; t.localRotation = Quaternion.Euler(0, 0, rot); t.localScale = new Vector3(kx, ky, 1); }
        /// Lay a limb (drawn pointing left from its joint, `len` long) from a to b.
        float Bone(string n, int i, Vector2 a, Vector2 b, float len) { var d = b - a; float r = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 180; Set(n, i, a, r, Mathf.Clamp(d.magnitude / len, .7f, 1.45f)); return r; }
        /// Where the elbow or knee goes. side > 0 bends it counter-clockwise of the line from a to c.
        static Vector2 Joint(Vector2 a, Vector2 c, float l1, float l2, float side) { var d = c - a; float D = d.magnitude, st = Mathf.Max(1, D / (l1 + l2) * 1.002f); l1 *= st; l2 *= st; D = Mathf.Max(D, Mathf.Abs(l1 - l2) + .05f); float w = Mathf.Acos(Mathf.Clamp((D * D + l1 * l1 - l2 * l2) / (2 * D * l1), -1, 1)) * Mathf.Rad2Deg; return a + Rot(d.normalized * l1, w * side); }
        void Arms(int i, Vector2 S, Vector2 H, float grip, float wrist, float shake)
        {
            H += P2(shake, 0); if (!air_) H.y = Mathf.Max(H.y, .5f); var e = Joint(S, H, 2.2f, 2.35f, 1); if (e.y < .5f) e.y = .5f; Bone("uarm", i, S, e, 2.2f); float fa = Bone("farm", i, e, H, 2.4f), pa = fa - wrist, down = H.y < 1 && !air_ ? Mathf.Clamp01(1.2f - H.y) : 0; pa = Mathf.LerpAngle(pa, 22, down * .8f); Set("palm", i, H, pa);
            for (int k = 0; k < 4; k++) { float u = k - 1.5f, spread = Lerp(13, 21, Mathf.Clamp01(-grip)); var at = H + Rot(P2(-.36f, -u * .17f), pa); float a = pa + u * spread + grip * 26 + Sin(age * 2.3f + k * 1.3f + i) * 3 * (tele > 0 ? 2.4f : 1); if (!air_) for (int n = 0; n < 14 && at.y + Rot(P2(-1.52f, -.25f), a).y < .02f; n++) a -= 5; Set("claw", i * 4 + k, at, a, .92f - Mathf.Abs(u) * .05f, .92f); }
        }
        protected override void Draw(float dt)
        {
            if (rig == null || parts.Count == 0) return; Scenery(dt); bool lit = flashT > 0, dying = mode == "dying"; foreach (var kv in parts) foreach (var r in kv.Value) r.enabled = !gone; if (loose) parts["crown"][0].enabled = false; parts["train"][0].enabled = parts["back"][0].enabled = false; parts["frame"][0].enabled = bare && !gone; parts["skirt"][0].enabled = !bare && !gone; train.Show(!gone && !bare, lit); back.Show(!gone && !bare, lit);
            Color far = new Color(.62f, .6f, .66f); foreach (var n in new[] { "uarm", "farm", "palm", "thigh", "shin", "foot" }) parts[n][0].color = far; for (int i = 0; i < 4; i++) parts["claw"][i].color = far;
            var root = rig.root; float sc = swell * (bare ? .96f : 1); root.localScale = new Vector3(sc * (1 + under * .45f), sc * (1 - under * .9f), 1);   // he goes down into the floor like something melting
            // how fast he goes, forward and up, in units: hair lags behind it
            float vx_ = (cx - px_) / 32 / dt * facing, vy_ = -(By - py_) / 32 / dt; px_ = cx; py_ = By; if (Abs(vx_) > 60) vx_ = 0; if (Abs(vy_) > 60) vy_ = 0; dragV += ((Mathf.Clamp(vx_ / 15, -1, 1.3f) - drag) * 70 - dragV * 9) * dt; drag += dragV * dt; rise += (Mathf.Clamp(vy_ / 16, -1.2f, 1.1f) - rise) * U.Damp(6, dt);
            float br = Sin(age * 1.7f), shk = tele > 0 ? Sin(age * 46) * .025f : 0, step = rig.going * (air_ ? 0 : 1), w = rig.walk * 1.05f, sq = p.sq, lean = p.lean + br * 1.1f + drag * 5;
            var hip = P2(.8f - p.lean * .012f, 2.35f - sq * .82f + br * .03f + step * Abs(Sin(w)) * .12f); Vector2 On(float X, float Y) => hip + Rot(P2(X, Y * (1 + br * .008f)), lean);
            Set("back", 0, hip, lean); Set("frame", 0, hip, lean); var heart = On(-.45f, 1.28f); float beat = 1 + Mathf.Pow(Mathf.Max(0, Sin(age * (4 + phase))), 6) * .13f, big = .36f + p.ribs * .2f + (bare ? .16f : 0); Set("sac", 0, heart, Sin(age * 2) * 6, beat * (.82f + p.ribs * .14f), beat * (.82f + p.ribs * .14f)); Set("sac.glow", 0, heart, 0, big, big); parts["sac.glow"][0].color = Color.white.A(Mathf.Clamp01(.4f + p.ribs * .35f + (bare ? .2f : 0)));
            for (int i = 0; i < 4; i++) { float u = i - 1.5f, o = p.ribs; Set("rib", i, On(.14f, 1.98f - i * .4f), lean + u * (4 + o * 25) + Sin(age * 1.7f + i * .4f) * (1.6f + o * 2), (.86f - i * .06f) * (1 + o * .3f), .86f); }
            Set("skirt", 0, On(-.02f, .1f), lean * .3f + drag * 16 + Sin(age * 1.4f) * 2, 1, Mathf.Clamp(hip.y / 2.3f, .45f, 1.05f));
            // the head hangs; when it lifts, it lifts late
            var neck = On(-1.42f, 2.86f) + P2(-p.head * .1f, p.head * .3f); float head = lean * .3f - p.head * 17 + Sin(age * 1.1f) * 2.2f + (tele > 0 ? Sin(age * 37) * 1.4f : 0) + (stunned ? Sin(age * 5) * 4 : 0) - drag * 6; Vector2 Up_(float X, float Y) => neck + Rot(P2(X, Y), head);
            Set("head", 0, neck, head); Set("crown", 0, Up_(-.36f, .72f), head * .9f + 6); var gaze = rig.look * .035f; float open = stunned || dying ? .2f : rig.Time % 5.3f < .12f ? .1f : tele > 0 ? 1.15f : 1; Set("eye1", 0, Up_(-.9f, .02f) + gaze, head * .5f, 1, open); Set("eye2", 0, Up_(-.66f, .05f) + gaze, head * .5f, 1, open); Set("eyes.glow", 0, Up_(-.78f, .03f), 0, .42f, .42f); parts["eyes.glow"][0].color = Color.white.A((tele > 0 ? .85f : .4f) * Mathf.Clamp01(open));
            float Hangs(int i) => -head * .1f + drag * (22 + i * 6) + Sin(age * (1.3f + i * .23f) + i * 2) * 3.5f + p.flare * Sin(age * 30 + i) * 5; float stretch = 1 + Mathf.Clamp(rise, -1, 1) * .12f; Set("veil0", 0, Up_(-.98f, .3f), Hangs(0), 1, stretch); Set("veil1", 0, Up_(-.1f, .1f), Hangs(1), 1, stretch); Set("veil2", 0, Up_(-.42f, .36f), Hangs(2), 1, stretch);
            // legs
            var f1 = P2(-.05f - Mathf.Clamp01(sq) * .35f, .27f); var f2 = P2(1.45f + Mathf.Clamp01(sq) * .3f, .27f); f1 += P2(-Sin(w) * .55f * step, Mathf.Max(0, Cos(w)) * .4f * step); f2 += P2(Sin(w) * .55f * step, Mathf.Max(0, -Cos(w)) * .4f * step); if (air_) { f1 = hip + P2(-.35f + Sin(age * 5) * .12f, -1.95f); f2 = hip + P2(.75f - Sin(age * 5) * .12f, -1.8f); } var h1 = hip + P2(-.2f, .05f); var h2 = hip + P2(.3f, .05f); var k1 = Joint(h1, f1, 1.4f, 1.42f, -1); var k2 = Joint(h2, f2, 1.4f, 1.42f, -1); Bone("thigh", 1, h1, k1, 1.37f); Bone("shin", 1, k1, f1, 1.4f); Bone("thigh", 0, h2, k2, 1.37f); Bone("shin", 0, k2, f2, 1.4f); Set("foot", 1, f1, air_ ? 30 : 0); Set("foot", 0, f2, air_ ? 34 : 0);
            // arms: on his knuckles when he walks
            float gait = step * (q.hy < 40 && q.by < 40 ? 1 : 0); var H1 = P2(-p.hx / 32, p.hy / 32) + P2(Sin(w) * 1.1f, Mathf.Max(0, -Cos(w)) * 1.1f) * gait; var H2 = P2(-p.bx / 32, p.by / 32) + P2(-Sin(w) * 1.1f, Mathf.Max(0, Cos(w)) * 1.1f) * gait; Arms(1, On(-.72f, 2.72f), H1, p.grip, p.wrist, shk); Arms(0, On(-1.05f, 2.8f), H2, p.grip2, p.wrist2, -shk);
            if (!bare && !gone)
            {
                // things move about under the skin: slow ones always, and faster when he calls them
                back.Bend(v => { Vector2 o = v; for (int i = 0; i < 4; i++) { float s = Mathf.Repeat(age * (.13f + i * .05f) + i * .29f, 1), a = Lerp(.1f, 2.5f, s); var c = P2(.15f + Mathf.Sin(a) * .85f + Mathf.Sin(age * (1.3f + lumps * 4) + i * 2) * .12f, .5f + 2.9f * (1 - Mathf.Cos(a * .9f)) * .56f); var d = o - c; o += d * (Mathf.Sin(s * PI) * (.36f + lumps * .16f) * Mathf.Exp(-d.sqrMagnitude / .16f)); } float up = Mathf.Clamp01(v.y / 3); o += P2(-drag * .16f * up * up, br * .05f * up + p.flare * Mathf.Sin(age * 40 + v.y * 5) * .02f); return hip + Rot(o, lean); });
                var C = On(.12f, 2.95f); float floor = air_ || By < GY - 8 ? -60 : .1f, t0 = age * 1.3f, dr = drag, ri = rise, fl = p.flare; train.Bend(v =>
                {
                    float d = Mathf.Sqrt(v.x * v.x + v.y * v.y), k = Mathf.Min(1.2f, d / 6), a = (Mathf.Sin(t0 - d * .8f) * 3.4f + Mathf.Sin(t0 * 1.7f - d * 1.3f + 2) * 1.6f) * k + dr * 24 * k - ri * 30 * k + fl * (12 * k + Mathf.Sin(age * 34 + d * 3) * 1.4f) + lean * .35f * (1 - k); var o = C + Rot(P2(v.x * (1 + Mathf.Max(0, dr) * .1f), v.y * 1.1f), a);
                    if (o.y < floor + 1) { float u = (o.y - floor) / .25f, sf = u > 12 ? o.y : floor + .25f * Mathf.Log(1 + Mathf.Exp(u)); o.x += (sf - o.y) * .34f; o.y = sf; } return new Vector3(o.x, o.y, 0);
                });
            }
            foreach (var m in moths) { bool on = m.on && m.k > .02f; m.r.enabled = on; if (!on) continue; m.r.transform.position = U.W(m.at.x, m.at.y); m.r.transform.rotation = Quaternion.Euler(0, 0, Mathf.Clamp(-m.v.x * .09f, -50, 50)); float fold = .25f + .75f * Abs(Sin(age * 17 + m.seed)); m.r.transform.localScale = new Vector3(fold, 1, 1) * ((mode == "fight" && flock != null ? 1.05f : .7f) * m.k); }
            float upA = Max(0, GY - By); shade.enabled = mode != "dying" && !gone; shade.transform.position = U.W(cx, GY + 1); shade.transform.localScale = new Vector3(1.8f, 1, 1) * Mathf.Lerp(1.05f, .55f, upA / 400); shade.color = Color.white.A(Mathf.Lerp(.9f, .5f, upA / 400));
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.t += dt; float f = m.t / m.life; if (f >= 1) { Kit.Kill(m.r.gameObject); marks.RemoveAt(i); continue; } m.r.color = Color.white.A(1 - f * f); m.r.transform.localScale = new Vector3(m.s.x * (1 + f * .08f), m.s.y * (1 - f * .25f), 1); }
        }
    }
}
