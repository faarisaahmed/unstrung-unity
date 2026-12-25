using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// What Bead can do right now: the save's polish plus whatever Knots are strung on.
    public class Stats
    {
        public float damage, reach = 1, spinGain = 9, rollGain = 7.5f, mendCost = 40, mendTime = .7f, spellCost = 33, invuln = 1.25f, glintMul = 1; public int mendAmount = 1;
        readonly HashSet<string> flags = new HashSet<string>(); public bool this[string f] => flags.Contains(f);
        public Stats(Save s) { damage = 5 + s.polish * 4 + (s.Has("honed") ? 2 : 0); foreach (var k in s.worn) Tie(k); }
        /// The Knots kept the names they were first saved under; what each does is in Knots.cs under the flag on the right.
        static readonly Dictionary<string, string> does = new Dictionary<string, string>
        {
            { "quickknot", "running" }, { "longthread", "loose" }, { "sharpedge", "shears" }, { "heavyknot", "noose" }, { "spoolheart", "hitch" }, { "threadcatcher", "breadth" },
            { "deepmend", "patch" }, { "steadyhands", "airMend" }, { "shardsong", "verse" }, { "thriftyspool", "offcuts" }, { "echoshard", "tripleShard" }, { "quickcast", "weave" },
            { "hardshell", "popped" }, { "thickshell", "hang" }, { "stoneshell", "egg" }, { "glintmagnet", "change" }, { "greedknot", "streak" }, { "briarknot", "baste" },
            { "swiftknot", "gather" }, { "cometheart", "trip" }, { "dashmaster", "elastic" }, { "luckythread", "cradle" }, { "vengeful", "intime" }, { "wanderer", "newground" },
            { "kinbeads", "stray" }, { "threadshield", "hoop" }, { "bouncyknot", "bouncy" }, { "sorrowsong", "overfull" }, { "firefly", "firefly" }, { "wayfinder", "compass" },
            { "leadshell", "noKnock" }, { "brittleknot", "brittle" }, { "steadyknot", "lean" }, { "longline", "longline" }, { "featherknot", "feather" }, { "emberknot", "ember" },
            { "rimeknot", "chill" }, { "mothersblessing", "kiss" }, { "lintcrown", "crown" }, { "voidknot", "other" },
        };
        void Tie(string k) { if (k == "quickmend") { mendTime = .35f; flags.Add("tack"); } else if (does.TryGetValue(k, out var f)) flags.Add(f); else Debug.LogWarning("no such knot: " + k); }
    }
}
