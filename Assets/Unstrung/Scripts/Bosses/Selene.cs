using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The Moon, coming apart into silver thread, reaching with long pale arms to string her last bead back on.
    /// The disc is her head and her halo; below it a gown falls to the floor and runs out into night. When she sinks, the head comes down and the shoulders arch up behind it.
    /// She is never long in one place: she wanes and comes up somewhere else in the sky, hangs by a thread as a crescent, or goes dark and is only a ring of light. The tide follows her up, and the fight climbs with it.
    /// Everything she does is gathering, and everything she gathers spills. Touching her does no harm unless she is falling; her hands do.
    [BossId("selene")]
    public class Selene : Boss
    {
        const float R = 86, Mid = 3.75f, S_ = R / 132f; static readonly Color Silver = Palette.Css("#dee6ff"), Warm = Palette.Css("#fff0c4"), Ink = Palette.Css("#070616");
        class Hand
        {
            public Cloth back, sleeve, over; public Wing wing; public Vector3 el;
            public int s; public float x, y, rate = 5, open = .5f, rot = PI / 2, slam, glow; public float? tx, ty; public bool harm, rest, crescent, press;
            public SpriteRenderer[] pic; public Transform t; public Rig rig; public readonly Cloth[] f = new Cloth[5]; public SpriteRenderer halo, moon; public float openC = .5f, pressC, rotC = PI / 2, X, Y;
            public void Aim(float X, float Y, float r) { tx = X; ty = Y; rate = r; }
        }
        class Gem { public float a, w = .6f, r = R + 58, x, y, tx, ty, rate = 7; public bool free; public int slot = -1; public SpriteRenderer sr; }
        class Pool { public float x, w, t, max; public SpriteRenderer sr; } class Mark { public bool pin; public float x, y, t, max; public SpriteRenderer sr; }
        class Veil { public LineRenderer l; public float a, len, ph; }
        readonly Hand[] hands; readonly List<Gem> beads = new List<Gem>(); readonly List<Pool> pools = new List<Pool>(); readonly List<Mark> marks = new List<Mark>(); readonly List<Veil> veil = new List<Veil>(); readonly List<Strand> lines = new List<Strand>();
        float floorRef, eyeOpen, eyeC, third, thirdC, shadow = .86f, shadowTo = .86f, dim, dimTo, weep, weepC, open, pull, mouth, mouthC, frown, frownC, unravel, tilt, blinkT = 3, tfT, svx, shownX, endK, rate = 1; int crack, count; bool again; bool hold, harmless, pulling, lifted; Vector2? clasp; class Reel { public float t; public Hand h; } Reel reel;

        public Selene(Game g, Marker m) : base(g, m, new BossCfg { id = "selene", music = "boss_selene", w = 240, h = 240, air = true, glints = 300, staged = true, meet = 7.6f, introTime = 1.9f, stagger = 240, staggerWindow = 2.4f, staggerTime = .95f, warn = Palette.Css("#d3c6ff"), scale = S_ })
        {
            if (dead) return; noPhysics = true; faceTurns = false; floorRef = groundY; SetC(Clamp(cx, arena.x + 200, arena.x + arena.w - 200), RestY()); Jumped(); G0 = groundY; tideY = tideTo = G0 + 110; trigger = new Box(cx - 390, arena.y, 780, arena.h);
            hands = new[] { MakeHand(-1), MakeHand(1) }; if (rig != null) Collect(); Dress(); Shapes(); dark = Art.Put(g.actors, "fx/white", Art.Actor - 2, default, 1, 0, false); dark.transform.localScale = new Vector3(60, 40, 1); dark.color = Color.clear; claspPic = Art.Put(g.actors, "boss/selene.clasp", Art.Actor + 13); claspPic.enabled = false; yarn = Art.Thread(g.actors, .1f, Art.Actor + 14); yarn.sharedMaterial = Thread; yarn.positionCount = 2; yarn.enabled = false;
            for (int i = 0; i < 3; i++) { dizzy[i] = Art.Put(g.actors, "shot/selene_star", Art.Actor + 15, default, .3f, 0, false); dizzy[i].enabled = false; } if (room.look == "cradle") foreach (var q in g.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "cradle/moon") { sky = q; skyHome = q.transform.localPosition; }
        }

        // ================================================================= where she is
        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float RestY() => Clamp(floorRef - 316, arena.y + R * .8f, GY - R - 170); float LowY => GY - R + 2; void SetC(float X, float Y) { x = X - w / 2; y = Y - h / 2; }
        static float Ease(float t) => t < .5f ? 2 * t * t : 1 - 2 * (1 - t) * (1 - t); float TopY => Max(arena.y + 10, -(g.cam.pos.y + g.cam.HalfH) * 32 - 30);
        protected override Box BodyBox() { const float r = R * .8f; return new Box(cx - r, cy - r, r * 2, r * 2); }
        static Box HandBox(Hand h) { float c = Cos(h.rot); return Abs(c) > .7f ? new Box(h.x + c * 16 - 62, h.y - 34, 124, 68) : new Box(h.x - 42, h.y - 36, 84, 70); }
        public override IEnumerable<Box> HurtBoxes() { if (mode != "fight") yield break; if (vis < .55f || form == 2) yield break; if (form == 1) { yield return new Box(cx - 58, cy - 58, 116, 116); yield break; } yield return BodyBox(); if (bow < .5f) for (int i = 0; i < 3; i++) { var q = Sim(Vector3.Lerp(sho + Vector3.down * .7f, waist, i / 2.4f)); yield return new Box(q.x - 27, q.y - 25, 54, 50); } foreach (var h in hands) if (h.rest) yield return HandBox(h); }
        public override IEnumerable<Box> HitBoxes() { if (harmless || mode != "fight") yield break; if (blade) yield return new Box(cx - 50, cy - 50, 100, 100); if (falling) yield return new Box(cx - 80, cy - 74, 160, 150); if (open <= 0 && !stunned && form == 0 && vis > .7f && shed == 0) yield return new Box(cx - R * .62f, cy - R - 14, R * 1.24f, R * .26f); /* the pins of her crown: nobody rides the moon */ foreach (var h in hands) if (h.harm) yield return HandBox(h); foreach (var q in hits) yield return q; }

        public override void Step(float dt)
        {
            if (mode == "transform") { Transform_(dt); return; } base.Step(dt); if (dead) return; Changing(dt); Animate(dt); Hang(dt); Tides(dt); if (mode is "fight" && form != 2) g.cam.foe = new Vector2(cx, cy - (lifted ? 60 : 84));
            if (mode == "dying") { endK = Mathf.Clamp01(dieT / 2); SetC(cx, cy + (LowY - 40 - cy) * dt * .8f); if (dieT > .8f && !ebbed) { ebbed = true; Unstage(); } if (dieT < 2.6f) g.cam.focus = new Vector2(cx, Min(cy, GY - 170)); if (Rnd() < .7f) { float a = Rand(-PI, 0); fx.Spark(cx + Cos(a) * R, cy + Sin(a) * R, 1, Silver, 200, a, 1, .14f, .9f); } if (dieT > 2.1f && rig != null) { rising = rig; rig = null; } }
        }
        void Animate(float dt)
        {
            if (bead.m.grounded) floorRef = bead.m.b.y + bead.m.b.h; if (mode == "fight" && !hold) { float k = U.Damp(1.1f, dt); SetC(Lerp(cx, Clamp(bead.cx, L0 + R + 30, L1 - R - 30), k), Lerp(cy, RestY(), k)); }
            void E(ref float v, float to, float r) => v += (to - v) * U.Damp(r, dt); E(ref shadow, shadowTo, shadowRate); E(ref dim, dimTo, 2.5f); E(ref thirdC, third, 14); E(ref mouthC, Max(mouth, pulling ? 1 : 0), 10); E(ref frownC, stunned ? 0 : Max(frown, tele > 0 ? .8f : 0), 9); E(ref weepC, stunned ? 1 : weep, 5); E(ref eyeC, stunned ? .08f : eyeOpen, 9); weep = Max(0, weep - dt * .3f); open = Max(0, open - dt);
            foreach (var h in hands)
            {
                float tx = h.tx ?? cx + h.s * (R + 112 + Sin(anim * .9f + h.s) * 14), ty = h.ty ?? cy + 164 + Sin(anim * 1.3f + h.s * 2) * 16; if (h.rate > 0) { float k = Min(1, h.rate * dt); h.x += (tx - h.x) * k; h.y += (ty - h.y) * k; }
                h.glow = Max(0, h.glow - dt * 1.5f); if (h.tx == null && !h.harm) h.rot += (PI / 2 - h.s * .62f - h.rot) * Min(1, dt * 4);
            }
            foreach (var q in beads) { q.a += dt * q.w; float gx = q.free ? q.tx : cx + Cos(q.a) * q.r, gy = q.free ? q.ty : cy + Sin(q.a) * q.r * .55f, k = Min(1, dt * (q.free ? q.rate : 4)); q.x += (gx - q.x) * k; q.y += (gy - q.y) * k; }
            for (int i = marks.Count - 1; i >= 0; i--) if ((marks[i].t -= dt * speedMul) < 0) { Kit.Kill(marks[i].sr.gameObject); marks.RemoveAt(i); } for (int i = pools.Count - 1; i >= 0; i--) if ((pools[i].t -= dt * speedMul) < 0) { Kit.Kill(pools[i].sr.gameObject); pools.RemoveAt(i); }
            if (mode != "fight") return; if (Rnd() < .1f + crack * .08f) { float a = Rand(.4f, PI - .4f); if (vis > .6f && form == 0) fx.Spark(cx + Cos(a) * R * .97f, cy + Sin(a) * R * .97f, 1, Silver, 60, 1.57f, .6f, .1f, 1.1f); } if (unravel > 0 && vis > .6f && form == 0 && Rnd() < .25f) { float a = Rand(-PI, .3f); fx.Fluff(cx + Cos(a) * R, cy + Sin(a) * R, 1, Palette.Cotton, 90, a, 1, .2f, 1.1f); }
        }
        protected override void Think(float dt)
        {
            var b = bead.m; bool free = !bead.dead && b.mode != BeadMotor.Mode.Hook; if (pull > 0)
            {   // the tide: she lifts, and draws Bead in
                pull -= dt; if (free) { b.vx = Clamp(b.vx + Mathf.Sign(cx - bead.cx) * 1150 * dt, -420, 420); if (b.vy > -260) b.vy -= 1750 * dt; if (Rnd() < .5f) fx.Spark(bead.cx + Rand(-34, 34), bead.cy + 24, 1, Silver, 160, -1.57f, .3f, .11f, .4f); }
            }
            if (reel != null) { reel.t -= dt; if (free) { float a = Atan2(reel.h.y - bead.cy, reel.h.x - bead.cx); b.vx = Cos(a) * 560; b.vy = Sin(a) * 560; if (b.mode is BeadMotor.Mode.Dash or BeadMotor.Mode.Comet) b.mode = BeadMotor.Mode.Normal; } if (reel.t <= 0) reel = null; }
            if (pulling && Rnd() < .8f) { float a = Rand(0, TAU), r = R + 260; fx.Spark(cx + Cos(a) * r, cy + Sin(a) * r, 1, Silver, 620, a + PI, .1f, .14f, .4f); }
        }

        // ================================================================= the shapes of the moon, and the tide
        /// 0 she herself, 1 a crescent on a thread, 2 only a ring of light.
        int form; float G0, tideY, tideTo, tideRate = 150, vis, visTo, visRate = 6, big = 1, dress = 1, grip = 1, shadowRate = 2.2f, ringR = 170, swing, wA = 1, wB, wC; bool blade, falling, tideBites, ebbed, ebbing, handsOut, begun; Vector2? hang; Vector2 from; Vector3 skyHome;
        SpriteRenderer scythe, halo, deep; LineRenderer cord, waveA, waveB; UnityEngine.Rendering.Universal.Light2D light; SpriteRenderer[] fixedPic = new SpriteRenderer[0]; float Body => vis * wA; float HandA(Hand h) => handsOut ? 1 : Body * (mode == "intro" ? dress : 1); static readonly Color Night = Palette.Css("#151b46");
        void Shapes()
        {
            scythe = Art.Put(g.actors, "boss/selene.scythe", Art.Actor + 10); halo = Art.Put(g.actors, "boss/selene.ring", Art.Actor + 14, default, 1, 0, false); scythe.color = halo.color = Color.clear; cord = Art.Thread(g.actors, .16f, Art.Actor + 9); cord.sharedMaterial = Thread; cord.textureScale = new Vector2(1.1f, 1); cord.positionCount = 2; cord.enabled = false;
            LineRenderer Wave(int order) { var l = Art.Thread(g.actors, .1f, order); l.sharedMaterial = new Material(Art.Lit) { mainTexture = Art.Tex("boss/selene.wave") }; l.sharedMaterial.mainTexture.wrapMode = TextureWrapMode.Repeat; l.widthMultiplier = 2; l.textureScale = new Vector2(1 / 12.8f, 1); l.numCapVertices = l.numCornerVertices = 0; l.positionCount = 2; l.enabled = false; return l; }
            waveB = Wave(Art.Actor + 16); waveA = Wave(Art.Actor + 18); deep = Art.Put(g.actors, "fx/white", Art.Actor + 17, default, 1, 0, false); deep.color = Night.A(.86f); deep.enabled = false; light = Art.Lamp(g.actors, Silver, 0, 8);
        }
        /// Everything about how she looks that a move may have changed goes back.
        void Calm() { vis = Max(vis, .5f); visTo = 1; visRate = 8; form = 0; big = dress = grip = 1; shadowRate = 2.2f; blade = falling = handsOut = false; hang = null; shed = 0; Day(); }
        void Day() { if (phase == 1) Unmood(1); else if (phase == 2) Mood("#c3ccff", .92f, 1.2f); else Mood("#a9b2ff", .72f, 1.2f); }
        /// The tide goes out, and the floor of the room is the floor again.
        void Ebb() { Calm(); vis = 1; Unmood(1); ebbing = true; tideBites = false; tideTo = G0 + 110; tideRate = 330; groundY = floorRef = G0; if (sky) sky.transform.localPosition = skyHome; }
        float skyT;
        /// The room is dressed again whenever its floor changes, and a new moon is hung in the sky each time. While she is down here there is none up there.
        void Sky(float dt)
        {
            if (room.look != "cradle" || mode is "dormant" or "intro" || dead) return; if (!sky && !risen && (skyT -= dt) <= 0) { skyT = .02f; foreach (var q in g.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "cradle/moon") { sky = q; skyHome = q.transform.localPosition; } } if (sky) sky.color = sky.color.A(0);
        }
        void Changing(float dt)
        {
            Sky(dt);
            if (!begun && mode == "fight") { begun = true; vis = visTo = big = dress = grip = 1; wA = 1; if (sky) { sky.color = sky.color.A(0); sky.transform.localPosition = skyHome; } }
            vis = Mathf.MoveTowards(vis, visTo, visRate * dt); wA = Mathf.MoveTowards(wA, form == 0 ? 1 : 0, dt * 11); wB = Mathf.MoveTowards(wB, form == 1 ? 1 : 0, dt * 11); wC = Mathf.MoveTowards(wC, form == 2 ? 1 : 0, dt * 7);
            if (mode == "dormant" && sky) { var p = sky.transform.position; p.x = Lerp(p.x, bead.cx / 32, U.Damp(1.6f, dt)); sky.transform.position = p; }   // the moon is over Bead's head, wherever Bead walks
        }
        void Tides(float dt)
        {
            float was = tideY; tideY = Mathf.MoveTowards(tideY, tideTo, tideRate * dt); if (ebbing || tideY > G0 + 30 || bead.dead) return; var b = bead.m; float foot = b.b.y + b.b.h; if (foot < tideY + 12 || b.mode == BeadMotor.Mode.Hook) return;
            if (!tideBites) { if (b.mode is BeadMotor.Mode.Dash or BeadMotor.Mode.Comet) b.mode = BeadMotor.Mode.Normal; b.vy = Min(b.vy, -560); if (Rnd() < .4f) fx.Spark(bead.cx + Rand(-20, 20), foot, 1, Silver, 200, -1.57f, 1, .12f, .4f); return; }   // rising, it only lifts
            if (mode != "fight") return; bead.Hurt(1, bead.cx); b.vy = -720; fx.Spark(bead.cx, tideY, 14, Silver, 420, -1.57f, 1.4f, .14f, .5f); fx.Ring(bead.cx, tideY, 8, 70, .3f, Silver); Sfx("splash", .8f);
        }
        /// She climbs, and pulls the sea up after her; what is left to stand on is higher and in pieces.
        static readonly int[][] Isles2 = { new[] { 6, 7 }, new[] { 16, 12 }, new[] { 32, 12 }, new[] { 47, 7 } }, Isles3 = { new[] { 8, 11 }, new[] { 22, 16 }, new[] { 41, 11 } };
        IEnumerator Climb(int n)
        {
            if (room.w < 58 || room.h < 28 || G0 != 864) { yield return 1.4f; yield break; } int row = n == 2 ? 21 : 16; var isles = n == 2 ? Isles2 : Isles3; tideBites = false; tideTo = row * 32 + 48; tideRate = (Min(tideY, G0 + 20) - tideTo) / 1.7f; tideY = Min(tideY, G0 + 20); foreach (var q in isles) Warn(q[0] * 32, row * 32, q[1] * 32, 14, 1.05f, Silver); Sfx("rustle"); Sfx("phase", .8f, .6f); Shake(4, 1.6f);
            yield return 1.05f; foreach (var q in isles) { Carve(q[0], row, q[1], 1, '='); fx.Spark(q[0] * 32 + q[1] * 16, row * 32, 10, Silver, 260, -1.57f, 2.6f); } groundY = floorRef = row * 32; if (n == 3) foreach (var q in Isles2) Carve(q[0], 21, q[1], 1, ' '); Sfx("clink", .8f, .7f);
            yield return Glide(cx, RestY() - 20, .5f); for (int i = 0; i < 80 && (i < 26 || tideY > tideTo || bead.m.b.y + bead.m.b.h > tideY); i++) yield return null; Day(); g.After(.5f, () => { if (!dead && mode == "fight" && !ebbing) tideBites = true; });
        }
        bool Land(float X) { int tx = Tile(X); return room.In(tx, FloorTy) && (room.g[tx, FloorTy] == '=' || Room.Solid(room.g[tx, FloorTy])); }
        /// Somewhere else, at once: cloth, hands and hair with her.
        void Put(float X, float Y)
        {
            SetC(X, Y); Jumped(); shownX = cx; svx = 0; worn = false; if (!handsOut) foreach (var h in hands) { Rest(h); h.X = h.x = cx + h.s * (R + 112); h.Y = h.y = cy + 164; } foreach (var h in hands) h.wing.Loose(); foreach (var q in beads) if (!q.free) { q.x = cx + Cos(q.a) * q.r; q.y = cy + Sin(q.a) * q.r * .55f; } for (int i = 0; i < 30; i++) Hang(1 / 60f);
        }
        /// She wanes away and comes up in another part of the sky. A ring of light shows where, a moment before.
        IEnumerator Slip(float X, float Y, int to = 0, float T = .2f)
        {
            hold = true; X = Clamp(X, L0 + R + 20, L1 - R - 20); Y = Clamp(Y, arena.y + R + 4, LowY); if (Hypot(X - cx, Y - cy) < 120 && to == form && vis > .8f) { yield return Glide(X, Y, .25f); yield break; }
            shadowRate = 16; shadowTo = 1; Sfx("rustle", .6f, 1.4f); yield return Frames(T * .5f, null); visTo = 0; visRate = 2.2f / T; fx.Ring(cx, cy, R + 24, 12, .28f, Silver.A(.7f)); fx.Ring(X, Y, 14, R + 10, T + .12f, Silver.A(.8f)); yield return Frames(T, null);
            vis = 0; form = to; wA = to == 0 ? 1 : 0; wB = to == 1 ? 1 : 0; wC = to == 2 ? 1 : 0; Put(X, Y); shadow = 1; shadowTo = Wane; shadowRate = 9; visTo = 1; visRate = 1.3f / T; yield return Frames(T * .8f, null); shadowRate = 2.2f; eyeOpen = Max(eyeOpen, .6f);
        }
        /// The end of a phrase: she hangs low with her eyes half shut for as long as it takes to breathe in. She does not lie down, and she does not let go.
        IEnumerator Breath(float T)
        {
            count = 0; foreach (var h in hands) Rest(h); eyeOpen = .4f; weep = 1; yield return Glide(cx, GY - R - 40, .3f); yield return T; eyeOpen = .7f; hold = false;
        }
        void Shaped(float dt)
        {
            var c = U.W(cx, cy); scythe.color = Color.white.A(vis * wB); scythe.transform.position = c; scythe.transform.rotation = Quaternion.Euler(0, 0, -90 + swing * 57.3f); scythe.sharedMaterial = flashT > 0 && wB > .5f ? Art.Flash : Art.Lit; halo.color = Color.white.A(Mathf.Clamp01(vis * wC * (.9f + Sin(age * 9) * .1f))); halo.transform.position = c; halo.transform.localScale = Vector3.one * (ringR / 76.4f); halo.transform.rotation = Quaternion.Euler(0, 0, age * 7);
            cord.enabled = hang != null && wB > .05f; if (hang is Vector2 q) { var up = (new Vector2(q.x, q.y) - new Vector2(cx, cy)).normalized; cord.SetPosition(0, U.W(q.x, q.y)); cord.SetPosition(1, U.W(cx + up.x * -40, cy + up.y * -40)); cord.startColor = cord.endColor = Color.white.A(vis * wB); }
            light.transform.position = c; light.intensity = vis * (wC * 1.7f + wB * 1.1f); light.pointLightOuterRadius = wC > .1f ? ringR / 32 * 1.5f : 8; light.pointLightInnerRadius = wC > .1f ? ringR / 32 * .7f : 1;
            bool wet = tideY < G0 + 80; waveA.enabled = waveB.enabled = deep.enabled = wet; if (!wet) return; float a = arena.x, b = arena.x + arena.w, top = tideY + Sin(age * 1.1f) * 4, bed = room.PxH; waveA.SetPosition(1, U.W(a, top + 30)); waveA.SetPosition(0, U.W(b, top + 30)); waveB.SetPosition(1, U.W(a, top + 16 + Sin(age * .8f) * 4)); waveB.SetPosition(0, U.W(b, top + 16 + Sin(age * .8f) * 4)); waveA.sharedMaterial.mainTextureOffset = new Vector2(age * .06f, 0); waveB.sharedMaterial.mainTextureOffset = new Vector2(.4f - age * .045f, 0); waveB.startColor = waveB.endColor = new Color(.62f, .66f, .9f);
            deep.transform.position = U.W((a + b) / 2, (top + 50 + bed) / 2); var sz = deep.sprite.bounds.size; deep.transform.localScale = new Vector3((b - a) / 32 / sz.x, Max(0, bed - top - 50) / 32 / sz.y, 1);
        }
        float lensA = 1; static readonly Color[] lensC = new Color[LN + 1];
        /// How much of her there is to see.
        void Fade()
        {
            float b = mode is "dying" or "transform" ? 1 : Body; foreach (var q in fixedPic) if (q) q.color = q.color.A(b); foreach (var q in tears) q.color = q.color.A(q.color.a * b); foreach (var q in irisGlow) q.color = q.color.A(q.color.a * b); thirdGlow.color = thirdGlow.color.A(thirdGlow.color.a * b); corona.color = corona.color.A(corona.color.a * b);
            if (Abs(b - lensA) > .004f) { lensA = b; for (int i = 0; i < lensC.Length; i++) lensC[i] = Color.white.A(b); lens.colors = lensC; }
        }

        // ================================================================= life
        protected override void Idle(float dt) { shadowTo = 0; eyeOpen = 0; vis = visTo = 0; SetC(cx, RestY()); }
        protected override void OnStart() { from = sky ? new Vector2(sky.transform.position.x * 32, -sky.transform.position.y * 32) : new Vector2(bead.cx, arena.y - 60); from.y = Max(from.y, arena.y + 40); eyeOpen = 0; dress = 0; shadow = shadowTo = 0; if (Met) return; Mood("#c4ceff", .8f, 1.2f); }
        void Loom(Vector2 p, float size) { big = size; SetC(p.x, p.y); }
        /// The moon that has been over Bead's head since the door comes down out of the sky. It keeps coming until there is nothing else to see. Two hands come up on either side of Bead. Then she opens her eyes.
        protected override void IntroUpdate(float dt, float t)
        {
            bool At(float q) => t >= q && t - dt < q; const float far = .95f; if (Met)
            {   // she comes straight down to her place
                if (t - dt <= 0) { if (sky) sky.color = sky.color.A(0); vis = visTo = 1; } float k = Ease(Mathf.Clamp01(t / 1)); Loom(new Vector2(Lerp(from.x, Clamp(bead.cx + 150, L0 + 200, L1 - 200), k), Lerp(from.y, RestY(), k)), Lerp(far, 1, k)); dress = Mathf.Clamp01((t - .7f) / .5f); if (At(1)) { eyeOpen = 1; mouth = .6f; Reveal(); fx.Ring(cx, cy, R, R + 300, .9f, Silver); } if (At(1.6f)) mouth = 0; if (t > 1.7f) g.cam.focus = null; return;
            }
            const float land = 4.3f, wake = 5.5f, back = 6.3f; float low = GY - 236; float hh = 32 * g.cam.HalfH; var near = new Vector2(Clamp(bead.cx, L0 + 260, L1 - 260), low);
            if (t < 1.3f) { g.cam.focus = new Vector2(bead.cx, Lerp(GY - 200, from.y + 120, .35f)); g.cam.focusZoom = 1.12f; } else if (t < back) { g.cam.focus = new Vector2(near.x, GY + 56 - hh); g.cam.focusZoom = Lerp(1.12f, .98f, Mathf.Clamp01((t - 1.3f) / 3)); } else { g.cam.focus = t > 7.3f ? (Vector2?)null : new Vector2(near.x, GY + 56 - hh); g.cam.focusZoom = 1.1f; }
            if (At(1.3f)) { if (sky) { from.x = sky.transform.position.x * 32; sky.color = sky.color.A(0); } vis = visTo = 1; Loom(from, far); Jumped(); Sfx("bell", .6f, .5f); }
            if (t >= 1.3f && t < land) { float k = (t - 1.3f) / (land - 1.3f), e = k * k * (3 - 2 * k); Loom(new Vector2(Lerp(from.x, near.x, e) + Sin(k * 9) * 26 * (1 - k), Lerp(from.y, low, e)), Lerp(far, 2.25f, k * k)); if (Rnd() < .4f) { float a = Rand(.3f, PI - .3f); fx.Spark(cx + Cos(a) * R * big, cy + Sin(a) * R * big, 1, Silver, 50, 1.57f, .6f, .12f, 1.2f); } }
            if (At(land)) { Shake(4, .5f); Sfx("rustle", 1, .5f); Mood("#e4eaff", .95f, .8f); handsOut = true; grip = 1.5f; foreach (var h in hands) { h.X = h.x = near.x + h.s * 270; h.Y = h.y = GY + 130; h.rot = h.rotC = -PI / 2 - h.s * .5f; h.open = .9f; } }
            if (t >= land && t < back) { Loom(new Vector2(near.x, low + Sin(t * 1.3f) * 4), 2.25f); foreach (var h in hands) { h.Aim(near.x + h.s * 236, GY - 46, t < wake ? 2.6f : 5); h.rot = -PI / 2 - h.s * (t < wake ? .5f : .16f); } }
            if (At(wake)) { eyeOpen = 1; Reveal(); Shake(8, .7f); fx.Ring(cx, cy, 120, 620, 1.1f, Silver); g.hud.Flash(Silver.A(.22f), .5f); }
            if (t >= back) { float k = Ease(Mathf.Clamp01((t - back) / 1.1f)); Loom(new Vector2(near.x, Lerp(low, RestY(), k)), Lerp(2.25f, 1, k)); grip = Lerp(1.5f, 1, k); dress = Mathf.Clamp01((k - .55f) * 2.4f); if (k > .3f) foreach (var h in hands) Rest(h); eyeOpen = .7f; if (At(back + .75f)) Unmood(1); }
        }
        protected override void OnInterrupt()
        {
            pull = 0; pulling = false; reel = null; third = mouth = frown = 0; tele = 0; clasp = null; harmless = noStagger = false; hold = lifted = false; eyeOpen = .6f; Calm(); shadowTo = Wane; dimTo = 0; foreach (var h in hands) Rest(h); foreach (var q in beads) { q.free = false; q.slot = -1; }
            foreach (var s in lines) s.dead = true; lines.Clear(); foreach (var q in marks) q.t = 0; foreach (var q in pools) q.t = Min(q.t, .3f); foreach (var e in g.ents) if (e is Shot z && !z.friendly && z.o.Area) z.dead = true;
        }
        static void Rest(Hand h) { h.tx = h.ty = null; h.rate = 5; h.open = .5f; h.harm = h.rest = h.crescent = h.press = false; h.slam = 0; }
        protected override void OnPhase(int n) => Interrupt(PhaseShift(n));
        protected override IEnumerator Staggered()
        {
            stunned = true; hold = true; Sfx("bossHit", 1.4f); Sfx("bell", 1.2f, 1.3f); Shake(8, .4f); g.SlowMo(.35f, .3f); fx.Fluff(cx, cy, 24, Palette.Cotton, 420); fx.Spark(cx, cy, 20, Silver, 520); weep = 1; foreach (var h in hands) h.rate = 3;
            shadowTo = 0; yield return Glide(cx, LowY, .35f, true); Shake(5, .2f); fx.Dust(cx - 70, GY, 8, look.dust, 200); fx.Dust(cx + 70, GY, 8, look.dust, 200); Lay(); yield return cfg.staggerTime; stunned = false; foreach (var h in hands) Rest(h); eyeOpen = .6f; shadowTo = Wane; fx.Ring(cx, cy, R, R + 220, .5f, Silver); yield return Glide(cx, RestY(), .35f); hold = false; count = 0; Chain("cuts");
        }
        /// Her hands lie open on the floor either side of her, spent: they can be struck.
        void Lay() { foreach (var h in hands) { h.Aim(Clamp(cx + h.s * (R + 84), L0 + 50, L1 - 50), GY - 32, 4); h.rot = PI / 2; h.rest = h.press = true; h.open = .8f; } }
        IEnumerator PhaseShift(int n)
        {
            noStagger = hold = harmless = true; hittable = false; eyeOpen = 0; frown = 0; foreach (var h in hands) { h.Aim(cx + h.s * 60, cy + 24, 9); h.rot = -PI / 2 + h.s * .62f; h.open = .9f; } shadowTo = 0; yield return Glide(Clamp(cx, L0 + 420, L1 - 420), RestY() - 30, .4f, false, () => { foreach (var h in hands) { h.tx = cx + h.s * 60; h.ty = cy + 24; } });
            g.HitStop(.25f); g.SlowMo(.3f, .5f); g.hud.Flash(Silver.A(.6f), .7f); g.cam.Punch(1); Shake(13, 1.1f); Sfx("bossRoar", 1.3f, n == 2 ? 1.2f : 1); Sfx("bell", 1.3f, n == 2 ? 1 : .75f); fx.Ring(cx, cy, R, R + 600, 1.2f, Silver); g.Add(new Lace(this, cx, cy, R, 330, 1.7f, .9f)); fx.Fluff(cx + 40, cy - 40, 40, Palette.Cotton, 620, -1.57f, TAU, .45f, 1.4f); fx.Bits(cx + 40, cy - 60, 30, Silver, 560, -1.57f, TAU, .3f, 1.3f); Sfx(n == 2 ? "unravel" : "crystalBreak", 1.2f);
            eyeOpen = 1; mouth = 1; foreach (var h in hands) { h.Aim(cx + h.s * (R + 170), cy - 40, 8); h.rot = -PI / 2 + h.s * .8f; h.open = 1.1f; h.glow = 1.4f; } if (n == 2)
            {   // she reaches into Bead and draws out the six Great Beads to wear
                crack = 1; GrowBeads(bead.cx, bead.cy); fx.Ring(bead.cx, bead.cy, 60, 6, .6f, Warm); Sfx("glint"); speedMul *= 1.06f;
            }
            else { Theme("boss_selene_2"); crack = 2; unravel = 1; GrowBeads(cx, cy); foreach (var q in beads) { q.w = 1.5f; q.r += 30; } Sfx("explode"); speedMul *= 1.1f; }
            yield return Climb(n); mouth = 0; eyeOpen = .6f; shadowTo = Wane; foreach (var h in hands) Rest(h); harmless = noStagger = hold = false; hittable = true; count = 0; if (n >= 3) Chain("month"); else Chain("eclipse"); yield return .2f;
        }
        void GrowBeads(float X, float Y) { if (beads.Count > 0) return; string[] tint = { "#ffe2c0", "#c9f0d8", "#c4dcff", "#f6c9dc", "#fff0a8", "#dccaff" }; for (int i = 0; i < 6; i++) { var q = new Gem { a = i / 6f * TAU, x = X, y = Y, sr = Art.Put(g.actors, "item/greatbead", Art.Actor + 12, U.W(X, Y), .72f) }; q.sr.color = Css(tint[i]); beads.Add(q); } }

        // ================================================================= choosing
        Attack A(string n, Func<IEnumerator> f, float w, Func<bool> c = null) => new Attack(n, () => { count++; hold = false; return f(); }, w, c); float Wane => phase >= 3 ? .42f : 0;
        protected override IEnumerable<Attack> Attacks()
        {
            // four, five or six in one breath, then the whole of her comes down
            bool high = bead.cy < GY - 110, due = count >= 3 + phase; float k = due ? 0 : 1; yield return new Attack("fall", () => { hold = false; return Fall(phase >= 3 ? 2 : 1, phase >= 3 ? .5f : phase == 2 ? .65f : .85f); }, due ? 1 : 0);
            yield return A("rise", Moonrise, k * 2); yield return A("sickle", Sickle, k * 2.4f); yield return A("beam", Moonbeam, k * 2); yield return A("grasp", Grasp, k * 2); yield return A("clap", Clap, k * (high ? .7f : 1.4f)); yield return A("crescents", Crescents, k * 1.8f); yield return A("stars", () => Starfall(), k * 1.2f); yield return A("restring", Restring, k * (high ? 1.8f : 1.2f)); yield return A("waltz", Waltz, k * 2.6f); yield return A("cuts", Cuts, k * 2.6f);
            yield return A("rosary", Rosary, k * 2, () => phase >= 2); yield return A("tide", Tide, k * 1.3f, () => phase >= 2); yield return A("eclipse", Eclipse, k * 1.2f, () => phase >= 2); yield return A("spill", Spill, k * 1.6f, () => phase >= 3); yield return A("month", Month, k * 3, () => phase >= 3);
        }
        IEnumerator Glide(float X, float Y, float T, bool fall = false, Action each = null) { hold = true; float x0 = cx, y0 = cy; X = Clamp(X, L0 + R + 20, L1 - R - 20); int n = Mathf.Max(1, Mathf.RoundToInt(T / speedMul * 60)); for (int i = 1; i <= n; i++) { float u = i / (float)n, k = Ease(u); SetC(Lerp(x0, X, k), Lerp(y0, Y, fall ? u * u : k)); each?.Invoke(); yield return null; } }
        IEnumerator Frames(float T, Action<float> f) { int n = Mathf.Max(1, Mathf.RoundToInt(T / speedMul * 60)); for (int i = 1; i <= n; i++) { f?.Invoke(i / (float)n); yield return null; } }
        Vector2 RayEnd(Vector2 o, float a) { float dx = Cos(a), dy = Sin(a), t = 4000; if (dx > 1e-5f) t = Min(t, (L1 - o.x) / dx); else if (dx < -1e-5f) t = Min(t, (L0 - o.x) / dx); if (dy > 1e-5f) t = Min(t, (GY - o.y) / dy); else if (dy < -1e-5f) t = Min(t, (arena.y - o.y) / dy); t = Max(0, t); return new Vector2(o.x + dx * t, o.y + dy * t); }
        static float SegDist(float px, float py, Vector2 a, Vector2 b) { var d = b - a; float k = Mathf.Clamp01(((px - a.x) * d.x + (py - a.y) * d.y) / Max(1, d.sqrMagnitude)); return Hypot(px - a.x - d.x * k, py - a.y - d.y * k); }
        static float AimFrom(Hand h, Bead b, float off = 0) => Atan2(b.cy - h.y, b.cx - h.x) + off;

        // ---------------------------------------------------------------- a line of light or thread: chalk, then the thing itself, then gone
        class Strand : Ent
        {
            public Vector2 a, b; public float warn, live, width, t; public bool on, harm = true; public Action<Strand> track; public string sfx; readonly Selene o; readonly LineRenderer l; readonly SpriteRenderer splat; readonly Fx.LineWarning chalk; readonly LineRenderer aura_; readonly SpriteRenderer lace; float bloomX = float.NaN; readonly bool beam; readonly float seed = Rnd() * 9;
            public Strand(Selene o, Vector2 a, Vector2 b, float warn, float live, float width, bool beam) : base(o.g, a.x, a.y, 1, 1, "strand")
            {
                this.o = o; this.a = a; this.b = b; this.warn = warn; this.live = live; this.width = width; this.beam = beam; l = Art.Thread(tr, .1f, Art.Actor + (beam ? 12 : 11)); l.sharedMaterial = beam ? BeamMat : Thread; l.widthMultiplier = beam ? width / 32 * 1.25f : Max(.3f, width / 32 * 1.15f); l.textureScale = new Vector2(beam ? .3f : 1.1f, 1); l.numCapVertices = beam ? 6 : 2; l.positionCount = beam ? 2 : 14; l.enabled = false;
                if (beam) { splat = Art.Put(tr, "boss/selene.splat", Art.Actor + 13, default, 1, 0, false); splat.enabled = false; aura_ = Ray(tr, width / 32 * 4.2f, Art.Actor + 11); aura_.positionCount = 2; aura_.widthCurve = AnimationCurve.Linear(0, .55f, 1, 1); aura_.enabled = false; lace = Art.Put(tr, "boss/selene.lace", Art.Actor + 13, default, .2f, 0, false); lace.enabled = false; } if (warn > .2f) chalk = o.WarnLine(a.x, a.y, b.x, b.y, width + 8, warn); o.lines.Add(this);
            }
            public override bool Harmful => on && harm; public override IEnumerable<Box> HitBoxes() { if (on && SegDist(g.bead.cx, g.bead.cy, a, b) < width * .5f + 7) yield return g.bead.Hurtbox; }
            public override void Step(float dt)
            {
                if (o.dead || o.mode != "fight") { dead = true; return; } t += dt * o.speedMul; track?.Invoke(this); if (chalk != null) { chalk.a = a; chalk.b = b; } bool was = on; on = t >= warn && t < warn + live; if (on && !was && sfx != null) g.snd.Play(sfx); if (t > warn + live + .22f) { dead = true; o.lines.Remove(this); }
                if (on && beam && b.y > o.GY - 6 && (float.IsNaN(bloomX) || Abs(b.x - bloomX) > 40)) { bloomX = b.x; g.Add(new Bloom(o, b.x, o.GY, Rand(.3f, .46f))); } if (on && beam && Rnd() < .6f) fx.Spark(b.x, b.y - 4, 1, Rnd() < .5f ? Warm : Lilac, 420, -1.57f, 2, .15f, .5f);
            }
            Fx fx => g.fx; public override void Gone() { if (chalk != null) chalk.dead = true; }
            public override void Render(float al, float dt)
            {
                l.enabled = t >= warn; if (splat) splat.enabled = aura_.enabled = lace.enabled = l.enabled; if (!l.enabled) return; float born = Mathf.Clamp01((t - warn) / .06f), fade = Mathf.Clamp01(1 - (t - warn - live) / .22f), k = born * fade; l.startColor = l.endColor = Color.white.A(beam ? Mathf.Clamp01(fade * 1.6f) : fade);
                if (beam) { l.widthMultiplier = width / 32 * 1.3f * k * (1 + Sin(age * 50) * .05f); l.SetPosition(0, U.W(a.x, a.y)); l.SetPosition(1, U.W(b.x, b.y)); splat.transform.position = U.W(b.x, b.y + 4); splat.transform.localScale = new Vector3(1, .92f + .12f * Sin(age * 30), 1) * k * .92f; l.sharedMaterial.mainTextureOffset = new Vector2(-age * 1.6f, 0); aura_.SetPosition(0, U.W(a.x, a.y)); aura_.SetPosition(1, U.W(b.x, b.y)); aura_.startColor = Cream.A(.5f * k); aura_.endColor = Lilac.A(.42f * k); lace.transform.position = U.W(a.x, a.y); lace.transform.rotation = Quaternion.Euler(0, 0, age * 70); lace.transform.localScale = Vector3.one * (.19f + .012f * Sin(age * 20)) * k; lace.color = Color.white.A(.95f * k); return; }
                var d = (b - a).normalized; var nn = new Vector2(-d.y, d.x); for (int i = 0; i < 14; i++) { float u = i / 13f, wob = Sin(u * PI) * Sin(age * 70 + u * 11 + seed) * 5 * (1 - Mathf.Clamp01((t - warn) * 3)); var p = Vector2.Lerp(a, b, on ? u * born : u) + nn * wob; l.SetPosition(i, U.W(p.x, p.y)); }
            }
        }
        Strand Line(Vector2 a, Vector2 b, float warn, float live, float width, bool beam = false, string sfx = null) => (Strand)g.Add(new Strand(this, a, b, warn, live, width, beam) { sfx = sfx });
        static Material threadM, beamM; static Material Tiled(ref Material m, string art, bool lit) { if (m && m.mainTexture) return m; m = new Material(lit ? Art.Lit : Art.Unlit) { mainTexture = Art.Tex(art) }; m.mainTexture.wrapMode = TextureWrapMode.Repeat; return m; } static Material Thread => Tiled(ref threadM, "boss/selene.silver", true); static Material BeamMat => Tiled(ref beamM, "boss/selene.beam", false);

        // ---------------------------------------------------------------- what her light leaves behind it. None of this can hurt.
        static Material softM; static Material Soft => Tiled(ref softM, "boss/selene.soft", false); static readonly Color Lilac = Palette.Css("#b7a6ff"), Cream = Palette.Css("#fff3d6");
        static LineRenderer Ray(Transform on, float width, int order) { var l = Art.Thread(on, .1f, order); l.sharedMaterial = Soft; l.textureScale = Vector2.one; l.widthMultiplier = width; l.numCapVertices = 0; l.numCornerVertices = 2; l.positionCount = 0; return l; }
        /// A soft tail behind something that flies.
        class Tail : Ent
        {
            readonly Ent s; readonly LineRenderer l; readonly List<Vector3> p = new List<Vector3>(); readonly Color c; readonly float len; float k = 1;
            public Tail(Ent s, Color c, float width, float len) : base(s.g, s.x, s.y, 1, 1, "tail") { this.s = s; this.c = c; this.len = len; l = Ray(tr, width, Art.Actor + 7); l.widthCurve = AnimationCurve.Linear(0, 1, 1, .1f); }
            public override void Step(float dt) { if (s.dead && (k -= dt * 5) <= 0) dead = true; }
            public override void Render(float a, float dt)
            {
                if (!s.dead) p.Insert(0, U.W(s.cx, s.cy)); else if (p.Count > 1) p.RemoveAt(p.Count - 1); float L = 0; for (int i = 1; i < p.Count; i++) if ((L += (p[i] - p[i - 1]).magnitude) > len) { p.RemoveRange(i, p.Count - i); break; }
                l.positionCount = p.Count; l.SetPositions(p.ToArray()); l.startColor = c.A(c.a * Mathf.Clamp01(k)); l.endColor = c.A(0);
            }
        }
        /// A flower of light that opens on the floor and goes out.
        class Bloom : Ent
        {
            readonly SpriteRenderer q; readonly float size, life; public Bloom(Selene o, float X, float Y, float size, float life = .8f) : base(o.g, X, Y, 1, 1, "bloom") { this.size = size; this.life = life; q = Art.Put(tr, "boss/selene.splat", Art.Actor - 3, default, 1, 0, false); tr.position = U.W(X, Y + 3); q.transform.localScale = Vector3.zero; }
            public override void Step(float dt) { if (age > life) dead = true; }
            public override void Render(float a, float dt) { float k = age / life, up = 1 - Mathf.Pow(1 - Mathf.Clamp01(k * 4), 3); q.transform.localScale = new Vector3(size * (.55f + .45f * up), size * up * (1 - k * .35f), 1); q.color = Color.white.A(.8f * Mathf.Clamp01((1 - k) * 1.8f)); }
        }
        /// Lace, opening behind her. When it is given something that flies outward it keeps its hem on it.
        class Lace : Ent
        {
            readonly SpriteRenderer q; readonly Vector2 c; readonly Ent rim; readonly float speed, life, a0; float r; public Lace(Selene o, float X, float Y, float r, float speed, float life, float a0 = .7f, Ent rim = null) : base(o.g, X, Y, 1, 1, "lace") { c = new Vector2(X, Y); this.r = r; this.speed = speed; this.life = life; this.a0 = a0; this.rim = rim; q = Art.Put(tr, "boss/selene.lace", Art.Actor - 4, default, 1, 0, false); q.color = Color.clear; tr.position = U.W(X, Y); }
            public override void Step(float dt) { r = rim != null && !rim.dead ? Hypot(rim.cx - c.x, rim.cy - c.y) : r + speed * dt; if (age > life) dead = true; }
            public override void Render(float a, float dt) { float k = age / life; q.transform.localScale = Vector3.one * (r / 32 / 5.96f); q.transform.localRotation = Quaternion.Euler(0, 0, age * 14); q.color = Color.white.A(a0 * Mathf.Clamp01(k * 8) * Mathf.Clamp01((1 - k) * 1.6f)); }
        }
        /// A pin that has come down, standing in the boards. Only the falling ones hurt.
        class Standing : Ent
        {
            readonly SpriteRenderer q; readonly float lean; public Standing(Selene o, float X, float Y) : base(o.g, X, Y, 1, 1, "pin") { lean = Rand(-4, 4); q = Art.Put(tr, "shot/selene_pin", Art.Actor - 2, default, .8f, -90 + lean); tr.position = U.W(X, Y); }
            public override void Step(float dt) { if (age > .75f) dead = true; }
            public override void Render(float a, float dt) { q.transform.localRotation = Quaternion.Euler(0, 0, -90 + lean + Sin(age * 60) * 5 * Max(0, 1 - age * 5)); q.color = Color.white.A(.75f * Mathf.Clamp01((.75f - age) * 3)); }
        }
        /// One of the pins of her crown, let fall.
        void PinFall(float X, float Y)
        {
            Shot z = Fire(X, Y, 0, 760, new Opt { art = "shot/selene_pin", r = 11, life = 4, tint = Color.white, quiet = true, onDie = s => { if (dead || mode != "fight" || Abs(s.cy - GY) > 60) return; g.Add(new Bloom(this, s.cx, GY, .36f, .6f)); g.Add(new Standing(this, s.cx, GY + 5)); fx.Spark(s.cx, GY - 6, 4, Silver, 240, -1.57f, 1.8f, .12f, .4f); } }); foreach (var q in z.tr.GetComponentsInChildren<SpriteRenderer>()) if (q.name == "shot/selene_pin") q.transform.localScale = Vector3.one * .8f; g.Add(new Tail(z, Lilac.A(.5f), .42f, 6));
        }
        float shed, shedC, whirl; readonly LineRenderer[] arms = new LineRenderer[7]; LineRenderer swoosh; readonly List<Vector3> path = new List<Vector3>();
        /// Moonlight drawn into her in long arms, and the track of light the crescent leaves as it swings.
        void Streams(float dt)
        {
            shedC += (shed - shedC) * U.Damp(shed > shedC ? 7 : 3, dt); whirl = Mathf.MoveTowards(whirl, pulling && mode == "fight" ? 1 : 0, dt * 2.6f); for (int i = 0; i < arms.Length; i++)
            {
                if (!arms[i]) { arms[i] = Ray(g.actors, .5f, Art.Actor - 5); arms[i].positionCount = 26; arms[i].widthCurve = new AnimationCurve(new Keyframe(0, .25f), new Keyframe(.3f, 1), new Keyframe(1, .1f)); } var l = arms[i]; l.enabled = whirl > .01f; if (!l.enabled) continue;
                var c = U.W(cx, cy); for (int j = 0; j < 26; j++) { float u = j / 25f, r = Lerp(2.6f, 15, u * u * .6f + u * .4f) * (1.15f - .15f * whirl), a = i * TAU / arms.Length + age * 2.1f + u * 2.5f + Sin(age * 3 + i) * .05f; l.SetPosition(j, c + new Vector3(Cos(a) * r, Sin(a) * r * .8f)); } var q = i % 2 == 0 ? Lilac : Cream; l.startColor = q.A(.6f * whirl); l.endColor = q.A(0);
            }
            if (!swoosh) { swoosh = Ray(g.actors, 2.5f, Art.Actor + 8); swoosh.widthCurve = AnimationCurve.Linear(0, 1, 1, .25f); } if (blade && form == 1) { path.Insert(0, U.W(cx, cy)); if (path.Count > 22) path.RemoveAt(22); } else if (path.Count > 0) path.RemoveAt(path.Count - 1); if (path.Count > 1 && (path[0] - path[1]).magnitude > 4) path.Clear();
            swoosh.enabled = path.Count > 2; if (swoosh.enabled) { swoosh.positionCount = path.Count; swoosh.SetPositions(path.ToArray()); swoosh.startColor = Lilac.A(.62f); swoosh.endColor = Lilac.A(0); }
        }

        // ---------------------------------------------------------------- MOONBEAM
        /// The chalk walks the floor the way the beam will.
        void Fan(Vector2 o, float a0, float a1, float T)
        {
            Vector2 s = RayEnd(o, a0), e = RayEnd(o, a1); WarnLine(o.x, o.y, s.x, s.y, 34, T); var walk = WarnLine(o.x, o.y, s.x, s.y, 9, T, Warm); float x0 = Min(s.x, e.x), x1 = Max(s.x, e.x); Warn(x0 - 14, GY - 20, x1 - x0 + 28, 20, T); g.Add(new Ticker(g, T / speedMul, k => { var q = RayEnd(o, Lerp(a0, a1, Ease(k * 1.7f % 1))); walk.b = q; }));
        }
        class Ticker : Ent { readonly float T; readonly Action<float> f; public Ticker(Game g, float T, Action<float> f) : base(g, 0, 0, 1, 1, "tick") { this.T = T; this.f = f; } public override void Step(float dt) { if (age >= T) dead = true; else f(age / T); } }
        IEnumerator Moonbeam() { yield return Beam(false, 0); if (phase == 1 || Rnd() < .6f) yield return Beam(true, cx > bead.cx ? -1 : 1); else yield return Grasp(); }
        IEnumerator Beam(bool side, int side_)
        {
            { int sd = side ? side_ : bead.cx < cx ? 1 : -1; yield return Slip(bead.cx + sd * 330, RestY() + Rand(-10, 46)); } hold = true; bool twin = !side && phase >= 2 && Rnd() < .4f; var o = new List<Vector2>(); var a0 = new List<float>(); var a1 = new List<float>(); void Add(Vector2 p, float g0, float g1) { o.Add(p); a0.Add(Atan2(GY - p.y, g0 - p.x)); a1.Add(Atan2(GY - p.y, g1 - p.x)); }
            if (!twin) { int d = bead.cx < cx ? -1 : 1; Add(new Vector2(cx, cy - 71 * S_), cx - d * 50, bead.cx + d * 240); } else foreach (int s in new[] { -1, 1 }) Add(new Vector2(cx + s * 50.7f * S_, cy - 5 * S_), cx + s * 480, cx + s * 75);   // from both eyes, meeting in the middle
            eyeOpen = 1; frown = 1; third = twin ? 0 : 1; mouth = .5f; foreach (var h in hands) { h.Aim(cx + h.s * (R + 124), cy - 14, 6); h.rot = -PI / 2 + h.s * .5f; h.open = 1; h.glow = .8f; } float T = phase >= 3 ? .6f : side ? .62f : .8f; tele = T; Sfx("charge"); for (int i = 0; i < o.Count; i++) Fan(o[i], a0[i], a1[i], T); yield return T;
            mouth = 1; for (int i = 0; i < o.Count; i++) Sweep(o[i], a0[i], a1[i], 1.25f); Shake(5, .5f); yield return Drift(twin ? 0 : bead.cx < cx ? 150 : -150, -34, 1.45f);
            if (phase >= 3 && !twin) { mouth = .4f; Fan(o[0], a1[0], a0[0], .55f); tele = .55f; Sfx("warn"); yield return .55f; mouth = 1; Sweep(o[0], a1[0], a0[0], 1); Shake(5, .4f); yield return Drift(bead.cx < cx ? -150 : 150, 30, 1.25f); }   // and back again
            third = mouth = frown = 0; eyeOpen = .35f; foreach (var h in hands) Rest(h); hold = false; yield return .12f; eyeOpen = .6f;
        }
        void Sweep(Vector2 o, float a0, float a1, float T) => Follow(Line(o, RayEnd(o, a0), .06f, T, 34, true, "laser"), o, o - new Vector2(cx, cy), a0, a1, T); /* she backs away behind her own light; where it burns is where it was drawn */ IEnumerator Drift(float dx, float dy, float T) => Glide(cx + dx, Clamp(cy + dy, arena.y + R + 4, LowY), T, false, () => { foreach (var h in hands) h.Aim(cx + h.s * (R + 124), cy - 14, 6); }); void Follow(Strand l, Vector2 o, Vector2 off, float a0, float a1, float T) => l.track = s => { s.a = new Vector2(cx, cy) + off; s.b = RayEnd(o, Lerp(a0, a1, Ease(Mathf.Clamp01((s.t - .06f) / T)))); };

        // ---------------------------------------------------------------- GRASP: a hand hunts from above and comes down like a falling sky; from phase 2 the last one gathers the floor back toward her
        IEnumerator Grasp()
        {
            yield return Slip(bead.cx + (bead.cx < cx ? -1 : 1) * Rand(60, 170), RestY() + 30); hold = false; int n = phase >= 3 ? 4 : 3; var warns = phase >= 3 ? new[] { .5f, .38f, .38f, .8f } : new[] { .6f, .45f, .85f }; int first = bead.cx > cx ? 1 : 0; for (int i = 0; i < n; i++)
            {
                var h = hands[(i + first) % 2]; float Tx() => Clamp(bead.cx, L0 + 80, L1 - 80); h.open = 1.1f; h.glow = 1; h.rest = h.press = false; h.Aim(Tx(), GY - 250, 8); Sfx("rustle"); eyeOpen = 1; tele = warns[i]; var q = Warn(h.tx.Value - 75, GY - 50, 150, 50, warns[i]); yield return Frames(warns[i], k => { if (k < .6f) h.tx = Tx(); h.rot = Mathf.Lerp(h.rot, PI / 2, .2f); h.slam = k; q.box.x = h.tx.Value - 75; });
                h.slam = 0; h.rate = 0; h.harm = h.press = true; float x0 = h.x, y0 = h.y, X = h.tx.Value; yield return Frames(.12f, k => { h.x = Lerp(x0, X, k); h.y = Lerp(y0, GY - 34, k * k); }); Shake(9, .35f); g.cam.Kick(0, 5); g.HitStop(.04f); Sfx("slam", 1.3f); Zone(X - 75, GY - 50, 150, 50, .12f); fx.Spark(X, GY - 6, 18, Silver, 520, -1.57f, 2.6f, .16f, .5f); fx.Dust(X - 40, GY, 8, look.dust, 260); fx.Dust(X + 40, GY, 8, look.dust, 260); fx.Ring(X, GY - 10, 10, 120, .4f, Silver);
                bool last = i == n - 1; if (last && phase >= 2)
                {
                    float gx = Clamp(cx + h.s * 60, L0 + 60, L1 - 60); if (Abs(gx - X) > 120) { h.open = .1f; h.press = h.harm = false; Sfx("rustle"); Warn(Min(X, gx) - 40, GY - 64, Abs(gx - X) + 80, 64, .42f); tele = .42f; yield return .42f; h.harm = true; Sfx("whip"); yield return Frames(Abs(gx - X) / 900, k => { h.x = Lerp(X, gx, k); h.y = GY - 34; if (Rnd() < .6f) fx.Dust(h.x, GY, 2, look.dust, 160); }); }
                }
                h.harm = false; h.rest = true; h.press = true; h.open = .75f; eyeOpen = .5f; if (last) { yield return .22f; Rest(h); break; } yield return phase >= 3 ? .18f : .26f; Rest(h); if (i == n - 2) { yield return Slip(bead.cx + (cx > bead.cx ? -1 : 1) * 190, RestY() + 10); hold = false; } yield return .12f;
            }
            eyeOpen = .6f; yield return .1f;
        }

        // ---------------------------------------------------------------- CLAP
        IEnumerator Clap()
        {
            yield return Slip(bead.cx + Pick(-1, 1) * 120, RestY()); hold = false; float mx = Clamp(bead.cx, L0 + 140, L1 - 140), ly = GY - 36; foreach (var h in hands) { h.Aim(Clamp(mx + h.s * 540, L0 + 50, L1 - 50), ly, 7); h.open = 1; h.rot = PI / 2 + h.s * .4f; } yield return Frames(.5f, k => { foreach (var h in hands) h.rot = Lerp(h.rot, h.s > 0 ? PI : 0, .16f); });
            float xa = hands[0].tx.Value, xb = hands[1].tx.Value; foreach (var h in hands) { h.glow = 1; h.rot = h.s > 0 ? PI : 0; } Warn(xa - 40, ly - 34, xb - xa + 80, 68, .55f); tele = .55f; Sfx("charge"); yield return .55f; foreach (var h in hands) { h.rate = 0; h.harm = true; } Sfx("whip", 1.3f);
            float sp = 820 * speedMul / 60; for (int guard = 0; guard < 240; guard++) { bool done = true; foreach (var h in hands) { float goal = mx + h.s * 58, d = goal - h.x; if (Abs(d) > sp) { h.x += Mathf.Sign(d) * sp; done = false; if (Rnd() < .5f) fx.Dust(h.x, GY, 1, look.dust, 130); } else h.x = goal; h.y = ly; } if (done) break; yield return null; }
            Shake(8, .3f); g.HitStop(.05f); Sfx("slam", 1.3f, 1.1f); fx.Spark(mx, ly, 22, Silver, 520); fx.Ring(mx, ly, 10, 110, .35f, Silver); fx.Fluff(mx, ly, 8, Palette.Cotton, 260); foreach (var h in hands) h.harm = false; yield return .35f;
            if (phase >= 3)
            {   // and out again, higher
                float hy = GY - 152; foreach (var h in hands) h.Aim(h.x + h.s * 20, hy, 11); yield return Frames(.2f, k => { foreach (var h in hands) h.rot = h.s > 0 ? PI * (1 - k) : PI * k; }); float w0 = Max(L0, mx - 600), w1 = Min(L1, mx + 600); Warn(w0, hy - 34, w1 - w0, 68, .45f); foreach (var h in hands) h.glow = 1; tele = .45f; yield return .45f; foreach (var h in hands) { h.rate = 0; h.harm = true; } Sfx("whip", 1.2f, 1.1f); yield return Frames(.7f, k => { foreach (var h in hands) { h.x = Clamp(h.x + h.s * sp, L0 + 40, L1 - 40); h.y = hy; } }); foreach (var h in hands) h.harm = false;
            }
            foreach (var h in hands) { h.Aim(h.x, GY - 32, 7); h.open = .75f; h.rest = h.press = true; h.rot = PI / 2; } yield return .3f; foreach (var h in hands) Rest(h); yield return Throw(hands, .42f); yield return .15f;
        }

        // ---------------------------------------------------------------- CRESCENTS: thrown, and they come back. Bonk one home.
        class Crescent : Shot
        {
            readonly Selene who; readonly Vector2 dir; float s, spin; public Crescent(Selene o, float X, float Y, float a, float sp) : base(o.g, X, Y, Cos(a) * sp, Sin(a) * sp, new Opt { art = "shot/selene_crescent", r = 17, life = 3.4f, pierce = true, ignoreWalls = true, parry = true, quiet = true, tint = Color.white }) { who = o; dir = new Vector2(Cos(a), Sin(a)); s = sp; }
            public override void Step(float dt)
            {
                if (who.dead || who.mode != "fight") { Die(false); return; } spin += dt * 14; if (friendly) { float a = Atan2(who.cy - cy, who.cx - cx); vx = Cos(a) * 980; vy = Sin(a) * 980; base.Step(dt); return; }
                s -= 820 * dt; if (s > 0 && cy > who.GY - 16) { s *= -.55f; g.fx.Dust(cx, who.GY, 4, g.look.dust, 160); g.fx.Spark(cx, cy, 8, Silver, 300, -1.57f, 2); g.snd.Play("clink", .7f); } vx = dir.x * s; vy = dir.y * s; base.Step(dt); if (Rnd() < .2f) g.fx.Spark(cx, cy, 1, Silver, 60, 0, TAU, .1f, .35f);
            }
            public override bool OnBonk(float dmg, int d) { if (friendly) return false; friendly = true; harmful = hittable = false; damage = 45; o.pierce = false; life = 2; g.snd.Play("parry"); g.HitStop(.08f); g.fx.Ring(cx, cy, 6, 50, .3f, Warm); g.fx.Spark(cx, cy, 12, Warm); return true; }
            public override void Render(float a, float dt) { base.Render(a, dt); tr.localRotation = Quaternion.Euler(0, 0, -spin * Mathf.Rad2Deg); tr.localScale = Vector3.one * 1.15f; }
        }
        IEnumerator Crescents()
        {
            var volleys = phase >= 3 ? new[] { 2, 2, 1, 2 } : phase >= 2 ? new[] { 1, 2, 2 } : new[] { 1, 1, 2 }; for (int v = 0; v < volleys.Length; v++) { var hs = volleys[v] == 2 ? hands : new[] { hands[(v + (bead.cx > cx ? 1 : 0)) % 2] }; yield return Throw(hs, phase >= 3 ? .45f : .55f); yield return v % 2 == 0 ? .12f : .4f; if (v < volleys.Length - 1) yield return Slip(bead.cx + (v % 2 == 0 ? 1 : -1) * (cx > bead.cx ? -1 : 1) * 340, v % 2 == 0 ? RestY() - 40 : GY - 150); hold = false; } yield return .3f;
        }
        IEnumerator Throw(Hand[] hs, float wind)
        {
            float Off(Hand h) => hs.Length == 2 ? h.s * .32f : 0; foreach (var h in hs) { h.crescent = true; h.glow = 1; h.open = .8f; } tele = wind; eyeOpen = 1; Sfx("charge", .8f, 1.2f); var ls = new List<Fx.LineWarning>(); foreach (var h in hs) ls.Add(WarnLine(h.x, h.y, h.x, h.y, 34, wind));
            yield return Frames(wind, k => { for (int i = 0; i < hs.Length; i++) { var h = hs[i]; float a = AimFrom(h, bead, Off(h)); h.Aim(cx + h.s * (R + 92) - Cos(a) * 34 * k, cy + 30 - Sin(a) * 34 * k, 9); h.rot = Mathf.LerpAngle(h.rot * 57.3f, a * 57.3f, .2f) / 57.3f; ls[i].a = new Vector2(h.x + Cos(a) * 60, h.y + Sin(a) * 60); ls[i].b = h.y + Sin(a) * 380 > GY ? RayEnd(new Vector2(h.x, h.y), a) : new Vector2(h.x + Cos(a) * 380, h.y + Sin(a) * 380); } });
            foreach (var h in hs) { float a = AimFrom(h, bead, Off(h)); g.Add(new Crescent(this, h.x + Cos(a) * 60, h.y + Sin(a) * 60, a, 760 * Mathf.Sqrt(speedMul))); h.Aim(h.x + Cos(a) * 70, h.y + Sin(a) * 70, 14); h.crescent = false; h.open = 1.1f; } Sfx("throw", 1.3f); yield return .16f; foreach (var h in hs) Rest(h); eyeOpen = .6f;
        }

        // ---------------------------------------------------------------- STARFALL: the pins leave her crown, hang at the top of the sky, and come down in ranks; the next rank falls between the last
        IEnumerator Starfall(int waves = 0)
        {
            if (waves == 0) { waves = 3; yield return Slip(bead.cx + (cx > bead.cx ? -1 : 1) * 250, RestY() - 40); } hold = false; eyeOpen = 1; mouth = .5f; tele = .5f; shed = 1; Sfx("bell"); foreach (var h in hands) { h.Aim(cx + h.s * (R + 100), cy - 74, 6); h.open = 1.1f; h.glow = 1; } yield return Frames(.3f, k => { foreach (var h in hands) h.rot = Lerp(h.rot, -PI / 2 + h.s * .4f, .14f); }); const float sp = 112; float root = bead.cx + Rand(-sp / 2, sp / 2), top = TopY;
            for (int q = 0; q < waves; q++)
            {
                var xs = new List<float>(); for (int k = -7; k <= 7; k++) { float X = root + q % 2 * sp / 2 + k * sp; if (X > L0 + 16 && X < L1 - 16) xs.Add(X); } float warn = q == 0 ? .8f : .62f; foreach (var X in xs) { marks.Add(new Mark { x = X, y = top + 40, t = warn, max = warn, pin = true, sr = Art.Put(g.actors, "shot/selene_pin", Art.Actor + 9, U.W(X, top + 40), .8f, -90) }); Warn(X - 12, top + 40, 24, GY - top - 40, warn); }
                Sfx("warn"); yield return Frames(warn, k => { foreach (var h in hands) h.Aim(cx + h.s * (R + 100), cy - 74 - 14 * k, 9); }); foreach (var h in hands) { h.Aim(cx + h.s * (R + 110), cy + 60, 14); h.rot = PI / 2 + h.s * .2f; } Sfx("drop", .9f); foreach (var X in xs) PinFall(X, top + 40); yield return phase >= 3 ? .35f : .5f; if (q < waves - 1) foreach (var h in hands) { h.Aim(cx + h.s * (R + 100), cy - 74, 9); h.rot = -PI / 2 + h.s * .4f; }
            }
            shed = 0; foreach (var h in hands) Rest(h); eyeOpen = .6f; mouth = 0; hold = false; yield return .5f;
        }
        Shot Star(float X, float Y, float VX, float VY, float r, bool walls = false) { var z = Fire(X, Y, VX, VY, new Opt { art = "shot/selene_star", r = r, life = 4, tint = Color.white, ignoreWalls = walls }); g.Add(new Tail(z, Cream.A(.7f), .62f, 3.4f)); return z; }

        // ---------------------------------------------------------------- RESTRING: fingertip threads. Caught, Bead is reeled in and the hand closes
        IEnumerator Restring()
        {
            yield return Slip(bead.cx + (cx > bead.cx ? -1 : 1) * 300, RestY() + 60); hold = false; int n = phase + 1; Hand caught = null; eyeOpen = 1; for (int i = 0; i < n && caught == null; i++)
            {
                var h = hands[(i + (bead.cx > cx ? 1 : 0)) % 2]; h.Aim(Clamp(cx + h.s * (R + 150), L0 + 60, L1 - 60), cy - 10 + i * 30, 9); h.glow = 1; h.open = .35f; float warn = i == 2 ? 1.05f : .85f, aim = AimFrom(h, bead); tele = warn; Sfx("rustle"); var s = Line(new Vector2(h.x, h.y), new Vector2(h.x, h.y), warn, .34f, 9, false, "whip"); s.harm = false;
                s.track = q => { if (q.t < warn * .68f) aim = AimFrom(h, bead); h.rot = Mathf.LerpAngle(h.rot * 57.3f, aim * 57.3f, .25f) / 57.3f; q.a = new Vector2(h.x + Cos(h.rot) * 74, h.y + Sin(h.rot) * 74); q.b = RayEnd(q.a, aim); if (q.on && caught == null && bead.invuln <= 0 && SegDist(bead.cx, bead.cy, q.a, q.b) < 18) { caught = h; reel = new Reel { t = .4f, h = h }; q.live = 0; Sfx("tangleHit", 1.2f); fx.Ring(bead.cx, bead.cy, 40, 6, .3f, Silver); } };
                yield return Frames(i == n - 1 ? warn + .34f : .36f, null);
            }
            if (caught == null) { yield return Frames(.2f, null); }
            if (caught != null)
            {   // reeled in: the fist closes round Bead. Dash out of it
                var h = caught; yield return .4f; h.tx = h.x; h.ty = h.y; h.rate = 0; h.open = 1.15f; h.glow = 1; WarnCircle(h.x, h.y, 60, .42f); tele = .42f; Sfx("charge"); yield return .42f; h.open = 0; Sfx("slam"); Shake(6, .2f); Zone(h.x - 52, h.y - 48, 104, 96, .14f); fx.Ring(h.x, h.y, 60, 8, .25f, Silver); fx.Spark(h.x, h.y, 14, Silver, 400); yield return .35f;
            }
            else yield return .6f; foreach (var h in hands) Rest(h); eyeOpen = .6f; hold = false; yield return .3f;
        }

        // ---------------------------------------------------------------- ROSARY: the six Great Beads hang a dome of thread over Bead with one empty place, then the necklace tightens
        IEnumerator Rosary()
        {
            GrowBeads(cx, cy); lifted = true; yield return Slip(Clamp(bead.cx, L0 + 260, L1 - 260), GY - 352); hold = false; int reps = phase >= 3 ? 2 : 1, lastGap = -1; for (int r = 0; r < reps; r++)
            {
                var c = new Vector2(Clamp(bead.cx, L0 + 260, L1 - 260), GY - 12); int gap = lastGap < 0 ? UnityEngine.Random.Range(0, 7) : lastGap < 3 ? Pick(4, 5, 6) : Pick(0, 1, 2); lastGap = gap; Vector2 Node(int i, float s = 1) { float a = PI + i / 6f * PI; return c + new Vector2(Cos(a), Sin(a)) * 235 * s; }
                eyeOpen = 1; tele = .5f; Sfx("bell"); foreach (var h in hands) { h.Aim(cx + h.s * (R + 60), cy + 120, 7); h.rot = PI / 2; h.open = .35f; h.glow = 1; } for (int i = 0, j = 0; i < 7; i++) if (i != gap) { var q = beads[j++]; var p = Node(i); q.free = true; q.tx = p.x; q.ty = p.y; q.rate = 7; q.slot = i; } clasp = Node(gap); yield return .45f;
                float warn = phase >= 3 ? .8f : .95f; const float tight = .7f; bool first = true; for (int i = 0; i < 6; i++) { var a = beads.Find(q => q.slot == i); var b = beads.Find(q => q.slot == i + 1); if (a == null || b == null) continue; Line(new Vector2(a.x, a.y), new Vector2(b.x, b.y), warn, tight + .1f, 12, false, first ? "whip" : null).track = s => { s.a = new Vector2(a.x, a.y); s.b = new Vector2(b.x, b.y); }; first = false; }
                Sfx("rustle"); yield return warn; Sfx("charge"); foreach (var h in hands) { h.open = 0; h.rot = h.s > 0 ? PI * .8f : PI * .2f; } yield return Frames(tight, k => { float s = 1 - .8f * Ease(k); foreach (var q in beads) if (q.slot >= 0) { var p = Node(q.slot, s); q.x = q.tx = p.x; q.y = q.ty = p.y; } clasp = Node(gap, s); });
                Shake(6, .25f); Sfx("clink", 1.3f); fx.Ring(c.x, c.y - 30, 60, 10, .3f, Silver); fx.Spark(c.x, c.y - 30, 16, Warm, 360); clasp = null; yield return .15f; foreach (var q in beads) { q.free = false; q.slot = -1; } if (r < reps - 1) { yield return Slip(Clamp(bead.cx, L0 + 260, L1 - 260) + (cx > bead.cx ? -1 : 1) * 150, GY - 352); hold = false; }
            }
            foreach (var h in hands) Rest(h); lifted = false; yield return .2f;
        }

        // ---------------------------------------------------------------- TIDE: breathes Bead up toward her face, then breathes out a ring of stars
        IEnumerator Tide()
        {
            yield return Slip(bead.cx + Pick(-1, 1) * 160, RestY() - 30); hold = true; eyeOpen = 1; mouth = .3f; for (int i = 0; i < 3; i++) fx.Ring(cx, cy, 420 - i * 60, R, .6f, Silver.A(.6f)); foreach (var h in hands) { h.Aim(cx + h.s * (R + 104), cy - 50, 6); h.rot = -PI / 2 - h.s * .5f; h.open = 1.1f; } tele = .6f; Sfx("phase"); yield return .6f; pull = 1.4f / speedMul; pulling = true; yield return Drift(bead.cx < cx ? -60 : 60, -46, 1.35f); pulling = false;
            tele = .5f; mouth = .1f; frown = 1; WarnCircle(cx, cy, R + 40, .5f); Sfx("warn"); foreach (var h in hands) { h.Aim(cx + h.s * 70, cy + 10, 9); h.rot = -PI / 2 + h.s * .6f; } yield return .5f; mouth = 1; int n = 12 + phase * 2; float a0 = Rand(0, TAU); foreach (var h in hands) { h.Aim(cx + h.s * (R + 160), cy, 14); h.rot = h.s > 0 ? 0 : PI; } void Ring(float a) { Shot rim = null; for (int i = 0; i < n; i++) rim = Star(cx + Cos(a + i * TAU / n) * 40, cy + Sin(a + i * TAU / n) * 40, Cos(a + i * TAU / n) * 250, Sin(a + i * TAU / n) * 250, 9, true); g.Add(new Lace(this, cx, cy, 40, 240, 1.9f, .75f, rim)); Shake(6, .4f); Sfx("burst"); }
            Ring(a0); if (phase >= 3) { yield return .45f; Ring(a0 + PI / n); } yield return .3f; mouth = frown = 0; eyeOpen = .6f; foreach (var h in hands) Rest(h); yield return .3f; yield return Fall(1, .5f);
        }

        // ---------------------------------------------------------------- SPILL: light runs from the crack, pools and burns; then she sweeps the floor
        IEnumerator Spill()
        {
            yield return Slip(Clamp(bead.cx, L0 + 300, L1 - 300), RestY() - 20); hold = true; weep = 1.3f; eyeOpen = 1; tele = .6f; Sfx("charge"); foreach (var h in hands) { h.Aim(cx + h.s * 96, cy + 40, 6); h.rot = -PI / 2 - h.s * .1f; h.open = .7f; } const float sp = 235, W = 116, T = .8f, G = 1300; var xs = new List<float>(); float o = Rand(-40, 40); for (int i = -2; i <= 2; i++) { float X = bead.cx + o + i * sp; if (X > L0 + 60 && X < L1 - 60 && Land(X)) xs.Add(X); }
            foreach (var X in xs) Warn(X - W / 2, GY - 22, W, 22, .6f + T); yield return .6f; float sx = cx + 40, sy = cy + 10; foreach (var h in hands) { h.Aim(cx + h.s * (R + 90), cy - 40, 12); h.open = 1.1f; } float tm = T / speedMul; foreach (var X in xs) { var v = ArcVel(sx, sy, X, GY - 8, tm, G); float X0 = X; Fire(sx, sy, v.x, v.y, new Opt { art = "shot/selene_drop", r = 10, gravity = G, life = tm, ignoreWalls = true, noScale = true, tint = Color.white, onDie = s => { if (mode != "fight") return; pools.Add(new Pool { x = X0, w = W, t = 3.2f, max = 3.2f, sr = Art.Put(g.actors, "shot/selene_pool", Art.Actor + 10, U.W(X0, GY + 2)) }); Zone(X0 - W / 2 + 6, GY - 12, W - 12, 12, 3 / speedMul); fx.Spark(X0, GY - 6, 10, Silver, 340, -1.57f, 1.6f); fx.Ring(X0, GY - 4, 6, 60, .3f, Silver); Sfx("splash", .7f); } }); }
            Sfx("spit", 1.3f); Shake(4); yield return T + .3f; weep = .6f; foreach (var h in hands) Rest(h); hold = false; Chain(Rnd() < .55f ? "clap" : "beam"); yield return .25f;
        }

        // ---------------------------------------------------------------- MOONRISE: up at one edge of the sky and down at the other, letting stars go as she passes over. Two, a wait, two.
        IEnumerator Moonrise()
        {
            int n = phase >= 3 ? 2 : 1, d = bead.cx > (L0 + L1) / 2 ? 1 : -1; if (Rnd() < .3f) d = -d; for (int r = 0; r < n; r++) { yield return Cross(d, phase >= 3 ? 1.9f : phase == 2 ? 2.1f : 2.4f); d = -d; if (r < n - 1) yield return .1f; } yield return Throw(phase >= 2 ? hands : new[] { hands[bead.cx > cx ? 1 : 0] }, .45f); yield return Slip(bead.cx + (cx > bead.cx ? -1 : 1) * 130, RestY()); hold = false; yield return .15f;
        }
        IEnumerator Cross(int d, float T)
        {
            float span = Min(L1 - L0 - 2 * (R + 40), 1150), Xm = Clamp(bead.cx, L0 + R + 40 + span / 2, L1 - R - 40 - span / 2), Xa = Xm - d * span / 2, Xb = Xm + d * span / 2, up = Min(200, GY - 200 - arena.y - R); Vector2 P(float u) => new Vector2(Lerp(Xa, Xb, u), GY - 190 - Sin(u * PI) * up); yield return Slip(Xa, GY - 190); hold = true; eyeOpen = 1;
            const float lead = .5f; var at = new List<float>(); foreach (float o in new[] { -250f, -130f, 90f, 200f }) { float u = (bead.cx + d * o - Xa) / (Xb - Xa); if (u > .04f && u < .98f) at.Add(u); } int told = 0, shed = 0; foreach (var h in hands) { h.open = 1.1f; h.glow = 1; }
            for (float t = 0; t < T; t += speedMul / 60)
            {
                float u = t / T; var p = P(u); SetC(p.x, p.y); while (told < at.Count && t >= at[told] * T - lead) { var q = P(at[told]); tele = lead; foreach (int s in new[] { -1, 0, 1 }) Warn(q.x + s * 54 - 12, q.y, 24, GY - q.y, Max(.35f, at[told] * T - t)); told++; }
                while (shed < at.Count && t >= Max(at[shed] * T, .36f)) { var q = P(at[shed]); foreach (int s in new[] { -1, 0, 1 }) Star(q.x + s * 54, q.y + 30, 0, 780, 11); Sfx("drop", .7f); foreach (var h in hands) h.glow = 1; shed++; } yield return null;
            }
            hold = false;
        }

        // ---------------------------------------------------------------- SICKLE: a crescent on a thread, swinging. Over, back, she hangs at the top ... and down.
        IEnumerator Sickle() { yield return Swings(phase >= 3 ? 4 : 3); yield return Land_(); hold = false; yield return .15f; }
        IEnumerator Land_() { hang = null; form = 0; swing = 0; worn = false; Put(cx, cy); yield return null; }
        IEnumerator Swings(int n)
        {
            const float L = 560; float px_ = Clamp(bead.cx, L0 + 400, L1 - 400), top = GY - 64 - L; int s = bead.cx < cx ? 1 : -1; float A(int sd, float at) => sd * Min(1.02f, Mathf.Asin(Min(.99f, (sd > 0 ? L1 - 62 - at : at - L0 - 62) / L))); Vector2 P(float a) => new Vector2(px_ + Sin(a) * L, top + Cos(a) * L); swing = A(s, px_); { var p = P(swing); hang = new Vector2(px_, top); yield return Slip(p.x, p.y, 1); SetC(p.x, p.y); }
            for (int i = 0; i < n; i++)
            {
                bool pause = i == n - 1; float lead = i == 0 ? .7f : .5f, T = phase >= 3 ? .78f : i == 0 ? 1 : .86f; if (pause) { fx.Ring(cx, cy, 80, 20, .35f, Silver); Sfx("bell", .5f, 1.4f); yield return .42f; } float p0 = px_, p1 = Clamp(px_ + Clamp(bead.cx - px_, -170, 170), L0 + 400, L1 - 400), aw = swing, a0 = A(s, p1), a1 = A(-s, p1); px_ = p1; tele = lead; Sfx("charge", .7f, 1.2f); var q = P(a0 * .96f); for (int j = 1; j <= 8; j++) { var r = P(Lerp(a0, a1, .02f + j * .12f)); WarnLine(q.x, q.y, r.x, r.y, 104, lead); q = r; }
                yield return Frames(lead, k => { px_ = Lerp(p0, p1, Ease(Min(1, k * 1.6f))); swing = Lerp(aw, a0, Ease(Min(1, k * 1.6f))) * (1 - .08f * Sin(Min(1, k * 1.2f) * PI)); var c = P(swing); SetC(c.x, c.y); hang = new Vector2(px_, top); }); blade = true; Sfx("whip", 1.1f, .7f);
                yield return Frames(T, k => { swing = Lerp(a0, a1, .5f - .5f * Cos(k * PI)); var c = P(swing); SetC(c.x, c.y); blade = k > .06f && k < .94f; if (Rnd() < .5f) fx.Spark(c.x, c.y + 40, 1, Silver, 90, 1.57f, 1, .12f, .5f); if (k > .47f && k < .53f && Land(c.x)) fx.Dust(c.x, GY, 1, look.dust, 200); }); blade = false; s = -s;
            }
            hang = null;
        }

        // ---------------------------------------------------------------- FALL: the whole moon comes down on Bead. She is up again before the dust is, and near the end she comes down twice, or three times
        IEnumerator Fall(int times, float breath)
        {
            for (int i = 0; i < times; i++) yield return Drop(i == 0 ? .72f : .5f, i == 0); yield return Breath(breath);
        }
        IEnumerator Drop(float wind, bool first)
        {
            if (first) yield return Slip(bead.cx, GY - 420); else { eyeOpen = .8f; yield return Glide(bead.cx, GY - 400, .34f); } hold = true; eyeOpen = .15f; tele = wind; Sfx("charge", 1, .7f); foreach (var h in hands) { h.Aim(cx + h.s * (R + 60), cy - 90, 7); h.rot = -PI / 2 + h.s * .5f; h.open = 1.1f; } float X = Clamp(bead.cx, L0 + 110, L1 - 110); var w_ = Warn(X - 92, GY - 176, 184, 176, wind); yield return Frames(wind, k => { if (k < .5f) X = Clamp(bead.cx, L0 + 110, L1 - 110); w_.box.x = X - 92; SetC(Lerp(cx, X, .14f), GY - 420 + Clamp(0, arena.y + R + 4 - GY + 420, 400) - Sin(k * PI / 2) * 14); foreach (var h in hands) h.Aim(cx + h.s * (R + 60), cy - 90, 9); });
            falling = true; float y0 = cy, x0 = cx; yield return Frames(.2f, k => { SetC(Lerp(x0, X, k), Lerp(y0, LowY, k * k)); foreach (var h in hands) h.Aim(cx + h.s * (R + 70), cy - 70, 16); }); falling = false; Zone(X - 92, GY - 176, 184, 176, .1f); Shake(12, .5f); g.HitStop(.06f); g.cam.Kick(0, 6); Sfx("slam", 1.4f, .7f); fx.Ring(X, GY - 40, 40, 260, .5f, Silver); g.Add(new Lace(this, X, GY - 60, 60, 380, .8f, .7f)); foreach (int s in new[] { -3, -2, 2, 3 }) g.Add(new Bloom(this, X + s * 46, GY, .56f - Abs(s) * .07f)); foreach (int s in new[] { -1, 1 }) fx.Dust(X + s * 70, GY, 12, look.dust, 340); fx.Fluff(X, GY - 60, 14, Palette.Cotton, 380); Squash(1.12f, .86f);
            if (phase >= 2) foreach (int s in new[] { -1, 1 }) Shockwave(X + s * 90, s, 430, 32, new Opt { life = 1.6f, tint = Silver }); yield return .3f;
        }

        // ---------------------------------------------------------------- CUTS: a crescent again, thrown by nobody. Through Bead, and through, and through; each cut leaves a silver thread hanging where it went, and the thread pulls tight
        IEnumerator Cuts()
        {
            int n = phase + 2, s = bead.cx < cx ? 1 : -1; hang = null; for (int i = 0; i < n; i++)
            {
                float X = Clamp(bead.cx, L0 + 90, L1 - 90); bool low = i == n - 1; var p = new Vector2(Clamp(X + s * (low ? 470 : 340), L0 + R + 24, L1 - R - 24), low ? GY - 62 : Max(arena.y + R + 8, GY - 400)); if (low && Abs(p.x - X) < 260) { s = -s; p.x = Clamp(X + s * 470, L0 + R + 24, L1 - R - 24); }
                yield return Slip(p.x, p.y, 1, .15f); hold = true; SetC(p.x, p.y); float lead = i == 0 ? .6f : phase >= 3 ? .4f : .46f; tele = lead; Sfx("charge", .7f, 1.3f); Vector2 aim = default, q = default; float D() { aim = new Vector2(bead.cx, low ? GY - 62 : Min(bead.cy, GY - 40)) - p; if (aim.magnitude < 40) aim = new Vector2(-s, .8f); aim.Normalize(); return Atan2(aim.y, aim.x); } float a = D();
                Vector2 End() { float t = low ? 860 : 1100; if (aim.y > .01f) t = Min(t, (GY - 58 - p.y) / aim.y); if (aim.x > .01f) t = Min(t, (L1 - 62 - p.x) / aim.x); else if (aim.x < -.01f) t = Min(t, (L0 + 62 - p.x) / aim.x); return p + aim * Max(60, t); }
                q = End(); var l = WarnLine(p.x, p.y, q.x + aim.x * 44, q.y + aim.y * 44, 104, lead); yield return Frames(lead, k => { if (k < .55f) { a = D(); q = End(); l.b = q + aim * 44; } swing = a + PI / 2 - Ease(k) * 1.1f; SetC(p.x - aim.x * 34 * Ease(k), p.y - aim.y * 34 * Ease(k)); });
                blade = true; Sfx("whip", 1.2f, .8f + i * .08f); float T = (q - p).magnitude / 1650, w0 = swing; yield return Frames(T, k => { SetC(Lerp(p.x, q.x, k), Lerp(p.y, q.y, k)); swing = w0 + k * 7; if (Rnd() < .7f) fx.Spark(cx, cy, 1, Silver, 120, a + PI, 1, .13f, .5f); }); blade = false; Shake(4, .15f); if (q.y > GY - 70) { fx.Dust(q.x, GY, 7, look.dust, 260); g.Add(new Bloom(this, q.x, GY, .4f)); }
                Line(p, q, .5f, .26f, 12, false, "clink"); s = -s; yield return low ? .3f : .06f;
            }
            yield return Land_(); hold = false; yield return .1f;
        }

        // ---------------------------------------------------------------- WALTZ: one hand along the floor, the other from above, and she turns. One, two, three
        IEnumerator Waltz()
        {
            int turns = phase >= 2 ? 3 : 2, s = bead.cx < cx ? 1 : -1; float beat = phase >= 3 ? .4f : phase == 2 ? .44f : .5f; eyeOpen = 1; for (int i = 0; i < turns; i++)
            {
                yield return Slip(bead.cx + s * 210, RestY() + 24, 0, .16f); hold = false; var a = hands[s > 0 ? 1 : 0]; var b = hands[s > 0 ? 0 : 1];
                // one: jump
                float x0 = Clamp(bead.cx + s * 300, L0 + 50, L1 - 50), x1 = Clamp(bead.cx - s * 300, L0 + 50, L1 - 50), ly = GY - 32; a.Aim(x0, ly, 12); a.rot = s > 0 ? PI : 0; a.open = 1.1f; a.glow = 1; Warn(Min(x0, x1) - 40, GY - 58, Abs(x1 - x0) + 80, 58, beat); tele = beat; Sfx("rustle"); b.Aim(cx - s * (R + 90), cy - 60, 8); b.rot = -PI / 2; b.open = 1; yield return Frames(beat, k => a.rot = s > 0 ? PI : 0);
                a.rate = 0; a.harm = a.press = true; a.y = ly; Sfx("whip", 1.1f, .9f); yield return Frames(Abs(x1 - x0) / 1500, k => { a.x = Lerp(x0, x1, k); a.y = ly; if (Rnd() < .6f) fx.Dust(a.x, GY, 1, look.dust, 150); }); a.harm = a.press = false; a.Aim(a.x - s * 40, GY - 190, 6);
                // two: away
                float X = Clamp(bead.cx, L0 + 80, L1 - 80); b.Aim(X, GY - 240, 16); b.glow = 1; b.open = 1.1f; var q = Warn(X - 75, GY - 50, 150, 50, beat); tele = beat; yield return Frames(beat, k => { if (k < .5f) X = Clamp(bead.cx, L0 + 80, L1 - 80); b.tx = X; q.box.x = X - 75; b.rot = Mathf.Lerp(b.rot, PI / 2, .25f); b.slam = k; });
                b.slam = 0; b.rate = 0; b.harm = b.press = true; float bx = b.x, by = b.y; yield return Frames(.1f, k => { b.x = Lerp(bx, X, k); b.y = Lerp(by, GY - 34, k * k); }); Shake(7, .25f); Sfx("slam", 1.1f, 1.1f); Zone(X - 75, GY - 50, 150, 50, .1f); fx.Spark(X, GY - 6, 14, Silver, 460, -1.57f, 2.6f); g.Add(new Bloom(this, X, GY, .5f)); yield return .08f; b.harm = false; b.rest = true;
                // three: she turns, and her hem throws petals of light
                Squash(.84f, 1.12f); Sfx("glint", .8f); int m = phase >= 3 ? 9 : 7; for (int j = 0; j < m; j++) { float u = (j / (m - 1f) - .5f) * 2.3f + PI / 2; Star(cx + Cos(u) * 70, cy + Sin(u) * 70, Cos(u) * 260, Sin(u) * 260, 9); } g.Add(new Lace(this, cx, cy, 60, 200, .9f, .7f)); yield return beat * .8f; foreach (var h in hands) Rest(h); s = -s;
            }
            hold = false; eyeOpen = .6f; yield return .12f;
        }

        // ---------------------------------------------------------------- MONTH: every shape she has, one after the other
        IEnumerator Month()
        {
            yield return Swings(2); hang = null; form = 0; swing = 0; yield return Cross(bead.cx > cx ? 1 : -1, 1.6f); yield return Slip(bead.cx + Pick(-1, 1) * 240, RestY() - 20); yield return Throw(hands, .42f); yield return Fall(3, .7f);
        }

        // ---------------------------------------------------------------- ECLIPSE: the new moon. All that is left of her is a ring of light, and it wanders. Stay in it: the dark has hands.
        IEnumerator Eclipse()
        {
            noStagger = true; yield return Slip(bead.cx, GY - 74, 2, .3f); hold = true; handsOut = false; dimTo = .62f; Mood("#7f8cf0", .2f, .7f); Sfx("bossRoar", .8f, .7f); float want = phase >= 3 ? 142 : 176, X = cx, v = 0, turn_ = 1.3f, outT = -.6f, starT = 1.5f, T = phase >= 3 ? 6.4f : 5.4f, sp = phase >= 3 ? 168 : 136; int d = bead.cx < (L0 + L1) / 2 ? 1 : -1, k = 0; yield return Frames(.5f, q => { ringR = Lerp(420, want, Ease(q)); }); count = 0;
            for (float t = 0; t < T; t += speedMul / 60)
            {
                turn_ -= speedMul / 60; if (turn_ < 0) { turn_ = Rand(1.1f, 2); if (Rnd() < .5f) { d = -d; Sfx("tick", .8f, .6f); } } if (X < L0 + want + 20) d = 1; if (X > L1 - want - 20) d = -1; v = Lerp(v, d * sp, .05f); X += v * speedMul / 60; ringR = want + Sin(t * 5) * 3; SetC(X, GY - 74 - Abs(Sin(t * 1.1f)) * 34);
                bool lost = Hypot(bead.cx - cx, bead.cy - cy) > ringR + 16; outT = lost ? outT + speedMul / 60 : Min(outT, 0); if (outT > .3f) { outT = -.42f; var h = hands[k++ % 2]; g.Add(new Snatch(this, h, bead.cx, bead.cy, .44f)); }
                if ((starT -= speedMul / 60) < 0) { starT = phase >= 3 ? .8f : 1.05f; float sx = Clamp(bead.cx, L0 + 20, L1 - 20), y0 = Max(TopY, GY - 420); Warn(sx - 12, y0, 24, GY - y0, .55f); marks.Add(new Mark { x = sx, y = y0, t = .55f, max = .55f, sr = Art.Put(g.actors, "shot/selene_star", Art.Actor + 15, U.W(sx, y0), .5f, 0, false) }); g.After(.55f / speedMul / Game.Pace, () => { if (!dead && mode == "fight" && form == 2) Star(sx, y0, 0, 800, 11); }); }
                yield return null;
            }
            Sfx("bell", .8f, 1.2f); float r0 = ringR; yield return Frames(.4f, q => ringR = Lerp(r0, R, q)); foreach (var h in hands) Rest(h); handsOut = false; form = 0; Put(Clamp(cx, L0 + 200, L1 - 200), Min(cy, LowY)); shadow = 1; shadowRate = 5; shadowTo = 0; dimTo = 0; Day(); fx.Ring(cx, cy, R, R + 260, .6f, Silver); noStagger = false; hold = true; Sfx("burst"); { int n = 14; float a0 = Rand(0, TAU); Shot rim = null; for (int i = 0; i < n; i++) { float a = a0 + i * TAU / n; rim = Star(cx + Cos(a) * 60, cy + Sin(a) * 60, Cos(a) * 230, Sin(a) * 230, 9, true); } g.Add(new Lace(this, cx, cy, 60, 230, 1.7f, .75f, rim)); } shadowRate = 2.2f; shadowTo = Wane; yield return Breath(.8f);
        }
        /// A hand of hers out of the dark, closing where Bead was.
        class Snatch : Ent
        {
            readonly Selene o; readonly Hand h; readonly float X, Y, lead; bool shut; public Snatch(Selene o, Hand h, float X, float Y, float lead) : base(o.g, X, Y, 1, 1, "snatch") { this.o = o; this.h = h; this.X = X; this.Y = Y; this.lead = lead; o.WarnCircle(X, Y, 44, lead); o.handsOut = true; h.x = h.X = X + h.s * 190; h.y = h.Y = Y - 60; h.rot = h.rotC = h.s > 0 ? PI * .9f : PI * .1f; h.open = 1.1f; h.glow = 1; h.Aim(X + h.s * 96, Y - 14, 7); o.Sfx("rustle"); }
            public override void Step(float dt) { if (o.dead || o.mode != "fight" || o.form != 2) { dead = true; return; } float t = age * o.speedMul; if (!shut && t > lead) { shut = true; h.Aim(X + h.s * 40, Y, 30); h.open = 0; o.Zone(X - 36, Y - 36, 72, 72, .12f); o.Sfx("slam", .7f, 1.3f); o.fx.Spark(X, Y, 10, Silver, 320); } if (t > lead + .32f) { dead = true; h.Aim(X + h.s * 260, Y - 120, 6); } }
        }

        // ================================================================= the end of her, or not
        public override void Hurt(float dmg, int dir, string src)
        {
            float d = g.stats["desperate"] && save.hp == 1 && src != "bonk" ? dmg * 1.75f : dmg; if (mode == "fight" && hittable && !echo && hp - d <= 0 && save.Holds("voidThread")) { Break(); return; } base.Hurt(dmg, dir, src); if (open > 0 || stunned) fx.Fluff(Clamp(bead.cx, cx - 100, cx + 100), Clamp(bead.cy, cy - 100, cy + 100), 4, Palette.Cotton, 300);
        }
        /// Bead carries the Void Thread: she cracks open, and what was inside her comes out.
        void Break()
        {
            Interrupt(null); Ebb(); mode = "transform"; tfT = 0; hittable = harmful = false; hold = true; dimTo = .45f; hp = 1; foreach (var m in minions) if (!m.dead) m.Die(); foreach (var e in g.ents) if (e is Shot s && !s.friendly) s.dead = true; foreach (var h in hands) h.rate = 2; eyeOpen = 1; mouth = 1; frown = 0; weep = 1.6f; crack = 2; unravel = 1; shadowTo = 1;
            g.HitStop(.5f); g.hud.Flash(Color.white.A(.85f), 1); Shake(12, 3); g.cam.Punch(1); Sfx("bossDie"); g.cutscene = "bossIntro"; g.hud.Boss(null); g.snd.Music(null);
        }
        void Transform_(float dt)
        {
            float was = tfT; tfT += dt; weep = 1.6f; anim += dt; flashT -= dt; bool At(float t) => was < t && tfT >= t; Changing(dt); Animate(dt); Hang(dt); Tides(dt); g.cam.foe = new Vector2(cx, cy - 60); float k = Min(1, tfT / 2.6f); if (Rnd() < .3f + k) { fx.Bits(cx + Rand(-14, 30), cy + Rand(-70, 60), 2, Ink, 420 * (.5f + k), -1.57f, TAU, .3f, .9f); } if (Rnd() < k * .5f) Shake(3 + 4 * k, .1f);
            foreach (var h in hands) { h.Aim(cx + h.s * (60 + 20 * Sin(tfT * 30)), cy + 20, 5); h.rot = Lerp(h.rot, -PI / 2 + h.s * .62f, dt * 5); h.open = 1; } if (At(1.2f)) { Sfx("screech", 1.4f); g.hud.Flash(Ink.A(.6f), .5f); Shake(10, 1); fx.Ring(cx, cy, 20, 400, .8f, Palette.Plum); }
            if (At(1.6f)) Unstage(); if (At(2.6f)) { g.hud.Flash(Color.white, 1.2f); g.HitStop(.35f); Sfx("explode", 1.4f); Sfx("crystalBreak", 1.4f); fx.Fluff(cx, cy, 70, Palette.Cotton, 760, 0, TAU, .6f, 1.8f); fx.Bits(cx, cy, 60, Silver, 640, 0, TAU, .45f, 1.7f); fx.Bits(cx, cy, 50, Ink, 520, 0, TAU, .5f, 1.6f); fx.Ring(cx, cy, 20, 700, 1.3f, Color.white); foreach (var p in ScrapParts) if (p && p.enabled) fx.Scrap(p, Rand(-2, 2)); }
            if (tfT <= 2.75f) return; save.flags["boss_hollowthread"] = 0; var m = new Marker { kind = "boss", tx = Mathf.FloorToInt((arena.x + arena.w / 2) / 32), ty = Mathf.FloorToInt(Clamp(cy, arena.y + 120, GY - 160) / 32) }; sky = null; var next = Bosses.Make(g, "hollowthread", m); g.cutscene = null; if (next != null && !next.dead) { g.Add(next); next.StartFight(); } else { g.SetArena(false); } dead = true;
        }
        IEnumerable<SpriteRenderer> ScrapParts { get { foreach (var q in pins) yield return q; yield return mantle; yield return bust; foreach (var q in lids) yield return q; foreach (var q in brows) yield return q; yield return lips; foreach (var h in hands) foreach (var q in h.rig.root.GetComponentsInChildren<SpriteRenderer>()) if (q != h.halo) yield return q; } }

        protected override void OnDeath() { OnInterrupt(); Ebb(); hold = true; eyeOpen = 0; weep = 3; shadowTo = 0; foreach (var h in hands) { h.Aim(cx + h.s * 150, GY - 40, 1.2f); h.rot = PI / 2; h.open = .7f; } g.cam.focus = new Vector2(cx, cy - 20); g.cam.focusZoom = .82f; Sfx("bell", 1.3f, .6f); }
        protected override void OnFinish()
        {
            g.cam.focus = null; if (rising != null && !echo) { rising.root.SetParent(g.actors, true); g.Add(new Rise(g, this, rising.root, sky)); sky = null; risen = true; } g.Ending("A");
        }
        Rig rising; bool risen;
        /// Strung again: she goes back up to where the moon belongs.
        class Rise : Ent
        {
            readonly Transform t; readonly SpriteRenderer sky; readonly SpriteRenderer[] all; readonly Vector3 p0; readonly float s0; readonly Color[] c; public Rise(Game g, Selene o, Transform root, SpriteRenderer sky) : base(g, o.x, o.y, 1, 1, "rise") { t = root; this.sky = sky; p0 = t.position; s0 = t.localScale.x; all = t.GetComponentsInChildren<SpriteRenderer>(); c = new Color[all.Length]; for (int i = 0; i < c.Length; i++) c[i] = all[i].color; }
            public override void Step(float dt) { if (age > 9) dead = true; if (age < 3 && Rnd() < .4f) { var p = t.position; g.fx.Spark(p.x * 32 + Rand(-110, 110) * t.localScale.x, -p.y * 32 - 60, 1, Rnd() < .4f ? Warm : Silver, 120, 1.57f, 1, .14f, 1.2f); } }
            public override void Render(float a, float dt) { if (!t) return; float k = Mathf.Clamp01(age / 3), e = k * k * (3 - 2 * k), f = Mathf.Clamp01((k - .72f) / .28f), s = Lerp(s0, .42f, e); Vector3 to = sky ? sky.transform.position : p0 + new Vector3(3, 8); t.localScale = Vector3.one * s; t.position = Vector3.Lerp(p0, to - new Vector3(0, Mid * s), e) + Vector3.up * Sin(k * PI) * 1.2f; for (int i = 0; i < all.Length; i++) if (all[i]) all[i].color = c[i].A(c[i].a * (1 - f)); if (sky) sky.color = sky.color.A(Max(sky.color.a, f)); }
            public override void Gone() { if (t) Kit.Kill(t.gameObject); if (sky) sky.color = sky.color.A(1); }
        }
        public override void Gone()
        {
            if (sky) { sky.color = sky.color.A(1); if (!risen) sky.transform.localPosition = skyHome; } foreach (var q in new Component[] { scythe, halo, cord, waveA, waveB, deep, light }) if (q) Kit.Kill(q.gameObject); if (hands != null) foreach (var h in hands) { if (h.t) Kit.Kill(h.t.gameObject); if (h.moon) Kit.Kill(h.moon.gameObject); } foreach (var v in veil) if (v.l) Kit.Kill(v.l.gameObject); foreach (var q in beads) if (q.sr) Kit.Kill(q.sr.gameObject); foreach (var q in pools) if (q.sr) Kit.Kill(q.sr.gameObject); foreach (var q in marks) if (q.sr) Kit.Kill(q.sr.gameObject);
            if (gown) Kit.Kill(gown.gameObject); foreach (var h in hands ?? new Hand[0]) if (h.over != null) h.over.Kill(); foreach (var q in arms) if (q) Kit.Kill(q.gameObject); if (swoosh) Kit.Kill(swoosh.gameObject); foreach (var q in new Component[] { dark, claspPic, yarn, dizzy[0], dizzy[1], dizzy[2] }) if (q) Kit.Kill(q.gameObject); if (lens) UnityEngine.Object.DestroyImmediate(lens);
        }

        // ================================================================= the puppet
        SpriteRenderer sky; readonly SpriteRenderer dark, claspPic; readonly LineRenderer yarn; readonly SpriteRenderer[] dizzy = new SpriteRenderer[3], pins = new SpriteRenderer[13], drape = new SpriteRenderer[2], neck = new SpriteRenderer[2], bites = new SpriteRenderer[5], eyes = new SpriteRenderer[2], irisGlow = new SpriteRenderer[2], iris = new SpriteRenderer[2], lids = new SpriteRenderer[2], brows = new SpriteRenderer[2], tears = new SpriteRenderer[2];
        SpriteRenderer mantle, disc, seam, lips, mouthPic, crack1, crack2, thirdGlow, thirdPic, corona, aura; UnityEngine.Rendering.Universal.Light2D lamp; Mesh lens; MeshRenderer lensR; readonly float[] quiver = new float[13]; readonly Vector3[] vp = new Vector3[11];
        Hand MakeHand(int s)
        {
            var h = new Hand { s = s, x = cx + s * 74, y = cy + 118 }; h.X = h.x; h.Y = h.y; h.t = Kit.Node("hand", g.actors); h.rig = new Rig(h.t, "boss/selene_hand", Art.Actor + 7); var q = h.rig.root.GetComponentsInChildren<SpriteRenderer>(); h.pic = Array.FindAll(q, z => z != q[0]); h.halo = q[0]; h.halo.sharedMaterial = Art.Unlit; for (int i = 0; i < 5; i++) h.f[i] = new Cloth(h.rig.root, i == 0 ? "boss/selene_hand.thumb" : "boss/selene_hand.finger", 11, i == 0 ? 1 : 2 + i); q[q.Length - 1].sortingOrder = 9;
            h.moon = Art.Put(g.actors, "shot/selene_crescent", Art.Actor + 8, default, .9f); h.moon.enabled = false; return h;
        }
        void Collect()
        {
            var seen = new Dictionary<string, int>(); SpriteRenderer Nth(SpriteRenderer q, SpriteRenderer[] to, string n) { seen.TryGetValue(n, out int i); if (i < to.Length) to[i] = q; seen[n] = i + 1; return q; } int pn = 0; foreach (var q in rig.root.GetComponentsInChildren<SpriteRenderer>())
            {
                q.sortingOrder *= 10; string n = q.name.Substring("boss/selene.".Length); switch (n) { case "pin": case "pinb": case "pinm": pins[pn++] = q; break; case "mantle": mantle = q; break; case "disc": disc = q; break; case "seam": seam = q; break; case "lips": lips = q; break; case "mouth": mouthPic = q; break; case "crack1": crack1 = q; break; case "crack2": crack2 = q; break; case "third.glow": thirdGlow = q; break; case "third": thirdPic = q; break; case "drape": Nth(q, drape, n); break; case "neck": Nth(q, neck, n); break; case "eye": Nth(q, eyes, n); break; case "iris.glow": Nth(q, irisGlow, n); break; case "iris": Nth(q, iris, n); break; case "lid": Nth(q, lids, n); break; case "brow": Nth(q, brows, n); break; case "tear": Nth(q, tears, n); break; default: if (n.StartsWith("bite")) Nth(q, bites, "bite"); break; }
            }
            int under = drape[1].sortingOrder; for (int i = 0; i < 12; i++) { float u = i / 11f; var l = Art.Thread(rig.root, .042f, under + 1 + i % 3); l.sharedMaterial = Thread; l.textureScale = new Vector2(1.6f, 1); l.positionCount = vp.Length; l.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.6f, .8f), new Keyframe(1, .15f)); veil.Add(new Veil { l = l, a = -PI + .1f + u * (PI - .2f), len = .55f + i * 37 % 11 / 11f * .6f, ph = i * 1.7f }); }
            lens = new Mesh { name = "eclipse" }; lens.MarkDynamic(); var tri = new int[LN * 3]; for (int i = 0; i < LN; i++) { tri[i * 3] = 0; tri[i * 3 + 1] = 1 + (i + 1) % LN; tri[i * 3 + 2] = 1 + i; } lens.vertices = lv; lens.uv = lu; lens.colors = Array.ConvertAll(lv, _ => Color.white); lens.triangles = tri; lensR = Art.Mesh(rig.root, lens, new Material(Art.Unlit) { mainTexture = Art.Tex("boss/selene.velvet") }, seam.sortingOrder - 5, "eclipse"); lensR.transform.localPosition = new Vector3(0, Mid); UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
            corona = Art.Put(rig.root, "boss/selene.corona", disc.sortingOrder - 4, new Vector2(0, Mid), 1, 0, false); corona.color = Color.clear; lamp = Art.Lamp(body, Palette.Css("#fff1de"), .8f, 15, new Vector2(0, Mid)); aura = Art.Put(rig.root, "boss/selene.aura", -50, new Vector2(0, Mid), 1, 0, false); aura.color = Color.clear; fixedPic = Array.FindAll(rig.root.GetComponentsInChildren<SpriteRenderer>(), q => q != corona && q != aura && q != thirdGlow && Array.IndexOf(tears, q) < 0 && Array.IndexOf(irisGlow, q) < 0); foreach (var q in bites) q.enabled = false; crack1.enabled = crack2.enabled = false;
        }
        const int LN = 72; readonly Vector3[] lv = new Vector3[LN + 1]; readonly Vector2[] lu = new Vector2[LN + 1];
        /// The part of her the shadow covers: where two circles overlap.
        void Shade(float k)
        {
            const float a = 4.1f, b = 4.22f; float d = (1 - k) * 2.05f * a; if (k < .02f) { Array.Clear(lv, 0, lv.Length); lens.vertices = lv; return; } Vector2 o = new Vector2(d * .96f, d * .28f), dir = d > .001f ? o / o.magnitude : Vector2.right; d = o.magnitude; float lo = Max(-a, d - b); Vector2 M = dir * ((lo + a) / 2); float Reach(Vector2 u, Vector2 c, float r) { var q = M - c; float t = Vector2.Dot(q, u); return -t + Mathf.Sqrt(Max(0, t * t - q.sqrMagnitude + r * r)); }
            lv[0] = M; lu[0] = M / 8.4f + Vector2.one * .5f; for (int i = 0; i < LN; i++) { float an = i * TAU / LN; var u = new Vector2(Cos(an), Sin(an)); var p = M + u * Min(Reach(u, Vector2.zero, a), Reach(u, o, b)); lv[i + 1] = p; lu[i + 1] = p / 8.4f + Vector2.one * .5f; } lens.vertices = lv; lens.uv = lu; lens.RecalculateBounds();
        }
        static void Turn(SpriteRenderer q, float deg) => q.transform.localRotation *= Quaternion.Euler(0, 0, deg); static void Move(SpriteRenderer q, float X, float Y) => q.transform.localPosition += new Vector3(X, Y); static void Size(SpriteRenderer q, float X, float Y) => q.transform.localScale = Vector3.Scale(q.transform.localScale, new Vector3(X, Y, 1));

        protected override void Draw(float dt)
        {
            Shaped(dt); Streams(dt); var cam = g.cam.cam.transform.position; dark.transform.position = new Vector3(cam.x, cam.y, 0); dark.color = new Color(.012f, .016f, .05f, dim); if (sky && mode == "dying") sky.color = sky.color.A(0);
            for (int i = 0; i < 3; i++) { bool on = mode == "fight" && (stunned || open > 0); dizzy[i].enabled = on; if (!on) continue; float a = age * 5 + i * TAU / 3; dizzy[i].transform.position = U.W(cx + Cos(a) * 62, cy - R - 16 + Sin(a) * 14); dizzy[i].transform.rotation = Quaternion.Euler(0, 0, age * 200 + i * 40); }
            foreach (var h in hands) DrawHand(h, dt); foreach (var q in beads) { q.sr.transform.position = U.W(q.x, q.y); q.sr.transform.localScale = Vector3.one * (q.free ? .85f : .72f); q.sr.sortingOrder = q.free || Sin(q.a) >= 0 ? Art.Actor + 12 : Art.Actor; q.sr.transform.rotation = Quaternion.Euler(0, 0, Sin(age * 2 + q.a) * 14); }
            foreach (var q in marks) { float k = 1 - Max(0, q.t) / q.max; if (q.pin) { q.sr.transform.position = U.W(q.x, q.y - 150 * (1 - Ease(Mathf.Clamp01(k * 2))) + Sin(k * 40) * 2 * k); q.sr.color = Color.white.A(Mathf.Clamp01(k * 4)); continue; } q.sr.transform.position = U.W(q.x + Sin(q.t * 60) * k * 2, q.y); q.sr.transform.localScale = Vector3.one * (.25f + .45f * k); q.sr.transform.rotation = Quaternion.Euler(0, 0, k * 200); } foreach (var q in pools) { float k = Mathf.Clamp01((q.max - q.t) / .2f) * Mathf.Clamp01(q.t / .4f); q.sr.transform.localScale = new Vector3(q.w / 32 / 3.9f, k * (.9f + Sin(age * 6 + q.x) * .1f), 1); q.sr.color = Color.white.A(k); }
            claspPic.enabled = clasp != null; if (clasp is Vector2 cl) { claspPic.transform.position = U.W(cl.x, cl.y); claspPic.transform.localScale = Vector3.one * (1.45f + Sin(age * 12) * .16f); claspPic.transform.rotation = Quaternion.Euler(0, 0, Sin(age * 4) * 14); }
            yarn.enabled = reel != null; if (reel != null) { yarn.SetPosition(0, U.W(reel.h.X, reel.h.Y)); yarn.SetPosition(1, U.W(bead.cx, bead.cy)); } Gown(dt); if (rig == null) return;

            float vx_ = (cx - shownX) / Max(dt, .001f); shownX = cx; svx = Lerp(svx, Clamp(vx_, -500, 500), U.Damp(5, dt)); tilt = Lerp(tilt, Clamp(-svx * .018f, -7, 7) + Sin(age * .8f) * 1.1f + (stunned ? 7 : 0) + (mode == "transform" ? Sin(tfT * 47) * tfT * 1.4f : 0), U.Damp(4, dt)); var turn_ = Quaternion.Euler(0, 0, tilt); rig.root.localRotation = turn_; var piv = new Vector3(0, Mid); rig.root.localScale = Vector3.one * S_ * big; rig.root.localPosition = piv - turn_ * piv * S_ * big;
            // face
            if ((blinkT -= dt) < -.13f) blinkT = Rand(1.8f, 5); float lidE = Mathf.Clamp01(eyeC) * (blinkT < 0 && eyeC > .2f ? .15f : 1), hot = Max(tele > 0 ? 1 : 0, thirdC); var look_ = new Vector2(Clamp((bead.cx - cx) / 260, -1, 1), Clamp((cy - bead.cy) / 260, -1, 1)); for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1; bool shut = lidE < .14f; lids[i].enabled = shut; eyes[i].enabled = !shut; float gap = .4f + .6f * lidE; Size(eyes[i], 1, gap); Move(iris[i], look_.x * .2f, look_.y * .1f - .02f); irisGlow[i].transform.localPosition = iris[i].transform.localPosition; float g_ = lidE * (.35f + .5f * hot) * (dim > .1f || shadow > .7f ? 1.3f : 1); irisGlow[i].color = Color.white.A(g_); iris[i].enabled = !shut; Size(iris[i], 1 + hot * .12f, gap * (1 + hot * .12f)); float lean = -s * frownC * 13; Turn(eyes[i], lean); Turn(iris[i], lean);
                brows[i].enabled = false; bool cry = weepC > .04f || crack > 0; tears[i].enabled = cry; if (cry) { Size(tears[i], 1, .5f + weepC * .75f + Sin(age * 1.6f + i) * .05f); Turn(tears[i], Sin(age * 1.7f + i * 2) * 4 - tilt); tears[i].color = Color.white.A(Mathf.Clamp01(.35f + weepC + crack * .3f)); }
                float hang = Max(.5f, (GY - cy) / 32 - .7f), fold = Clamp(hang / 6.4f, .42f, 1); Size(drape[i], 1 + (1 - fold) * .25f, fold); drape[i].enabled = endK > .4f; Turn(drape[i], (i == 0 ? 1 : -1) * (1 - fold) * 46 + Sin(age * 1.1f + i * 2) * 2.4f - svx * .03f - tilt); float lie = 1 - Mathf.Clamp01(((GY - cy) / 32 - 2.8f) / 1.4f); Turn(neck[i], Sin(age * 1.5f + i) * 3 - tilt * .7f + (i == 0 ? -1 : 1) * lie * 40); Size(neck[i], 1 - lie * .2f, 1 - lie * .62f); if (crack > 0 && endK == 0) Size(neck[i], .72f, .72f);
            }
            float mo = mouthC; mouthPic.enabled = false; lips.enabled = false; Size(mouthPic, .55f + mo * .55f, .18f + mo * .9f); Size(lips, 1 - mo * .5f, 1 + mo); thirdPic.enabled = thirdC > .04f; seam.enabled = !thirdPic.enabled; Size(thirdPic, thirdC, .7f + .4f * thirdC); thirdGlow.color = Color.white.A(thirdC * (.6f + Sin(age * 30) * .1f)); thirdGlow.enabled = thirdC > .02f;
            // what has come apart
            crack1.enabled = crack == 1; crack2.enabled = crack > 1; for (int i = 0; i < 5; i++) bites[i].enabled = i == 4 ? crack > 0 : crack > 1; if (endK > .5f) { crack1.enabled = crack2.enabled = false; foreach (var q in bites) q.enabled = false; }
            for (int i = 0; i < 13; i++) { float n = Sin(age * 2.2f + i * 1.3f) * 1.2f + (tele > 0 ? Sin(age * 46 + i * 2) * 1.6f : 0); if (crack > 1 && endK < .5f) n += (i * 7 % 5 - 2) * 9; else if (crack > 0 && endK < .5f) n += (i * 7 % 5 - 2) * 3; Turn(pins[i], n); pins[i].transform.localPosition += pins[i].transform.localRotation * Vector3.up * shedC * 3.4f; if (flashT > 0) quiver[i] = 1; quiver[i] = Max(0, quiver[i] - dt * 4); pins[i].transform.localPosition += pins[i].transform.localRotation * Vector3.up * quiver[i] * .12f * Sin(age * 60 + i); }
            if (flashT <= 0) { disc.sharedMaterial = Art.Unlit; disc.color = new Color(1, .985f, .96f, disc.color.a); } Shade(shadow); corona.color = Color.white.A(Mathf.Clamp01((shadow - .75f) * 4) * (.75f + Sin(age * 5) * .12f)); corona.transform.localRotation = Quaternion.Euler(0, 0, age * 5); aura.color = Color.white.A((.34f + hot * .2f + Sin(age * 1.3f) * .04f) * (1 - Mathf.Clamp01(shadow)) * (mode is "dying" or "transform" ? 1 : Body)); aura.transform.localRotation = Quaternion.Euler(0, 0, age * 3); lamp.intensity = (Lerp(1.3f, .25f, shadow) + hot * .3f) * Mathf.Max(Body, vis * .7f) * (big > 1 || mode == "intro" ? 1.9f : 1);
            // silver coming off her, down over the night she wears
            var C = body.TransformPoint(piv); float frame = 1 + unravel * .4f + crack * .1f + (mode == "dying" ? .2f : 0), W = 4.05f * S_; foreach (var v in veil)
            {
                float sd = Cos(v.a), wild = unravel * .8f + (mode == "transform" ? 2 : 0) + .4f; Vector3 p0 = C + turn_ * new Vector3(sd * W, -Sin(v.a) * W); float L = (2.6f + v.len * 4.4f) * frame, sw = Sin(age * .9f + v.ph) * .5f + Sin(age * 2.3f + v.ph * 2) * .16f * (1 + wild); var p1 = p0 + new Vector3(sd * 1.3f, .5f - Abs(sd) * .3f); var p3 = new Vector3(C.x + sd * (W + 1 + v.len * .9f) + sw - svx * .004f * (1 + v.len), Max(C.y - W * .35f - L * .6f, -GY / 32 + .15f + v.len * .2f)); var p2 = new Vector3(p3.x - sw * .5f + sd * .4f, Lerp(p0.y, p3.y, .4f));
                for (int i = 0; i < vp.Length; i++) { float u = i / (vp.Length - 1f), q = 1 - u; vp[i] = p0 * (q * q * q) + p1 * (3 * q * q * u) + p2 * (3 * q * u * u) + p3 * (u * u * u); vp[i].x += Sin(u * 9 - age * 3 + v.ph) * .1f * u * (1 + wild); vp[i].z = 0; } v.l.SetPositions(vp); v.l.startColor = v.l.endColor = Color.white.A(Body * dress);
            }
            Fade(); if (shedC > .01f) foreach (var q in pins) q.color = q.color.A(q.color.a * (1 - Mathf.Clamp01(shedC * 1.15f)));
        }
        // thumb, then four fingers: where each is rooted (units from the palm), its lean, how it curves by itself, its lean when spread on the floor, its length
        static readonly Vector2[] Root = { new Vector2(-.3f, .1f), new Vector2(-.27f, -.5f), new Vector2(-.09f, -.58f), new Vector2(.1f, -.57f), new Vector2(.265f, -.48f) }; static readonly float[] Lean = { -44, -13, -3, 6, 19 }, Curl = { 34, -9, 10, 19, -15 }, Flat = { -72, -58, -26, 26, 58 }, Len = { .74f, .8f, .88f, .82f, .68f };
        void DrawHand(Hand h, float dt)
        {
            float k = U.Damp(60, dt); h.X += (h.x - h.X) * k; h.Y += (h.y - h.Y) * k; h.openC += (h.open - h.openC) * U.Damp(h.open < h.openC ? 22 : 13, dt); h.pressC += ((h.press ? 1 : 0) - h.pressC) * U.Damp(h.press ? 26 : 9, dt); h.rotC = Mathf.LerpAngle(h.rotC * 57.3f, h.rot * 57.3f, U.Damp(16, dt)) / 57.3f;
            float o = h.openC, p = h.pressC, shut_ = 1 - Mathf.Clamp01(o); h.t.position = U.W(h.X, h.Y) + Vector3.up * (p * .8f + shut_ * .2f * Mathf.Clamp01(Sin(h.rotC))); h.t.rotation = Quaternion.Euler(0, 0, -(h.rotC * 57.3f - 90)); h.t.localScale = new Vector3(h.s > 0 ? 1 : -1, 1, 1) * (1 + h.glow * .05f) * grip; bool hit = flashT > 0 && h.rest; h.rig.Paint(hit ? Art.Flash : null); float ha = HandA(h) * (mode == "dying" ? 1 - Mathf.Clamp01((dieT - .5f) / 1.4f) : mode == "transform" ? 1 - Mathf.Clamp01((tfT - 2.5f) / .2f) : 1); h.halo.color = Color.white.A((.05f + .34f * Mathf.Clamp01(h.glow) + (h.rest ? .08f : 0) + h.slam * .25f) * ha); foreach (var q in h.pic) if (q) q.color = q.color.A(ha);
            for (int i = 0; i < 5; i++)
            {   // one soft curve from knuckle to tip: open it reaches, closed it folds over the palm, on the floor it arches out and comes down on its tip
                var f = h.f[i]; string art = i == 0 ? "boss/selene_hand.thumb" : "boss/selene_hand.finger"; f.Wear(art, hit); float wave = Sin(age * 1.5f + i * .7f + h.s) * 4 * (1 - p), a0 = Lerp(Lean[i] * (.45f + .8f * o), Flat[i], p) + wave, bend_ = Lerp(Curl[i] * (1.25f - .55f * o) + Sin(age * 1.5f + i * .7f - .9f) * 5 + shut_ * (i == 0 ? 60 : -Lean[i] * 1.5f), -Flat[i] * .5f, p), L = f.len * Len[i] * Lerp(.42f, 1, Mathf.Clamp01(o * 1.25f)) * (1 - (i is 2 or 3 ? .3f : .08f) * p) / (f.p.Length - 1);
                Vector3 at = Root[i]; for (int j = 0; j < f.p.Length; j++) { f.p[j] = h.rig.root.TransformPoint(at); float u = j / (f.p.Length - 1f), a = (a0 + bend_ * u * u * (3 - 2 * u)) * Mathf.Deg2Rad; at += new Vector3(Sin(a), -Cos(a)) * L; } f.Draw(Color.white.A(ha));
            }
            h.moon.enabled = h.crescent && ha > .3f; if (h.crescent) { h.moon.transform.position = h.t.position + new Vector3(Cos(h.rotC), -Sin(h.rotC)) * 2.3f; h.moon.transform.rotation = Quaternion.Euler(0, 0, age * 300); h.moon.transform.localScale = Vector3.one * (.6f + .4f * Mathf.Clamp01(h.glow)); }
        }

        // ================================================================= the gown
        Transform gown; UnityEngine.Rendering.SortingGroup gownG; SpriteRenderer bust; Cloth skirt; readonly Cloth[] trains = new Cloth[4], veils = new Cloth[2]; Vector3 sho, waist, shoV; float bow, bend; bool worn;
        void Dress()
        {
            gown = Kit.Node("gown", g.actors); gownG = gown.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>(); gownG.sortingOrder = Art.Actor - 1; const string G_ = "boss/selene_gown."; for (int i = 0; i < 2; i++) veils[i] = new Cloth(gown, G_ + "veil", 15, -1); for (int i = 0; i < 4; i++) trains[i] = new Cloth(gown, G_ + "train" + i / 2, 16, i / 2);
            skirt = new Cloth(gown, G_ + "skirt", 8, 3); foreach (var h in hands) { h.wing = new Wing(gown, G_ + "wing", 4); h.back = new Cloth(gown, G_ + "arm", 18, 5); h.sleeve = new Cloth(gown, G_ + "upper", 9, 6); h.over = new Cloth(g.actors, G_ + "arm", 18, Art.Actor + 6); } bust = Art.Put(gown, G_ + "bust", 7); for (int i = 0; i < 40; i++) Hang(1 / 60f);
        }
        /// The body goes where the head goes, a little late.
        void Hang(float dt)
        {
            if (gown == null) return; float floor = -GY / 32, free = (GY - cy) / 32; var C = U.W(cx, cy); bow = Mathf.Lerp(bow, 1 - Mathf.Clamp01((free - 3.1f) / 4.2f), worn ? U.Damp(9, dt) : 1); float b = bow * bow * (3 - 2 * bow);
            var to = C + new Vector3(0, Lerp(-R / 32 - .42f, 1.15f, b)); sho = worn ? new Vector3(Lerp(sho.x, to.x, U.Damp(11, dt)), to.y) : to; sho.x = Clamp(sho.x, to.x - .8f, to.x + .8f); var w = sho + new Vector3((sho.x - to.x) * 1.2f + (worn ? Clamp((waist.x - sho.x) * .5f, -.4f, .4f) : 0), -3.85f); w.y = Max(w.y, floor + 1.1f); waist = worn ? new Vector3(Lerp(waist.x, w.x, U.Damp(7, dt)), w.y) : w; { float m = (sho.y - waist.y) * .3f; waist.x = Clamp(waist.x, sho.x - m, sho.x + m); }
            for (int i = 0; i < 4; i++)
            {
                var p = trains[i].p; int sd = i % 2 == 0 ? -1 : 1, far = i / 2; const float L = .66f; p[0] = waist + new Vector3(sd * .45f, -.25f); for (int j = 1; j < p.Length; j++)
                {
                    var d = worn ? p[j] - p[j - 1] : Vector3.down; float wide = .16f + .3f * j / 6f * (1 - far * .35f); d = d.normalized * .8f + new Vector3(sd * wide * .4f + Sin(age * 1.1f + i * 2 - j * .5f) * .03f, -.42f); p[j] = p[j - 1] + d.normalized * L; float low = floor + .4f + far * .22f - j * .015f; if (p[j].y < low) { float dy = Max(-L * .98f, low - p[j - 1].y); p[j] = new Vector3(p[j - 1].x + sd * Mathf.Sqrt(L * L - dy * dy), low); }
                }
            }
            for (int i = 0; i < 2; i++)
            {   // the veil: from behind her head, down past her shoulders, late for everything she does
                var p = veils[i].p; int sd = i == 0 ? -1 : 1; float drop = Clamp(C.y - floor - .3f, 1, 10.6f), L = drop / (p.Length - 1); p[0] = C + new Vector3(sd * R / 32 * .62f, -.2f); for (int j = 1; j < p.Length; j++)
                {
                    float u = j / (p.Length - 1f); var want = p[j - 1] + new Vector3(sd * (.3f * (1 - u) + .1f + .2f * b) + Sin(age * 1.25f - j * .55f + i * 1.9f) * .1f * u, -1).normalized * L; p[j] = worn ? Vector3.Lerp(p[j], want, U.Damp(24 - 13 * u, dt)) : want; var d = (p[j] - p[j - 1]).normalized; if (d.y > -.45f) { d.y = -.45f; d.x = Clamp(d.x, -.9f, .9f); } p[j] = p[j - 1] + d.normalized * L; if (p[j].y < floor + .12f) p[j].y = floor + .12f;
                }
            }
            worn = true;
        }
        void Gown(float dt)
        {
            if (gown == null) return; float gone = mode == "dying" ? 1 - Mathf.Clamp01((dieT - .5f) / 1.4f) : mode == "transform" ? 1 - Mathf.Clamp01((tfT - 2.5f) / .2f) : 1; if (gone >= 1) gone = Body * dress; var col = Color.white.A(gone); bool hit = flashT > 0; float floor = -GY / 32; foreach (var v in veils) v.Draw(col.A(gone * .92f), 1.1f); foreach (var t in trains) t.Draw(col, .56f);
            var hem = new Vector3(0, Max(floor + .1f, waist.y - 8.2f)); { float m = (waist.y - hem.y) * .16f; hem.x = waist.x + Clamp((waist.x - sho.x) * .8f, -m, m); } for (int i = 0; i < skirt.p.Length; i++) { float u = i / (skirt.p.Length - 1f); skirt.p[i] = new Vector3(Lerp(waist.x, hem.x, u * u * (3 - 2 * u)), Lerp(waist.y + .25f, hem.y, u)) + new Vector3(Sin(age * 1.2f - u * 3) * .1f * u * Min(1, (waist.y - hem.y) / 6), 0); } skirt.Draw(col, Lerp(.9f, .56f, bow));
            bust.transform.position = sho; bust.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(waist.x - sho.x, sho.y - waist.y) * 57.29578f); bust.transform.localScale = new Vector3(1.04f, Clamp((sho.y - waist.y) / 3.85f, .55f, 1), 1); bust.color = col; bust.sharedMaterial = hit ? Art.Flash : Art.Lit;
            foreach (var h in hands)
            {
                var a = sho + new Vector3(h.s * Lerp(1.34f, 1.75f, bow), Lerp(-.66f, -.2f, bow)); var dir = new Vector3(Cos(h.rotC), -Sin(h.rotC)); var b = h.t.position - dir * .98f * grip; float d = (b - a).magnitude, slack = Mathf.Sqrt(Max(.3f, 17 - d * d / 4)) * .62f, up = Mathf.Clamp01((a.y - b.y - .6f) / 2.6f); var want = new Vector3(h.s * (.55f + .5f * (1 - Mathf.Clamp01(d / 7))) * slack, Lerp(-1.05f, .7f, up) * slack); h.el = Vector3.Lerp(h.el, want, U.Damp(9, dt)); var e = (a + b) / 2 + h.el + new Vector3(0, Sin(age * 1.2f + h.s) * .08f); e = Vector3.Lerp(e, b - dir * 2, .42f);
                var p = h.back.p; for (int i = 0; i < p.Length; i++) { float u = i / (p.Length - 1f), v = 1 - u; p[i] = a * (v * v) + e * (2 * u * v) + b * (u * u); p[i].z = 0; } h.back.Draw(col, h.s); { float al = 0; for (int i = 1; i < p.Length; i++) al += (p[i] - p[i - 1]).magnitude; float part = Min(8, 3.1f / Max(.1f, al) * 17); for (int i = 0; i < 9; i++) { float f = i / 8f * part; int k = Mathf.Min(p.Length - 2, (int)f); h.sleeve.p[i] = Vector3.Lerp(p[k], p[k + 1], f - k); } } h.sleeve.Draw(col, h.s); bool face = Hypot(h.x - cx, h.y - cy) < R * 1.25f; h.over.On = face && gone > 0; if (face) { Array.Copy(p, h.over.p, p.Length); h.over.Draw(col, h.s); }
                h.wing.Draw(p, col, floor + .1f, dt, age + h.s); if (mode is "dying" or "transform" && gone < 1) foreach (var q in h.rig.root.GetComponentsInChildren<SpriteRenderer>()) if (q != h.halo) q.color = q.color.A(gone);
            }
        }
        /// Cloth sewn along an arm by its upper edge.
        class Wing
        {
            const int NX = 13, NY = 7; readonly Mesh mesh; readonly Vector3[] v = new Vector3[NX * NY], low = new Vector3[NX]; readonly Color[] col = new Color[NX * NY]; bool set; public void Loose() => set = false;
            public Wing(Transform on, string art, int order) { var uv = new Vector2[NX * NY]; var tri = new int[(NX - 1) * (NY - 1) * 6]; for (int i = 0; i < NX; i++) for (int j = 0; j < NY; j++) uv[i * NY + j] = new Vector2(i / (NX - 1f), 1 - j / (NY - 1f)); int q = 0; for (int i = 0; i < NX - 1; i++) for (int j = 0; j < NY - 1; j++) { int a = i * NY + j; tri[q++] = a; tri[q++] = a + NY; tri[q++] = a + 1; tri[q++] = a + 1; tri[q++] = a + NY; tri[q++] = a + NY + 1; } mesh = new Mesh { name = art }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri; Art.Mesh(on, mesh, Art.TexMat(art), order, "wing"); }
            public void Draw(Vector3[] arm, Color c, float floor, float dt, float t)
            {
                for (int i = 0; i < NX; i++)
                {
                    float u = i / (NX - 1f), f = Mathf.Lerp(1.5f, arm.Length - 2.2f, u); int k = (int)f; var top = Vector3.Lerp(arm[k], arm[k + 1], f - k); var to = top + new Vector3(Mathf.Sin(t * 1.3f + i * .5f) * .12f, -6.2f); low[i] = set ? Vector3.Lerp(low[i], to, U.Damp(7 - u * 2, dt)) : to; var d = low[i] - top; if (d.magnitude > 7) d = d.normalized * 7; if (top.y + d.y < floor && top.y > floor + .1f) d.y = floor - top.y;
                    for (int j = 0; j < NY; j++) { float w = j / (NY - 1f); var q = top + new Vector3(d.x * w * w, d.y * w); q.z = 0; v[i * NY + j] = q; col[i * NY + j] = c; }
                }
                set = true; mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
            }
        }
        class Cloth
        {
            public readonly Vector3[] p; public readonly float len; readonly float wid; readonly Mesh mesh; readonly MeshRenderer r; readonly Vector3[] v; readonly Color[] col; readonly Transform on; string art; static readonly Dictionary<string, Material> flat = new Dictionary<string, Material>(); bool flash;
            public Cloth(Transform on, string art, int n, int order)
            {
                this.on = on; p = new Vector3[n]; v = new Vector3[n * 3]; col = new Color[n * 3]; var uv = new Vector2[n * 3]; var tri = new int[(n - 1) * 12]; var sp = Art.Get(art); len = sp.rect.height / sp.pixelsPerUnit; wid = sp.rect.width / sp.pixelsPerUnit; for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) uv[i * 3 + k] = new Vector2(k * .5f, 1 - i / (n - 1f));
                for (int i = 0, q = 0; i < n - 1; i++) for (int k = 0; k < 2; k++) { int a = i * 3 + k; tri[q++] = a; tri[q++] = a + 1; tri[q++] = a + 3; tri[q++] = a + 1; tri[q++] = a + 4; tri[q++] = a + 3; } mesh = new Mesh { name = art }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri; r = Art.Mesh(on, mesh, Art.TexMat(art), order, "cloth"); this.art = art;
            }
            public bool On { set => r.enabled = value; } public void Kill() { if (r) Kit.Kill(r.gameObject); }
            static Material Flat(string a) { if (flat.TryGetValue(a, out var m) && m && m.mainTexture) return m; return flat[a] = new Material(Art.Flash) { mainTexture = Art.Tex(a) }; }
            public void Wear(string a, bool hit) { if (a == art && hit == flash) return; art = a; flash = hit; r.sharedMaterial = hit ? Flat(a) : Art.TexMat(a); }
            /// Points are in the world; the mesh lives in the figure, so it is mirrored and squashed with it.
            public void Draw(Color c, float wide = 1)
            {
                int n = p.Length; for (int i = 0; i < n; i++) { Vector3 a = on.InverseTransformPoint(p[Mathf.Max(0, i - 1)]), b = on.InverseTransformPoint(p[Mathf.Min(n - 1, i + 1)]), m = on.InverseTransformPoint(p[i]), d = (b - a).normalized; var s = new Vector3(-d.y, d.x) * wid * .5f * wide; m.z = 0; v[i * 3] = m - s; v[i * 3 + 1] = m; v[i * 3 + 2] = m + s; col[i * 3] = col[i * 3 + 1] = col[i * 3 + 2] = c; }
                mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
            }
        }
    }
}
