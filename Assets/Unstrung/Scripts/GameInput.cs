using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Unstrung
{
    /// Keyboard, mouse buttons and gamepad, sampled once per rendered frame; presses are latched until a sim step consumes them.
    /// What Bead does can be put on any key or button. Menus keep fixed buttons of their own, so no choice of keys can lock anybody out of them.
    public static class GameInput
    {
        public enum B { Left, Right, Up, Down, Jump, Attack, Dash, Focus, Map, Pause, Confirm, Ability, Bag, Stitch, Back, Next, MUp, MDown, MLeft, MRight, TabL, TabR, Near, Far, Pin, MMap, MBag }
        /// A gamepad's buttons by where they sit, whatever is printed on them.
        public enum P { None, South, East, West, North, LB, RB, LT, RT, L3, R3, Select, Start, DUp, DDown, DLeft, DRight, LUp, LDown, LLeft, LRight, RUp, RDown, RLeft, RRight }
        /// The ones a player can move, in the order the Controls page lists them.
        public static readonly B[] Deeds = { B.Left, B.Right, B.Up, B.Down, B.Jump, B.Attack, B.Dash, B.Focus, B.Ability, B.Stitch, B.Bag, B.Map };
        const string KeysAtFirst = "Left=LeftArrow,A;Right=RightArrow,D;Up=UpArrow,W;Down=DownArrow,S;Jump=Z,Space;Attack=X,J;Dash=C,K,LeftShift;Focus=F,L;Ability=V,I;Stitch=Q,U;Bag=E;Map=Tab,M", PadAtFirst = "Left=LLeft,DLeft;Right=LRight,DRight;Up=LUp,DUp;Down=LDown,DDown;Jump=South;Attack=West;Dash=RB;Focus=North;Ability=LB,East;Stitch=RT;Bag=LT;Map=Select";

        static readonly int N = Enum.GetValues(typeof(B)).Length, NP = Enum.GetValues(typeof(P)).Length; static readonly bool[] now = new bool[N], pressed = new bool[N], prev = new bool[N], padDown = new bool[NP]; static readonly float[] since = new float[N];
        static Dictionary<B, List<int>> keys, pad; const int Mouse0 = 1000; static Gamepad last; static Vector2 stick; static int padsWere;
        /// Scripted input used by the automated playtests: button -> held.
        public static readonly HashSet<B> Drive = new HashSet<B>(); public static bool Driven, Deaf = true; static bool hadFocus = true;
        /// Whether the last thing touched was a controller; what its buttons are called; and a number that changes whenever a prompt on screen may have gone stale.
        public static bool Pad { get; private set; } public static int Look { get; private set; } static int maker; public static bool Plugged => Gamepad.all.Count > 0;
        /// The controller being played with has just gone: true for one frame.
        public static bool Lost { get; private set; }

        // ---------------------------------------------------------------- reading the devices
        public static void Sample()
        {
            if (keys == null) LoadBinds(); bool focus = Application.isFocused || !Deaf; if (focus && !hadFocus && Keyboard.current != null) InputSystem.ResetDevice(Keyboard.current); if (!focus && hadFocus) Still(); hadFocus = focus;
            ReadPads(focus); Buzz();
            if (focus && (Keyboard.current?.anyKey.wasPressedThisFrame == true || Mouse.current != null && Enumerable.Range(0, 5).Any(i => MouseButton(i)?.wasPressedThisFrame == true))) Hold(false);
            bool K(B b) { if (focus) foreach (int c in keys[b]) if (Down(c)) return true; return false; } bool G(B b) { foreach (int c in pad[b]) if (padDown[c]) return true; return false; } bool D(P p) => padDown[(int)p]; bool Y(params Key[] ks) { if (focus) foreach (var k in ks) if (Down((int)k)) return true; return false; }
            void Set(B b, bool v) { int i = (int)b; if (v && !prev[i]) { pressed[i] = true; since[i] = Time.unscaledTime; } now[i] = prev[i] = v; }
            void Again(B b) { int i = (int)b; if (!Driven && now[i] && Time.unscaledTime - since[i] > .42f) { pressed[i] = true; since[i] += .1f; } }
            if (Driven) { for (int i = 0; i < N; i++) Set((B)i, Drive.Contains((B)i) || Alias.TryGetValue((B)i, out var of) && Drive.Contains(of)); return; }
            foreach (var b in Deeds) Set(b, K(b) || G(b));
            Set(B.Pause, Y(Key.Escape) || D(P.Start)); Set(B.Back, D(P.East)); Set(B.Confirm, Y(Key.Enter, Key.NumpadEnter, Key.Space, Menu(B.Jump), Menu(B.Attack)) || D(P.South)); Set(B.Next, focus && keys[B.Attack].Any(c => !Kept(c) && Down(c)) || D(P.West));
            bool Way(B b, Key k, P d, P l) => Y(k) || focus && keys[b].Any(c => c < Mouse0 && !Kept(c) && Down(c)) || D(d) || D(l); Set(B.MUp, Way(B.Up, Key.UpArrow, P.DUp, P.LUp)); Set(B.MDown, Way(B.Down, Key.DownArrow, P.DDown, P.LDown)); Set(B.MLeft, Way(B.Left, Key.LeftArrow, P.DLeft, P.LLeft)); Set(B.MRight, Way(B.Right, Key.RightArrow, P.DRight, P.LRight)); Again(B.MUp); Again(B.MDown);
            Set(B.TabL, Y(Menu(B.Ability)) || D(P.LB)); Set(B.TabR, Y(Menu(B.Dash)) || D(P.RB)); Set(B.Near, Y(Menu(B.Jump)) || D(P.RT) || D(P.RUp)); Set(B.Far, Y(Menu(B.Attack)) || D(P.LT) || D(P.RDown)); Set(B.Pin, Y(Menu(B.Focus)) || D(P.North));
            Set(B.MMap, Y(Menu(B.Map)) || pad[B.Map].Any(c => c >= (int)P.L3 && c <= (int)P.Select && padDown[c])); Set(B.MBag, Y(Menu(B.Bag)) || pad[B.Bag].Any(c => c >= (int)P.West && c <= (int)P.Select && c != (int)P.LB && c != (int)P.RB && padDown[c]));
        }
        static readonly Dictionary<B, B> Alias = new Dictionary<B, B> { [B.MUp] = B.Up, [B.MDown] = B.Down, [B.MLeft] = B.Left, [B.MRight] = B.Right, [B.TabL] = B.Ability, [B.TabR] = B.Dash, [B.Near] = B.Jump, [B.Far] = B.Attack, [B.Next] = B.Attack, [B.Pin] = B.Focus, [B.MMap] = B.Map, [B.MBag] = B.Bag };
        /// Keys a menu always needs for itself.
        static bool Kept(int c) => c < Mouse0 && (Key)c is Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow or Key.Enter or Key.NumpadEnter or Key.Space or Key.Escape;
        /// The key that stands for one of Bead's moves inside a menu: the player's own if the menu has no other use for it.
        static Key Menu(B b) { foreach (int c in keys[b]) if (c < Mouse0 && !Kept(c)) return (Key)c; return b switch { B.Jump => Key.Equals, B.Attack => Key.Minus, B.Ability => Key.PageUp, B.Dash => Key.PageDown, B.Focus => Key.Insert, _ => Key.Backspace }; }
        static ButtonControl MouseButton(int i) { var m = Mouse.current; return m == null ? null : i switch { 0 => m.leftButton, 1 => m.rightButton, 2 => m.middleButton, 3 => m.backButton, _ => m.forwardButton }; }
        static bool Down(int c) => c >= Mouse0 ? MouseButton(c - Mouse0)?.isPressed == true : Keyboard.current != null && Keyboard.current[(Key)c].isPressed;
        /// Every controller plugged in is listened to. Only a real press counts as using one: some send readings all day long from a desk.
        static void ReadPads(bool focus)
        {
            var was = (bool[])padDown.Clone(); Array.Clear(padDown, 0, NP); stick = Vector2.zero; int n = Gamepad.all.Count; Lost = Pad && n < padsWere && (last == null || !last.added); padsWere = n; if (Lost) { last = null; Hold(false); } if (!focus) return;
            foreach (var g in Gamepad.all)
            {
                bool fresh = false; void S(P p, bool v) { if (!v) return; padDown[(int)p] = true; if (!was[(int)p]) fresh = true; } void Axis(Vector2 v, P u, P d, P l, P r) { float T(P p, float t) => was[(int)p] ? t - .1f : t; S(u, v.y > T(u, .5f)); S(d, v.y < -T(d, .5f)); S(l, v.x < -T(l, .35f)); S(r, v.x > T(r, .35f)); }
                S(P.South, g.buttonSouth.isPressed); S(P.East, g.buttonEast.isPressed); S(P.West, g.buttonWest.isPressed); S(P.North, g.buttonNorth.isPressed); S(P.LB, g.leftShoulder.isPressed); S(P.RB, g.rightShoulder.isPressed); S(P.LT, g.leftTrigger.ReadValue() > (was[(int)P.LT] ? .25f : .4f)); S(P.RT, g.rightTrigger.ReadValue() > (was[(int)P.RT] ? .25f : .4f)); S(P.L3, g.leftStickButton.isPressed); S(P.R3, g.rightStickButton.isPressed); S(P.Select, g.selectButton.isPressed); S(P.Start, g.startButton.isPressed);
                S(P.DUp, g.dpad.up.isPressed); S(P.DDown, g.dpad.down.isPressed); S(P.DLeft, g.dpad.left.isPressed); S(P.DRight, g.dpad.right.isPressed); var ls = g.leftStick.ReadValue(); Axis(ls, P.LUp, P.LDown, P.LLeft, P.LRight); Axis(g.rightStick.ReadValue(), P.RUp, P.RDown, P.RLeft, P.RRight); if (ls.sqrMagnitude > stick.sqrMagnitude) stick = ls; if (fresh) { last = g; Hold(true); }
            }
        }
        static void Hold(bool p) { int m = p ? Maker(last) : maker; if (p == Pad && m == maker) return; Pad = p; maker = m; Look++; if (!p) Still(); }
        static int Maker(Gamepad g) { string s = (g.layout + " " + g.name + " " + g.description.product + " " + g.description.manufacturer).ToLowerInvariant(); return s.Contains("dualsense") ? 2 : s.Contains("dualshock") || s.Contains("playstation") || s.Contains("sony") ? 1 : s.Contains("switch") || s.Contains("nintendo") || s.Contains("joy-con") ? 3 : 0; }
        public static bool Held(B b) => now[(int)b];
        public static bool Take(B b) { bool v = pressed[(int)b]; pressed[(int)b] = false; return v; }
        public static bool Peek(B b) => pressed[(int)b];
        public static void Eat() { for (int i = 0; i < pressed.Length; i++) pressed[i] = false; }
        public static int X => (Held(B.Right) ? 1 : 0) - (Held(B.Left) ? 1 : 0);
        public static int Y => (Held(B.Down) ? 1 : 0) - (Held(B.Up) ? 1 : 0);
        /// Looking about a map: a stick goes as fast as it is pushed.
        public static Vector2 Roam { get { var v = new Vector2((Held(B.MRight) ? 1 : 0) - (Held(B.MLeft) ? 1 : 0), (Held(B.MDown) ? 1 : 0) - (Held(B.MUp) ? 1 : 0)); return stick.sqrMagnitude > .01f ? new Vector2(stick.x, -stick.y) : v; } }

        // ---------------------------------------------------------------- rumble
        public static bool Rumble = true; static float buzz, buzzWas;
        /// A knock felt in the hands, as hard as the camera feels it.
        public static void Knock(float k) { if (Rumble && Pad && !Driven) buzz = Mathf.Min(1, Mathf.Max(buzz, k) + k * .25f); }
        static void Buzz() { buzz = Mathf.MoveTowards(buzz, 0, Time.unscaledDeltaTime * 2.6f); float k = Mathf.Ceil(buzz * 8) / 8; if (k == buzzWas) return; buzzWas = k; if (last != null && last.added) last.SetMotorSpeeds(k * .7f, k * .45f); }
        static void Still() { buzz = buzzWas = 0; InputSystem.ResetHaptics(); }

        // ---------------------------------------------------------------- what is on which key
        static Dictionary<B, List<int>> Read(string s, bool isPad)
        {
            var d = new Dictionary<B, List<int>>(); var used = new HashSet<int>(); foreach (var part in (s ?? "").Split(';')) { var kv = part.Split('='); if (kv.Length != 2 || !Enum.TryParse(kv[0], out B b)) continue; var l = new List<int>(); foreach (var w in kv[1].Split(',')) { int c = Code(w, isPad); if (c > 0 && used.Add(c)) l.Add(c); } d[b] = l; }
            return Deeds.All(b => d.TryGetValue(b, out var l) && l.Count > 0) ? d : null;
        }
        static int Code(string w, bool isPad) => isPad ? Enum.TryParse(w, out P p) && p != P.Start && Enum.IsDefined(typeof(P), p) ? (int)p : 0 : w.StartsWith("Mouse") && int.TryParse(w.Substring(5), out int m) && m is >= 0 and < 5 ? Mouse0 + m : Enum.TryParse(w, out Key k) && Enum.IsDefined(typeof(Key), k) && k is not (Key.Escape or Key.IMESelected) ? (int)k : 0;
        static string Write(Dictionary<B, List<int>> d, bool isPad) => string.Join(";", Deeds.Select(b => b + "=" + string.Join(",", d[b].Select(c => isPad ? ((P)c).ToString() : c >= Mouse0 ? "Mouse" + (c - Mouse0) : ((Key)c).ToString()))));
        public static void LoadBinds() { keys = Read(PlayerPrefs.GetString("bindKeys", ""), false) ?? Read(KeysAtFirst, false); pad = Read(PlayerPrefs.GetString("bindPad", ""), true) ?? Read(PadAtFirst, true); Look++; }
        static void KeepBinds() { Look++; if (Save.NoDisk) return; PlayerPrefs.SetString("bindKeys", Write(keys, false)); PlayerPrefs.SetString("bindPad", Write(pad, true)); PlayerPrefs.Save(); }
        public static void Forget() { keys = Read(KeysAtFirst, false); pad = Read(PadAtFirst, true); KeepBinds(); }
        public static IEnumerable<string> On(B b, bool isPad) => (isPad ? pad : keys)[b].Select(c => Name(c, isPad, true));
        /// Put a move on a key. The newest goes in front of the one it had, and three is the most. A key does one thing only, so whatever had it before gives it up, and takes this move's old one if that leaves it with none. Returns who gave way.
        public static B? Bind(B b, bool isPad, int c)
        {
            var d = isPad ? pad : keys; var own = d[b]; if (own[0] == c) return null; int old = own[0]; B? gave = null; own.Remove(c); foreach (var r in Deeds) if (r != b && d[r].Remove(c)) { gave = r; if (d[r].Count == 0) { own.Remove(old); d[r].Add(old); } }
            own.Insert(0, c); if (own.Count > 3) own.RemoveRange(3, own.Count - 3); KeepBinds(); return gave;
        }
        static bool armed; public static void Listen() => armed = false;
        /// Waiting for the player to choose: 0 nothing yet, -1 called off, otherwise what was pressed. Everything has to be let go first.
        public static int Heard(bool isPad)
        {
            int got = 0; if (Down((int)Key.Escape) || padDown[(int)P.Start]) got = -1; else if (isPad) { for (int i = 1; i < NP; i++) if (padDown[i]) { got = i; break; } }
            else { if (Keyboard.current != null) foreach (var k in Keyboard.current.allKeys) if (k != null && k.isPressed && k.keyCode is not (Key.LeftMeta or Key.RightMeta or Key.ContextMenu or Key.PrintScreen or Key.Backquote or Key.F1 or Key.IMESelected)) { got = (int)k.keyCode; break; } for (int i = 0; i < 5 && got == 0; i++) if (Down(Mouse0 + i)) got = Mouse0 + i; }
            if (!armed) { armed = got == 0; return 0; } return got;
        }

        // ---------------------------------------------------------------- what to call them
        static readonly string[][] Printed = { new[] { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "Left stick press", "Right stick press", "View", "Menu" }, new[] { "Cross", "Circle", "Square", "Triangle", "L1", "R1", "L2", "R2", "L3", "R3", "Share", "Options" }, new[] { "Cross", "Circle", "Square", "Triangle", "L1", "R1", "L2", "R2", "L3", "R3", "Create", "Options" }, new[] { "B", "A", "Y", "X", "L", "R", "ZL", "ZR", "Left stick press", "Right stick press", "Minus", "Plus" } };
        static readonly string[] Ways = { "up", "down", "left", "right" };
        /// `full` says which stick; otherwise a push of the left stick or the D-pad is only "Up".
        static string Name(int c, bool isPad, bool full)
        {
            if (isPad) { if (c < (int)P.DUp) return Printed[maker][c - 1]; int k = (c - (int)P.DUp) / 4; string w = Ways[(c - (int)P.DUp) % 4]; return k == 2 ? "Right stick " + w : !full ? char.ToUpper(w[0]) + w.Substring(1) : (k == 0 ? "D-pad " : "Stick ") + w; }
            if (c >= Mouse0) return new[] { "Left click", "Right click", "Middle click", "Mouse back", "Mouse forward" }[c - Mouse0]; var key = (Key)c; string n = key.ToString();
            switch (key) { case Key.LeftArrow: return "Left"; case Key.RightArrow: return "Right"; case Key.UpArrow: return "Up"; case Key.DownArrow: return "Down"; case Key.LeftShift: return "Left Shift"; case Key.RightShift: return "Right Shift"; case Key.LeftCtrl: return "Left Ctrl"; case Key.RightCtrl: return "Right Ctrl"; case Key.LeftAlt: return "Left Alt"; case Key.RightAlt: return "Right Alt"; case Key.CapsLock: return "Caps Lock"; case Key.PageUp: return "Page Up"; case Key.PageDown: return "Page Down"; }
            if (n.StartsWith("Numpad")) return "Num " + n.Substring(6); if (key > Key.Digit0) return n; var kb = Keyboard.current; string s = kb != null ? kb[key].displayName : null; return string.IsNullOrWhiteSpace(s) || s.Length > 9 ? n : s.Length == 1 ? s.ToUpperInvariant() : s;
        }
        static string One(B b) => Name((Pad ? pad : keys)[b][0], Pad, false);
        static string Move()
        {
            var w = new[] { B.Up, B.Left, B.Down, B.Right }.Select(b => (Pad ? pad : keys)[b][0]).ToArray(); if (Pad) foreach (var (first, n) in new[] { (P.LUp, "Stick"), (P.DUp, "D-pad"), (P.RUp, "Right stick") }) if (w.All(c => c >= (int)first && c < (int)first + 4)) return n;
            if (!Pad && w.All(c => c < Mouse0 && (Key)c is Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow)) return "Arrows"; var s = w.Select(c => Name(c, Pad, false)).ToArray(); return string.Join(s.All(x => x.Length == 1) ? "" : " / ", s);
        }
        /// The word for a {token} in any text, on whatever is in the player's hands.
        public static string Label(string token)
        {
            if (keys == null) LoadBinds(); string M(B b, P p) => Pad ? Name((int)p, true, false) : Name((int)Menu(b), false, false);
            return token switch
            {
                "move" => Move(), "jump" => One(B.Jump), "hit" => One(B.Attack), "dash" => One(B.Dash), "focus" => One(B.Focus), "down" => One(B.Down), "up" => One(B.Up), "map" => One(B.Map), "power" => One(B.Ability), "bag" => One(B.Bag), "stitch" => One(B.Stitch),
                "pause" => Pad ? Name((int)P.Start, true, false) : "Esc", "ok" => Pad ? Name((int)P.South, true, false) : Kept(keys[B.Jump][0]) || keys[B.Jump][0] >= Mouse0 ? "Enter" : One(B.Jump), "look" => Pad ? "Stick" : "Arrows", "tabl" => M(B.Ability, P.LB), "tabr" => M(B.Dash, P.RB), "near" => M(B.Jump, P.RT), "far" => M(B.Attack, P.LT), "pin" => M(B.Focus, P.North), "shut" => M(B.Map, P.East), _ => "{" + token + "}"
            };
        }
    }
}
