using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unstrung
{
    /// Every bit of interface. This file: vitals on a red thread, banners, dialogue, the boss's thread.
    /// HudMenus.cs has the title, pause, shop and ferry; HudBook.cs the bag and the map.
    public partial class Hud
    {
        readonly Game g; readonly VisualElement strand, strandPic, strandEnd; float strandShown = 1; readonly VisualElement root, play, vitals, ribbon, ribbonEnd, bobbin, wound, woundPic, purse, hintRow, bossWound, bossLag, bossEnd, area, banner, bannerPic, hint, prompt, boss, bossBar, say, sayFace, sayChoices, title, over, black, white, sign, coach; readonly VisualElement[] pins; readonly Label glints, gain, areaT, areaS, bannerT, bannerS, toast, bossN, sayN, sayT, sayM, signT, coachT;
        float woundAt, endA, endV, areaA, areaLen = 3.2f, bannerA, toastA, hintA, bossShow, hpLag = 1, spinShown, glintShown, coatPulse, coatDir, flashA, flashRate = 1, signA; Boss bossE; Ent promptE; string promptWord; bool hold;

        static VisualElement E(VisualElement p, string cls) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; foreach (var c in cls.Split(' ')) e.AddToClassList(c); p.Add(e); return e; }
        static Label L(VisualElement p, string cls, string text = "") { var e = new Label(text) { pickingMode = PickingMode.Ignore }; foreach (var c in cls.Split(' ')) if (c != "") e.AddToClassList(c); p.Add(e); return e; }
        static VisualElement Pic(VisualElement p, string cls, string art) { var e = E(p, cls); if (art != null) e.style.backgroundImage = Art.Tex(art); return e; }
        /// Fills a row with words and little key caps: "Press {jump} to hop".
        static void Rich(VisualElement row, string s)
        {
            row.Clear(); int i = 0; void Words(string t) { if (t.Trim() != "") L(row, "tag-text", t.Trim()); } while (i < s.Length) { int a = s.IndexOf('{', i), b = a < 0 ? -1 : s.IndexOf('}', a); if (b < 0) { Words(s.Substring(i)); break; } Words(s.Substring(i, a - i)); L(E(row, "key"), "key-text", Keys(s.Substring(a, b - a + 1))); i = b + 1; }
        }
        static void Show(VisualElement e, bool on) => e.EnableInClassList("hidden", !on);

        public Hud(Game g, GameObject host)
        {
            this.g = g; var doc = host.AddComponent<UIDocument>(); doc.panelSettings = Resources.Load<PanelSettings>("UI/Panel"); var top = doc.rootVisualElement; top.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); top.pickingMode = PickingMode.Ignore; top.StretchToParentSize(); root = E(top, "root fill");
            play = E(root, "fill"); vitals = E(play, "vitals"); ribbon = E(vitals, "ribbon"); Pic(ribbon, "ribbon-mid", "ui/ribbon"); ribbonEnd = Pic(vitals, "ribbon-end", "ui/ribbonend"); strand = E(vitals, "strand"); Pic(strand, "strand-back", "ui/strand"); strandPic = E(strand, "strand-on"); Pic(strandPic, "strand-pic", "ui/strand"); strandEnd = Pic(strand, "strand-end", "shot/yarnback"); bobbin = E(vitals, "bobbin"); Pic(bobbin, "layer", "ui/bobbinback"); wound = E(bobbin, "wound"); woundPic = Pic(wound, "wound-pic", "ui/bobbinthread"); Pic(bobbin, "layer", "ui/bobbinfront"); pins = new[] { Pic(bobbin, "pin", "ui/pin"), Pic(bobbin, "pin", "ui/pin"), Pic(bobbin, "pin", "ui/pin"), Pic(bobbin, "pin", "ui/pin") }; purse = E(play, "purse"); Pic(purse, "purse-icon", "ui/glint"); glints = L(purse, "glints shadow"); gain = L(purse, "gain shadow"); coach = E(play, "coach"); coachT = L(coach, "shadow");
            area = E(play, "area"); areaT = L(area, "area-title sc shadow"); Pic(area, "flourish", "ui/flourish"); areaS = L(area, "area-sub shadow"); banner = E(play, "banner"); bannerPic = Pic(banner, "banner-pic", null); bannerT = L(banner, "banner-title sc shadow"); bannerS = L(banner, "banner-sub shadow"); toast = L(play, "toast shadow"); hint = E(play, "hint"); hintRow = E(hint, "tag"); prompt = E(play, "prompt tag"); sign = E(play, "sign tag"); signT = L(sign, "tag-text sign-text");
            boss = E(play, "boss"); bossN = L(boss, "boss-name sc shadow"); bossBar = E(boss, "boss-bar"); Pic(bossBar, "boss-fill", "ui/needle"); bossLag = E(bossBar, "boss-cut"); Pic(bossLag, "boss-thread boss-ghost", "ui/bossthread"); bossWound = E(bossBar, "boss-cut"); Pic(bossWound, "boss-thread", "ui/bossthread"); bossEnd = Pic(bossBar, "boss-end", "ui/bossend");
            say = E(play, "say"); sayFace = E(say, "say-face"); sayN = L(say, "say-name sc"); sayT = L(say, "say-text"); sayChoices = E(say, "say-choices"); sayM = L(say, "say-more"); white = E(root, "fill"); title = E(root, "fill"); over = E(root, "fill"); black = E(root, "fill black"); Show(boss, false); Show(say, false); Show(over, false); Show(prompt, false); Show(sign, false); Show(white, false); area.style.opacity = banner.style.opacity = toast.style.opacity = hint.style.opacity = coach.style.opacity = 0; Stage();
        }
        public void Fade(float f) { black.style.opacity = f; Show(black, f > .001f); }
        public void Flash(Color c, float t) { white.style.backgroundColor = c.A(1); flashA = c.a; flashRate = c.a / Mathf.Max(.05f, t); }

        // ================================================================= heads-up
        public void Playing() { Strike(); stale = null; card = ""; menu = null; story = null; Show(title, false); Show(over, false); over.Clear(); Show(play, true); Show(boss, false); Hush(); bossE = null; areaA = bannerA = hintA = 0; hold = false; glintShown = glintWas = g.save.glints; spinShown = g.save.spin; Vitals(0); }
        public void Coats(int d) { coatPulse = 1; coatDir = d; }
        public void Area(string n, string sub, bool first) { areaT.text = n; areaS.text = sub; areaA = areaLen = first ? 5 : 3; Show(areaS, first); area.EnableInClassList("area-small", !first); }
        public void Banner(string t, string s, float dur = 4.6f) { Show(bannerPic, false); Write(t, s, dur); hold = false; }
        /// Found something: its picture, its name, and what it does. `hold` stops the world to look at it.
        public void Got(string icon, string t, string s, float dur, bool hold) { Show(bannerPic, true); bannerPic.style.backgroundImage = Art.Tex(icon); Write(t, s, dur); this.hold = hold; }
        void Write(string t, string s, float dur) { bannerT.text = t; bannerS.text = Keys(bannerSaid = s ?? ""); bannerA = dur; areaA = 0; } public bool Holding => hold && bannerA > .3f || Card; public bool Busy => bannerA > 0 || areaA > 0;
        public void Toast(string s) { toast.text = s; toastA = 2 + s.Length * .035f; } string hintSaid = "", bannerSaid = ""; public void Hint(string s) { Rich(hintRow, hintSaid = s); hintA = 6.5f; }
        /// Puts the real key or button wherever a text says {jump}, {hit} and so on.
        public static string Keys(string s) { int a; for (int i = 0; (a = s.IndexOf('{', i)) >= 0;) { int b = s.IndexOf('}', a); if (b < 0) break; var w = GameInput.Label(s.Substring(a + 1, b - a - 1)); s = s.Substring(0, a) + w + s.Substring(b + 1); i = a + w.Length; } return s; }
        int lookWas; Action stale;
        /// The player picked up a controller, put it down, or moved a key: say everything on screen again in the right words.
        void Relabel() { lookWas = GameInput.Look; promptWord = null; if (hintA > 0) Rich(hintRow, hintSaid); if (bannerA > 0) bannerS.text = Keys(bannerSaid); if (menu != null && asking == null) stale?.Invoke(); }
        public void Prompt(Ent e) { if (e != null && (e != promptE || e.Prompt != promptWord)) { promptWord = e.Prompt; Rich(prompt, promptWord.StartsWith("{") ? promptWord : "{up} " + promptWord); } promptE = e; }
        /// A few words hung in the air above something. Call it every frame they should show.
        public void Sign(string s, float x, float y) { signT.text = s; signA = .15f; Place(sign, x, y); }
        void Place(VisualElement e, float x, float y) { var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, U.W(x, y), g.cam.cam); e.style.left = p.x; e.style.top = p.y; }
        public void BossTitle(string n, string s) { bossN.text = n; Banner(n, s, 2.8f); } public void Boss(Boss b) { bossE = b; if (b != null) { hpLag = 1; bossShow = 0; bossN.text = b.name_; } Show(boss, b != null); }

        // ================================================================= dialogue
        string[] pages; Talk talk; int page, pick; float chars, sayAge; public bool Speaking => pages != null; public Ent With { get; private set; } readonly List<Label> picks = new List<Label>();
        public void Say(string who, string[] p, Talk t = null, Ent from = null)
        {
            if (p == null || p.Length == 0) return; pages = p; talk = t ?? new Talk(p); page = pick = 0; chars = sayAge = 0; With = from; sayN.text = who; Show(sayN, who != ""); Show(say, true); say.EnableInClassList("say-lore", talk.lore); sayChoices.Clear(); picks.Clear(); g.bead.m.vx = 0; GameInput.Eat(); g.snd.Play(talk.lore ? "rustle" : "blip");
            sayFace.Clear(); string rig = from is Npc n ? "npc/" + n.Look : null; bool face = rig != null && Rig.Exists(rig); Show(sayFace, face); say.EnableInClassList("say-faced", face); if (face) { Pic(sayFace, "face-back", "ui/portraitback"); var cut = E(sayFace, "face-cut"); cut.Add(new RigView(rig, 1.75f, true)); Pic(sayFace, "face-frame", "ui/portraitframe"); }
        }
        void Hush() { pages = null; With = null; Show(say, false); }
        void Dialogue(float dt)
        {
            sayAge += dt; var full = Keys(pages[page]); int before = (int)chars; chars = Mathf.Min(full.Length, chars + dt * (talk.lore ? 70 : 52)); if (!talk.lore && (int)chars / 3 != before / 3) g.snd.Play("talk", 1, .78f + talk.voice * .11f, .15f); sayT.text = full.Substring(0, (int)chars) + "<color=#00000000>" + full.Substring((int)chars) + "</color>";
            bool end = chars >= full.Length, last = page == pages.Length - 1, ask = end && last && talk.choices.Count > 0; sayM.text = !end || ask ? "" : last ? "Close" : "Next"; if (ask && picks.Count == 0) foreach (var c in talk.choices) picks.Add(L(sayChoices, "choice", c.label));
            if (ask) { int d = (GameInput.Take(GameInput.B.MDown) | GameInput.Take(GameInput.B.MRight) ? 1 : 0) - (GameInput.Take(GameInput.B.MUp) | GameInput.Take(GameInput.B.MLeft) ? 1 : 0); if (d != 0) { pick = (pick + d + picks.Count) % picks.Count; g.snd.Play("tick"); } for (int i = 0; i < picks.Count; i++) picks[i].EnableInClassList("choice-on", i == pick); }
            bool go = GameInput.Take(GameInput.B.Confirm) | GameInput.Take(GameInput.B.Next), esc = GameInput.Take(GameInput.B.Pause) | GameInput.Take(GameInput.B.Back); if (!ask) go |= GameInput.Take(GameInput.B.Up); if (sayAge < .12f || !go && !(esc && ask)) return; GameInput.Eat(); if (!end) { chars = full.Length; return; }
            if (!last) { page++; chars = 0; g.snd.Play("blip"); return; } var t = talk; int at = esc && !go ? t.choices.Count - 1 : pick; Hush(); g.snd.Play(t.choices.Count > 0 ? "confirm" : "blip"); t.onEnd?.Invoke(); if (t.choices.Count > 0) t.choices[at].fn?.Invoke();
        }

        // ================================================================= per frame
        public void Update(float dt)
        {
            if (front != null && title.style.display != DisplayStyle.None) Drift(front, dt); if (story != null) { Tell(dt); return; } if (menu != null) Menus(dt); else if (pages != null) Dialogue(dt); if (GameInput.Look != lookWas) Relabel(); bool live = menu == null; Acts(dt);
            if (live) { areaA -= dt; bannerA -= dt; toastA -= dt; hintA -= dt; } area.style.opacity = Mathf.Clamp01(Mathf.Min(areaA, areaLen - areaA) * 1.6f); banner.style.opacity = Mathf.Clamp01(bannerA * 1.5f); toast.style.opacity = Mathf.Clamp01(toastA * 2); hint.style.opacity = Mathf.Clamp01(hintA * 2); if (hold && bannerA > .3f && GameInput.Peek(GameInput.B.Confirm) && bannerA < 2.5f) { GameInput.Eat(); bannerA = .3f; }
            bool pr = promptE != null && live && pages == null && bannerA <= .3f; Show(prompt, pr); if (pr) Place(prompt, promptE.cx, promptE.b.y - 44); signA -= dt; Show(sign, signA > 0 && live && pages == null && !pr); flashA = Mathf.MoveTowards(flashA, 0, dt * flashRate); white.style.opacity = flashA; Show(white, flashA > .01f);
            var s = g.save; spinShown = Mathf.Lerp(spinShown, s.spin, U.Damp(9, dt)); Vitals(dt); coatPulse = Mathf.MoveTowards(coatPulse, 0, dt * 2.4f); string tip = g.mode == Game.Mode.Play && s.hp < s.maxHp && s.flags["buffs"] < 4 && s.Has("tut_hurt") ? g.bead.buffing ? "Buffing. Keep rolling!" : s.spin >= g.stats.mendCost ? "Roll and hold {focus} to Buff a Coat back" : "Roll fast or Bonk foes to wind Spin" : null; if (tip != null) coachT.text = Keys(tip); coach.style.opacity = Mathf.MoveTowards(coach.resolvedStyle.opacity, tip != null ? .92f : 0, dt * 3);
            glintShown = Mathf.MoveTowards(glintShown, s.glints, dt * Mathf.Max(20, Mathf.Abs(s.glints - glintShown) * 4)); glints.text = Mathf.RoundToInt(glintShown).ToString(); if (s.glints > glintWas) { gained += s.glints - glintWas; gainA = 1.6f; purseK = 1; } glintWas = s.glints; gainA -= dt; purseK = Mathf.MoveTowards(purseK, 0, dt * 5); if (gainA <= 0) gained = 0; gain.text = "+" + gained; gain.style.opacity = Mathf.Clamp01(gainA * 3); purse.style.scale = new Scale(Vector3.one * (1 + purseK * .12f));
            if (bossE != null) { float hp = Mathf.Clamp01(bossE.hp / bossE.maxHp); bossShow = Mathf.Min(1, bossShow + dt * 1.4f); hpLag = Mathf.MoveTowards(Mathf.Max(hpLag, hp), hp, dt * .22f); float e = 1 - Mathf.Pow(1 - bossShow, 3); bossBar.style.scale = new Scale(new Vector3(e, 1, 1)); float Turn(float v) => 150 + 20 * Mathf.Ceil(v * 52 - .001f); float end = Turn(hp); bossWound.style.width = Length.Percent(end / 14); bossLag.style.width = Length.Percent(Turn(hpLag) / 14); if (end != woundAt) { if (end < woundAt) endV -= 190; woundAt = end; } endV += (-endA * 90 - endV * 5) * dt; endA += endV * dt; bossEnd.style.left = (end - 60) / 1400 * 1080; bossEnd.style.rotate = new Rotate(endA + Mathf.Sin(Time.unscaledTime * 1.7f) * 3); }
        }

        readonly List<VisualElement> coats = new List<VisualElement>(); float bobK, gainA, purseK; int glintWas, gained; bool ready;
        /// Health is buttons on a ribbon; Spin is thread wound on the bobbin. A pin marks each mend's worth.
        void Vitals(float dt)
        {
            // what is still wound on: a length of Bead itself, laid out under the Coats
            { var b = g.bead; float full = 3.1f * b.MaxYarn, k = b.YarnK; strandShown = Mathf.MoveTowards(strandShown, k, dt * 2.5f); bool low = k < .28f, blink = low && Mathf.Repeat(Time.unscaledTime * 4, 1) < .4f; strand.style.width = full; strandPic.style.width = full * strandShown; strandEnd.style.left = full * strandShown - 26; strandPic.style.opacity = blink ? .55f : 1; strand.style.scale = new Scale(Vector3.one * (blink ? 1.03f : 1)); }
            var s = g.save; int n = s.maxHp; float gap = n > 11 ? 64 : 76; const float x0 = 176; while (coats.Count < n) coats.Add(E(vitals, "coat")); ribbon.style.width = x0 + n * gap - 118; ribbonEnd.style.left = x0 + n * gap - 42;
            for (int i = 0; i < coats.Count; i++) { var e = coats[i]; Show(e, i < n); if (i >= n) continue; bool on = i < s.hp, edge = coatPulse > 0 && (coatDir > 0 ? i == s.hp - 1 : i == s.hp); e.style.backgroundImage = Art.Tex("ui/button" + (on ? 1 : 0)); float k = (n > 11 ? .88f : 1) + (edge ? coatPulse * .5f : 0) + (on && s.hp == 1 ? Mathf.Sin(Time.unscaledTime * 7) * .08f : 0); e.style.left = x0 + i * gap - 4; e.style.top = 36 + Mathf.Sin(i * 1.9f) * 3; e.style.scale = new Scale(Vector3.one * k); e.style.rotate = new Rotate(Angle.Degrees(Mathf.Sin(i * 2.3f) * 9 + (edge ? Mathf.Sin(coatPulse * 20) * 14 * coatPulse : 0))); }
            // rows of thread climb the bobbin from the bottom rim
            const float top = 34, bottom = 142; float cost = g.stats.mendCost, f = Mathf.Clamp01(spinShown / s.maxSpin), y = Mathf.Lerp(bottom, top, f); wound.style.top = y; wound.style.height = bottom - y + 6; woundPic.style.top = -y; bool can = s.spin >= cost; if (can && !ready) bobK = 1; ready = can; bobK = Mathf.MoveTowards(bobK, 0, dt * 3); woundPic.style.unityBackgroundImageTintColor = can ? Color.white : new Color(.62f, .55f, .72f); bobbin.style.scale = new Scale(Vector3.one * (1 + Mathf.Sin(bobK * Mathf.PI) * .12f)); for (int i = 0; i < pins.Length; i++) { float at = (i + 1) * cost / s.maxSpin; Show(pins[i], at <= 1.001f); pins[i].style.top = Mathf.Lerp(bottom, top, at) - 10; pins[i].style.opacity = s.spin >= (i + 1) * cost ? 1 : .45f; }
        }
    }

    /// A paper puppet laid flat on a page: any rig, drawn from its painted parts. Portraits, journal, shopkeepers.
    public class RigView : VisualElement
    {
        /// `bust`: scaled by width and hung from the top, so a portrait shows the head.
        public RigView(string id, float tall, bool bust = false, Color? tint = null)
        {
            pickingMode = PickingMode.Ignore; style.position = Position.Absolute; style.left = 0; style.right = 0; style.top = 0; style.bottom = 0; var parts = Rig.Raw(id); if (parts == null) return; float fx = 0, fy = 0; int fn = 0; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; var kids = new List<(VisualElement e, float x, float y, float w, float h, float px, float py, float r)>();
            foreach (var p in parts.List)
            {
                string art = p.S("art"); if (!Art.Has(art) || art.EndsWith(".glow") || art.EndsWith(".halo")) continue; var s = Art.Get(art); if (!s) continue; float k = p.F("k", 1), w = s.rect.width / s.pixelsPerUnit * k, h = s.rect.height / s.pixelsPerUnit * k, px = s.pivot.x / s.rect.width, py = s.pivot.y / s.rect.height, X = p.F("x"), Y = p.F("y"); bool flip = p.F("f") != 0; if (flip) px = 1 - px;
                var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.style.position = Position.Absolute; e.style.backgroundImage = Art.Tex(art); if (tint != null) e.style.unityBackgroundImageTintColor = tint.Value; if (flip) e.style.scale = new Scale(new Vector3(-1, 1, 1)); if (art.EndsWith(".eyes") || art.Contains(".stalk")) { fx += X + (flip ? -1 : 1) * w * (.5f - s.pivot.x / s.rect.width); fy += Y + h * (.5f - py); fn++; } Add(e); kids.Add((e, X, Y, w, h, px, py, p.F("r"))); x0 = Mathf.Min(x0, X - w * px); x1 = Mathf.Max(x1, X + w * (1 - px)); y0 = Mathf.Min(y0, Y - h * py); y1 = Mathf.Max(y1, Y + h * (1 - py));
            }
            RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float W = resolvedStyle.width, H = resolvedStyle.height; if (float.IsNaN(W) || W <= 0 || kids.Count == 0) return; float k = Mathf.Min(W / (x1 - x0), H / (y1 - y0)) * (bust ? 1 : .94f), ox, oy; if (bust) { k = W / Mathf.Min(x1 - x0, (y1 - y0) / tall) * .92f; oy = H * .12f; } else oy = (H - (y1 - y0) * k) / 2; ox = W / 2 - (x0 + x1) / 2 * k; if (bust && fn > 0) { ox = W / 2 - fx / fn * k; oy = H * .54f - (y1 - fy / fn) * k; }
                foreach (var q in kids) { q.e.style.width = q.w * k; q.e.style.height = q.h * k; q.e.style.left = ox + (q.x - q.w * q.px) * k; q.e.style.top = oy + (y1 - q.y - q.h * (1 - q.py)) * k; q.e.style.transformOrigin = new TransformOrigin(Length.Percent(q.px * 100), Length.Percent((1 - q.py) * 100)); q.e.style.rotate = new Rotate(Angle.Degrees(-q.r)); }
            });
        }
    }
}
