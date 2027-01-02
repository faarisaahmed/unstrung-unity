using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// The page where every move can be put on another key or button.
    public partial class Hud
    {
        static readonly string[] DeedNames = { "Roll left", "Roll right", "Look up, use, talk", "Tuck in, look down", "Jump", "Bonk", "Unroll", "Tap for power, hold to Buff", "Pound, hook, shrink", "Backstitch", "Bag", "Map" };
        VisualElement asking; Label askNote; int askAt; float askT; Action askBack;
        void Controls(Action ret, int at = 0, string note = null)
        {
            asking = null; Show(title, false); var p = Panel("controls", "Controls", "panel bind-panel"); var items = new List<Item>(); var head = E(p, "bind-row"); L(head, "bind-name"); L(head, "bind-col sc", "Keyboard"); L(head, "bind-col sc", "Controller");
            for (int i = 0; i < GameInput.Deeds.Length; i++)
            {
                var b = GameInput.Deeds[i]; var row = E(p, "bind-row"); L(row, "bind-name", DeedNames[i]); for (int k = 0; k < 2; k++) { int n = items.Count; bool pad = k == 1; var c = E(row, "bind-cell"); foreach (var w in GameInput.On(b, pad)) L(E(c, "key"), "key-text", w); items.Add(new Item { el = c, act = () => Ask(c, n, pad, ret) }); }
            }
            askNote = L(p, "foot bind-note", note ?? Keys("Pick one, then press what you want it to be.     {pause} always pauses.")); var feet = E(p, "bind-feet"); var r = L(feet, "item"); items.Add(new Item { el = r, label = r, text = () => "Put them all back", act = () => { GameInput.Forget(); Controls(ret, GameInput.Deeds.Length * 2, "Everything is where it was to begin with."); } }); var q = L(feet, "item"); items.Add(new Item { el = q, label = q, text = () => "Done", act = ret });
            Wire(ret, items, at, 2); stale = () => Controls(ret, sel, note);
        }
        void Ask(VisualElement cell, int at, bool pad, Action ret)
        {
            if (pad && !GameInput.Plugged) { g.snd.Play("deny"); askNote.text = "No controller found. Plug one in or pair it first."; return; }
            asking = cell; askAt = at; askT = 0; askBack = ret; cell.Clear(); L(cell, "bind-ask", pad ? "Press a button" : "Press a key"); askNote.text = pad ? Keys("{pause} leaves it as it was.") : "Esc leaves it as it was."; GameInput.Listen(); GameInput.Eat();
        }
        void Hear(float dt)
        {
            askT += dt; bool pad = askAt % 2 == 1; int got = GameInput.Heard(pad); GameInput.Eat(); if (got == 0 && askT > 8) got = -1; if (got == 0) return; string note = null; var b = GameInput.Deeds[askAt / 2];
            if (got > 0) { g.snd.Play("confirm"); var gave = GameInput.Bind(b, pad, got); if (gave is GameInput.B o) note = $"That was \"{DeedNames[Array.IndexOf(GameInput.Deeds, o)]}\", which is now on {string.Join(" and ", GameInput.On(o, pad))}."; } else g.snd.Play("menuClose");
            Controls(askBack, askAt, note);
        }
    }
}
