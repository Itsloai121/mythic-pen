using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace MythicPen
{
    public enum Tool { Cursor, Move, Pen, Highlighter, Line, Arrow, Rectangle, Ellipse, Text, Eraser }

    /// <summary>Pure geometry used for drawing and for the eraser.</summary>
    public static class Geo
    {
        public static double PointToSegment(Point p, Point a, Point b)
        {
            Vector ab = b - a;
            double lengthSquared = ab.LengthSquared;
            if (lengthSquared == 0) return (p - a).Length;
            double t = Math.Max(0, Math.Min(1, ((p - a) * ab) / lengthSquared));
            return (p - (a + ab * t)).Length;
        }

        public static double SegmentDistance(Point a, Point b, Point c, Point d)
        {
            double d1 = Vector.CrossProduct(b - a, c - a);
            double d2 = Vector.CrossProduct(b - a, d - a);
            double d3 = Vector.CrossProduct(d - c, a - c);
            double d4 = Vector.CrossProduct(d - c, b - c);
            if (d1 * d2 < 0 && d3 * d4 < 0) return 0;
            return Math.Min(
                Math.Min(PointToSegment(a, c, d), PointToSegment(b, c, d)),
                Math.Min(PointToSegment(c, a, b), PointToSegment(d, a, b)));
        }

        /// <summary>Shift behaviour: 45-degree steps for lines, equal sides for boxes.</summary>
        public static Point Constrain(Tool tool, Point start, Point end)
        {
            Vector v = end - start;
            if (tool == Tool.Line || tool == Tool.Arrow)
            {
                double step = Math.PI / 4;
                double angle = Math.Round(Math.Atan2(v.Y, v.X) / step) * step;
                return start + new Vector(Math.Cos(angle), Math.Sin(angle)) * v.Length;
            }
            if (tool == Tool.Rectangle || tool == Tool.Ellipse)
            {
                double side = Math.Max(Math.Abs(v.X), Math.Abs(v.Y));
                return start + new Vector(v.X < 0 ? -side : side, v.Y < 0 ? -side : side);
            }
            return end;
        }

        /// <summary>Tip, then the two back corners of an arrow head.</summary>
        public static Point[] ArrowHead(Point from, Point to, double size)
        {
            Vector direction = to - from;
            double length = direction.Length;
            if (length == 0) return new[] { to, to, to };
            direction.Normalize();
            double head = Math.Min(Math.Max(14, size * 4), length);
            Vector side = new Vector(-direction.Y, direction.X) * (head * 0.45);
            Point back = to - direction * head;
            return new[] { to, back + side, back - side };
        }
    }

    /// <summary>One finished mark. Never changes once made, so undo can share marks freely.</summary>
    public sealed class Mark
    {
        public const double HighlighterOpacity = 0.4;
        static readonly Typeface TextFace = new Typeface("Segoe UI");

        public readonly Tool Kind;
        public readonly Color Color;
        public readonly double Size;
        public readonly Point[] Points;
        public readonly string Text;
        Point[] _outline;
        Rect _bounds = Rect.Empty;

        public Mark(Tool kind, Color color, double size, IList<Point> points, string text = null)
        {
            if (points == null || points.Count == 0) throw new ArgumentException("A mark needs at least one point.");
            Kind = kind;
            Color = color;
            Size = size;
            Points = new Point[points.Count];
            points.CopyTo(Points, 0);
            Text = text;
        }

        public double Opacity { get { return Kind == Tool.Highlighter ? HighlighterOpacity : 1; } }

        public double Thickness { get { return Kind == Tool.Highlighter ? Size * 4 : Size; } }

        /// <summary>The box the mark fills on screen, including the width of its line.</summary>
        public Rect Bounds
        {
            get
            {
                if (_bounds.IsEmpty)
                {
                    if (_outline == null) _outline = BuildOutline();
                    foreach (Point p in _outline) _bounds.Union(p);
                    if (Kind != Tool.Text) _bounds.Inflate(Thickness / 2, Thickness / 2);
                }
                return _bounds;
            }
        }

        public Mark MovedBy(Vector by)
        {
            Point[] moved = new Point[Points.Length];
            for (int i = 0; i < moved.Length; i++) moved[i] = Points[i] + by;
            return new Mark(Kind, Color, Size, moved, Text);
        }

        Point First { get { return Points[0]; } }
        Point Last { get { return Points[Points.Length - 1]; } }

        public static double FontSizeFor(double size) { return 12 + size * 3; }

        FormattedText Format(Brush brush)
        {
            return new FormattedText(Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, TextFace, FontSizeFor(Size), brush, 1.0);
        }

        /// <summary>Opacity is applied by whoever shows the mark, so overlaps inside one stroke stay even.</summary>
        public void Draw(DrawingContext dc)
        {
            Brush brush = new SolidColorBrush(Color);
            brush.Freeze();
            if (Kind == Tool.Text)
            {
                dc.DrawText(Format(brush), First);
                return;
            }
            Pen pen = new Pen(brush, Thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            switch (Kind)
            {
                case Tool.Pen:
                case Tool.Highlighter:
                    if (Points.Length == 1) dc.DrawEllipse(brush, null, First, Thickness / 2, Thickness / 2);
                    else dc.DrawGeometry(null, pen, SmoothPath());
                    break;
                case Tool.Line:
                    dc.DrawLine(pen, First, Last);
                    break;
                case Tool.Arrow:
                    Point[] head = Geo.ArrowHead(First, Last, Size);
                    dc.DrawLine(pen, First, new Point((head[1].X + head[2].X) / 2, (head[1].Y + head[2].Y) / 2));
                    StreamGeometry triangle = new StreamGeometry();
                    using (StreamGeometryContext g = triangle.Open())
                    {
                        g.BeginFigure(head[0], true, true);
                        g.LineTo(head[1], true, true);
                        g.LineTo(head[2], true, true);
                    }
                    triangle.Freeze();
                    dc.DrawGeometry(brush, null, triangle);
                    break;
                case Tool.Rectangle:
                    dc.DrawRectangle(null, pen, new Rect(First, Last));
                    break;
                case Tool.Ellipse:
                    Rect r = new Rect(First, Last);
                    dc.DrawEllipse(null, pen, new Point(r.X + r.Width / 2, r.Y + r.Height / 2), r.Width / 2, r.Height / 2);
                    break;
            }
        }

        /// <summary>Curves through the midpoints, which hides the corners between mouse samples.</summary>
        StreamGeometry SmoothPath()
        {
            StreamGeometry path = new StreamGeometry();
            using (StreamGeometryContext g = path.Open())
            {
                g.BeginFigure(First, false, false);
                for (int i = 1; i < Points.Length - 1; i++)
                {
                    Point middle = new Point((Points[i].X + Points[i + 1].X) / 2, (Points[i].Y + Points[i + 1].Y) / 2);
                    g.QuadraticBezierTo(Points[i], middle, true, true);
                }
                g.LineTo(Last, true, true);
            }
            path.Freeze();
            return path;
        }

        /// <summary>Does an eraser of this radius, moving from a to b, touch the mark?</summary>
        public bool IsTouched(Point a, Point b, double radius)
        {
            if (_outline == null) _outline = BuildOutline();
            if (Kind == Tool.Text)
            {
                Rect box = new Rect(_outline[0], _outline[2]);
                if (box.Contains(a) || box.Contains(b)) return true;
            }
            double reach = radius + (Kind == Tool.Text ? 0 : Thickness / 2);
            if (_outline.Length == 1) return Geo.PointToSegment(_outline[0], a, b) <= reach;
            for (int i = 1; i < _outline.Length; i++)
                if (Geo.SegmentDistance(a, b, _outline[i - 1], _outline[i]) <= reach) return true;
            return false;
        }

        Point[] BuildOutline()
        {
            switch (Kind)
            {
                case Tool.Rectangle:
                    return Corners(new Rect(First, Last));
                case Tool.Text:
                    FormattedText f = Format(Brushes.Black);
                    return Corners(new Rect(First, new Size(f.WidthIncludingTrailingWhitespace, f.Height)));
                case Tool.Arrow:
                    Point[] h = Geo.ArrowHead(First, Last, Size);
                    return new[] { First, Last, h[1], h[2], Last };
                case Tool.Ellipse:
                    Rect r = new Rect(First, Last);
                    Point[] ring = new Point[65];
                    for (int i = 0; i < ring.Length; i++)
                    {
                        double angle = 2 * Math.PI * i / (ring.Length - 1);
                        ring[i] = new Point(
                            r.X + r.Width / 2 * (1 + Math.Cos(angle)),
                            r.Y + r.Height / 2 * (1 + Math.Sin(angle)));
                    }
                    return ring;
                default:
                    return Points;
            }
        }

        static Point[] Corners(Rect r)
        {
            return new[] { r.TopLeft, r.TopRight, r.BottomRight, r.BottomLeft, r.TopLeft };
        }
    }

    /// <summary>The marks on one surface, with undo and redo.</summary>
    public sealed class InkDocument
    {
        const int MaxUndo = 200;
        List<Mark> _marks = new List<Mark>();
        readonly List<List<Mark>> _undo = new List<List<Mark>>();
        readonly Stack<List<Mark>> _redo = new Stack<List<Mark>>();
        bool _eraseRecorded;

        public event Action Changed;

        public IList<Mark> Marks { get { return _marks.AsReadOnly(); } }
        public bool CanUndo { get { return _undo.Count > 0; } }
        public bool CanRedo { get { return _redo.Count > 0; } }

        public void Add(Mark mark)
        {
            Replace(new List<Mark>(_marks) { mark }, true);
        }

        public void Move(Mark mark, Vector by)
        {
            int index = _marks.IndexOf(mark);
            if (index < 0 || by.Length == 0) return;
            List<Mark> next = new List<Mark>(_marks);
            next[index] = mark.MovedBy(by);
            Replace(next, true);
        }

        /// <summary>The mark to pick up at this point: the top one whose line is near, or else a shape around it.</summary>
        public Mark Find(Point p, double radius)
        {
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                Rect near = _marks[i].Bounds;
                near.Inflate(radius, radius);
                if (near.Contains(p) && _marks[i].IsTouched(p, p, radius)) return _marks[i];
            }
            for (int i = _marks.Count - 1; i >= 0; i--)
                if ((_marks[i].Kind == Tool.Rectangle || _marks[i].Kind == Tool.Ellipse) && _marks[i].Bounds.Contains(p)) return _marks[i];
            return null;
        }

        public void Clear()
        {
            if (_marks.Count > 0) Replace(new List<Mark>(), true);
        }

        /// <summary>Call at the start of an eraser drag, so the whole drag is one undo step.</summary>
        public void BeginErase() { _eraseRecorded = false; }

        public void Erase(Point from, Point to, double radius)
        {
            List<Mark> kept = _marks.FindAll(m => !m.IsTouched(from, to, radius));
            if (kept.Count == _marks.Count) return;
            Replace(kept, !_eraseRecorded);
            _eraseRecorded = true;
        }

        public void Undo()
        {
            if (!CanUndo) return;
            List<Mark> previous = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            _redo.Push(_marks);
            Show(previous);
        }

        public void Redo()
        {
            if (!CanRedo) return;
            _undo.Add(_marks);
            Show(_redo.Pop());
        }

        void Replace(List<Mark> next, bool record)
        {
            if (record)
            {
                _undo.Add(_marks);
                if (_undo.Count > MaxUndo) _undo.RemoveAt(0);
                _redo.Clear();
            }
            Show(next);
        }

        void Show(List<Mark> next)
        {
            _marks = next;
            _eraseRecorded = false;
            if (Changed != null) Changed();
        }
    }
}
