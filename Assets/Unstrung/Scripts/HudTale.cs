using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// The parts of the interface that belong to the story: bars, captions, a boss's words, and the card for a new power.
    public partial class Hud
    {
        VisualElement barT, barB, cap, power, aim; Label capN, capT, aimT, aimL; float capA, capTo, bars, powerT, lineT, aimA; Action powerDone; public bool Card => power != null;
        void Stage()
        {
            barT = E(root, "bar bar-top"); barB = E(root, "bar bar-low"); cap = E(root, "cap"); capN = L(cap, "cap-name sc shadow"); capT = L(cap, "cap-text shadow"); aim = E(play, "aim"); L(aim, "aim-head sc shadow", "Now"); aimT = L(aim, "aim-title sc shadow"); aimL = L(aim, "aim-line shadow"); aim.style.opacity = 0; cap.style.opacity = 0; barT.PlaceBehind(title); barB.PlaceBehind(title); cap.PlaceBehind(title);
        }
        public void Bars(float k) { if (barT == null) return; bars = k; float h = 104 * k; barT.style.height = h; barB.style.height = h; Show(barT, k > .001f); Show(barB, k > .001f); vitals.style.opacity = purse.style.opacity = 1 - k; coach.style.visibility = hint.style.visibility = k > .01f ? Visibility.Hidden : Visibility.Visible; }
        public void Caption(string who, string words) { if (cap == null) return; if (words == null) { capTo = 0; lineT = 0; return; } capN.text = who ?? ""; Show(capN, !string.IsNullOrEmpty(who)); capT.text = Keys(words); cap.EnableInClassList("cap-tale", string.IsNullOrEmpty(who)); capTo = 1; capA = 0; lineT = 0; cap.style.bottom = 116; }
        /// A line spoken over whatever else is going on. It clears itself.
        public void Line(string who, string words, float sec) { Caption(who, words); lineT = sec; cap.style.bottom = 214; }
        /// What Bead is after now, said once in the corner.
        public void Aim(Aim a, float sec = 7) { aimT.text = a.title; aimL.text = a.line; aimA = sec; }

        static readonly Dictionary<string, string[]> How = new Dictionary<string, string[]> { ["dash"] = new[] { "{dash}", "on the ground or once in the air" }, ["sap"] = new[] { "{jump}", "while clinging to a wall" }, ["dashUp"] = new[] { "{dash}", "past a small foe, and leave the line behind" }, ["shard"] = new[] { "{focus}", "tap to throw" }, ["glide"] = new[] { "{jump}", "hold while falling" }, ["magnet"] = new[] { "{move}", "along copper, any way up" }, ["shell"] = new[] { "{down}", "into ink and acid" }, ["pound"] = new[] { "{power}", "in the air" }, ["comet"] = new[] { "{down} {dash}", "hold, then let go" }, ["dbljump"] = new[] { "{jump}", "again in the air" }, ["shrink"] = new[] { "{power}", "on the ground" }, ["hook"] = new[] { "{power}", "near a hook" }, ["unravel"] = new[] { "{down} {focus}", "tap" }, ["howl"] = new[] { "{up} {focus}", "tap" }, ["shardUp"] = new[] { "{focus}", "tap to throw" }, ["glideUp"] = new[] { "{jump}", "hold while falling, then let go" }, ["stitchUp"] = new[] { "{stitch}", "a third time, to go back out" }, ["dbljumpUp"] = new[] { "{jump}", "twice more in the air" }, ["cometUp"] = new[] { "{down} {dash}", "aim it at a wall" }, ["howlUp"] = new[] { "{up} {focus}", "tap, and let it fall on them" }, ["stitch"] = new[] { "{stitch}", "once to leave the needle, again to be reeled back" } };
        /// The whole page given over to something Bead has just earned.
        public void Power(string id, Action done)
        {
            power = E(root, "fill scrim center power"); power.PlaceBehind(black); L(power, "power-over sc", "Something remembered"); var ring = Pic(power, "power-ring", "ui/slotfull"); Pic(ring, "power-pic", Items.Icon(J.Parse("{\"item\":\"ability\",\"id\":\"" + id + "\"}"))); L(power, "power-name sc shadow", Items.AbilityName(id)); Pic(power, "flourish", "ui/flourish"); L(power, "power-text shadow", Items.AbilityDesc(id)); if (How.TryGetValue(id, out var h)) { var row = E(power, "tag power-how"); Rich(row, h[0].Replace("} {", "}+{") + " " + h[1]); } var go = L(power, "power-go", Keys("{jump}")); go.style.opacity = 0; powerT = 0; powerDone = done; GameInput.Eat(); g.snd.Play("abilityGet");
        }
        void Acts(float dt)
        {
            if (cap == null) return; if (lineT > 0 && (lineT -= dt) <= 0) capTo = 0; capA = Mathf.MoveTowards(capA, capTo, dt * 4); cap.style.opacity = capA; Show(cap, capA > .01f); if (menu == null && !Speaking) aimA -= dt; aim.style.opacity = Mathf.Clamp01(Mathf.Min(aimA, 1)) * (1 - bars) * (Speaking ? 0 : 1);
            if (power == null) return; powerT += dt; power.style.opacity = Mathf.Clamp01(powerT * 2); float k = 1 + .5f * Mathf.Exp(-powerT * 5) * Mathf.Cos(powerT * 9); var ring = power[1]; ring.style.scale = new Scale(Vector3.one * k); ring.style.rotate = new Rotate(Angle.Degrees(Mathf.Sin(powerT * 1.3f) * 4)); power[power.childCount - 1].style.opacity = Mathf.Clamp01(powerT - 1.1f);
            if (powerT > 1 && (GameInput.Take(GameInput.B.Confirm) | GameInput.Take(GameInput.B.Attack))) { power.RemoveFromHierarchy(); power = null; GameInput.Eat(); g.snd.Play("confirm"); var d = powerDone; powerDone = null; d?.Invoke(); } else GameInput.Take(GameInput.B.Pause);
        }
        void Strike() { power?.RemoveFromHierarchy(); power = null; powerDone = null; aimA = 0; capTo = capA = 0; }

        /// The Tale: what has happened, and what to do about it.
        void TalePage(VisualElement body)
        {
            var left = E(body, "page-tale"); L(left, "page-head sc", "The tale so far"); var told = new List<string>(Quest.Told(g.save)); var clues = new List<string>(Quest.Clues(g.save)); bool known = g.save.Has("sc_truth"); if (known) clues.Clear();
            for (int i = Mathf.Max(0, told.Count - (clues.Count > 4 ? 2 : clues.Count > 0 ? 3 : 6)); i < told.Count; i++) L(left, "script tale-line", told[i]); if (told.Count == 0) L(left, "script tale-line", "A small bead woke up at the bottom of everything, and began to roll.");
            if (clues.Count > 0) { L(left, "page-head sc clue-head", "Who broke the necklace?"); foreach (var c in clues) L(left, "script clue-line", c); }
            var right = E(body, "page-aim"); var a = Quest.Now(g.save); L(right, "page-head sc", "Now"); Pic(right, "aim-mark", "map/goal"); L(right, "info-name sc", a.title); Pic(right, "flourish", "ui/flourish"); L(right, "info-desc", a.line); L(right, "info-gold", Keys("\n{map} shows the way.")); Wire(Close, new List<Item>());
        }
    }
}
