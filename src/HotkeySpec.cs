using System;
using System.Collections.Generic;
using System.Text;

namespace ShakeCursor
{
    public struct HotkeySpec
    {
        public uint Modifiers;
        public uint VirtualKey;

        public HotkeySpec(uint modifiers, uint virtualKey)
        {
            Modifiers = modifiers;
            VirtualKey = virtualKey;
        }

        public bool IsValid
        {
            get { return VirtualKey != 0 && HasSafeModifiers(Modifiers, VirtualKey); }
        }

        public static bool HasSafeModifiers(uint modifiers, uint vk)
        {
            bool hasCoreMod =
                (modifiers & (NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_WIN)) != 0;
            if (hasCoreMod)
            {
                return true;
            }

            // Allow bare Shift only when paired with F1-F12 so typing is never hijacked
            if ((modifiers & NativeMethods.MOD_SHIFT) != 0 && vk >= 0x70 && vk <= 0x7B)
            {
                return true;
            }

            return false;
        }

        public static bool IsModifierKey(int vk)
        {
            return vk == 0x10 || vk == 0x11 || vk == 0x12 ||
                   vk == 0x5B || vk == 0x5C ||
                   (vk >= 0xA0 && vk <= 0xA5);
        }

        public static bool TryFromKeyInput(bool ctrl, bool alt, bool shift, int virtualKeyCode, out HotkeySpec spec)
        {
            spec = new HotkeySpec();
            if (IsModifierKey(virtualKeyCode))
            {
                return false;
            }

            // Reject Escape / Enter / Backspace
            if (virtualKeyCode == 0x1B || virtualKeyCode == 0x0D || virtualKeyCode == 0x08)
            {
                return false;
            }

            string keyToken = KeyTokenFromVk((uint)virtualKeyCode, false);
            if (string.IsNullOrEmpty(keyToken))
            {
                return false;
            }

            uint mods = 0;
            if (ctrl) mods |= NativeMethods.MOD_CONTROL;
            if (alt) mods |= NativeMethods.MOD_ALT;
            if (shift) mods |= NativeMethods.MOD_SHIFT;

            if (!HasSafeModifiers(mods, (uint)virtualKeyCode))
            {
                return false;
            }

            spec = new HotkeySpec(mods, (uint)virtualKeyCode);
            return true;
        }

