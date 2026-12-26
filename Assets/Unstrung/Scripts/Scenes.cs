using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Every scene in the tale that plays out in the world itself, and what each keeper remembers.
    public static class Scenes
    {
        /// Playtests want the rooms, not the drama.
        public static bool Off; static float idle;
        const string Wisp = "Threadwisp";

        /// Called on walking into a room.
        public static void Enter(Game g, string id)
        {
            idle = 0; if (Off || g.InEcho || g.mode != Game.Mode.Play) return; var s = g.save; bool Once(string f) { if (s.Has(f)) return false; s.Set(f); return true; }
            switch (id)
            {
                case "fray_cradle": if (!s.Has("boss_gnarlknot") && s.seen.Count <= 1 && Once("sc_wake")) g.scene.Play(Wake(g), () => g.hud.Hint("{move} to roll")); break;
                case "fray_nook": if (!s.Has("boss_gnarlknot") && Once("sc_warden")) g.scene.Play(Warden(g)); break;
                case "town_gate": if (!s.seen.Contains("town_square") && Once("sc_town")) g.scene.Play(Town(g)); break;
                case "loom_ante": if (!s.Has("boss_weaver") && Once("sc_loom")) g.scene.Play(Threshold(g)); break;
            }
        }
        /// Now and then, when nothing else is going on: is there something to say?
        public static void Tick(Game g, float dt)
        {
            if (Off || g.InEcho || g.Locked || g.arenaLock || g.hud.Busy || g.hud.Blocking || !g.bead.m.grounded || g.bead.dead) { idle = 0; return; } if ((idle += dt) < 1.4f) return; foreach (var e in g.ents) if (e is Shears q && q.Mode == "run") return; var s = g.save;
            foreach (var (n, lines) in Calls) if (s.greatBeads >= n && !s.Has("sc_call" + n)) { if (g.FoeNear(g.bead.cx, g.bead.cy, 260)) return; s.Set("sc_call" + n); g.scene.Play(Faint(g), () => g.Tale("call", lines, () => { })); return; }
            if (s.Has("boss_weaver") && !s.Has("sc_truth")) { s.Set("sc_truth"); g.scene.Play(Truth(g), () => g.Tale("truth", TruthPages, () => { })); return; }
            int at = Quest.At(s); if (s.flags["aim"] != at + 1) { s.Set("aim", at + 1); g.hud.Aim(Quest.Now(s), 8); if (at > 0) g.snd.Play("secret", .5f, .8f); }
        }

        // ================================================================= the Fray
        static IEnumerator Wake(Game g)
        {
            var c = g.scene; var b = g.bead; var room = g.room; Npc wisp = null; foreach (var e in g.ents) if (e is Npc n && n.id == "wisp") wisp = n; var stay = wisp != null ? new Vector2(wisp.cx, wisp.cy) : default; if (wisp != null) { wisp.b.x += 520; wisp.b.y -= 250; wisp.Jumped(); }
            b.asleep = true; float fx = b.m.b.x; b.Place(fx, 100); b.m.grounded = false; g.snd.Music(null); g.cam.Snap(new Vector2(b.cx, room.PxH - 200), room); g.cam.focus = new Vector2(b.cx + 40, room.PxH - 190); g.cam.focusZoom = .82f; yield return .1f; for (float t = 0; t < 3 && !b.m.grounded && !c.Skipping; t += c.dt) yield return null; if (c.Skipping) { b.Place(fx, 13 * 32 + 8); b.m.grounded = true; }
            g.cam.AddTrauma(.4f); g.snd.Play("land", 1.6f, .8f); g.fx.Dust(b.cx, b.m.b.y + 24, 14, g.look.dust, 190); g.fx.Bits(b.cx, b.cy, 10, Palette.Red, 240); b.asleep = true; yield return 2f; g.snd.Music(room.music);
            if (wisp != null) { yield return c.Move(wisp, b.cx + 96, b.cy - 74, 2.6f); wisp.Jumped(); } yield return .4f; yield return c.Say(Wisp, "Another one. Tiny."); yield return c.Say(Wisp, "Hang on. You're warm."); b.asleep = false; b.Impulse(1.25f, .8f); g.snd.Play("beadling", .8f); yield return .9f;
            yield return c.Say(Wisp, "You're awake! They're never awake."); yield return c.Say(Wisp, "That red string's yours, look. It goes all the way down there."); yield return c.Say(Wisp, "I'd follow it. Well, I wouldn't. But you should."); if (wisp != null) yield return c.Move(wisp, stay.x, stay.y, 1.5f); yield return c.Home(.7f);
        }
        static IEnumerator Warden(Game g)
        {
            var c = g.scene; var b = g.bead; var room = g.room; float floor = 21 * 32; yield return .5f; var p = (Puppet)g.Add(new Puppet(g, "boss/gnarlknot", 33 * 32, floor, Art.Actor - 2, 1, new Color(.42f, .36f, .56f))); var line = Art.Thread(p.tr, .1f, Art.Actor - 3); line.positionCount = 14; float drag = 0; p.also = dt => { for (int i = 0; i < 14; i++) { float f = i / 13f; line.SetPosition(i, U.W(p.cx - 74 - f * drag, floor - 14 - 70 * Mathf.Pow(1 - f, 3) - Mathf.Sin(f * 9 + p.age * 2) * 4 * f)); } };
            yield return c.Look(33 * 32, floor - 110, .92f, 1.3f); g.snd.Play("rustle", 1.5f, .6f); yield return .5f; for (int k = 0; k < 4; k++) { float x0 = p.cx; yield return c.During(.62f, q => { p.b.x = Mathf.Lerp(x0, x0 + 88, Mathf.SmoothStep(0, 1, q)) - 10; p.b.y = floor - 20 - Mathf.Sin(q * Mathf.PI) * 12; p.rot = Mathf.Sin(q * Mathf.PI * 2) * 4; p.face = 1; drag = Mathf.Min(420, drag + 160 * c.dt); }); g.snd.Play("land", 1.5f, .55f); g.cam.AddTrauma(.24f); g.fx.Dust(p.cx, floor, 9, g.look.dust, 150); yield return .16f; if (k == 0) { g.snd.Play("bossRoar", .5f, 1.1f); g.hud.Caption("Pip", "Shh. That's the Warden."); } }
            yield return .4f; g.hud.Caption(null, null); p.dead = true; yield return .3f; float px = b.cx; foreach (var e in g.ents) if (e is Npc n && n.id == "pip") px = n.cx; yield return c.Look(px, floor - 90, .84f, 1f); yield return c.Say("Pip", "It's got your string wound round its fist, see? It never lets go of anything."); float mx = px + (px > b.cx ? 130 : -130); g.fx.Warn(new Box(mx - 34, floor - 96, 68, 96), 2.5f, Palette.Bone); g.snd.Play("chalk", 1.4f);
            yield return c.Say("Pip", "Here's a tip, though. See that chalk?"); yield return .25f; g.Add(new Shot(g, mx, Mathf.Max(floor - 420, room.CeilingAbove(mx, floor - 60) + 30), 0, 1300, new Opt { art = "needle", r = 9, friendly = true, dmg = 0, stick = true, stickLife = 9, life = 9 })); yield return .3f; g.snd.Play("thrust", 1.1f); g.cam.AddTrauma(.25f); g.fx.Dust(mx, floor, 7, g.look.dust, 140); yield return .6f;
            yield return c.Say("Pip", "The Weaver made all this, and she never cuts without drawing the line first. So nothing she made can, either."); yield return c.Say("Pip", "It'll always show you where. Just don't be standing there."); yield return c.Say("Pip", "If you want your string back you'll have to ask. Hard."); yield return c.Home();
        }
        public static IEnumerator Shears(Game g, Shears s)
        {
            var c = g.scene; var b = g.bead; float y = b.cy - 30; g.snd.Music(null); yield return .5f; g.snd.Play("clink", .7f, .6f); yield return .5f; g.snd.Play("clink", .9f, .55f); b.m.facing = -1; yield return .4f; s.Show(true); s.Open = 1; float end = b.cx - 250; s.Put(end - 420, y - 30); yield return c.Look(b.cx - 150, y - 20, .95f, .7f); yield return c.During(1.5f, k => { s.Put(end - 420 + 420 * Mathf.SmoothStep(0, 1, k), y - 30 + Mathf.Sin(k * 7) * 6); s.Open = .55f + .45f * Mathf.Sin(k * 9); });
            yield return .3f; yield return c.During(.09f, k => s.Open = 1 - k); s.Snip(1.2f); g.fx.Bits(b.cx - 60, y + 30, 16, Palette.Red, 320); yield return .5f; yield return c.Say(null, "No chalk this time. That means nobody is holding them."); yield return c.Say(null, "Run."); yield return c.During(.4f, k => s.Open = k); b.m.facing = 1; g.cam.focus = null; g.cam.slow = 0;
        }
        public static IEnumerator Jammed(Game g, Shears s)
        {
            var c = g.scene; var b = g.bead; float gx = b.cx - 190, y = s.Y; g.scene.Framed = false; yield return c.Look(b.cx - 90, b.cy - 70, .9f, .35f); b.m.facing = -1; float x0 = s.Tip; yield return c.During(.35f, k => { s.Put(Mathf.Lerp(x0, gx, k * k), Mathf.Lerp(y, b.cy - 60, k)); s.Open = 1; }); g.snd.Play("bonkWall", 1.6f, .7f); g.snd.Play("rockBreak"); g.cam.AddTrauma(.8f); g.HitStop(.1f); g.fx.Dust(gx, b.cy - 60, 26, g.look.dust, 330); g.fx.Spark(gx, b.cy - 60, 20, Palette.Steel, 560);
            for (int i = 0; i < 3; i++) { yield return .34f; g.snd.Play("clink", 1.3f, .6f + i * .08f); g.cam.AddTrauma(.25f); int d = i % 2 == 0 ? -1 : 1; yield return c.During(.18f, k => { s.Put(gx + d * 7 * Mathf.Sin(k * 9), b.cy - 60 + d * 5 * Mathf.Sin(k * 7)); s.Open = .8f + .2f * Mathf.Sin(k * 12); }); }
            yield return .5f; g.snd.Play("clink", 1, 1.4f); yield return c.Say(null, "Jammed. Something small drops out of the rivet."); g.snd.Play("rustle", 1.2f, .6f); yield return c.During(1.5f, k => { s.Put(gx - 560 * k * k, b.cy - 60 - 40 * k); s.Open = .3f; }); s.Show(false); yield return .3f; g.cam.focus = null; g.cam.slow = 0;
        }

        // ================================================================= the town, the Loom
        static IEnumerator Town(Game g)
        {
            var c = g.scene; var b = g.bead; var r = g.room; float y = b.cy - 60; bool left = b.cx < r.PxW / 2; yield return .4f; yield return c.Look(r.PxW * .5f, y - 90, 1.12f, 2.6f); yield return c.Say(null, "Lamps, and people talking."); yield return c.Look(r.PxW - 260, y - 40, 1, 2.2f); yield return c.Say(null, "Spindletown. They'll take in anyone who rolls up."); yield return c.Home(1.1f);
        }
        static IEnumerator Threshold(Game g)
        {
            var c = g.scene; var b = g.bead; yield return .4f; g.snd.Play("lever", .8f, .6f); yield return c.Look(b.cx + 160, b.cy - 90, 1.1f, 1.6f); yield return c.Say(null, "The shuttle's still running, with nobody at it."); yield return c.Say(null, "Two nails in the wall. A pair of scissors used to hang there."); yield return c.Home(.9f);
        }
        static IEnumerator Truth(Game g) { var c = g.scene; var b = g.bead; g.snd.Music(null); yield return .5f; yield return c.Look(b.cx, b.cy - 30, .78f, 1.6f); yield return c.Say(null, "The Weaver puts her shuttle down. She's holding two ends of red string."); yield return .3f; }
        static readonly string[] TruthPages = { "\u201CEveryone thinks it was my scissors. I let them think so.\u201D", "\u201CBut look at it. Does that look cut to you? They're still in the loops I tied.\u201D", "\u201CThey hooked onto a clasp, at the back. That was you. You held both ends, and she never knew you were there.\u201D", "\u201CShe'd started to stoop, by then, with all that glass round her neck. You had a better view of it than anybody.\u201D", "\u201CNobody cut it, love. You let go.\u201D", "\u201CI knew you'd turn up in the end. Why do you think I chalk everything? So whoever was coming could get out of the way.\u201D", "\u201CShe's still up there. Go and see her. After that it's your string.\u201D" };

        // ---- the Moon, calling
        static IEnumerator Faint(Game g) { var c = g.scene; var b = g.bead; g.snd.Play("bell", .6f, .7f); g.fx.Ring(b.cx, b.cy, 20, 260, 1.6f, Palette.Moon); yield return c.Look(b.cx, b.cy - 40, .8f, 1.5f); b.asleep = true; yield return .8f; }
        static readonly (int, string[])[] Calls =
        {
            (1, new[] { "A voice, from a long way up.", "\u201COne of them's gone warm. I can feel it from here.\u201D", "\u201CIs that you? I'm sorry, I never learned the names. There were so many of you.\u201D" }),
            (3, new[] { "\u201CThat's three. I can lift my head.\u201D", "\u201CI keep going over that night. I think I must have done something.\u201D", "\u201CIt didn't hurt, if you were wondering. It went light, and then it got cold.\u201D" }),
            (6, new[] { "\u201CSix. That's all the big ones.\u201D", "\u201CThere's still a gap at the back, though. I can't see it. I never could.\u201D", "\u201CCome up here, would you? I'd like to see who it is.\u201D" }),
        };

        // ================================================================= taking what a keeper leaves
        public static IEnumerator Take(Game g, Relic r, Vector2 at)
        {
            var c = g.scene; var b = g.bead; g.snd.Music(null); g.snd.Play("cometCharge"); yield return c.Look(at.x, at.y - 20, .68f, .9f); yield return .8f; g.snd.Play("mend", 1.2f, .8f); g.fx.Ring(at.x, at.y, 90, 8, .5f, Palette.Red); yield return .45f;
        }
        /// What each of them remembers of the night the beads came down.
        public static readonly Dictionary<string, string[]> Memories = new Dictionary<string, string[]>
        {
            ["gnarlknot"] = new[] { "Something came down past it, and it caught the end.", "It was only meant to hold on until somebody came for it. Nobody came." },
            ["mossmother"] = new[] { "A silver hem went by, just above the trees. That's the last nice thing it saw.", "After that it was dark, and something warm fell on it. So it shut, and it stayed shut." },
            ["petalmaw"] = new[] { "The greenhouse used to fill up with moonlight, right to the roof.", "When that started to go, it ate what was left. It thought that was how you save things." },
            ["wickwidow"] = new[] { "She lit one candle for every bead that fell.", "She asked everyone who came through which ones had lived. They all said they'd find out." },
            ["sporecap"] = new[] { "The Elder doesn't sleep, so the Elder saw it.", "\u201CA dropped thing tumbles,\u201D it told the moss. \u201CThese came straight down, as if somebody had opened a hand.\u201D" },
            ["gearwright"] = new[] { "It remembers the Weaver's hands, fitting the needle.", "She built it to sew the strand back together. Then she went away, and never brought the thread." },
            ["gullet"] = new[] { "A light went down past it, into the deep water.", "Someone up above was shouting. It thought she was angry, so it drank the sea and hid." },
            ["vitrius"] = new[] { "He found one in the ash once. It burned his hands, and he held it anyway.", "He's blown a thousand to match. They all come out cold." },
            ["prismwarden"] = new[] { "It was the only one who bothered to look at the ends.", "\u201CThat isn't a cut,\u201D it said. There was nobody there to tell." },
            ["carillon"] = new[] { "At night he could hear her breathing, all that way up. It sounded like hard work.", "So he rang, to let her know somebody else was awake." },
            ["quill"] = new[] { "The Archivist wrote down what happened, and locked it in a drawer.", "\u201CIt was the clasp. The little one, at the back. It won't remember, but it'll turn up here sooner or later, wanting to know.\u201D" },
            ["gnash"] = new[] { "She saw the last one come down. It didn't shine like the rest.", "It was small, and slow, and it had an awful lot of red string." },
            ["brinematron"] = new[] { "Things came down on the water and she gathered them up. Ribbon, feathers, a glove.", "Nobody asked for any of it back. She kept it soft for them anyway." },
            ["reflection"] = new[] { "It went everywhere Bead went, a little behind.", "Then one day it got there first, and waited, and thought about that." },
            ["galeharrow"] = new[] { "It hit every wall in the Heights, trying to follow her down.", "After a while it stopped minding the walls. It only minded stopping." },
            ["sentinel"] = new[] { "It was told to stand until the next one came.", "One loop through another, and another through that. It counted them. It never got to the end." },
            ["hoarder"] = new[] { "There was a purse, and somebody pulled the string.", "It has been trying to do that to the whole world ever since." },
            ["rimehorn"] = new[] { "The stag froze itself solid to keep one thing from spoiling.", "It isn't a light. It's a clasp, sitting open in the ice. It's your size." },
        };
        /// A few words as each one rises. Name first, or nothing for the tale's own voice.
        public static readonly Dictionary<string, (string, string)> Words = new Dictionary<string, (string, string)>
        {
            ["gnarlknot"] = (null, "It's got your string. Asking won't help."), ["mossmother"] = (null, "It keeps whatever falls on it."), ["brassbeetle"] = (null, "Somebody wound it up once, to see what would happen."), ["petalmaw"] = (null, "It's eaten all the light in here, and it's still hungry."), ["glassmoths"] = ("Lumen & Lacuna", "We take turns. You won't know whose."),
            ["wickwidow"] = ("Wickwidow", "Another one. Hold still, dear. I'll light you a candle."), ["ossuaryknight"] = ("Ossuary Knight", "I've counted the dead twice. You're not on the list."), ["sporecap"] = ("Sporecap Elder", "Shhh. I could hear you rolling from the gate."), ["hush"] = (null, "You won't hear it."), ["gearwright"] = (null, "A hundred years on the same seam, and nobody ever threaded it."),
            ["choir"] = ("The Tin Choir", "From the top, everyone. You at the back, come in when you're hit."), ["gullet"] = (null, "The water stops. Then it starts coming toward you."), ["brinematron"] = ("Brine Matron", "The tide brings me all sorts. I keep the ones that wriggle."), ["vitrius"] = ("Vitrius", "Wrong, wrong, cold, wrong... and you. You're red. Get in the fire."), ["cindertwins"] = ("Ash & Ember", "She's fire. He's ash. He goes second."),
            ["prismwarden"] = ("Prism Warden", "Stand in the light, please. I'd like to see what you're made of."), ["reflection"] = (null, "Bead rolls left. So does Bead."), ["carillon"] = (null, "Nobody's rung him in years."), ["galeharrow"] = (null, "That isn't wind."), ["quill"] = ("Archivist Quill", "Ah. Page nine hundred and four. You're early."),
            ["inkwraith"] = (null, "Someone crossed out a name so hard that it got up."), ["gnash"] = ("Broodmother Gnash", "Mine. Mine. All of it. What are you? Also mine."), ["stingercourt"] = ("The Stinger Court", "Kneel, or be stood on."), ["rimehorn"] = (null, "The ice creaks. It was only asleep."), ["sentinel"] = ("Frostbound Sentinel", "One ember left, and you've let the draught in."),
            ["weaver"] = ("The Weaver", "Mind the threads. I'd know that roll anywhere."), ["selene"] = ("Selene", "There you are. Oh, you're so small."), ["hollowthread"] = (null, "That isn't her. That's what was wrapped round her."), ["unraveller"] = (null, "Everything comes undone. I just help it along."), ["lintking"] = ("The Lint King", "Who dares track a floor into my dust?"),
            ["hoarder"] = ("Glint Hoarder", "I've counted it all, and I'm one short. Is it you?"), ["rollmasters"] = ("The Rollmasters", "Lesson's over. Show us."), ["firstbead"] = (null, "Before the strand, there was a single bead."),
        };
    }
}
