using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Unstrung
{
    /// Keyboard + gamepad, sampled once per rendered frame; presses are latched until a sim step consumes them.
    public static class GameInput
    {
        public enum B { Left, Right, Up, Down, Jump, Attack, Dash, Focus, Map, Pause, Confirm, Ability, Bag, Stitch }
        static readonly bool[] now = new bool[14], pressed = new bool[14], prev = new bool[14];
        /// Scripted input used by the automated playtests: button -> held.
        public static readonly HashSet<B> Drive = new HashSet<B>(); public static bool Driven; static bool hadFocus = true;

        public static void Sample()
        {
            bool focus = Application.isFocused; if (focus && !hadFocus) { if (Keyboard.current != null) InputSystem.ResetDevice(Keyboard.current); } hadFocus = focus;
            var k = Keyboard.current; var p = Gamepad.current; var s = p != null ? p.leftStick.ReadValue() : Vector2.zero;
            bool K(params Key[] ks) { if (k == null || !focus) return false; foreach (var q in ks) if (k[q].isPressed) return true; return false; }
            void Set(B b, bool v) { int i = (int)b; if (Driven) v = Drive.Contains(b); if (v && !prev[i]) pressed[i] = true; now[i] = prev[i] = v; }
            Set(B.Left, K(Key.LeftArrow, Key.A) || s.x < -.35f || (p?.dpad.left.isPressed ?? false)); Set(B.Right, K(Key.RightArrow, Key.D) || s.x > .35f || (p?.dpad.right.isPressed ?? false));
            Set(B.Up, K(Key.UpArrow, Key.W) || s.y > .5f || (p?.dpad.up.isPressed ?? false)); Set(B.Down, K(Key.DownArrow, Key.S) || s.y < -.5f || (p?.dpad.down.isPressed ?? false));
            Set(B.Jump, K(Key.Z, Key.Space) || (p?.buttonSouth.isPressed ?? false)); Set(B.Attack, K(Key.X, Key.J) || (p?.buttonWest.isPressed ?? false));
            Set(B.Dash, K(Key.C, Key.K, Key.LeftShift) || (p?.rightShoulder.isPressed ?? false)); Set(B.Focus, K(Key.F, Key.L) || (p?.buttonNorth.isPressed ?? false)); Set(B.Ability, K(Key.V, Key.I) || (p?.leftShoulder.isPressed ?? false) || (p?.buttonEast.isPressed ?? false)); Set(B.Bag, K(Key.E) || (p?.leftTrigger.isPressed ?? false));
            Set(B.Stitch, K(Key.Q, Key.U) || (p?.rightTrigger.isPressed ?? false)); Set(B.Map, K(Key.Tab, Key.M) || (p?.selectButton.isPressed ?? false)); Set(B.Pause, K(Key.Escape) || (p?.startButton.isPressed ?? false)); Set(B.Confirm, K(Key.Enter, Key.Z, Key.Space, Key.X) || (p?.buttonSouth.isPressed ?? false));
        }
        public static bool Held(B b) => now[(int)b];
        public static bool Take(B b) { bool v = pressed[(int)b]; pressed[(int)b] = false; return v; }
        public static bool Peek(B b) => pressed[(int)b];
        public static void Eat() { for (int i = 0; i < pressed.Length; i++) pressed[i] = false; }
        public static int X => (Held(B.Right) ? 1 : 0) - (Held(B.Left) ? 1 : 0);
        public static int Y => (Held(B.Down) ? 1 : 0) - (Held(B.Up) ? 1 : 0);
        public static bool Pad => Gamepad.current != null && (Keyboard.current == null || Gamepad.current.lastUpdateTime > Keyboard.current.lastUpdateTime);
    }
}