        public static bool TryParse(string raw, out HotkeySpec spec)
        {
            spec = new HotkeySpec();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string[] parts = raw.Split('+');
            uint mods = 0;
            uint vk = 0;

            for (int i = 0; i < parts.Length; i++)
            {
                string tok = parts[i].Trim();
                if (tok.Length == 0)
                {
                    continue;
                }

                if (string.Equals(tok, "Ctrl", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(tok, "Control", StringComparison.OrdinalIgnoreCase))
                {
                    mods |= NativeMethods.MOD_CONTROL;
                }
                else if (string.Equals(tok, "Alt", StringComparison.OrdinalIgnoreCase))
                {
                    mods |= NativeMethods.MOD_ALT;
                }
                else if (string.Equals(tok, "Shift", StringComparison.OrdinalIgnoreCase))
                {
                    mods |= NativeMethods.MOD_SHIFT;
                }
                else if (string.Equals(tok, "Win", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(tok, "Windows", StringComparison.OrdinalIgnoreCase))
                {
                    mods |= NativeMethods.MOD_WIN;
                }
                else
                {
                    uint parsedVk = VkFromKeyToken(tok);
                    if (parsedVk == 0 || vk != 0)
                    {
                        return false;
                    }
                    vk = parsedVk;
                }
            }

            if (vk == 0 || !HasSafeModifiers(mods, vk))
            {
                return false;
            }

            spec = new HotkeySpec(mods, vk);
            return true;
        }

        public string FormatCanonical()
        {
            return FormatInternal("+", false);
        }

        public string FormatDisplay()
        {
            return FormatInternal(" + ", true);
        }

        private string FormatInternal(string separator, bool prettyArrows)
        {
            if (VirtualKey == 0)
            {
                return string.Empty;
            }

            List<string> parts = new List<string>(4);
            if ((Modifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((Modifiers & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
            if ((Modifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");
            if ((Modifiers & NativeMethods.MOD_WIN) != 0) parts.Add("Win");

            string keyName = KeyTokenFromVk(VirtualKey, prettyArrows);
            if (string.IsNullOrEmpty(keyName))
            {
                return string.Empty;
            }
            parts.Add(keyName);

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                if (i > 0) sb.Append(separator);
                sb.Append(parts[i]);
            }
            return sb.ToString();
        }

        public static string NormalizeOrDefault(string raw, string fallback)
        {
            HotkeySpec spec;
            if (TryParse(raw, out spec))
            {
                return spec.FormatCanonical();
            }
            if (TryParse(fallback, out spec))
            {
                return spec.FormatCanonical();
            }
            return string.Empty;
        }

        public static string FormatDisplayOrFallback(string raw, string fallback)
        {
            HotkeySpec spec;
            if (TryParse(raw, out spec))
            {
                return spec.FormatDisplay();
            }
            if (TryParse(fallback, out spec))
            {
                return spec.FormatDisplay();
            }
            return raw ?? string.Empty;
        }

        private static uint VkFromKeyToken(string token)
        {
            if (token.Length == 1)
            {
                char c = token[0];
                if (c >= 'a' && c <= 'z') return (uint)(c - 'a' + 0x41);
                if (c >= 'A' && c <= 'Z') return (uint)c;
                if (c >= '0' && c <= '9') return (uint)c;
                if (c == '\u2190') return 0x25; // ←
                if (c == '\u2191') return 0x26; // ↑
                if (c == '\u2192') return 0x27; // →
                if (c == '\u2193') return 0x28; // ↓
                return 0;
            }

            if ((token[0] == 'F' || token[0] == 'f') && token.Length <= 3)
            {
                int fn;
                if (int.TryParse(token.Substring(1), out fn) && fn >= 1 && fn <= 12)
                {
                    return (uint)(0x70 + (fn - 1));
                }
            }

            if (string.Equals(token, "Left", StringComparison.OrdinalIgnoreCase)) return 0x25;
            if (string.Equals(token, "Up", StringComparison.OrdinalIgnoreCase)) return 0x26;
            if (string.Equals(token, "Right", StringComparison.OrdinalIgnoreCase)) return 0x27;
            if (string.Equals(token, "Down", StringComparison.OrdinalIgnoreCase)) return 0x28;
            if (string.Equals(token, "Home", StringComparison.OrdinalIgnoreCase)) return 0x24;
            if (string.Equals(token, "End", StringComparison.OrdinalIgnoreCase)) return 0x23;
            if (string.Equals(token, "PgUp", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "PageUp", StringComparison.OrdinalIgnoreCase)) return 0x21;
            if (string.Equals(token, "PgDn", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "PageDown", StringComparison.OrdinalIgnoreCase)) return 0x22;
            if (string.Equals(token, "Ins", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "Insert", StringComparison.OrdinalIgnoreCase)) return 0x2D;
            if (string.Equals(token, "Del", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(token, "Delete", StringComparison.OrdinalIgnoreCase)) return 0x2E;
            if (string.Equals(token, "Space", StringComparison.OrdinalIgnoreCase)) return 0x20;
            if (string.Equals(token, "Pause", StringComparison.OrdinalIgnoreCase)) return 0x13;
            return 0;
        }

        private static string KeyTokenFromVk(uint vk, bool prettyArrows)
        {
            if (vk >= 0x41 && vk <= 0x5A)
            {
                return ((char)vk).ToString();
            }
            if (vk >= 0x30 && vk <= 0x39)
            {
                return ((char)vk).ToString();
            }
            if (vk >= 0x70 && vk <= 0x7B)
            {
                return "F" + (vk - 0x70 + 1).ToString();
            }

            switch (vk)
            {
                case 0x25: return prettyArrows ? "\u2190" : "Left";
                case 0x26: return prettyArrows ? "\u2191" : "Up";
                case 0x27: return prettyArrows ? "\u2192" : "Right";
                case 0x28: return prettyArrows ? "\u2193" : "Down";
                case 0x24: return "Home";
                case 0x23: return "End";
                case 0x21: return "PgUp";
                case 0x22: return "PgDn";
                case 0x2D: return "Ins";
                case 0x2E: return "Del";
                case 0x20: return "Space";
                case 0x13: return "Pause";
                default: return string.Empty;
            }
        }
    }
}
