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
            if (!s.Holds("moonKey") && !g.ents.Exists(e => e is Npc n && !n.dead && (n.id == "threadwisp" || n.id == "wisp"))) for (int v = Visits.Length - 1; v >= 0; v--) if (Visits[v].Item2(s)) { if (s.Has(Visits[v].Item1)) break; if (g.FoeNear(g.bead.cx, g.bead.cy, 260)) return; for (int k = 0; k <= v; k++) s.Set(Visits[k].Item1); g.scene.Play(Visit(g, Visits[v].Item3)); return; }
            if (s.Has("boss_weaver") && !s.Has("sc_truth")) { s.Set("sc_truth"); g.scene.Play(Truth(g), () => g.Tale("truth", TruthPages, () => { })); return; }
            int at = Quest.At(s); if (s.flags["aim"] != at + 1) { s.Set("aim", at + 1); g.hud.Aim(Quest.Now(s), 8); if (at > 0) g.snd.Play("secret", .5f, .8f); }
        }

        // ================================================================= the Fray
        static IEnumerator Wake(Game g)
        {
            var c = g.scene; var b = g.bead; var room = g.room; Npc wisp = null; foreach (var e in g.ents) if (e is Npc n && n.id == "wisp") wisp = n; var stay = wisp != null ? new Vector2(wisp.cx, wisp.cy) : default; if (wisp != null) { wisp.b.x += 520; wisp.b.y -= 250; wisp.Jumped(); }
            b.asleep = true; float fx = b.m.b.x; b.Place(fx, 100); b.m.grounded = false; g.snd.Music(null); g.cam.Snap(new Vector2(b.cx, room.PxH - 200), room); g.cam.focus = new Vector2(b.cx + 40, room.PxH - 190); g.cam.focusZoom = .82f; yield return .1f; for (float t = 0; t < 3 && !b.m.grounded && !c.Skipping; t += c.dt) yield return null; if (c.Skipping) { b.Place(fx, 13 * 32 + 8); b.m.grounded = true; }
            g.cam.AddTrauma(.4f); g.snd.Play("land", 1.6f, .8f); g.fx.Dust(b.cx, b.m.b.y + 24, 14, g.look.dust, 190); g.fx.Bits(b.cx, b.cy, 10, Palette.Red, 240); b.asleep = true; yield return 2f; g.snd.Music(room.music);
            if (wisp != null) { yield return c.Move(wisp, b.cx + 96, b.cy - 74, 2.6f); wisp.Jumped(); } yield return .4f; yield return c.Say(Wisp, "Red coat. Very small. Oh, please be the right one."); yield return c.Say(Wisp, "Hello? Are you in there?"); b.asleep = false; b.Impulse(1.25f, .8f); g.snd.Play("beadling", .8f); yield return .9f;
            yield return c.Say(Wisp, "You are! Do you remember anything? The Moon? The necklace?"); yield return c.Say(Wisp, "No. All right. That's... no, that's fine. I'll think of something."); yield return c.Say(Wisp, "That's your string, look. It goes all the way down there. Start with that."); if (wisp != null) yield return c.Move(wisp, stay.x, stay.y, 1.5f); yield return c.Home(.7f);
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
            var c = g.scene; var b = g.bead; yield return .4f; g.snd.Play("lever", .8f, .6f); yield return c.Look(b.cx + 160, b.cy - 90, 1.1f, 1.6f); yield return c.Say(null, "Somebody's weaving, on the other side of that door."); Puppet w = null; yield return Come(g, q => w = q); yield return c.Say(Wisp, "Wait. Before you go in. I've got to tell you something."); yield return c.Say(Wisp, "I'm not a thread. I'm the last bit of light the Moon had to spare. She sent me down to find you."); yield return c.Say(Wisp, "I was meant to bring you straight back up. But you didn't remember anything, and I didn't want to be the one to say."); yield return c.Say(Wisp, "She'll say. She was always going to. I'll see you at the top, all right?"); yield return Leave(g, w); yield return c.Home(.9f);
        }
        static IEnumerator Truth(Game g) { var c = g.scene; var b = g.bead; g.snd.Music(null); yield return .5f; yield return c.Look(b.cx, b.cy - 30, .78f, 1.6f); yield return c.Say(null, "The Weaver puts her shuttle down. She's holding two ends of red string."); yield return .3f; }
        static readonly string[] TruthPages =
        {
            "\u201CI told everyone it was my scissors. It was easier.\u201D",
            "\u201CThe necklace did up at the back. It needed something to hold the two ends together, so I made one more bead, and I wound it a coat.\u201D",
            "\u201CThat's you, love. You're the clasp. She never even knew you were there.\u201D",
            "\u201CIt was too heavy for her. All that glass. She couldn't lift her head. And she never complained, except once, in the middle of the night, when she thought nobody was listening.\u201D",
            "\u201CBut you were right there at the back of her neck. You heard her.\u201D",
            "\u201CSo you let go.\u201D",
            "\u201CThe beads came off, but the string didn't. I sent the scissors up to cut it, and they couldn't. They've gone for anything red ever since. I'm sorry about that.\u201D",
            "\u201CIt's still round her neck. It's got a taste for light. That's what's putting her out, you know. The string. It was never the leaking.\u201D",
            "\u201CI thought I'd make a new one, with no clasp in it. Then nobody could let go.\u201D",
            "\u201CYou can go up there and close it again. She'd be safe. She'd never lift her head, and you'd never come down.\u201D",
            "\u201COr there's a door under this room, and a thing behind it that cuts string. I don't know what she'd be without it. I've always been too frightened to find out.\u201D",
            "\u201CTake the key. You choose. You made a better job of it than I did, last time.\u201D",
        };

        // ---- the friend who keeps turning up
        static IEnumerator Come(Game g, Action<Puppet> got)
        {
            var c = g.scene; var b = g.bead; int d = b.m.facing >= 0 ? 1 : -1; var p = (Puppet)g.Add(new Puppet(g, "npc/wisp", b.cx + d * 560, b.cy - 260, Art.Actor + 4)); p.Glow(150); p.face = -d; p.also = dt => p.rig.root.localPosition = new Vector3(Mathf.Sin(p.age * .8f) * .12f, Mathf.Sin(p.age * 1.7f) * .12f, 0); got(p);
            yield return c.Look(b.cx + d * 40, b.cy - 40, .84f, .9f); g.snd.Play("beadling", .6f, 1.2f); yield return c.Move(p, b.cx + d * 100, b.cy - 40, 1.5f); yield return .2f;
        }
        static IEnumerator Leave(Game g, Puppet p) { var c = g.scene; if (p == null) yield break; float d = p.face; p.face = -p.face; yield return c.Move(p, p.cx - d * 620, p.cy - 330, 1.2f, k => k * k); p.dead = true; }
        static IEnumerator Visit(Game g, string[] lines) { var c = g.scene; Puppet p = null; yield return Come(g, q => p = q); foreach (var l in lines) yield return c.Say(Wisp, l); yield return Leave(g, p); yield return c.Home(.6f); }
        static readonly (string, Func<Save, bool>, string[])[] Visits =
        {
            ("sc_v1", s => s.Has("boss_mossmother"), new[] { "Told you I'd catch you up.", "That poor thing. It got hold of something warm once, and it couldn't put it down again.", "There's a lot of that about. You'll see." }),
            ("sc_v2", s => s.Has("boss_sporecap"), new[] { "Straight down, it said. Like somebody opened a hand.", "So it wasn't scissors, then.", "...I've just remembered I've got to be somewhere." }),
            ("sc_v3", s => s.greatBeads >= 2, new[] { "Can I ask you something?", "If somebody had done it by accident. Broken it, I mean. Would you want them to know?", "It's all right. You haven't really got the face for it. Forget I asked." }),
            ("sc_v4", s => s.greatBeads >= 5, new[] { "Five! She'll be so... I mean, somebody will be. Pleased.", "She sleeps nearly all the time now. The Moon. I expect. I'm guessing.", "You've got time. But don't stop for a sandwich." }),
        };

        // ---- the Moon, calling
        static IEnumerator Faint(Game g) { var c = g.scene; var b = g.bead; g.snd.Play("bell", .6f, .7f); g.fx.Ring(b.cx, b.cy, 20, 260, 1.6f, Palette.Moon); yield return c.Look(b.cx, b.cy - 40, .8f, 1.5f); b.asleep = true; yield return .8f; }
        static readonly (int, string[])[] Calls =
        {
            (1, new[] { "A voice, from a long way up.", "\u201COne of them's gone warm again. I can feel it from here.\u201D", "\u201CThank you, whoever you are. I'd come down and say it properly, but there's something tight round my neck, and I can't see what.\u201D" }),
            (3, new[] { "\u201CThat's three. I'd forgotten what warm was like.\u201D", "\u201CThey all say somebody did this to me. I don't remember anybody. I remember saying something out loud, in the night, and then everything went light.\u201D", "\u201CI wish I knew what I'd said.\u201D" }),
            (6, new[] { "\u201CThat's all six. You must be worn out.\u201D", "\u201CThere was one more, you know. At the back. I never saw it. I used to feel it holding on.\u201D", "\u201CI think I remember what I said, now. I said, I wish I could put this down.\u201D" }),
        };

        // ================================================================= taking what a keeper leaves
        public static IEnumerator Take(Game g, Relic r, Vector2 at)
        {
            var c = g.scene; var b = g.bead; g.snd.Music(null); g.snd.Play("cometCharge"); yield return c.Look(at.x, at.y - 20, .68f, .9f); yield return .8f; g.snd.Play("mend", 1.2f, .8f); g.fx.Ring(at.x, at.y, 90, 8, .5f, Palette.Red); yield return .45f;
        }
        /// What each of them remembers of the night the beads came down.
        public static readonly Dictionary<string, string[]> Memories = new Dictionary<string, string[]>
        {
            ["gnarlknot"] = new[] { "It used to be one of the knots in the Moon's necklace. Holding on was all it was for.", "When everything came down, it grabbed the first bit of red string it could see. That was yours." },
            ["mossmother"] = new[] { "A silver hem went by above the trees, and then it was dark, and something warm fell on it.", "So it shut. It was only a seed. Nobody ever told it." },
            ["petalmaw"] = new[] { "The greenhouse used to fill up with moonlight, right to the roof.", "When it started to run low, the big flower ate what was left, so that there'd still be some." },
            ["wickwidow"] = new[] { "She lit one candle for every bead that fell.", "She asked everyone who came through if any of them had lived. They all said they'd find out. You're the first one to come back." },
            ["sporecap"] = new[] { "The Elder was awake that night, so the Elder saw it.", "\u201CWhen a thing breaks, it goes everywhere,\u201D it told the moss. \u201CThese came straight down. It was more like somebody had opened a hand.\u201D" },
            ["gearwright"] = new[] { "The Weaver built it to sew the necklace back together. That's the needle she gave it.", "She stood and looked at it for an hour. Then she took the thread home with her, and it's been sewing nothing ever since." },
            ["gullet"] = new[] { "A light went past it, into the deep water, and somebody up above cried out.", "It thought it was in trouble. So it took the light, and drank the sea, and hid." },
            ["vitrius"] = new[] { "He's blown a thousand beads to match the one he found. They all come out cold.", "And he keeps telling people about the scissors. The Weaver had sent them to him to be sharpened. They were on his bench the whole of that night, right next to him.", "Nobody believes him." },
            ["prismwarden"] = new[] { "It was the only one who bothered to go and look at the string.", "It isn't cut. It isn't torn, either. There's a little gold loop on each end, and both the loops are open." },
            ["carillon"] = new[] { "On quiet nights he could hear the Moon breathing, all that way up. It sounded like hard work.", "He was listening the night it happened, and nothing snapped. She said something under her breath. Then a very small voice, right behind her, said \u201Csorry.\u201D" },
            ["quill"] = new[] { "The Archivist wrote down exactly what happened, and then locked it in a drawer.", "\u201CIt did up at the back. There was a clasp. It was very small, and it was red, and I expect it will come in here one day and ask me who did it.\u201D" },
            ["gnash"] = new[] { "She counted the beads down, the way she counts her own. The last one was late.", "It was small, and slow, and it didn't shine at all, and it was trailing an awful lot of red string." },
            ["brinematron"] = new[] { "Things came down on the water and she gathered them up. Ribbon, feathers, a glove.", "Nobody asked for any of it back. She kept it soft for them anyway." },
            ["reflection"] = new[] { "It went everywhere Bead went, a little behind.", "Then one day it got there first, and waited, and thought about that." },
            ["galeharrow"] = new[] { "It hit every wall in the Heights, trying to follow her down.", "After a while it stopped minding the walls. It only minded stopping." },
            ["sentinel"] = new[] { "It was told to stand until the next one came.", "One loop through another, and another through that. It counted them. It never got to the end." },
            ["hoarder"] = new[] { "There was a purse, and somebody pulled the string.", "It has been trying to do that to the whole world ever since." },
            ["rimehorn"] = new[] { "The stag never wanted the bead. It lay down on the two ends of the string, so that nobody could pull them any further apart.", "There's a gap between the loops. It's about as wide as you are." },
        };
        /// A few words as each one rises. Name first, or nothing for the tale's own voice.
        public static readonly Dictionary<string, (string, string)> Words = new Dictionary<string, (string, string)>
        {
            ["gnarlknot"] = (null, "It's got your string. Asking won't help."), ["mossmother"] = (null, "It keeps whatever falls on it."), ["brassbeetle"] = (null, "Somebody wound it up once, to see what would happen."), ["petalmaw"] = (null, "It's eaten all the light in here, and it's still hungry."), ["glassmoths"] = ("Lumen & Lacuna", "We take turns. You won't know whose."),
            ["wickwidow"] = ("Wickwidow", "Another one. Hold still, dear. I'll light you a candle."), ["ossuaryknight"] = ("Ossuary Knight", "I've counted the dead twice. You're not on the list."), ["sporecap"] = ("Sporecap Elder", "Shhh. I could hear you rolling from the gate."), ["hush"] = (null, "You won't hear it."), ["gearwright"] = (null, "A hundred years on the same seam, and nobody ever gave it any thread."),
            ["choir"] = ("The Tin Choir", "From the top, everyone. You at the back, come in when you're hit."), ["gullet"] = (null, "The water stops. Then it starts coming toward you."), ["brinematron"] = ("Brine Matron", "The tide brings me all sorts. I keep the ones that wriggle."), ["vitrius"] = ("Vitrius", "Wrong, wrong, cold, wrong... and you. You're red. Get in the fire."), ["cindertwins"] = ("Ash & Ember", "She's fire. He's ash. He goes second."),
            ["prismwarden"] = ("Prism Warden", "Stand in the light, please. I'd like to see what you're made of."), ["reflection"] = (null, "Bead rolls left. So does Bead."), ["carillon"] = (null, "Nobody's rung him in years."), ["galeharrow"] = (null, "That isn't wind."), ["quill"] = ("Archivist Quill", "Ah. Page nine hundred and four. You're early."),
            ["inkwraith"] = (null, "Someone crossed out a name so hard that it got up."), ["gnash"] = ("Broodmother Gnash", "Mine. Mine. All of it. What are you? Also mine."), ["stingercourt"] = ("The Stinger Court", "Kneel, or be stood on."), ["rimehorn"] = (null, "The ice creaks. It was only asleep."), ["sentinel"] = ("Frostbound Sentinel", "One ember left, and you've let the draught in."),
            ["weaver"] = ("The Weaver", "I'll have those six, please. Oh. Oh, I know that coat."), ["selene"] = ("Selene", "There you are. Oh, you're so small."), ["hollowthread"] = (null, "That isn't her. That's what was wrapped round her."), ["unraveller"] = (null, "Everything comes undone. I just help it along."), ["lintking"] = ("The Lint King", "Who dares track a floor into my dust?"),
            ["hoarder"] = ("Glint Hoarder", "I've counted it all, and I'm one short. Is it you?"), ["rollmasters"] = ("The Rollmasters", "Lesson's over. Show us."), ["firstbead"] = (null, "This is the one she made first."),
        };
    }
}
