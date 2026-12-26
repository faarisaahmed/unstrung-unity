using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unstrung
{
    /// Everyone Bead meets between the Fray and the Hall of Echoes: what they say, sell, polish and teach.
    public static partial class Npcs
    {
        static void Def(string id, string name, string verb, int voice, float w, float h, float light, Func<Game, Npc, Talk> talk, Func<Save, bool> hideIf = null) => all[id] = new NpcDef { name = name, verb = verb, voice = voice, w = w, h = h, light = light, talk = talk, hideIf = hideIf };
        static bool Beat(Save s, string id) => s.Has("boss_" + id); static bool Ended(Save s) => s.endings.Has("A") || s.endings.Has("B") || s.endings.Has("C");
        /// The first meeting: true once, and remembered.
        static bool First(Game g, string key) { if (g.save.Has("met_" + key)) return false; g.save.Set("met_" + key); return true; }
        /// Small talk: a different line every few seconds.
        static string Any(params string[] a) => Any(0, a); static string Any(int salt, string[] a) => a[((int)(Time.unscaledTime / 7) + salt) % a.Length];
        static string[] Plus(bool on, string[] a, params string[] more) { if (!on) return a; var l = new List<string>(a); l.AddRange(more); return l.ToArray(); }
        static bool Pay(Game g, int n) { if (g.save.glints < n) { g.snd.Play("deny"); return false; } g.save.glints -= n; g.snd.Play("buy"); return true; }
        static string Purse(int n) => "{\"item\": \"glints\", \"value\": " + n + "}"; static string Tied(string id) => "{\"item\": \"knot\", \"id\": \"" + id + "\"}";
        /// A present at the end of a conversation, given once: the flag goes up with it.
        static Talk Gift(this Talk t, Game g, string flag, string give) => t.Then(() => { if (flag != null) g.save.Set(flag); Items.Grant(g, give); });

        static partial void Townsfolk()
        {
            // the Fray and Spindletown
            Def("threadwisp", "Threadwisp", "Listen", 5, 24, 34, 120, Threadwisp); Def("bobbin", "Mother Bobbin", "Talk", 2, 40, 60, 60, MotherBobbin); Def("tinsmith", "Tinsmith Ferrule", "Talk", 0, 48, 46, 0, Tinsmith); Def("beadmother", "The Beadmother", "Talk", 1, 46, 54, 70, Beadmother); Def("gossamer", "Gossamer", "Talk", 3, 40, 58, 110, Gossamer); Def("elder", "Elder Loam", "Talk", 0, 64, 44, 0, Elder);
            Def("rollmaster_spin", "Master Whirl", "Talk", 1, 38, 38, 0, Whirl, s => s.Has("trio_ready") && !Beat(s, "rollmasters")); Def("rollmaster_rebound", "Master Carom", "Talk", 2, 36, 36, 0, Carom); Def("rollmaster_cyclone", "Master Vortice", "Talk", 3, 36, 36, 0, Vortice);
            // Sir Burl, on his way down
            Def("burl_hollows", "Sir Burl", "Talk", 1, 40, 32, 0, BurlHollows); Def("burl_kilns", "Sir Burl", "Talk", 1, 40, 32, 40, BurlKilns); Def("burl_loom", "Sir Burl", "Talk", 1, 40, 32, 0, BurlLoom);
            // one for every kingdom
            Def("bellkeeper", "Bellkeeper Tull", "Talk", 0, 40, 36, 0, Bellkeeper); Def("mothmaid", "Pell the Mothmaid", "Talk", 4, 36, 46, 0, Mothmaid); Def("chandler", "The Chandler", "Talk", 3, 28, 46, 140, Chandler); Def("hushling", "Hushling", "Listen", 5, 26, 30, 0, Hushling); Def("tinkerbot", "Tinkerbot Nine", "Talk", 4, 30, 36, 0, Tinkerbot); Def("diver", "Old Brine", "Talk", 0, 40, 36, 0, Diver); Def("glassmonk", "Brother Cullet", "Talk", 1, 34, 50, 60, Glassmonk);
            Def("twinseer", "The Twinseer", "Listen", 4, 38, 56, 80, Twinseer); Def("ringer", "Ringer Wren", "Talk", 4, 30, 32, 0, Ringer); Def("librarian", "The Librarian", "Talk", 3, 36, 46, 0, Librarian); Def("hivedeserter", "Vesp", "Talk", 2, 32, 36, 0, Vesp); Def("frozenpilgrim", "The Frozen Pilgrim", "Listen", 0, 32, 48, 0, Pilgrim, s => s.Has("pilgrim_gone"));
            Def("weaverecho", "Echo of the Weaver", "Listen", 1, 56, 46, 90, WeaverEcho); Def("moonchild", "The Moonchild", "Listen", 5, 28, 52, 200, Moonchild); Def("lintjester", "Motley", "Talk", 5, 30, 30, 0, Motley); Def("echokeeper", "The Echokeeper", "Listen", 2, 36, 50, 120, Echokeeper);
        }

        // ================================================================= the Fray
        static Talk Threadwisp(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "threadwisp")) return new Talk("Oh! Oh, you're awake. You fell such a long way. Everything did.",
                "I'm only a thread. A little loose one. But I kept a little light, and you looked like you needed some.",
                "If something tries to hurt you, Bonk it. Press {hit} and put your whole head into it. You have a very good head for it.",
                "You've lost a Coat. Look, there, you can nearly see the glass. Somebody wound that on you by hand.",
                "It'll go back. Roll fast, that puts the twist in, and then hold {focus} and keep rolling till it lies flat. She used to do it with her thumb. She called it buffing.",
                "Go right. Keep rolling. The way out is up, and up is always further than it looks.");
            if (Ended(s)) return new Talk("You came back down! Nobody comes back down.", "You look... finished. Like the end of a seam. In a good way.");
            if (s.greatBeads >= 1) return new Talk("You're carrying something heavy and bright.", "You remind me of someone. Someone at the very end of the thread. ...No. Never mind. Keep rolling.");
            if (Beat(s, "gnarlknot")) return new Talk("The knot came undone! I felt it all through the cloth.", "Up and right now. There's a town. It rains there, and nobody minds.");
            return new Talk(Any("Bonk with {hit}. Roll fast to wind up Spin. Hold {focus} while rolling to Buff. That's nearly everything I know.",
                "Thin floors let you drop through. Hold {down} and press {jump}.",
                "Cracked walls are only pretending. Bonk them until they admit it."));
        }

        // ================================================================= Spindletown
        static Talk MotherBobbin(Game g, Npc n)
        {
            var t = First(g, "bobbin") ? new Talk("Well! Look what the rain rolled in. A bead! A real one, with eyes.",
                "I'm Mother Bobbin. I keep the shop, and the gossip, and an eye on everyone who comes up that road. Mostly the gossip.",
                "Don't drip on the merchandise, dear. What can I do for you?")
                : new Talk(Any("There you are. Wipe your... well, all of you.", "Back again! I knew it. I said to the kettle, I said, that bead will be back.", "Mind the pins. What'll it be?"));
            return t.Choice("Shop", () => g.hud.Shop(Shops.Bobbin)).Choice("Marble Jar", () => n.Next(MarbleJar(g))).Choice("Talk", () => n.Next(Gossip(g.save))).Choice("About Coats", () => n.Next(Coats(g.save))).Choice("Leave");
        }
        /// What a Coat is, from somebody who sells wool.
        static string[] Coats(Save s) => s.lore.Has("loom_2")
            ? new[] { "She wound it on you herself? With her thumb?", "Well. That explains the tension. I've been in wool all my life and I never saw a first layer that even.", "You know nobody has to do that for you now. You do it yourself, every time you roll. But I'd do it, dear. If you wanted. Any evening." }
            : new[] { "Your Coats? That's you, dear. Well. The middle of you is glass, and about as big as a pea. The rest is yarn, and every layer of yarn is a Coat.",
                "Something clouts you, a layer rips off. When it's down to the glass, there's nothing left to rip.",
                "To get one back you need twist. Pull a bit of fluff off anything and it falls apart in your fingers. Twist it and you could hang a kettle on it. You twist yourself up when you roll.",
                "Then you buff it. Roll it down flat, hard and quick, till it shines and stays put. I do every ball in the shop before I close.",
                "Whoever wound your first one was good. I'd like to meet them." };
        static string[] Gossip(Save s)
        {
            if (s.endings.Has("C")) return new[] { "Did you see it? The east went gold. Every candle in my stock is worthless now.", "I've never been so happy to be ruined." };
            if (s.endings.Has("B")) return new[] { "The Moon looks different. Smaller? Brighter. Like someone took something heavy off her.", "Good for her. Nobody should wear jewellery that heavy." };
            if (s.endings.Has("A")) return new[] { "I had the strangest dream. You'd gone up, and you never came down.", "And then here you are, dripping on my floor. Sit. Dry off. I kept your shelf. I know. I know. Just in case." };
            if (s.greatBeads >= 6) return new[] { "All six. The Elder's gone quiet.", "When the Elder goes quiet, dear, something is about to happen. Eat something before it does." };
            if (s.greatBeads >= 1) return new[] { "You've a Great Bead on you. I can see it glowing through your... well, you don't have pockets. Through you, then.", "Does it hurt? Carrying it? You can say." };
            if (s.Can("sap") && !s.Can("lantern")) return new[] { "Going down to the Catacombs? Buy a lantern.", "Don't look at me like that. I'm not upselling. I'm mothering." };
            if (s.Can("sap")) return new[] { "You went down the well and came back up a wall. The whole square's talking.", "Well. I'm talking. The square is listening." };
            return new[] { "Down the well is the Hollows. Moss and bells, and a great prickly Burrwarden who does not let go of visitors.", "Wipe your feet. On the way back, I mean. Mine are clean." };
        }

        /// Glass Marbles, traded in one tier at a visit.
        static readonly (int n, string give, string say)[] marbleTiers = {
            (3, Purse(400), "Three marbles! Clink, clink, clink. Here, a little something."),
            (6, Purse(900), "Six! The jar's half full. Or half empty. I prefer full."),
            (9, Purse(1600), "Nine. You must be looking under every rock. I approve."),
            (11, "{\"item\": \"ring\"}", "Eleven. The jar is full. I've been saving this ring for whoever filled it. It's gilded. It's yours."),
        };
        static Talk MarbleJar(Game g)
        {
            int have = g.save.marbles; foreach (var t in marbleTiers) if (have >= t.n && !g.save.Has("marbletier_" + t.n)) return new Talk(t.say).Gift(g, "marbletier_" + t.n, t.give);
            foreach (var t in marbleTiers) if (have < t.n) return new Talk($"{have} marble{(have == 1 ? "" : "s")} in the jar. Bring me {t.n - have} more and we'll talk.");
            return new Talk("The jar is full. I just like to look at it, now.");
        }

        static Talk Tinsmith(Game g, Npc n)
        {
            var s = g.save;
            if (s.Holds("tinsmithMold") && !s.Has("mold_returned")) return new Talk("...That's my mold.",
                "Lost it in the dark forty years back. Cast my first bell in that. My father's hands. Then mine.",
                "Here. Don't argue. Don't look at me. I'm fine. Tin dust. In my eye.").Gift(g, "mold_returned", Purse(800));
            var intro = First(g, "tinsmith") ? new[] { "Ferrule. Tinsmith. You're dull.", "Your shell. Dull. Bring Pale Tin, I polish. Polished shell, harder Bonk.", "Tin's rare. Bosses hoard it. Bells hide it. Go look." }
                : new[] { s.polish >= 4 ? "Nothing left to polish. Shine like that, they'll mistake you for the Moon." : s.Holds("ore") ? "Tin. Good. Want it worked?" : Any("No tin? Then no polish.", "Hmph. Still dull.", "Pale Tin. Bring it.") };
            if (s.polish >= 4) return new Talk(Plus(Ended(s), intro, "Heard what you did. Up there. ...Good work. That's all."));
            return new Talk(intro).Choice("Polish shell", () => n.Next(Polish(g, n))).Choice("Leave");
        }
        static readonly int[] polishCost = { 300, 800, 1500, 2500 };
        static Talk Polish(Game g, Npc n)
        {
            var s = g.save; if (s.polish >= 4) return new Talk("Nothing left to polish. You're all shine."); int cost = polishCost[s.polish];
            if (!s.Holds("ore")) return new Talk("No Pale Tin, no polish. Tin first. Then talk.");
            if (s.glints < cost) return new Talk($"Polish number {s.polish + 1}. One Pale Tin and {cost} Glints. You've got the tin. Not the Glints.");
            return new Talk($"Polish number {s.polish + 1}. One Pale Tin, {cost} Glints. Hold still. Shell gets harder. Bonk gets meaner.").Choice($"Polish ({cost} Glints)", () =>
            {
                if (!Pay(g, cost)) return; s.items["ore"]--; s.polish++; g.Refresh(); s.Write(); g.fx.Spark(g.bead.cx, g.bead.cy, 30, Palette.Gold); g.hud.Banner($"Polish {s.polish} of 4", "Bead's shell gleams. Bonk damage increased.");
                n.Next(Plus(s.polish == 4, new[] { Any(s.polish, new[] { "There. Bonk something. Feel that?", "Done. Don't scuff it.", "Good shell. Good tin. Good work. Mine, I mean." }) }, "That's the last of it. Finest shell I ever worked. Don't tell the others."));
            }).Choice("Not now");
        }

        /// The Beadmother's thanks, one tier at a visit.
        static readonly (int n, string give, string[] say)[] beadTiers = {
            (5, Purse(200), new[] { "Five! Five little lights, home and grumbling about the jars.", "Here, for your trouble. Don't spend it on sweets. Spend some of it on sweets." }),
            (10, Purse(600), new[] { "Ten. They sing at night now. Not well.", "This was in my mending basket. Glints, rolled up in a sock. Take them." }),
            (20, Tied("mothersblessing"), new[] { "Twenty! Hold still, now.", "I tied this the way my mother tied it for me. When you are down to your last Coat, hold it close. It will see you right, once." }),
            (30, Tied("thickshell"), new[] { "Thirty. And look at you, half your Coats hanging off, going where you've been.", "This will hold one on by a thread, if you keep at them. I worry, you see. It's what I'm for." }),
            (40, Purse(1000), new[] { "Forty. I've run out of clever things to give.", "Have money. Money is always clever." }),
            (49, Purse(3000), new[] {
                "Forty-nine. That is all of them. Every little one the strand let fall. I counted them from my window every night for an age.",
                "Sit with me a moment. I'll tell you what I am. I'm a knot.",
                "On the strand, between every bead, there was a little knot, so the beads would not grind each other away. That was all our work: to sit in between.",
                "When it came down, I fell with the little ones. Somebody had to keep them from rubbing.",
                "And you. I knew you the moment you rolled in dripping on my rug. I sat three beads from the end. I could feel you back there, holding everything together.",
                "Whatever you choose to do with that, little clasp: you were never only a thing that holds. You were a bead, too. Take this. Take all of it." }),
        };
        static Talk Beadmother(Game g, Npc _)
        {
            var s = g.save; int n = s.beadlings;
            if (First(g, "beadmother")) return new Talk("Come in out of the rain, little one. Mind the jars.",
                "Every little bead that fell, I count. Chips and seed-pearls, the ones too small to become kingdoms.",
                "Collectors put them in jars, because they glow. Break the jars. The little ones will find their own way to me. They always know where I am.");
            if (s.Holds("wishbone") && !s.Has("wishbone_given")) return new Talk("A wishbone! You remembered.", "The little ones have been wanting to pull one. They'll argue about who wins for a month. Here, that's for the trouble.").Gift(g, "wishbone_given", Purse(600));
            var due = Array.FindAll(beadTiers, t => n >= t.n && !s.Has("beadtier_" + t.n));
            if (due.Length > 0) return new Talk(Plus(due.Length > 1, due[0].say, "Oh, and talk to me again. There's more. I keep losing track; there are so many of them now.")).Gift(g, "beadtier_" + due[0].n, due[0].give);
            if (n >= 49) return new Talk(Ended(s) ? "They're asleep. All of them. Forty-nine. Fifty, with you home." : "Hush. They're sleeping. All forty-nine. Fifty, when you're home.");
            return new Talk(n == 0 ? "None home yet. That's all right. It was a long fall." : $"{n} home. {49 - n} still out there in the dark, in jars, glowing at nobody.", $"Bring {Array.Find(beadTiers, t => n < t.n).n - n} more home and I'll have something for you.");
        }

        static Talk Gossamer(Game g, Npc n)
        {
            var s = g.save; bool pass = s.Holds("ferryPass"); Talk t;
            if (First(g, "gossamer")) t = new Talk("Gossamer, of the Moth Ferries. I carry folk between the kingdoms, on the wing, under the roof of the world.",
                "Every kingdom has a landing. Find one, and with a Pass, my moths will fly you to any other you've found.",
                "The Pass is 250 Glints. Wings are expensive. Ask anyone who has lost one.");
            else if (pass) t = new Talk(Plus(s.endings.Has("B"), new[] { Any("Moths fly at light. It's in the blood. The trick of being a ferry moth is to fly at a light and not into it.",
                "I have spent my whole life not flying at the Moon. You would be amazed how tiring that is.",
                "Find the landings, little one. My moths do the rest.") }, "The Moon looks lighter tonight. Less... fastened. Some nights I nearly let myself go to her. Nearly."));
            else t = new Talk("Still walking? A Pass is 250 Glints. Your little legs will thank you. Do you have legs?");
            return pass ? t : t.Choice("Buy Ferry Pass", () => g.hud.Shop(Shops.Gossamer)).Choice("Leave");
        }

        static Talk Elder(Game g, Npc n)
        {
            var s = g.save;
            if ((s.endings.Has("A") || s.endings.Has("B")) && !s.Holds("echoBell")) return new Talk("You came back. ...They don't, usually. The ones who go up.",
                "This bell hung in my hall before there was a town. It rings for the beaten. Ring it, and everything you ever bested will answer.",
                "There is a door behind this hall that only opens to an echo. I have never gone through. I am too slow to be answered.").Gift(g, null, "{\"item\": \"key\", \"id\": \"echoBell\"}");
            if (s.endings.Has("C")) return new Talk("Morning.", "I had the word all along. I was saving it. I am very glad I lived long enough to spend it.");
            if (s.Holds("echoBell")) return new Talk("The Hall is through the door. Thirty answered, they say. Three did not.", "And one... no. You'll find it, or it will find you.");
            if (First(g, "elder")) return new Talk("Mm. A bead.",
                "I saw them fall, you know. Every one. Like slow rain that glowed. I stood on the Spire and I did not catch a single one.",
                "I was young then. Barely four hundred.",
                "The gate up the hill opens to the Moon's Cradle. It wants the Moon Key, and the Weaver has that, far below everything.",
                "They say six lights must ring together before the way down to her opens. Six Great Beads. Kept by six who will not let go.");
            if (s.Holds("voidThread")) return new Talk("That thread you carry is not there.", "Be careful whom you cut with it, little one. And be more careful whom you don't.");
            if (s.Holds("moonKey")) return new Talk("You have the key.", "Go on, then. She is waiting. She has been waiting longer than me, and I am very, very old.");
            if (s.greatBeads >= 6) return new Talk("All six. I can feel them humming from here, like a hive.", "The way down opens under the Heart of the Hollows. The Weaver is waiting at the bottom. She always is.");
            if (s.greatBeads > 0) return new Talk($"{s.greatBeads} of six.", "Each Keeper loved their bead. Remember that, when you take it. Love that has nowhere to go turns into holding on.");
            return new Talk(Any("Patience. A snail learns it. A bead may have to.",
                "Look up when you can. She is smaller than she was. It is polite to look.",
                "The town was built so that someone would be here when they came back. The beads, I mean. Maybe you."));
        }

        // ================================================================= the Rollmasters
        static Talk Learn(this Talk t, Game g, Npc n, string id, int price, string name, string how) => t.Choice($"Learn {name} ({price})", () =>
        {
            if (!Pay(g, price)) { n.Next($"Your purse is lighter than your shell. Return with {price} Glints."); return; }
            var s = g.save; s.techniques[id] = 1; g.Refresh(); g.fx.Spark(g.bead.cx, g.bead.cy, 30, Palette.Gold); g.hud.Banner("Technique: " + name, how);
            bool trio = s.techniques.Has("spin") && s.techniques.Has("rebound") && s.techniques.Has("cyclone") && !s.Has("trio_ready"); if (trio) s.Set("trio_ready"); s.Write();
            n.Next(Plus(trio, new[] { $"Again. And again. {how} Until it is not a thing you do, but a thing you are." }, "Spin, Rebound and Cyclone. You hold all three. That has not happened in a very long time.",
                "The masters will feel it. Go to the Rolling Dojo in Spindletown. All three of us await you there, for the final test."));
        }).Choice("Leave");
        static Talk Trio(Save s) => Beat(s, "rollmasters") ? new Talk("You have bested all three of us. The dojo is yours.", "...Please do not take the dojo. It is our dojo.")
            : s.Has("trio_ready") ? new Talk("The masters await you in Spindletown's dojo. Do not keep us waiting. We are very old balls.") : null;
        static Talk Whirl(Game g, Npc n)
        {
            var s = g.save; if (Trio(s) is Talk t) return t;
            if (s.techniques.Has("spin")) return new Talk("Hold. Gather. Release. You remember.", "My rivals: Carom, who bounces about the Hushwood like a hailstone, and Vortice, who sulks in the clouds over Bellfry. Learn from them. Do not tell them I said so.");
            return (First(g, "whirl") ? new Talk("HAI! A ball! A fellow ball! Welcome to the Rolling Dojo, where we roll with PURPOSE.",
                "I am Master Whirl, first of the Rollmasters. My art is the Spin.",
                "Hold Bonk. Let the roll gather inside you, round and round. Then release: a spinning strike that cuts all about you.",
                "Eight hundred Glints, and it is yours. Enlightenment is free. Instruction is not.")
                : new Talk("The Spin awaits, little sphere. Eight hundred Glints.")).Learn(g, n, "spin", 800, "Spin", "Hold Bonk ({hit}) to charge, then release for a spinning strike.");
        }
        static Talk Carom(Game g, Npc n)
        {
            var s = g.save; if (Trio(s) is Talk t) return t;
            if (s.techniques.Has("rebound")) return new Talk("(whispering) Dash! Bonk! Ping! ...sorry. Pong.", "(whispering) Whirl is in his dojo in town. Vortice sulks up in Bellfry. Learn them all. Then we will see.");
            return (First(g, "carom") ? new Talk("HAI! I AM MASTER CAR-",
                "(whispering) Sorry. Sorry. The mushrooms. I am Master Carom. Of the Rebound.",
                "(whispering) Dash, and in the instant after, Bonk. You strike, you rebound, you strike again. Ping, pong, ping.",
                "(whispering) One thousand Glints. It is a very loud technique to teach quietly. I am charging for the difficulty.")
                : new Talk("(whispering) The Rebound. One thousand Glints. Ping.")).Learn(g, n, "rebound", 1000, "Rebound", "Bonk ({hit}) right after a dash ({dash}) for a ricocheting strike.");
        }
        static Talk Vortice(Game g, Npc n)
        {
            var s = g.save; if (Trio(s) is Talk t) return t;
            if (s.techniques.Has("cyclone")) return new Talk("Up, and around, and up.", "Whirl calls me aloof. I am merely higher than him. In every sense.");
            return (First(g, "vortice") ? new Talk("...",
                "You climbed all this way to bother me. Admirable. Irritating. I am Master Vortice, of the Cyclone.",
                "Hold Up. Charge your Bonk. Release, and rise in a whirl that carries you and cuts everything above.",
                "One thousand two hundred Glints. The view is free.")
                : new Talk("The Cyclone. Twelve hundred Glints. Do not haggle; the wind takes it personally.")).Learn(g, n, "cyclone", 1200, "Cyclone", "Hold {up} and charge Bonk ({hit}), then release for a rising whirl.");
        }

        // ================================================================= Sir Burl of the Curled Order
        static Talk BurlHollows(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "burl1")) return new Talk("HALT! Who rolls there? ...Ah. A fellow sphere. Well met!",
                "I am Sir Burl of the Curled Order, knight-errant, and, do not be alarmed, the Moon's own lost bead.",
                "Observe. (He curls up tight. He uncurls.) You see? Perfectly round. I am rolling home to her. It is only a matter of up.",
                "Unfortunately, up is behind that ledge, and I am a roller, not a climber. I am regrouping.");
            if (Beat(s, "mossmother")) return new Talk("You bested the Burrwarden? Grand. I would have done it myself, but I was curled at the time. Strategically.", "Onward! Upward! Well. Onward.");
            if (s.Can("sap")) return new Talk("You clung to the WALL. Squire, that is either sorcery or sap.", "Either way I am deeply jealous, and I will be taking the long way round.");
            return new Talk(Any("Still regrouping. Regrouping is a vital part of any quest.",
                "When I reach her, she will gasp. \"My bead!\" she will say. \"My bravest bead!\"",
                "Do not touch my lance. It is a pin. It is a very serious pin."));
        }
        static Talk BurlKilns(Game g, Npc n)
        {
            if (First(g, "burl2")) return new Talk("Squire! Don't come closer. I'm annealing.",
                "My plan is genius. The Moon will not recognise a grey bug. But a glass bead? She will know me at once.",
                "So I am baking my shell into glass. It is going... fine. It is going very hot.",
                "I have been here three days. I believe I am now slightly crispy.");
            if (Beat(g.save, "vitrius")) return new Talk("You have a Great Bead! May I... may I look?", "...It's so bright.", "Mine is... that is, I am... still grey. I'll give it another hour. Or ten.");
            return new Talk(Any("Still annealing. Do I look glassier? Be honest. No, don't.", "A knight must suffer for his quest. This is me suffering. Quite a lot, actually."));
        }
        static Talk BurlLoom(Game g, Npc n)
        {
            if (g.save.Has("burl_end")) return new Talk("Sir Burl is curled up tight around himself. He does not uncurl.", "He looks, at last, very much like a bead.");
            return new Talk("Squire. Well met. Well... met.",
                "I rolled downhill. It is the only direction I know. I rolled and rolled, and here is the very bottom of everything, and no Moon.",
                "I have been thinking. Knights are permitted to think, at the end of quests.",
                "I think I am not a bead. I think I was only ever round when I was frightened. And I have been frightened, squire, for a very long time.",
                "Here. My fortune. Thirty-seven Glints. A knight's ransom. A small knight.",
                "When you get up there, and you will, tell her a knight tried. That is all. Tell her he tried.",
                "I am going to curl up now. Just for a while. Just until I feel brave.").Gift(g, "burl_end", Purse(37));
        }

        // ================================================================= Mossbell Hollows, Glasswing Gardens, Tallow Catacombs
        static Talk Bellkeeper(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "tull")) return new Talk("EH? A VISITOR. YOU'LL HAVE TO SPEAK UP. NO, DON'T. I CAN'T HEAR YOU ANYWAY.",
                "I RING THE BELLS BY FEEL. THE MOTHER'S LITTLE ONES SLEEP BETTER WITH BELLS. SO DO I. I FEEL THEM IN MY FEET.",
                "THERE WAS A BELLMAKER ONCE, BUILT A BEETLE OUT OF BRASS TO RING THEM FOR HIM. IT GOT IDEAS. IT SULKS EAST AND LOW, PAST A GAP YOU'LL NEED A QUICK ROLL FOR.");
            if (Beat(s, "brassbeetle")) return new Talk("THE BRASS ONE'S STILL! FELT IT STOP THROUGH THE FLOOR.", "GOOD. IT RANG FLAT. ALWAYS DID.");
            if (Beat(s, "mossmother")) return new Talk("THE MOTHER'S QUIET.", "...I SUPPOSE I'LL KEEP RINGING. THE LITTLE ONES STILL SLEEP. SOMEONE HAS TO KEEP THEM WARM NOW.");
            return new Talk(Any("MIND THE MOSS. SHE GROWS IT WARM FOR A REASON.", "BELL'S A BIT SHARP TODAY. OR I'M A BIT FLAT.", "BELOW US, THE HEART BELL. SIX LIGHTS, THEY SAY, BEFORE IT OPENS. I SAY: LOUD."));
        }
        static Talk Mothmaid(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "mothmaid")) return new Talk("Oh! Mind the panes. They're older than the roof.",
                "I'm Pell. I tend the greenhouse. The roof is glass so the plants can see the Moon. They can't. I haven't told them.",
                "There's a bead in the soil at the heart of the gardens. Everything grows toward it instead of up. Some of what grows is hungry.");
            if (Beat(s, "glassmoths")) return new Talk("My sisters came down. In pieces, but they came down.", "...Thank you. I mean it. Mostly. Let me be sad in the potting shed for a while.");
            if (Beat(s, "petalmaw")) return new Talk("The great bloom is quiet. I'll replant. Something gentler. Something with fewer mouths.",
                "My sisters, Lumen and Lacuna, flew up to the high panes to be nearer the light. Their wings went to glass. They won't come down. Something that clings might reach them.");
            return new Talk(Any("Talk softly near the seedlings. They're impressionable.", "Every petal on the big bloom is a mouth. I counted. Then I stopped counting."));
        }
        static Talk Chandler(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "chandler")) return new Talk("Shh. Wax hears everything. Welcome to the Catacombs. I keep the candles.",
                "All of them. Every one. It's a lot of candles. I'm a candle myself, so it's also a bit like being asked to keep a lot of relatives.",
                s.Can("lantern") ? "You have a Glowwick. Good. It won't go out. Not quite. That's the best any light can promise."
                    : "Below here it's unlit. Not a wick. Mother Bobbin in town sells a Glowwick Lantern. Buy it before you go down. Please. I hate lighting candles for the lost.");
            if (s.Holds("cryptKey") && !Beat(s, "ossuaryknight")) return new Talk("That's the Wax Key. The Sealed Ossuary...", "The Knight is still in there, standing guard. Over nothing. Go gently. Or go hard. He won't mind either way.");
            if (Beat(s, "wickwidow")) return new Talk("The Widow's still.", "She loved them, you know. She just didn't know you're allowed to let things go cold.");
            if (!s.Can("lantern")) return new Talk("No lantern yet? Bobbin. Town. 180 Glints. I'll light a candle for you in the meantime. Not that kind. A regular one.");
            return new Talk(Any("Drip, drip. That's me. Don't mind me.", "The deeper candles were lit for someone who never came back. I keep relighting them anyway."));
        }

        // ================================================================= Hushwood, the Pinworks, Brine Cistern, Ashen Kilns
        static Talk Hushling(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "hushling")) return new Talk("shh. shh shh. you roll very loudly.", "the elder is dreaming. if he wakes, we all wake. none of us want to.", "there's an owl. it makes no sound. if the quiet gets quieter... roll.");
            if (Beat(s, "hush")) return new Talk("the owl's gone.", "listen. ...you can hear the mushrooms growing. that's nice. i never knew.");
            if (Beat(s, "sporecap")) return new Talk("he's awake.", "oh. oh, it's so loud, being awake. is it always this loud? how do you bear it?");
            return new Talk(Any("shh.", "the spores make you sleepy. don't breathe. ...no, breathe. just not much.", "the master in the clearing is trying very hard to whisper. it isn't going well."));
        }
        static Talk Tinkerbot(Game g, Npc n)
        {
            var s = g.save;
            if (s.Has("tinker_resting")) return Beat(s, "choir") ? new Talk("THE CHOIR HAS STOPPED SINGING THE SHIFT CHANGE.", "THE SHIFT... IS OVER? UNIT NINE WILL REMAIN RESTING. UNIT NINE HAS GOTTEN QUITE GOOD AT IT.")
                : new Talk("UNIT NINE IS RESTING. AS ORDERED.", "IT IS... PLEASANT. UNIT NINE HAS LOGGED A COMPLAINT THAT IT WAS NOT ORDERED TO DO THIS SOONER.");
            return (First(g, "tinker") ? new Talk("BEEP. UNIT NINE OF THE GUILD. AWAITING ORDERS.",
                "LAST ORDER RECEIVED: \"WAIT HERE.\" DURATION OF WAIT: [NUMBER TOO LARGE TO DISPLAY].",
                "THE GUILD HAS NOT RETURNED. UNIT NINE ASSUMES THEY ARE RUNNING LATE.")
                : new Talk(Beat(s, "gearwright") ? "THE COLOSSUS HAS HALTED. UNIT NINE IS UNSURE WHETHER TO BE SAD. UNIT NINE WILL BE SAD AT LOW PRIORITY." : "STILL AWAITING ORDERS. ANY ORDERS. UNIT NINE IS NOT FUSSY."))
                .Choice("Order: Rest", () => { s.Set("tinker_resting"); s.Write(); n.Next("ORDER ACCEPTED.", "...", "UNIT NINE HAS NEVER RESTED. PROCESSING. PROCESSING. OH. OH, THAT IS NICE."); }).Choice("Leave");
        }
        static Talk Diver(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "diver")) return new Talk("Glub. Sorry. Habit.",
                "Old Brine. Last Pumpkeeper of the Cistern. There were four of us. Then something large swallowed the outflow pipe.",
                "We pump. It's pointless. The bead at the bottom weeps ink faster than we can shift it. We pump.");
            if (Beat(s, "brinematron")) return new Talk("The Matron's gone quiet in her nursery.", "Her little ones will be on their own now. Same as the rest of us. Glub.");
            if (Beat(s, "gullet")) return new Talk("The Gullet's gone?", "...The water's going down. Already. Huh.", "Maybe it wasn't pointless. Maybe we were just waiting for you.");
            if (!s.Can("magnet")) return new Talk("There's a copper culvert below. Runs on lodestone. You don't look magnetic.", "Find something that sticks. Then come back down.");
            if (!s.Holds("cryptKey")) return new Talk("There's a key in the copper reliquary down there. Wax, kept in copper so the candle-folk can't melt it.", "Opens something in the Catacombs. Something sad.");
            return new Talk(Any("Glub.", "Don't drink the ink. It's drowned light. It tastes of nights."));
        }
        static Talk Glassmonk(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "cullet")) return new Talk("Peace, small one. You stand in the Chapel of the Blown Flame.",
                "We teach that glass is light that agreed to stay. Master Vitrius taught it best of all.",
                "He made a thousand beads, and not one of them shone. So he opened his own chest and set the true one inside. He has not been gentle since.");
            if (Beat(s, "cindertwins")) return new Talk("The twin furnaces are cold. Ash and Ember.", "They were his first apprentices. He let them burn too hot, and never told them to stop. Perhaps now they can rest.");
            if (Beat(s, "vitrius")) return new Talk("Then he has let it go.", "I will keep the kilns lit. Not for light. For warmth, which is a humbler thing, and enough.");
            return new Talk(Any("Cool slowly. Glass cooled in haste shatters years later, for no reason anyone can see.", "The Master is in the Great Kiln. Do not touch him with bare shell."));
        }

        // ================================================================= Mirrored Deep, Bellfry Heights, Silken Archive
        /// Two heads, taking turns: L or R in front of each line says whose it is.
        static Talk Heads(Npc n, params string[] p)
        {
            Talk t = null; for (int i = p.Length - 1; i >= 0; i--) { var then = t; t = new Talk(p[i].Substring(2)) { who = p[i][0] == 'L' ? "The Twinseer (left)" : "The Twinseer (right)" }; if (then != null) t.Then(() => n.Next(then)); } return t;
        }
        static Talk Twinseer(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "twinseer")) return Heads(n, "L:We see two of everything. One of them is true.", "R:That one.", "L:No. That one.",
                "R:Somewhere in the Deep you will meet yourself. You will need a second leap to reach that room. Do not be kind to it.", "L:Or be kind to it. We disagree.");
            if (Beat(s, "reflection")) return Heads(n, "L:You met yourself.", "R:And won. Or lost.", "L:Same thing, here.");
            if (Beat(s, "prismwarden")) return Heads(n, "L:The Warden is broken. All the little lights are one light again.", "R:Or a million again. We disagree.");
            return Heads(n, Any("L:The Warden broke the bead's light so everyone could have some.", "R:Now nobody has enough.", "L:Comet through the crystal. Everything here breaks, if you are fast enough."));
        }
        static Talk Ringer(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "wren")) return new Talk("Wind's up. Hold onto something. ...You can't hold onto anything, can you. Ha. Hold onto your nerve, then.",
                "I'm Wren. I climb the towers and tie down loose bells before the gale takes them.",
                "The Great Bell up top hasn't rung in an age. Cracked. Still has a Great Bead in him for a clapper, they say.",
                "Ringer's rule: never ring seven. Seven is for when she answers.");
            if (Beat(s, "galeharrow")) return new Talk("The wind's... stopped?", "I've never heard the towers this quiet. I don't like it. I love it. I don't know.");
            if (Beat(s, "carillon")) return new Talk("Did you hear him? He rang once more as he fell.", "That was seven.");
            return new Talk(Any("West of the summit there's a nest where the wind lives. You'd need to be very small to get near it.", "Mind the updrafts. Mind the downdrafts. Mind the sideways drafts. It's all drafts up here."));
        }
        static Talk Librarian(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "librarian")) return new Talk("Shhh.", "...Welcome to the Silken Archive. All histories are woven here. All of them. Including some that haven't happened.",
                "I am the Librarian. I have eaten so many books that I am mostly footnotes.",
                "The Archivist writes every ending. I worry he has written mine. I have eaten nine shelves looking for it.");
            if (Beat(s, "inkwraith")) return new Talk("The blot is gone from the Blotted Room.", "It was a spilled history, you know. Something nobody wanted written down. It got angry about being erased.");
            if (Beat(s, "quill")) return new Talk("He left a note on the lectern.", "\"Ending: not yet decided.\" I've never known him to leave anything undecided. I've been staring at it for hours. It's delicious.");
            return new Talk(Any("The Unlent Shelf holds a catalog card about the very first bead. Shelfmark zero. Don't eat it. I did, once. It tasted of gold.",
                "Shhh. Not you. The books. They gossip.", "Return all books. Even the ones you never borrowed. Especially those."));
        }

        // ================================================================= Rotgut Warrens, Frostlit Reliquary, the Loom Below
        static Talk Vesp(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "vesp")) return new Talk("Don't. Don't call them. ...You're not a wasp. Good. Good.",
                "I'm Vesp. I was a blade of the Stinger Court. They told me to sting, and I wouldn't. So now I'm a deserter, and the Court judges deserters.",
                "The Broodmother swallowed a Great Bead so no one could steal it. She glows. The whole hive sleeps curled around her, warm and starving.");
            if (Beat(s, "stingercourt")) return new Talk("The Court is gone?", "I don't have to hide.", "...I don't know how not to hide. I'll learn. Will you visit? No. You're busy. I'll learn anyway.");
            if (Beat(s, "gnash")) return new Talk("The light's out of her. The brood is waking up hungry and confused.", "But their own. Hungry and their own. That's something.", "The Court is still behind its seal, though. It would take something that bursts every way at once.");
            return new Talk(Any("Shh. Wings. ...No. Just the wind. There isn't any wind. Shh.", "I'd rather be judged than be a blade. I wrote that on the Court's door. It seemed braver at the time."));
        }
        static Talk Pilgrim(Game g, Npc n)
        {
            var s = g.save;
            if (Beat(s, "rimehorn")) return new Talk("Oh. ...Oh. It's thawing. I can feel my feet.",
                "I carried a little warmth all the way up here, for the relics, so they wouldn't be lonely.",
                "I think I'll keep it. I think I'll carry it the rest of the way. Not up. Just... home.",
                "Thank you, small one. Whatever you did, it was warm.").Then(() => { s.Set("pilgrim_gone"); s.Write(); });
            if (First(g, "pilgrim")) return new Talk("I... am... resting.", "I carried... a little warmth... all the way... up.", "For the relics. So they... would not... be lonely.",
                "I will go on... in a moment. The Stag... keeps the cold. Until he is still... no one... goes on.");
            return new Talk("...resting...", "...in a moment...");
        }
        static Talk WeaverEcho(Game g, Npc n)
        {
            var s = g.save;
            if (Beat(s, "weaver")) return new Talk(Plus(s.Holds("voidThread"), new[] { "She is resting. Her hands do not know how to rest. They are learning.", "She said to you: finish it. She meant: I am sorry. She also meant: finish it." },
                "And you carry the thread that is not there. ...She would never have thought of that. I am glad someone did."));
            if (First(g, "weaverecho")) return new Talk("Little one. You came all the way down.",
                "I am not her. I am a thread that broke off her a long time ago, and kept working.",
                "She will not give you the key gently. She cannot. She has been holding on for so long that her hands have forgotten every other shape.",
                "You are the last one she made. She loved you most. That will not make her kinder. It may make her harder.");
            return new Talk(Any("Every thread in every kingdom runs back to this loom. She has been weaving a new strand. Longer. Stronger. No clasp.", "A hollow can learn to want. She did not know that. Now she does."));
        }

        // ================================================================= the Moon's Cradle, Dustmote Dunes, the Hall of Echoes
        static Talk Moonchild(Game g, Npc n)
        {
            var s = g.save;
            if (s.endings.Has("B")) return new Talk("She's rising on her own now. No string. No clasp.", "She's smaller. She's brighter. She keeps looking down at all of you and laughing.");
            if (s.endings.Has("A")) return new Talk("You came back. Or something that remembers being you came back.", "She's whole. She says thank you. She says she can feel you, at the back of her neck, where she can't see.");
            if (First(g, "moonchild")) return new Talk(Plus(!s.Holds("voidThread"), new[] { "You came.",
                "I'm what she kept. The last little light that she wouldn't let run off.",
                "I know what you are. You sat at the back of her neck where she could never see you. The clasp. The only bead that touched both ends.",
                "Everyone says the strand snapped. It didn't. You opened.",
                "If you close again, she'll be whole. And you'll be the thing that holds. Forever." },
                "Unless... below the Loom there's a place where things come undone. Something there keeps a thread that isn't there."));
            if (s.Holds("voidThread")) return new Talk("That thread. It isn't there.", "With that, you could cut what holds her. Not her. What holds her.");
            return new Talk("She's just through there. She's cold. She won't mean to hurt you.", "She will, though.");
        }
        static Talk Motley(Game g, Npc n)
        {
            var s = g.save;
            if (First(g, "motley")) return new Talk("BEHOLD! Motley, Jester to His Fluffiness the Lint King! Formerly one of two jesters. Don't ask.",
                "Why did the dust bunny cross the floorboards? ...Because it was swept off its feet! Thank you. I'm here all age.",
                "The other jester? Got too near the Glint Hoarder's vault. He's in the hoard now. Filed under \"shiny\".");
            if (Beat(s, "lintking")) return new Talk("You toppled the King?!", "...Oh, thank goodness. Do you know how hard it is to be funny for a pile of lint? He never laughed. He just shed.");
            if (Beat(s, "hoarder")) return new Talk("You cracked the Hoard! Did you see a jester in there? Bells on his hat? Awful puns?", "...No? Well. He always did hate being found.");
            return new Talk(Any("What do you call a bead with no thread? Loose! What do you call a bead with no friends? ...Also loose. It's a sad joke. They can't all be winners.",
                "The King says the Moon is a button. I say nothing. I'm paid in crumbs.",
                "Knock knock. Who's there? Lint. Lint who? Lint me a Glint? No? Worth a try."));
        }
        static Talk Echokeeper(Game g, Npc n)
        {
            var s = g.save; int done = s.flags.CountOf("pantheon_");
            if (s.endings.Has("C")) return new Talk("The First has been answered.", "The Hall is quiet. For the first time since before the Moon, it is not waiting for anything.");
            if (First(g, "echokeeper")) return new Talk("You rang the bell. ...They answered.",
                "This is the Hall of Echoes. Everything you have beaten is kept here, in gold. Touch a statue, and it will answer you again. Harder.",
                "Beyond the colonnade are four Pantheons. Four rites. Each asks you to answer many echoes, one after another, without rest.",
                "And there is one who was never asked. Answer all four rites, and the First will ask to be answered.");
            if (done >= 4) return new Talk("All four rites. The Sanctum is open.", "Go gently. It has been alone longer than anything.");
            return new Talk($"{done} of four rites answered.", Any("Echoes hit harder than memories. That is the point of them.", "Speak softly. Everything you ever beat is listening."));
        }
    }
}
