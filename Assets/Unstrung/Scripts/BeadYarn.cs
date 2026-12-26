using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Bead is a ball of yarn, so whatever it does with yarn it does with itself. Every trick pays some out and leaves Bead smaller; it winds back in
    /// by itself, faster in a roll. Pay out the last of it and there is nothing left to be a ball of: Bead comes undone.
    public partial class Bead
    {
        // ================================================================= how much is wound on
        public const float UnrollCost = 9, CastCost = 8, SpinOffCost = 18, StitchCost = .1f; const float LooseCost = 13, CatchCost = 7, Grace = 1.4f;
        float spent, backT, undone, coilA, warnT; public bool ranOut;
        /// A length of string found anywhere is a length more to wind on.
        public float MaxYarn => 100 + 10 * Mathf.Max(0, S.notches - 3);
        /// Out there, but still tied to Bead: it comes back whole.
        float Tied { get { float t = pinned ? slack * StitchCost : 0; foreach (var l in lines) t += UnrollCost; return t; } }
        public float Yarn => MaxYarn - spent - Tied; public float YarnK => Mathf.Clamp01(Yarn / MaxYarn); public bool Undone => undone > 0; public float UndoneK => Mathf.Clamp01(undone / Grace);
        void Pay(float n, float wait = .35f) { if (Dev.EndlessSpin && Dev.On) return; spent = Mathf.Max(spent, Mathf.Min(MaxYarn - Tied, spent + n)); backT = Mathf.Max(backT, wait); }
        public void WindIn(float n) => spent = Mathf.Max(0, spent - n);
        /// All of it back on the ball, and nothing left lying about.
        public void Refill() { spent = undone = backT = 0; ranOut = false; caught.Clear(); foreach (var l in lines) Drop(l); lines.Clear(); foreach (var y in yoyos) y.Kill(); yoyos.Clear(); foreach (var n in nets) n.Kill(); nets.Clear(); foreach (var c in casts) Kit.Kill(c.l.gameObject); casts.Clear(); }

        void YarnStep(float dt)
        {
            burstT -= dt; backT -= dt; if (undone > 0 && m.grounded) backT = 0; if (backT <= 0 && spent > 0) { bool stood = m.grounded || m.clinging || m.mode is BeadMotor.Mode.Hang or BeadMotor.Mode.Magnet; spent = Mathf.Max(0, spent - dt * (stood ? Rolling ? 44 : 24 : m.inWater ? 18 : 6)); if (spent > 0 && Rolling && U.Chance(24)) { float a = U.Rand(0, 6.28f); g.fx.Fluff(cx + Mathf.Cos(a) * 26, cy + Mathf.Sin(a) * 26, 1, Palette.Red.A(.7f), 90, a + Mathf.PI, .2f, .2f, .22f); } }
            if (m.gliding && !m.lifted) Pay(LooseCost * (S.Can("glideUp") ? .5f : 1) * dt, .3f);
            Lines(dt); YoYos(dt); Nets(dt); Tangle(dt); Casts(dt); Unravelling(dt);
        }
        void Unravelling(float dt)
        {
            warnT -= dt; if (dead) return; if (Yarn > 2 || Yarn > 0 && undone <= 0 || g.god || g.Safe || locked || reeling) { undone = 0; if (Yarn < MaxYarn * .28f && !locked && warnT <= 0) { warnT = .5f; g.snd.Play("tick", .7f, 1.5f - YarnK); } return; }
            if (undone <= 0) { undone = 1e-3f; g.SlowMo(.45f, .5f); g.snd.Play("unravel", .8f, .7f); g.cam.AddTrauma(.25f); g.fx.Text(cx, cy - 38, pinned ? Hud.Keys("Out of yarn! {stitch}") : m.gliding ? "Out of yarn! Let go!" : "Out of yarn!", Palette.Candle, 16); if (!S.Has("tut_undone")) { S.Set("tut_undone"); g.hud.Hint(pinned ? "Bead is all paid out. {stitch} reels it back in." : "Nothing left on the ball. Touch the ground and it winds back in."); } }
            undone += dt; if (U.Chance(50)) g.fx.Bits(cx, cy, 1, Palette.Red, 260); if (warnT <= 0) { warnT = .16f; g.snd.Play("tick", 1, 1.2f + undone); g.cam.AddTrauma(.06f); }
            if (undone < Grace) return; ranOut = true; S.hp = 0; g.fx.Unravel(cx, cy, Palette.Red); Die();
        }

        // ================================================================= Unroll: Bead lets go of its shape, runs along the ground as a line, and is a ball again at the other end
        /// The yarn between where Bead was and where it is. Pulled tight (Taut Line) it trips small foes and stops shots.
        class Line { public Vector2 a, b, v; public float t, life, home; public bool going = true, tight; public LineRenderer l; public Transform coil; public readonly HashSet<Mob> cut = new HashSet<Mob>(); }
        readonly List<Line> lines = new List<Line>(); static void Drop(Line l) { if (l.l) Kit.Kill(l.l.gameObject); if (l.coil) Kit.Kill(l.coil.gameObject); }
        float unrollK = 1;
        void Unroll() { while (lines.Count > 3) { Drop(lines[0]); lines.RemoveAt(0); } bool tight = S.Can("dashUp"); var c = new Vector2(cx, cy); var n = new Line { a = c, b = c, tight = tight, life = tight ? 1.5f : .5f, l = Art.Thread(root.parent, .15f, Art.Hero - 2), coil = Art.Put(root.parent, "bead/wound", Art.Hero - 1).transform }; n.l.positionCount = 15; lines.Add(n); unrollK = .3f; }
        void Lines(float dt)
        {
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var s = lines[i]; s.t += dt; if (s.going) { s.b = new Vector2(cx, cy); if (!m.dashing || i < lines.Count - 1) { s.going = false; s.t = 0; if ((s.a - s.b).magnitude < 26) { Drop(s); lines.RemoveAt(i); continue; } if (s.tight) g.snd.Play("hook", .5f, 1.5f); } }
                else if (s.t > s.life) { s.home += dt / .2f; if (s.home >= 1) { Drop(s); lines.RemoveAt(i); spent = Mathf.Min(MaxYarn, spent + UnrollCost * .35f); g.snd.Play("rustle", .3f, 1.7f); continue; } }
                if (!s.tight || s.going || s.home > 0) continue; foreach (var e in g.ents)
                {
                    if (e.dead) continue; if (e is Shot q && q.Harmful && !q.stuck && !q.o.Area && Near(q.Rect(), s.a, s.b)) { q.Die(true); s.v.y += 40; g.snd.Play("parry", .5f, 1.4f); g.fx.Ring(q.cx, q.cy, 4, 30, .2f, Palette.Red); }
                    else if (e is Foe f && f.hittable && f.b.h < 70 && !s.cut.Contains(f) && Crosses(f, s.a, s.b)) { s.cut.Add(f); s.v.y += 60; Prick(f, Bonk * .5f); f.Throw((f.vx >= 0 ? 1 : -1) * 150, -230, .8f); g.snd.Play("whip", .7f, 1.3f); }
                }
                s.v.y = Mathf.Lerp(s.v.y, 0, dt * 6);
            }
        }
        void DrawLines(Vector3 c)
        {
            foreach (var s in lines)
            {
                float h = 1 - (1 - s.home) * (1 - s.home); var to = s.going || s.home > 0 ? c : U.W(s.b.x, s.b.y); var from = Vector3.Lerp(U.W(s.a.x, s.a.y), c, h); float D = (to - from).magnitude, sag = s.going || s.tight && s.home <= 0 ? 0 : Mathf.Min(.32f, s.t * 1.6f) * (1 - h);
                for (int i = 0; i < 15; i++) { float k = i / 14f, arch = Mathf.Sin(k * Mathf.PI); var p = Vector3.Lerp(from, to, k); p.y += -arch * sag + (s.going ? Mathf.Sin(k * D * 5 - Time.time * 40) * .05f * arch : s.tight ? Mathf.Sin(Time.time * 60) * (.008f + s.v.y * .003f) * arch : Mathf.Sin(k * 9) * .03f * arch); s.l.SetPosition(i, p); }
                s.l.widthMultiplier = s.going ? .2f : s.tight ? .13f : .15f; float left = s.going ? Mathf.Clamp01(1 - s.t / BeadMotor.DashTime) : 0; s.coil.gameObject.SetActive(left > .02f); s.coil.position = from; s.coil.localScale = Vector3.one * (.25f + left * .7f) * Loose; s.coil.localRotation = Quaternion.Euler(0, 0, s.t * -1500 * m.dashDir);
            }
        }

        // ================================================================= Loosen: a ball shaken out into a big soft tangle hardly falls at all, and what flies into it stays there until it is pulled tight
        readonly List<(Sprite s, Color c, float a, float r)> caught = new List<(Sprite, Color, float, float)>(); readonly List<SpriteRenderer> held = new List<SpriteRenderer>(); bool wasLoose; int MostCaught => S.Can("glideUp") ? 14 : 8; public bool Loosened => m.gliding && !dead;
        void Tangle(float dt)
        {
            bool on = Loosened; if (on && !wasLoose) { g.snd.Play("rustle", .9f, .8f); g.fx.Bits(cx, cy, 5, Palette.Red, 160); } if (on)
            {
                var net = new Box(cx - 34, cy - 40, 68, 66); foreach (var e in g.ents) if (e is Shot q && !q.dead && q.Harmful && !q.stuck && !q.o.Area && (q.Damage < 2 && q.r < 17 || S.Can("glideUp") && q.r < 34) && caught.Count < MostCaught && Yarn > 14 && q.Rect().Hits(net)) { caught.Add((q.Picture, q.Tint, Mathf.Atan2(cy - q.cy, q.cx - cx), U.Rand(.35f, .7f))); q.dead = true; Pay(CatchCost * (S.Can("glideUp") ? .5f : 1)); g.snd.Play("hook", .7f, .9f + caught.Count * .08f); g.fx.Ring(q.cx, q.cy, 14, 4, .18f, Palette.Red); Impulse(1.12f, .9f); }
            }
            else if (wasLoose) { g.snd.Play("whip", .5f, 1.5f); Impulse(.8f, 1.2f); if (caught.Count > 0 && !dead && stun <= 0) Tighten(); caught.Clear(); }
            wasLoose = on;
        }
        /// Pulled tight: everything in the tangle goes back out at whoever is nearest.
        void Tighten()
        {
            int n = caught.Count; var q = Nearest(cx, cy, 1000); float a = q != null ? Mathf.Atan2(Close(q, cx, cy).y - cy, q.cx - cx) : m.facing > 0 ? 0 : Mathf.PI; g.snd.Play("shard", .9f, 1.1f); g.snd.Play("whip", 1); g.HitStop(.05f); g.cam.AddTrauma(.1f + .03f * n); g.fx.Ring(cx, cy, 34, 8, .2f, Palette.Red);
            for (int i = 0; i < n; i++) { float d = (i - (n - 1) / 2f) * Mathf.Min(.13f, .7f / n); g.Add(new Shot(g, cx, cy, Mathf.Cos(a + d) * 760, Mathf.Sin(a + d) * 760, new Opt { friendly = true, dmg = Mathf.Round(Bonk * (S.Can("glideUp") ? 1.1f : .8f)), art = "shot/yarnback", r = 9, life = 1.5f, tint = Color.white })); }
        }
        /// Loops thrown out all round and swinging back through the middle, with the eyes somewhere in there.
        void Chute(Vector3 c, float dt)
        {
            chuteK = Mathf.MoveTowards(chuteK, Loosened ? 1 : 0, dt * (Loosened ? 6 : 11)); bool on = chuteK > .02f; foreach (var l in chute) l.enabled = on; for (int i = 0; i < Mathf.Max(held.Count, caught.Count); i++) { if (i >= held.Count) held.Add(Art.Put(root.parent, "fx/mote", Art.Hero + 3)); bool h = on && i < caught.Count; held[i].enabled = h; if (!h) continue; var q = caught[i]; float a = q.a + Time.time * 1.3f; held[i].sprite = q.s ? q.s : held[i].sprite; held[i].color = q.c; float big = held[i].sprite.bounds.size.x; held[i].transform.localScale = Vector3.one * (.42f / Mathf.Max(.01f, big)); held[i].transform.position = c + new Vector3(Mathf.Cos(a) * q.r * 1.3f, Mathf.Sin(a) * q.r + .1f, 0) * chuteK; }
            if (!on) return; float k = chuteK * chuteK * (3 - 2 * chuteK), T = Time.time, lean = Mathf.Clamp(-m.vx / 900, -.35f, .35f), thin = Mathf.Lerp(.72f, 1, YarnK);
            for (int n = 0; n < chute.Count; n++)
            {
                var l = chute[n]; if (l.positionCount != 34) { l.positionCount = 34; l.loop = true; } float p = n * 1.05f + T * (n % 2 == 0 ? .5f : -.38f), lobes = 3 + n % 3, w = 1.2f - n * .05f; for (int i = 0; i < 34; i++) { float t = i / 34f * 6.2832f, r = w * (.66f + .34f * Mathf.Sin(t * lobes + n * 2 + Mathf.Sin(T * 1.9f + n) * .5f)), X = Mathf.Cos(t + p) * r * 1.08f, Y = Mathf.Sin(t + p) * r * .82f; l.SetPosition(i, c + new Vector3(X * thin + lean * (Y + .4f), .16f + Y * thin + Mathf.Sin(T * 5 + X * 2) * .04f, 0) * k); }
                l.widthMultiplier = n % 2 == 0 ? .1f : .08f;
            }
        }

        // ================================================================= Cast On: a loop of itself, thrown down and sprung from
        class Loop_ { public Vector2 at; public float t; public LineRenderer l; } readonly List<Loop_> casts = new List<Loop_>();
        void CastOn() { Pay(CastCost); var l = Art.Thread(root.parent, .14f, Art.Hero - 2); l.positionCount = 22; l.loop = true; casts.Add(new Loop_ { at = new Vector2(cx, m.b.y + m.b.h + 6), l = l }); }
        void Casts(float dt) { for (int i = casts.Count - 1; i >= 0; i--) if ((casts[i].t += dt) > .42f) { Kit.Kill(casts[i].l.gameObject); casts.RemoveAt(i); } }
        void DrawCasts(Vector3 c)
        {
            foreach (var q in casts) { float k = q.t / .42f, press = Mathf.Exp(-q.t * 11) * Mathf.Cos(q.t * 34), rx = .62f * (1 + press * .55f) * (1 - k * k), ry = .3f * (1 - press * .75f) * (1 - k * k); var o = Vector3.Lerp(U.W(q.at.x, q.at.y), c, k * k * k); for (int i = 0; i < 22; i++) { float a = i / 22f * 6.2832f; q.l.SetPosition(i, o + new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry + Mathf.Sin(a * 3 + q.t * 30) * .03f, 0)); } }
        }

        // ================================================================= Yo-yo: the far end, with a button on it. Out, round and round, and back to the hand
        class YoYo
        {
            public Vector2 home, tip, at; public float t, life, big; public bool live; public LineRenderer l; public Transform pic; public Shot hit;
            public void Kill() { if (l) Kit.Kill(l.gameObject); if (pic) Kit.Kill(pic.gameObject); if (hit != null) hit.dead = true; }
        }
        readonly List<YoYo> yoyos = new List<YoYo>(); const float YoOut = .17f, YoBack = .2f;
        void Throw(float X, float Y, float a, bool live, bool up, float mul, Action<Mob> cut)
        {
            float far = up ? 330 : 262, r = up ? 27 : 20, L = 0; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); while (L < far && !g.room.Blocked(X + d.x * (L + 14) - 7, Y + d.y * (L + 14) - 7, 14, 14)) L += 8;
            var y = new YoYo { home = new Vector2(X, Y), tip = new Vector2(X, Y) + d * L, at = new Vector2(X, Y), life = up ? 1.15f : .92f, big = r, live = live, l = Art.Thread(root.parent, .085f, Art.Hero - 2), pic = Art.Put(root.parent, "shot/yoyo", Art.Hero + 1).transform }; y.l.positionCount = 14; y.pic.localScale = Vector3.one * (r * 2.3f / U.T);
            y.hit = new Shot(g, X, Y, d.x, d.y, new Opt { friendly = true, onSting = cut, dmg = Mathf.Max(1, Mathf.Round((up ? 9 : 5) * mul)), multi = up ? 6 : 5, art = "none", life = y.life, r = 0, boxW = r * 2.2f, boxH = r * 2.2f, follow = () => y.at }); g.Add(y.hit); yoyos.Add(y);
        }
        void YoYos(float dt)
        {
            for (int i = yoyos.Count - 1; i >= 0; i--)
            {
                var y = yoyos[i]; y.t += dt; if (y.live) y.home = new Vector2(cx, cy); if (y.t >= y.life) { y.Kill(); yoyos.RemoveAt(i); if (y.live) { g.snd.Play("hook", .5f, 1.3f); Impulse(1.1f, .92f); } continue; }
                float o = Mathf.Clamp01(y.t / YoOut), b = Mathf.Clamp01((y.t - (y.life - YoBack)) / YoBack); o = 1 - (1 - o) * (1 - o); y.at = Vector2.Lerp(y.home, y.tip, o * (1 - b * b)); if (o >= 1 && b <= 0) { float w = (y.t - YoOut) * 15; y.at += new Vector2(Mathf.Cos(w), Mathf.Sin(w)) * 9; if (U.Chance(20)) g.fx.Spark(y.at.x, y.at.y, 1, Palette.Candle, 180, w, .6f, .1f, .2f); }
            }
        }
        void DrawYoYos(Vector3 c) { foreach (var y in yoyos) { var from = y.live ? c : U.W(y.home.x, y.home.y); var to = U.W(y.at.x, y.at.y); y.pic.position = to; y.pic.localRotation = Quaternion.Euler(0, 0, -y.t * 1500); for (int i = 0; i < 14; i++) { float k = i / 13f; y.l.SetPosition(i, Vector3.Lerp(from, to, k) + new Vector3(0, Mathf.Sin(k * 12 - y.t * 40) * .05f * Mathf.Sin(k * Mathf.PI), 0)); } } }

        // ================================================================= Cast Net: thrown overhead, opens, comes down. Shots stay in it and so do small foes
        class Net { public Vector2 from, top, at; public bool up, shut; public int kept; public float mul = 1; public Action<Mob> cut; public float t, open, w = 176, h = 92; public readonly List<LineRenderer> l = new List<LineRenderer>(); public Shot hit; public readonly HashSet<Mob> got = new HashSet<Mob>(); public void Kill() { foreach (var q in l) if (q) Kit.Kill(q.gameObject); if (hit != null) hit.dead = true; } }
        readonly List<Net> nets = new List<Net>(); const float NetLife = 1.5f;
        void CastNet(float X, float Y, float mul, Action<Mob> cut, bool drawn)
        {
            float up = 0; while (up < 176 && !g.room.Blocked(X - 20, Y - up - 40, 40, 10)) up += 8; var n = new Net { up = drawn, mul = mul, cut = cut, from = new Vector2(X, Y), at = new Vector2(X, Y), top = new Vector2(X, Y - up) }; for (int i = 0; i < 12; i++) { var q = Art.Thread(root.parent, .06f, Art.Hero - 2); q.positionCount = 11; n.l.Add(q); } nets.Add(n);
            n.hit = new Shot(g, X, Y, 0, 1, new Opt { friendly = true, onSting = cut, dmg = Mathf.Round(8 * mul), multi = 5, art = "none", life = NetLife, r = 0, boxW = n.w, boxH = n.h, follow = () => n.at }); g.Add(n.hit);
        }
        void Nets(float dt)
        {
            for (int i = nets.Count - 1; i >= 0; i--)
            {
                var n = nets[i]; n.t += dt; if (n.t > NetLife) { n.Kill(); nets.RemoveAt(i); continue; } float u = Mathf.Clamp01(n.t / .26f); u = 1 - (1 - u) * (1 - u); n.open = Mathf.Clamp01((n.t - .06f) / .24f) * (1 - .8f * Mathf.Clamp01((n.t - 1.08f) / .14f) * (n.up ? 1 : 0)); if (n.up && !n.shut && n.t > 1.08f) Draw_(n); n.at = Vector2.Lerp(n.from, n.top, u) + new Vector2(0, Mathf.Max(0, n.t - .4f) * Mathf.Max(0, n.t - .4f) * 150); var b = new Box(n.at.x - n.w / 2 * n.open, n.at.y - n.h / 2, n.w * n.open, n.h);
                foreach (var e in g.ents) { if (e.dead) continue; if (e is Shot q && q.Harmful && !q.stuck && !q.o.Area && q.Damage < 2 && q.Rect().Hits(b)) { q.Die(true); n.kept++; g.snd.Play("hook", .4f, 1.2f); } else if (e is Foe f && f.hittable && f.b.h < 80 && !n.got.Contains(f) && f.b.Hits(b)) { n.got.Add(f); f.vx = 0; f.vy = 260; f.stunT = Mathf.Max(f.stunT, 1.4f); } }
            }
        }
        /// Drawstring: the net is pulled shut on whatever is in it, and the shots it caught are flung out at whoever is nearest.
        void Draw_(Net n)
        {
            n.shut = true; g.snd.Play("whip", 1.1f, .9f); g.snd.Play("hook", 1, .8f); g.HitStop(.05f); g.cam.AddTrauma(.2f); g.fx.Ring(n.at.x, n.at.y, 100, 10, .22f, Palette.Red); g.Add(new Shot(g, n.at.x, n.at.y, 0, 1, new Opt { friendly = true, onSting = n.cut, dmg = Mathf.Round(20 * n.mul), art = "none", life = .1f, r = 0, boxW = n.w, boxH = n.h }));
            foreach (var e in n.got) if (e is Foe f && !f.dead) f.Throw(f.cx < n.at.x ? 1 : -1, -200, 1); var to = Nearest(n.at.x, n.at.y, 1000); if (to == null) return; int c = Mathf.Min(10, n.kept); float a = Mathf.Atan2(Close(to, n.at.x, n.at.y).y - n.at.y, to.cx - n.at.x); for (int i = 0; i < c; i++) { float d = a + (i - (c - 1) / 2f) * .12f; g.Add(new Shot(g, n.at.x, n.at.y, Mathf.Cos(d) * 760, Mathf.Sin(d) * 760, new Opt { friendly = true, dmg = Mathf.Round(Bonk * .8f), art = "shot/yarnback", r = 9, life = 1.5f, tint = Color.white })); }
        }
        void DrawNets() { foreach (var n in nets) { float a = Mathf.Clamp01((NetLife - n.t) * 4), W = n.w / U.T * n.open, H = n.h / U.T * (.35f + .65f * n.open); var c = U.W(n.at.x, n.at.y); Vector3 P(float u, float v) => c + new Vector3((u - .5f) * W * (.82f + v * .3f), (.5f - v) * H + Mathf.Sin(u * Mathf.PI) * .42f * n.open + Mathf.Sin(u * 9 + n.t * 9) * .04f, 0); for (int i = 0; i < 12; i++) { var l = n.l[i]; l.startColor = l.endColor = Color.white.A(a); for (int k = 0; k < 11; k++) { float s = k / 10f; l.SetPosition(k, i < 7 ? P(i / 6f, s) : P(s, (i - 7) / 4f)); } } } }

        // ================================================================= put back on safe ground: wound up again from the loose end, and only then handed back
        float wakeT, wakeLen = 1, heldT; int heldX; LineRenderer skein; public bool Waking => wakeT > 0;
        public void Rewind(float t = .7f) { wakeT = wakeLen = t; heldX = 0; invuln = Mathf.Max(invuln, t + 1); stun = 0; m.vx = m.vy = 0; g.snd.Play("mendStart", .8f, 1.2f); }
        /// true while Bead is still being wound: nothing moves it, and nothing pressed now is kept.
        bool Rewinding(float dt)
        {
            if (wakeT <= 0) return false; if (g.Dark) return true; float was = wakeT; wakeT -= dt; if (wakeT <= 0) { heldX = GameInput.X; heldT = .4f; g.snd.Play("mend", .7f, 1.3f); g.fx.Ring(cx, cy, 6, 60, .35f, Palette.Candle); Impulse(1.3f, .8f); } return true;
        }
        /// A direction held down since before the fall does not count until it is let go of, or has had time to be meant.
        int Fresh_(int x, float dt) { if (heldT <= 0) return x; heldT -= dt; if (x != heldX || x == 0) { heldT = 0; return x; } return 0; }
        float WakeK => wakeT <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - wakeT / wakeLen * .92f));
        void DrawSkein(Vector3 c)
        {
            bool buff = buffing && buffT > 0; bool on = (wakeT > 0 || buff) && !dead; if (!skein) { if (!on) return; skein = Art.Thread(root.parent, .11f, Art.Hero - 1); skein.positionCount = 60; } skein.enabled = on; if (!on) return; float k = buff ? .62f * (1 - Mathf.Clamp01(buffT / K.mendTime)) : 1 - WakeK; for (int i = 0; i < 60; i++) { float s = i / 59f, a = s * 17 + Time.time * 11, r = .2f + s * 2.1f * k; skein.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .8f, 0)); }
        }

        // ================================================================= the last of it, shown where the eyes already are
        LineRenderer coil_;
        void DrawYarn(Vector3 c, float dt)
        {
            DrawLines(c); DrawCasts(c); DrawYoYos(c); DrawNets(); DrawSkein(c); unrollK = Mathf.MoveTowards(unrollK, 1, dt * (m.dashing ? 2.2f : 9)); if (!coil_) { coil_ = Art.Thread(root.parent, .075f, Art.Hero + 7); coil_.positionCount = 40; coil_.sharedMaterial = Art.TexMat("thread/red"); }
            float k = YarnK; coilA = Mathf.MoveTowards(coilA, dead || k > .985f || locked ? 0 : k < .35f ? 1 : .5f, dt * 4); coil_.enabled = coilA > .02f; if (!coil_.enabled) return; bool low = k < .3f, blink = low && Mathf.Repeat(Time.time * (undone > 0 ? 9 : 4), 1) < .4f; var col = (blink ? Palette.Candle : Color.white).A(coilA); coil_.startColor = coil_.endColor = col; float R0 = .8f + (Loosened ? .5f * chuteK : 0) + (low ? Mathf.Sin(Time.time * 18) * .02f : 0), end = Mathf.Max(.015f, k) * 6.2832f; for (int i = 0; i < 40; i++) { float s = i / 39f, a = Mathf.PI / 2 - s * end; coil_.SetPosition(i, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (R0 + Mathf.Sin(s * end * 9) * .012f)); }
        }
        void HideYarn() { if (coil_) coil_.enabled = false; if (skein) skein.enabled = false; foreach (var h in held) h.enabled = false; foreach (var l in lines) Drop(l); lines.Clear(); foreach (var y in yoyos) y.Kill(); yoyos.Clear(); foreach (var n in nets) n.Kill(); nets.Clear(); foreach (var q in casts) Kit.Kill(q.l.gameObject); casts.Clear(); caught.Clear(); }

        static float SpellYarn(string k) => k switch { "shard" => 30, "howl" => 40, _ => 55 };
    }
}
