using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Keeper of the Many Lights: a knight of jet glass with a lighthouse lens for a face. It does not so much swing at you
    /// as bend light until the light finds you: beams that come back off walls and ceilings, prisms that split them, mirrors it steps through.
    [BossId("prismwarden")]
    public class PrismWarden : Boss
    {
        const string A = "boss/prismwarden."; static readonly Color Rose = Palette.Css("#ff8fc4"), Sun = Palette.Css("#ffd874"), Mint = Palette.Css("#9ff0d6"), Sky = Palette.Css("#9ccbff"), Pale = Palette.Css("#fbeefc"), Jet = Palette.Css("#33235a"); static readonly Color[] Spec = { Rose, Sun, Mint, Sky }; static Color Hue() => Spec[UnityEngine.Random.Range(0, 4)];
        class Mirror { public float x, y, glow; public bool high; public SpriteRenderer pic, gleam; }
        class Prism { public float x, cy, r = 24, grow, t, life = 15, lit, flash, seed; public int hp = 3; public bool dead; public SpriteRenderer pic, chip, halo; }
        class Ray { public List<Vector4> segs = new List<Vector4>(); public float w = 20, t, gone = -1; public bool on; public Func<List<Vector4>> calc; public readonly List<Fx.LineWarning> chalk = new List<Fx.LineWarning>(); public readonly List<LineRenderer> l = new List<LineRenderer>(); public readonly List<SpriteRenderer> stars = new List<SpriteRenderer>(); }
        class Mark { public string kind; public float x, y, age, life, form; public SpriteRenderer pic; }
        class Image { public Mirror m; public bool alive = true; public float a, flash; public Puppet p; }
        readonly List<Mirror> mirrors = new List<Mirror>(); readonly List<Prism> prisms = new List<Prism>(); readonly List<Ray> rays = new List<Ray>(); readonly List<Mark> marks = new List<Mark>(); readonly List<Image> images = new List<Image>(); readonly List<(float t, Action fn)> timers = new List<(float, Action)>();
        Pose p, to; float alpha = 1, flow, fall, ox, oy, shed, gemA, gemT; Vector2? gem; readonly SpriteRenderer gemPic; readonly LineRenderer gemLine; readonly Material silk; Puppet me; UnityEngine.Rendering.Universal.Light2D lamp; bool rang; readonly Swoosh trail;

        public PrismWarden(Game g, Marker m) : base(g, m, new BossCfg { id = "prismwarden", music = "boss_keeper", w = 96, h = 176, glints = 280, introTime = 2.6f, stagger = 60, staggerWindow = 2.4f, staggerTime = 1.5f, warn = new Color(1, .84f, .96f) })
        {
            if (dead) return; ox = x; oy = y; foreach (var q in room.markers) if (q.kind == "gate") { float X = q.tx * 32; if (X < cx && X + 32 > L0) arena = new Box(X + 32, arena.y, L1 - X - 32, arena.h); else if (X > cx && X < L1) arena = new Box(L0, arena.y, X - L0, arena.h); }   // the fight is between the gates
            float hy = Max(arena.y + 90, GY - 300); void M(float X, bool high) { var q = new Mirror { x = X, y = high ? hy : GY, high = high }; q.pic = Art.Put(g.actors, A + (high ? "mirrorh" : "mirror"), Art.Prop, U.W(X, high ? hy : GY)); q.gleam = Art.Put(g.actors, A + "gleam", Art.Prop + 1, U.W(X, high ? hy : GY - 112), 1, 0, false); q.gleam.transform.localScale = high ? new Vector3(.85f, .86f, 1) : new Vector3(1.06f, 1.38f, 1); mirrors.Add(q); }
            M(L0 + 74, false); M(L1 - 74, false); M(L0 + arena.w * .28f, true); M(L0 + arena.w * .72f, true);
            silk = new Material(Art.Unlit) { mainTexture = Art.Tex("boss/prismwarden.beam") }; gemPic = Art.Put(g.actors, A + "pendant", Art.Actor + 7); gemLine = Art.Thread(g.actors, .06f, Art.Actor + 6, Rose); gemPic.enabled = gemLine.enabled = false; if (rig != null) { me = new Puppet(rig); lamp = Art.Lamp(tr, Palette.Css("#ffd9e8"), .5f, 6, new Vector2(0, 5.5f)); } trail = new Swoosh(g.actors, silk); p = to = Pose.Rest; p.sword = to.sword = 1.5f; p.lens = to.lens = 0; p.fan = to.fan = 0; p.open = to.open = 1;
        }
        public override void Gone() { foreach (var q in mirrors) { Kill(q.pic); Kill(q.gleam); } foreach (var q in prisms) Drop(q); foreach (var b in rays) Drop(b); foreach (var k in marks) Kill(k.pic); foreach (var i in images) i.p?.Kill(); Kill(gemPic); trail?.Kill(); if (gemLine) Kit.Kill(gemLine.gameObject); }
        static void Kill(SpriteRenderer s) { if (s) Kit.Kill(s.gameObject); } static void Drop(Prism q) { Kill(q.pic); Kill(q.chip); Kill(q.halo); } static void Drop(Ray b) { foreach (var l in b.l) if (l) Kit.Kill(l.gameObject); foreach (var s in b.stars) Kill(s); foreach (var c in b.chalk) c.dead = true; }

        // ================================================================= body
        float GY => groundY; float L0 => arena.x; float L1 => arena.x + arena.w; float Mid => arena.cx; float F => speedMul / 60; float Rec(float t) => t * (phase >= 3 ? .72f : phase == 2 ? .86f : 1); float Clx(float X, float pad) => Clamp(X, L0 + pad, L1 - pad); void After(float t, Action fn) => timers.Add((t / speedMul, fn));
        Vector2 Lens(float X, float by, int f) { var q = Puppet.LensAt(p); return new Vector2(X - f * q.x * 32, by - q.y * 32); } Vector2 LensPos() => Lens(cx, y + h, facing); Vector2 Tip() { var q = Puppet.TipAt(p); return new Vector2(cx - facing * q.x * 32, y + h - q.y * 32); }
        protected override Box BodyBox() { float d = p.Drop * 32; return new Box(cx - 33, y - 8 + d, 66, h + 8 - d); }
        bool Here => alpha > .5f; float Front(float W, float reach = 24) => facing > 0 ? cx + reach : cx - reach - W;
        public override IEnumerable<Box> HurtBoxes() { if (Here) yield return BodyBox(); foreach (var i in images) if (i.alive && i.a > .4f) yield return ImageBox(i); foreach (var q in prisms) if (!q.dead && q.grow >= 1) yield return PrismBox(q); }
        public override IEnumerable<Box> HitBoxes() { if (harmful && Here && !stunned && p.open < .6f) yield return BodyBox(); foreach (var q in hits) yield return q; }

        protected override void Idle(float dt) { to.lens = 0; to.sword = 1.5f; to.open = 1; to.fan = 0; }
        protected override void IntroUpdate(float dt, float t)
        {
            FacePlayer(); if (t < .6f) return; to.open = 0;
            if (t < 1.05f) { to.lens = 1; to.sword = -1.5f; to.arm = .6f; to.fan = 1; }
            else if (t < 1.9f) { to.sword = .4f; to.arm = 1; if (!rang) { rang = true; Sfx("crystalBreak"); Sfx("laser"); Sfx("bossRoar", 1.2f, 1.1f); Shake(8, .8f); g.cam.Punch(1); var l = LensPos(); fx.Ring(l.x, l.y, 6, 260, .7f, Rose); Shards(l.x, l.y, 14, 420); foreach (var m in mirrors) m.glow = 1.6f; } }
            else { to.sword = .9f; to.lens = Rest; to.arm = 0; }
        }
        float Rest => phase > 1 ? .5f : .34f; void Settle() { to.sword = .9f; to.crouch = to.lean = to.arm = to.open = to.kneel = to.air = 0; to.lens = Rest; to.fan = .8f; }
        void Shards(float X, float Y, int n, float sp, float ang = -1.57f, float spread = TAU) { for (int i = 0; i < n; i++) fx.Bits(X, Y, 1, Color.Lerp(Hue(), Color.white, .45f), sp, ang, spread, .2f, .7f); }

        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(12, dt); void E(ref float v, float t, float r = 0) => v += (t - v) * (r > 0 ? U.Damp(r, dt) : k); if (stunned) { to.kneel = 1; to.lens = 0; }
            var was = p; E(ref p.sword, to.sword, to.sword < was.sword && was.sword - to.sword > .3f || to.sword - was.sword > 1.5f ? 34 : 17); E(ref p.crouch, to.crouch); E(ref p.lean, to.lean); E(ref p.arm, to.arm); E(ref p.lens, to.lens); E(ref p.open, to.open); E(ref p.kneel, to.kneel); E(ref p.air, to.air); E(ref p.fan, to.fan, 9); E(ref flow, Clamp((x - ox) * facing * 7, -50, 70), 7); E(ref fall, Clamp((y - oy) * 9, -20, 120), 9); ox = x; oy = y; p.floor = (y + h - GY) / 32; if (Here) trail?.Add(was.sword, p, tr => { var q = tr; return new Vector2(cx - facing * q.x * 32, y + h - q.y * 32); }, dt); else trail?.Fade();
            foreach (var m in mirrors) m.glow = Max(0, m.glow - dt * 1.5f); foreach (var i in images) { i.a += ((i.alive ? 1 : 0) - i.a) * Min(1, dt * 9); i.flash -= dt; } for (int i = marks.Count - 1; i >= 0; i--) if ((marks[i].age += dt) > marks[i].life) { Kill(marks[i].pic); marks.RemoveAt(i); }
            for (int i = rays.Count - 1; i >= 0; i--) { var b = rays[i]; b.t += dt; if (b.gone >= 0 && (b.gone += dt) > .12f) { Drop(b); rays.RemoveAt(i); } } if (mode == "dying" && Rnd() < .7f) { fx.Bits(cx + Rand(-30, 30), cy + Rand(-80, 60), 1, Hue(), 320); fx.Spark(cx, y, 1, Hue(), 420); }
        }
        protected override void Think(float dt)
        {
            for (int i = 0; i < timers.Count; i++) { var q = timers[i]; q.t -= dt; timers[i] = q; if (q.t > 0) continue; timers.RemoveAt(i--); q.fn(); if (mode != "fight") return; }
            foreach (var q in prisms) { q.grow = Min(1, q.grow + dt * 9); q.t += dt; q.lit = Max(0, q.lit - dt * 3); q.flash -= dt; if (q.t > q.life) Break(q, false); } prisms.RemoveAll(q => { if (q.dead) Drop(q); return q.dead; });
            var hb = bead.Hurtbox; foreach (var b in rays)
            {
                if (b.gone >= 0) continue; if (b.calc != null) b.segs = b.calc(); if (!b.on) { for (int i = 0; i < b.chalk.Count; i++) { var c = b.chalk[i]; if (i < b.segs.Count) { var s = b.segs[i]; c.a = new Vector2(s.x, s.y); c.b = new Vector2(s.z, s.w); } else c.a = c.b = Vector2.zero; } continue; }
                float e = b.w / 2 - 3; var R = new Box(hb.x - e, hb.y - e, hb.w + 2 * e, hb.h + 2 * e); foreach (var s in b.segs) if (Crosses(s, R)) { hits.Add(hb); break; } if (b.segs.Count > 0 && Rnd() < .6f) { var s = b.segs[b.segs.Count - 1]; fx.Spark(s.z, s.w, 2, Hue(), 260); }
            }
            if (gem != null) gemA = Min(1, gemA + dt * 4); gemT += dt; if (Rnd() < .16f && Here) fx.Spark(cx + Rand(-40, 40), y + Rand(10, h - 20), 1, Hue(), 40, -1.57f, 1, .1f, .8f); if (phase > 2 && Rnd() < .3f) fx.Spark(cx + Rand(-14, 14), y + 44, 1, Rose, 90, -1.57f, 1, .13f, .6f);
        }
        static bool Crosses(Vector4 s, Box r)
        {
            float t0 = 0, t1 = 1, dx = s.z - s.x, dy = s.w - s.y; for (int i = 0; i < 4; i++) { float P = i == 0 ? -dx : i == 1 ? dx : i == 2 ? -dy : dy, q = i == 0 ? s.x - r.x : i == 1 ? r.x + r.w - s.x : i == 2 ? s.y - r.y : r.y + r.h - s.y; if (P == 0) { if (q < 0) return false; continue; } float t = q / P; if (P < 0) { if (t > t1) return false; if (t > t0) t0 = t; } else { if (t < t0) return false; if (t < t1) t1 = t; } } return true;
        }

        // ================================================================= light
        /// March a ray through the room: walls and ceilings mirror it, floors drink it, prisms split it in three.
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
        Ray AddRay(float W, Func<List<Vector4>> calc, float aim, int lines = 8) { var b = new Ray { w = W, calc = calc }; for (int i = 0; i < lines && aim > 0; i++) b.chalk.Add(WarnLine(0, 0, 0, 0, W, aim)); rays.Add(b); return b; }
        void Light(Ray b, float vol = 1) { b.on = true; b.t = 0; foreach (var c in b.chalk) c.dead = true; Sfx("laser", vol); } void Off(Ray b) { if (b != null && b.gone < 0) b.gone = 0; }
        float Ceil(float X) => Max(arena.y, room.CeilingAbove(X, GY - 60));
        /// Aim at Bead's reflection in the far wall or the ceiling, so the beam comes back.
        /// The ceiling hangs at several heights, so every bounce on offer is traced and the one that truly returns through Bead wins.
        Vector2 Aim(Vector2 t, bool ceil, Vector2 l)
        {
            Vector2 best = new Vector2(t.x, 2 * arena.y - t.y); float least = 1e9f, seen = -1; void Try(Vector2 a, float worse) { float d = Miss(Trace(l.x, l.y, Atan2(a.y - l.y, a.x - l.x), 1), t) + worse; if (d < least) { least = d; best = a; } }
            for (int i = 0; i <= 8; i++) { float C = Ceil(Lerp(l.x, t.x, i / 8f)); if (C == seen) continue; seen = C; Try(new Vector2(t.x, 2 * C - t.y), ceil ? 0 : 50); } float W = t.x > l.x ? L1 : L0; if (Abs(W - t.x) >= 50) Try(new Vector2(2 * W - t.x, t.y), ceil ? 50 : 0); return best;
        }
        /// How far a beam passes from a point once it has bounced.
        static float Miss(List<Vector4> path, Vector2 t) { float d = 1e9f; for (int i = 1; i < path.Count; i++) { var q = path[i]; Vector2 a = new Vector2(q.x, q.y), v = new Vector2(q.z, q.w) - a; d = Min(d, (a + v * Mathf.Clamp01(Vector2.Dot(t - a, v) / Max(1, v.sqrMagnitude)) - t).magnitude); } return d; }

        // ================================================================= prisms
        Mark AddMark(string kind, string art, float X, float Y, float life, float form = 0) { var k = new Mark { kind = kind, x = X, y = Y, life = life / speedMul, form = form / speedMul, pic = Art.Put(g.actors, A + art, Art.Actor - 1, U.W(X, Y)) }; marks.Add(k); return k; }
        void Plant(float X, float warn)
        {
            X = Clx(X, 60); foreach (var q in prisms) if (Abs(q.x - X) < 70) return; Warn(X - 30, GY - 100, 60, 100, warn); AddMark("bud", "prism", X, GY, warn);
            After(warn, () =>
            {
                while (prisms.Count >= 4) { Break(prisms[0], false); Drop(prisms[0]); prisms.RemoveAt(0); } Zone(X - 28, GY - 100, 56, 100, .18f); var W = U.W(X, GY); prisms.Add(new Prism { x = X, cy = GY - 48, seed = Rnd() * 10, halo = Art.Put(g.actors, "fx/soft", Art.Actor - 3, U.W(X, GY - 62), 3.4f, 0, false), pic = Art.Put(g.actors, A + "prism", Art.Actor - 2, W), chip = Art.Put(g.actors, A + "chip1", Art.Actor - 1, W) }); Sfx("crystalBreak"); Shake(3, .15f); Shards(X, GY, 10, 330, -1.57f, 1.2f);
            });
        }
        Box PrismBox(Prism q) => new Box(q.x - 22, GY - 96, 44, 96);
        void Break(Prism q, bool byBead) { if (q.dead) return; q.dead = true; Sfx("crystalBreak"); Shards(q.x, q.cy, 22, 400); fx.Ring(q.x, q.cy, 10, 80, .35f, Rose); if (byBead) g.HitStop(.05f); }
        void Chip(Prism q) { q.hp--; q.flash = .1f; Sfx("glassHit"); Shards(q.x, q.cy, 6, 260); if (q.hp <= 0) Break(q, true); else q.chip.sprite = Art.Get(A + (q.hp == 2 ? "chip1" : "chip2")); }

        // ================================================================= mirrors
        IEnumerator Vanish()
        {   // turns edge-on, like a pane of glass, and is gone
            Sfx("phase"); fx.Spark(cx, cy, 20, Rose, 320); fx.Ring(cx, cy, 90, 10, .3f, Pale); for (float a = 1; a > 0; a -= .09f * speedMul) { alpha = a; yield return null; } alpha = 0; hittable = harmful = false; Settle(); p = to;
        }
        void PlaceAt(Mirror m) { noPhysics = true; if (m.high) { x = m.x - w / 2; y = m.y - h / 2 + 20; } else { x = Clamp(m.x - w / 2, L0, L1 - w); y = GY - h; } vx = vy = 0; to.air = p.air = m.high ? 1 : 0; Jumped(); ox = x; oy = y; }
        IEnumerator Unfold() { for (float a = 0; a < 1; a += .14f * speedMul) { alpha = a; yield return null; } alpha = 1; hittable = harmful = true; }
        IEnumerator AppearAt(Mirror m, float wait)
        {
            m.glow = 1.8f; if (m.high) WarnCircle(m.x, m.y + 10, 74, wait); else Warn(Clamp(m.x, L0 + 48, L1 - 48) - 40, GY - 190, 80, 190, wait); Sfx("warn"); yield return wait; PlaceAt(m); FacePlayer(); Sfx("phase"); fx.Ring(cx, cy, 100, 8, .35f, Pale); Shards(cx, cy, 10, 300); yield return Unfold(); if (!m.high) noPhysics = false;
        }

        // ================================================================= moves
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); yield return new Attack("cleave", Cleave, d < 260 ? 4 : .4f); yield return new Attack("lance", Lance, d > 240 ? 2.6f : 1.2f); yield return new Attack("bloom", Bloom, prisms.Count >= 3 ? .4f : 1.8f); yield return new Attack("halo", Halo, 1.8f); yield return new Attack("step", StepThrough, d > 300 ? 2.2f : 1.1f);
            yield return new Attack("plunge", Plunge, 1.8f, () => phase > 1); yield return new Attack("wheel", Wheel, 1.6f, () => phase > 1); yield return new Attack("kaleido", Kaleido, 1.1f, () => phase > 2);
        }
        IEnumerator Cleave()
        {
            FacePlayer(); if (DistX() > 170) { to.lean = .8f; to.crouch = .3f; yield return Lunge(facing, Min(150, DistX() - 130), .28f); to.lean = 0; }
            // a low sweep along the floor: jump it
            to.sword = 2.7f; to.crouch = .9f; to.lean = -.6f; tele = .5f; Sfx("charge"); float X = Front(210); Warn(X, GY - 56, 210, 56, .5f); yield return .5f;
            to.sword = .24f; to.lean = 1; Sfx("slash"); Sfx("whip", .6f, .7f); Zone(X, GY - 56, 210, 56, .12f); g.cam.Kick(facing * 3, 0); yield return .16f;
            // the rising cut: don't still be in the air in front of it
            FacePlayer(); to.sword = 1.25f; to.crouch = 1; to.lean = .2f; tele = .38f; X = Front(160, 10); Warn(X, GY - 250, 160, 230, .38f); yield return .38f;
            to.sword = -1.45f; to.crouch = 0; to.lean = .5f; Sfx("slash", 1, 1.15f); Zone(X, GY - 250, 160, 230, .12f); Shards(cx + facing * 90, GY - 190, 6, 300);
            if (phase >= 2 || DistX() < 200 && Rnd() < .3f)
            {   // the held overhead that marches crystal forward
                yield return .12f; FacePlayer(); to.sword = -1.75f; to.lens = 1; to.lean = -.5f; to.fan = 1; tele = .75f; Sfx("charge"); int f = facing; var xs = new List<float>(); for (int i = 0; i < 4; i++) { float q = cx + f * (100 + i * 105); if (q > L0 + 20 && q < L1 - 20) xs.Add(q); } for (int i = 0; i < xs.Count; i++) Warn(xs[i] - 24, GY - 140, 48, 140, .75f + i * .12f); Warn(Front(120), GY - 120, 120, 120, .75f); yield return .75f;
                to.sword = 1.3f; to.crouch = 1; to.lean = 1; to.lens = Rest; Sfx("slam"); Shake(8, .3f); g.cam.Kick(0, 5); Zone(Front(120), GY - 120, 120, 120, .14f); fx.Dust(cx + f * 110, GY, 10, look.dust, 260); for (int i = 0; i < xs.Count; i++) { float q = xs[i]; After(i * .12f, () => Spike(q)); } to.open = 1; yield return Rec(.95f);
            }
            else { to.open = 1; to.sword = .9f; yield return Rec(.6f); }
            Settle(); yield return .15f;
        }
        void Spike(float X) { Zone(X - 22, GY - 140, 44, 140, .4f); AddMark("spike", "spike", X, GY, .62f); Sfx("crystalBreak", .9f, Rand(.9f, 1.15f)); Shards(X, GY, 8, 360, -1.57f, 1); foreach (var q in prisms) if (Abs(q.x - X) < 40) Break(q, false); }

        IEnumerator Lance()
        {   // it misses you on purpose: the beam is aimed at your reflection, so it comes back. The whole path is drawn while it aims.
            int shots = phase >= 2 ? 2 : 1; bool ceil = Rnd() < .5f;
            for (int s = 0; s < shots; s++)
            {
                FacePlayer(); to.lens = to.arm = to.fan = 1; to.sword = .75f; to.crouch = .2f; to.lean = -.35f; to.open = 0; Sfx("charge"); tele = .6f; int bn = phase >= 2 ? 2 : 1, sp = phase >= 2 ? 1 : 0; bool c = ceil; var t = new Vector2(bead.cx, bead.cy); float T = s > 0 ? .75f : .95f;
                var ray = AddRay(22, () => { var l = LensPos(); var a = Aim(t, c, l); return Trace(l.x, l.y, Atan2(a.y - l.y, a.x - l.x), bn, sp); }, T); for (float q = 0; q < T; q += F) { if (q < T - .32f) { t = new Vector2(bead.cx, bead.cy); FacePlayer(); } if (Rnd() < .5f) { var l = LensPos(); float a = Rand(0, TAU); fx.Spark(l.x + Cos(a) * 60, l.y + Sin(a) * 60, 1, Hue(), 260, a + PI, 0, .13f, .22f); } yield return null; }
                Light(ray, 1.2f); Shake(5, .3f); to.lean = -.9f; g.cam.Kick(-facing * 4, 0); yield return .42f; Off(ray); to.lean = 0; ceil = !ceil; if (s < shots - 1) yield return .15f;
            }
            Settle(); to.lens = .1f; to.crouch = .5f; to.open = 1; to.fan = .3f; yield return Rec(.75f); Settle();   // the lens has to cool
        }

        IEnumerator Bloom()
        {
            FacePlayer(); to.sword = -1.6f; to.lens = .8f; to.fan = 1; tele = .45f; Sfx("charge"); yield return .45f;
            to.sword = 1.5f; to.crouch = 1; to.lean = .6f; Sfx("slam"); Shake(5, .25f); g.cam.Kick(0, 4); float hx = cx + facing * 72; fx.Ring(hx, GY - 8, 8, 130, .4f, Rose); Shards(hx, GY, 10, 300, -1.57f, 1.6f); float px = bead.cx; int n = phase >= 2 ? 3 : 2, side = Rnd() < .5f ? -1 : 1; Plant(px + Rand(-30, 30), .6f); Plant(px + side * Rand(230, 300), .78f); if (n > 2) Plant(px - side * Rand(230, 300), .96f); yield return .6f + n * .18f;
            if (phase >= 2)
            {   // every prism ignites into a pillar of light, one after another
                yield return .2f; to.lens = to.arm = 1; Sfx("warn"); var l = new List<Prism>(prisms); l.Sort((a, b) => Abs(a.x - cx).CompareTo(Abs(b.x - cx))); for (int i = 0; i < l.Count; i++) { var q = l[i]; float T = .7f + i * .22f, top = Ceil(q.x); Warn(q.x - 16, top, 32, GY - top, T); After(T, () => { if (q.dead) return; q.lit = 1.4f; var r = AddRay(30, null, 0); r.segs = Trace(q.x, GY - 4, -PI / 2); Light(r, .9f); After(.38f, () => Off(r)); }); } yield return .7f + l.Count * .22f + .3f; to.arm = 0;
            }
            to.open = 1; to.lens = .2f; yield return Rec(.55f); Settle();
        }

        IEnumerator Halo()
        {   // a sweep of falling glass with one safe pocket
            FacePlayer(); to.sword = -1.6f; to.arm = to.fan = 1; to.lens = .8f; tele = .5f; Sfx("charge"); int dir = facing; float gap = bead.cx + (Rnd() < .5f ? -1 : 1) * Rand(70, 150);
            for (int s = 0, n = phase >= 3 ? 2 : 1; s < n; s++)
            {
                const float S = 66, form = .75f, step = .065f; gap = Clx(gap, 60); var xs = new List<float>(); for (int i = 0; i < 12; i++) { float X = Clx(bead.cx + (i - 5.5f) * S, 30); if (Abs(X - gap) < S * .95f || xs.Exists(q => Abs(q - X) < 20)) continue; xs.Add(X); } int D = dir; xs.Sort((a, b) => ((a - b) * D).CompareTo(0)); fx.Ring(gap, GY - 20, 64, 26, .9f, Mint);
                for (int i = 0; i < xs.Count; i++) { float X = xs[i], y0 = Ceil(X) + 26, T = form + i * step; int k = i; AddMark("hang", "shard", X, y0, T, form); Warn(X - 9, y0, 18, GY - y0, T + (GY - y0) / 1000); After(T, () => { Glass(X, y0, 0, 1000, 0, .45f, 9); if (k % 3 == 0) Sfx("shard"); }); }
                yield return form + xs.Count * step; dir = -dir; gap = bead.cx + (Rnd() < .5f ? -1 : 1) * Rand(90, 170); if (s < n - 1) yield return .3f;
            }
            Settle(); to.lens = .2f; to.open = .55f; yield return Rec(.7f); Settle();
        }
        Shot Glass(float X, float Y, float VX, float VY, float grav, float stick, float r) { var s = Fire(X, Y, VX, VY, new Opt { art = A + "shard", r = r, gravity = grav, life = 3, stick = true, stickLife = stick, pogo = "yes", noScale = true, tint = Color.white, color = null }); s.tr.localScale = Vector3.one * 1.8f; s.o.onStick = q => { Shards(q.cx, q.cy + 8, 3, 200, -1.57f, 1.6f); q.harmful = false; }; return s; }

        IEnumerator StepThrough()
        {   // out of the mirror behind you, then a thrust
            bool left = cx < bead.cx; yield return Vanish(); yield return AppearAt(mirrors[left ? 1 : 0], .55f); yield return Thrust(.45f); if (DistX() < 220 && Rnd() < (phase >= 2 ? .8f : .5f)) Chain("cleave");
        }
        IEnumerator Thrust(float T)
        {
            FacePlayer(); int f = facing; float tx = Clx(bead.cx - f * 60, w / 2), dist = Max(0, (tx - cx) * f); to.sword = .1f; to.lean = -1; to.crouch = 1.1f; tele = T; Sfx("charge"); WarnLine(cx, GY - 38, cx + f * (dist + 200), GY - 38, 62, T); yield return T;
            to.lean = 1.2f; to.sword = .3f; Sfx("thrust", 1.2f); if (dist > 10) yield return DashTo(f, 1250, dist); Zone(Front(176), GY - 69, 176, 62, .14f); for (int i = 0; i < 12; i++) fx.Spark(cx + f * Rand(60, 200), GY - 38 + Rand(-26, 26), 1, Hue(), 500, f > 0 ? 0 : PI, .3f, .16f); Shake(4, .15f); g.cam.Kick(f * 4, 0); yield return .2f; to.open = 1; to.lean = .4f; to.sword = .7f; yield return Rec(.5f); Settle();
        }

        IEnumerator Plunge()
        {   // a dive from the nearer high mirror; the sword sticks in the floor: the big opening
            yield return Vanish(); var m = Abs(mirrors[2].x - bead.cx) < Abs(mirrors[3].x - bead.cx) ? mirrors[2] : mirrors[3]; yield return AppearAt(m, .5f); noPhysics = true; vx = vy = 0; to.sword = 1.57f; to.crouch = .6f; to.air = 1; to.lens = .9f; tele = .6f; Sfx("warn"); float tx = bead.cx; const float T = .75f; var ln = WarnLine(cx, cy, tx, GY, 70, T); var ld = Warn(tx - 80, GY - 50, 160, 50, T);
            for (float t = 0; t < T; t += F) { if (t < T * .6f) tx = Clx(bead.cx, w / 2); ln.a = new Vector2(cx, cy); ln.b = new Vector2(tx, GY); ld.box.x = tx - 80; FaceX(tx); yield return null; }
            Sfx("dash"); to.crouch = 0; float x0 = cx, y0 = y, y1 = GY - h, D = Max(.18f, Hypot(tx - x0, y1 - y0) / 1300); for (float t = 0; t < D; t += F) { float k = t / D; x = x0 + (tx - x0) * k - w / 2; y = y0 + (y1 - y0) * k * k; yield return null; } x = tx - w / 2; y = y1; noPhysics = false; vy = 0;
            to.air = 0; to.crouch = 1; to.sword = 1.5f; to.lens = .2f; Shake(10, .4f); g.HitStop(.05f); g.cam.Kick(0, 7); Sfx("slam"); Sfx("crystalBreak"); Squash(1.15f, .84f); Zone(cx - 80, GY - 50, 160, 50, .14f); Shards(cx, GY, 24, 460, -1.57f, 2.4f); fx.Dust(cx, GY, 14, look.dust, 300); fx.Ring(cx, GY - 6, 10, 160, .4f, Rose);
            for (int i = 0, n = phase >= 3 ? 6 : 4; i < n; i++) { int s = i % 2 > 0 ? 1 : -1, k = i / 2; float lx = Clx(cx + s * (150 + k * 130 + Rand(-20, 20)), 20), T2 = .85f + k * .1f; var v = ArcVel(cx + s * 20, GY - 30, lx, GY - 8, T2, 1400); Warn(lx - 22, GY - 26, 44, 26, T2); Glass(cx + s * 20, GY - 30, v.x, v.y, 1400, .4f, 9); }   // the floor throws glass up in shown arcs: look up
            foreach (var q in prisms) if (Abs(q.x - cx) < 110) Break(q, false); to.open = 1; yield return Rec(1.15f); Sfx("rustle"); Settle(); yield return .2f;
        }
        void FaceX(float X) { if (Abs(X - cx) > 8) facing = X < cx ? -1 : 1; }

        IEnumerator Wheel()
        {   // a pendant comes down on its thread and turns the light round the room: walk with the gap
            FacePlayer(); float X = Clamp(bead.cx < Mid ? Mid + 120 : Mid - 120, L0 + 300, L1 - 300), Y = Max(arena.y + 130, GY - 320); gem = new Vector2(X, Y); gemA = 0; to.lens = to.arm = to.fan = 1; to.sword = .9f; to.lean = -.3f; tele = .9f; Sfx("charge"); int n = phase >= 3 ? 4 : 3; float spin = (Rnd() < .5f ? -1 : 1) * (phase >= 3 ? .55f : .42f), turn = Atan2(bead.cy - Y, bead.cx - X) + PI / n; if (cx < X != facing > 0) facing = cx < X ? 1 : -1;
            var all = new List<Ray> { AddRay(16, () => { var l = LensPos(); return new List<Vector4> { new Vector4(l.x, l.y, X, Y) }; }, 1, 1) }; for (int i = 0; i < n; i++) { int k = i; all.Add(AddRay(22, () => { float a = turn + k * TAU / n; return Trace(X + Cos(a) * 26, Y + Sin(a) * 26, a); }, 1, 1)); }
            for (float t = 0; t < 1; t += F) { turn += spin / 60 * .6f; yield return null; } foreach (var b in all) Light(b, .5f); Sfx("laser", 1.2f); Shake(5, .4f); for (float t = 0; t < 2.6f; t += F) { turn += spin / 60; yield return null; }
            foreach (var b in all) Off(b); Sfx("crystalBreak"); Shards(X, Y, 18, 340); gem = null; Settle(); to.lens = .1f; to.open = 1; to.crouch = .5f; to.fan = .3f; yield return Rec(.8f); Settle();
        }

        // ---- four Wardens in four mirrors take turns to fire; the real one glows warm; break the false ones
        (Vector2 at, float X, float by, int f) ImageLens(Image i) { float by = i.m.high ? i.m.y + 108 : GY, X = i.m.high ? i.m.x : Clx(i.m.x, w / 2); int f = bead.cx < X ? -1 : 1; return (Lens(X, by, f), X, by, f); } Box ImageBox(Image i) { var q = ImageLens(i); return new Box(q.X - 28, q.by - 170, 56, 170); }
        void Crack(Image i, bool byBead) { if (!i.alive) return; i.alive = false; Sfx("crystalBreak"); if (byBead) { Sfx("glassHit"); Shake(4, .2f); g.HitStop(.05f); } var b = ImageBox(i); for (int n = 0; n < 24; n++) fx.Bits(b.cx, b.cy, 1, n % 2 > 0 ? Sky : Mint, 440); }
        IEnumerator Kaleido()
        {
            yield return Vanish(); int real = UnityEngine.Random.Range(0, 4); foreach (var m in mirrors) { m.glow = 1.8f; if (m.high) WarnCircle(m.x, m.y + 10, 74, .55f); else Warn(Clamp(m.x, L0 + 48, L1 - 48) - 40, GY - 190, 80, 190, .55f); } Sfx("warn"); yield return .55f;
            for (int i = 0; i < 4; i++) if (i != real) images.Add(new Image { m = mirrors[i], p = rig == null ? null : new Puppet(new Rig(g.actors, "boss/prismwarden", Art.Actor)) }); PlaceAt(mirrors[real]); FacePlayer(); Sfx("phase"); g.hud.Flash(Rose.A(.25f), .25f); to.lens = to.arm = to.fan = 1; to.sword = .9f; yield return Unfold();
            var order = new List<Image>(images); for (int i = order.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); } order.Insert(UnityEngine.Random.Range(1, order.Count + 1), null); int N = order.Count, done = 0; var at = new Vector2[N]; var ray = new Ray[N]; var fin = new bool[N];
            for (float t = 0; done < N; t += F)
            {
                for (int k = 0; k < N; k++)
                {
                    float q = t - k * .6f; var im = order[k]; if (q < 0 || fin[k]) continue; if (im != null && !im.alive) { fin[k] = true; done++; if (ray[k] != null) Off(ray[k]); continue; }
                    if (ray[k] == null) { int n = k; at[k] = new Vector2(bead.cx, bead.cy); ray[k] = AddRay(20, () => { var l = im == null ? LensPos() : ImageLens(im).at; return Trace(l.x, l.y, Atan2(at[n].y - l.y, at[n].x - l.x)); }, .75f, 1); if (im != null) im.flash = .3f; else tele = .6f; Sfx("charge"); }
                    if (q < .45f) { at[k] = new Vector2(bead.cx, bead.cy); if (im == null) FacePlayer(); } if (q >= .75f && !ray[k].on) { Light(ray[k]); Shake(3, .15f); } if (q >= 1.05f) { Off(ray[k]); fin[k] = true; done++; }
                }
                yield return null;
            }
            foreach (var i in images) Crack(i, false); to.lens = to.arm = 0; var home = mirrors[real]; if (home.high) { float y0 = y, y1 = GY - h; Warn(x - 6, GY - 40, w + 12, 40, .4f); yield return .1f; for (float t = 0; t < .35f; t += F) { float k = t / .35f; y = y0 + (y1 - y0) * k * k; yield return null; } y = y1; Zone(x - 4, GY - 38, w + 8, 38, .1f); Shake(7, .3f); Sfx("slam"); fx.Dust(cx, GY, 12, look.dust, 260); }
            noPhysics = false; to.air = 0; to.kneel = to.open = 1; to.sword = 1.4f; yield return .2f; ClearImages(); yield return Rec(1.6f); Settle(); yield return .2f;
        }
        void ClearImages() { if (images.Count == 0) return; foreach (var i in images) i.p?.Kill(); images.Clear(); UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups(); }

        // ================================================================= phases
        protected override void OnPhase(int n) { if (n == 2) { Interrupt(Awaken()); Chain("bloom"); } if (n == 3) { speedMul *= 1.1f; Interrupt(Shatter()); Chain("kaleido"); } }
        IEnumerator Awaken()
        {
            noStagger = true; hittable = false; to.kneel = 1; to.sword = 1.4f; to.lens = 0; Sfx("crystalBreak"); Shake(6, .6f); g.SlowMo(.3f, .4f); yield return .7f; to.kneel = 0; to.lens = to.arm = to.fan = 1; to.sword = -1.6f; lookPhase = 2; Sfx("bossRoar", 1.4f); Sfx("laser"); Shake(10, .8f); g.cam.Punch(1); g.hud.Flash(Rose.A(.35f), .35f); var l = LensPos(); fx.Ring(l.x, l.y, 10, 340, .8f, Rose); Shards(l.x, l.y, 26, 520); foreach (var m in mirrors) m.glow = 1.6f; yield return .8f; Settle(); hittable = true; noStagger = false; yield return .2f;
        }
        IEnumerator Shatter()
        {
            noStagger = true; hittable = false; to.kneel = 0; to.lens = to.arm = to.fan = 1; to.sword = -1.6f; to.lean = -.5f; lookPhase = Mathf.Max(lookPhase, 2); Sfx("bossRoar", 1.4f, .9f); Shake(10, 1); g.SlowMo(.3f, .4f); tele = .9f; yield return .6f;
            lookPhase = 3; shed = 1; Sfx("crystalBreak", 1.3f); Sfx("explode"); fx.Bits(cx, y + 50, 40, Jet, 620, -1.57f, TAU, .4f, 1.3f); Shards(cx, y + 50, 34, 560); fx.Ring(cx, y + 50, 20, 380, .8f, Pale); g.hud.Flash(Rose.A(.5f), .4f); g.cam.Punch(1); if (DistX() < 150) bead.Knock(DirTo() * 420, .15f); yield return .7f; Settle(); hittable = true; noStagger = false; yield return .2f;
        }
        int lookPhase = 1;
        protected override void OnInterrupt()
        {
            foreach (var b in rays) Off(b); gem = null; timers.Clear(); foreach (var i in images) Crack(i, false); ClearImages(); foreach (var k in marks) if (k.kind != "spike") k.life = 0; foreach (var e in g.ents) if (e is Shot z && z.o.Area && !z.friendly) z.dead = true; alpha = 1; hittable = harmful = true; noStagger = false; noPhysics = false; tele = 0; Settle(); x = Clamp(x, L0, L1 - w); if (y + h > GY) y = GY - h;
        }
        protected override IEnumerator Staggered() { stunned = true; to.kneel = to.open = 1; to.sword = 1.45f; to.lens = 0; Sfx("bossHit", 1.4f); Sfx("crystalBreak"); g.SlowMo(.3f, .35f); Shake(8); Shards(cx, y + 30, 20, 460); yield return cfg.staggerTime; stunned = false; Settle(); yield return .25f; }
        protected override void OnDeath() { OnInterrupt(); harmful = hittable = false; foreach (var q in prisms) { Break(q, false); Drop(q); } prisms.Clear(); y = GY - h; to.kneel = to.open = to.lens = to.fan = 1; to.sword = 1.45f; g.cam.focus = new Vector2(cx, cy - 20); g.cam.focusZoom = .72f; }
        protected override void OnFinish() { g.cam.focus = null; Shards(cx, cy, 60, 700); foreach (var c in Spec) fx.Ring(cx, cy, 30, Rand(240, 460), 1.1f, c); Sfx("crystalBreak", 1.4f); g.hud.Banner("The Many Lights go free", "It kept them from the dark. No one had told it the dark was over."); }

        // ================================================================= what the blow lands on
        Image HitImage(Box q) { if (Here && q.Hits(BodyBox())) return null; foreach (var i in images) if (i.alive && i.a > .4f && q.Hits(ImageBox(i))) return i; return null; } Prism HitPrism(Box q) { if (Here && q.Hits(BodyBox())) return null; foreach (var r in prisms) if (!r.dead && r.grow >= 1 && q.Hits(PrismBox(r))) return r; return null; }
        public override bool OnBonk(float dmg, int dir) { var a = bead.AttackBox(); if (a != null && mode == "fight") { var i = HitImage(a.Value); if (i != null) { Crack(i, true); return true; } var q = HitPrism(a.Value); if (q != null) { Chip(q); return true; } } return hittable && Here && base.OnBonk(dmg, dir); }
        public override bool Hittable => hittable || images.Count > 0 || prisms.Count > 0 && mode == "fight";
        public override void Hurt(float dmg, int dir, string src)
        {
            if (mode != "fight") return; Box? b = null; if (src is "comet" or "pound") b = bead.m.b; else if (src == "spell") foreach (var e in g.ents) if (e is Shot s && s.friendly && !s.dead && (HitImage(s.Rect()) != null || HitPrism(s.Rect()) != null)) { b = s.Rect(); break; }
            if (b != null) { var i = HitImage(b.Value); if (i != null) { Crack(i, true); return; } var q = HitPrism(b.Value); if (q != null) { Chip(q); if (src == "comet") Break(q, true); return; } } if (hittable && Here) base.Hurt(dmg, dir, src);
        }

        // ================================================================= the puppet
        /// How it stands. sword: blade angle, 0 straight ahead, + down. floor: how far the ground is below its feet, in units (negative).
        struct Pose { public float sword, crouch, lean, arm, lens, open, kneel, air, fan, floor; public static readonly Pose Rest = new Pose { sword = .9f, lens = .34f, fan = .8f }; public float Drop => crouch * .5f + kneel * 1.02f + open * .1f; }
        class Puppet
        {
            public readonly Rig r; readonly Dictionary<string, Transform> t = new Dictionary<string, Transform>(); readonly Dictionary<string, SpriteRenderer> s = new Dictionary<string, SpriteRenderer>(); readonly Transform[] rays = new Transform[7]; readonly float[] rayK = new float[7]; string lid = "";
            static readonly float[] RA = { -66, -40, -14, 14, 42, 70, 98 }; static readonly int[] RI = { 3, 0, 1, 2, 4, 5, 6 };
            public Puppet(Rig r) { this.r = r; int n = 0; foreach (Transform c in r.root) { string k = c.name.Substring(c.name.LastIndexOf('.') + 1); if (c.name.EndsWith("heart.glow")) k = "heartglow"; if (c.name.EndsWith("lens.glow")) k = "lensglow"; if (k.StartsWith("ray") && n < 7) { rayK[RI[n]] = n == 5 ? .86f : 1; rays[RI[n++]] = c; } else { t[k] = c; s[k] = c.GetComponent<SpriteRenderer>(); } } }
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
            void Swap(string n, string art) { var q = Art.Get(A + art); if (s.TryGetValue(n, out var z) && z.sprite != q) z.sprite = q; } void Show(string n, bool on) { if (s.TryGetValue(n, out var z)) z.enabled = on; }
            public void Set(Pose p, int look, float flow, float fall, float time, Vector2 eye, bool shut, bool ghost)
            {
                float br = Mathf.Sin(time * 2.1f) * (1 - p.air); p.lean += br * .035f; var hip = HipAt(p); float lean = LeanDeg(p), sway = Mathf.Sin(time * 1.6f);
                Put("torso", hip, lean); Put("skirt", hip + new Vector2(0, .02f), lean * .4f + sway * .8f - flow * .12f); Put("heartglow", Up(p, new Vector2(-.04f, 3.97f)), lean); Put("heart", Up(p, new Vector2(-.04f, 3.97f)), lean); if (t.TryGetValue("heart", out var ht)) ht.localScale *= 1.25f;
                // legs: planted feet on the ground, trailing ones in the air
                float wide = p.crouch * .34f + Mathf.Abs(p.lean) * .3f; Vector2 ff = new Vector2(-.36f - wide - p.kneel * .5f, .24f), bf = new Vector2(.42f + wide * 1.1f + p.kneel * 1.05f, .24f); var af = hip + new Vector2(-.1f - p.crouch * .25f, -2.0f + p.crouch * .5f) + Rot(new Vector2(flow * .006f, 0), 0); var ab = hip + new Vector2(.72f + flow * .008f, -1.95f + p.crouch * .3f); ff = Vector2.Lerp(ff, af, p.air); bf = Vector2.Lerp(bf, ab, p.air);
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
        float blinkT = 3;
        protected override void Draw(float dt)
        {
            if (me == null) return; bool on = alpha > .01f; if (rig.root.gameObject.activeSelf != on) rig.root.gameObject.SetActive(on); blinkT -= dt; if (blinkT < -.1f) blinkT = Rand(1.6f, 5); float e = Mathf.Clamp01(alpha); body.localScale = Vector3.Scale(body.localScale, new Vector3(Mathf.Max(.03f, e), 1 + (1 - e) * .12f, 1)); if (e < 1 && on) rig.Paint(Art.Flash);
            var eye = new Vector2(-Mathf.Clamp01(DistX() / 200), Mathf.Clamp((LensPos().y - bead.cy) / 260, -1, 1)); if (mode == "dormant") eye = Vector2.zero; me.Set(p, lookPhase, flow, fall, age, eye, blinkT < 0 && p.lens < .6f, false); if (lamp) { var l = Puppet.LensAt(p); lamp.transform.localPosition = new Vector3((facing < 0 ? 1 : -1) * l.x, l.y, 0); lamp.intensity = on ? .25f + p.lens * .9f : 0; }
            foreach (var i in images) { if (i.p == null) continue; var q = ImageLens(i); var pp = p; pp.air = i.m.high ? 1 : 0; pp.floor = (q.by - GY) / 32; pp.lens = i.flash > 0 || p.lens > .5f ? 1 : .4f; pp.kneel = pp.open = 0; i.p.r.Pose(dt); i.p.r.root.position = U.W(q.X, q.by); i.p.r.root.localScale = new Vector3((q.f < 0 ? 1 : -1) * Mathf.Max(.03f, i.a), 1, 1); i.p.r.Tint(new Color(.5f, .95f, 1, .78f)); i.p.r.Paint(i.flash > .18f || i.a < .85f ? Art.Flash : null); i.p.Set(pp, 1, 0, 0, age + i.m.x, eye, false, true); }
            foreach (var m in mirrors) { m.gleam.color = Color.white.A(Mathf.Clamp01(m.glow * .8f)); if (m.high) { float s = Sin(age * 1.3f + m.x) * 1.6f; m.pic.transform.localRotation = Quaternion.Euler(0, 0, s); } }
            foreach (var q in prisms) { float k = q.grow < 1 ? q.grow * 1.1f : 1, sh = q.flash > 0 ? Sin(age * 90) * .05f : 0, old = q.life - q.t < 1.5f ? .55f + .45f * Sin(age * 20) : 1; q.pic.transform.position = q.chip.transform.position = U.W(q.x, GY + 2) + Vector3.right * sh; q.pic.transform.localScale = new Vector3(.8f + .2f * k, k, 1); q.pic.sharedMaterial = q.flash > .04f || q.lit > 1.05f ? Art.Flash : Art.Lit; q.pic.color = Color.white.A(old); q.chip.enabled = q.hp < 3; q.halo.color = Color.Lerp(Rose, Mint, .5f + .5f * Sin(age * 2 + q.seed)).A(.2f + q.lit * .4f); }
            foreach (var m in marks) { float k = Mathf.Clamp01(m.age / m.life); var z = m.pic.transform; if (m.kind == "bud") { z.localScale = new Vector3(.35f + .3f * k, .1f + .14f * k, 1); z.position = U.W(m.x + Sin(age * 60) * k, GY + 2); } else if (m.kind == "spike") { float up = Mathf.Min(1, m.age / .06f), dn = Mathf.InverseLerp(1, .72f, k); z.localScale = new Vector3(1, up * dn, 1); } else { float f = Mathf.Clamp01(m.age / Mathf.Max(.01f, m.form)); z.localRotation = Quaternion.Euler(0, 0, -90); z.localScale = new Vector3(.3f + .7f * f, .3f + .7f * f, 1); z.position = U.W(m.x + (f >= 1 ? Sin(age * 70) * 1.4f : 0), m.y + 8 * f); m.pic.color = Color.white.A(.35f + .65f * f); } }
            bool gm = gem != null; gemPic.enabled = gemLine.enabled = gm; if (gm) { var v = gem.Value; float top = Ceil(v.x), Y = Lerp(top - 40, v.y, 1 - (1 - gemA) * (1 - gemA)); gemPic.transform.position = U.W(v.x, Y); gemPic.transform.localRotation = Quaternion.Euler(0, 0, Sin(gemT * 1.4f) * 8); gemPic.transform.localScale = new Vector3(.75f + .25f * Abs(Cos(gemT * 2.2f)), 1, 1); gemLine.positionCount = 2; gemLine.SetPosition(0, U.W(v.x, top - 30)); gemLine.SetPosition(1, U.W(v.x, Y - 32)); }
            trail?.Show(age); silk.mainTextureOffset = new Vector2(-age * 3, 0); foreach (var b in rays) DrawRay(b);
        }
        void DrawRay(Ray b)
        {
            bool on = b.on; int n = on ? b.segs.Count : 0; float k = b.gone >= 0 ? 1 - b.gone / .12f : Mathf.Min(1, b.t * 16) * (1 + Mathf.Max(0, .5f - b.t * 5)), W = b.w / 32 * 1.35f * k * (1 + Sin(age * 60) * .07f);
            while (b.l.Count < n) { var l = Art.Thread(g.actors, .3f, Art.Actor + 9); l.sharedMaterial = silk; l.textureScale = new Vector2(.3f, 1); l.positionCount = 2; l.numCapVertices = 4; b.l.Add(l); } while (b.stars.Count < n) b.stars.Add(Art.Put(g.actors, A + "burst", Art.Actor + 10, default, 1, 0, false));
            for (int i = 0; i < b.l.Count; i++) { bool s = i < n; b.l[i].enabled = b.stars[i].enabled = s; if (!s) continue; var q = b.segs[i]; b.l[i].widthMultiplier = W; b.l[i].SetPosition(0, U.W(q.x, q.y)); b.l[i].SetPosition(1, U.W(q.z, q.w)); var z = b.stars[i].transform; z.position = U.W(q.z, q.w); z.localRotation = Quaternion.Euler(0, 0, age * 300 + i * 40); z.localScale = Vector3.one * (b.w / 22 * .8f * k * (1 + Sin(age * 50 + i) * .15f)); }
        }
    }
}
