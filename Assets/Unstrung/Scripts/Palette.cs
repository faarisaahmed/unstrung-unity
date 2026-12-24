using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Art bible. "A moonlit haberdashery seen from a pin's height: real cloth, yarn and steel in cold dusk
    /// light, with every living or important thing warm." Every colour in the game comes from here.
    public static class Palette
    {
        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static readonly Color Ink = H("#0B1022"), Dusk = H("#28365C"), Cloth = H("#4C6596"), Felt = H("#A8C3E6");
        public static readonly Color Bone = H("#F6E7C8"), Red = H("#E5383B"), Candle = H("#FFB054"), Moon = H("#CFE2FF");
        public static readonly Color Steel = H("#C9D6EA"), Wood = H("#B07B4A"), Eye = H("#0A0A12"), Danger = H("#FF5A4D");
        public static readonly Color Cotton = H("#E8EEF8"), Moss = H("#7FA8A0"), Plum = H("#7A5C93"), Gold = H("#FFD479");
        static readonly Dictionary<string, Color> css = new Dictionary<string, Color>();
        /// "#rrggbb", "#rgb", "rgb(r,g,b)" or "rgba(r,g,b,a)".
        public static Color Css(string s)
        {
            if (css.TryGetValue(s, out var c)) return c; if (s[0] == '#') ColorUtility.TryParseHtmlString(s, out c); else { var p = s.Substring(s.IndexOf('(') + 1).TrimEnd(')').Split(','); float N(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture); c = new Color(N(0) / 255, N(1) / 255, N(2) / 255, p.Length > 3 ? N(3) : 1); } return css[s] = c;
        }
        public static Color A(this Color c, float a) { c.a = a; return c; }
        public static Color X(this Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static Color To(this Color a, Color b, float t) => Color.Lerp(a, b, t);
    }

    /// Per-area look: light, air and water. Read from the `look/<area>` line the art pipeline writes.
    public class Look
    {
        public string id; public Color sun, lamp, bg, mote, dust, glint, water, acid; public float sunI; public Color top => dust; public Color key => mote;
        static readonly Dictionary<string, Look> made = new Dictionary<string, Look>();
        public static Look For(string id)
        {
            if (made.TryGetValue(id, out var l)) return l; var j = Rig.Raw("look/" + id) ?? J.Empty; Color C(string k, string d) { ColorUtility.TryParseHtmlString(j.S(k, d), out var c); return c; }
            return made[id] = new Look { id = Art.Has(id + "/top") ? id : "fray", sun = C("sun", "#EDE6FF"), sunI = j.F("sunI", .92f), lamp = C("lamp", "#FFB054"), bg = C("bg", "#110C22"), mote = C("mote", "#CFE2FF"), dust = C("dust", "#A8C3E6"), glint = C("glint", "#FFD479"), water = C("water", "#3F6FA8"), acid = C("acid", "#1C1838") };
        }
    }
}
