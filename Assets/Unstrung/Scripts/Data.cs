using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    public class FoeDef { public string id, name, area, behavior, journal; public float hp, dmg, glints, w, h, weight, light; public int kills; public J p; }

    /// Everything exported from the original game, by id.
    public static class DB
    {
        static string Text(string n) => Resources.Load<TextAsset>("Data/" + n).text;
        static Dictionary<string, J> Table(string n) { var d = new Dictionary<string, J>(); foreach (var j in J.Lines(Text(n))) d[j.S("id")] = j; return d; }
        static Dictionary<string, FoeDef> foes; static Dictionary<string, J> bosses, knots, lore, areas; static J items, story;
        public static Dictionary<string, FoeDef> Foes { get { if (foes == null) { foes = new Dictionary<string, FoeDef>(); foreach (var j in J.Lines(Text("enemies"))) Add(j); } return foes; } }
        public static FoeDef Add(J j) { var s = j["size"]; var f = new FoeDef { id = j.S("id"), name = j.S("name"), area = j.S("area", "boss"), behavior = j.S("behavior", "crawler"), journal = j.S("journal"), hp = j.F("hp", 10), dmg = j.F("dmg", 1), glints = j.F("glints", j.Has("area") ? 2 : 0), w = s != null ? s.List[0].Num : 28, h = s != null ? s.List[1].Num : 24, weight = j.F("weight", 1), light = j.F("light"), kills = j.I("kills", 10), p = j["params"] ?? J.Empty }; if (foes != null) foes[f.id] = f; return f; }
        /// Bosses bring their own helpers: registered once, by JSON.
        public static string Minion(string json) { _ = Foes; var j = J.Parse(json); if (!foes.ContainsKey(j.S("id"))) Add(j); return j.S("id"); }
        public static Dictionary<string, J> Bosses => bosses ??= Table("bosses"); public static Dictionary<string, J> Knots => knots ??= Table("knots"); public static Dictionary<string, J> Lore => lore ??= Table("lore"); public static Dictionary<string, J> Areas => areas ??= Table("areas");
        public static J Items => items ??= J.Parse(Text("items")); public static J Story => story ??= J.Parse(Text("story"));
        public static string AreaName(string a) => Areas.TryGetValue(a, out var j) ? j.S("name", a) : a;
        public static string KnotName(string id) => Knots.TryGetValue(id, out var j) ? j.S("name") : id;

        // ---------------------------------------------------------------- the map: where every room sits, in tiles
        public class Spot { public string id, area; public Rect box; } static Dictionary<string, Spot> map;
        public static Dictionary<string, Spot> Map { get { if (map == null) { map = new Dictionary<string, Spot>(); foreach (var l in Text("map").Split('\n')) { var p = l.Split(' '); if (p.Length == 6) map[p[0]] = new Spot { id = p[0], area = p[1], box = new Rect(int.Parse(p[2]), int.Parse(p[3]), int.Parse(p[4]), int.Parse(p[5])) }; } } return map; } }
        public static string AreaOf(string room) => Map.TryGetValue(room, out var s) ? s.area : "echoes";
    }
}
