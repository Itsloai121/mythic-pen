using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using WF = System.Windows.Forms;

[assembly: AssemblyTitle("Mythic Pen")]
[assembly: AssemblyProduct("Mythic Pen")]
[assembly: AssemblyDescription("Draw over anything on your screen")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace MythicPen
{
    public sealed class App
    {
        const string BoardIcon = "M3,4 L17,4 L17,13 L3,13 Z M10,13 L10,17 M7,17 L13,17";

        readonly Studio _studio = new Studio();
        readonly OverlayWindow _overlay;
        readonly ToolbarWindow _toolbar;
        readonly Shortcuts _shortcuts = new Shortcuts();
        readonly WF.NotifyIcon _tray = new WF.NotifyIcon();
        bool _explainedTray;

        [STAThread]
        public static void Main()
        {
            bool first;
            using (EventWaitHandle wake = new EventWaitHandle(false, EventResetMode.AutoReset, "MythicPen.ShowToolbar", out first))
            {
                // Opening the app twice brings back the toolbar that is already running.
                if (!first) { wake.Set(); return; }
                WF.Application.EnableVisualStyles();
                Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                App pen = new App();
                RegisteredWaitHandle waiting = ThreadPool.RegisterWaitForSingleObject(wake,
                    delegate { app.Dispatcher.BeginInvoke(new Action(pen.ShowToolbar)); }, null, Timeout.Infinite, false);
                app.Run();
                waiting.Unregister(null);
                pen.Close();
            }
        }

        App()
        {
            _overlay = new OverlayWindow(_studio);
            List<Command> commands = MakeCommands(_studio, ToggleToolbar, TakeScreenshot);
            foreach (Command command in commands)
            {
                int failures = _shortcuts.Failed.Count;
                _shortcuts.Add(command.Key, command.KeyLabel, command.Run);
                command.HasShortcut = _shortcuts.Failed.Count == failures;
            }
            _shortcuts.AddWhileDrawing(Key.Z, false, _studio.Undo);
            _shortcuts.AddWhileDrawing(Key.Z, true, _studio.Redo);
            _studio.Changed += FollowUndoKeys;
            _overlay.TypingChanged += FollowUndoKeys;
            _toolbar = new ToolbarWindow(_studio, commands);
            _toolbar.HideRequested += HideToolbar;
            _overlay.Raised += KeepToolbarOnTop;
            _overlay.Surface.InkChanged += _toolbar.Sync;
            SystemEvents.DisplaySettingsChanged += OnScreensChanged;

            _tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            _tray.Text = "Mythic Pen";
            _tray.MouseClick += (sender, e) => { if (e.Button == WF.MouseButtons.Left) ToggleToolbar(); };
            _tray.ContextMenuStrip = new WF.ContextMenuStrip();
            _tray.ContextMenuStrip.Items.Add("Show or hide the toolbar", null, delegate { ToggleToolbar(); });
            _tray.ContextMenuStrip.Items.Add("Open screenshots folder", null, delegate { OpenScreenshots(null); });
            _tray.ContextMenuStrip.Items.Add("Exit Mythic Pen", null, delegate { Application.Current.Shutdown(); });
            _tray.Visible = true;

            ShowToolbar();
            _toolbar.PlaceOnScreen(true);
            if (_shortcuts.Failed.Count > 0)
                _toolbar.SetStatus("Used by another app: " + string.Join(", ", _shortcuts.Failed), null);
        }

        public static List<Command> MakeCommands(Studio s, Action toggleToolbar, Action screenshot)
        {
            return new List<Command>
            {
                ToolCommand(s, Tool.Cursor, "Cursor", "Use your PC normally", Key.C, "C", "M5,3 L5,16 L8.5,12.8 L11,17.5 L13,16.5 L10.6,11.9 L15,11.5 Z"),
                ToolCommand(s, Tool.Move, "Move", "Drag any drawing or text to a new place", Key.V, "V", "M10,2.5 L10,17.5 M2.5,10 L17.5,10 M7.5,5 L10,2.5 L12.5,5 M7.5,15 L10,17.5 L12.5,15 M5,7.5 L2.5,10 L5,12.5 M15,7.5 L17.5,10 L15,12.5"),
                ToolCommand(s, Tool.Pen, "Pen", "Draw freely", Key.P, "P", "M4,16 L5,12 L14,3 L17,6 L8,15 Z M12,5 L15,8"),
                ToolCommand(s, Tool.Highlighter, "Highlighter", "See-through marker", Key.H, "H", "M7,12 L13,3.5 L17,6.5 L11,14.5 L8,14.5 Z M7,12 L6,15 L8,14.5 M3,17.5 L15,17.5"),
                ToolCommand(s, Tool.Line, "Line", "Straight line. Hold Shift for neat angles", Key.L, "L", "M4,16 L16,4"),
                ToolCommand(s, Tool.Arrow, "Arrow", "Arrow. Hold Shift for neat angles", Key.A, "A", "M4,16 L16,4 M9,4 L16,4 L16,11"),
                ToolCommand(s, Tool.Rectangle, "Rectangle", "Rectangle. Hold Shift for a square", Key.R, "R", "M3,5 L17,5 L17,15 L3,15 Z"),
                ToolCommand(s, Tool.Ellipse, "Ellipse", "Ellipse. Hold Shift for a circle", Key.E, "E", "M3,10 A7,5.5 0 1 1 17,10 A7,5.5 0 1 1 3,10 Z"),
                ToolCommand(s, Tool.Text, "Text", "Click, then type. Enter finishes, Shift+Enter adds a line", Key.T, "T", "M4,6 L4,4 L16,4 L16,6 M10,4 L10,16 M7.5,16 L12.5,16"),
                ToolCommand(s, Tool.Eraser, "Eraser", "Removes whole marks", Key.X, "X", "M7.5,16.5 L3.5,12.5 L12,4 L17,9 L9.5,16.5 Z M7.5,8.5 L12.5,13.5 M6,16.5 L17,16.5"),
                new Command { Group = "Actions", Name = "Undo", Hint = "Undo\nCtrl+Z while a tool is on", Key = Key.Z, KeyLabel = "Z", Run = s.Undo, IsEnabled = () => s.Document.CanUndo, Icon = "M8,4 L4,8 L8,12 M4,8 L12,8 A4,4 0 0 1 12,16 L8,16" },
                new Command { Group = "Actions", Name = "Redo", Hint = "Redo\nCtrl+Shift+Z while a tool is on", Key = Key.Y, KeyLabel = "Y", Run = s.Redo, IsEnabled = () => s.Document.CanRedo, Icon = "M12,4 L16,8 L12,12 M16,8 L8,8 A4,4 0 0 0 8,16 L12,16" },
                new Command { Group = "Actions", Name = "Clear", Hint = "Clear this screen or board. Undo brings it back", Key = Key.Back, KeyLabel = "Backspace", Run = s.Clear, Icon = "M4,6 L16,6 M8,6 L8,4 L12,4 L12,6 M5.5,6 L6.5,17 L13.5,17 L14.5,6 M8.7,9 L8.9,14 M11.3,9 L11.1,14" },
                new Command { Group = "Actions", Name = "Fading ink", Hint = "New marks disappear by themselves", Key = Key.F, KeyLabel = "F", Run = s.ToggleFading, IsOn = () => s.Fading, Icon = "M3,13 C5,5 7,5 9,11 M12,13 L12.1,13.1 M14.5,12 L14.6,12.1 M17,10 L17.05,10.05" },
                new Command { Group = "Actions", Name = "Whiteboard", Hint = "Draw on a plain white page", Key = Key.W, KeyLabel = "W", Run = () => s.ToggleBoard(Board.White), IsOn = () => s.Board == Board.White, Icon = BoardIcon },
                new Command { Group = "Actions", Name = "Blackboard", Hint = "Draw on a plain dark page", Key = Key.B, KeyLabel = "B", Run = () => s.ToggleBoard(Board.Black), IsOn = () => s.Board == Board.Black, Icon = BoardIcon, FilledIcon = true },
                new Command { Group = "Actions", Name = "Screenshot", Hint = "Pick an area to save and copy", Key = Key.S, KeyLabel = "S", Run = screenshot, Icon = "M3,7 L3,3 L7,3 M13,3 L17,3 L17,7 M17,13 L17,17 L13,17 M7,17 L3,17 L3,13 M7.5,10 A2.5,2.5 0 1 1 12.5,10 A2.5,2.5 0 1 1 7.5,10 Z" },
                new Command { Group = "Actions", Name = "Reset", Hint = "Wipe every drawing, on the screen and both boards,\nand go back to the normal mouse", Key = Key.N, KeyLabel = "N", Run = s.Reset, Icon = "M15.5,6.5 A6.5,6.5 0 1 0 16.5,10.5 M16,2.5 L16,7 L11.5,7 M8,8.5 L12,12.5 M12,8.5 L8,12.5" },
                // No toolbar button: this one is the toolbar itself.
                new Command { Group = "", Name = "Toolbar", Key = Key.Q, KeyLabel = "Q", Run = toggleToolbar }
            };
        }

        static Command ToolCommand(Studio s, Tool tool, string name, string hint, Key key, string keyLabel, string icon)
        {
            return new Command { Group = "Tools", Name = name, Hint = hint, Key = key, KeyLabel = keyLabel, Icon = icon, Run = () => s.SelectTool(tool), IsOn = () => s.Tool == tool };
        }

        void FollowUndoKeys() { _shortcuts.Drawing = _overlay.WantsUndoKeys; }

        void KeepToolbarOnTop() { if (_toolbar.IsVisible) Win.BringToTop(_toolbar.Handle); }

        void OnScreensChanged(object sender, EventArgs e)
        {
            _overlay.Dispatcher.BeginInvoke(new Action(delegate
            {
                _overlay.FitToScreens();
                _toolbar.PlaceOnScreen(false);
            }));
        }

        void ShowToolbar()
        {
            _toolbar.Show();
            KeepToolbarOnTop();
        }

        void HideToolbar()
        {
            _studio.SelectTool(Tool.Cursor); // never leave someone drawing with no visible way out
            _toolbar.Hide();
            if (_explainedTray) return;
            _explainedTray = true;
            Balloon("Mythic Pen is still running. Click this icon or press Ctrl+Alt+Q to bring it back.");
        }

        void ToggleToolbar()
        {
            if (_toolbar.IsVisible) HideToolbar();
            else ShowToolbar();
        }

        void Balloon(string text) { _tray.ShowBalloonTip(4000, "Mythic Pen", text, WF.ToolTipIcon.None); }

        void TakeScreenshot()
        {
            _overlay.FinishText(true);
            Screenshot.Start(_toolbar, (message, file) =>
            {
                KeepToolbarOnTop();
                _toolbar.SetStatus(message, file == null ? (Action)null : () => OpenScreenshots(file));
                if (!_toolbar.IsVisible) Balloon(message);
            });
        }

        static void OpenScreenshots(string file)
        {
            if (file != null && File.Exists(file)) { Process.Start("explorer.exe", "/select,\"" + file + "\""); return; }
            Directory.CreateDirectory(Screenshot.Folder);
            Process.Start("explorer.exe", "\"" + Screenshot.Folder + "\"");
        }

        void Close()
        {
            SystemEvents.DisplaySettingsChanged -= OnScreensChanged;
            _shortcuts.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
        }
    }
}
