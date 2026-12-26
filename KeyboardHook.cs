using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AnimatedScreenSnippets
{
    internal sealed class KeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYUP = 0x0105;

        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int WM_RBUTTONDBLCLK = 0x0206;

        private IntPtr _hookId = IntPtr.Zero;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private readonly HookProc _proc;
        private readonly HookProc _mouseProc;
        private readonly Action<Keys> _onKeyDown;
        private readonly Action<bool> _onAltChanged;
        private readonly Func<bool> _shouldBlockMouse;
        private bool _altDown;
        private bool _disposed;

        public bool MouseLeftButtonDown { get; private set; }

        public KeyboardHook(Action<Keys> onKeyDown, Action<bool> onAltChanged, Func<bool> shouldBlockMouse)
        {
            _onKeyDown = onKeyDown;
            _onAltChanged = onAltChanged;
            _shouldBlockMouse = shouldBlockMouse;
            _proc = HookCallback;
            _mouseProc = MouseHookCallback;
        }

        public void Start()
        {
            if (_hookId != IntPtr.Zero) return;
            IntPtr hMod = IntPtr.Zero;
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    hMod = GetModuleHandle(curModule.ModuleName);
                }
            }
            catch { hMod = IntPtr.Zero; }

            _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, hMod, 0);
            _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);
        }

        public void Stop()
        {
            if (_hookId != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_hookId); } catch { }
                _hookId = IntPtr.Zero;
            }
            if (_mouseHookId != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_mouseHookId); } catch { }
                _mouseHookId = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int msg = (int)wParam;
                    int vkCode = Marshal.ReadInt32(lParam);
                    Keys key = (Keys)vkCode;

                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                    {
                        if (key == Keys.Escape || key == Keys.Enter || key == Keys.Return)
                        {
                            if (_onKeyDown != null) _onKeyDown(key);
                        }

                        if ((key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu) && !_altDown)
                        {
                            _altDown = true;
                            if (_onAltChanged != null) _onAltChanged(true);
                        }
                    }
                    else if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                    {
                        if ((key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu) && _altDown)
                        {
                            _altDown = false;
                            if (_onAltChanged != null) _onAltChanged(false);
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int msg = (int)wParam;
                    if (msg == WM_LBUTTONDOWN) MouseLeftButtonDown = true;
                    else if (msg == WM_LBUTTONUP) MouseLeftButtonDown = false;

                    if (_shouldBlockMouse != null)
                    {
                        if (msg == WM_LBUTTONDOWN || msg == WM_LBUTTONUP || msg == WM_LBUTTONDBLCLK ||
                            msg == WM_RBUTTONDOWN || msg == WM_RBUTTONUP || msg == WM_RBUTTONDBLCLK ||
                            msg == WM_MBUTTONDOWN || msg == WM_MBUTTONUP)
                        {
                            if (_shouldBlockMouse())
                            {
                                return (IntPtr)1; // swallow
                            }
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }

        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
    }
}
