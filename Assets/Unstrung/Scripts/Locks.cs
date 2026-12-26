using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Things shut with needlework. No key fits them: each wants one particular thing that only a ball of yarn can do.
    /// Either a doorway hung with felt, or a hoop round something worth having.
    public class Lock : Ent
    {
        readonly string by, flag, back; readonly Pickup held; readonly DynSolid s; readonly Transform felt, badge, hoop; readonly SpriteRenderer feltR, badgeR, hoopR; readonly bool lying; readonly float tall; float open = -1, shy, told;
        static readonly Dictionary<string, (string sign, string use)> Says = new Dictionary<string, (string, string)>
        {
            ["dash"] = ("A hook on one side, an eye on the other. It wants one straight line through the pair of them.", "{dash}"),
            ["shard"] = ("A buttonhole, and no button.", "{focus}"),
            ["shardUp"] = ("A buttonhole as wide as a plate. No ordinary button is going to fill that.", "{focus}"),
            ["stitch"] = ("It's torn. It wants pulling together: past it once, and back the same way.", "{stitch}"),
            ["glide"] = ("Burrs, packed tight. They'd come away on anything soft and loose enough.", "{jump}"),
            ["howl"] = ("Moths, asleep in a heap. They won't be shooed. They might be netted.", "{up}+{focus}"),
            ["unravel"] = ("A snarl. You'd have to come apart to get this apart.", "{down}+{focus}"),
        };
        public static bool Shut(Save s, string flag) => !s.Has(flag) && !(Dev.On && Dev.GatesOpen);
        static string Base(string by) => by.EndsWith("Up") ? by.Substring(0, by.Length - 2) : by;
        /// A doorway.
        public Lock(Game g, Marker m, string flag) : base(g, m.tx * 32, m.ty * 32, m.j.F("w", 1) * 32, m.j.F("h", 3) * 32, "lock")
        {
            by = m.j.S("by"); back = m.j.S("back", ""); this.flag = flag; if (!Shut(save, flag)) { dead = true; return; } s = new DynSolid { box = b, active = true }; room.dyn.Add(s); lying = w > h; tall = Mathf.Max(w, h) / 32;
            felt = Kit.Node("felt", tr); feltR = Art.Put(felt, "lock/felt", Art.Fill - 2); float th = Mathf.Min(w, h) / 32; feltR.transform.localPosition = new Vector3(0, -tall / 2, 0); feltR.transform.localScale = new Vector3((th + .16f) / feltR.sprite.bounds.size.x, (tall + .2f) / feltR.sprite.bounds.size.y, 1); felt.localPosition = lying ? new Vector3(-w / 64, h / 64, 0) : new Vector3(0, h / 32, 0); felt.localRotation = Quaternion.Euler(0, 0, lying ? 90 : 0);
            badge = Kit.Node("badge", tr); badgeR = Art.Put(badge, "lock/" + Base(by), Art.Fill - 1); badge.localPosition = new Vector3(0, h / 64, 0); badge.localScale = Vector3.one * Size; Lit(120, Palette.Candle, .6f, new Vector2(0, h / 64));
        }
        /// A hoop round something: it can be seen, and not had.
        public Lock(Game g, Pickup held, string by, string flag) : base(g, held.cx - 34, held.cy - 38, 68, 68, "lock")
        {
            this.by = by; this.flag = flag; this.held = held; held.bound = true; hoop = Kit.Node("hoop", tr); hoop.localPosition = new Vector3(0, 1.02f, 0); hoopR = Art.Put(hoop, "lock/hoop", Art.Prop + 4); badge = Kit.Node("badge", tr); badgeR = Art.Put(badge, "lock/" + Base(by), Art.Prop + 5); badge.localPosition = new Vector3(0, .1f, 0); badge.localScale = Vector3.one * Size * .72f;
        }
        float Size => by.EndsWith("Up") ? 1.3f : 1;
        public override void Step(float dt)
        {
            if (open >= 0) { open += dt / .8f; if (s != null && open > .35f) s.active = false; if (open >= 1) dead = true; return; } told -= dt; shy = Mathf.MoveTowards(shy, 0, dt * 3);
            if (back != "" && (back == "left" ? bead.cx < cx : back == "right" ? bead.cx > cx : back == "up" ? bead.cy < cy : bead.cy > cy)) { Undo(false); return; }   // from the far side it just comes unpicked
            if (s != null && s.box.Hits(bead.m.b)) { if (lying) bead.m.b.y = bead.cy < cy ? y - bead.m.b.h - 1 : y + h + 1; else bead.m.b.x = bead.cx > cx ? x + w + 1 : x - bead.m.b.w - 1; } if (held != null && held.dead) { dead = true; return; }
            // one overhead has to be reached at the top of a hop
            float low = lying ? 56 : 30; var z = new Box(x - 30, y - low, w + 60, h + low * 2); if (bead.Working(by, z)) { Undo(true); return; }
            if (told <= 0 && z.Hits(bead.m.b) && !g.Locked) { told = 14; shy = 1; var q = Says[by]; g.hud.Hint(save.Can(by) && save.Has("lk_seen_" + by) ? q.sign + " " + q.use : q.sign); if (save.Can(by)) save.Set("lk_seen_" + by); }
        }
        void Undo(bool loud)
        {
            open = 0; save.Set(flag); if (held != null) held.bound = false; if (!loud) return; save.Write(); g.snd.Play("unlock", 1.1f); g.snd.Play("whip", .8f, 1.2f); g.HitStop(.07f); g.cam.AddTrauma(.22f); g.fx.Ring(cx, cy, 10, 110, .4f, Palette.Candle); g.fx.Spark(cx, cy, 14, Palette.Candle, 320); g.fx.Bits(cx, cy, 14, by == "howl" ? Palette.Bone : by == "glide" ? Palette.Candle : Palette.Red, 280);
            if (by == "howl") for (int i = 0; i < 9; i++) g.fx.Fluff(cx + U.Rand(-20, 20), cy + U.Rand(-20, 20), 1, Palette.Bone, 190, -1.57f, 1.2f, .5f, .9f);
        }
        public override void Render(float a, float dt)
        {
            base.Render(a, dt); float k = Mathf.Clamp01(open), e = k * k * (3 - 2 * k), jig = shy > 0 ? Mathf.Sin(age * 46) * 5 * shy : 0; if (felt) felt.localScale = new Vector3(1, 1 - e * .97f, 1);
            badge.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 1.7f) * 2.5f + jig + e * 200); badge.localScale = Vector3.one * Size * (held != null ? .72f : 1) * (open < 0 ? 1 + shy * .08f : (1 + Mathf.Sin(Mathf.Min(1, k * 3) * Mathf.PI) * .35f) * (1 - e)); if (hoop) { hoop.localScale = Vector3.one * (1 + e * .7f); hoop.localRotation = Quaternion.Euler(0, 0, jig * .4f + e * 60); hoopR.color = Color.white.A(1 - e); }
        }
    }

    public partial class Bead
    {
        float burstT;
        /// Is Bead, right now, doing the one thing this lock wants, there?
        public bool Working(string by, Box z)
        {
            if (!S.Can(by) || dead) return false; switch (by)
            {
                case "dash": return m.dashing && z.Hits(m.b); case "stitch": return reeling && z.Hits(m.b); case "glide": return Loosened && z.Hits(m.b);
                case "shard": case "shardUp": foreach (var y in yoyos) if (z.Hits(new Box(y.at.x - 14, y.at.y - 14, 28, 28))) return true; return false;
                case "howl": foreach (var n in nets) if (n.open > .3f && z.Hits(new Box(n.at.x - n.w / 2, n.at.y - n.h / 2, n.w, n.h))) return true; return false;
                case "unravel": return burstT > 0 && z.Hits(new Box(cx - 110, cy - 110, 220, 220));
            }
            return false;
        }
    }
}
