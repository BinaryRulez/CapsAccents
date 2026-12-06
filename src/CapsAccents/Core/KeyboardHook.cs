using System;
using System.Runtime.InteropServices;
using CapsAccents.Native;

namespace CapsAccents.Core
{
    /// <summary>
    /// Low-level keyboard hook. While enabled and Caps Lock is on, it swallows the keys that Windows would
    /// get wrong and types the right character instead (SendInput, Unicode). Nothing is recorded or stored.
    /// Must be created and used on a thread that pumps messages (the UI thread).
    /// </summary>
    internal sealed class KeyboardHook : IDisposable
    {
        private readonly NativeMethods.LowLevelKeyboardProc _proc;   // kept alive for the garbage collector
        private readonly bool[] _swallowed = new bool[256];            // key-downs we ate: eat the key-up too
        private IntPtr _hook = IntPtr.Zero;

        public KeyboardHook()
        {
            _proc = HookCallback;
        }

        public bool Enabled { get; set; } = true;
        public bool MacMode { get; set; } = true;
        public int LastError { get; private set; }
        public bool IsInstalled { get { return _hook != IntPtr.Zero; } }

        /// <summary>
        /// Installs (or re-installs) the hook. Windows may silently drop a low-level hook that once timed out
        /// (e.g. on a heavily loaded machine), so this is also called periodically. The new hook is in place
        /// before the old one is removed, so no keystroke is missed.
        /// </summary>
        public bool Install()
        {
            IntPtr h = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc,
                                                      NativeMethods.GetModuleHandle(null), 0);
            if (h == IntPtr.Zero)
            {
                LastError = Marshal.GetLastWin32Error();
                return false;
            }
            IntPtr old = _hook;
            _hook = h;
            if (old != IntPtr.Zero)
                NativeMethods.UnhookWindowsHookEx(old);
            return true;
        }

        public void Dispose()
        {
            if (_hook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                try
                {
                    int msg = (int)wParam.ToInt64();
                    int vk = Marshal.ReadInt32(lParam, 0) & 0xFF;
                    int scan = Marshal.ReadInt32(lParam, 4);
                    int flags = Marshal.ReadInt32(lParam, 8);

                    // Ignore simulated keystrokes (ours, remote tools, password managers…).
                    if ((flags & NativeMethods.LLKHF_INJECTED) == 0)
                    {
                        if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                        {
                            bool handled = msg == NativeMethods.WM_KEYDOWN && Enabled
                                           && CapsLockTransformer.IsCandidateKey(vk) && TryTransform(vk, scan);
                            _swallowed[vk] = handled;
                            if (handled)
                                return (IntPtr)1;
                        }
                        else if ((msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP) && _swallowed[vk])
                        {
                            _swallowed[vk] = false;
                            return (IntPtr)1;
                        }
                    }
                }
                catch (Exception)
                {
                    // Never let an exception break the user's keyboard.
                }
            }
            return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private bool TryTransform(int vk, int scan)
        {
            if ((NativeMethods.GetKeyState(NativeMethods.VK_CAPITAL) & 1) == 0)
                return false;                                                   // Caps Lock is off
            if (IsDown(NativeMethods.VK_CONTROL) || IsDown(NativeMethods.VK_MENU)
                || IsDown(NativeMethods.VK_LWIN) || IsDown(NativeMethods.VK_RWIN))
                return false;                                                   // shortcuts and AltGr

            char wanted = CapsLockTransformer.Decide(vk, scan, IsDown(NativeMethods.VK_SHIFT), ForegroundLayout(), MacMode);
            return wanted != '\0' && SendChar(wanted);
        }

        private static bool IsDown(int vk)
        {
            return (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private static IntPtr ForegroundLayout()
        {
            IntPtr window = NativeMethods.GetForegroundWindow();
            uint thread = window != IntPtr.Zero ? NativeMethods.GetWindowThreadProcessId(window, IntPtr.Zero) : 0;
            IntPtr layout = NativeMethods.GetKeyboardLayout(thread);
            return layout != IntPtr.Zero ? layout : NativeMethods.GetKeyboardLayout(0);
        }

        /// <summary>Types one Unicode character. Returns false if Windows refused (e.g. elevated window): the original key then goes through.</summary>
        private static bool SendChar(char c)
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[2];
            inputs[0].type = NativeMethods.INPUT_KEYBOARD;
            inputs[0].u.ki.wVk = 0;
            inputs[0].u.ki.wScan = c;
            inputs[0].u.ki.dwFlags = NativeMethods.KEYEVENTF_UNICODE;
            inputs[1] = inputs[0];
            inputs[1].u.ki.dwFlags = NativeMethods.KEYEVENTF_UNICODE | NativeMethods.KEYEVENTF_KEYUP;
            return NativeMethods.SendInput(2, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT))) == 2;
        }
    }
}
