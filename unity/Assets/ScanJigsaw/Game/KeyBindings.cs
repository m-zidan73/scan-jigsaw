using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ScanJigsaw.Game
{
    public enum GameAction { TurnLeft, TurnRight, SwitchAxis, FrameAll, DropPiece }

    /// <summary>
    /// Remappable keys for the game's key actions, saved in PlayerPrefs. A binding is a string:
    /// "Key/q" for a keyboard key (Input System key path) or "Mouse/middle" for the middle
    /// button. Two presets: Mouse (Q/E turn, middle button switches axis) and Touchpad (Tab
    /// switches axis, so the middle button is never needed).
    /// </summary>
    public static class KeyBindings
    {
        public enum Preset { Mouse, Touchpad }

        const string PrefsKey = "ScanJigsaw.Bindings";

        static readonly Dictionary<GameAction, string> MouseDefaults = new()
        {
            { GameAction.TurnLeft, "Key/q" }, { GameAction.TurnRight, "Key/e" }, { GameAction.SwitchAxis, "Mouse/middle" },
            { GameAction.FrameAll, "Key/home" }, { GameAction.DropPiece, "Key/escape" },
        };

        static readonly Dictionary<GameAction, string> TouchpadDefaults = new()
        {
            { GameAction.TurnLeft, "Key/q" }, { GameAction.TurnRight, "Key/e" }, { GameAction.SwitchAxis, "Key/tab" },
            { GameAction.FrameAll, "Key/home" }, { GameAction.DropPiece, "Key/escape" },
        };

        static Dictionary<GameAction, string> _current;

        static Dictionary<GameAction, string> Current
        {
            get
            {
                if (_current != null) return _current;
                _current = new Dictionary<GameAction, string>(MouseDefaults);
                Deserialize(PlayerPrefs.GetString(PrefsKey, ""));
                return _current;
            }
        }

        public static string Label(GameAction a) => a switch
        {
            GameAction.TurnLeft => "Turn left",
            GameAction.TurnRight => "Turn right",
            GameAction.SwitchAxis => "Switch axis",
            GameAction.FrameAll => "Show whole table",
            _ => "Drop piece",
        };

        public static string Get(GameAction a) => Current.TryGetValue(a, out var b) ? b : MouseDefaults[a];

        public static void Set(GameAction a, string binding, bool save = true)
        {
            Current[a] = binding;
            if (save) Save();
        }

        public static void ApplyPreset(Preset preset, bool save = true)
        {
            _current = new Dictionary<GameAction, string>(preset == Preset.Touchpad ? TouchpadDefaults : MouseDefaults);
            if (save) Save();
        }

        /// <summary>The preset the current bindings match, or null for a custom set.</summary>
        public static Preset? MatchingPreset()
        {
            bool Same(Dictionary<GameAction, string> d)
            {
                foreach (var kv in d) if (Get(kv.Key) != kv.Value) return false;
                return true;
            }
            return Same(MouseDefaults) ? Preset.Mouse : Same(TouchpadDefaults) ? Preset.Touchpad : null;
        }

        public static string Serialize()
        {
            var sb = new StringBuilder();
            foreach (var kv in Current) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
            return sb.ToString();
        }

        public static void Deserialize(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                if (System.Enum.TryParse(part.Substring(0, eq), out GameAction a)) Current[a] = part.Substring(eq + 1);
            }
        }

        static void Save()
        {
            PlayerPrefs.SetString(PrefsKey, Serialize());
            PlayerPrefs.Save();
        }

        /// <summary>"Key/q" becomes "Q", "Key/tab" "Tab", "Mouse/middle" "Middle mouse".</summary>
        public static string Describe(string binding)
        {
            if (binding == "Mouse/middle") return "Middle mouse";
            if (binding != null && binding.StartsWith("Key/"))
            {
                var k = binding.Substring(4);
                if (k.Length == 1) return k.ToUpperInvariant();
                return char.ToUpperInvariant(k[0]) + k.Substring(1);
            }
            return binding ?? "";
        }

        public static string Describe(GameAction a) => Describe(Get(a));

        /// <summary>True on the frame the action's key or button goes down.</summary>
        public static bool WasPressed(GameAction a)
        {
            var b = Get(a);
            if (b == "Mouse/middle") return Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame;
            if (b.StartsWith("Key/") && Keyboard.current != null && Keyboard.current.TryGetChildControl(b.Substring(4)) is KeyControl key)
                return key.wasPressedThisFrame;
            return false;
        }

        /// <summary>The binding for whatever key or the middle button went down this frame, or null (used when rebinding).</summary>
        public static string PressedThisFrame()
        {
            if (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame) return "Mouse/middle";
            if (Keyboard.current == null) return null;
            foreach (var key in Keyboard.current.allKeys)
                if (key != null && key.wasPressedThisFrame) return "Key/" + key.name;
            return null;
        }
    }
}
