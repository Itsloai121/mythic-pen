using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using GdiBitmap = System.Drawing.Bitmap;
using GdiGraphics = System.Drawing.Graphics;

namespace MythicPen
{
    /// <summary>Takes a picture of the screen, lets the user pick an area, then saves and copies it.</summary>
    public static class Screenshot
    {
        static bool _busy;

        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);

        public static string Folder
        {
            get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Mythic Pen"); }
        }

        /// <param name="report">Message for the user, and the saved file or null.</param>
        public static void Start(Window toolbar, Action<string, string> report)
        {
            if (_busy) return;
            _busy = true;
            bool wasVisible = toolbar.IsVisible;
            toolbar.Hide();

            // Give Windows a moment to repaint without the toolbar.
            DispatcherTimer wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            wait.Tick += delegate
            {
                wait.Stop();
                Action<string, string> finish = (message, file) =>
                {
                    _busy = false;
                    if (wasVisible) toolbar.Show();
                    if (message != null) report(message, file);
                };
                BitmapSource screen;
                try { screen = Grab(); }
                catch (Exception e)
                {
                    finish("Screenshot failed: " + e.Message, null);
                    return;
                }
                AreaPicker picker = new AreaPicker(screen);
                picker.Picked += area =>
                {
                    if (area == null) { finish(null, null); return; }
                    string file;
                    string message = Keep(new CroppedBitmap(screen, area.Value), Folder, DateTime.Now, Clipboard.SetImage, out file);
                    finish(message, file);
                };
                picker.Show();
                picker.Activate();
            };
            wait.Start();
        }

        static BitmapSource Grab()
        {
            System.Drawing.Rectangle all = System.Windows.Forms.SystemInformation.VirtualScreen;
            using (GdiBitmap bitmap = new GdiBitmap(all.Width, all.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
            {
                using (GdiGraphics g = GdiGraphics.FromImage(bitmap))
                    g.CopyFromScreen(all.Location, System.Drawing.Point.Empty, all.Size);
                IntPtr handle = bitmap.GetHbitmap();
                try
                {
                    BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(handle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    source = new FormatConvertedBitmap(source, PixelFormats.Bgr32, null, 0);
                    source.Freeze();
                    return source;
                }
                finally { DeleteObject(handle); }
            }
        }

        /// <summary>Saves and copies. Either can fail on its own, and the message says which.</summary>
        public static string Keep(BitmapSource image, string folder, DateTime now, Action<BitmapSource> copy, out string file)
        {
            bool saved = false, copied = false;
            file = null;
            try
            {
                Directory.CreateDirectory(folder);
                string name = System.IO.Path.Combine(folder, "Mythic Pen " + now.ToString("yyyy-MM-dd HH.mm.ss"));
                string path = name + ".png";
                for (int i = 2; File.Exists(path); i++) path = name + " (" + i + ").png";
                PngBitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using (FileStream stream = new FileStream(path, FileMode.CreateNew)) encoder.Save(stream);
                file = path;
                saved = true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            try { copy(image); copied = true; }
            catch (ExternalException) { } // another app is holding the clipboard
            return saved && copied ? "Saved and copied"
                : saved ? "Saved, but couldn't copy it"
                : copied ? "Copied, but couldn't save it to Pictures"
                : "Couldn't save or copy the screenshot";
        }

        /// <summary>Turns an area on the picker into picture pixels, kept inside the picture.</summary>
        public static Int32Rect ToPixels(Rect area, Size view, int pixelWidth, int pixelHeight)
        {
            double sx = pixelWidth / view.Width, sy = pixelHeight / view.Height;
            int left = Clamp(area.Left * sx, 0, pixelWidth - 1), top = Clamp(area.Top * sy, 0, pixelHeight - 1);
            int right = Clamp(area.Right * sx, left + 1, pixelWidth), bottom = Clamp(area.Bottom * sy, top + 1, pixelHeight);
            return new Int32Rect(left, top, right - left, bottom - top);
        }

        static int Clamp(double value, int low, int high) { return (int)Math.Max(low, Math.Min(high, Math.Round(value))); }

        /// <summary>Shows the frozen screen so the user can drag out an area.</summary>
        sealed class AreaPicker : Window
        {
            readonly BitmapSource _screen;
            readonly System.Windows.Shapes.Path _shade = new System.Windows.Shapes.Path { Fill = new SolidColorBrush(Color.FromArgb(120, 12, 6, 28)) };
            readonly Rectangle _frame = new Rectangle { Stroke = new SolidColorBrush(Color.FromRgb(0xE8, 0xB8, 0x4A)), StrokeThickness = 2, Visibility = Visibility.Hidden };
            readonly Grid _grid = new Grid();
            Point? _start;
            bool _done;

            public event Action<Int32Rect?> Picked;

            public AreaPicker(BitmapSource screen)
            {
                _screen = screen;
                Title = "Mythic Pen screenshot";
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                ShowInTaskbar = false;
                Topmost = true;
                Cursor = Cursors.Cross;
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = SystemParameters.VirtualScreenLeft;
                Top = SystemParameters.VirtualScreenTop;
                Width = SystemParameters.VirtualScreenWidth;
                Height = SystemParameters.VirtualScreenHeight;

                Canvas canvas = new Canvas();
                canvas.Children.Add(_frame);
                Border hint = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x13, 0x30)),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(16, 8, 16, 8),
                    Margin = new Thickness(0, 24, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Top,
                    IsHitTestVisible = false,
                    Child = new TextBlock { Text = "Drag over the area to keep. Enter keeps the whole screen. Esc cancels.", Foreground = Brushes.White, FontSize = 14 }
                };
                _grid.Background = Brushes.Transparent;
                _grid.Children.Add(new Image { Source = screen, Stretch = Stretch.Fill });
                _grid.Children.Add(_shade);
                _grid.Children.Add(canvas);
                _grid.Children.Add(hint);
                Content = _grid;
                SizeChanged += delegate { ShowArea(Rect.Empty); };
                Deactivated += delegate { Finish(null); };
            }

            void ShowArea(Rect area)
            {
                Geometry all = new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight));
                _shade.Data = area.IsEmpty ? all : new CombinedGeometry(GeometryCombineMode.Exclude, all, new RectangleGeometry(area));
                _frame.Visibility = area.IsEmpty ? Visibility.Hidden : Visibility.Visible;
                if (area.IsEmpty) return;
                Canvas.SetLeft(_frame, area.X);
                Canvas.SetTop(_frame, area.Y);
                _frame.Width = area.Width;
                _frame.Height = area.Height;
            }

            void Finish(Int32Rect? area)
            {
                if (_done) return;
                _done = true;
                Close();
                if (Picked != null) Picked(area);
            }

            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
            {
                _start = e.GetPosition(_grid);
                _grid.CaptureMouse();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (_start != null) ShowArea(new Rect(_start.Value, e.GetPosition(_grid)));
            }

            protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
            {
                if (_start == null) return;
                Rect area = new Rect(_start.Value, e.GetPosition(_grid));
                _start = null;
                _grid.ReleaseMouseCapture();
                if (area.Width < 4 || area.Height < 4) { ShowArea(Rect.Empty); return; } // a stray click, let them try again
                Finish(ToPixels(area, _grid.RenderSize, _screen.PixelWidth, _screen.PixelHeight));
            }

            protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { Finish(null); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.Key == Key.Escape) Finish(null);
                else if (e.Key == Key.Enter) Finish(new Int32Rect(0, 0, _screen.PixelWidth, _screen.PixelHeight));
            }
        }
    }
}
