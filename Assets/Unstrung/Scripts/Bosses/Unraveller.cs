using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Unstrung
{
    /// The Unraveller, End of Every Thread. It does not weave; it snips, unpicks and undoes. The blades of its shears are the Void Thread, which is not there,
    /// and so can cut anything: the pins from the ceiling, doors for itself, the picture you are looking at, and at last the ground.
    [BossId("unraveller")]
    public class Unraveller : Boss
    {
        const float DEG = 57.29578f; const string N = "boss/unraveller."; static readonly Color Pale = new Color(.94f, .8f, 1), Vio = new Color(.82f, .48f, 1), Ink = new Color(.02f, .01f, .04f), Lilac = new Color(.98f, .92f, 1);

        // ================================================================= poses. Forward is +x, angles run downward: arm, reach, blade, how far the shears are open, dip, the other hand (0 hangs, 1 forward, 1.3 overhead), hunch, lean
        readonly struct Pose { public readonly float arm, reach, blade, open, dip, armB, hunch, lean; public Pose(float arm = .75f, float reach = .35f, float blade = .1f, float open = .06f, float dip = 0, float armB = 0, float hunch = 0, float lean = 0) { this.arm = arm; this.reach = reach; this.blade = blade; this.open = open; this.dip = dip; this.armB = armB; this.hunch = hunch; this.lean = lean; }
            public static Pose Mix(Pose a, Pose b, float k) { float L(float x, float y) => x + (y - x) * k; return new Pose(L(a.arm, b.arm), L(a.reach, b.reach), L(a.blade, b.blade), L(a.open, b.open), L(a.dip, b.dip), L(a.armB, b.armB), L(a.hunch, b.hunch), L(a.lean, b.lean)); } }
        static readonly Dictionary<string, Pose> Poses = new Dictionary<string, Pose> {
            ["rest"] = new Pose(.75f), ["sleep"] = new Pose(-.4f, .3f, 1.5f, 0, 26, .55f, .95f, .12f),
            ["lowWind"] = new Pose(.75f, .2f, -.12f, 1, 46, .2f, .2f, -.12f), ["low"] = new Pose(.5f, 1, .22f, 0, 52, .1f, .25f, .3f), ["highWind"] = new Pose(-.9f, .3f, -.75f, 1, 0, .3f, 0, -.22f), ["high"] = new Pose(-.25f, 1, -.18f, 0, 0, 0, 0, .14f),
            ["overhead"] = new Pose(-1.1f, .9f, -2f, 1, -8, .6f, 0, -.34f), ["chop"] = new Pose(.35f, 1, .55f, 0, 30, .1f, .2f, .4f), ["stuck"] = new Pose(.15f, .8f, 1.1f, .05f, 40, .3f, .7f, .3f),
            ["midWind"] = new Pose(-.35f, .15f, -.12f, 1, 0, .3f, 0, -.16f), ["mid"] = new Pose(.1f, 1, .05f, 0, 0, .1f, .1f, .24f), ["plungeWind"] = new Pose(1.7f, .5f, 1.57f, .9f, 0, .6f, .3f), ["plunge"] = new Pose(1.65f, 1, 1.57f, 0, 0, 1.3f), ["planted"] = new Pose(1.2f, .4f, 1.5f, .04f, 34, .35f, .85f, .22f),
            ["rip"] = new Pose(-1.35f, 1, -1.57f, 0, 0, .2f, 0, -.16f), ["needle"] = new Pose(.55f, .3f, .22f, .25f, 0, 1, 0, -.1f), ["throw"] = new Pose(.7f, .2f, .22f, .1f, 0, 1.28f, 0, -.28f), ["cast"] = new Pose(.8f, .2f, .25f, .1f, 6, 1, .1f, .32f), ["limp"] = new Pose(1.1f, .5f, -.03f, .4f, 58, .12f, 1, .34f), ["reap"] = new Pose(-.3f, .9f, -.55f, 1, 0, 1.3f, 0, -.1f), ["raise"] = new Pose(-.95f, .9f, -1.35f, 1, 0, 1.3f, 0, -.18f),
            ["ripWind"] = new Pose(-1.35f, .1f, -1.57f, 1, 0, .4f, .3f, -.1f), ["runLow"] = new Pose(.55f, 1, .2f, .5f, 44, .1f, .35f, .5f), ["runHigh"] = new Pose(.05f, 1, .02f, .5f, 0, .2f, .3f, .42f), ["trail"] = new Pose(1.9f, .7f, 2.5f, .3f, 0, .9f, .4f, .5f), ["ceil"] = new Pose(-.5f, .9f, -.2f, .7f, 0, .7f, .35f, .3f) };

        // ================================================================= the puppet, which its hollow copies wear too
        // Points are forward-facing game pixels from its feet, y down. The parts are named by their place in the rig (see art-41-unraveller.js)
        class Puppet
        {
            const int COUNT = 28; const float ARM = 98, HEAD = .9f; static readonly int[] Order = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 14, 13, 15, 21, 24, 25, 26, 27, 27, 27, 28, 29, 22, 23, 30, 31, 32, 34, 33 };
            public readonly Rig rig; readonly Transform[] part = new Transform[COUNT]; readonly SpriteRenderer[] ink = new SpriteRenderer[COUNT]; public Pose P = Poses["rest"], T = Poses["rest"]; public string pose = "rest"; string hand = "hand"; bool cut, ready; public Color tint = Color.white;
            public float solid = 1, eye = 1, gap = 10, brk, spin, snap, heat, age, dying, lookX, lookY; public int broken = 1; public bool plucks, stuck, hit; public float plantX = 240; public Vector2 HandB, Eye, Hem, Head, Shoulder, Elbow, HandF; public readonly Vector2[] back = new Vector2[10];
            readonly Strip coat; readonly Ribbon[] legs; float elF = 1, elB = 1; Vector2 org; bool stood;
            public Puppet(Rig r)
            {
                rig = r; if (r == null || r.root.childCount < COUNT) return; for (int k = 0; k < COUNT; k++) { part[k] = r.root.GetChild(k); ink[k] = part[k].GetComponent<SpriteRenderer>(); ink[k].sortingOrder = Order[k]; } age = U.Rand(0, 9);
                coat = new Strip(r.root, N + "coat1", 10, 20); legs = new[] { new Ribbon(r.root, "back0", 9, -34, -1.1f), new Ribbon(r.root, "back1", 10, 24, .95f), new Ribbon(r.root, "back0", 11, 4, .2f), new Ribbon(r.root, "rib2", 16, -22, -.55f), new Ribbon(r.root, "rib1", 17, 12, .55f), new Ribbon(r.root, "rib3", 18, -6, -.14f), new Ribbon(r.root, "rib0", 19, 24, 1) }; ready = true;
            }
            public void To(string p) { pose = p; T = Poses[p]; } public void Snap() { P = Pose.Mix(P, new Pose(P.arm, P.reach, P.blade, 0, P.dip, P.armB, P.hunch, P.lean), 1); snap = 1; }
            public void Step(float dt, float rate = 14) => P = Pose.Mix(P, T, 1 - Mathf.Exp(-dt * rate));
            void Put(int k, Vector2 q, float deg, float sx = 1, float sy = 1) { var t = part[k]; t.localPosition = new Vector3(-q.x / 32, -q.y / 32, 0); t.localRotation = Quaternion.Euler(0, 0, deg); t.localScale = new Vector3(sx, sy, 1); }
            void Show(int k, bool on, float a = 1) { var r = ink[k]; if (r.enabled != on) r.enabled = on; if (on) r.color = new Color(tint.r, tint.g, tint.b, tint.a * a); }
            static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            /// Two long bones from s to h. The elbow goes to whichever side points the forearm nearest to `want`, and swings over rather than jumping.
            Vector2 Bones(int up, int fore, Vector2 s, Vector2 h, float want, ref float side, float dt, out float aim)
            {
                var d = h - s; float len = Mathf.Max(12, d.magnitude), L = Mathf.Max(ARM, len / 2 + .5f), an = Mathf.Atan2(d.y, d.x), b = Mathf.Acos(Mathf.Clamp01(len / 2 / L)); float Fit(float q) { var f = h - (s + Dir(an + b * q) * L); return Mathf.Cos(Mathf.Atan2(f.y, f.x) - want); }
                float to = Fit(1) + (side > 0 ? .12f : -.12f) > Fit(-1) ? 1 : -1; side += (to - side) * U.Damp(16, dt); var e = s + Dir(an + b * side) * L; e.y = Mathf.Min(e.y, Mathf.Max(gap - 12, s.y)); var u = e - s; var v = h - e; aim = Mathf.Atan2(v.y, v.x); Put(up, s, Mathf.Atan2(u.y, u.x) * DEG + 180, u.magnitude / ARM, -1); Put(fore, e, aim * DEG + 180, v.magnitude / ARM, -1); return e;
            }

            public void Draw(float dt)
            {
                if (!ready) return; age += dt; float t = age, fallen = Mathf.Clamp01(dying * dying * 1.1f), lean = P.lean * .35f + fallen * .22f, br = Mathf.Sin(t * 1.6f) * 3 * (1 - fallen), c = Mathf.Cos(lean), s = Mathf.Sin(lean), hu = P.hunch + fallen * .5f; snap = Mathf.MoveTowards(snap, 0, dt * 5); heat += ((plucks || pose is "raise" or "overhead" or "plungeWind" or "midWind" or "lowWind" or "highWind" ? 1 : 0) - heat) * U.Damp(9, dt); spin += dt * (6 + heat * 150) * (1 - fallen);
                // everything leans from the feet; forward is +x
                Vector2 B(float X, float Y) { Y += 20; return new Vector2(X * c - Y * s, X * s + Y * c - 20 + P.dip + br + fallen * 50); } Vector2 Up(Vector2 q, float r) { q.y = Mathf.Min(q.y, gap - r); return q; }
                // the back: from the shoulders over the hump and down to the waist
                var waist = B(-14, -132); waist.y += br * -.6f; var top = B(18 + hu * 22, -256 + hu * 34); var mid = B(-27 - hu * 4, -200 + hu * 16 - br); var ctl = 2 * mid - (top + waist) / 2; for (int i = 0; i < back.Length; i++) { float u = i / (back.Length - 1f) * 1.16f, v = 1 - u; back[i] = Up(top * (v * v) + ctl * (2 * u * v) + waist * (u * u), 14); } coat.Copy(back); coat.Wear(N + "coat" + Mathf.Clamp(broken, 1, 3), hit); coat.Draw(tint); Hem = waist; Show(12, broken > 2, (.5f + .3f * Mathf.Sin(t * 3)) * (1 - fallen)); Put(12, back[5], 0);
                // the head hangs from the front of it
                float nod = lean * 28 + hu * 19 + lookY * 7 - heat * 4 + fallen * 22, nr = nod / DEG; var neck = Up(B(47 + lookX * 4, -249) + new Vector2(hu * 14, hu * 46), 34); Vector2 H(float X, float Y) => neck + new Vector2(X * Mathf.Cos(nr) - Y * Mathf.Sin(nr), X * Mathf.Sin(nr) + Y * Mathf.Cos(nr)) * HEAD; Put(13, neck, nod, HEAD, HEAD); Show(13, true); Head = H(-4, -20);
                var m = H(9 + lookX * 1.5f, -20 + lookY * 2); float face = nod; if (fallen > 0) { m += new Vector2(fallen * 30, fallen * 60); m.y = Mathf.Min(gap - 18, m.y); face += fallen * 62; } for (int k = 14; k <= 19; k++) Put(k, m, face, HEAD, HEAD); part[14].localRotation = Quaternion.Euler(0, 0, face + Mathf.Sin(t * 9) * 4); float puls = .75f + .25f * Mathf.Sin(t * 7); Show(14, broken > 2); Show(15, broken > 2, eye * puls); Show(16, broken == 1); Show(17, broken == 2); Show(18, broken > 2); Show(19, eye > .02f, eye * (.55f + heat * .45f)); Show(20, eye > .02f, eye);
                float fr = face / DEG; var sl = new Vector2(lookX * 1.8f, -9 + lookY * 6) * HEAD; Eye = m + new Vector2(sl.x * Mathf.Cos(fr) - sl.y * Mathf.Sin(fr), sl.x * Mathf.Sin(fr) + sl.y * Mathf.Cos(fr)); Put(20, Eye, face, HEAD * (1 + heat * .3f), HEAD * (1 + heat * .5f));
                // the hoop, a little way behind and touching nothing
                var ho = B(-32, -264) + new Vector2(-hu * 4, hu * 14 - fallen * 50); float drop = Mathf.Max(0, Mathf.Min(gap - 74 - ho.y, fallen * 260)), wob = Mathf.Sin(t * 1.1f) * 3 + Mathf.Sin(spin / DEG) * 5 * heat, o = brk * (1 + .1f * Mathf.Sin(t * 1.7f)); var hd = ho + new Vector2(0, drop);
                Put(0, ho, 0, 1 + heat * .12f, 1 + heat * .12f); Show(0, eye > .02f && fallen < 1, eye * (.5f + heat * .4f) * (1 - fallen)); Put(1, ho, spin * .3f); Show(1, broken > 2, (.55f + .2f * Mathf.Sin(t * 5)) * (1 - fallen)); Show(2, broken == 1); Put(2, hd, wob - spin * .25f); Show(3, broken == 2); Show(4, broken == 2); Put(3, hd + new Vector2(o * 9, o * 3), wob + o * 7); Put(4, hd + new Vector2(-o * 14, o * 16), -wob - o * 13);
                for (int i = 0; i < 4; i++) { Show(5 + i, broken > 2); float a = i * 90 + spin * .5f + t * 9, q = 7 + 5 * Mathf.Sin(t * 1.3f + i * 2) + brk * 6; Put(5 + i, ho + new Vector2(-Mathf.Cos(a / DEG) * q, -Mathf.Sin(a / DEG) * q + drop * (.8f + .1f * i)), a + i * 47); }
                // the far arm, all fingers
                float bk = Mathf.Min(1, P.armB), ov = Mathf.Clamp((P.armB - 1) / .3f, 0, 1.2f), fl = plucks ? Mathf.Sin(t * 24) * 7 : 0; var sb = B(-20 + hu * 16, -238 + hu * 22); HandB = Up(B(Mathf.Lerp(Mathf.Lerp(-78, 122, bk), 50, ov), Mathf.Lerp(Mathf.Lerp(-70, -190, bk), -360, ov) + fl) + new Vector2(Mathf.Sin(t * 1.3f) * 3, Mathf.Sin(t * 1.9f) * 3), 30); Bones(9, 10, sb, HandB, bk > .5f ? -.3f : 1.9f, ref elB, dt, out float ab); Put(11, HandB, ab * DEG + 180, 1, -1); string want = plucks || pose is "throw" ? "pluck" : "hand"; if (want != hand) { hand = want; ink[11].sprite = Art.Get(N + want); }
                // the near arm, and the shears it has instead of a hand
                float ea = P.arm + .55f, rl = 50 + 50 * P.reach; HandF = B(38, -200) + Dir(ea) * 55 + Dir(P.arm) * rl; var bd = Dir(P.blade); if (stuck) HandF = new Vector2(plantX, gap + 4) - bd * 142; else if ((P.dip > 40 || fallen > 0) && HandF.y > gap - 42 + fallen * 24) HandF.y = gap - 42 + fallen * 24; Shoulder = Up(B(16 + hu * 20, -238 + hu * 30), 20); Elbow = Bones(22, 21, Shoulder, HandF, P.blade, ref elF, dt, out float af);
                float turn = Mathf.DeltaAngle(P.blade * DEG, af * DEG), grip = P.blade * DEG + Mathf.Clamp(turn, -70, 70) * .5f; Put(27, HandF, grip + 180, 1, -1); var pv = HandF + bd * 22; float op = P.open * .42f * (1 + (heat > .5f ? Mathf.Sin(t * 40) * .03f : 0)); Put(23, pv, (P.blade - op) * DEG + 180); Put(25, pv, (P.blade + op) * DEG + 180, 1, -1); Put(24, pv, P.blade * DEG + 180, 1, 1 + P.open * 1.8f); Put(26, pv, 0); if (stuck != cut) { cut = stuck; ink[23].sprite = Art.Get(N + (cut ? "stub2" : "blade2")); ink[25].sprite = Art.Get(N + (cut ? "stub1" : "blade1")); }
                Show(24, !stuck, Mathf.Clamp01(.12f + snap + heat * .35f) * eye); Show(9, true); Show(10, true); Show(11, true); for (int k = 21; k < COUNT; k++) if (k != 24) Show(k, true);
                // what is left of the coat below the belt: it stands on these, and they drag behind it
                var pr = rig.root.position; var at = new Vector2(pr.x * 32, -pr.y * 32); float fwd = rig.root.parent.lossyScale.x > 0 ? -1 : 1; var jump = at - org; if (!stood || jump.magnitude > 110) foreach (var q in legs) q.Shift(jump, stood); org = at; foreach (var q in legs) q.Draw(B(q.x * .62f - 14, -142), at, fwd, gap - 4, heat, t, dt, tint, hit); stood = true;
                // it comes and goes edge-on, through a slit
                float w = Mathf.Clamp01(solid); rig.root.localScale = new Vector3(Mathf.Max(.02f, w), 1 + (1 - w) * .16f, 1); bool seen = w > .03f; if (!seen) foreach (var q in ink) q.enabled = false; if (dying > .9f) foreach (var q in ink) if (!q.enabled) q.sprite = null;   // what cannot be seen does not fall to pieces
                coat.On = seen; foreach (var q in legs) q.On = seen;
            }
        }
        /// Painted cloth bent along a line of points (forward-facing pixels, like the rest of the puppet).
        class Strip
        {
            public readonly Vector2[] p; public readonly float len; readonly float wid; readonly Mesh mesh; readonly MeshRenderer r; readonly Vector3[] v; readonly Color[] col; string art; bool flash; static readonly Dictionary<string, Material> flat = new Dictionary<string, Material>();
            public Strip(Transform on, string art, int n, int order)
            {
                p = new Vector2[n]; v = new Vector3[n * 3]; col = new Color[n * 3]; this.art = art; var uv = new Vector2[n * 3]; var tri = new int[(n - 1) * 12]; var sp = Art.Get(art); len = sp.rect.height / sp.pixelsPerUnit * 32; wid = sp.rect.width / sp.pixelsPerUnit; for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) uv[i * 3 + k] = new Vector2(k * .5f, 1 - i / (n - 1f));
                for (int i = 0, q = 0; i < n - 1; i++) for (int k = 0; k < 2; k++) { int a = i * 3 + k; tri[q++] = a; tri[q++] = a + 1; tri[q++] = a + 3; tri[q++] = a + 1; tri[q++] = a + 4; tri[q++] = a + 3; } mesh = new Mesh { name = art }; mesh.MarkDynamic(); mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri; r = Art.Mesh(on, mesh, Art.TexMat(art), order, "cloth");
            }
            public bool On { set { if (r.enabled != value) r.enabled = value; } } public void Copy(Vector2[] q) => Array.Copy(q, p, p.Length);
            static Material Flat(string a) { if (flat.TryGetValue(a, out var m) && m && m.mainTexture) return m; return flat[a] = new Material(Art.Flash) { mainTexture = Art.Tex(a) }; }
            public void Wear(string a, bool hit) { if (a == art && hit == flash) return; art = a; flash = hit; r.sharedMaterial = hit ? Flat(a) : Art.TexMat(a); } public void Hit(bool hit) => Wear(art, hit);
            public void Draw(Color c) { int n = p.Length; for (int i = 0; i < n; i++) { var d = (p[Mathf.Min(n - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized; var m = new Vector3(-p[i].x / 32, -p[i].y / 32, 0); var s = new Vector3(d.y, -d.x) * wid * .5f; v[i * 3] = m - s; v[i * 3 + 1] = m; v[i * 3 + 2] = m + s; col[i * 3] = col[i * 3 + 1] = col[i * 3 + 2] = c; } mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds(); }
        }
        /// One of the strips it walks on. Each point makes for its place on a splayed leg, the ends latest.
        class Ribbon
        {
            const int NP = 12; readonly Strip s; readonly Vector2[] w = new Vector2[NP]; public readonly float x, side; bool set;
            public Ribbon(Transform on, string art, int order, float x, float side) { s = new Strip(on, N + art, NP, order); this.x = x; this.side = side; }
            public bool On { set => s.On = value; } public void Shift(Vector2 d, bool was) { if (was) for (int i = 0; i < NP; i++) w[i] += d; }
            public void Draw(Vector2 root, Vector2 at, float fwd, float floor, float heat, float t, float dt, Color c, bool hit)
            {
                float st = s.len / (NP - 1), air = Mathf.Clamp01((floor - 20) / 120), wave = .1f + heat * .1f + air * .1f, sd = side < 0 ? -1 : 1; var q = root; for (int i = 0; i < NP; i++)
                {
                    if (i > 0) { float u = i / (NP - 1f), an = side * (.5f + u * .55f) * (1 - air * .45f) + Mathf.Sin(t * (1.8f + heat * 2) - u * 4 + x) * wave * u; var n = q + new Vector2(Mathf.Sin(an), Mathf.Cos(an)) * st; if (n.y > floor) { float dy = Mathf.Clamp(floor - q.y, -st, st); n = q + new Vector2(sd * Mathf.Sqrt(Mathf.Max(0, st * st - dy * dy)), dy); } q = n; }
                    var to = at + new Vector2(q.x * fwd, q.y); if (!set || i == 0) w[i] = to; else { w[i] += (to - w[i]) * U.Damp(Mathf.Lerp(34, 8, i / (NP - 1f)), dt); var d = w[i] - w[i - 1]; if (d.magnitude > st * 1.35f) w[i] = w[i - 1] + d.normalized * st * 1.35f; w[i].y = Mathf.Min(w[i].y, at.y + floor); }
                    s.p[i] = new Vector2((w[i].x - at.x) * fwd, w[i].y - at.y);
                }
                set = true; s.Hit(hit); s.Draw(c);
            }
        }
        /// A thread with nothing on the end of it.
        class Tail { public LineRenderer l, core; public Vector2[] p; public Vector3[] w; public float seg, ph; public Vector2 pull; }

        readonly Puppet doll; readonly float G0; readonly int F0; readonly List<Vector2> past = new List<Vector2>(); readonly List<Tail> tails = new List<Tail>(); readonly List<GameObject> stage = new List<GameObject>(); readonly List<KeyValuePair<Transform, float>> ghosts = new List<KeyValuePair<Transform, float>>(); readonly List<Rip> rips = new List<Rip>(); readonly List<Stitch> seams = new List<Stitch>(); readonly List<Copy> copies = new List<Copy>(); readonly List<Shot> hooks = new List<Shot>(); readonly List<LineRenderer> lines = new List<LineRenderer>(); readonly List<Pin> pins = new List<Pin>();
        class Rip { public SpriteRenderer pic; public float t, life; } class Stitch { public SpriteRenderer pic; public float at, t; public bool pop; public Vector2 v; }
        SpriteRenderer night, slit, gash, sky, veil, skyA, skyB, hookPic, eye, tipA, tipB; LineRenderer tether, zip, trail, riftRim, riftCore; float dark, darkTo = .3f, tetherT, sinceEnd = 9, gashT, dim = .5f, lens = 1.15f, cutT = 6, veilA, veilTo, rush, rushTo, trailT; bool caught, harmless, planted; float skyT; Light2D lamp; Material yarn, soft; SortingGroup layer; Vector2 trailA, trailB;

        public Unraveller(Game g, Marker m) : base(g, m, new BossCfg { id = "unraveller", music = "boss_unraveller", w = 120, h = 240, air = true, glints = 500, staged = true, meet = 6.7f, introTime = 1.9f, stagger = 85, staggerWindow = 2.6f, staggerTime = 1.5f })
        {
            if (dead) return; noPhysics = true; G0 = groundY; F0 = FloorTy; rise = new int[room.w]; for (int Y = 0; Y < room.h; Y++) for (int X = 0; X < room.w; X++) if (room.g[X, Y] == '=') ledges.Add(new Vector2Int(X, Y)); SetC(cx, FloorCY); Jumped(); trigger = new Box(cx - 400, arena.y, 800, arena.h); doll = new Puppet(rig); doll.To("sleep"); doll.P = doll.T; doll.eye = 0; doll.solid = 0;
            yarn = Art.TexMat(N + "yarn"); if (yarn.mainTexture) yarn.mainTexture.wrapMode = TextureWrapMode.Repeat; soft = new Material(Art.Unlit) { mainTexture = Art.Tex(N + "soft") }; layer = rig?.root.GetComponent<SortingGroup>();
            SpriteRenderer Pic(string art, int order, bool lit = false, float rot = 0) { var r = Art.Put(g.actors, art, order, default, 1, rot, lit); stage.Add(r.gameObject); return r; }
            night = Pic(N + "dark", Art.Actor - 1); night.color = Color.clear; slit = Pic(N + "edge.glow", Art.Actor + 9, false, 90); gash = Pic(N + "gash", Art.Hero - 1, true); veil = Pic("fx/white", Art.Guide + 1); veil.color = Color.clear; hookPic = Pic("shot/unraveller_hook", Art.Actor + 7, true); eye = Pic(N + "slot.glow", Art.Actor + 13); tipA = Pic(N + "blade1", Art.Actor + 14, true); tipB = Pic(N + "blade2", Art.Actor + 13, true); slit.enabled = gash.enabled = veil.enabled = hookPic.enabled = eye.enabled = tipA.enabled = tipB.enabled = false;
            if (Art.Has(g.look.id + "/sky")) { sky = Pic(g.look.id + "/sky", Art.Sky + 1); sky.transform.localScale = Vector3.one * 1.95f; skyA = Pic(g.look.id + "/sky", Art.Guide + 2); skyB = Pic(g.look.id + "/sky", Art.Guide + 2); skyA.enabled = skyB.enabled = false; }   // the painted sky is only as wide as the usual frame
            lamp = Art.Lamp(g.actors, new Color(.86f, .72f, 1), 0, 13); stage.Add(lamp.gameObject); tether = Line(.1f, Art.Actor + 8, 10, Color.white); zip = Line(.1f, Art.Actor + 6, 2, Pale, null); zip.sharedMaterial = yarn; trail = Line(.1f, Art.Actor + 5, 5, Lilac, soft); trail.widthCurve = Lens; riftRim = Line(.1f, Art.Actor + 11, 5, Lilac, soft); riftCore = Line(.1f, Art.Actor + 12, 5, Ink); riftCore.sharedMaterial = Art.Unlit; riftRim.widthCurve = riftCore.widthCurve = Lens; tether.enabled = zip.enabled = trail.enabled = riftRim.enabled = riftCore.enabled = false;
            // the Void Thread runs through the eye of its face; the others are only passing
            Trail(16, 17, new Color(.05f, .02f, .09f), Art.Actor + 2, new Vector2(-1, -.35f), true); foreach (var (c, v) in new[] { (new Color(.85f, .54f, .78f), new Vector2(-.9f, .1f)), (new Color(.9f, .86f, .94f), new Vector2(-1, .3f)), (new Color(.42f, .28f, .6f), new Vector2(-.7f, .5f)) }) Trail(13, 15, c, Art.Actor, v, false);
        }
        static readonly AnimationCurve Lens = new AnimationCurve(new Keyframe(0, .05f), new Keyframe(.2f, .85f), new Keyframe(.5f, 1), new Keyframe(.8f, .85f), new Keyframe(1, .05f));
        LineRenderer Line(float w, int order, int pts, Color c, Material mat = null) { var l = Art.Thread(g.actors, w, order, c); if (mat) { l.sharedMaterial = mat; l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; } l.positionCount = pts; stage.Add(l.gameObject); return l; }
        void Trail(int n, float seg, Color c, int order, Vector2 pull, bool voids) { var t = new Tail { seg = seg, p = new Vector2[n], w = new Vector3[n], pull = pull, ph = Rand(0, 6), l = Line(voids ? .16f : .1f, order, n, voids ? Vio : c, voids ? soft : yarn) }; t.l.widthCurve = AnimationCurve.Linear(0, 1, 1, .25f); if (voids) { t.l.widthMultiplier = .3f; t.core = Line(.1f, order + 1, n, c, null); t.core.sharedMaterial = Art.Unlit; t.core.widthMultiplier = .085f; t.core.widthCurve = t.l.widthCurve; } for (int i = 0; i < n; i++) t.p[i] = new Vector2(cx - facing * i * seg * pull.x * -1, cy - 60); tails.Add(t); }
        public override void Gone() { foreach (var o in stage) if (o) Kit.Kill(o); Clear(); EndTear(); foreach (var s in drift) if (s.r) Kit.Kill(s.r.gameObject); drift.Clear(); foreach (var s in loose) if (s.r) Kit.Kill(s.r.gameObject); loose.Clear(); foreach (var i in isles) i.Kill(); isles.Clear(); if (strips != null) strips.Drop(); strips = null; if (!dead || mode == "dying") g.cam.focus = null; }
        void Clear() { foreach (var r in rips) if (r.pic) Kit.Kill(r.pic.gameObject); rips.Clear(); foreach (var s in seams) if (s.pic) Kit.Kill(s.pic.gameObject); seams.Clear(); foreach (var q in ghosts) if (q.Key) Kit.Kill(q.Key.gameObject); ghosts.Clear(); foreach (var l in lines) if (l) Kit.Kill(l.gameObject); lines.Clear(); foreach (var h in hooks) h.dead = true; hooks.Clear(); foreach (var p in pins) p.Away(); pins.Clear(); }

        // ================================================================= the ground, which it cuts about. `rise` is how many cells each column has been pushed up; at the end there are only five scraps
        readonly int[] rise; readonly List<Vector2Int> ledges = new List<Vector2Int>(); int ledgeAt, seamAt = -1, raised; bool voided, falling; readonly List<Isle> isles = new List<Isle>();
        class Isle { public int x0, n, no; public bool up = true; public float back; public LineRenderer a, b; public float L => x0 * 32; public float R => (x0 + n) * 32; public void Kill() { if (a) Kit.Kill(a.gameObject); if (b) Kit.Kill(b.gameObject); } }
        public float Gd(float X) => G0 - rise[Mathf.Clamp(Tile(X), 0, rise.Length - 1)] * 32; float G => Gd(cx);
        /// What is really under a point: ground, or a long way down.
        float Under(float X, float Y) { if (!voided) return Gd(X); foreach (var i in isles) if (i.up && X > i.L && X < i.R) return G0; return 99999; }
        /// Level stretches of floor between x0 and x1: left, right, height.
        IEnumerable<(float a, float b, float y)> Level(float x0, float x1) { float a = x0, y_ = Gd(x0 + 1); for (int t = Tile(x0) + 1; t * 32 < x1; t++) { float q = Gd(t * 32 + 1); if (q == y_) continue; yield return (a, t * 32, y_); a = t * 32; y_ = q; } yield return (a, x1, y_); }
        /// A band of height lo..hi above the floor, following its steps.
        List<Box> Band(float lo, float hi, float x0, float x1) { var l = new List<Box>(); foreach (var (a, b_, y_) in Level(Mathf.Min(x0, x1), Mathf.Max(x0, x1))) l.Add(new Box(a, y_ - hi, b_ - a, hi - lo)); return l; }
        void Raise(int x0, int x1, int r) { x0 = Mathf.Max(1, x0); x1 = Mathf.Min(room.w - 1, x1); for (int i = x0; i < x1; i++) rise[i] = r; if (r < 3) Carve(x0, F0 - 3, x1 - x0, 3 - r, ' '); if (r > 0) Carve(x0, F0 - r, x1 - x0, r, '#'); }
        void Ledges(bool on, int dx) { foreach (var p in ledges) Carve(p.x + ledgeAt, p.y, 1, 1, ' '); ledgeAt = dx; if (on) foreach (var p in ledges) Carve(p.x + dx, p.y, 1, 1, '='); }
        /// Never leaves Bead inside something.
        void Free_() { for (int i = 0; i < 16 && room.Blocked(bead.m.b.x, bead.m.b.y, bead.m.b.w, bead.m.b.h); i++) bead.m.b.y -= 8; }
        void SafeGround() { var s = bead.safe; if (!room.Blocked(s.x, s.y, 24, 23) && room.Blocked(s.x, s.y + 25, 24, 4)) return; float best = 1e9f; if (!voided) { bead.safe = new Vector2(s.x, Gd(s.x + 12) - 24); return; } foreach (var i in isles) if (i.up) { float X = Clamp(s.x, i.L + 60, i.R - 84), d = Abs(X - s.x); if (d < best) { best = d; bead.safe = new Vector2(X, G0 - 24); } } }
        void Scraps_()
        {
            voided = true; int W = room.w - 2 - 12, x_ = 1; for (int i = 0; i < 5; i++) { int n = W / (5 - i); W -= n; var s = new Isle { x0 = x_, n = n, no = i, a = Line(.08f, Art.Back + 2, 2, new Color(.8f, .66f, .92f)), b = Line(.08f, Art.Back + 2, 2, new Color(.8f, .66f, .92f)) }; s.a.sharedMaterial = s.b.sharedMaterial = yarn; isles.Add(s); Carve(x_, F0, n, 2, '#'); x_ += n + 3; }
            g.Add(new Below(this));
        }
        /// Its threads are cut, and down it goes; after a while it is hauled back up.
        void CutIsle(Isle s, float away) { if (!s.up) return; s.up = false; s.back = away; Carve(s.x0, F0, s.n, 2, ' '); Loose(s, false); Sfx("unravel", 1.1f); Shake(6, .3f); }
        void Loose(Isle s, bool rising) { var r = Art.Put(g.actors, N + (s.no % 2 == 0 ? "scrap1" : "scrap2"), Art.Fill + 1, U.W((s.L + s.R) / 2, G0 + (rising ? 420 : 0))); r.transform.localScale = new Vector3(s.n * 32 / 204f, 1, 1); loose.Add(new Drift { r = r, isle = s, v = rising ? -1 : 0 }); }
        class Drift { public SpriteRenderer r; public float v, t, k, x, spin; public Isle isle; } readonly List<Drift> loose = new List<Drift>(), drift = new List<Drift>();

        // ================================================================= where things are
        static T Pick<T>(T[] a) => a[Mathf.Min(a.Length - 1, (int)(Rnd() * a.Length))];
        float F => speedMul / 60; float FloorCY => G - h / 2 - 10; float L0 => arena.x; float L1 => arena.x + arena.w; float Mid => arena.x + arena.w / 2; void SetC(float X, float Y) { x = X - w / 2; y = Y - h / 2; } Vector2 Held(float X, float Y) { X = Clamp(X, L0 + 110, L1 - 110); return new Vector2(X, Clamp(Y, arena.y + h / 2, Gd(X) - h / 2 - 10)); } Box Room_ => new Box(arena.x, arena.y, arena.w, G0 - arena.y); const float Down = 99999;
        IEnumerator Glide(float X, float Y, float T, string e = "inout") { var c = Held(X, Y); yield return GlideTo(c.x - w / 2, c.y - h / 2, T, e); } IEnumerator Settle() { if (feet != 0) { feet = 0; surface = "floor"; } if (Abs(cy - FloorCY) > 4) yield return Glide(cx, Down, .3f); } float Front(float W, float off = 24) => facing > 0 ? cx + off : cx - off - W;
        /// Over something, turning to face Bead on the way.
        IEnumerator Hop(float X, float Y, float T, float up) { var c = Held(X, Y); float x0 = cx, y0 = cy; bool turned = false; for (float t = 0; ; t += F) { float k = Min(1, t / T), e = k < .5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); SetC(x0 + (c.x - x0) * e, y0 + (c.y - y0) * e - Sin(k * PI) * up); if (k > .55f && !turned) { turned = true; FacePlayer(); } if (k >= 1) break; yield return null; } }
        /// Draws back a little while it winds up.
        IEnumerator Cock(float T, float d, float up = 0) { float x0 = cx, y0 = cy; for (float t = 0; t < T; t += F) { float k = t / T, e = 1 - (1 - k) * (1 - k); SetC(Clamp(x0 - facing * d * e, L0 + 60, L1 - 60), y0 - up * e); yield return null; } }
        void Take(string p) { if (doll.stuck && p is not ("stuck" or "planted")) Free(); doll.To(p); } void Snap(string p) { Take(p); doll.P = Pose.Mix(doll.P, doll.T, .55f); doll.Snap(); Squash(1.1f, .94f); }
        /// A point of the puppet, wherever it stands: on the floor, a wall or the ceiling.
        Vector2 At(Vector2 q) { float a = body.localEulerAngles.z * Mathf.Deg2Rad, c = Cos(a), s = Sin(a), X = facing * q.x, Y = q.y + h / 2; return new Vector2(cx + X * c + Y * s, cy - X * s + Y * c); } Vector2 HandB => At(doll.HandB);
        void Plant(float X, string p) { doll.plantX = X; doll.stuck = planted = true; doll.To(p); gashT = 1; gash.transform.position = U.W(cx + facing * X, G - 1); fx.Bits(cx + facing * X, G - 6, 12, Vio, 300, -1.57f, 1.6f); } void Free() { doll.stuck = planted = false; }
        static Vector2 RayEnd(Vector2 p, float a, Box A) { float dx = Mathf.Cos(a), dy = Mathf.Sin(a), t = 1e5f; if (Mathf.Abs(dx) > 1e-6f) t = Mathf.Min(t, ((dx > 0 ? A.x + A.w : A.x) - p.x) / dx); if (Mathf.Abs(dy) > 1e-6f) t = Mathf.Min(t, ((dy > 0 ? A.y + A.h : A.y) - p.y) / dy); return p + new Vector2(dx, dy) * Mathf.Max(0, t); }
        Cut Slice(Vector2 a, Vector2 b_, float warn, float live = .22f, float W = 14, string sfx = "slash") => (Cut)g.Add(new Cut(this, a, b_, warn, live, W, sfx)); Cut Through(Vector2 p, float a, float warn, float W) => Slice(RayEnd(p, a + PI, Room_), RayEnd(p, a, Room_), warn, .22f, W);
        /// Two bright slits crossing where the blades met.
        void Snipped(float X, float Y, float W, float H, float ang) { Sfx("slash", 1.2f); Shake(4, .15f); float L = Max(W, H); foreach (float d in new[] { .13f, -.13f }) { float a = facing > 0 ? ang + d : PI - ang - d; var v = new Vector2(Cos(a), Sin(a)) * L * .56f; var m = new Vector2(X + W / 2, Y + H / 2); g.Add(new Cut(this, m - v, m + v)); } { var v = new Vector2(Cos(facing > 0 ? ang : PI - ang), Sin(facing > 0 ? ang : PI - ang)) * L * .5f; var m = new Vector2(X + W / 2, Y + H / 2); g.Add(new Frayed(this, m - v, m + v)); } fx.Bits(X + W / 2, Y + H / 2, 8, Pale, 260); fx.Spark(X + W / 2 + facing * W * .3f, Y + H / 2, 8, Pale, 320); }

        protected override Box BodyBox() { float d = doll?.P.dip ?? 0; return new Box(cx - 36, y - 24 + d, 72, h - 4 - d); }
        Box Round(Vector2 q, float W, float H) { q = At(q); return new Box(q.x - W / 2, q.y - H / 2, W, H); }
        IEnumerable<Box> Core() { yield return Round(doll.Head, 46, 62); for (int i = 1; i < 9; i += 2) yield return Round(doll.back[i], 46, 44); }
        protected override IEnumerable<Box> Shape()
        {
            if (doll == null || rig == null) { yield return BodyBox(); yield break; } foreach (var q in Core()) yield return q; for (int i = 1; i < 4; i++) yield return Round(Vector2.Lerp(doll.Hem, new Vector2(doll.Hem.x, -10), i / 3f), 56, 48);
            yield return Round((doll.Shoulder + doll.Elbow) / 2, 30, 34); yield return Round(doll.Elbow, 28, 28); yield return Round((doll.Elbow + doll.HandF) / 2, 26, 26); if (planted || stunned || doll.pose == "limp") yield return Round(doll.HandF, 44, 40);
        }
        /// Brushing against it is nothing; it is made of loose ends. The blades are what hurt.
        public override IEnumerable<Box> HitBoxes() { foreach (var q in hits) yield return q; }

        // ================================================================= life
        public override void Step(float dt)
        {
            base.Step(dt); if (dead) return; float k = U.Damp(8, dt); if (stunned && doll.pose != "limp") { Free(); doll.To("limp"); } doll.Step(dt, mode == "dormant" ? 4 : 15); doll.gap = surface != "floor" || feet != 0 ? 10 : falling ? 400 : Mathf.Max(0, Min(Under(cx, y + h), G + 260) - (y + h)); doll.brk += ((phase > 1 ? 1 : 0) - doll.brk) * U.Damp(3, dt); dark += ((mode is "fight" or "intro" ? darkTo : 0) - dark) * Min(1, dt * 1.6f); gashT = planted ? 1 : Max(0, gashT - dt * 1.8f); if (mode != "dormant") { dim = Mathf.MoveTowards(dim, 1, dt * 1.1f); }
            doll.lookX += (Clamp((bead.cx - cx) * facing / 200, -1, 1) - doll.lookX) * k; doll.lookY += (Clamp((bead.cy - (cy - 130)) / 260, -.6f, 1) - doll.lookY) * k; float want = mode == "dormant" || mode == "intro" && !Revealed ? 0 : stunned || mode == "dying" ? .25f : 1; doll.eye += (want - doll.eye) * U.Damp(want > .5f ? 7 : 4, dt); if (tetherT > 0) tetherT -= dt; cutT -= dt; trailT -= dt;
            for (int i = rips.Count - 1; i >= 0; i--) { var r = rips[i]; if ((r.t += dt) > r.life + .3f) { Kit.Kill(r.pic.gameObject); rips.RemoveAt(i); } } for (int i = seams.Count - 1; i >= 0; i--) { var s = seams[i]; s.t += dt; if (s.pop) { s.at -= dt; s.v.y += 900 * dt; s.pic.transform.position += new Vector3(s.v.x, -s.v.y, 0) * dt / 32; s.pic.transform.Rotate(0, 0, s.v.x * dt * 3); if (s.at < 0) { Kit.Kill(s.pic.gameObject); seams.RemoveAt(i); } } }
            for (int i = ghosts.Count - 1; i >= 0; i--) { var q = ghosts[i]; float l = q.Value - dt; if (l <= 0) { Kit.Kill(q.Key.gameObject); ghosts.RemoveAt(i); } else { ghosts[i] = new KeyValuePair<Transform, float>(q.Key, l); foreach (var r in q.Key.GetComponentsInChildren<SpriteRenderer>()) r.color = new Color(.85f, .65f, 1, .55f * Min(1, l * 2.5f)); } }
            if (mode == "fight") { past.Add(new Vector2(cx, cy)); if (past.Count > 420) past.RemoveAt(0); if (Rnd() < .06f + phase * .05f) fx.Fluff(cx + Rand(-50, 50), y + h - 30, 1, Rnd() < .6f ? Vio : Pale, 90, -1.57f, 1, .16f, 1); }
            if (mode is "fight" or "dying") { foreach (var s in isles) if (!s.up && s.back > 0 && (s.back -= dt) <= 0) Loose(s, true); if (!falling) SafeGround(); else Hold(dt); }
            if (mode == "dying") { doll.dying = Mathf.Clamp01(dieT / 1.5f); float X = cx; if (voided) { Isle n = null; foreach (var s in isles) if (s.up && (n == null || Abs(cx - (s.L + s.R) / 2) < Abs(cx - (n.L + n.R) / 2))) n = s; if (n != null) X += Clamp(Clamp(cx, n.L + 80, n.R - 80) - cx, -500 * dt, 500 * dt); } SetC(X, Min(cy + 420 * dt, G - h / 2)); if (Rnd() < .5f) fx.Bits(cx + Rand(-70, 70), G - Rand(10, 120), 1, Pick(new[] { Vio, Pale, Palette.Bone }), 240, -1.57f, .8f, .2f, 1.2f); g.cam.focus = new Vector2(cx, G - 170); g.cam.focusZoom = .85f; }
            if (mode is "intro" or "fight") Frame(dt);
        }
        /// Close while it is close, and a long step back when it is up among the threads.
        void Frame(float dt)
        {
            if (eyeOn is Vector2 e_) { g.cam.focus = e_; g.cam.focusZoom = lens = .95f; return; } float want = strips != null ? 1.5f : falling ? 1.36f : mode == "intro" ? 1.12f : Max(Abs(bead.cy - cy) > 250 ? 1.42f : 1.2f, Clamp(Abs(bead.cx - cx) / 640, 0, 1.4f)); lens += (want - lens) * Min(1, dt * 1.7f); float z = lens / 1.15f, hw = 32 * (g.cam.HalfW - 3.2f), bx = bead.cx; g.cam.focus = new Vector2(Clamp((bx + cx) / 2, bx - hw, bx + hw), falling ? arena.y + arena.h * .5f : Clamp(Min(G0 - 214 * z, (cy - 150 + bead.cy) / 2), bead.cy - 262 * z, bead.cy + 180 * z)); g.cam.focus = new Vector2(g.cam.focus.Value.x, Max(g.cam.focus.Value.y, G0 + 74 - 32 * g.cam.HalfH)); g.cam.focusZoom = lens;
        }

        // ================================================================= the entrance: a slit in the air with an eye in it. It is cut longer, and longer, and then the picture is pulled open
        float rift, riftY, tip, tipOpen, nextTick = 1.5f; int beat;
        protected override void Idle(float dt) { FacePlayer(); rift = 130 + 14 * Sin(anim * 1.3f); riftY = G - 250; if ((nextTick -= dt) < 0) { nextTick = Rand(2.2f, 3.6f); if (Abs(bead.cx - cx) < 900) { Sfx("slash", .28f, .7f); fx.Bits(cx, riftY + Rand(-40, 40), 3, Pick(new[] { Vio, Pale }), 90, 1.57f, 1); } } }
        protected override void OnStart() { FacePlayer(); if (Met) Sfx("rustle"); beat = 0; }
        protected override void IntroUpdate(float dt, float t)
        {
            if (Met) { rift = Max(0, 560 * Min(1, t * 5) - Max(0, t - .5f) * 1600); riftY = G - 210; doll.solid = Mathf.Clamp01((t - .2f) / .25f); if (beat == 0 && t > .35f) { beat = 1; Take("raise"); Shake(5); } if (beat == 1 && t > 1) { beat = 2; Snap("high"); Sfx("slash", 1.3f); g.cam.Punch(1); fx.Ring(cx, cy - 60, 20, 420, .9f, Vio); } if (t > 1.5f && doll.pose == "high") Take("rest"); return; }
            float[] at = { 1.05f, 1.75f, 2.35f }; float[] len = { 130, 300, 520, 900 }; riftY = Lerp(G - 250, (arena.y + G) / 2, Mathf.Min(beat, 3) / 3f); if (beat < 4) rift += (len[beat] - rift) * U.Damp(16, dt);
            if (beat < 3) { float to = at[beat]; tip = Mathf.Clamp01((t - to + .5f) * 5); tipOpen = t > to - .06f ? 0 : Mathf.Clamp01((t - to + .42f) * 4); if (t >= to) { beat++; tipOpen = 0; Sfx("slash", .9f + beat * .15f, .75f + beat * .1f); Shake(2 + beat * 2, .15f); fx.Bits(cx, riftY + rift / 2, 10, Pale, 240); } } else if (beat == 3) { tip = Max(0, 1 - (t - 2.4f) * 6); if (t > 3) { beat = 4; Part(); } }
            else if (tear != null) { float k = tear.t / tear.T; if (beat == 4 && k > .3f) { beat = 5; Reveal(); Take("raise"); g.cam.Punch(1); } if (beat == 5 && k > .72f) { beat = 6; Snap("high"); } }
            else if (beat < 7) { beat = 7; if (layer) layer.sortingOrder = Art.Actor + 1; Shake(10, .5f); Sfx("slam", 1.3f); fx.Ring(cx, cy - 60, 20, 460, .9f, Vio); fx.Bits(cx, cy, 24, Pale, 480); Take("rest"); }
        }
        /// The room is pulled apart like a curtain, and there it stands behind it.
        void Part()
        {
            Sfx("unravel", 1.2f, .7f); Sfx("rustle", 1.2f, .7f); rift = 0; doll.solid = 1; doll.To("limp"); doll.P = doll.T; Tear_(new Vector2(cx, arena.y - 400), new Vector2(cx, G0 + 400), 3.1f, false, k => { float o = k < .3f ? Mathf.SmoothStep(0, 1, k / .3f) : k < .84f ? 1 + .05f * Mathf.Sin(k * 26) : 1 - Mathf.Pow((k - .84f) / .16f, 3); return (new Vector2(-o * 6.2f, 0), new Vector2(o * 6.2f, 0)); }, null); if (layer) layer.sortingOrder = 89;
        }

        // ================================================================= cutting the picture. What the camera sees is held still, cut along a line, and the two pieces moved
        class Tear { public RenderTexture rt; public Material mat; public Transform root; public Transform[] half = new Transform[2]; public Mesh[] mesh = new Mesh[2]; public LineRenderer[] edge = new LineRenderer[2], thread; public Vector2 a, b; public float size, t, T; public bool still; public Func<float, (Vector2, Vector2)> pose; public Action done; public float[] snap; } Tear tear;
        void Tear_(Vector2 pa, Vector2 pb, float T, bool still, Func<float, (Vector2, Vector2)> pose, Action done)
        {
            EndTear(); var c = g.cam.cam; float hh = c.orthographicSize, hw = hh * c.aspect; var q = new Tear { size = hh, T = T, still = still, pose = pose, done = done }; int H = 1080, W = Mathf.RoundToInt(H * c.aspect); q.rt = new RenderTexture(W, H, 24, RenderTextureFormat.DefaultHDR); var data = c.GetComponent<UniversalAdditionalCameraData>(); bool pp = data && data.renderPostProcessing; var was = c.targetTexture; var turned = c.transform.localRotation; c.transform.localRotation = Quaternion.identity; if (data) data.renderPostProcessing = false; c.targetTexture = q.rt; c.Render(); c.targetTexture = was; if (data) data.renderPostProcessing = pp; c.transform.localRotation = turned;
            q.mat = new Material(Art.Unlit) { mainTexture = q.rt }; q.root = Kit.Node("tear", g.actors); var o = (Vector2)c.transform.position; q.a = (Vector2)U.W(pa.x, pa.y) - o; q.b = (Vector2)U.W(pb.x, pb.y) - o; var n = new Vector2(-(q.b - q.a).y, (q.b - q.a).x).normalized; var rect = new[] { new Vector2(-hw, -hh), new Vector2(hw, -hh), new Vector2(hw, hh), new Vector2(-hw, hh) };
            var back = Art.Put(q.root, "fx/white", 88, default, 1, 0, false); back.color = Ink; back.transform.localScale = new Vector3(hw * 2.6f, hh * 2.6f, 1); if (!still) for (int i = 0; i < 14; i++) { var l = Art.Put(q.root, "fx/white", 88, new Vector2(q.a.x + Rand(-6.5f, 6.5f), Rand(1, 6)), 1, 0, false); l.transform.localScale = new Vector3(Rand(.02f, .05f), Rand(8, 18), 1); l.color = Pick(new[] { Vio, Pale, new Color(.81f, .38f, .7f) }).A(Rand(.15f, .5f)); }
            for (int i = 0; i < 2; i++)
            {   // half 0 lies to the right of a->b, half 1 to the left of it
                float s = i == 0 ? -1 : 1; var poly = new List<Vector2>(); for (int k = 0; k < 4; k++) { var u = rect[k]; var v = rect[(k + 1) % 4]; float du = Vector2.Dot(u - q.a, n) * s, dv = Vector2.Dot(v - q.a, n) * s; if (du >= 0) poly.Add(u); if (du * dv < 0) poly.Add(Vector2.Lerp(u, v, du / (du - dv))); }
                q.half[i] = Kit.Node("half", q.root); var m = q.mesh[i] = new Mesh(); int N_ = poly.Count; if (N_ > 2) { var vs = new Vector3[N_]; var uv = new Vector2[N_]; var cl = new Color[N_]; var tr_ = new int[(N_ - 2) * 6]; for (int k = 0; k < N_; k++) { vs[k] = poly[k]; uv[k] = new Vector2(poly[k].x / hw * .5f + .5f, poly[k].y / hh * .5f + .5f); cl[k] = Color.white; } for (int k = 0; k < N_ - 2; k++) { int z = k * 6; tr_[z] = 0; tr_[z + 1] = k + 1; tr_[z + 2] = k + 2; tr_[z + 3] = 0; tr_[z + 4] = k + 2; tr_[z + 5] = k + 1; } m.vertices = vs; m.uv = uv; m.colors = cl; m.triangles = tr_; m.RecalculateBounds(); }
                Art.Mesh(q.half[i], m, q.mat, 90, "picture"); var e = q.edge[i] = Art.Thread(q.half[i], .09f, 92, Lilac); e.useWorldSpace = false; e.sharedMaterial = Art.Unlit; e.widthMultiplier = .1f; int M = 90; e.positionCount = M; for (int k = 0; k < M; k++) { var p = Vector2.Lerp(q.a, q.b, k / (M - 1f)); e.SetPosition(k, p + n * s * (k % 2 == 0 ? .02f : .2f)); }
            }
            int nt = 9; q.thread = new LineRenderer[nt]; q.snap = new float[nt]; for (int i = 0; i < nt; i++) { q.thread[i] = Art.Thread(q.root, .055f, 91, Pick(new[] { Pale, new Color(.81f, .38f, .7f), new Color(.6f, .45f, .85f) })); q.thread[i].sharedMaterial = yarn; q.thread[i].useWorldSpace = false; q.thread[i].positionCount = 8; q.snap[i] = Rand(1.2f, 9); } tear = q; Tearing(0);
        }
        void Tearing(float dt)
        {
            var q = tear; if (q == null) return; if (q.still) g.HitStop(.05f); q.t += dt; float k = Mathf.Clamp01(q.t / q.T); if (q.t >= q.T) { var d = q.done; EndTear(); d?.Invoke(); return; } var c = g.cam.cam; q.root.position = new Vector3(c.transform.position.x, c.transform.position.y, 0); q.root.rotation = c.transform.rotation; q.root.localScale = Vector3.one * (c.orthographicSize / q.size); var (u, v) = q.pose(k); q.half[0].localPosition = u; q.half[1].localPosition = v; var ab = q.b - q.a;
            for (int i = 0; i < q.thread.Length; i++) { var l = q.thread[i]; var p = q.a + ab * (.33f + .34f * (i + .5f) / q.thread.Length); var A = p + u; var B = p + ab * .012f * Mathf.Sin(i * 2.7f) + v; float far = (A - B).magnitude; if (far > q.snap[i]) q.snap[i] = -1; l.enabled = far > .05f; if (q.snap[i] < 0) { B = A + (B - A).normalized * Mathf.Min(.9f, far * .3f) + new Vector2(0, -.3f); } for (int j = 0; j < 8; j++) { float w_ = j / 7f; l.SetPosition(j, (Vector3)Vector2.Lerp(A, B, w_) + new Vector3(0, -Mathf.Sin(w_ * PI) * .5f + .05f * Mathf.Sin(age * 30 + j + i), 0)); } }
        }
        void EndTear() { if (tear == null) return; Kit.Kill(tear.root.gameObject); foreach (var m in tear.mesh) UnityEngine.Object.Destroy(m); UnityEngine.Object.Destroy(tear.mat); tear.rt.Release(); UnityEngine.Object.Destroy(tear.rt); tear = null; }

        protected override void OnInterrupt() { if (strips != null) strips.Drop(); strips = null; Fore(false); eyeOn = null; if (falling && mode == "fight") Land(); doll.solid = 1; feetRate = 9; caught = false; tetherT = 0; groundY = G0; if (mode == "fight") hittable = true; harmless = noStagger = false; Free(); doll.plucks = false; doll.To("rest"); zip.enabled = hookPic.enabled = false; Clear(); }
        protected override void OnRecover() => Take("rest");
        protected override void OnDeath() { OnInterrupt(); EndTear(); if (falling) Land(); rushTo = .03f; hittable = false; doll.To("limp"); foreach (var c in copies) c.Vanish(); foreach (var e in g.ents) if (e is Cut c) c.End(); darkTo = 0; }

        // ================================================================= choosing
        protected override IEnumerable<Attack> Attacks()
        {
            float d = DistX(); copies.RemoveAll(c => c.dead); bool late = phase > 2; yield return new Attack("snip", Snip, d < 380 ? 2.6f : 1.4f); yield return new Attack("climb", Climb, 2.3f); yield return new Attack("doors", Doors, 2.2f); yield return new Attack("zip", Zip, 2.2f, () => LastAttack != null);
            yield return new Attack("sever", Sever, 1.5f, () => LastAttack != null && phase < 3); yield return new Attack("unpick", Unpick, 1.5f, () => phase < 3); yield return new Attack("unpicked", Unpicked, phase > 1 ? 2.8f : 2.2f, () => LastAttack != null && phase < 3 && !voided && !falling); yield return new Attack("cut", () => CutPicture(), 6, () => phase == 2 && cutT <= 0);
            yield return new Attack("unthread", Unthread, 1.3f, () => phase > 1); yield return new Attack("copies", Copies, 1.4f, () => phase > 1 && copies.Count == 0); yield return new Attack("rewind", Rewind, 1.4f, () => phase > 1 && past.Count > 240); yield return new Attack("scraps", Scraps, 2.8f, () => late && voided); yield return new Attack("end", EndOfThreads, 2.4f, () => late && voided && sinceEnd > 4);
        }
        /// Away through one slit and out of another, on whichever surface. `then` runs while it is nowhere.
        IEnumerator Blink(float X, float Y, float stand = 0, float gone = .12f, Action then = null)
        {
            Sfx("phase"); fx.Bits(cx, cy, 12, Pale, 260); hittable = false; Free(); if (doll.solid > .5f && !falling) Needles(phase > 1 ? 2 : 1); for (float t = 0; t < .15f; t += F) { doll.solid = 1 - t / .15f; yield return null; } doll.solid = 0; var c = stand != 0 ? new Vector2(Clamp(X, L0 + 110, L1 - 110), Y) : Held(X, Y); SetC(c.x, c.y); Jumped(); surface = stand == 180 ? "ceil" : "floor"; feet = stand; feetRate = 80; FacePlayer(); if (stand == 180) facing = -facing; foreach (var q in tails) for (int i = 0; i < q.p.Length; i++) q.p[i] = c + new Vector2(0, -60 + i * 3);
            then?.Invoke(); yield return gone; fx.Ring(cx, cy, 90, 12, .3f, Vio); for (float t = 0; t < .15f; t += F) { doll.solid = t / .15f; yield return null; } doll.solid = 1; feetRate = 9; hittable = true;
        }
        /// Where it stood, loose needles hang a moment and then go for Bead.
        void Needles(int n) { int have = 0; foreach (var e in g.ents) if (e is Shot q && !q.dead && q.harmful) have++; for (int i = 0; i < n && have + i < 5; i++) { float a = Atan2(bead.cy - cy, bead.cx - cx) + (n > 1 ? (i * 2 - 1) * .7f : Rand(-.5f, .5f)); Fire(cx, cy - 30, Cos(a) * 110, Sin(a) * 110, new Opt { art = "shot/unraveller_end", tint = Vio, r = 9, life = 2.7f, accel = 1.05f, homing = 1.1f, ignoreWalls = true, parry = true }); } }
        /// Caught in the floor, or coming apart: it stands open.
        IEnumerator Open(float T, string p = "stuck") { yield return Settle(); if (p == "stuck" && Under(cx + facing * 236, 0) < 9999) Plant(236, p); else Take(p == "stuck" ? "limp" : p); yield return T; Take("rest"); }

        // ----------------------------------------------------------------- low; over Bead's head and high from the other side; then the one it holds back
        IEnumerator Snip()
        {
            sinceEnd++; yield return Settle(); FacePlayer(); if (DistX() > 310 || DistX() < 140) { yield return Glide(bead.cx - DirTo() * 215, Down, .34f, "out"); FacePlayer(); }
            Take("lowWind"); tele = .44f; Sfx("rustle"); float X = Front(380), g_ = G; Warn(X, g_ - 60, 380, 60, .44f); yield return Cock(.44f, 34); Snap("low"); Zone(X, g_ - 60, 380, 60, .14f); Snipped(X, g_ - 60, 380, 60, 0); yield return Lunge(facing, 110, .2f);
            for (int r = 0; r < (phase > 2 ? 2 : 1); r++) { int s = facing; float tx = bead.cx + s * 225; if (tx < L0 + 110 || tx > L1 - 110) tx = bead.cx - s * 225; int f = bead.cx < tx ? -1 : 1; float gy = Gd(tx), T = phase > 2 ? .46f : .52f; X = f > 0 ? tx + 24 : tx - 374; Warn(X, gy - 300, 350, 226, T); tele = T; Take("highWind"); Sfx("rustle", .8f, 1.2f); yield return Hop(tx, Down, T - .14f, 120); facing = f; yield return .14f; Snap("high"); Zone(X, gy - 300, 350, 226, .12f); Snipped(X, gy - 290, 350, 180, -.18f); yield return Lunge(facing, 70, .16f); }
            yield return .16f; FacePlayer(); Take("overhead"); tele = .8f; Sfx("charge"); float hold = phase > 2 ? .6f : .7f; X = Front(350, 0); g_ = G; Warn(X, g_ - 300, 350, 300, hold); yield return Cock(hold, 26, 80); { float y0 = cy; Snap("chop"); for (float t = 0; t < .07f; t += F) { SetC(cx, y0 + (FloorCY - y0) * t / .07f); yield return null; } SetC(cx, FloorCY); } Sfx("slam"); Shake(8); Zone(X, g_ - 300, 350, 300, .14f); Snipped(X, g_ - 260, 350, 260, .85f); fx.Bits(cx + facing * 300, G - 6, 12, Pale, 300, -1.57f, 1.2f); if (phase > 1 && !voided) Shockwave(cx + facing * 340, facing, 620, 32, new Opt { color = "#e0b0ff", life = 1.1f }); yield return .1f;
            if (phase > 2 && Rnd() < .6f) { yield return .15f; Chain("doors"); yield break; } yield return Open(phase > 1 ? .7f : .85f);
        }

        // ----------------------------------------------------------------- away from Bead, up the wall and across the ceiling, cutting down what hangs there; then itself
        IEnumerator Climb()
        {
            sinceEnd++; yield return Settle(); int d = bead.cx < cx ? 1 : -1; if (d > 0 && L1 - cx < 200) d = -1; else if (d < 0 && cx - L0 < 200) d = 1; string side = d > 0 ? "right" : "left"; float ceil = arena.y, S = phase > 1 ? 116 : 136, v = (phase > 2 ? 960 : 860), at0 = L0 + 90 + (((bead.cx - L0 - 90) % S) + S) % S;
            for (float X = at0; X < L1 - 60; X += S) { var p = new Pin(this, X, ceil + Rand(70, 130)); pins.Add(p); g.Add(p); } Sfx("rustle", 1.2f, .8f); Take("trail"); feetRate = 13; groundY = Gd(d > 0 ? L1 - 40 : L0 + 40); yield return Crawl(side, (groundY - ceil) * .5f, 900, ceil); Sfx("slash", .7f, .8f); groundY = G0; yield return Crawl("ceil", d > 0 ? L1 - 150 : L0 + 150, 900, ceil);
            facing = d; Take("ceil"); float x0 = cx; trailA = new Vector2(cx, ceil + 6); int sn = 0; bool over = false; while (true)
            {
                x -= d * v * F; trailB = new Vector2(cx - d * 60, ceil + 6); trailT = .7f; foreach (var p in pins) { if (!p.Hanging) continue; float gap = (cx - d * 170 - p.cx) * d, gy = Min(Under(p.cx, 0), room.PxH); if (!over && !p.told && gap < v * .5f && gap > 0) { p.told = true; Warn(p.cx - 15, p.Hang, 30, gy - p.Hang, gap / v + Sqrt2(gy - p.Hang - 112)); } if (p.told && gap <= 0) { p.Cut(); doll.Snap(); if (sn++ % 2 == 0) Shake(2, .1f); } }
                if (!over && Abs(cx - x0) > arena.w * .3f && (cx - d * 170 - bead.cx) * d < 180) over = true; if (over && !pins.Exists(p => p.told && p.Hanging) || cx < L0 + 130 && d > 0 || cx > L1 - 130 && d < 0) break; yield return null;
            }
            foreach (var p in pins) if (!p.told) p.Away(); else p.Cut(); pins.Clear(); yield return Let(phase > 2 ? .52f : .62f);
        }
        /// How long a cut needle takes to come down.
        static float Sqrt2(float d) => (Mathf.Sqrt(240 * 240 + 2 * 2600 * Mathf.Max(1, d)) - 240) / 2600;
        /// Lets go of the ceiling and comes down on Bead, shears first.
        IEnumerator Let(float T) { feet = 0; surface = "floor"; feetRate = 14; yield return Plunge(T, true, Gd(bead.cx) - 334 - h / 2 + 120); feetRate = 9; }

        // ----------------------------------------------------------------- doors of its own: from behind, from above hanging by its feet, and once more after you have stopped counting
        IEnumerator Doors()
        {
            sinceEnd++; string plan = phase == 1 ? Pick(new[] { "sa.s", "as.s", "ss.a" }) : phase == 2 ? Pick(new[] { "sas.a", "ass.s", "saa.s" }) : Pick(new[] { "asas.d", "sasa.d", "ssaa.d" }); int side = -(bead.m.facing != 0 ? bead.m.facing : 1); float wind = phase > 2 ? .15f : phase > 1 ? .19f : .24f; float hush = .12f; foreach (char c in plan)
            {
                if (c == '.') { hush = .5f; continue; } if (c == 'd') { yield return Blink(bead.cx, Gd(bead.cx) - 366, 0, hush); yield return Plunge(.5f, false); yield break; }
                if (c == 's')
                {
                    side = -side; float X = bead.cx + side * 205; if (X < L0 + 70 || X > L1 - 70) { side = -side; X = bead.cx + side * 205; } bool low = bead.cy > Gd(bead.cx) - 90; float cY = low ? Down : bead.cy + 35, bx = 0, by = 0, H = low ? 60 : 96; yield return Blink(X, cY, 0, hush, () => { FacePlayer(); bx = Front(330); by = low ? G - 60 : y + h - 203; Warn(bx, by, 330, H, .3f + wind); Take(low ? "lowWind" : "midWind"); tele = .5f; }); Sfx("charge", .7f, 1.3f); yield return Cock(wind, 20); Snap(low ? "low" : "mid"); Zone(bx, by, 330, H, .14f); Snipped(bx, by, 330, H, 0); if (phase > 1) Loose_(cx + facing * 120, low ? G - 24 : by + 48, facing, low); yield return Lunge(facing, 60, .14f);
                }
                else
                {
                    float X = Clamp(bead.cx, L0 + 110, L1 - 110), gy = Gd(X), cY = Max(arena.y + h / 2, Min(gy - 400, bead.cy - 330)); yield return Blink(X, cY, 180, hush, () => { facing = X < Mid ? 1 : -1; SetC(X + facing * 97, cY); Jumped(); Warn(X - 65, cY + 90, 130, gy - cY - 90, .3f + wind); Take("ripWind"); tele = .5f; }); Sfx("charge", .7f, 1.1f); yield return wind; Snap("rip"); Zone(X - 65, cY + 90, 130, gy - cY - 90, .14f); Snipped(X - 65, cY + 90, 130, gy - cY - 90, 1.57f); yield return .16f;
                }
                hush = .12f;
            }
            if (phase > 1 && Rnd() < .4f) { Chain("zip"); yield break; } yield return .1f; yield return Settle(); FacePlayer(); yield return Open(phase > 1 ? .8f : .95f);
        }

        /// The cut goes on without it: along the floor, or through the air at Bead's height.
        void Loose_(float X, float Y, int d, bool low) { if (low && !voided) Shockwave(X, d, 560, 30, new Opt { color = "#e0b0ff", life = 1 }); else Fire(X, Y, d * 480, 0, new Opt { art = "shot/unraveller_end", tint = Vio, r = 10, life = 1.6f, ignoreWalls = true, parry = true }); }

        // ----------------------------------------------------------------- a hook in the far wall, the thread pulled tight, and it goes along it like a shuttle. Low: jump. High: stay down
        IEnumerator Zip()
        {
            sinceEnd++; int side = cx < Mid ? -1 : 1, n = phase + 1; yield return Settle(); float hx = side < 0 ? L0 + 115 : L1 - 115; facing = side; Take("trail"); yield return Glide(hx, Down, .16f + Abs(hx - cx) / 1500, "inout"); facing = -side; bool low = Rnd() < .65f; Vector2 far = default;
            for (int i = 0; i < n; i++, low = !low)
            {
                float wind = (i == 0 ? .66f : i == n - 1 ? .72f : .46f) * (phase > 2 ? .9f : 1), x0 = cx + facing * 40, x1 = facing > 0 ? L1 : L0; bool perched = bead.cy < G0 - 300; List<Box> bx; if (perched) bx = new List<Box> { new Box(Min(x0, x1), bead.cy - 50, Abs(x1 - x0), 96) }; else bx = low ? Band(0, 62, x0, x1) : Band(82, 226, x0, x1); foreach (var q in bx) Warn(q.x, q.y, q.w, q.h, wind); float yy = perched ? bead.cy : low ? 34 : 150; far = new Vector2(x1, perched ? yy : Gd(x1 - facing * 8) - yy);
                Take("throw"); Sfx("throw"); if (perched) yield return Glide(cx, bead.cy + 62, .2f); Take(low && !perched ? "lowWind" : "midWind"); tele = wind; zip.enabled = hookPic.enabled = true; hookPic.transform.position = U.W(far.x, far.y); hookPic.flipX = facing < 0; Sfx("hook", .8f); for (float t = perched ? .2f : 0; t < wind; t += F) { zip.SetPosition(0, U.W(HandB.x, HandB.y)); zip.SetPosition(1, U.W(far.x, far.y)); x += Sin(t * 70) * .8f; yield return null; }
                Snap(low && !perched ? "runLow" : "runHigh"); Sfx("dash", 1.2f); Sfx("slash"); float v = phase > 2 ? 1700 : 1480, goal = facing > 0 ? L1 - 115 : L0 + 115, yT = cy, step = 0; while ((goal - cx) * facing > 0) { x += facing * v * F; if (!perched) { yT = FloorCY - (low ? 0 : 12); y += (yT - h / 2 - y) * .35f; } float X = Front(215, 45); hits.Add(perched ? new Box(X, yy - 50, 215, 96) : low ? new Box(X, G - 62, 215, 62) : new Box(X, G - 226, 215, 144)); zip.SetPosition(0, U.W(HandB.x, HandB.y)); if ((step += v * F) > 130) { step = 0; doll.Snap(); fx.Spark(cx + facing * 220, perched ? yy : G - yy, 5, Pale, 300); Sfx("tick", .8f, 1.3f); } if (Rnd() < .5f) fx.Bits(cx, perched ? cy : G - 8, 1, Vio, 200, -1.57f, 1.4f); yield return null; }
                zip.enabled = hookPic.enabled = false; Sfx("slam", .8f); Shake(6, .2f); Squash(.8f, 1.15f); fx.Bits(far.x, far.y, 10, Pale, 300); facing = -facing; for (int q = phase > 1 ? -1 : 0; q <= (phase > 1 ? 1 : 0); q++) FireAt(cx + facing * 30, cy - 40, 340, new Opt { art = "shot/unraveller_end", tint = Vio, r = 9, life = 3, ignoreWalls = true, parry = true, offset = q * .32f }); Take("trail"); yield return .12f;
            }
            yield return Open(.85f);
        }

        // ----------------------------------------------------------------- the seams of the room pop, stitch by stitch, while it flies over drawing the thread out
        IEnumerator Unpick()
        {
            sinceEnd++; yield return Settle(); if (DistX() < 260) yield return Glide(cx - DirTo() * 220, Down, .4f, "out"); FacePlayer(); Take("needle"); doll.plucks = true; tele = .6f; Sfx("rustle"); const float SEG = 64, span = 1024; float speed = 820, px_ = bead.cx, c = Clamp(px_, L0 + span / 2, L1 - span / 2), A = c - span / 2, B = c + span / 2; int away = facing;
            float low = .9f, gap = .75f, dLow = away > 0 ? B - px_ : px_ - A, dHigh = away > 0 ? px_ - A : B - px_; float high = Max(.65f, low + (dLow - dHigh) / speed + gap);
            var ev = new List<(float t, Box r, int k, Stitch s)>(); void Seam(float up, float H, float from, int dir, float start) { for (int k = 0; k < span / SEG; k++) { float X = dir > 0 ? from + k * SEG : from - (k + 1) * SEG, tt = start + k * SEG / speed; Add(new Box(X, Gd(X + SEG / 2) - up, SEG, H), tt, k, 0); } } void Add(Box r, float tt, int k, float rot) { Warn(r.x, r.y, r.w, r.h, tt); var s = new Stitch { pic = Art.Put(g.actors, N + "seam", Art.Actor + 6, U.W(r.cx, r.cy), 1, rot), at = 1 }; s.pic.color = Color.white.A(0); seams.Add(s); ev.Add((tt, r, k, s)); }
            Seam(28, 28, away > 0 ? B : A, -away, low); Seam(180, 36, away > 0 ? A : B, away, high); if (phase > 1) { float end = 0; foreach (var e in ev) end = Max(end, e.t); float X = Clamp(px_, L0 + 40, L1 - 40), gy = Gd(X); for (int k = 0; k < 6; k++) Add(new Box(X - 24, gy - 384 + k * 64, 48, 64), end + .45f + k * .05f, k, 90); }
            ev.Sort((a, b_) => a.t.CompareTo(b_.t)); float t = 0, T = ev[ev.Count - 1].t, x0 = cx, x1 = Clamp(c + away * 430, L0 + 120, L1 - 120), y0 = cy; int i = 0; while (i < ev.Count)
            {
                while (i < ev.Count && ev[i].t <= t) { var e = ev[i++]; Zone(e.r.x, e.r.y, e.r.w, e.r.h, .1f); e.s.pop = true; e.s.at = .55f; e.s.v = new Vector2(Rand(-120, 120), Rand(-380, -200)); fx.Bits(e.r.cx, e.r.cy, 3, Rnd() < .5f ? Pale : Vio, 200); if (e.k % 3 == 0) Sfx("tick", 1, 1 + e.k * .04f); }
                t += F; float u = Mathf.Clamp01((t - .35f) / (T - .35f)), s = Mathf.SmoothStep(0, 1, u); SetC(x0 + (x1 - x0) * s, Lerp(y0, Gd(x1) - h / 2 - 10, s) - Sin(u * PI) * 290 + Sin(t * 5) * 14 * Sin(u * PI)); if (u > .5f) FacePlayer(); yield return null;
            }
            doll.plucks = false; yield return .15f; yield return Open(.95f, "limp");
        }

        // ----------------------------------------------------------------- it hangs over Bead, follows, and drops shears first
        IEnumerator Sever() { sinceEnd++; yield return Blink(bead.cx, Gd(bead.cx) - 334); yield return Plunge(.9f, true); if (phase < 2) yield break; yield return Blink(bead.cx, Gd(bead.cx) - 366); yield return Plunge(.72f, false); }
        /// top: how high to hang while it follows (the box's upper edge), or 0 for where it is.
        IEnumerator Plunge(float wait_, bool track, float top_ = 0)
        {
            const float W = 130; Take("plungeWind"); tele = wait_; Sfx("charge"); float ys = y, top = (top_ != 0 ? top_ : y) + h * .6f; var col = Warn(cx - W / 2, top, W, G - top, wait_); for (float t = 0; t < wait_; t += F) { if (top_ != 0) y = Lerp(ys, top_, Mathf.SmoothStep(0, 1, t / wait_ * 1.6f)); if (track && t < wait_ - .3f) { float v = (380 + phase * 30) * F; x += Clamp(Clamp(bead.cx, L0 + 70, L1 - 70) - cx, -v, v); FacePlayer(); } float gy = G; col.box = new Box(cx - W / 2, top, W, gy - top); yield return null; }
            Snap("plunge"); Sfx("slash", 1.3f); float g_ = G, y0 = y, y1 = g_ - 146 - h; const float T = .2f; for (float t = 0; ; t += F) { float k = Min(1, t / T); y = y0 + (y1 - y0) * k * k; float hy = y + h * .5f; hits.Add(new Box(cx - W / 2 + 16, hy, W - 32, g_ - hy)); if (k >= 1) break; yield return null; }
            Zone(cx - W / 2 - 16, g_ - 80, W + 32, 80, .14f); g.Add(new Frayed(this, new Vector2(cx - W, g_ - 34), new Vector2(cx + W, g_ - 34))); Sfx("slam", 1.3f); Shake(11, .4f); g.HitStop(.05f); fx.Ring(cx, g_ - 10, 20, 170, .4f, Vio); fx.Bits(cx, g_ - 6, 20, Pale, 380, -1.57f, 1.4f); if (phase > 1 && track && !voided) foreach (int s in new[] { -1, 1 }) Shockwave(cx + s * 60, s, 560, 30, new Opt { color = "#e0b0ff", life = .5f });
            int away = cx - facing * 116 < L0 + 70 || cx - facing * 116 > L1 - 70 ? 1 : -1; if (away > 0) facing = -facing; float at = cx; Plant(0, "planted"); { float x0 = cx, y2 = y, T2 = .3f; for (float t = 0; ; t += F) { float k = Min(1, t / T2), e = 1 - (1 - k) * (1 - k); SetC(x0 - facing * 116 * e, y2 + h / 2 + (g_ - h - 10 - y2) * e); doll.plantX = (at - cx) * facing; if (k >= 1) break; yield return null; } } yield return (phase > 1 ? .65f : 1) - (track ? 0 : .15f);
            if (phase > 1 && track) { tele = .72f; Sfx("rustle"); float X = at - W / 2; Warn(X, g_ - 340, W, 340, .72f); for (float t = 0; t < .72f; t += F) { x += Sin(t * 90) * 1.4f; yield return null; } Snap("rip"); Zone(X, g_ - 340, W, 340, .14f); Snipped(X, g_ - 340, W, 340, -1.57f); fx.Bits(at, g_ - 6, 16, Vio, 460, -1.57f, .8f); yield return .25f; Take("rest"); }
            else { Take("rest"); yield return .12f; }
        }

        // ----------------------------------------------------------------- a hook on a loose end. If it catches, it pulls the Spin out of Bead and reels Bead in; if not, it goes after the hook
        IEnumerator Unthread()
        {
            sinceEnd++; yield return Settle(); if (DistX() < 280) yield return Hop(cx - DirTo() * 260, Gd(cx) - 300, .4f, 60); else yield return Glide(cx, Gd(cx) - 300, .3f, "out"); FacePlayer(); Take("throw"); tele = .7f; Sfx("charge"); int n = phase > 2 ? 3 : 1; const float spread = .38f, RANGE = 760; float aim = 0; var marks = new List<Fx.LineWarning>(); for (int i = 0; i < n; i++) marks.Add(WarnLine(cx, cy, cx, cy, 26, .75f));
            for (float t = 0; t < .75f; t += F) { var o = HandB; if (t < .48f) { aim = Atan2(bead.cy - o.y, bead.cx - o.x); FacePlayer(); } y += Sin(t * 9) * .9f; for (int i = 0; i < n; i++) { float a = aim + (i - (n - 1) / 2f) * spread; var e = RayEnd(o, a, Room_); if ((e - o).magnitude > RANGE) e = o + (e - o).normalized * RANGE; marks[i].a = o; marks[i].b = e; } yield return null; }
            caught = false; var from = HandB; Take("cast"); Sfx("throw"); Sfx("hook", .8f); for (int i = 0; i < n; i++) { float a = aim + (i - (n - 1) / 2f) * spread; var s = Fire(from.x, from.y, Cos(a) * 1000, Sin(a) * 1000, new Opt { art = "shot/unraveller_hook", tint = Vio, r = 11, life = RANGE / 1000, ignoreWalls = true, noScale = true, onHit = _ => caught = true }); hooks.Add(s); lines.Add(Art.Thread(g.actors, .07f, Art.Actor + 7, Pale)); }
            for (float t = 0; t < .85f && !caught && hooks.Exists(q => !q.dead); t += F) yield return null; foreach (var q in hooks) q.dead = true;
            if (caught) { caught = false; float steal = Min(save.spin, 30); save.spin -= steal; tetherT = .5f; Sfx("tangleHit"); if (steal > 0) fx.Text(bead.cx, bead.cy - 34, "-spin", Vio); Take("needle"); Yank(cx, 720, -200); yield return .3f; Chain("snip"); yield break; }
            yield return .1f; Chain("zip");
        }

        // ----------------------------------------------------------------- hollow copies take their places. Each cuts once, and the real one last
        IEnumerator Copies()
        {
            sinceEnd++; Take("raise"); tele = .4f; Sfx("phase"); Sfx("bell", .7f, .6f); yield return Hop(cx, Gd(cx) - 330, .4f, 20); int n = phase > 2 ? 3 : 2, real = Mathf.FloorToInt(Rnd() * (n + .999f)), k = 0; var spots = new List<Vector2>(); for (int i = 0; i <= n; i++) { float a = PI + (float)i / n * PI; spots.Add(Held(bead.cx + Cos(a) * 330, bead.cy + Sin(a) * 170 - (i == 0 || i == n ? 0 : 60))); }
            for (int i = 0; i <= n; i++) if (i != real) { var c = new Copy(this, spots[i], .4f * k, k % 2 == 1); copies.Add(c); g.Add(c); k++; } yield return Blink(spots[real].x, spots[real].y); { var c = new Vector2(cx, cy); float o = real / (float)n * PI + PI; for (float t = 0; t < .4f * k; t += F) { float a = o + Mathf.SmoothStep(0, 1, t / (.4f * k)) * (o < PI * 1.5f ? 1 : -1) * 1.2f; var to = Held(bead.cx + Cos(a) * 330, bead.cy + Sin(a) * 190); x += (to.x - cx) * .06f; y += (to.y - cy) * .06f; FacePlayer(); yield return null; } }
            FacePlayer(); Take("midWind"); tele = .5f; Sfx("charge"); float aim = Atan2(bead.cy - cy, bead.cx - cx); Through(new Vector2(cx, cy), aim, .55f, 16); yield return Cock(.55f, 24); Snap("mid"); yield return Lunge(facing, 180, .25f); Chain("snip");
        }

        // ----------------------------------------------------------------- it goes back the way it came, and the way back is a cut
        IEnumerator Rewind()
        {
            sinceEnd++; var pts = new List<Vector2>(); foreach (float s in new[] { 1.1f, 2.2f, 3.3f, 4.4f }) { int i = past.Count - 1 - Mathf.RoundToInt(s * 60); if (i >= 0 && (pts.Count == 0 ? (past[i] - new Vector2(cx, cy)) : past[i] - pts[pts.Count - 1]).magnitude > 60) pts.Add(Held(past[i].x, past[i].y)); } if (pts.Count < 3) { pts.Clear(); for (int i = 0; i < 4; i++) pts.Add(Held(bead.cx + (i % 2 == 0 ? 330 : -330) * DirTo(), G - (i is 1 or 2 ? 420 : 130))); }
            const float warn = .8f, step = .22f; Take("raise"); tele = .75f; Sfx("phase", 1, .7f); Sfx("charge"); var prev = new Vector2(cx, cy); for (int i = 0; i < pts.Count; i++) { Ghost(pts[i], 1.4f + i * step); if ((pts[i] - prev).magnitude > 30) Slice(prev, pts[i], warn + i * step, .22f, 22); prev = pts[i]; } yield return Cock(warn, 40, 30); Take("runHigh");
            for (int i = 0; i < pts.Count; i++) { facing = pts[i].x < cx ? -1 : 1; yield return GlideTo(pts[i].x - w / 2, pts[i].y - h / 2, step * .8f, "in"); doll.Snap(); fx.Ring(cx, cy, 70, 12, .25f, Vio); Sfx("phase", 1, 1.2f); FireRing(cx, cy, phase > 2 ? 8 : 6, 200, new Opt { art = "shot/unraveller_end", tint = Vio, r = 9, life = 2.6f, ignoreWalls = true, parry = true, a0 = i * .5f }); yield return step * .2f; } past.Clear(); FacePlayer(); yield return .1f; yield return Glide(cx, Down, .3f, "in"); yield return Open(.95f, "limp");
        }
        void Ghost(Vector2 p, float life) { var n = Kit.Node("ghost", g.actors); Art.Put(n, N + "hoop", Art.Actor - 1, U.W(p.x - facing * 32, p.y - 144)); Art.Put(n, N + "mask", Art.Actor - 1, U.W(p.x + facing * 56, p.y - 148)); foreach (var r in n.GetComponentsInChildren<SpriteRenderer>()) r.color = new Color(.85f, .65f, 1, .5f); ghosts.Add(new KeyValuePair<Transform, float>(n, life)); }


        // ================================================================= its signature in the first two acts. It finds the seams of the world and unpicks them: whole strips of the picture come away, and what is behind them is nothing. Then it sews them back. Whoever was standing on one goes with it
        Strips strips; Vector2? eyeOn; int fore0; bool fore;
        /// In front of the gaps while it works, or it would be cut out along with everything else.
        void Fore(bool on) { if (on == fore || !layer) return; fore = on; if (on) fore0 = layer.sortingOrder; layer.sortingOrder = on ? Art.Hero - 1 : fore0; foreach (var q in tails) { int d = on ? 16 : -16; q.l.sortingOrder += d; if (q.core) q.core.sortingOrder += d; } }
        IEnumerator Unpicked()
        {
            sinceEnd++; noStagger = true; const float W = 168; int side = bead.cx < Mid ? 1 : -1; yield return Hop(Clamp(bead.cx + side * 300, L0 + 130, L1 - 130), Max(arena.y + h / 2 + 20, G0 - 330), .5f, 20); FacePlayer(); Fore(true); Take("needle"); doll.plucks = true; Sfx("rustle", 1.2f, .7f); var s = strips = (Strips)g.Add(new Strips(this)); int rounds = phase > 1 ? 3 : 2; float a0 = Clamp(bead.cx, L0 + 60, L1 - 60) - W / 2 + Rand(-26, 26); bool got = false;
            for (int r = 0; r < rounds && !got; r++)
            {   // every other strip; and then the ones that were left
                float T = r == 0 ? 1.1f : phase > 1 ? .86f : .95f; s.Mark(a0 + (r % 2 == 0 ? 0 : W), W); foreach (var c in s.cols) Warn(c.a, G0 - 330, c.b - c.a, 330, T); tele = T; Take("needle"); int tick = 0; for (float t = 0; t < T; t += F) { s.unpick = t / T; if ((int)(t / T * 8) > tick) { tick = (int)(t / T * 8); Sfx("tick", .8f, .8f + tick * .07f); } y += Sin(t * 7) * .5f; FacePlayer(); yield return null; }
                Snap("raise"); Sfx("unravel", 1.1f, 1.1f); Sfx("whip", 1, .7f); Shake(5, .25f); s.Pull(); for (float t = 0; t < .74f && !(got = s.caught >= 0); t += F) yield return null; if (got) break; Take("plungeWind"); s.Sew(); for (float t = 0; t < .17f && !(got = s.caught >= 0); t += F) yield return null; if (got) break; Snap("plunge"); s.live = false; Sfx("slam", .9f, .9f); Sfx("tangleHit", .7f, 1.2f); Shake(7, .25f); g.cam.Punch(.25f); yield return .12f;
            }
            if (got) { yield return Unmade(s); s.Drop(); strips = null; Fore(false); doll.plucks = false; noStagger = false; yield return Glide(cx, Down, .3f, "in"); yield return Open(.6f, "limp"); yield break; }
            if (phase > 1)
            {   // and last the ground, whipped out from under everything like a cloth from under the cups
                const float T = .95f; Take("lowWind"); foreach (var q in Band(0, 44, L0, L1)) Warn(q.x, q.y, q.w, q.h, T); tele = T; Sfx("charge", 1, 1.2f); for (float t = 0; t < T; t += F) { y += Sin(t * 30) * .8f * t; yield return null; } Snap("runHigh"); Sfx("whip", 1.3f, .6f); Shake(8, .35f); s.Whisk(side); foreach (var q in Band(0, 40, L0, L1)) Zone(q.x, q.y, q.w, q.h, .16f); yield return .5f;
            }
            s.Drop(); strips = null; doll.plucks = false; Fore(false); noStagger = false; yield return Glide(cx, Down, .3f, "in"); yield return Open(1.25f, "limp");
        }
        /// Bead and the strip it stood on, and nothing else anywhere. It is turned over, tacked down, turned back; and then the world is put round it again, hard.
        IEnumerator Unmade(Strips s)
        {
            foreach (var e in g.ents) if (e is Shot z && !z.friendly) z.dead = true; Vector2 a = new Vector2(bead.cx, bead.cy), b = new Vector2(Clamp(a.x, L0 + 170, L1 - 170), G0 - 235); g.HitStop(.08f); Sfx("hook", 1); Sfx("phase", 1.1f, .6f); s.Hold(a); int note = 0; Take("raise"); harmless = true;
            void Keep(Vector2 p) { bead.stun = .12f; bead.invuln = 1.25f; bead.m.b.x = p.x - bead.m.b.w / 2; bead.m.b.y = p.y - bead.m.b.h / 2; bead.m.vx = bead.m.vy = 0; bead.m.grounded = false; s.at = p; eyeOn = new Vector2(Lerp(p.x, cx, .25f), Min(p.y - 70, G0 - 190)); tetherT = .08f; }
            float Turn(float t, float t0, float T_) => Mathf.SmoothStep(0, 1, (t - t0) / T_); const float T = 1.95f; for (float t = 0; t < T && !bead.dead; t += F)
            {
                float down = Turn(t, 1.78f, .17f); Keep(Vector2.Lerp(Vector2.Lerp(a, b, Turn(t, 0, .45f)), a, down) + new Vector2(Sin(t * 3) * 4, Sin(t * 2.3f) * 5) * (1 - down)); s.all = Mathf.Clamp01(t / .3f); s.rot = 180 * Turn(t, .38f, .5f) + 180 * Turn(t, 1.34f, .42f) + Sin(t * 4) * 3 * (1 - down); int q = t < .72f ? 0 : 1 + (int)((t - .72f) / .12f); if (q > note && note < 6) { note = q; s.tacks = q; Sfx("bell", .5f, 1.5f - q * .12f); Sfx("tick", 1, .8f); Snap(q % 2 == 0 ? "needle" : "raise"); fx.Spark(bead.cx, bead.cy, 4, Pale, 240); } if (t > 1.78f) s.tacks = 0; yield return null;
            }
            eyeOn = null; tetherT = 0; harmless = false; bead.stun = 0; bead.invuln = 0; s.Drop(.17f); Sfx("slam", 1.4f, .7f); Sfx("slash", 1); g.hud.Flash(new Color(.8f, .6f, 1, .5f), .35f); Shake(12, .45f); fx.Ring(bead.cx, bead.cy, 14, 440, .6f, Vio); fx.Bits(bead.cx, bead.cy, 30, Pale, 460); Free_(); if (bead.Hurt(2, cx)) bead.m.vy = -240; g.SlowMo(.35f, .35f); yield return .2f;
        }

        class Strips : Ent
        {
            public class Col { public float a, b, up; public Transform tr; public Mesh mesh; public SpriteRenderer hole; public LineRenderer[] rim = new LineRenderer[2], hang; public SpriteRenderer[] stitch; public LineRenderer[] cross; public bool pulled; }
            readonly Unraveller o; public readonly List<Col> cols = new List<Col>(); public float unpick, all, rot; public int caught = -1, tacks; public bool live; public Vector2 at; Vector2 from; bool held; float t0, gone, whisk, whiskDir; int stage; RenderTexture rt; Material mat; readonly SpriteRenderer veil; readonly LineRenderer[] tack = new LineRenderer[6]; readonly float X0, X1, Y0, Y1; readonly List<Transform> sheet = new List<Transform>(); readonly List<Mesh> meshes = new List<Mesh>(); const int Back = Art.Hero - 6, Pic = Art.Hero - 5;
            public Strips(Unraveller o) : base(o.g, o.L0, o.G0, 1, 1, "strips") { this.o = o; X0 = o.L0 - 40; X1 = o.L1 + 40; Y0 = o.arena.y - 90; Y1 = o.G0 + 190; veil = Art.Put(tr, "fx/white", Back - 1, U.W((X0 + X1) / 2, (Y0 + Y1) / 2), 1, 0, false); veil.transform.localScale = Vector3.one * 120; veil.color = Color.clear; for (int i = 0; i < 6; i++) { tack[i] = Art.Thread(tr, .055f, Art.Hero + 6); tack[i].sharedMaterial = o.yarn; tack[i].startColor = tack[i].endColor = Lilac; tack[i].positionCount = 2; tack[i].enabled = false; } }
            public override void Gone() { foreach (var m in meshes) UnityEngine.Object.Destroy(m); if (rt) { rt.Release(); UnityEngine.Object.Destroy(rt); } if (mat) UnityEngine.Object.Destroy(mat); }
            public void Drop(float from_ = .001f) { live = false; if (gone <= 0) gone = from_; }
            void Wipe() { foreach (var c in cols) { if (c.tr) Kit.Kill(c.tr.gameObject); if (c.hole) Kit.Kill(c.hole.gameObject); } cols.Clear(); }
            SpriteRenderer White(Transform to, int order, Color c) { var q = Art.Put(to, "fx/white", order, default, 1, 0, false); q.color = c; return q; }
            /// The strips that will go: one from X, and every other one from there.
            public void Mark(float X, float W)
            {
                Wipe(); stage = 0; unpick = 0; t0 = age; caught = -1; live = false; while (X - 2 * W > o.L0 - W) X -= 2 * W; for (; X < o.L1; X += 2 * W) { float a = Mathf.Max(o.L0, X), b_ = Mathf.Min(o.L1, X + W); if (b_ - a < 40) continue; var c = new Col { a = a, b = b_, stitch = new SpriteRenderer[36] }; c.tr = Kit.Node("strip", tr); for (int i = 0; i < 36; i++) { var q = c.stitch[i] = White(c.tr, Pic + 2, Pale); q.transform.position = U.W(i % 2 == 0 ? a : b_, Lerp(o.G0 - 8, o.arena.y + 10, (i / 2 + .5f) / 18)); q.transform.localScale = new Vector3(.62f, .07f, 1); q.transform.localRotation = Quaternion.Euler(0, 0, i / 2 % 2 == 0 ? 24 : -24); } cols.Add(c); }
            }
            /// A picture of the whole room as it is this moment, without Bead or anything that is not part of the world.
            void Shoot()
            {
                int W = Mathf.Min(2400, Mathf.RoundToInt((X1 - X0) * 1.3f)), H = Mathf.RoundToInt(W * (Y1 - Y0) / (X1 - X0)); if (!rt) { rt = new RenderTexture(W, H, 24, RenderTextureFormat.DefaultHDR); mat = new Material(Art.Unlit) { mainTexture = rt }; } var off = new List<Renderer>(); foreach (var r in g.GetComponentsInChildren<Renderer>()) { int n = r.sortingOrder; if (r.enabled && (n >= Back - 1 && n < Art.FrontGrass || n > Art.FrontGrass && n < Art.Front)) { r.enabled = false; off.Add(r); } } bool body_ = o.body.gameObject.activeSelf; o.body.gameObject.SetActive(false);
                var c = g.cam.cam; var data = c.GetComponent<UniversalAdditionalCameraData>(); bool pp = data && data.renderPostProcessing; var was = c.targetTexture; var p0 = c.transform.position; var r0 = c.transform.rotation; float s0 = c.orthographicSize, asp = c.aspect; c.transform.rotation = Quaternion.identity; var m = U.W((X0 + X1) / 2, (Y0 + Y1) / 2); c.transform.position = new Vector3(m.x, m.y, p0.z); c.orthographicSize = (Y1 - Y0) / 64; c.targetTexture = rt; c.aspect = (X1 - X0) / (Y1 - Y0); if (data) data.renderPostProcessing = false; c.Render(); if (data) data.renderPostProcessing = pp; c.targetTexture = was; c.ResetAspect(); if (Mathf.Abs(c.aspect - asp) > .002f) c.aspect = asp; c.orthographicSize = s0; c.transform.position = p0; c.transform.rotation = r0; o.body.gameObject.SetActive(body_); foreach (var r in off) r.enabled = true;
            }
            /// A piece of that picture, with its own middle for a pivot.
            Transform Piece(float a, float b_, float y0, float y1, int order, out Mesh mesh)
            {
                var t = Kit.Node("piece", tr); float mx = (a + b_) / 2, my = (y0 + y1) / 2; t.position = U.W(mx, my); mesh = new Mesh(); meshes.Add(mesh); Vector3 V(float X, float Y) => new Vector3((X - mx) / 32, (my - Y) / 32); Vector2 T(float X, float Y) => new Vector2((X - X0) / (X1 - X0), (Y1 - Y) / (Y1 - Y0)); mesh.vertices = new[] { V(a, y0), V(b_, y0), V(b_, y1), V(a, y1) }; mesh.uv = new[] { T(a, y0), T(b_, y0), T(b_, y1), T(a, y1) }; mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateBounds(); Art.Mesh(t, mesh, mat, order, "picture"); return t;
            }
            public void Pull()
            {
                Shoot(); foreach (var c in cols)
                {
                    Kit.Kill(c.tr.gameObject); c.hole = White(tr, Back, Ink); c.hole.transform.position = U.W((c.a + c.b) / 2, (Y0 + Y1) / 2); c.hole.transform.localScale = new Vector3((c.b - c.a) / 32, (Y1 - Y0) / 32, 1); c.tr = Piece(c.a, c.b, Y0, Y1, Pic, out c.mesh); c.pulled = true; float hw = (c.b - c.a) / 64, hh = (Y1 - Y0) / 64;
                    for (int s = 0; s < 2; s++) { var l = c.rim[s] = Art.Thread(c.tr, .07f, Pic + 1); l.useWorldSpace = false; l.sharedMaterial = o.yarn; l.startColor = l.endColor = Lilac; l.positionCount = 60; for (int i = 0; i < 60; i++) l.SetPosition(i, new Vector3((s == 0 ? -hw : hw) + (i % 2 == 0 ? .05f : -.05f), Mathf.Lerp(-hh, hh, i / 59f))); }
                    c.hang = new LineRenderer[7]; for (int i = 0; i < 7; i++) { var l = c.hang[i] = Art.Thread(tr, .045f, Back + (i % 2 == 0 ? 0 : 1)); l.sharedMaterial = o.yarn; l.positionCount = 12; l.startColor = Pick(new[] { Pale, Vio, new Color(.85f, .54f, .78f) }).A(.85f); l.endColor = l.startColor.A(0); }
                }
                live = true; stage = 1; t0 = age;
            }
            public void Sew() { stage = 2; t0 = age; foreach (var c in cols) { c.cross = new LineRenderer[20]; for (int i = 0; i < 20; i++) { var l = c.cross[i] = Art.Thread(c.tr, .06f, Pic + 2); l.useWorldSpace = false; l.sharedMaterial = o.yarn; l.startColor = l.endColor = Lilac; l.positionCount = 2; l.enabled = false; } } }
            public void Hold(Vector2 p) { held = true; from = at = p; live = false; }
            public void Whisk(int dir) { Hang(false); Wipe(); Shoot(); whiskDir = dir; whisk = .001f; foreach (var (a, b_, y_) in o.Level(o.L0, o.L1)) { var h_ = White(tr, Back, Ink); h_.transform.position = U.W((a + b_) / 2, (y_ - 2 + Y1) / 2); h_.transform.localScale = new Vector3((b_ - a) / 32, (Y1 - y_ + 2) / 32, 1); sheet.Add(h_.transform); sheet.Add(Piece(a, b_, y_ - 4, Y1, Pic, out _)); } }
            void Hang(bool on) { foreach (var c in cols) if (c.hang != null) foreach (var l in c.hang) if (l) l.enabled = on; }
            public override bool Harmful => live && caught < 0; public override int Damage => 2; public override IEnumerable<Box> HitBoxes() { foreach (var c in cols) yield return new Box(c.a + 16, Y0, c.b - c.a - 32, Y1 - Y0); }
            public override void Step(float dt)
            {
                if (o.dead || o.mode != "fight") Drop(); if (gone > 0 && (gone += dt) > .3f) { dead = true; return; } if (whisk > 0) whisk += dt; var b_ = g.bead; if (live && caught < 0 && b_.invuln <= 0 && !b_.dead && !g.god && o.mode == "fight") for (int i = 0; i < cols.Count; i++) if (b_.cx > cols[i].a + 8 && b_.cx < cols[i].b - 8) { caught = i; live = false; b_.stun = .12f; b_.invuln = 1.25f; }
            }
            public override void Render(float al, float dt)
            {
                float t = age - t0, fade = gone > 0 ? Mathf.Clamp01(1 - gone / .25f) : 1, H = Y1 - Y0; veil.color = Ink.A(all * fade); for (int k = 0; k < cols.Count; k++)
                {
                    var c = cols[k]; if (stage == 0)
                    {   // the stitches along the seam are let go one after another, from the floor up
                        for (int i = 0; i < c.stitch.Length; i++) { var q = c.stitch[i]; if (!q) continue; float u = (i / 2 + .5f) / 18; bool there = u > unpick; if (q.enabled && !there) { var p = q.transform.position; g.fx.Bits(p.x * 32, -p.y * 32, 1, Pale, 170, 0, TAU, .16f, .6f); } q.enabled = there; q.color = Pale.A(Mathf.Clamp01(t * 6) * (.75f + .25f * Sin(age * 20 + i))); } continue;
                    }
                    if (!c.pulled) continue; bool mine = held && k == caught; float X = (c.a + c.b) / 2, Y = (Y0 + Y1) / 2; if (stage == 1 && !held) { float e = Mathf.Clamp01(t / .3f); c.up = e * e; } else if (stage == 2 && !held) { float e = Mathf.Clamp01(t / .16f); c.up = 1 - e; }
                    if (mine) { c.up = 0; float a_ = rot * Mathf.Deg2Rad; var d = new Vector2(X, Y) - from; var q = at + new Vector2(d.x * Mathf.Cos(a_) - d.y * Mathf.Sin(a_), d.x * Mathf.Sin(a_) + d.y * Mathf.Cos(a_)); c.tr.position = U.W(q.x, q.y); c.tr.rotation = Quaternion.Euler(0, 0, -rot); }
                    else { c.tr.position = U.W(X + Sin(age * 9 + k) * 10 * c.up, Y - c.up * (H + 60)); c.tr.rotation = Quaternion.Euler(0, 0, Sin(k * 2.3f + 1) * 5 * c.up); }
                    float landed = stage == 2 && !held ? Mathf.Clamp01((t - .16f) / .16f) : 0, off = stage == 2 && !held ? Mathf.Clamp01(1 - (t - .45f) / .25f) : 1; float al_ = (held && !mine ? 1 - all : 1) * off * fade; var col = Color.white.A(al_); c.mesh.colors = new[] { col, col, col, col }; foreach (var l in c.rim) l.startColor = l.endColor = Lilac.A(al_); c.hole.enabled = stage == 1 || t < .17f || held; c.hole.color = Ink.A(fade * (mine ? 1 - all : 1));
                    for (int i = 0; i < c.hang.Length; i++) { var l = c.hang[i]; l.enabled = c.hole.enabled && c.up > .3f; if (!l.enabled) continue; bool top = i % 3 != 0; float hx = Lerp(c.a + 14, c.b - 14, (i + .5f) / 7), L = 120 + 190 * Mathf.Repeat(i * .37f + k * .21f, 1); for (int j = 0; j < 12; j++) { float u = j / 11f; l.SetPosition(j, U.W(hx + Sin(age * 2.6f + i * 2 + u * 3) * 15 * u, top ? o.arena.y - 40 + (L + 60) * u : o.G0 + 60 - L * .7f * u)); } }
                    if (c.cross != null) for (int i = 0; i < c.cross.Length; i++) { var l = c.cross[i]; float u = (i / 4 + .5f) / 5; l.enabled = landed > u && !held; if (!l.enabled) continue; float hw = (c.b - c.a) / 64, y_ = (Y - Lerp(o.arena.y + 60, o.G0 - 20, u)) / 32, sx = i % 4 < 2 ? -hw : hw, q = i % 2 == 0 ? .34f : -.34f; l.SetPosition(0, new Vector3(sx - .3f, y_ - q)); l.SetPosition(1, new Vector3(sx + .3f, y_ + q)); l.startColor = l.endColor = Lilac.A(off * fade); }
                }
                for (int i = 0; i < 6; i++) { tack[i].enabled = held && tacks > i; if (!tack[i].enabled) continue; float a_ = (i % 2 == 0 ? .78f : -.78f) + rot * Mathf.Deg2Rad; var m = at + new Vector2(0, (i / 2 - 1) * 13); var d = new Vector2(Mathf.Cos(a_), Mathf.Sin(a_)) * 34; tack[i].SetPosition(0, U.W(m.x - d.x, m.y - d.y)); tack[i].SetPosition(1, U.W(m.x + d.x, m.y + d.y)); }
                if (whisk > 0) for (int i = 0; i < sheet.Count; i += 2) { float e = whisk < .2f ? whisk / .2f : Mathf.Clamp01(1 - (whisk - .3f) / .14f); sheet[i].gameObject.SetActive(whisk < .45f); var p = sheet[i + 1]; float x_ = sheet[i].position.x; p.position = new Vector3(x_ + (whisk < .2f ? whiskDir : -whiskDir) * e * e * 62, p.position.y, 0); if (whisk > .45f) p.gameObject.SetActive(false); }
            }
        }

        /// Threads that ran across a cut. Each parts in the middle; the ends draw back and curl.
        class Frayed : Ent
        {
            readonly LineRenderer[] l; readonly Vector2[] p; readonly float[] len, seed; readonly Vector2 n, d; const float T = .55f;
            public Frayed(Unraveller o, Vector2 a, Vector2 b_) : base(o.g, a.x, a.y, 1, 1, "frayed") { int N = Mathf.Clamp((int)((b_ - a).magnitude / 46), 4, 12); l = new LineRenderer[N * 2]; p = new Vector2[N]; len = new float[N]; seed = new float[N]; d = (b_ - a).normalized; n = new Vector2(-d.y, d.x); for (int i = 0; i < N; i++) { p[i] = Vector2.Lerp(a, b_, (i + Rand(.25f, .75f)) / N); len[i] = Rand(48, 104); seed[i] = Rand(0, 6); var c = Pick(new[] { Pale, Vio, new Color(.9f, .56f, .8f), Lilac }); for (int s = 0; s < 2; s++) { var q = l[i * 2 + s] = Art.Thread(tr, .085f, Art.Actor + 9); q.sharedMaterial = o.yarn; q.startColor = q.endColor = c; q.positionCount = 9; } } }
            public override void Step(float dt) { if (age > T) dead = true; }
            public override void Render(float a, float dt) { float k = Mathf.Clamp01(age / T), e = 1 - (1 - k) * (1 - k), f = Mathf.Clamp01((1 - k) * 2.2f); for (int i = 0; i < l.Length; i++) { int j = i / 2, s = i % 2 == 0 ? 1 : -1; float L = len[j], curl = (Mathf.Sin(seed[j]) > 0 ? 1 : -1) * e * 3.4f; var q = p[j] + n * s * L; float an = Mathf.Atan2(-n.y * s, -n.x * s); var g_ = l[i]; for (int m = 0; m < 9; m++) { g_.SetPosition(m, U.W(q.x, q.y + 60 * k * k)); an += curl / 8 * (m / 8f) * 2; q += new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * L * (1 - .45f * e) / 8; } var c = g_.startColor; g_.startColor = g_.endColor = c.A(f); } }
        }

        // ================================================================= its signature. It runs its shears through the whole picture, and the pieces slide: up and down, so the floor has a step in it, or across, and the ledges have moved
        bool across = true;
        IEnumerator CutPicture()
        {
            sinceEnd++; cutT = 13; noStagger = true; across = !across; Sfx("charge", 1.2f, .7f); if (!across)
            {
                if (seamAt < 0) { seamAt = Mathf.Clamp(Tile(bead.cx) + (bead.cx < Mid ? 5 : -5), 15, room.w - 16); raised = bead.cx < seamAt * 32 ? 1 : 0; } else raised = 1 - raised; float X = seamAt * 32; int rl = raised == 0 ? 2 : 0, rr = 2 - rl, wasL = rise[seamAt - 2], wasR = rise[seamAt + 2]; const float wind = 1.25f;
                yield return Blink(X, arena.y + h / 2, 0, .12f, () => { WarnLine(X, arena.y, X, G0, 40, wind + .3f); float a = raised == 0 ? L0 : X, W = raised == 0 ? X - L0 : L1 - X; Warn(a, G0 - 64, W, 64, wind + .3f, Palette.Moon.A(.6f)); }); Take("plungeWind"); tele = wind; yield return Cock(wind, 0, 0); Snap("plunge"); Sfx("slash", 1.5f, .8f); float y0 = y, y1 = G0 - h - 20; for (float t = 0; t < .2f; t += F) { y = y0 + (y1 - y0) * t / .2f; hits.Add(new Box(X - 20, arena.y, 40, y + h + 140 - arena.y)); yield return null; } y = y1; hits.Add(new Box(X - 20, arena.y, 40, G0 - arena.y)); yield return null;
                bool right = bead.cx > X; Tear_(new Vector2(X, G0 + 300), new Vector2(X, arena.y - 300), .85f, true, k => { float o = Mathf.Sin(Mathf.Clamp01(k / .95f) * PI) * .4f, s = Mathf.SmoothStep(0, 1, (k - .22f) / .5f); return (new Vector2(o, (rr - wasR) * s), new Vector2(-o, (rl - wasL) * s)); }, () => { Shake(10, .5f); Sfx("slam", 1.4f); });
                Raise(1, seamAt, rl); Raise(seamAt, room.w - 1, rr); bead.m.b.y -= 32 * (right ? rr - wasR : rl - wasL); if (right ? rr < wasR : rl < wasL) bead.m.b.y -= 2; Free_(); SetC(cx, FloorCY); Jumped();
            }
            else
            {
                int side = cx < Mid ? -1 : 1, dx = ledgeAt > 0 ? -4 : 4; float Y = Min(G0 - 150, Gd(bead.cx) - 150); const float wind = 1.1f; facing = side; Take("trail"); yield return Glide(side < 0 ? L0 + 115 : L1 - 115, Y - 40, .5f); facing = -side; WarnLine(L0, Y, L1, Y, 40, wind); foreach (var p in ledges) if (!ledges.Contains(p - Vector2Int.right)) { int n = 1; while (ledges.Contains(p + Vector2Int.right * n)) n++; Warn((p.x + dx) * 32, p.y * 32, n * 32, 14, wind, Palette.Moon.A(.6f)); }
                Take("midWind"); tele = wind; yield return Cock(wind, 30); Snap("runHigh"); Sfx("slash", 1.5f, .8f); Sfx("dash"); float goal = side < 0 ? L1 - 115 : L0 + 115; bool up = bead.cy < Y; while ((goal - cx) * facing > 0) { x += facing * 2300 * F; hits.Add(new Box(facing > 0 ? L0 : cx, Y - 20, facing > 0 ? cx + 250 - L0 : L1 - cx, 40)); yield return null; }
                up = bead.cy < Y; int go = dx - ledgeAt; Tear_(new Vector2(L0 - 300, Y), new Vector2(L1 + 300, Y), .85f, true, k => { float o = Mathf.Sin(Mathf.Clamp01(k / .95f) * PI) * .35f, s = Mathf.SmoothStep(0, 1, (k - .22f) / .5f); return (new Vector2(0, -o), new Vector2(go * s, o)); }, () => { Shake(10, .5f); Sfx("slam", 1.4f); });
                Ledges(true, dx); if (up) bead.m.b.x = Clamp(bead.m.b.x + go * 32, L0 + 4, L1 - 30); Free_(); facing = -facing;
            }
            yield return .1f; noStagger = false; yield return Open(1.2f);
        }

        // ================================================================= the last act. It goes through the ground, piece by piece, and comes back in from above
        IEnumerator Scraps()
        {
            noStagger = true; for (int r = 0; r < 2; r++)
            {
                Isle s = null; foreach (var i in isles) if (i.up && (s == null || Abs(bead.cx - (i.L + i.R) / 2) < Abs(bead.cx - (s.L + s.R) / 2))) s = i; if (s == null) break; const float W = 130, wait_ = 1.2f; float at = Clamp(bead.cx, s.L + 70, s.R - 70); yield return Blink(at, arena.y + h / 2 + 20, 0, r == 0 ? .12f : .3f); Take("plungeWind"); tele = wait_; Sfx("charge"); Warn(s.L, G0 - 10, s.n * 32, 40, wait_ + .15f, Vio); var col = Warn(cx - W / 2, y + h * .6f, W, G0 - y - h * .6f, wait_);
                for (float t = 0; t < wait_; t += F) { if (t < .55f) { float v = 400 * F; x += Clamp(Clamp(bead.cx, s.L + 70, s.R - 70) - cx, -v, v); col.box.x = cx - W / 2; } y += Sin(t * 8) * .7f; yield return null; }
                Snap("plunge"); Sfx("slash", 1.4f); bool gone = false; while (cy < room.PxH + 36) { y += 2300 * F; float hy = y + h * .5f; if (hy < G0) hits.Add(new Box(cx - W / 2 + 16, hy, W - 32, Min(G0 - hy, 260))); if (!gone && y + h + 100 > G0) { gone = true; g.HitStop(.05f); Shake(10, .4f); Sfx("slam", 1.2f); fx.Bits(cx, G0, 24, Pale, 480, -1.57f, 1.6f); CutIsle(s, 6.5f); } yield return null; } hittable = false; doll.solid = 0; SetC(cx, room.PxH + 20); Jumped(); yield return .1f;
            }
            yield return Blink(bead.cx, Gd(bead.cx) - 366, 0, .3f); { Isle s = null; foreach (var i in isles) if (i.up && (s == null || Abs(bead.cx - (i.L + i.R) / 2) < Abs(bead.cx - (s.L + s.R) / 2))) s = i; if (s != null) SetC(Clamp(cx, s.L + 60, s.R - 60), cy); } noStagger = false; yield return Plunge(.62f, false); yield return .3f;
        }

        // ----------------------------------------------------------------- the end of every thread: it hangs from the ceiling with all their threads in its hand, and lets go of all the ground but one piece
        IEnumerator EndOfThreads()
        {
            noStagger = true; sinceEnd = 0; Sfx("bossRoar"); Shake(8, 1); darkTo = .45f; int last = -1; for (int wave = 0; wave < 3; wave++)
            {
                float X = wave == 0 ? Mid - 420 : wave == 1 ? Mid + 420 : Mid; if (wave == 0 && bead.cx > Mid) X = Mid + 420; else if (wave == 1 && last > 0) X = Mid - 420; last = X > Mid ? 1 : 0; yield return Blink(X, arena.y + h / 2, 180); Take("reap"); doll.plucks = true; int at = 0; for (int i = 1; i < 5; i++) if (Abs(bead.cx - (isles[i].L + isles[i].R) / 2) < Abs(bead.cx - (isles[at].L + isles[at].R) / 2)) at = i; int safe = at; if (at > 0 && bead.cx - isles[at].L < 170 && isles[at - 1].up) safe = at - 1; else if (at < 4 && isles[at].R - bead.cx < 170 && isles[at + 1].up) safe = at + 1; if (wave == 0 || !isles[safe].up) safe = isles[at].up ? at : safe; float warn = wave == 0 ? 1.4f : 1.25f;
                foreach (var s in isles) if (s.no != safe && s.up) Warn(s.L, G0 - 34, s.n * 32, 60, warn); Sfx("rustle", 1.2f, .8f); tele = warn; for (float t = 0; t < warn; t += F) { x += Sin(t * 3.2f) * 1.6f; yield return null; } foreach (var s in isles) if (s.no != safe) CutIsle(s, 1.9f); doll.Snap(); Sfx("unravel", 1.3f);
                yield return .3f; var eye_ = At(doll.Eye); float a0 = Atan2(G0 - 20 - eye_.y, (isles[safe].L + isles[safe].R) / 2 - eye_.x) + (wave % 2 == 1 ? .1f : -.1f); for (int i = -2; i <= 2; i++) Slice(eye_, RayEnd(eye_, a0 + i * .3f, new Box(arena.x, arena.y, arena.w, room.PxH - arena.y)), .8f, .24f, 15, i == 0 ? "slash" : null); for (float t = 0; t < 1.75f; t += F) { x += Sin(t * 3.2f) * 1.6f; yield return null; }
            }
            noStagger = false; doll.plucks = false; darkTo = .22f; { var s = isles[2]; foreach (var i in isles) if (i.up && Abs(bead.cx - (i.L + i.R) / 2) < Abs(bead.cx - (s.L + s.R) / 2)) s = i; yield return Blink((s.L + s.R) / 2 + (bead.cx > (s.L + s.R) / 2 ? -80 : 80), Down); } Sfx("tangleFree"); Take("limp"); for (float t = 0; t < 2.1f; t += F) { if (Rnd() < .25f) fx.Bits(cx + Rand(-50, 50), G - Rand(10, 90), 1, Pale, 160, -1.57f, 1, .18f, 1); yield return null; } Take("rest"); yield return .15f;
        }

        // ================================================================= phases
        protected override void OnPhase(int p) { Interrupt(p == 2 ? Second() : Third()); }
        void Shatter(int n) { g.hud.Flash(new Color(.12f, 0, .2f, .8f), .7f); Shake(14, 1); Sfx("screech"); Sfx(n > 2 ? "glassHit" : "crystalBreak", 1.3f); g.cam.Punch(1); fx.Ring(cx, cy - 60, 20, 600, 1.1f, Vio); doll.broken = n; doll.brk = 2.4f; doll.Snap(); doll.To("overhead"); fx.Bits(cx + facing * 10, cy - 140, 24, n > 2 ? Palette.Bone : new Color(.93f, .85f, .67f), 460, -1.57f, 3, .28f, 1.2f); fx.Fluff(cx, cy - 140, 12, Vio, 320); darkTo = n > 2 ? .22f : .35f; speedMul *= n > 2 ? 1.08f : 1.06f; }
        IEnumerator Second()
        {
            hittable = false; noStagger = true; foreach (var c in copies) c.Vanish(); foreach (var e in g.ents) if (e is Cut c) c.End(); Take("raise"); tele = 1; Sfx("bossRoar"); Shake(9, .6f); yield return Glide(Clamp(cx, Mid - 300, Mid + 300), Gd(cx) - 330, .6f); g.HitStop(.2f); Shatter(2); Mood("#cfa8ff", .82f, 1.2f); yield return .6f; across = true; yield return CutPicture();
        }
        /// It runs its shears along under everything. There is nothing below.
        IEnumerator Third()
        {
            hittable = false; noStagger = true; foreach (var c in copies) c.Vanish(); foreach (var e in g.ents) if (e is Cut c) c.End(); Take("raise"); tele = 1; Sfx("bossRoar"); Shake(9, .6f); yield return Glide(cx, Gd(cx) - 200, .45f); g.HitStop(.2f); Shatter(3); Mood("#a878ff", .68f, 1.5f); g.snd.Music(null); yield return .6f;
            int side = cx < Mid ? -1 : 1; facing = side; Take("trail"); yield return Glide(side < 0 ? L0 + 115 : L1 - 115, Down, .4f); facing = -side; foreach (var q in Band(0, 50, L0, L1)) Warn(q.x, q.y, q.w, q.h, .95f); Take("lowWind"); tele = .95f; yield return Cock(.95f, 20); Snap("runLow"); Sfx("slash", 1.5f, .7f); Sfx("dash"); trailA = new Vector2(cx, G - 4); float goal = side < 0 ? L1 - 115 : L0 + 115, st = 0; while ((goal - cx) * facing > 0) { x += facing * 1900 * F; y += (FloorCY - h / 2 - y) * .5f; hits.Add(new Box(Front(215, 45), G - 50, 215, 50)); trailB = new Vector2(cx + facing * 200, G - 4); trailT = .8f; if ((st += 1900 * F) > 150) { st = 0; doll.Snap(); fx.Bits(cx + facing * 200, G - 4, 8, Pale, 380, -1.57f, 1.4f); Shake(4, .1f); } yield return null; }
            Sfx("unravel", 1.5f, .7f); yield return .3f;
            // down
            falling = true; trailT = 0; Array.Clear(rise, 0, rise.Length); for (int i = 0; i < 5; i++) { var r = Art.Put(g.actors, N + (i % 2 == 0 ? "scrap1" : "scrap2"), Art.Fill + 1, U.W(L0 + (i + .5f) * arena.w / 5, G0)); r.transform.localScale = new Vector3(arena.w / 5 / 204, 1.2f, 1); loose.Add(new Drift { r = r }); } Carve(1, F0 - 3, room.w - 2, room.h - F0 + 3, ' '); Ledges(false, 0); veilTo = 1; rushTo = 1; Shake(12, 1); Sfx("explode", 1.1f, .7f); g.SlowMo(.35f, .5f); yield return .3f; Take("rest"); hittable = true;
            float cyM = arena.y + arena.h * .5f; yield return GlideTo(cx - w / 2, arena.y - 300, .4f, "in"); Theme("boss_unraveller"); yield return .35f;
            // past Bead, up and down, on a beat; then across
            const float W = 150; foreach (float beat_ in new[] { .7f, .5f, .5f, .95f }) { bool down = cy < cyM; hittable = true; float t = 0; feetRate = 60; feet = 0; Take("plungeWind"); if (!down) Take("ripWind"); SetC(Clamp(bead.cx, L0 + 80, L1 - 80), down ? arena.y - 200 : room.PxH + 36); Jumped(); facing = bead.cx < cx ? -1 : 1; var col = Warn(cx - W / 2, arena.y, W, room.PxH - arena.y, beat_); tele = beat_; while (t < beat_) { t += F; if (t < beat_ * .5f) { x += Clamp(Clamp(bead.cx, L0 + 80, L1 - 80) - cx, -420 * F, 420 * F); col.box.x = cx - W / 2; } yield return null; } Snap(down ? "plunge" : "rip"); Sfx("slash", 1.3f); Sfx("dash"); float v = down ? 1 : -1, goal2 = down ? room.PxH + 36 : arena.y - 220; while ((goal2 - cy) * v > 0) { y = Min(y + v * 2300 * F, room.PxH + 40 - h / 2); hits.Add(new Box(cx - W / 2 + 12, down ? cy : cy - 330, W - 24, 330)); if (Rnd() < .6f) fx.Bits(cx, cy, 2, Vio, 300); yield return null; } Shake(4, .15f); yield return .08f; }
            for (int i = 0; i < 2; i++) { int s = i == 0 ? (bead.cx < Mid ? 1 : -1) : -facing; s = i == 0 ? s : cx < Mid ? -1 : 1; float Y = Clamp(bead.cy, arena.y + 130, G0 - 130); SetC(s < 0 ? L0 - 25 : L1 + 25, Y + 62); Jumped(); facing = -s; Take("midWind"); tele = .7f; var b1 = Warn(L0, Y - 56, arena.w, 112, .7f); for (float t = 0; t < .7f; t += F) { if (t < .3f) { Y += Clamp(Clamp(bead.cy, arena.y + 130, G0 - 130) - Y, -200 * F, 200 * F); b1.box.y = Y - 56; SetC(cx, Y + 62); } yield return null; } Snap("runHigh"); Sfx("dash", 1.2f); Sfx("slash"); while ((s < 0 ? L1 + 25 - cx : cx - L0 + 25) > 0) { x = Clamp(x + facing * 2100 * F, L0 - 26 - w / 2, L1 + 26 - w / 2); hits.Add(new Box(Front(230, 30), Y - 56, 230, 112)); yield return null; } yield return .12f; }
            SetC(Mid, arena.y - 300); Jumped(); rushTo = .05f; for (float t = 0; t < .5f; t += F) yield return null; Land(); yield return .35f; hittable = true; noStagger = false; sinceEnd = 9; yield return Blink(bead.cx + (bead.cx < Mid ? 260 : -260), Down); Chain("scraps"); 
        }
        /// Bead does not get to fall out of the room: it is the room that is going past.
        void Hold(float dt)
        {
            if (bead.dead) return; var m = bead.m; float want = arena.y + arena.h * (.52f + .27f * GameInput.Y); if (m.b.cy > G0 + 60) m.b.y = G0 + 60; if (m.mode == BeadMotor.Mode.Normal && !(m.jumping && m.vy < 0)) m.vy = Clamp((want - m.b.cy) * 3.4f, -330, 330); if (m.dashCd <= 0) m.airDashes = 1; if (m.vy >= 0 && m.can.dbljump) m.airJumps = 1; bead.safe = new Vector2(Clamp(bead.cx, L0 + 80, L1 - 110), arena.y + arena.h * .4f);
        }
        /// What is left of the ground comes up to meet them.
        void Land()
        {
            if (!falling) return; falling = false; rushTo = .04f; veilTo = 0; g.hud.Flash(new Color(.5f, .3f, .8f, .55f), .35f); Scraps_(); Ledges(false, 0); Isle s = isles[2]; foreach (var i in isles) if (Abs(bead.cx - (i.L + i.R) / 2) < Abs(bead.cx - (s.L + s.R) / 2)) s = i; if (!bead.dead) { bead.m.b.x = Clamp(bead.m.b.x, s.L + 50, s.R - 74); bead.m.b.y = Min(bead.m.b.y, G0 - 190); bead.m.vy = 620; bead.safe = new Vector2(bead.m.b.x, G0 - 24); } Shake(12, .8f); Sfx("slam", 1.4f); fx.Bits(bead.cx, G0, 20, Pale, 420, -1.57f, 2); if (g.snd.Track != cfg.music) g.snd.Music(cfg.music);
        }

        // ================================================================= drawing
        readonly Vector3[] p10 = new Vector3[10];
        protected override void Draw(float dt)
        {
            if (doll == null || rig == null) return; if (tear != null) Tearing(g.frozen && dt < .003f ? dt * 50 : dt); bool behind = tear != null && !tear.still; doll.tint = new Color(dim, dim * .98f, Min(1, dim * 1.04f)); doll.hit = flashT > 0; doll.Draw(dt); float t = age; var off = new Vector2(tr.position.x * 32, -tr.position.y * 32) - new Vector2(cx, y + h); Vector2 P(Vector2 q) => At(q) + off;
            for (int j = 0; j < tails.Count; j++) { var q = tails[j]; bool on = doll.solid > .5f && dim > .8f && doll.dying < .3f && !behind; if (q.l.enabled != on) { q.l.enabled = on; if (q.core) q.core.enabled = on; } var a = P(j == 0 ? doll.Eye : doll.Hem - new Vector2(18 + j * 12, -j * 8)); q.p[0] = a; for (int i = 1; i < q.p.Length; i++) { float wv = Sin(t * 2.4f - i * .55f + q.ph) * .55f; var d = new Vector2(q.pull.x * facing * (feet == 180 ? -1 : 1), q.pull.y + wv - (falling ? 1.6f : 0)).normalized * q.seg; q.p[i] += (q.p[i - 1] + d - q.p[i]) * U.Damp(13, dt); var v = q.p[i] - q.p[i - 1]; if (v.magnitude > q.seg * 1.5f) q.p[i] = q.p[i - 1] + v.normalized * q.seg * 1.5f; if (!voided && !falling && q.p[i].y > G0 - 4) q.p[i].y = G0 - 4; } for (int i = 0; i < q.p.Length; i++) q.w[i] = U.W(q.p[i].x, q.p[i].y); q.l.SetPositions(q.w); if (q.core) q.core.SetPositions(q.w); }
            var cp = g.cam.cam.transform.position; if (sky) sky.transform.position = new Vector3(cp.x, cp.y, 0); night.color = Color.white.A(dark * .75f); night.transform.position = U.W(bead.cx, bead.cy); float k = doll.solid; slit.enabled = k < .98f && k > 0 && mode == "fight"; if (slit.enabled) { float s = Sin(k * PI); slit.transform.position = U.W(cx, G > y + h + 20 ? y + h : y + h - 6); slit.transform.localScale = new Vector3(1.7f, .25f + s * .9f, 1); slit.color = Color.white.A(k < .05f ? .25f : .9f * (1 - k) + .1f); }
            gash.enabled = gashT > .01f; gash.color = Color.white.A(gashT); gash.transform.localScale = new Vector3(.8f, .8f * Min(1, gashT * 1.4f), 1); Rift(dt); Falling(dt); lamp.transform.position = U.W(cx, cy); lamp.intensity += ((mode == "dormant" ? 0 : doll.solid * (phase > 2 ? 1.1f : phase > 1 ? .75f : .35f)) - lamp.intensity) * U.Damp(5, dt);
            trail.enabled = trailT > 0; if (trail.enabled) { for (int i = 0; i < 5; i++) { var q = Vector2.Lerp(trailA, trailB, i / 4f); trail.SetPosition(i, U.W(q.x, q.y)); } trail.widthMultiplier = .55f; trail.startColor = trail.endColor = Lilac.A(Mathf.Clamp01(trailT * 2)); }
            foreach (var r in rips) { float u = r.t < .15f ? r.t / .15f : r.t > r.life ? Max(0, 1 - (r.t - r.life) / .3f) : 1; var s = r.pic.transform.localScale; s.y = u * (1 + .09f * Sin(t * 11 + r.pic.transform.position.x)); r.pic.transform.localScale = s; r.pic.color = Color.white.A(Min(1, u * 1.5f)); }
            foreach (var s in seams) s.pic.color = Color.white.A(s.pop ? Mathf.Clamp01(s.at * 3) : Min(.9f, s.t * 4));
            bool tied = tetherT > 0; tether.enabled = tied; if (tied) Sag(tether, new Vector2(bead.cx, bead.cy), HandB, t); for (int i = 0; i < lines.Count; i++) { bool on = i < hooks.Count && !hooks[i].dead; lines[i].enabled = on; if (on) Sag(lines[i], HandB, new Vector2(hooks[i].cx, hooks[i].cy), t); } if (lines.Count > 0 && !hooks.Exists(q => !q.dead)) { foreach (var l in lines) Kit.Kill(l.gameObject); lines.Clear(); hooks.Clear(); }
        }
        void Sag(LineRenderer l, Vector2 a, Vector2 b_, float t) { l.positionCount = 10; for (int i = 0; i < 10; i++) { float u = i / 9f; var q = Vector2.Lerp(a, b_, u); p10[i] = U.W(q.x + Sin(t * 30 + u * 9) * 5 * Sin(u * PI), q.y + 4 * u * (1 - u) * 18); } l.SetPositions(p10); }
        /// The slit it comes through, the eye that watches from inside it, and the points of the shears.
        void Rift(float dt)
        {
            bool on = rift > 4 && mode is "dormant" or "intro" && rift > 4; riftRim.enabled = riftCore.enabled = on; if (on) { float wd = Min(.62f, rift / 260) * (1 + .06f * Sin(age * 2.3f)); for (int i = 0; i < 5; i++) { var q = U.W(cx + Sin(i * 2.1f) * 3, riftY + rift * (i / 4f - .5f)); riftRim.SetPosition(i, q); riftCore.SetPosition(i, q); } riftRim.widthMultiplier = wd * 1.9f; riftCore.widthMultiplier = wd; riftRim.startColor = riftRim.endColor = Lilac.A(.75f); riftCore.startColor = riftCore.endColor = Ink; }
            float blink = Sin(age * .9f) > .985f ? .1f : 1; eye.enabled = on && !Met && beat < 4; if (eye.enabled) { eye.transform.position = U.W(cx + Clamp((bead.cx - cx) / 60, -6, 6), Lerp(G - 250, riftY, 0) + Clamp((bead.cy - G + 250) / 60, -5, 5)); eye.transform.localScale = new Vector3(.7f, .7f * blink, 1); }
            bool tips = mode == "intro" && !Met && tip > .02f && beat < 4; tipA.enabled = tipB.enabled = tips; if (tips) { var p = U.W(cx, riftY + rift / 2 - 20); float s = facing < 0 ? 238 : -58, o = 4 + tipOpen * 26; tipA.transform.position = tipB.transform.position = p; tipA.transform.localScale = new Vector3(tip, -1, 1); tipB.transform.localScale = new Vector3(tip, 1, 1); tipA.transform.localRotation = Quaternion.Euler(0, 0, s - o); tipB.transform.localRotation = Quaternion.Euler(0, 0, s + o); }
        }
        /// Everything that goes past while they fall, and the pieces of ground that come and go.
        void Falling(float dt)
        {
            rush = Mathf.MoveTowards(rush, rushTo, dt * 1.6f); veilA = Mathf.MoveTowards(veilA, veilTo, dt * 1.8f); var c = g.cam.cam; float hh = c.orthographicSize + 4, hw = hh * c.aspect; var cp = c.transform.position; veil.enabled = veilA > .01f; if (veil.enabled) { veil.color = new Color(.055f, .02f, .1f, veilA); veil.transform.position = new Vector3(cp.x, cp.y, 0); veil.transform.localScale = new Vector3(hw * 2, hh * 2, 1); }
            if (skyA) { float H = skyA.sprite.bounds.size.y * 2.1f, W = skyA.sprite.bounds.size.x * 2.1f; skyT = (skyT + dt * (rush * 26 + .25f)) % (H * 2); skyA.enabled = skyB.enabled = veilA > .01f; for (int i = 0; i < 2; i++) { var r = i == 0 ? skyA : skyB; float Y = Mathf.Repeat(skyT + i * H, H * 2) - H; r.transform.position = new Vector3(cp.x - bead.cx * .003f + 2, cp.y + Y, 0); r.transform.localScale = new Vector3(2.1f, i == 0 ? 2.1f : -2.1f, 1); r.color = new Color(.5f, .4f, .6f, veilA * .8f); } }
            if (veilA > .2f && drift.Count == 0) for (int i = 0; i < 46; i++) { bool line = i % 2 == 0; float k = .25f + i / 40f; var r = Art.Put(g.actors, line ? "fx/white" : N + Pick(new[] { "scrap1", "scrap2", "chip1", "pin", "scrap1", "scrap2" }), i > 42 ? Art.Front : Art.Guide + 3, default, 1, 0, false); if (line) r.transform.localScale = new Vector3(.03f + .05f * k, 4 + 8 * k, 1); else { r.transform.localScale = Vector3.one * (.22f + .8f * k * k); } drift.Add(new Drift { r = r, k = i > 42 ? 1.7f : k, x = i > 42 ? Rand(.6f, 1.1f) * (i % 4 < 2 ? 1 : -1) : Rand(-1.2f, 1.2f), t = Rand(-1, 1), spin = line ? 0 : Rand(-30, 30) }); if (i > 42 && !line) r.color = new Color(.05f, .02f, .08f, 1); }
            foreach (var q in drift) { q.t += dt * rush * 3.1f * q.k + dt * .03f * q.k; if (q.t > 1.3f) { q.t = -1.3f; q.x = q.k > 1.5f ? Mathf.Sign(q.x) * Rand(.6f, 1.1f) : Rand(-1.2f, 1.2f); } bool line = q.spin == 0; q.r.transform.position = new Vector3(cp.x + q.x * hw - bead.cx * .004f * q.k, cp.y + q.t * hh, 0); if (!line) q.r.transform.Rotate(0, 0, q.spin * dt); float dimmer = .3f + .7f * Min(1, q.k); if (veilA < .3f) { float rest_ = q.k < .8f && !line ? .5f : 0; q.r.color = Color.Lerp(new Color(.2f, .12f, .28f, mode == "dying" ? 0 : rest_), new Color(.25f, .15f, .34f, .8f), veilA / .3f * (line ? 0 : 1)); continue; } q.r.color = q.k > 1.5f && !line ? new Color(.05f, .02f, .08f, veilA * .9f * Min(1, rush)) : line ? Vio.A(veilA * (.1f + .7f * Min(1, rush)) * Min(1, q.k)) : new Color(dimmer, dimmer * .8f, dimmer * 1.15f, veilA * Lerp(q.k < .55f ? .5f : .0f, 1, Min(1, rush * 1.3f))); }
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                var q = loose[i]; q.t += dt; var p = q.r.transform.position; if (q.v >= 0) { q.v += 40 * dt; p.y -= q.v * dt; q.r.transform.Rotate(0, 0, dt * 9 * (i % 2 == 0 ? 1 : -1)); } else { float k = Min(1, q.t / .55f), e = 1 - (1 - k) * (1 - k); p.y = Mathf.Lerp(-(G0 + 420) / 32, -G0 / 32, e); if (k >= 1) { q.isle.up = true; Carve(q.isle.x0, F0, q.isle.n, 2, '#'); Free_(); Sfx("hang", .8f); } } q.r.transform.position = p;
                if (q.v >= 0 ? q.t > 2.5f : q.isle.up) { Kit.Kill(q.r.gameObject); loose.RemoveAt(i); }
            }
            foreach (var s in isles) foreach (var (l, X) in new[] { (s.a, s.L + 40), (s.b, s.R - 40) }) { bool on = s.up; if (!on) foreach (var q in loose) if (q.isle == s && q.v < 0) on = true; l.enabled = on; if (on) { l.SetPosition(0, U.W(X, G0 + 6)); l.SetPosition(1, U.W(X + Sin(age * 1.4f + X) * 6, arena.y - 400)); } }
        }

        // ================================================================= a cut through the world: first chalk, then a slit with nothing in it
        class Cut : Ent
        {
            readonly Unraveller o; readonly Vector2 A, B; readonly float warn, live, W; readonly string sfx; readonly LineRenderer halo, core, rim; readonly Fx.LineWarning chalk; bool on; float end = -1; static readonly AnimationCurve Lens = new AnimationCurve(new Keyframe(0, .1f), new Keyframe(.12f, .9f), new Keyframe(.5f, 1), new Keyframe(.88f, .9f), new Keyframe(1, .1f));
            public Cut(Unraveller o, Vector2 a, Vector2 b_, float warn, float live, float W, string sfx) : base(o.g, a.x, a.y, 1, 1, "cut")
            {
                this.o = o; A = a; B = b_; this.warn = warn / o.speedMul; this.live = live; this.W = W; this.sfx = sfx; LineRenderer L(int order, Material m) { var l = Art.Thread(tr, .1f, order); l.sharedMaterial = m; l.textureMode = LineTextureMode.Stretch; l.textureScale = Vector2.one; l.positionCount = 5; for (int i = 0; i < 5; i++) { var q = Vector2.Lerp(a, b_, i / 4f); l.SetPosition(i, U.W(q.x, q.y)); } l.widthCurve = Lens; l.enabled = false; return l; }
                halo = L(Art.Actor + 10, o.soft); rim = L(Art.Actor + 11, Art.Unlit); core = L(Art.Actor + 12, Art.Unlit); chalk = o.WarnLine(a.x, a.y, b_.x, b_.y, W + 4, warn);
            }
            /// Only the light of it, where the shears have just closed.
            public Cut(Unraveller o, Vector2 a, Vector2 b_) : this(o, a, b_, 0, .07f, 11, null) { show = true; chalk.dead = true; }
            readonly bool show; public void End() { if (end < 0) end = age; chalk.dead = true; } public override bool Harmful => on && end < 0 && !show;
            public override IEnumerable<Box> HitBoxes() { var hb = bead.Hurtbox; var q = new Vector2(bead.cx, bead.cy); var d = B - A; var c = A + d * Mathf.Clamp01(Vector2.Dot(q - A, d) / Max(1, d.sqrMagnitude)); if ((q - c).magnitude < W * .5f + Min(hb.w, hb.h) * .45f) yield return hb; }
            public override void Step(float dt) { if ((o.dead || o.mode != "fight") && end < 0) End(); if (end >= 0) { if (age > end + .25f) dead = true; return; } if (!on && age >= warn) { on = true; chalk.dead = true; if (sfx != null) { g.snd.Play(sfx, 1.2f); g.cam.AddTrauma(.18f); } if (!show) { g.Add(new Frayed(o, A, B)); var m = Vector2.Lerp(A, B, .6f); g.fx.Spark(m.x, m.y, 8, Pale, 420); } } if (age >= warn + live) End(); }
            public override void Render(float a, float dt) { halo.enabled = rim.enabled = core.enabled = on; if (!on) return; float f = end < 0 ? 1 : Mathf.Clamp01(1 - (age - end) / .25f), k = Mathf.Clamp01((age - warn) / .06f) * f * W / 32; halo.widthMultiplier = k * 5.5f; rim.widthMultiplier = k * 1.7f; core.widthMultiplier = k * 1.15f; halo.startColor = halo.endColor = Vio.A(.6f * f); rim.startColor = rim.endColor = Lilac; core.startColor = core.endColor = Ink; }
        }

        // ================================================================= a needle on a thread. Cut loose it comes down point first, stands in the floor a moment, and can be bounced on
        class Pin : Ent
        {
            readonly Unraveller o; readonly LineRenderer line; readonly SpriteRenderer pic; readonly float hang, top; string st = "in"; float t, tilt; public bool told; static int count; const float L = 112; public bool Hanging => st == "in" || st == "hang"; public float Hang => hang;
            public Pin(Unraveller o, float X, float hang) : base(o.g, X - 11, o.arena.y - 120, 22, L, "pin") { this.o = o; this.hang = hang; top = o.arena.y - 20; line = Art.Thread(tr, .05f, Art.Actor + 2, new Color(.91f, .78f, 1)); line.positionCount = 2; line.sharedMaterial = o.yarn; pic = Art.Put(tr, N + "pin", Art.Actor + 3, new Vector2(0, L / 32)); y = top - L; tilt = Rand(-3, 3); }
            protected override float Rate => Game.Pace; public override bool Harmful => st == "fall"; public override bool Hittable => st == "stuck"; public override IEnumerable<Box> HurtBoxes() { yield return new Box(cx - 15, y - 14, 30, 74); } public override IEnumerable<Box> HitBoxes() { yield return new Box(cx - 8, y + 8, 16, L - 8); }
            public void Cut() { if (!Hanging) return; st = "fall"; vy = 240; g.snd.Play("slash", .5f, 1.5f); g.fx.Bits(cx, y - 20, 4, Pale, 160); } public void Away() { if (Hanging) { st = "out"; t = 0; } }
            public override bool OnBonk(float dmg, int dir) { g.snd.Play("clink"); g.fx.Spark(cx, y + 10, 5, Palette.Steel); if (bead.dir.y <= 0) Break(); return true; } void Break() { dead = true; g.fx.Bits(cx, y + 50, 8, Pale, 260); }
            public override void Step(float dt)
            {
                if (o.dead || o.mode != "fight") { if (st == "stuck") Break(); else dead = true; return; } t += dt; switch (st)
                {
                    case "in": y = Lerp(top - L, hang, 1 - Mathf.Exp(-t * 7)); if (t > .7f) st = "hang"; break; case "hang": y = hang; break; case "out": y -= 900 * dt; if (y < top - L) dead = true; break;
                    case "fall": { vy += 2600 * dt; y += vy * dt; float gy = o.Under(cx, y + L * .5f); if (y + L > gy + 22) { y = gy + 22 - L; st = "stuck"; t = 0; g.snd.Play("thrust", .7f, 1.2f); g.fx.Bits(cx, gy - 4, 5, Vio, 240, -1.57f, 1.6f); if (o.phase > 1 && ++count % 2 == 0) o.FireAt(cx, gy - 50, 260, new Opt { art = "shot/unraveller_end", tint = Vio, r = 8, life = 2.4f, ignoreWalls = true, parry = true }); } if (y > room.PxH + 40) dead = true; break; }
                    case "stuck": if (t > 1.7f || o.Under(cx, y + L * .5f) > y + L + 20) Break(); break;
                }
            }
            public override void Render(float a, float dt) { var p = Shown(a); tr.localPosition = U.W(p.x + w / 2, p.y + h); bool up = Hanging || st == "out"; line.enabled = up; if (up) { line.SetPosition(0, U.W(cx, o.arena.y - 40)); line.SetPosition(1, U.W(p.x + w / 2, p.y - 36)); } pic.transform.localRotation = Quaternion.Euler(0, 0, up ? Sin(age * 2 + cx) * 3 : st == "stuck" ? tilt + Mathf.Exp(-t * 7) * Sin(t * 45) * 6 : 0); }
        }
        /// Below the last piece of ground there is nothing. Falling into it is the game's business; this only marks where it begins.
        class Below : Ent { readonly Unraveller o; public Below(Unraveller o) : base(o.g, 0, o.room.PxH + 40, o.room.PxW, 400, "below") { this.o = o; } public override bool Harmful => o.voided && !o.falling && o.mode == "fight"; public override void Step(float dt) { if (o.dead) dead = true; } }

        // ================================================================= a hollow copy: it cuts once, a lunge or a slit, then comes apart. One Bonk unmakes it
        class Copy : Mob
        {
            readonly Unraveller o; readonly Puppet doll; readonly bool slash; readonly Transform body; float t, aim; string state = "wait"; Fx.LineWarning mark; Vector2 v; const float DASH = 440;
            public Copy(Unraveller o, Vector2 at, float delay, bool slash) : base(o.g, at.x - 60, at.y - 120, 120, 240, "copy") { this.o = o; this.slash = slash; t = -delay; hittable = harmful = false; hp = maxHp = 1; body = Kit.Node("body", tr); doll = new Puppet(new Rig(body, "boss/unraveller", Art.Actor)) { solid = 0, broken = o.doll.broken, tint = new Color(.8f, .62f, 1, .62f) }; }
            void Go(string s) { state = s; t = 0; }
            public override void Step(float dt)
            {
                if (o.dead || o.mode != "fight") { Vanish(); return; } t += dt; doll.Step(dt); doll.gap = Mathf.Max(0, o.Gd(cx) - (y + h)); if (t < 0) return; if (state is "wait" or "tele") facing = DirToPlayer();
                switch (state)
                {
                    case "wait": doll.solid = Min(1, t / .3f); hittable = t > .2f; if (t > .5f) { Go("tele"); doll.To("midWind"); g.snd.Play("charge", .7f, 1.3f); if (!slash) mark = o.WarnLine(cx, cy, cx, cy, 74, .7f * o.speedMul); } break;
                    case "tele": if (t < .42f) aim = Atan2(bead.cy - cy, bead.cx - cx); if (mark != null) { mark.a = new Vector2(cx, cy); mark.b = new Vector2(Clamp(cx + Cos(aim) * DASH, o.L0 + 40, o.L1 - 40), Min(cy + Sin(aim) * DASH, o.Gd(cx) - 40)); } if (t > .7f) { facing = Cos(aim) < 0 ? -1 : 1; Go("act"); doll.To("mid"); doll.Snap(); if (slash) o.Through(new Vector2(cx, cy), aim, .45f, 14); else { g.snd.Play("dash"); g.snd.Play("slash", .8f, 1.2f); } } break;
                    case "act": harmful = !slash && t < .42f; if (harmful) { x = Clamp(x + Cos(aim) * DASH / .42f * dt, o.L0, o.L1 - w); y = Min(y + Sin(aim) * DASH / .42f * dt, o.Gd(cx) - h + 60); } if (t > (slash ? .85f : .6f)) { harmful = false; Go("fade"); } break;
                    case "fade": hittable = false; doll.solid = Max(0, 1 - t / .3f); if (t > .3f) dead = true; break;
                }
            }
            public void Vanish() { if (dead) return; dead = true; if (mark != null) mark.dead = true; g.fx.Bits(cx, cy, 16, Pale, 320); g.fx.Ring(cx, cy, 10, 70, .4f, Vio); } public override bool OnBonk(float dmg, int dir) { if (!hittable) return false; g.snd.Play("tangleFree"); Vanish(); return true; } public override void Hurt(float dmg, int dir, string src) { if (hittable) Vanish(); }
            public override IEnumerable<Box> HurtBoxes() { yield return new Box(x + 20, y - 10, w - 40, h - 10); } public override IEnumerable<Box> HitBoxes() { yield return new Box(cx - 40, cy - 45, 80, 90); }
            public override void Render(float a, float dt) { base.Render(a, dt); body.localScale = new Vector3(-facing, 1, 1); body.localPosition = new Vector3(0, Mathf.Max(0, y + h + 8 - o.Gd(cx)) / 32, 0); doll.Draw(dt); }
        }
    }
}
