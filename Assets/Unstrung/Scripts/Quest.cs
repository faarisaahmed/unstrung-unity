using System;
using System.Collections.Generic;

namespace Unstrung
{
    /// The main road, one stretch at a time: what Bead is after, where that is, and the tale so far.
    public class Aim { public string title, line, room, told; public Func<Save, bool> done; }
    public static class Quest
    {
        static readonly string[] Great = { "kilns", "mirror", "bellfry", "archive", "warrens", "frost" };
        static Aim A(string title, string line, string room, string told, Func<Save, bool> done) => new Aim { title = title, line = line, room = room, told = told, done = done };
        static Aim Boss(string title, string line, string room, string boss, string told) => A(title, line, room, told, s => s.Has("boss_" + boss));
        public static readonly List<Aim> Road = new List<Aim>
        {
            Boss("Follow the red string", "Something further in has got the other end of it, and it isn't letting go.", "fray_den", "gnarlknot", "Bead woke up at the bottom of everything, in a red coat that somebody had wound by hand. The Tangled Warden had the end of the string. It let go eventually."),
            A("Go up, toward the lamps", "You can jump the gap above Pip's nook now. Past the hall there's a town.", "town_square", "A giant pair of scissors chased Bead up a tunnel, and nobody was holding them. Everyone in Spindletown says those are what cut the Moon's necklace.", s => s.seen.Contains("town_square")),
            A("Ask somebody old", "Elder Loam saw the beads come down. The hall is past the Spire, at the quiet end of town.", "town_hall", "Elder Loam says the Moon has about a winter left. The Weaver made the necklace, and she's got the only key to the Moon. Her door opens for six Great Beads.", s => s.Has("met_elder")),
            Boss("Learn to climb", "You won't get far if you can't. Down the town well there's something that sticks to anything it touches.", "hollows_boss", "mossmother", "The Burrwarden had shut itself round the first warm thing that fell on it, and stayed shut. It was a seed."),
            Boss("The hungry greenhouse", "You can climb now, so the Glasswing Gardens are open: west shaft of the Hollows, past the bellgate. Something in there is eating the light.", "gardens_boss", "petalmaw", "The Petalmaw had eaten all the moonlight in the Gardens, so that there'd still be some. There wasn't."),
            Boss("A candle for everyone", "Somebody in the Tallow Catacombs is lighting a candle for every bead that fell. There might be one for you.", "catacombs_boss", "wickwidow", "There was. The Wickwidow had been asking for years if any of the beads had lived."),
            Boss("Somebody who was awake", "The Sporecap Elder never sleeps, so it saw what happened that night. The Hushwood is east of the Hollows, over the root bridge.", "hushwood_boss", "sporecap", "The Sporecap Elder saw the beads fall. They didn't scatter. They came straight down, like somebody had opened a hand. That doesn't sound like scissors."),
            Boss("The machine that never finished", "The Weaver had a machine built to sew the necklace back together. It's in the Pinworks, still running. So why isn't it done?", "bastion_boss", "gearwright", "The Weaver never gave the machine any thread. She stood and looked at it for an hour, and then she went home."),
            Boss("What's hiding in the water", "There's a light at the bottom of the Brine Cistern, with something very big wrapped round it.", "cistern_boss", "gullet", "Gullet heard the Moon cry out that night and thought it was in trouble. It's been hiding ever since."),
            A("Six great lights", "They fell in the Kilns, the Mirrored Deep, the Bellfry, the Archive, the Warrens and the Reliquary. Go in any order. Whoever has one was there that night, and saw something.", null, "That's all six Great Beads, and six people who were there. Not one of them saw anybody cut anything.", s => s.greatBeads >= 6),
            Boss("Ask the Weaver", "Six lights open the floor under the Heart of the Hollows. She made the necklace. She'll know who broke it, and she might know whose coat that is.", "loom_boss", "weaver", "Nobody broke it. It did up at the back, and the clasp let go. The clasp was Bead."),
            A("Up, or down", "The Moon is at the top of the Cradle, through the gate above Spindletown. You could close the necklace again, and stay. Or look under the Loom first, for something that cuts string. That door is locked, and the key is in the Warrens.", "cradle_boss", "Bead went up to see the Moon.", s => s.endings.Count > 0),
            A("Whatever you like", "It's your string now. Tie it to whatever you like.", null, "", s => false),
        };
        static readonly Aim Under = A("Up, or down", "That key fits the door under the Loom, and there's something behind it that cuts string. Or go up the Cradle as you are, and close the necklace again.", "cradle_boss", "", null), Cut = A("Cut the string", "Not her. Just the string. She's at the top of the Cradle, through the gate above Spindletown.", "cradle_boss", "", null);
        /// Who broke the necklace? What each witness saw, in a line short enough for the Tale page.
        static readonly (string boss, string line)[] Seen =
        {
            ("sporecap", "Sporecap Elder: they fell straight down, like somebody had opened a hand."),
            ("vitrius", "Vitrius: the scissors were on his bench that whole night, being sharpened."),
            ("prismwarden", "Prism Warden: the string isn't cut. It ends in two gold loops, both open."),
            ("carillon", "Carillon: no snap. Just a very small voice saying sorry."),
            ("quill", "Quill: it did up at the back. There was a clasp. A little red one."),
            ("gnash", "Gnash: the last one down was late, and small, and trailing red string."),
            ("rimehorn", "Rimehorn: there's a gap between the loops, about as wide as Bead."),
        };
        public static IEnumerable<string> Clues(Save s) { foreach (var c in Seen) if (s.Has("boss_" + c.boss)) yield return c.line; }
        public static int At(Save s) { int i = 0; for (int k = 0; k < Road.Count; k++) if (Road[k].done(s)) i = k + 1; return Math.Min(i, Road.Count - 1); }
        public static Aim Now(Save s) { var a = Road[At(s)]; return a.room != "cradle_boss" ? a : s.Holds("voidThread") ? Cut : s.Holds("frayedKey") ? Under : a; }
        static readonly Dictionary<string, string> Keep = new Dictionary<string, string> { ["kilns"] = "vitrius", ["mirror"] = "prismwarden", ["bellfry"] = "carillon", ["archive"] = "quill", ["warrens"] = "gnash", ["frost"] = "rimehorn" };
        /// The rooms to mark on the map: one, or whichever keepers are left.
        public static List<string> Rooms(Game g) { var n = Now(g.save); var l = new List<string>(); if (n.room != null) l.Add(n.room); else if (g.save.greatBeads < 6) foreach (var a in Great) if (!g.save.items.Has("greatBead_" + a)) { string r = RoomOf(g, Keep[a]); if (r != null) l.Add(r); } for (int i = 0; i < l.Count; i++) if (!g.HasRoom(l[i])) { string b = Road[At(g.save)].room; l[i] = b != null && b.EndsWith("_boss") ? RoomOf(g, null, b.Split('_')[0]) ?? l[i] : l[i]; } return l; }
        public static string RoomOf(Game g, string boss, string area = null) { foreach (var id in g.RoomIds) foreach (var m in g.Plan(id).markers) if ((m.kind == "boss" || m.kind == "gnarlknot") && (boss != null ? (m.kind == "boss" ? m.j.S("id") : "gnarlknot") == boss : id.StartsWith(area + "_"))) return id; return null; }
        public static IEnumerable<string> Told(Save s) { int n = At(s); for (int i = 0; i < n; i++) if (Road[i].told != "" && Road[i].done(s)) yield return Road[i].told; }
    }
}
