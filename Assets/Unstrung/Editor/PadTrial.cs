using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Unstrung;
using B = Unstrung.GameInput.B;
using P = Unstrung.GameInput.P;

/// Plugs in pretend controllers and a pretend keyboard and uses the real menus and the real game with them. Returns what went wrong.
public static class PadTrial
{
    static Game G => Game.I; static readonly BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static; static readonly List<string> bad = new List<string>(); static int checks;
    static object H(string f) => typeof(Hud).GetField(f, Any).GetValue(G.hud); static string Card => (string)H("card"); static int Sel => (int)H("sel"); static bool Menu => H("menu") != null;
    static void Is(bool ok, string what) { checks++; if (!ok) bad.Add(what); }
    public static Gamepad pad; static Keyboard kb;
    static void Tick(int n = 1) { for (int i = 0; i < n; i++) { InputSystem.Update(); G.Sim(1 / 60f - 1e-4f); } }
    public static GamepadState State(params P[] ps)
    {
        var s = new GamepadState(); foreach (var p in ps) switch (p)
        {
            case P.LT: s.leftTrigger = 1; break; case P.RT: s.rightTrigger = 1; break; case P.LUp: s.leftStick.y = 1; break; case P.LDown: s.leftStick.y = -1; break; case P.LLeft: s.leftStick.x = -1; break; case P.LRight: s.leftStick.x = 1; break; case P.RUp: s.rightStick.y = 1; break; case P.RDown: s.rightStick.y = -1; break; case P.RLeft: s.rightStick.x = -1; break; case P.RRight: s.rightStick.x = 1; break;
            default: s = s.WithButton(p switch { P.South => GamepadButton.South, P.East => GamepadButton.East, P.West => GamepadButton.West, P.North => GamepadButton.North, P.LB => GamepadButton.LeftShoulder, P.RB => GamepadButton.RightShoulder, P.L3 => GamepadButton.LeftStick, P.R3 => GamepadButton.RightStick, P.Select => GamepadButton.Select, P.Start => GamepadButton.Start, P.DUp => GamepadButton.DpadUp, P.DDown => GamepadButton.DpadDown, P.DLeft => GamepadButton.DpadLeft, _ => GamepadButton.DpadRight }); break;
        } return s;
    }
    static void Hold(params P[] ps) { InputSystem.QueueStateEvent(pad, State(ps)); Tick(2); } static void Tap(P p) { Hold(p); Hold(); Tick(9); }
    static void Keep(params Key[] ks) { InputSystem.QueueStateEvent(kb, new KeyboardState(ks)); Tick(2); } static void Tap(Key k) { Keep(k); Keep(); Tick(9); }
    static bool Goto(string text, Action down) { var m = (IList)H("menu"); for (int i = 0; i < 40; i++) { var it = m[Sel]; var t = (Func<string>)it.GetType().GetField("text").GetValue(it); if (t != null && t().StartsWith(text)) return true; down(); } return false; }
    public static void Open() { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; Save.NoDisk = true; GameInput.Deaf = false; GameInput.Driven = false; GameInput.Drive.Clear(); Game.Hold = true; kb ??= InputSystem.AddDevice<Keyboard>("trialKeys"); kb.MakeCurrent(); }
    public static void Plug(string layout) { if (pad != null && pad.added) InputSystem.RemoveDevice(pad); pad = (Gamepad)InputSystem.AddDevice(layout, "trialPad"); }
    public static void Shut() { if (pad != null && pad.added) InputSystem.RemoveDevice(pad); if (kb != null && kb.added) InputSystem.RemoveDevice(kb); pad = null; kb = null; GameInput.Forget(); GameInput.Driven = true; GameInput.Deaf = true; }

