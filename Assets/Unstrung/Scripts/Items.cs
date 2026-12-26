using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// What collecting something does, and what the banner says.
    public static class Items
    {
        static J Info(string kind, string id) => DB.Items[kind]?[id] ?? J.Empty;
        public static string AbilityName(string id) => Info("abilities", id).S("name", id); public static string AbilityDesc(string id) => Hud.Keys(Info("abilities", id).S("desc")); public static string KeyName(string id) => Info("keys", id).S("name", id); public static string KeyDesc(string id) => Info("keys", id).S("desc");
        /// The picture for an item spec.
        public static string Icon(J s) { string item = s.S("item"), id = s.S("id"); string a = item switch { "ability" => "item/" + (id == "dashUp" ? "dash" : id == "shardUp" ? "shard" : id), "greatBead" => "item/greatbead", "shellFrag" or "vesselFrag" => "item/marble", "relic" => "item/key", "knot" => Art.Has("knot/" + id) ? "knot/" + id : "item/knot", _ => "item/" + item }; return Art.Has(a) ? a : "item/key"; }
        public static void Grant(Game g, string json) => Grant(g, J.Parse(json));
        /// `quiet`: something else is already telling the player about it.
        public static void Grant(Game g, J s, bool quiet = false)
        {
            var v = g.save; string title, desc = "", id = s.S("id"); float dur = 3.5f; bool hold = false; g.snd.Play("itemGet"); switch (s.S("item"))
            {
                case "ring": v.rings++; g.Refresh(); v.hp = v.maxHp; g.hud.Coats(1); title = "Gilded Ring"; desc = "A gold hoop, to go round one more layer of yarn than you could hold before.\nOne more Coat."; dur = 4; hold = true; g.snd.Play("abilityGet"); break;
                case "bearing": v.bearings++; g.Refresh(); title = "Brass Bearing"; desc = "Bead spins truer than ever. Room for 50 more Spin."; break;
                case "marble": case "shellFrag": case "vesselFrag": v.marbles++; title = "Glass Marble"; desc = $"A perfect little world, swirled inside. {v.marbles} of 11.\nMother Bobbin collects these in her Marble Jar."; break;
                case "knot": { if (!v.knots.Contains(id)) v.knots.Add(id); var k = DB.Knots.TryGetValue(id, out var q) ? q : J.Empty; title = k.S("name", id); desc = k.S("desc") + "\nTie Knots on while resting at a Spindle."; break; }
                case "notch": v.notches++; title = "Length of String"; desc = "Bead's thread grows longer. Room for more Knots."; break;
                case "ore": v.items["ore"]++; title = "Pale Tin"; desc = "A rare metal. The Tinsmith can polish you with it."; break;
                case "ability": v.abilities[id] = 1; g.Refresh(); title = AbilityName(id); desc = AbilityDesc(id); dur = 5; hold = true; g.snd.Play("abilityGet"); break;
                case "greatBead": v.greatBeads++; v.items["greatBead_" + id] = 1; title = "Great Bead"; desc = $"One of the Moon's six Great Beads. {v.greatBeads} of 6."; dur = 4.5f; hold = true; break;
                case "key": case "relic": v.items[id] = 1; title = KeyName(id); desc = KeyDesc(id); break;
                case "map": v.maps[id] = 1; title = "Map of " + s.S("name", DB.AreaName(id)); desc = Hud.Keys("Open the map with {map}."); break;
                case "glints": { int n = s.I("value", 50); v.glints += n; title = n + " Glints"; dur = 2; break; }
                default: title = s.S("item"); break;
            }
            if (!quiet) g.hud.Got(Icon(s), title, desc, dur, hold); v.Write();
        }
    }
}
