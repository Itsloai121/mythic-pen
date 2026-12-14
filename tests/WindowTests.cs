using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MythicPen
{
    public static partial class Tests
    {
        static partial void RunWindowTests()
        {
            Run("screenshot", Screenshots);
            Run("commands", Commands);
            Run("overlay", Overlay);
            Run("undo keys", UndoKeys);
            Run("pictures", Pictures);
        }

        static void Screenshots()
        {
            Int32Rect r = Screenshot.ToPixels(new Rect(100, 50, 200, 100), new Size(1536, 864), 1920, 1080);
            Check("area scales to pixels", r.X == 125 && Math.Abs(r.Y - 62.5) <= 0.5 && r.Width == 250 && Math.Abs(r.Height - 125) <= 1);
            r = Screenshot.ToPixels(new Rect(-50, -50, 5000, 5000), new Size(1536, 864), 1920, 1080);
            Check("area stays inside the picture", r.X == 0 && r.Y == 0 && r.Width == 1920 && r.Height == 1080);

            string folder = Path.Combine(Path.GetTempPath(), "MythicPenTest-" + Guid.NewGuid());
            BitmapSource image = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgr32, null, new byte[16], 8);
            string first, second;
            DateTime now = new DateTime(2026, 12, 13, 9, 5, 7);
            Check("saved and copied", Screenshot.Keep(image, folder, now, i => { }, out first) == "Saved and copied");
            Check("file name", Path.GetFileName(first) == "Mythic Pen 2026-12-13 09.05.07.png" && new FileInfo(first).Length > 0);
            string message = Screenshot.Keep(image, folder, now, i => { throw new ExternalException(); }, out second);
            Check("busy clipboard is reported", message == "Saved, but couldn't copy it");
            Check("second file does not overwrite the first", second != first && File.Exists(second));
            // A file where the folder should be makes saving impossible.
            message = Screenshot.Keep(image, first, now, i => { }, out second);
            Check("failed save is reported", message == "Copied, but couldn't save it to Pictures" && second == null);
            Directory.Delete(folder, true);
        }

        static void Commands()
        {
            Studio s = new Studio();
            List<Command> commands = App.MakeCommands(s, () => { }, () => { });
            HashSet<string> keys = new HashSet<string>();
            foreach (Command c in commands) Check(c.Name + " has its own key", keys.Add(c.KeyLabel));
            foreach (Command c in commands)
            {
                if (c.Group != "Tools") continue;
                c.Run();
                Check(c.Name + " turns on", c.IsOn());
            }
        }

        static void Overlay()
        {
            Studio s = new Studio();
            OverlayWindow overlay = new OverlayWindow(s);
            Check("hidden when there is nothing to show", !overlay.IsVisible);
            s.Document.Add(M(Tool.Pen, P(0, 0)));
            Check("ink shows in cursor mode", overlay.IsVisible);
            s.Clear();
            Check("hides again when cleared", !overlay.IsVisible);

            overlay.BeginText(P(100, 100));
            overlay.Editor.Text = "Hello\r\nthere  ";
            overlay.Editor.Measure(new Size(500, 500));
            overlay.Editor.Arrange(new Rect(0, 0, 500, 100));
            overlay.Editor.UpdateLayout();
            Rect letter = overlay.Editor.GetRectFromCharacterIndex(0);
            Check("text stays put when finished, first letter at " + letter.TopLeft, Math.Abs(letter.X - 3) < 0.6 && Math.Abs(letter.Y - 1) < 0.6);
            overlay.FinishText(true);
            Check("text is placed", s.Document.Marks.Count == 1 && s.Document.Marks[0].Text == "Hello\nthere");
            s.Clear(); // keeps the window hidden, so the tests never take the keyboard
            overlay.BeginText(P(100, 100));
            overlay.Editor.Text = "   ";
            overlay.FinishText(true);
            Check("blank text adds nothing", s.Document.Marks.Count == 0);
            overlay.BeginText(P(100, 100));
            overlay.Editor.Text = "no";
            overlay.FinishText(false);
            Check("cancelled text adds nothing", s.Document.Marks.Count == 0 && !overlay.IsTyping);
            s.Clear();
            s.SelectTool(Tool.Cursor);
            overlay.BeginText(P(100, 100));
            overlay.Editor.Text = "half typed";
            s.Reset();
            Check("reset also removes text being typed", !overlay.IsTyping && s.Document.Marks.Count == 0 && !overlay.IsVisible);
            overlay.Close();
        }

        /// <summary>True when no program owns the key right now. Uses F24, which no real keyboard shortcut needs.</summary>
        static bool IsFree(uint modifiers)
        {
            if (!Win.RegisterHotKey(IntPtr.Zero, 98, modifiers, 0x87)) return false;
            Win.UnregisterHotKey(IntPtr.Zero, 98);
            return true;
        }

        static void UndoKeys()
        {
            Studio s = new Studio();
            OverlayWindow overlay = new OverlayWindow(s);
            int told = 0;
            overlay.TypingChanged += () => told++;
            Check("cursor mode leaves Ctrl+Z to other apps", !overlay.WantsUndoKeys);
            overlay.BeginText(P(100, 100));
            Check("starting to type is announced", told == 1);
            KeyBinding redo = overlay.Editor.InputBindings.Count == 1 ? overlay.Editor.InputBindings[0] as KeyBinding : null;
            Check("Ctrl+Shift+Z redoes typing", redo != null && redo.Command == ApplicationCommands.Redo && redo.Key == Key.Z && redo.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift));
            overlay.FinishText(false);
            Check("finishing is announced", told == 2);
            overlay.Close();

            // Without a window, so the tests never cover the screen.
            foreach (Tool tool in Enum.GetValues(typeof(Tool)))
            {
                Check(tool + " and Ctrl+Z", OverlayWindow.UndoKeysFor(tool, false) == (tool != Tool.Cursor));
                Check(tool + " leaves Ctrl+Z to the text box while typing", !OverlayWindow.UndoKeysFor(tool, true));
            }

            const uint CTRL = 2, CTRL_SHIFT = 6;
            using (Shortcuts shortcuts = new Shortcuts())
            {
                shortcuts.AddWhileDrawing(Key.F24, false, () => { });
                shortcuts.AddWhileDrawing(Key.F24, true, () => { });
                Check("keys are not taken at first", IsFree(CTRL) && IsFree(CTRL_SHIFT));
                shortcuts.Drawing = true;
                shortcuts.Drawing = true;
                Check("keys are taken while drawing", !IsFree(CTRL) && !IsFree(CTRL_SHIFT));
                shortcuts.Drawing = false;
                Check("keys are given back afterwards", IsFree(CTRL) && IsFree(CTRL_SHIFT));
                shortcuts.Drawing = true;
            }
            Check("keys are given back when the app closes", IsFree(CTRL) && IsFree(CTRL_SHIFT));
        }

        static void Save(FrameworkElement element, string file, Brush behind)
        {
            element.UpdateLayout();
            int w = (int)Math.Ceiling(element.ActualWidth + 16), h = (int)Math.Ceiling(element.ActualHeight + 16);
            DrawingVisual page = new DrawingVisual();
            using (DrawingContext dc = page.RenderOpen())
            {
                dc.DrawRectangle(behind, null, new Rect(0, 0, w, h));
                dc.DrawRectangle(new VisualBrush(element) { Stretch = Stretch.None }, null, new Rect(0, 0, w, h));
            }
            RenderTargetBitmap image = new RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
            image.Render(page);
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (FileStream stream = File.Create(file)) encoder.Save(stream);
        }

        /// <summary>Not a check: draws the toolbar and one of every mark to build\ so a person can look.</summary>
        static void Pictures()
        {
            Studio s = new Studio();
            ToolbarWindow toolbar = new ToolbarWindow(s, App.MakeCommands(s, () => { }, () => { }));
            s.SelectTool(Tool.Pen);
            FrameworkElement root = (FrameworkElement)toolbar.Content;
            root.Measure(new Size(400, 2000));
            root.Arrange(new Rect(root.DesiredSize));
            Save(root, "build\\toolbar.png", Brushes.SlateGray);

            InkSurface surface = new InkSurface(s);
            surface.Measure(new Size(520, 260)); surface.Arrange(new Rect(0, 0, 520, 260));
            List<Point> wave = new List<Point>();
            for (int x = 20; x <= 240; x += 6) wave.Add(P(x, 50 + 25 * Math.Sin(x / 18.0)));
            s.Document.Add(new Mark(Tool.Pen, Studio.Palette[0], 5, wave));
            s.Document.Add(new Mark(Tool.Highlighter, Studio.Palette[1], 6, new[] { P(30, 120), P(130, 122), P(230, 118) }));
            s.Document.Add(new Mark(Tool.Line, Studio.Palette[2], 4, new[] { P(20, 160), P(230, 230) }));
            s.Document.Add(new Mark(Tool.Arrow, Studio.Palette[3], 5, new[] { P(280, 200), P(480, 150) }));
            s.Document.Add(new Mark(Tool.Rectangle, Studio.Palette[0], 4, new[] { P(280, 20), P(380, 100) }));
            s.Document.Add(new Mark(Tool.Ellipse, Studio.Palette[2], 4, new[] { P(400, 20), P(500, 100) }));
            s.Document.Add(new Mark(Tool.Text, Studio.Palette[4], 4, new[] { P(280, 205) }, "Mythic Pen مرحبا"));
            Save(surface, "build\\marks.png", Brushes.White);
            toolbar.Close();
        }
    }
}
