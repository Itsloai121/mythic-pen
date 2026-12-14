using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace MythicPen
{
    /// <summary>Shows the marks and turns pointer movement into new ones.</summary>
    public sealed class InkSurface : FrameworkElement
    {
        public const double FadeHold = 1, FadeOut = 0.8;
        const double GrabRadius = 8;

        readonly Studio _studio;
        readonly VisualCollection _children;
        readonly ContainerVisual _markLayer = new ContainerVisual();
        readonly ContainerVisual _fadeLayer = new ContainerVisual();
        readonly DrawingVisual _background = new DrawingVisual();
        readonly DrawingVisual _live = new DrawingVisual();
        readonly Dictionary<Mark, DrawingVisual> _visuals = new Dictionary<Mark, DrawingVisual>();
        readonly List<DateTime> _fadeBorn = new List<DateTime>(); // matches _fadeLayer.Children by index
        readonly DispatcherTimer _fadeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        InkDocument _document;
        Tool _tool;
        List<Point> _gesture;
        Point _pointer;
        bool _pointerInside;
        Mark _target; // with the Move tool: the mark under the pointer, or being dragged

        /// <summary>Raised when ink appears or disappears, so the window can hide when empty.</summary>
        public event Action InkChanged;

        public InkSurface(Studio studio)
        {
            _studio = studio;
            _children = new VisualCollection(this);
            _children.Add(_background);
            _children.Add(_markLayer);
            _children.Add(_fadeLayer);
            _children.Add(_live);
            _fadeTimer.Tick += delegate { StepFade(DateTime.UtcNow); };
            studio.Changed += Follow;
            studio.Cleared += ClearFading;
            SizeChanged += delegate { DrawBackground(); };
            _document = studio.Document;
            _document.Changed += ShowMarks;
            Follow();
        }

        public bool HasInk { get { return _document.Marks.Count > 0 || _fadeBorn.Count > 0; } }
        public bool IsDrawing { get { return _gesture != null; } }
        public int FadingCount { get { return _fadeBorn.Count; } }
        double EraserRadius { get { return 6 + _studio.Size; } }

        protected override int VisualChildrenCount { get { return _children.Count; } }
        protected override Visual GetVisualChild(int index) { return _children[index]; }
        protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }

        void Follow()
        {
            bool documentChanged = _document != _studio.Document;
            if (documentChanged || _tool != _studio.Tool) CancelGesture();
            _tool = _studio.Tool;
            if (documentChanged)
            {
                _document.Changed -= ShowMarks;
                _document = _studio.Document;
                _document.Changed += ShowMarks;
                ClearFading();
                ShowMarks();
            }
            _target = null;
            Cursor = _tool == Tool.Cursor || _tool == Tool.Move ? Cursors.Arrow
                : _tool == Tool.Text ? Cursors.IBeam
                : _tool == Tool.Eraser ? Cursors.None
                : _tool == Tool.Pen || _tool == Tool.Highlighter ? Cursors.Pen
                : Cursors.Cross;
            DrawBackground();
            DrawLive();
        }

        void DrawBackground()
        {
            using (DrawingContext dc = _background.RenderOpen())
            {
                // Windows sends clicks straight through fully clear pixels, so drawing mode needs a trace of colour.
                Color fill = _studio.Board == Board.White ? Color.FromRgb(0xFC, 0xFC, 0xFA)
                    : _studio.Board == Board.Black ? Color.FromRgb(0x16, 0x1A, 0x1D)
                    : Color.FromArgb(_studio.Tool == Tool.Cursor ? (byte)0 : (byte)1, 0, 0, 0);
                if (fill.A > 0) dc.DrawRectangle(new SolidColorBrush(fill), null, new Rect(RenderSize));
            }
        }

        static DrawingVisual MakeVisual(Mark mark)
        {
            DrawingVisual visual = new DrawingVisual { Opacity = mark.Opacity };
            using (DrawingContext dc = visual.RenderOpen()) mark.Draw(dc);
            return visual;
        }

        void ShowMarks()
        {
            HashSet<Mark> current = new HashSet<Mark>(_document.Marks);
            foreach (Mark known in new List<Mark>(_visuals.Keys))
                if (!current.Contains(known)) _visuals.Remove(known);
            if (_target != null && !current.Contains(_target)) { _target = null; DrawLive(); }
            _markLayer.Children.Clear();
            foreach (Mark mark in _document.Marks)
            {
                DrawingVisual visual;
                if (!_visuals.TryGetValue(mark, out visual)) _visuals[mark] = visual = MakeVisual(mark);
                _markLayer.Children.Add(visual);
            }
            RaiseInkChanged();
        }

        /// <summary>Adds a finished mark to a document, or to the fading layer when fading ink is on.</summary>
        public void Place(Mark mark, InkDocument document)
        {
            if (!_studio.Fading) { document.Add(mark); return; }
            ContainerVisual holder = new ContainerVisual();
            holder.Children.Add(MakeVisual(mark));
            _fadeLayer.Children.Add(holder);
            _fadeBorn.Add(DateTime.UtcNow);
            _fadeTimer.Start();
            RaiseInkChanged();
        }

        public static double FadeOpacity(double age)
        {
            return Math.Max(0, Math.Min(1, 1 - (age - FadeHold) / FadeOut));
        }

        public void StepFade(DateTime now)
        {
            for (int i = _fadeBorn.Count - 1; i >= 0; i--)
            {
                ContainerVisual holder = (ContainerVisual)_fadeLayer.Children[i];
                double opacity = FadeOpacity((now - _fadeBorn[i]).TotalSeconds);
                if (opacity > 0)
                {
                    if (holder.Opacity != opacity) holder.Opacity = opacity;
                    continue;
                }
                _fadeBorn.RemoveAt(i);
                _fadeLayer.Children.RemoveAt(i);
            }
            if (_fadeBorn.Count > 0) return;
            _fadeTimer.Stop();
            RaiseInkChanged();
        }

        void ClearFading()
        {
            if (_fadeBorn.Count == 0) return;
            _fadeBorn.Clear();
            _fadeLayer.Children.Clear();
            _fadeTimer.Stop();
            RaiseInkChanged();
        }

        void RaiseInkChanged() { if (InkChanged != null) InkChanged(); }

        // --- Pointer input. Public so the tests can draw without a mouse. ---

        public void PointerDown(Point p)
        {
            if (_tool == Tool.Cursor || _tool == Tool.Text) return;
            _pointer = p;
            if (_tool == Tool.Move)
            {
                Aim(p);
                if (_target == null) return;
            }
            _gesture = new List<Point> { p };
            if (_tool == Tool.Eraser)
            {
                _document.BeginErase();
                _document.Erase(p, p, EraserRadius);
            }
            DrawLive();
        }

        public void PointerMove(Point p, bool constrain)
        {
            Point previous = _pointer;
            _pointer = p;
            if (_gesture != null)
            {
                if (_tool == Tool.Eraser) _document.Erase(previous, p, EraserRadius);
                else if (_tool == Tool.Move) SetDragOffset(p - _gesture[0]);
                else if (_tool == Tool.Pen || _tool == Tool.Highlighter)
                {
                    if ((p - _gesture[_gesture.Count - 1]).Length < 1) return;
                    _gesture.Add(p);
                }
                else
                {
                    Point end = constrain ? Geo.Constrain(_tool, _gesture[0], p) : p;
                    if (_gesture.Count == 1) _gesture.Add(end);
                    else _gesture[1] = end;
                }
            }
            else if (_tool == Tool.Move) Aim(p);
            if (_gesture != null || _tool == Tool.Eraser) DrawLive();
        }

        public void PointerUp()
        {
            if (_tool == Tool.Move && _gesture != null)
            {
                Mark moved = _target;
                Vector by = _pointer - _gesture[0];
                CancelGesture();
                if (moved != null) _document.Move(moved, by);
                Aim(_pointer);
                return;
            }
            Mark mark = LiveMark();
            _gesture = null;
            if (mark != null) Place(mark, _document);
            DrawLive();
        }

        /// <summary>Finds the mark under the pointer and outlines it, so it is clear what a drag will move.</summary>
        void Aim(Point p)
        {
            Mark found = _document.Find(p, GrabRadius);
            if (found == _target) return;
            _target = found;
            Cursor = found == null ? Cursors.Arrow : Cursors.SizeAll;
            DrawLive();
        }

        /// <summary>Slides the mark's picture while dragging. The document changes once, when the drag ends.</summary>
        void SetDragOffset(Vector by)
        {
            DrawingVisual visual;
            if (_target != null && _visuals.TryGetValue(_target, out visual)) visual.Offset = by;
        }

        void CancelGesture()
        {
            SetDragOffset(new Vector());
            _gesture = null;
            if (IsMouseCaptured) ReleaseMouseCapture();
        }

        Mark LiveMark()
        {
            if (_gesture == null || _tool == Tool.Eraser || _tool == Tool.Move) return null;
            bool freehand = _tool == Tool.Pen || _tool == Tool.Highlighter;
            if (!freehand && (_gesture.Count < 2 || (_gesture[1] - _gesture[0]).Length < 3)) return null;
            return new Mark(_tool, _studio.Color, _studio.Size, _gesture);
        }

        void DrawLive()
        {
            using (DrawingContext dc = _live.RenderOpen())
            {
                _live.Opacity = 1;
                if (_tool == Tool.Eraser && (_pointerInside || _gesture != null))
                {
                    dc.DrawEllipse(null, new Pen(Brushes.White, 3), _pointer, EraserRadius, EraserRadius);
                    dc.DrawEllipse(null, new Pen(Brushes.Black, 1), _pointer, EraserRadius, EraserRadius);
                    return;
                }
                if (_tool == Tool.Move && _target != null)
                {
                    Rect box = _target.Bounds;
                    box.Inflate(5, 5);
                    if (_gesture != null) box.Offset(_pointer - _gesture[0]);
                    Pen dashes = new Pen(new SolidColorBrush(Color.FromRgb(0xE8, 0xB8, 0x4A)), 1.5) { DashStyle = DashStyles.Dash };
                    dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(150, 0x1C, 0x13, 0x30)), 1.5), box, 4, 4);
                    dc.DrawRoundedRectangle(null, dashes, box, 4, 4);
                    return;
                }
                Mark mark = LiveMark();
                if (mark == null) return;
                _live.Opacity = mark.Opacity;
                mark.Draw(dc);
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (_tool == Tool.Cursor || _tool == Tool.Text) return;
            PointerDown(e.GetPosition(this));
            if (_gesture != null) CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _pointerInside = true;
            // This window never takes the keyboard, so WPF cannot tell us about Shift.
            PointerMove(e.GetPosition(this), Win.IsKeyDown(Win.VK_SHIFT));
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _pointerInside = false;
            if (_gesture == null) _target = null;
            DrawLive();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (IsMouseCaptured) ReleaseMouseCapture();
        }

        /// <summary>The one place a mouse gesture ends, including when Windows takes the mouse away.</summary>
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (_gesture != null) PointerUp();
        }

        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseRightButtonUp(e);
            _studio.SelectTool(Tool.Cursor);
            e.Handled = true;
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            _studio.SetSize(_studio.Size + Math.Sign(e.Delta));
        }
    }
}
