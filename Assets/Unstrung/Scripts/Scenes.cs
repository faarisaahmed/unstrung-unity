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
            if (wisp != null) { yield return c.Move(wisp, b.cx + 96, b.cy - 74, 2.6f); wisp.Jumped(); } yield return .4f; yield return c.Say(Wisp, "Another one down. This one is so small."); yield return c.Say(Wisp, "...Wait. You're warm."); b.asleep = false; b.Impulse(1.25f, .8f); g.snd.Play("beadling", .8f); yield return .9f;
            yield return c.Say(Wisp, "Oh! You're awake, little bead. Nobody down here wakes up."); yield return c.Say(Wisp, "See the red line? That is the end of the world's thread. You came down still tied to it."); yield return c.Say(Wisp, "Go on. See where it goes."); if (wisp != null) yield return c.Move(wisp, stay.x, stay.y, 1.5f); yield return c.Home(.7f);
        }
        static IEnumerator Warden(Game g)
        {
            var c = g.scene; var b = g.bead; var room = g.room; float floor = 21 * 32; yield return .5f; var p = (Puppet)g.Add(new Puppet(g, "boss/gnarlknot", 33 * 32, floor, Art.Actor - 2, 1, new Color(.42f, .36f, .56f))); var line = Art.Thread(p.tr, .1f, Art.Actor - 3); line.positionCount = 14; float drag = 0; p.also = dt => { for (int i = 0; i < 14; i++) { float f = i / 13f; line.SetPosition(i, U.W(p.cx - 30 - f * drag, floor - 6 - 70 * Mathf.Pow(1 - f, 3) - Mathf.Sin(f * 9 + p.age * 2) * 4 * f)); } };
            yield return c.Look(33 * 32, floor - 110, .92f, 1.3f); g.snd.Play("rustle", 1.5f, .6f); yield return .5f; for (int k = 0; k < 4; k++) { float x0 = p.cx; yield return c.During(.62f, q => { p.b.x = Mathf.Lerp(x0, x0 + 88, Mathf.SmoothStep(0, 1, q)) - 10; p.b.y = floor - 20 - Mathf.Sin(q * Mathf.PI) * 12; p.rot = Mathf.Sin(q * Mathf.PI * 2) * 4; p.face = 1; drag = Mathf.Min(420, drag + 160 * c.dt); }); g.snd.Play("land", 1.5f, .55f); g.cam.AddTrauma(.24f); g.fx.Dust(p.cx, floor, 9, g.look.dust, 150); yield return .16f; if (k == 0) { g.snd.Play("bossRoar", .5f, 1.1f); g.hud.Caption("Pip", "Don't move. That's the Warden."); } }
            yield return .4f; g.hud.Caption(null, null); p.dead = true; yield return .3f; float px = b.cx; foreach (var e in g.ents) if (e is Npc n && n.id == "pip") px = n.cx; yield return c.Look(px, floor - 90, .84f, 1f); yield return c.Say("Pip", "It's got the end of your thread wound round its fist. It hasn't let go of anything in a hundred years."); yield return c.Say("Pip", "If you want it back you'll have to ask. Hard."); yield return c.Home();
        }
        public static IEnumerator Shears(Game g, Shears s)
        {
            var c = g.scene; var b = g.bead; float y = b.cy - 30; g.snd.Music(null); yield return .5f; g.snd.Play("clink", .7f, .6f); yield return .5f; g.snd.Play("clink", .9f, .55f); b.m.facing = -1; yield return .4f; s.Show(true); s.Open = 1; float end = b.cx - 250; s.Put(end - 420, y - 30); yield return c.Look(b.cx - 150, y - 20, .95f, .7f); yield return c.During(1.5f, k => { s.Put(end - 420 + 420 * Mathf.SmoothStep(0, 1, k), y - 30 + Mathf.Sin(k * 7) * 6); s.Open = .55f + .45f * Mathf.Sin(k * 9); });
            yield return .3f; yield return c.During(.09f, k => s.Open = 1 - k); s.Snip(1.2f); g.fx.Bits(b.cx - 60, y + 30, 16, Palette.Red, 320); yield return .5f; yield return c.Say(null, "Something else has been following the thread. It snips off whatever is loose."); yield return c.Say(null, "Bead is loose."); yield return c.During(.4f, k => s.Open = k); b.m.facing = 1; g.cam.focus = null; g.cam.slow = 0;
        }
        public static IEnumerator Jammed(Game g, Shears s)
        {
            var c = g.scene; var b = g.bead; float gx = b.cx - 190, y = s.Y; g.scene.Framed = false; yield return c.Look(b.cx - 90, b.cy - 70, .9f, .35f); b.m.facing = -1; float x0 = s.Tip; yield return c.During(.35f, k => { s.Put(Mathf.Lerp(x0, gx, k * k), Mathf.Lerp(y, b.cy - 60, k)); s.Open = 1; }); g.snd.Play("bonkWall", 1.6f, .7f); g.snd.Play("rockBreak"); g.cam.AddTrauma(.8f); g.HitStop(.1f); g.fx.Dust(gx, b.cy - 60, 26, g.look.dust, 330); g.fx.Spark(gx, b.cy - 60, 20, Palette.Steel, 560);
            for (int i = 0; i < 3; i++) { yield return .34f; g.snd.Play("clink", 1.3f, .6f + i * .08f); g.cam.AddTrauma(.25f); int d = i % 2 == 0 ? -1 : 1; yield return c.During(.18f, k => { s.Put(gx + d * 7 * Mathf.Sin(k * 9), b.cy - 60 + d * 5 * Mathf.Sin(k * 7)); s.Open = .8f + .2f * Mathf.Sin(k * 12); }); }
            yield return .5f; g.snd.Play("clink", 1, 1.4f); yield return c.Say(null, "Stuck fast. Something small works loose from the rivet and falls."); g.snd.Play("rustle", 1.2f, .6f); yield return c.During(1.5f, k => { s.Put(gx - 560 * k * k, b.cy - 60 - 40 * k); s.Open = .3f; }); s.Show(false); yield return .3f; g.cam.focus = null; g.cam.slow = 0;
        }

        // ================================================================= the town, the Loom
        static IEnumerator Town(Game g)
        {
            var c = g.scene; var b = g.bead; var r = g.room; float y = b.cy - 60; bool left = b.cx < r.PxW / 2; yield return .4f; yield return c.Look(r.PxW * .5f, y - 90, 1.12f, 2.6f); yield return c.Say(null, "Lamps. And under the lamps, voices."); yield return c.Look(r.PxW - 260, y - 40, 1, 2.2f); yield return c.Say(null, "Spindletown was here before the beads came down. It has been taking them in ever since."); yield return c.Home(1.1f);
        }
        static IEnumerator Threshold(Game g)
        {
            var c = g.scene; var b = g.bead; yield return .4f; g.snd.Play("lever", .8f, .6f); yield return c.Look(b.cx + 160, b.cy - 90, 1.1f, 1.6f); yield return c.Say(null, "The shuttle is still going. Back, and forth, and back."); yield return c.Say(null, "On the wall there are two nails, where a pair of scissors used to hang."); yield return c.Home(.9f);
        }
        static IEnumerator Truth(Game g) { var c = g.scene; var b = g.bead; g.snd.Music(null); yield return .5f; yield return c.Look(b.cx, b.cy - 30, .78f, 1.6f); yield return c.Say(null, "The Weaver has put down the shuttle. She holds out something small: the two ends of a red thread."); yield return .3f; }
        static readonly string[] TruthPages = { "\u201CEveryone blames my scissors. I let them. It is kinder.\u201D", "\u201CLook at the ends. They are not cut. They are round, and clean, and still tied in the little loops I tied for you.\u201D", "\u201CYou were the clasp. The last I made, and the smallest. You sat at the back of her neck, holding both ends, and she never once saw you.\u201D", "\u201CShe bowed her head a little lower every year under the weight. And one quiet night, you were tired of watching it.\u201D", "\u201CNobody cut the strand, little one. You let go.\u201D", "\u201CShe is still up there. Go and see what she wants. Then ask yourself what you do.\u201D" };

        // ---- the Moon, calling
        static IEnumerator Faint(Game g) { var c = g.scene; var b = g.bead; g.snd.Play("bell", .6f, .7f); g.fx.Ring(b.cx, b.cy, 20, 260, 1.6f, Palette.Moon); yield return c.Look(b.cx, b.cy - 40, .8f, 1.5f); b.asleep = true; yield return .8f; }
        static readonly (int, string[])[] Calls =
        {
            (1, new[] { "In the dark behind Bead's eyes, a very large, very quiet voice.", "\u201COh. One of them is warm again. I can feel it from here.\u201D", "\u201CIs it you, doing that? I'm sorry. I don't know your name. I only ever knew there were a great many of you.\u201D" }),
            (3, new[] { "\u201CThree. I can hold my head up now, a little.\u201D", "\u201CI have been trying to remember that night. I keep thinking I must have done something wrong.\u201D", "\u201CIt did not hurt, you know. Everyone asks. It was only suddenly very light, and then very cold.\u201D" }),
            (6, new[] { "\u201CSix. All six.\u201D", "\u201CThere is one place left, at the back of my neck. I have never been able to see it. I can feel it is empty.\u201D", "\u201CLittle one. Come up. I would like to look at you.\u201D" }),
        };

        // ================================================================= taking what a keeper leaves
        public static IEnumerator Take(Game g, Relic r, Vector2 at)
        {
            var c = g.scene; var b = g.bead; g.snd.Music(null); g.snd.Play("cometCharge"); yield return c.Look(at.x, at.y - 20, .68f, .9f); yield return .8f; g.snd.Play("mend", 1.2f, .8f); g.fx.Ring(at.x, at.y, 90, 8, .5f, Palette.Red); yield return .45f;
        }
        /// What each of them remembers of the night the beads came down.
        public static readonly Dictionary<string, string[]> Memories = new Dictionary<string, string[]>
        {
            ["gnarlknot"] = new[] { "The knot remembers holding.", "Something precious was falling, and it caught the end. It held on so hard, and for so long, that it forgot what for." },
            ["mossmother"] = new[] { "It remembers a hem, brushing the treetops: silver, and very far from home.", "Then the light went, and it closed on the first warm thing it touched, and would not open again in case that went too." },
            ["petalmaw"] = new[] { "It remembers a morning that was only moonlight, pouring through the glass.", "It could see the light was running out. So it ate it. It thought that was how you keep a thing." },
            ["wickwidow"] = new[] { "She remembers counting. One candle for each bead that fell.", "She asked everyone who passed which of them were still alive. Nobody ever came back to say." },
            ["sporecap"] = new[] { "The Elder was awake that night. The Elder is always awake.", "\u201CThey did not come down like things dropped,\u201D it told the moss. \u201CThey came down like things let go.\u201D" },
            ["gearwright"] = new[] { "It remembers the Weaver's hands, putting the needle into it.", "It was built to mend the strand. She gave it everything it needed but the thread, and she never could say why." },
            ["gullet"] = new[] { "It remembers a light, sinking.", "Someone above was calling and calling. It thought she was angry. It drank the whole sea so that she would not find it." },
            ["vitrius"] = new[] { "He remembers one bead in the ash, too hot to hold, and how he held it.", "Since then he has blown a thousand just like it. Not one of them has been warm." },
            ["prismwarden"] = new[] { "The Warden remembers looking closely. It was the only one who did.", "\u201CThere is no cut,\u201D it said, to nobody. \u201CThe ends are clean, and round. It was opened.\u201D" },
            ["carillon"] = new[] { "The bell remembers hearing her breathe, every night, up there in the dark.", "It could hear how tired she was. It rang so that she would know somebody was awake." },
            ["quill"] = new[] { "The Archivist wrote it all down, and then locked the drawer.", "\u201CThe clasp, the last and smallest, grew tired of watching her bow her head. It does not remember. It will come here one day, and ask.\u201D" },
            ["gnash"] = new[] { "She remembers the last one down. Not like the others: no light in it at all.", "Only a small round thing, falling slowly, with a red thread streaming out behind." },
            ["rimehorn"] = new[] { "The stag remembers what it froze itself to keep.", "Not a light. A clasp, standing open in the ice. It is a very small one. It is exactly your size." },
        };
        /// A few words as each one rises. Name first, or nothing for the tale's own voice.
        public static readonly Dictionary<string, (string, string)> Words = new Dictionary<string, (string, string)>
        {
            ["gnarlknot"] = (null, "It has your thread. It does not know it is yours."), ["mossmother"] = (null, "Whatever falls here, it keeps."), ["brassbeetle"] = (null, "Somebody wound it up once, to see what would happen."), ["petalmaw"] = (null, "All this glass, and not one shadow of light left over."), ["glassmoths"] = ("Lumen & Lacuna", "One of us shines. The other is where it lands."),
            ["wickwidow"] = ("Wickwidow", "Another one. Hold still, dear. I'll light you a candle."), ["ossuaryknight"] = ("Ossuary Knight", "The dead are counted. You are not among them. Yet."), ["sporecap"] = ("Sporecap Elder", "Hush, now. You roll so loudly."), ["hush"] = (null, "You will not hear this one coming."), ["gearwright"] = (null, "It has been sewing the same seam for a hundred years. There is no thread in it."),
            ["choir"] = ("The Tin Choir", "From the top, everyone. And you, small one: come in on the beat."), ["gullet"] = (null, "The water goes very still. Then all of it leans toward you."), ["brinematron"] = ("Brine Matron", "Everything the tide brings me is my child."), ["vitrius"] = ("Vitrius", "Wrong, wrong, cold, wrong... and you. You're red. Get in the fire."), ["cindertwins"] = ("Ash & Ember", "She burns. He falls. Try to keep up."),
            ["prismwarden"] = ("Prism Warden", "Stand in the light. I should like to see what you are made of."), ["reflection"] = (null, "Bead rolls left. So does Bead."), ["carillon"] = (null, "It has been a long time since anyone rang for him."), ["galeharrow"] = (null, "The wind up here has a shape, and it has seen you."), ["quill"] = ("Archivist Quill", "Ah. Page nine hundred and four. You are early."),
            ["inkwraith"] = (null, "Someone crossed out a name so hard that it got up."), ["gnash"] = ("Broodmother Gnash", "Mine. Mine. All of it. What are you? Also mine."), ["stingercourt"] = ("The Stinger Court", "Kneel, or be stood on."), ["rimehorn"] = (null, "The ice breathes out."), ["sentinel"] = ("Frostbound Sentinel", "One ember left. You will not blow on it."),
            ["weaver"] = ("The Weaver", "Mind the threads. I know that roll. I know exactly who you are."), ["selene"] = ("Selene", "There you are. Oh, you're so small."), ["hollowthread"] = (null, "Not the Moon. What was wrapped round her."), ["unraveller"] = (null, "Nothing can hold on to nothing."), ["lintking"] = ("The Lint King", "Who dares track a floor into my dust?"),
            ["hoarder"] = ("Glint Hoarder", "I counted them. There was one missing. It was you, wasn't it."), ["rollmasters"] = ("The Rollmasters", "Lesson's over. Show us."), ["firstbead"] = (null, "Before the strand, there was a single bead."),
        };
    }
}
