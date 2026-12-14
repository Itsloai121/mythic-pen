using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace MythicPen
{
    /// <summary>The see-through window over every screen. Holds the ink and the text box while typing.</summary>
    public sealed class OverlayWindow : Window
    {
        readonly Studio _studio;
        readonly Canvas _textLayer = new Canvas();
        readonly IntPtr _handle;
        TextBox _editor;
        InkDocument _editorDocument;
        IntPtr _previousApp;

        public readonly InkSurface Surface;

        /// <summary>Raised when this window may have covered the toolbar.</summary>
        public event Action Raised;

        /// <summary>Raised when the text box opens or closes.</summary>
        public event Action TypingChanged;

        public OverlayWindow(Studio studio)
        {
            _studio = studio;
            Title = "Mythic Pen drawing";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = null;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Stylus.SetIsPressAndHoldEnabled(this, false);

            Surface = new InkSurface(studio);
            Grid grid = new Grid();
            grid.Children.Add(Surface);
            grid.Children.Add(_textLayer);
            Content = grid;
            FitToScreens();

            _handle = new WindowInteropHelper(this).EnsureHandle();
            Win.HideFromAltTab(_handle);
            HwndSource.FromHwnd(_handle).AddHook(OnMessage);

            studio.Changed += Follow;
            Surface.InkChanged += ShowOrHide;
            Activated += delegate { RaiseRaised(); };
            Deactivated += delegate { FinishText(true); }; // switching to another app keeps what was typed
            Follow();
        }

        public bool IsTyping { get { return _editor != null; } }

        /// <summary>Ctrl+Z belongs to the drawing only while a tool is on. Otherwise it is for the app in front, or for the text box.</summary>
        public bool WantsUndoKeys { get { return UndoKeysFor(_studio.Tool, IsTyping); } }
        internal static bool UndoKeysFor(Tool tool, bool typing) { return tool != Tool.Cursor && !typing; }

        public void FitToScreens()
        {
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;
        }

        void Follow()
        {
            if (_editor != null)
            {
                if (_studio.Tool != Tool.Text || _studio.Document != _editorDocument) FinishText(true);
                else StyleEditor();
            }
            Win.SetClickThrough(_handle, _studio.Tool == Tool.Cursor);
            // Typing is the only time a click here may take the keyboard from the app underneath.
            Win.SetNoActivate(_handle, _studio.Tool != Tool.Text);
            ShowOrHide();
        }

        void ShowOrHide()
        {
            bool needed = _studio.Tool != Tool.Cursor || Surface.HasInk;
            if (needed == IsVisible) return;
            if (needed)
            {
                Show();
                RaiseRaised();
            }
            else Hide();
        }

        /// <summary>Windows sends this just before a click brings the window forward: the last chance to see who had the keyboard.</summary>
        IntPtr OnMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEACTIVATE = 0x21;
            if (message == WM_MOUSEACTIVATE)
            {
                IntPtr front = Win.GetForegroundWindow();
                if (front != _handle) _previousApp = front;
            }
            return IntPtr.Zero;
        }

        void RaiseRaised() { if (Raised != null) Raised(); }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (_studio.Tool != Tool.Text) return;
            e.Handled = true;
            if (_editor != null) FinishText(true);
            else BeginText(e.GetPosition(Surface));
        }

        // --- Typing ---

        public void BeginText(Point at)
        {
            _editorDocument = _studio.Document;
            _editor = new TextBox
            {
                AcceptsReturn = true,
                Background = Brushes.Transparent,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xB8, 0x4A)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(0),
                FontFamily = new FontFamily("Segoe UI"),
                MinWidth = 60,
                ContextMenu = null
            };
            StyleEditor();
            Canvas.SetLeft(_editor, at.X - 3);
            Canvas.SetTop(_editor, at.Y - _editor.FontSize * 0.7);
            _editor.PreviewKeyDown += OnEditorKey;
            _editor.InputBindings.Add(new KeyBinding(ApplicationCommands.Redo, Key.Z, ModifierKeys.Control | ModifierKeys.Shift)); // Ctrl+Z is built in
            _textLayer.Children.Add(_editor);
            if (TypingChanged != null) TypingChanged();
            if (!IsVisible) return;

            if (!IsActive) Activate();
            UpdateLayout();
            _editor.Focus();
        }

        void StyleEditor()
        {
            SolidColorBrush ink = new SolidColorBrush(_studio.Color);
            _editor.Foreground = ink;
            _editor.CaretBrush = ink;
            _editor.FontSize = Mark.FontSizeFor(_studio.Size);
        }

        void OnEditorKey(object sender, KeyEventArgs e)
        {
            bool enter = e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0;
            if (!enter && e.Key != Key.Escape) return;
            e.Handled = true;
            FinishText(enter);
        }

        public void FinishText(bool keep)
        {
            if (_editor == null) return;
            TextBox editor = _editor;
            _editor = null; // first, because giving the keyboard back raises Deactivated

            string text = editor.Text.Replace("\r\n", "\n").TrimEnd();
            double left = Canvas.GetLeft(editor) + 3; // 1 for the border, 2 for the gap WPF leaves inside a text box
            double top = Canvas.GetTop(editor) + 1;
            _textLayer.Children.Remove(editor);

            if (IsVisible && _previousApp != IntPtr.Zero && Win.GetForegroundWindow() == _handle) Win.SetForegroundWindow(_previousApp);
            if (keep && text.Trim().Length > 0)
                Surface.Place(new Mark(Tool.Text, ((SolidColorBrush)editor.Foreground).Color, (editor.FontSize - 12) / 3, new[] { new Point(left, top) }, text), _editorDocument);
            if (TypingChanged != null) TypingChanged();
        }

        /// <summary>For the tests, which type without a keyboard.</summary>
        internal TextBox Editor { get { return _editor; } }
    }
}
