using System;
using System.Collections.Generic;

namespace Unstrung
{
    /// One conversation: pages, then perhaps a choice.
    public class Talk { public string[] pages; public string who; public bool lore; public int voice; public readonly List<(string label, Action fn)> choices = new List<(string, Action)>(); public Action onEnd; public Talk(params string[] pages) { this.pages = pages; } public Talk Choice(string label, Action fn = null) { choices.Add((label, fn)); return this; } public Talk Then(Action a) { onEnd = a; return this; } }
    public class NpcDef { public string name, verb = "Listen"; public int voice; public float w = 30, h = 40, light; public Func<Save, bool> hideIf; public Func<Game, Npc, Talk> talk; }

    public static partial class Npcs
    {
        static readonly Dictionary<string, NpcDef> all = new Dictionary<string, NpcDef>(); static bool made;
        public static NpcDef Get(string id) { if (!made) { made = true; Fill(); } return all.TryGetValue(id, out var d) ? d : all[id] = new NpcDef { name = id, talk = (g, n) => new Talk("...") }; }
        static void Fill()
        {
            all["pip"] = new NpcDef { name = "Pip", verb = "Talk", voice = 3, w = 40, h = 50, light = 90, talk = Pip }; all["wisp"] = new NpcDef { name = "Threadwisp", voice = 5, w = 32, h = 48, light = 140, talk = (g, n) => new Talk("Follow the red thread.") }; Townsfolk();
        }
        static partial void Townsfolk();
        const int Cost = 60;
        static Talk Pip(Game g, Npc n)
        {
            var s = g.save; if (s.Has("honed")) return new Talk("That's my best work you're wearing. Go on, bruise something with it.", s.Has("boss_gnarlknot") ? "There's a proper Tinsmith up in Spindletown. Tell him Pip's stitches held." : "The Warden down the thread won't enjoy it."); if (s.glints < Cost) return new Talk("Pip. Thimble-mender. I fix hats and hard heads.", $"Bring me {Cost} Glints and I'll harden that Bonk of yours. You have {s.glints}. The thimbles lying about are full of them.");
            return new Talk("Sixty Glints! That buys you a knot at the end of that thread. Heavier swing, harder crack.").Choice($"Harden my Bonk ({Cost})", () => { s.glints -= Cost; s.Set("honed"); g.Refresh(); s.Write(); g.snd.Play("buy", 1.4f); g.fx.Spark(g.bead.cx, g.bead.cy, 30, Palette.Gold); g.hud.Banner("Bonk hardened", "Your thread strikes harder."); }).Choice("Not now");
        }
    }
}