    public static string Run()
    {
        bad.Clear(); checks = 0; Open(); GameInput.Forget(); Plug("Gamepad"); try
        {
            // the title and its menus, by controller alone
            G.hud.Title(); Tick(12); int was = Sel; Tap(P.DDown); Is(Sel == was + 1, "title: D-pad down"); Tap(P.LUp); Is(Sel == was, "title: stick up"); Is(GameInput.Pad, "controller not noticed");
            Is(Goto("Settings", () => Tap(P.LDown)), "no Settings"); Tap(P.South); Is(Card == "settings", "A did not open Settings: " + Card); Is(Goto("Controls", () => Tap(P.LDown)), "no Controls"); Tap(P.South); Is(Card == "controls", "A did not open Controls: " + Card);
            // jump onto North, which was the power button and must take A in return
            for (int i = 0; i < 4; i++) Tap(P.DDown); Tap(P.DRight); Is(Sel == 9, "grid at " + Sel); Tap(P.South); Is(H("asking") != null, "not asking"); Tap(P.North); Is(H("asking") == null, "still asking"); Is(string.Join("+", GameInput.On(B.Jump, true)) == "Y", "jump on " + string.Join("+", GameInput.On(B.Jump, true))); Is(string.Join("+", GameInput.On(B.Focus, true)) == "A", "power on " + string.Join("+", GameInput.On(B.Focus, true)));
            Tap(P.South); Tap(P.Start); Is(H("asking") == null && GameInput.On(B.Jump, true).First() == "Y", "Start did not call it off"); Tap(P.DLeft); Tap(Key.Enter); Tap(Key.G); Is(GameInput.On(B.Jump, false).First() == "G", "key G: " + GameInput.On(B.Jump, false).First()); Is(!GameInput.Pad, "keyboard not noticed");
            Tap(P.East); Is(Card == "settings", "B did not go back: " + Card); Tap(P.East); Is(Card == "title", "B did not go back to the title: " + Card);
            // in the game
            G.Warp("town_square"); Tick(90); Is(!Menu && G.mode == Game.Mode.Play, "not playing"); var m = G.bead.m; float x = m.b.x; Hold(P.LRight); Tick(20); Is(m.b.x > x + 20, "stick does not roll"); Hold(); Tick(40); Is(m.grounded, "not on the ground"); Hold(P.North); Tick(3); Is(m.vy < -50, "new jump button does not jump"); Hold(); Tick(90); Hold(P.South); Tick(3); Is(m.vy > -50, "old jump button still jumps"); Hold(); Tick(30); Keep(Key.G); Tick(3); Is(m.vy < -50, "new jump key does not jump"); Keep(); Tick(90);
            Is(Hud.Keys("{jump} {stitch}") == "G Q", "labels: " + Hud.Keys("{jump} {stitch}")); Tap(P.DLeft); Is(Hud.Keys("{jump} {stitch} {ok} {shut}") == "Y RT A B", "labels: " + Hud.Keys("{jump} {stitch} {ok} {shut}"));
            // map, bag and pause
            Tap(P.Select); Is(Card == "map", "map: " + Card); float z = (float)H("mapZ"); Hold(P.LT); Tick(20); Hold(); Is((float)H("mapZ") < z, "LT does not zoom out"); z = (float)H("mapZ"); Hold(P.RUp); Tick(20); Hold(); Is((float)H("mapZ") > z, "right stick does not zoom in"); var at = (Vector2)H("mapAt"); Hold(P.LLeft); Tick(10); Hold(); Is(((Vector2)H("mapAt")).x < at.x, "stick does not move the map"); int pins = G.save.pins.Count; Tap(P.North); Is(G.save.pins.Count != pins, "Y does not pin"); Tap(P.RB); Tap(P.LB); Tap(P.East); Is(!Menu, "B does not close the map"); Tap(P.Select); Tap(P.Select); Is(!Menu, "View does not close the map");
            Tap(P.LT); Is(Card == "bag", "bag: " + Card); int tab = (int)H("bagTab"); Tap(P.RB); Is((int)H("bagTab") == (tab + 1) % 5, "RB does not turn the page"); Tap(P.LB); Is((int)H("bagTab") == tab, "LB does not turn back"); for (int i = 0; i < 5; i++) { Tap(P.DRight); Tap(P.DDown); Tap(P.RB); } Tap(P.LT); Is(!Menu, "LT does not close the bag"); Tap(P.Start); Is(Card == "pause", "pause: " + Card); Tap(P.East); Is(!Menu, "B does not leave pause");
            // somebody to talk to, all the way through and out
            var npc = G.ents.OfType<Npc>().First(); npc.Use(); Tick(20); Is(G.hud.Speaking, "no talk"); for (int i = 0; i < 60 && G.hud.Speaking; i++) Tap(i % 2 == 0 ? P.South : P.West); Is(!G.hud.Speaking, "could not leave the talk"); if (Menu) Tap(P.East); Is(!Menu, "stuck in a menu after the talk: " + Card);
            // pulled out in the middle of play
            Tap(P.DRight); InputSystem.RemoveDevice(pad); Tick(12); Is(Card == "pause", "losing the controller does not pause: " + Card); Is(!GameInput.Pad, "still on the controller"); Tap(Key.Escape); Is(!Menu, "Esc does not leave pause");
            // the same hands, other makers
            foreach (var (layout, want) in new[] { ("DualSenseGamepadHID", "Square R2 Cross Circle Options"), ("DualShock4GamepadHID", "Square R2 Cross Circle Options"), ("SwitchProControllerHID", "Y ZR B A Plus"), ("XInputController", "X RT A B Menu") }) { try { GameInput.Forget(); Plug(layout); GameInput.Sample(); typeof(GameInput).GetField("last", Any).SetValue(null, pad); typeof(GameInput).GetMethod("Hold", Any).Invoke(null, new object[] { true }); string s = Hud.Keys("{hit} {stitch} {jump} {shut} {pause}"); Is(s == want, layout + ": " + s); } catch (Exception e) { bad.Add(layout + ": " + (e.InnerException ?? e).Message); } }
            // whatever is put where: no move without a key, no key with two moves, and the menus always answer
            Plug("Gamepad"); var r = new System.Random(7); var ks = Enum.GetValues(typeof(Key)).Cast<Key>().Where(k => k > Key.None && k < Key.IMESelected && k != Key.Escape).ToArray(); var kf = typeof(GameInput).GetField("keys", Any); var pf = typeof(GameInput).GetField("pad", Any); var wr = typeof(GameInput).GetMethod("Write", Any); var rd = typeof(GameInput).GetMethod("Read", Any);
            for (int n = 0; n < 3000; n++)
            {
                bool isPad = r.Next(2) == 0; var b = GameInput.Deeds[r.Next(12)]; int c; if (isPad) { do c = r.Next(1, 25); while (c == (int)P.Start); } else c = r.Next(8) == 0 ? 1000 + r.Next(5) : (int)ks[r.Next(ks.Length)]; GameInput.Bind(b, isPad, c); var d = (Dictionary<B, List<int>>)(isPad ? pf : kf).GetValue(null); var all = d.Values.SelectMany(v => v).ToList();
                if (d[b][0] != c || all.Count != all.Distinct().Count() || d.Values.Any(v => v.Count is 0 or > 3)) { bad.Add("bad binds after " + n); break; } string w = (string)wr.Invoke(null, new object[] { d, isPad }); var back = (Dictionary<B, List<int>>)rd.Invoke(null, new object[] { w, isPad }); if (back == null || (string)wr.Invoke(null, new object[] { back, isPad }) != w) { bad.Add("does not survive saving: " + w); break; }
                checks++; if (n % 60 != 0) continue; foreach (var by in new[] { true, false })
                {
                    void Do(P p, Key k) { if (by) Tap(p); else Tap(k); } string where = " with " + w + (by ? " (controller)" : " (keys)"); if (Menu) Tap(Key.Escape); if (Menu) Tap(Key.Escape); Do(P.Start, Key.Escape); if (Card != "pause") { bad.Add("cannot pause" + where); n = 9999; break; } int s0 = Sel; Do(P.DDown, Key.DownArrow); if (Sel != s0 + 1) { bad.Add($"down went {s0} to {Sel}" + where); n = 9999; break; } Do(P.South, Key.Enter); if (Card != "map" && Card != "dev") { bad.Add("cannot pick: " + Card + where); n = 9999; break; } Do(P.East, Key.Escape); if (Menu) Do(P.East, Key.Escape); if (Menu) { bad.Add("cannot leave " + Card + where); n = 9999; break; } checks += 4;
                }
            }
            foreach (var junk in new[] { "", "nonsense", "Left=A", "Left=LeftArrow;Right=LeftArrow", "Jump=Escape", "Left=9999;;==,,", null }) Is(rd.Invoke(null, new object[] { junk, false }) == null, "took junk: " + junk);
        }
        catch (Exception e) { bad.Add("threw: " + e); }
        finally { Shut(); }
        return $"{checks} checks, {bad.Count} wrong\n" + string.Join("\n", bad.Take(25));
    }
}
