using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// What a keeper leaves behind: its power, still wound in its last memory. The way out stays shut until Bead takes it.
    public class Relic : Ent
    {
        readonly string boss, power; readonly List<J> gifts; readonly Transform body; readonly LineRenderer[] winds = new LineRenderer[2]; readonly Vector2 from, to; float t, take = -1; bool shut;
        public static J PowerIn(J reward) { if (reward == null) return null; foreach (var r in reward.List ?? new List<J> { reward }) if (r.S("item") == "ability") return r; return null; }
        /// Beaten, but its gift never picked up: the game was put down at just the wrong moment.
        public static bool Owed(Save s, J info) { var p = PowerIn(info["reward"]); return p != null && !s.Can(p.S("id")); }
        /// Bosses that were beaten before they had a power to leave behind: everything else was handed over at the time, so only the power is still owed.
        static readonly HashSet<string> Later = new HashSet<string> { "glideUp", "stitchUp", "dbljumpUp", "cometUp", "howlUp" };
        public static J Left(Save s, string id, J reward) { var p = PowerIn(reward); return p != null && Later.Contains(p.S("id")) && !s.Has("left_" + id) ? J.Parse("[{\"item\":\"ability\",\"id\":\"" + p.S("id") + "\"}]") : reward; }
        public Relic(Game g, string boss, J reward, Vector2 from, Vector2 feet, bool shut) : base(g, feet.x - 24, feet.y - 74, 48, 74, "relic")
        {
            this.boss = boss; this.shut = shut; gifts = reward.List ?? new List<J> { reward }; power = PowerIn(reward).S("id"); this.from = from; to = new Vector2(feet.x, feet.y - 46); body = Kit.Node("b", tr); var h = Art.Put(body, "fx/soft", Art.Prop + 8, default, 3.2f, 0, false); h.color = Palette.Red.A(.38f); var h2 = Art.Put(body, "fx/soft", Art.Prop + 9, default, 1.7f, 0, false); h2.color = Palette.Candle.A(.45f);
            var r = Art.Put(body, Items.Icon(PowerIn(reward)), Art.Prop + 11); r.transform.localScale = Vector3.one * (1.6f / r.sprite.bounds.size.x); for (int i = 0; i < 2; i++) { winds[i] = Art.Thread(tr, .055f, Art.Prop + (i == 0 ? 10 : 12)); winds[i].positionCount = 26; } Lit(260, Palette.Red.To(Palette.Candle, .55f), 1.4f, new Vector2(0, 1.4f));
        }
        Vector2 At { get { float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 1.7f)); var p = Vector2.Lerp(from, to, k); p.y -= Mathf.Sin(k * Mathf.PI) * 70 - Mathf.Sin(age * 1.7f) * 4; return p; } }
        public override void Step(float dt) { t += dt; if (U.Chance(take >= 0 ? 90 : 14)) { float a = U.Rand(0, 6.28f), r = U.Rand(50, 130); var p = At; g.fx.Spark(p.x + Cos(a) * r, p.y + Sin(a) * r, 1, Palette.Red.To(Palette.Candle, U.Rand(0, 1)), r * 2.2f, a + PI, 0, .12f, .4f); } if (take >= 0) take += dt; else if (t > 1.8f && b.Hits(bead.m.b)) OnTouch(); }
        public override void OnTouch() { if (t < 1.8f || take >= 0 || dead || g.Locked) return; take = 0; g.scene.Play(Scenes.Take(g, this, to), Give); }
        /// The scene is over: the memory is painted, then the power is Bead's.
        void Give()
        {
            void Now()
            {
                if (dead) return; dead = true; g.fx.Pop(bead.cx, bead.cy, 460, Palette.Candle, .45f); g.fx.Ring(bead.cx, bead.cy, 10, 280, .8f, Palette.Red); g.cam.AddTrauma(.35f); bead.Impulse(1.5f, .6f); if (shut) g.SetArena(false);
                float at = .7f; foreach (var one in gifts) { var r = one; if (r.S("item") == "ability") Items.Grant(g, r, true); else { g.After(at, () => Items.Grant(g, r), true); at += .6f; } } save.Write(); g.hud.Power(power, () => { if (g.snd.Track != room.music) g.snd.Music(room.music); });
            }
            if (Scenes.Memories.TryGetValue(boss ?? "", out var lines)) g.Tale(Art.Has("ui/mem_" + boss) ? "mem_" + boss : "moon", lines, Now); else { g.hud.Flash(Palette.Bone.A(.9f), .7f); Now(); }
        }
        public override void Render(float a, float dt)
        {
            var p = At; tr.localPosition = U.W(p.x, p.y); float k = Mathf.Max(0, take); body.localScale = Vector3.one * (Mathf.Clamp01(t * 2) * (1 + Mathf.Sin(age * 2.2f) * .04f + k * .12f)); body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 1.3f) * 7 + k * k * 260);
            for (int i = 0; i < 2; i++) { var l = winds[i]; for (int q = 0; q < 26; q++) { float f = q / 25f, an = age * (1.6f + k * 5) + f * 9 + i * 1.6f, r = (.95f - k * .18f) * (1 + .1f * Mathf.Sin(f * 11 + age)); l.SetPosition(q, tr.position + new Vector3(Mathf.Cos(an) * r, Mathf.Sin(an) * r * .34f * (i == 0 ? 1 : -1) + (f - .5f) * .9f, 0)); } l.startColor = l.endColor = Color.white.A(Mathf.Clamp01(t)); }
        }
    }

    /// The Shears: the Weaver's own scissors, long dropped and still tidying up loose ends. They cannot be hurt, only outrun.
    public class Shears : Ent
    {
        readonly Transform body, top, low; readonly List<Vector2> checks = new List<Vector2>(); readonly float endX; Vector2 home; string mode = "wait"; float tip, ty, phase, open = 1, hold, lastX, jam; int snips; public const float Reach = 146; public float Tip => tip; public string Mode => mode;
        public Shears(Game g, Marker m) : base(g, m.tx * 32, m.ty * 32, 32, 32, "shears")
        {
            foreach (var q in room.markers) if (q.kind == "check") checks.Add(new Vector2(q.tx * 32 + 4, q.ty * 32 + 8)); else if (q.kind == "finish") { endX = q.tx * 32 + 16; home = new Vector2(endX, q.ty * 32 + 32); } checks.Sort((a, c) => a.x.CompareTo(c.x));
            body = Kit.Node("b", tr); low = Art.Put(body, "boss/shears.low", Art.FxO - 6).transform; top = Art.Put(body, "boss/shears.top", Art.FxO - 5).transform; Art.Put(body, "boss/shears.rivet", Art.FxO - 4); Lit(330, Palette.Moon, .9f); body.gameObject.SetActive(false); ty = m.ty * 32;
            if (save.Has("chase_fray")) { dead = true; if (!save.Can("stitch")) g.Add(new Relic(g, "shears", J.Parse("[{\"item\":\"ability\",\"id\":\"stitch\"}]"), home - new Vector2(0, 200), home, false)); }
        }
        public void Show(bool on) => body.gameObject.SetActive(on); public void Put(float tipX, float Y) { tip = tipX; ty = Y; } public float Y => ty; public float Open { set => open = value; }
        public void Snip(float loud = 1) { snips++; g.snd.Play("slash", 1.1f * loud, .72f); g.snd.Play("clink", .9f * loud, .62f); g.cam.AddTrauma(.16f * loud); g.fx.Bits(tip - 10, ty, 9, Palette.Red, 300); g.fx.Spark(tip - 14, ty, 7, Palette.Steel, 380); }
        public override void Step(float dt)
        {
            if (dead) return; switch (mode)
            {
                case "wait": if (bead.cx > x && bead.m.grounded && !g.Locked) { if (save.Has("sc_shears")) Begin(); else { mode = "scene"; g.scene.Play(Scenes.Shears(g, this), () => { save.Set("sc_shears"); Begin(); }); } } return;
                case "scene": return;
                case "run":
                    {
                        if (hold > 0) { hold -= dt; if (g.Locked) hold = Max(hold, .5f); lastX = bead.cx; Chomp(dt, .7f); return; } if (g.Locked || bead.dead) return; if (Abs(bead.cx - lastX) > 90) { Back(); return; } lastX = bead.cx;
                        float d = bead.cx - tip; tip += Clamp(142 + d * .34f, 142, 300) * dt; ty += Clamp((bead.cy - ty) * 3.2f, -230, 230) * dt; Chomp(dt, d < 170 ? 2.3f : 1.7f); if (d < 60) bead.Knock(0, 0); if (bead.cx < tip - 4) { if (bead.Hurt(1, tip - 40, true)) { Snip(1.3f); int c = 0; for (int i = 0; i < checks.Count; i++) if (checks[i].x < bead.cx + 40) c = i; bead.safe = checks[c]; Back(checks[c].x); } else if (!bead.dead) tip = bead.cx - 30; }
                        if (bead.cx > endX && bead.m.grounded) { mode = "scene"; g.scene.Play(Scenes.Jammed(g, this), () => { mode = "gone"; save.Set("chase_fray"); save.Write(); dead = true; g.Add(new Relic(g, "shears", J.Parse("[{\"item\":\"ability\",\"id\":\"stitch\"}]"), new Vector2(endX - 150, home.y - 190), home + new Vector2(210, 0), false)); g.snd.Music(room.music); }); }
                        return;
                    }
            }
        }
        void Begin() { mode = "run"; Show(true); tip = Min(tip == 0 ? 1e9f : tip, bead.cx - 330); ty = bead.cy - 30; hold = .35f; lastX = bead.cx; g.snd.Music("boss_unraveller"); g.hud.Hint("Run. {dash} over the gaps."); }
        void Back(float at = -1) { tip = (at >= 0 ? at : bead.cx) - 400; hold = 1.6f; lastX = bead.cx; ty = bead.cy - 20; }
        void Chomp(float dt, float rate) { float was = Sin(phase); phase += dt * rate * PI; open = Mathf.Pow(Abs(Sin(phase)), .55f); if (was * Sin(phase) < 0) Snip(Clamp(1 - (bead.cx - tip) / 700, .25f, 1)); }
        public override void Render(float a, float dt)
        {
            tr.localPosition = U.W(tip - Reach, ty); float w = open * 27, sh = mode == "run" ? Mathf.Sin(age * 21) * .7f : 0; body.localScale = new Vector3(-1.06f, 1.06f, 1); top.localRotation = Quaternion.Euler(0, 0, -w + sh); low.localRotation = Quaternion.Euler(0, 0, w + sh); body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 2.3f) * 2.5f);
        }
    }
}
