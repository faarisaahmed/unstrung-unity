using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// What Bead can do right now: the save's polish plus whatever Knots are strung on.
    public class Stats
    {
        public float damage, attackCd = 1, reach = 1, spinGain = 9, rollGain = 7.5f, mendCost = 40, mendTime = .7f, spellCost = 33, spellMul = 1, invuln = 1.25f, damageTaken = 1, glintMul = 1, speedMul = 1; public int mendAmount = 1, extraHp;
        readonly HashSet<string> flags = new HashSet<string>(); public bool this[string f] => flags.Contains(f);
        static int Round(float f) => Mathf.FloorToInt(f + .5f);
        public Stats(Save s) { damage = 5 + s.polish * 4 + (s.Has("honed") ? 2 : 0); foreach (var k in s.worn) Tie(k); }
        void Tie(string k)
        {
            switch (k)
            {
                case "quickknot": attackCd *= .72f; break; case "longthread": reach *= 1.28f; break; case "sharpedge": damage += 4; break; case "heavyknot": damage = Round(damage * 1.6f); attackCd *= 1.25f; break;
                case "spoolheart": spinGain += 5; rollGain += 4; break; case "threadcatcher": spinGain += 3; break; case "quickmend": mendTime = .45f; break; case "deepmend": mendAmount = 2; mendTime *= 1.45f; break;
                case "steadyhands": flags.Add("airMend"); break; case "shardsong": spellMul *= 1.5f; break; case "thriftyspool": spellCost = 24; break; case "echoshard": flags.Add("tripleShard"); break; case "quickcast": flags.Add("quickcast"); break;
                case "hardshell": invuln = 1.85f; break; case "thickshell": extraHp += 2; break; case "stoneshell": extraHp += 1; break; case "glintmagnet": flags.Add("magnet"); break; case "greedknot": glintMul *= 1.5f; break;
                case "briarknot": flags.Add("briar"); break; case "swiftknot": speedMul *= 1.12f; break; case "cometheart": flags.Add("dashRam"); break; case "dashmaster": flags.Add("dashmaster"); break; case "luckythread": flags.Add("lucky"); break;
                case "vengeful": flags.Add("desperate"); break; case "wanderer": flags.Add("wanderer"); break; case "kinbeads": flags.Add("orbitals"); break; case "threadshield": flags.Add("shield"); break; case "bouncyknot": flags.Add("bouncy"); break;
                case "sorrowsong": flags.Add("hurtThread"); break; case "firefly": flags.Add("firefly"); break; case "wayfinder": flags.Add("compass"); break; case "leadshell": flags.Add("noKnock"); break; case "brittleknot": damage = Round(damage * 1.6f); damageTaken = 2; break;
                case "steadyknot": flags.Add("steady"); break; case "longline": flags.Add("longline"); break; case "featherknot": flags.Add("feather"); break; case "emberknot": flags.Add("burn"); break; case "rimeknot": flags.Add("chill"); break;
                case "mothersblessing": flags.Add("regen"); break; case "lintcrown": glintMul *= 2; break; case "voidknot": damage = Round(damage * 1.4f); spellMul *= 1.4f; reach *= 1.15f; break;
                default: Debug.LogWarning("no such knot: " + k); break;
            }
        }
    }
}
