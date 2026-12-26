using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// The patterns: rings, roses, spirals, snowflakes and running stitches of small slow beads, each boss with its own. They come between its blows,
    /// always after a wreath of the same beads has gathered where they will come from, and there is always a way through.
    /// Every bead is light enough to be caught in a loosened ball, a net or a taut line.
    public abstract partial class Boss
    {
        // ================================================================= pace: the nearer the end, the less it waits. Taken anew at each attack, never in the middle of one
        float pace = 1, edge = 1; public float speedMul { get => pace * edge; set => pace = value / edge; }
        void Hasten() => edge = 1 + (echo ? .1f : .2f) * (1 - Mathf.Clamp01(hp / maxHp));

        // ================================================================= when
        int sinceWeave = 1; readonly Stack<IEnumerator> side = new Stack<IEnumerator>(); float sideWait; string lastWeave = "";
        /// Those who are several, or are nowhere in particular: their patterns open in the middle of the air instead.
        bool Several => id is "choir" or "stingercourt" or "rollmasters" or "cindertwins" or "glassmoths";
        protected virtual bool MayWeave => id is "stingercourt" or "rollmasters" ? phase > 3 : !stunned;
        class Pat { public string n; public int from; public Func<Vector2, IEnumerator> f; }
        IEnumerator Woven()
        {
            int need = info.I("polish"), last = cfg.phases.Length + 1; if (!MayWeave || ++sinceWeave < (need == 0 ? 4 : phase >= 2 ? 3 : 4)) return null; var all = new List<Pat>(Patterns()).FindAll(p => phase >= p.from); if (all.Count == 0) return null; var pool = all.FindAll(p => p.n != lastWeave); if (pool.Count == 0) pool = all; var pick = pool[Mathf.Min(pool.Count - 1, (int)(Rnd() * pool.Count))];
            sinceWeave = 0; lastWeave = pick.n; history.Add("~" + pick.n); if (history.Count > 4) history.RemoveAt(0); Heavy = false; bool over = phase >= last && need >= 3 && side.Count == 0; if (!over) return Play(pick, From()); thin = true; side.Push(Gather(Sky(), pick)); sideWait = 0; return null;
        }
        /// The last act of the hard ones: the pattern goes on by itself, thinner, and the boss does not wait for it.
        bool thin; void Aside(float dt)
        {
            if (side.Count == 0) { thin = false; return; } if (mode != "fight") { side.Clear(); return; } if (sideWait > 0) { sideWait -= dt; return; }
            for (int k = 0; k < 40 && side.Count > 0; k++) { var top = side.Peek(); if (!top.MoveNext()) { side.Pop(); continue; } switch (top.Current) { case IEnumerator s: side.Push(s); continue; case float f: sideWait += f * 1.25f; return; default: return; } }
        }
        Vector2 Sky() => new Vector2(arena.x + arena.w / 2 + Rand(-120, 120), Mathf.Max(arena.y + 70, groundY - 250)); Vector2 From() { if (Several) return Sky(); float X = Clamp(cx, arena.x + 30, arena.x + arena.w - 30), Y = air ? Min(cy, groundY - 34) : Min(cy, groundY - 100); if (id == "rimehorn") { Y = groundY - 290; X = Clamp(X + facing * 40, arena.x + 60, arena.x + arena.w - 60); } for (int i = 0; i < 20 && room.Blocked(X - 8, Y - 8, 16, 16); i++) Y -= 16; return new Vector2(X, Y); }
        IEnumerator Play(Pat p, Vector2 at) { if (!air) vx = 0; FacePlayer(); tele = .7f; Squash(1.1f, .9f); yield return Gather(at, p); yield return .35f; }
        IEnumerator Gather(Vector2 at, Pat p)
        {
            float T = .7f; string a = Bead_(0); g.snd.Play("charge", .5f, 1.4f); fx.Ring(at.x, at.y, 120, 20, T, cfg.warn); for (int i = 0; i < 9; i++) { float s = i * TAU / 9; Vector2 P(float t) { float k = Clamp(t / T, 0, 1), r = 96 - 66 * k * k; return at + new Vector2(Cos(s + t * 5), Sin(s + t * 5)) * r; } var q = P(0); g.Add(new Shot(g, q.x, q.y, 0, 0, new Opt { art = a, r = 5, arm = 99, life = T, ignoreWalls = true, path = P, quiet = true, tint = null })); }
            yield return T * speedMul; if (!thin) Squash(.88f, 1.14f); yield return p.f(at);
        }

        // ================================================================= what they are made of
        int beadNo; string Bead_(int i) => "shot/" + (id switch
        {
            "gnarlknot" => "pt_knot", "mossmother" => "pt_burr", "brassbeetle" => "pt_bell", "petalmaw" => "pt_petal", "glassmoths" => "pt_dust", "wickwidow" => "pt_wax", "ossuaryknight" => "pt_bone", "sporecap" => "pt_spore", "hush" => "pt_gust", "gearwright" => "pt_button", "choir" => "pt_note",
            "gullet" => "pt_bubble", "brinematron" => "pt_pearl", "vitrius" => "pt_glass", "cindertwins" => i % 2 == 0 ? "pt_ember" : "pt_ash", "prismwarden" => "pt_prism" + i % 5, "reflection" => "pt_reel", "carillon" => "pt_bell", "galeharrow" => "pt_gust", "quill" => "pt_page", "inkwraith" => "pt_ink", "gnash" => "pt_egg",
            "stingercourt" => "pt_sting", "rimehorn" or "sentinel" => "pt_snow", "weaver" => i % 2 == 0 ? "pt_button" : "pt_reel", "selene" => "pt_moon", "hollowthread" => "pt_void", "unraveller" => "pt_snip", "lintking" => "pt_lint", "hoarder" => "pt_coin", "rollmasters" => "pt_reel", "firstbead" => "firstbead_bead" + i % 6, _ => "orb"
        });
        /// One bead. Slow, small, one Coat.
        Shot Bit(float X, float Y, float a, float speed, int kind = 0, Action<Opt> more = null) { var o = new Opt { art = Bead_(kind), r = 8.5f, life = 7, noScale = true }; more?.Invoke(o); float k = 1 + (speedMul - 1) * .35f; if (thin) k *= .86f; return (Shot)g.Add(new Shot(g, X, Y, Cos(a) * speed * k, Sin(a) * speed * k, o)); }
        void Note_(float v = .5f, float p = 1) => g.snd.Play(id switch { "carillon" or "brassbeetle" => "bell", "gearwright" or "hoarder" or "choir" => "clink", "gullet" or "brinematron" => "splash", "quill" => "rustle", "vitrius" or "prismwarden" or "glassmoths" or "selene" => "glint", _ => "throw" }, v, p);

        // ================================================================= the shapes
        /// Circles, one inside the other, each turned half a step so that the way through moves.
        protected IEnumerator Bloom(Vector2 at, int n, int rings, float speed = 165, float every = .5f, float sway = 0) { if (thin) n = Mathf.Max(7, n * 2 / 3); float a0 = Rand(0, TAU); for (int k = 0; k < rings; k++) { Note_(.5f, 1 + k * .07f); fx.Ring(at.x, at.y, 6, 60, .3f, cfg.warn); for (int i = 0; i < n; i++) Bit(at.x, at.y, a0 + (i + k * .5f) * TAU / n, speed, k, o => { o.sway = sway; o.swayAt = k * 2; }); yield return every; } }
        /// A flower: the same ring with some of it in more of a hurry.
        protected IEnumerator Rose(Vector2 at, int petals, int n, int rings, float speed = 150) { if (thin) n = n * 3 / 4; float a0 = Rand(0, TAU); for (int k = 0; k < rings; k++) { Note_(.55f, .9f + k * .1f); fx.Ring(at.x, at.y, 6, 80, .35f, cfg.warn); for (int i = 0; i < n; i++) { float a = i * TAU / n; Bit(at.x, at.y, a0 + a, speed * (.78f + .3f * Mathf.Abs(Cos(a * petals / 2f))), k); } a0 += PI / petals; yield return .85f; } }
        /// Arms that turn while they pour. back: a second set going the other way, so that they cross.
        protected IEnumerator Spiral(Vector2 at, int arms, int shots, float turn = .23f, float every = .1f, float speed = 170, bool back = false) { if (thin) { arms = Mathf.Max(2, arms - 1); every *= 1.35f; } float a = Rand(0, TAU); int d = Rnd() < .5f ? 1 : -1; for (int k = 0; k < shots; k++) { if (k % 3 == 0) Note_(.3f, 1 + k * .012f); for (int i = 0; i < arms; i++) { Bit(at.x, at.y, a + d * k * turn + i * TAU / arms, speed, i); if (back) Bit(at.x, at.y, a - d * k * turn + (i + .5f) * TAU / arms, speed, i + 1); } yield return every; } }
        /// Aimed, and never twice the same: an odd fan has a bead for where Bead stands, an even one has them either side.
        protected IEnumerator Fans(Vector2 at, int n, int volleys, float spread = .9f, float speed = 225) { for (int k = 0; k < volleys; k++) { FacePlayer(); int m = n + k % 2; float a = Atan2(bead.cy - at.y, bead.cx - at.x); Note_(.6f, 1 + k * .08f); for (int i = 0; i < m; i++) Bit(at.x, at.y, a + (i - (m - 1) / 2f) * spread / (m - 1), speed, k); yield return .55f; } }
        /// Crescents: the middle of the bow gets there first.
        protected IEnumerator Bows(Vector2 at, int volleys, int n = 9, float speed = 215) { for (int k = 0; k < volleys; k++) { float a = Atan2(bead.cy - at.y, bead.cx - at.x) + (k % 2 == 0 ? .22f : -.22f); Note_(.6f, .9f + k * .1f); for (int i = 0; i < n; i++) { float u = (i - (n - 1) / 2f) / ((n - 1) / 2f); Bit(at.x, at.y, a + u * .72f, speed * (1 - .3f * u * u), k); } yield return .7f; } }
        /// Six arms with twigs on them.
        protected IEnumerator Flake(Vector2 at, int times, float speed = 210) { float a0 = Rand(0, TAU); for (int k = 0; k < times; k++) { g.snd.Play("glint", .7f, .8f + k * .15f); fx.Ring(at.x, at.y, 6, 90, .4f, cfg.warn); for (int i = 0; i < 6; i++) { float a = a0 + i * TAU / 6; for (int j = 0; j < (thin ? 3 : 5); j++) Bit(at.x, at.y, a, speed * (.42f + j * .145f), k); foreach (int s in new[] { -1, 1 }) { Bit(at.x, at.y, a + s * .17f, speed * .78f, k); if (!thin) Bit(at.x, at.y, a + s * .24f, speed * .9f, k); } } a0 += PI / 6; yield return 1.05f; } }
        /// Rows from the ceiling (or up from the floor) with one gap, which wanders.
        protected IEnumerator Curtain(int rows, bool up = false, float speed = 175, float sway = 0)
        {
            if (thin) rows = Mathf.Max(3, rows - 1); float gap = Clamp(bead.cx + Rand(-90, 90), arena.x + 90, arena.x + arena.w - 90), top = Max(arena.y + 8, Mathf.Min(CeilY() + 10, groundY - 300)), Y = up ? groundY - 6 : top, wide = 84, step = 54;
            for (int k = 0; k < rows; k++) { Note_(.5f, 1 + k * .05f); for (float X = arena.x + 20 + (k % 2) * step / 2; X < arena.x + arena.w - 12; X += step) { if (Abs(X - gap) < wide) continue; Bit(X, Y, up ? -PI / 2 : PI / 2, speed, k, o => { o.ignoreWalls = true; o.arm = up ? .55f : 0; o.life = (up ? Min(520, groundY - arena.y) : groundY - top - 6) / speed; o.sway = sway; o.swayAt = k; }); } gap = Clamp(gap + (Rnd() < .5f ? -1 : 1) * Rand(60, 125), arena.x + 90, arena.x + arena.w - 90); yield return .85f; }
        }
        /// Running stitch: one long thread of them, over and under, all along the room.
        protected IEnumerator Stitches(int waves, bool twice = false)
        {
            int d = bead.cx > arena.x + arena.w / 2 ? 1 : -1; float X = d > 0 ? arena.x + 6 : arena.x + arena.w - 6, v = 205, amp = 58, mid = groundY - 78, life = arena.w / v; Chalk(X, mid, d); yield return .5f; int n = waves * 13; for (int k = 0; k < n; k++) { float s = Sin(k * TAU / 13 + PI / 2) * amp; if (k % 4 == 0) Note_(.3f, 1.2f + s / 200); Bit(X, mid - s, d > 0 ? 0 : PI, v, k / 13, o => { o.ignoreWalls = true; o.life = life; }); if (twice) Bit(X, mid - 2 * amp - 40 + s, d > 0 ? 0 : PI, v, k / 13 + 1, o => { o.ignoreWalls = true; o.life = life; }); yield return .092f; }
        }
        void Chalk(float X, float Y, int d) { for (int i = 0; i < 5; i++) fx.Ring(X + d * i * 34, Y + Sin(i * 1.4f) * 40, 4, 22, .5f + i * .06f, cfg.warn); g.snd.Play("chalk", .7f); }
        /// Wheels of them, rolling along the floor. Over the top, or through the middle if you are small and quick.
        protected IEnumerator Wheels(int count, float R = 33)
        {
            int d = bead.cx > arena.x + arena.w / 2 ? 1 : -1; for (int k = 0; k < count; k++) { float x0 = d > 0 ? arena.x + R : arena.x + arena.w - R, v = 215 + 12 * k, Y = groundY - R - 9; int D = d; Chalk(x0, Y, d); yield return .5f; g.snd.Play("throw", .7f, .8f); for (int i = 0; i < 8; i++) { float a = i * TAU / 8; Bit(x0, Y, 0, 0, k, o => { o.ignoreWalls = true; o.arm = .15f; o.life = (arena.w - 2 * R) / v; o.path = t => new Vector2(x0 + D * v * t + Cos(a + D * v * t / R) * R, Y + Sin(a + D * v * t / R) * R); }); } yield return .62f; if (k % 2 == 1) d = -d; }
        }
        /// The purse string: a ring hung round Bead with a piece missing, which then draws shut.
        protected IEnumerator Purse(int times)
        {
            for (int k = 0; k < times; k++) { var c = new Vector2(bead.cx, Min(bead.cy, groundY - 40)); const float R = 185; int n = 16, hole = 4; float way = bead.cx > arena.x + arena.w - 230 ? PI : bead.cx < arena.x + 230 ? 0 : Rnd() < .5f ? 0 : PI, a0 = way + (hole / 2f + .5f) * TAU / n; g.snd.Play("chalk", .8f); for (int i = 0; i < n - hole; i++) { float a = a0 + i * TAU / n; Bit(c.x + Cos(a) * R, c.y + Sin(a) * R, 0, 0, i, o => { o.ignoreWalls = true; o.arm = .75f; o.life = .8f + R / 215; o.path = t => { float r = R - Mathf.Max(0, t - .8f) * 215; return c + new Vector2(Cos(a), Sin(a)) * r; }; }); } yield return .8f; g.snd.Play("whip", .7f, .8f); yield return 1.05f; }
        }
        /// Thrown up, they hang a moment and come apart into rings.
        protected IEnumerator Bursts(Vector2 at, int count, int n = 9, float speed = 150)
        {
            for (int k = 0; k < count; k++) { float X = Clamp(bead.cx + (k - (count - 1) / 2f) * 170 + Rand(-30, 30), arena.x + 60, arena.x + arena.w - 60), Y = Max(arena.y + 60, groundY - Rand(170, 240)); var to = new Vector2(X, Y); float T = 1.05f; fx.Ring(X, Y, 70, 10, T, cfg.warn); g.snd.Play("throw", .7f, .9f + k * .1f); int kk = k; Bit(at.x, at.y, 0, 0, k, o => { o.r = 13; o.ignoreWalls = true; o.life = T; o.path = t => { float u = Mathf.Clamp01(t / (T * .8f)); u = 1 - (1 - u) * (1 - u); return Vector2.Lerp(at, to, u) - new Vector2(0, Sin(u * PI) * 40); }; o.onDie = s => { if (mode != "fight" || s.friendly) return; g.snd.Play("burst", .5f, 1.2f); float a0 = Rand(0, TAU); for (int i = 0; i < n; i++) Bit(s.cx, s.cy, a0 + i * TAU / n, speed, kk + 1); }; }); yield return .45f; } yield return .9f;
        }

        // ================================================================= whose is whose
        IEnumerable<Pat> Patterns()
        {
            Pat P(string n, int from, Func<Vector2, IEnumerator> f) => new Pat { n = n, from = from, f = f }; int p = phase; switch (id)
            {
                case "gnarlknot": yield return P("bloom", 2, a => Bloom(a, 8, p, 130, .8f)); break;
                case "mossmother": yield return P("fan", 1, a => Fans(a, 3, 2, .8f, 190)); yield return P("rose", 2, a => Rose(a, 5, 15, p - 1, 145)); break;
                case "brassbeetle": yield return P("wheel", 1, a => Wheels(p > 1 ? 2 : 1)); break;
                case "petalmaw": yield return P("rose", 1, a => Rose(a, 5, 20, p > 1 ? 2 : 1, 145)); yield return P("drift", 2, a => Bloom(a, 12, 2, 130, .8f, 16)); break;
                case "glassmoths": yield return P("weave", 1, a => Spiral(a, 2, 22, .3f, .12f, 150, true)); yield return P("bows", 2, a => Bows(a, 3)); break;
                case "wickwidow": yield return P("drips", 1, a => Curtain(p + 1, false, 165)); break;
                case "ossuaryknight": yield return P("wheel", 1, a => Wheels(p > 1 ? 3 : 2)); yield return P("fan", 2, a => Fans(a, 4, 3)); break;
                case "sporecap": yield return P("drift", 1, a => Bloom(a, 10, p + 1, 105, .9f, 20)); break;
                case "hush": yield return P("bows", 1, a => Bows(a, p > 1 ? 3 : 2)); yield return P("purse", 2, a => Purse(2)); break;
                case "gearwright": yield return P("stitch", 1, a => Stitches(p > 1 ? 4 : 3)); yield return P("bloom", 2, a => Bloom(a, 14, 3, 165)); break;
                case "choir": yield return P("round", 1, a => Bloom(a, 12, 3, 150, .6f)); yield return P("scale", 2, a => Spiral(a, 3, 20, .26f, .13f, 160)); break;
                case "gullet": yield return P("bubbles", 1, a => Curtain(p + 2, true, 150, 10)); break;
                case "brinematron": yield return P("pearls", 1, a => Spiral(a, 3, 22, .24f, .12f, 160)); yield return P("bubbles", 2, a => Curtain(4, true, 160, 10)); break;
                case "vitrius": yield return P("burst", 1, a => Bursts(a, p + 1)); yield return P("rose", 2, a => Rose(a, 6, 24, 2, 160)); break;
                case "cindertwins": yield return P("weave", 1, a => Spiral(a, 2, 22, .27f, .13f, 155, true)); yield return P("burst", 2, a => Bursts(a, 3)); break;
                case "prismwarden": yield return P("wheel", 1, a => Spiral(a, 5, 18, .17f, .15f, 170)); yield return P("rose", 2, a => Rose(a, 5, 25, 3, 165)); break;
                case "reflection": yield return P("purse", 1, a => Purse(p)); yield return P("weave", 2, a => Spiral(a, 2, 24, .29f, .11f, 170, true)); break;
                case "carillon": yield return P("toll", 1, a => Bloom(a, 16, 3, 160, .75f)); yield return P("fall", 2, a => Curtain(p + 2, false, 190)); break;
                case "galeharrow": yield return P("gale", 1, a => Spiral(a, 3, 26, .2f, .1f, 185)); yield return P("bows", 2, a => Bows(a, 4)); break;
                case "quill": yield return P("line", 1, a => Stitches(4, p > 1)); yield return P("leaves", 1, a => Curtain(p + 2, false, 165, 12)); yield return P("bloom", 2, a => Bloom(a, 14, 4, 170, .5f)); break;
                case "inkwraith": yield return P("purse", 1, a => Purse(p > 1 ? 3 : 2)); yield return P("rose", 1, a => Rose(a, 4, 24, 3, 165)); break;
                case "gnash": yield return P("clutch", 1, a => Bursts(a, p + 1, 10)); yield return P("wheel", 2, a => Wheels(4)); break;
                case "stingercourt": yield return P("fan", 1, a => Fans(a, 6, 4, 1.3f, 215)); yield return P("weave", 1, a => Spiral(a, 3, 20, .22f, .13f, 165, true)); break;
                case "rimehorn": yield return P("flake", 1, a => Flake(a, p > 1 ? 3 : 2)); yield return P("snow", 2, a => Curtain(5, false, 160, 14)); break;
                case "sentinel": yield return P("snow", 1, a => Curtain(p + 2, false, 175)); yield return P("flake", 2, a => Flake(a, 3)); break;
                case "weaver": yield return P("stitch", 1, a => Stitches(4, p > 1)); yield return P("weave", 1, a => Spiral(a, 3, 24, .21f, .12f, 165, true)); yield return P("rose", 2, a => Rose(a, 8, 32, 3, 165)); break;
                case "selene": yield return P("bows", 1, a => Bows(a, 4, 11)); yield return P("moons", 1, a => Bloom(a, 18, 4, 165, .62f)); yield return P("rose", 2, a => Rose(a, 7, 35, 3, 165)); yield return P("weave", 3, a => Spiral(a, 3, 26, .19f, .12f, 170, true)); break;
                case "hollowthread": yield return P("purse", 1, a => Purse(p > 1 ? 3 : 2)); yield return P("spiral", 1, a => Spiral(a, 4, 24, .2f, .12f, 170)); yield return P("bloom", 2, a => Bloom(a, 18, 4, 170, .55f)); break;
                case "unraveller": yield return P("weave", 1, a => Spiral(a, 3, 26, .23f, .11f, 175, true)); yield return P("fan", 1, a => Fans(a, 7, 4, 1.4f, 230)); yield return P("bloom", 2, a => Bloom(a, 20, 4, 175, .55f)); break;
                case "lintking": yield return P("fluff", 1, a => Bloom(a, 12, p + 1, 115, .8f, 22)); yield return P("wheel", 2, a => Wheels(3)); break;
                case "hoarder": yield return P("coins", 1, a => Curtain(p + 2, false, 195)); yield return P("fan", 1, a => Fans(a, 5, 3)); break;
                case "rollmasters": yield return P("wheel", 1, a => Wheels(4)); yield return P("rose", 1, a => Rose(a, 3, 24, 3, 160)); break;
                case "firstbead": if (hp <= 0) yield break; yield return P("rose", 1, a => Rose(a, 6, 30, 3, 165)); yield return P("rings", 1, a => Bloom(a, 18, 4, 170, .55f)); yield return P("weave", 2, a => Spiral(a, 3, 26, .21f, .11f, 175, true)); yield return P("purse", 2, a => Purse(3)); break;
            }
        }
        /// For the test tools: one pattern now, by its number.
        public string Show(int i) { var all = new List<Pat>(Patterns()); if (i >= all.Count) return ""; Interrupt(Play(all[i], From())); return all[i].n; }
        public int Shapes => new List<Pat>(Patterns()).Count;
    }
}
