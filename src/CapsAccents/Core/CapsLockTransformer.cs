using System;
using CapsAccents.Native;

namespace CapsAccents.Core
{
    /// <summary>
    /// Decides what a key should type while Caps Lock is on. Pure logic on top of the keyboard layout
    /// (ToUnicodeEx), with no global state, so that it can be tested on any layout (see SelfTest).
    /// </summary>
    /// <remarks>
    /// Rule (macOS behaviour): Caps Lock upper-cases the letter a key produces and leaves every other
    /// character alone. On Windows AZERTY, Caps Lock instead acts as Shift on the number row, which turns
    /// é è ç à into 2 7 9 0 and makes É È Ç À impossible to type.
    /// </remarks>
    internal static class CapsLockTransformer
    {
        private static readonly byte[] KeyState = new byte[256];
        private static readonly char[] Buffer = new char[8];

        /// <summary>
        /// Keys that may need fixing: number row and OEM punctuation keys (ù, ^, $, *, &lt;, …).
        /// Letters A–Z are never touched: Windows already handles them correctly.
        /// </summary>
        public static bool IsCandidateKey(int vk)
        {
            return (vk >= 0x30 && vk <= 0x39)      // 0–9
                || (vk >= 0xBA && vk <= 0xC0)      // VK_OEM_1 … VK_OEM_3 (incl. ù on AZERTY)
                || (vk >= 0xDB && vk <= 0xDF)      // VK_OEM_4 … VK_OEM_8
                || vk == 0xE2;                     // VK_OEM_102 (&lt; &gt;)
        }

        /// <summary>
        /// Returns the character to type instead of the native one, or '\0' to let Windows do its job.
        /// Must only be called when Caps Lock is on and neither Ctrl, Alt (AltGr) nor Win is held.
        /// </summary>
        /// <param name="macMode">
        /// true: the whole number row ignores Caps Lock (&amp; É " ' ( - È _ Ç À ) =), Shift gives the digits.
        /// false: only keys whose base character is a letter (é è ç à ù) are changed.
        /// </param>
        public static char Decide(int vk, int scanCode, bool shift, IntPtr layout, bool macMode)
        {
            char plain = Translate(vk, scanCode, shift, false, layout);   // what the key types without Caps Lock
            char native = Translate(vk, scanCode, shift, true, layout);   // what Windows will type with Caps Lock
            if (plain == '\0' || native == '\0')
                return '\0';                                              // dead key, no character, ligature…

            if (!macMode)
            {
                char basic = shift ? Translate(vk, scanCode, false, false, layout) : plain;
                if (!IsCasedLowercase(basic))
                    return '\0';
            }

            char wanted = IsCasedLowercase(plain) ? char.ToUpperInvariant(plain) : plain;
            return wanted == native ? '\0' : wanted;
        }

        /// <summary>A lowercase letter that has a distinct uppercase form. µ is excluded (its capital is Greek).</summary>
        public static bool IsCasedLowercase(char c)
        {
            return c != 'µ' && char.IsLower(c) && char.ToUpperInvariant(c) != c;
        }

        /// <summary>The character a key produces for the given modifier state, or '\0' if it is not exactly one character.</summary>
        public static char Translate(int vk, int scanCode, bool shift, bool capsLock, IntPtr layout)
        {
            Array.Clear(KeyState, 0, KeyState.Length);
            if (shift)
            {
                KeyState[NativeMethods.VK_SHIFT] = 0x80;
                KeyState[NativeMethods.VK_LSHIFT] = 0x80;
            }
            if (capsLock)
                KeyState[NativeMethods.VK_CAPITAL] = 0x01;

            int n = NativeMethods.ToUnicodeEx((uint)vk, (uint)scanCode, KeyState, Buffer, Buffer.Length,
                                              NativeMethods.TOUNICODE_NO_STATE_CHANGE, layout);
            return n == 1 ? Buffer[0] : '\0';
        }
    }
}
