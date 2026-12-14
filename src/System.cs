using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace MythicPen
{
    /// <summary>The few Windows calls WPF has no equivalent for.</summary>
    public static class Win
    {
        public const int VK_SHIFT = 0x10;
        const int GWL_EXSTYLE = -20;
        const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window, int id);

        public static bool IsKeyDown(int key) { return (GetAsyncKeyState(key) & 0x8000) != 0; }

        static void SetStyle(IntPtr window, int flag, bool on)
        {
            int style = GetWindowLong(window, GWL_EXSTYLE);
            SetWindowLong(window, GWL_EXSTYLE, on ? style | flag : style & ~flag);
        }

        public static void SetClickThrough(IntPtr window, bool on) { SetStyle(window, WS_EX_TRANSPARENT, on); }
        public static void SetNoActivate(IntPtr window, bool on) { SetStyle(window, WS_EX_NOACTIVATE, on); }
        public static void HideFromAltTab(IntPtr window) { SetStyle(window, WS_EX_TOOLWINDOW, true); }

        public static void BringToTop(IntPtr window)
        {
            const uint NOSIZE = 1, NOMOVE = 2, NOACTIVATE = 0x10;
            SetWindowPos(window, HWND_TOPMOST, 0, 0, 0, 0, NOSIZE | NOMOVE | NOACTIVATE);
        }
    }

    /// <summary>Ctrl+Alt shortcuts that work while any app is in front, and a few plain Ctrl ones borrowed only while drawing.</summary>
    public sealed class Shortcuts : IDisposable
    {
        const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;
        const int WM_HOTKEY = 0x312;
        readonly HwndSource _window;
        readonly Dictionary<int, Action> _actions = new Dictionary<int, Action>();
        readonly List<string> _failed = new List<string>();
        readonly Dictionary<int, KeyValuePair<uint, uint>> _whileDrawing = new Dictionary<int, KeyValuePair<uint, uint>>(); // id: modifiers, key
        bool _drawing;

        public Shortcuts()
        {
            _window = new HwndSource(new HwndSourceParameters("Mythic Pen shortcuts") { WindowStyle = 0, Width = 0, Height = 0 });
            _window.AddHook(OnMessage);
        }

        /// <summary>Shortcuts another app already owns.</summary>
        public IList<string> Failed { get { return _failed; } }

        public void Add(Key key, string label, Action action)
        {
            int id = _actions.Count + 1;
            _actions[id] = action;
            if (!Win.RegisterHotKey(_window.Handle, id, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (uint)KeyInterop.VirtualKeyFromKey(key)))
                _failed.Add("Ctrl+Alt+" + label);
        }

        /// <summary>A Ctrl or Ctrl+Shift shortcut that other apps also use, so it is only taken while Drawing is on.</summary>
        public void AddWhileDrawing(Key key, bool shift, Action action)
        {
            int id = _actions.Count + 1;
            _actions[id] = action;
            _whileDrawing[id] = new KeyValuePair<uint, uint>(MOD_CONTROL | (shift ? MOD_SHIFT : 0) | MOD_NOREPEAT, (uint)KeyInterop.VirtualKeyFromKey(key));
        }

        public bool Drawing
        {
            get { return _drawing; }
            set
            {
                if (value == _drawing) return;
                _drawing = value;
                foreach (KeyValuePair<int, KeyValuePair<uint, uint>> each in _whileDrawing)
                {
                    if (value) Win.RegisterHotKey(_window.Handle, each.Key, each.Value.Key, each.Value.Value);
                    else Win.UnregisterHotKey(_window.Handle, each.Key);
                }
            }
        }

        IntPtr OnMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            Action action;
            if (message == WM_HOTKEY && _actions.TryGetValue(wParam.ToInt32(), out action))
            {
                handled = true;
                action();
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            foreach (int id in _actions.Keys) Win.UnregisterHotKey(_window.Handle, id);
            _window.Dispose();
        }
    }
}
