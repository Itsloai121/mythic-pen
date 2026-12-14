using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MythicPen
{
    public static partial class Tests
    {
        static int _passed, _failed;

        static void Check(string name, bool ok)
        {
            if (ok) _passed++;
            else { _failed++; Console.WriteLine("FAIL  " + name); }
        }

        static void Near(string name, double expected, double actual)
        {
            Check(name + " (expected " + expected + ", got " + actual + ")", Math.Abs(expected - actual) < 0.001);
        }

        static Point P(double x, double y) { return new Point(x, y); }
        static Mark M(Tool tool, params Point[] points) { return new Mark(tool, Colors.Red, 4, points); }

        [STAThread]
        public static int Main()
        {
            Run("geometry", Geometry);
            Run("erasing", Erasing);
            Run("undo", Undo);
            Run("studio", StudioRules);
            Run("drawing", Drawing);
            Run("fading", Fading);
            Run("moving", Moving);
            Run("reset", Reset);
            RunWindowTests();
            Console.WriteLine(_passed + " passed, " + _failed + " failed");
            return _failed == 0 ? 0 : 1;
        }

        static void Run(string name, Action test)
        {
            try { test(); }
            catch (Exception e) { Check(name + " threw " + e, false); }
        }

        static partial void RunWindowTests();

        static void Geometry()
        {
            Near("crossing segments touch", 0, Geo.SegmentDistance(P(0, 0), P(10, 10), P(0, 10), P(10, 0)));
            Near("parallel segments", 5, Geo.SegmentDistance(P(0, 0), P(10, 0), P(0, 5), P(10, 5)));
            Near("zero-length segment", 5, Geo.SegmentDistance(P(3, 4), P(3, 4), P(0, 0), P(0, 0)));
            Near("line snaps flat", 0, Geo.Constrain(Tool.Line, P(0, 0), P(100, 8)).Y);
            Check("square keeps direction", Geo.Constrain(Tool.Rectangle, P(0, 0), P(-30, 10)) == P(-30, 30));
            Point[] head = Geo.ArrowHead(P(0, 0), P(100, 0), 4);
            Check("arrow tip is at the end", head[0] == P(100, 0));
            Near("arrow head length", 84, head[1].X);
            Check("short arrow head fits", Geo.ArrowHead(P(0, 0), P(5, 0), 4)[1].X >= 0);
        }

        static void Erasing()
        {
            Check("touches stroke", M(Tool.Pen, P(0, 0), P(100, 0)).IsTouched(P(50, 5), P(50, 5), 5));
            Check("misses far stroke", !M(Tool.Pen, P(0, 0), P(100, 0)).IsTouched(P(50, 50), P(50, 50), 5));
            Check("fast drag across a stroke", M(Tool.Pen, P(0, 0), P(100, 0)).IsTouched(P(50, -300), P(50, 300), 5));
            Check("touches dot", M(Tool.Pen, P(10, 10)).IsTouched(P(12, 12), P(12, 12), 5));
            Check("rectangle edge", M(Tool.Rectangle, P(0, 0), P(100, 100)).IsTouched(P(100, 50), P(100, 50), 5));
            Check("rectangle middle is empty", !M(Tool.Rectangle, P(0, 0), P(100, 100)).IsTouched(P(50, 50), P(50, 50), 5));
            Check("ellipse edge", M(Tool.Ellipse, P(0, 0), P(100, 60)).IsTouched(P(50, 60), P(50, 60), 3));
            Check("ellipse corner is empty", !M(Tool.Ellipse, P(0, 0), P(100, 100)).IsTouched(P(0, 0), P(0, 0), 5));
            Mark text = new Mark(Tool.Text, Colors.Red, 4, new[] { P(10, 10) }, "Hello there");
            Check("inside text", text.IsTouched(P(40, 25), P(40, 25), 1));
            Check("away from text", !text.IsTouched(P(40, 200), P(40, 200), 5));
        }

        static void Undo()
        {
            InkDocument doc = new InkDocument();
            doc.Undo(); doc.Redo(); doc.Clear();
            Check("empty document has nothing to undo", !doc.CanUndo);
            for (int i = 0; i < 3; i++) doc.Add(M(Tool.Pen, P(i * 100, 0), P(i * 100, 50)));
            doc.BeginErase();
            doc.Erase(P(0, 20), P(0, 20), 5);
            doc.Erase(P(0, 20), P(100, 20), 5);
            Check("drag erased two", doc.Marks.Count == 1);
            doc.Undo();
            Check("one undo restores the whole drag", doc.Marks.Count == 3);
            doc.Redo();
            Check("redo erases again", doc.Marks.Count == 1);
            doc.Undo(); doc.Clear();
            Check("clear", doc.Marks.Count == 0);
            doc.Undo();
            Check("clear can be undone", doc.Marks.Count == 3);
            doc.Add(M(Tool.Pen, P(0, 0)));
            Check("new mark drops redo", !doc.CanRedo);
            for (int i = 0; i < 500; i++) doc.Add(M(Tool.Pen, P(i, 0)));
            int steps = 0;
            while (doc.CanUndo) { doc.Undo(); steps++; }
            Check("undo history is limited", steps == 200);
        }

        static void StudioRules()
        {
            Studio s = new Studio();
            Check("starts as cursor", s.Tool == Tool.Cursor);
            s.SetSize(500); Near("largest size", 40, s.Size);
            s.SetSize(-5); Near("smallest size", 1, s.Size);
            s.SelectTool(Tool.Arrow);
            s.SelectTool(Tool.Cursor);
            s.SetColor(Colors.Black);
            s.ToggleBoard(Board.Black);
            Check("board picks up the last drawing tool", s.Tool == Tool.Arrow);
            Check("black ink turns white on blackboard", s.Color == Colors.White);
            s.Document.Add(M(Tool.Pen, P(0, 0)));
            s.ToggleBoard(Board.White);
            Check("white ink turns black on whiteboard", s.Color == Colors.Black);
            Check("boards keep their own ink", s.Document.Marks.Count == 0);
            s.SelectTool(Tool.Cursor);
            Check("cursor puts the board away", s.Board == Board.None);
            s.ToggleBoard(Board.Black);
            Check("blackboard ink is still there", s.Document.Marks.Count == 1);
            s.ToggleBoard(Board.Black);
            Check("second press closes the board", s.Board == Board.None);
        }

        static InkSurface Surface(Studio s)
        {
            InkSurface surface = new InkSurface(s);
            surface.Measure(new Size(300, 200));
            surface.Arrange(new Rect(0, 0, 300, 200));
            surface.UpdateLayout();
            return surface;
        }

        static void Drag(InkSurface surface, bool shift, params Point[] points)
        {
            surface.PointerDown(points[0]);
            for (int i = 1; i < points.Length; i++) surface.PointerMove(points[i], shift);
            surface.PointerUp();
        }

        static Color Pixel(InkSurface surface, int x, int y)
        {
            RenderTargetBitmap image = new RenderTargetBitmap(300, 200, 96, 96, PixelFormats.Pbgra32);
            image.Render(surface);
            byte[] b = new byte[4];
            image.CopyPixels(new Int32Rect(x, y, 1, 1), b, 4, 0);
            return Color.FromArgb(b[3], b[2], b[1], b[0]);
        }

        static void Drawing()
        {
            Studio s = new Studio();
            s.SetColor(Colors.Red); s.SetSize(10);
            InkSurface surface = Surface(s);
            Drag(surface, false, P(10, 10), P(50, 50));
            Check("cursor draws nothing", s.Document.Marks.Count == 0);
            Check("cursor mode is fully clear", Pixel(surface, 150, 100).A == 0);

            s.SelectTool(Tool.Pen);
            Check("drawing mode catches clicks", Pixel(surface, 150, 100).A == 1);
            Drag(surface, false, P(20, 20));
            Check("a click leaves a dot", s.Document.Marks.Count == 1 && Pixel(surface, 20, 20).R > 200);
            s.Clear();

            foreach (Tool shape in new[] { Tool.Line, Tool.Arrow, Tool.Rectangle, Tool.Ellipse })
            {
                s.SelectTool(shape);
                Drag(surface, false, P(50, 50));
                Check(shape + " without a drag adds nothing", s.Document.Marks.Count == 0);
                Drag(surface, false, P(50, 50), P(70, 60), P(150, 130));
                Check(shape + " adds one mark", s.Document.Marks.Count == 1);
                bool box = shape == Tool.Rectangle || shape == Tool.Ellipse;
                Check(shape + " is visible", Pixel(surface, 100, box ? 50 : 90).R > 200);
                s.Clear();
            }

            s.SelectTool(Tool.Ellipse);
            Drag(surface, true, P(50, 50), P(150, 70));
            Check("shift makes a circle", s.Document.Marks[0].Points[1] == P(150, 150));
            s.Clear();

            s.SelectTool(Tool.Highlighter);
            Drag(surface, false, P(20, 100), P(200, 100), P(20, 100), P(200, 100));
            byte alpha = Pixel(surface, 100, 100).A;
            Check("highlighter is see-through and even, alpha " + alpha, alpha > 95 && alpha < 110);

            s.SelectTool(Tool.Eraser);
            Drag(surface, false, P(100, 20), P(100, 180));
            Check("eraser removes it", s.Document.Marks.Count == 0);
            s.Undo();
            Check("undo brings it back", s.Document.Marks.Count == 1);
            s.Clear();

            s.SelectTool(Tool.Pen);
            surface.PointerDown(P(10, 10)); surface.PointerMove(P(50, 50), false);
            s.SelectTool(Tool.Line);
            surface.PointerMove(P(90, 90), false); surface.PointerUp();
            Check("switching tool mid-stroke drops the stroke", s.Document.Marks.Count == 0 && !surface.IsDrawing);
            surface.PointerDown(P(10, 10)); surface.PointerMove(P(50, 50), false);
            s.ToggleBoard(Board.White);
            surface.PointerUp();
            Check("switching board mid-stroke drops the stroke", s.Document.Marks.Count == 0);
            Check("whiteboard is solid", Pixel(surface, 150, 100).A == 255);
        }

        static void Moving()
        {
            Studio s = new Studio();
            s.SetColor(Colors.Red); s.SetSize(4);
            InkSurface surface = Surface(s);
            s.Document.Add(M(Tool.Line, P(20, 20), P(80, 20)));
            s.Document.Add(new Mark(Tool.Text, Colors.Blue, 4, new[] { P(100, 100) }, "Hello"));
            s.SelectTool(Tool.Move);

            Drag(surface, false, P(50, 20), P(60, 60), P(70, 120));
            Check("line moves with the pointer", s.Document.Marks[0].Points[0] == P(40, 120) && s.Document.Marks[0].Points[1] == P(100, 120));
            Check("line shows in its new place", Pixel(surface, 60, 120).R > 200 && Pixel(surface, 50, 20).R < 50);
            Check("the other mark stays", s.Document.Marks[1].Points[0] == P(100, 100) && s.Document.Marks.Count == 2);
            Drag(surface, false, P(110, 115), P(150, 45));
            Check("text moves and keeps its words", s.Document.Marks[1].Points[0] == P(140, 30) && s.Document.Marks[1].Text == "Hello");
            s.Undo();
            Check("one undo puts it back", s.Document.Marks[1].Points[0] == P(100, 100));
            s.Redo();
            Check("redo moves it again", s.Document.Marks[1].Points[0] == P(140, 30));
            s.Undo(); s.Undo();
            Check("the line goes back too", s.Document.Marks[0].Points[0] == P(20, 20) && Pixel(surface, 50, 20).R > 200);

            int undoSteps = CountUndo(s);
            Drag(surface, false, P(250, 180), P(200, 150));
            Drag(surface, false, P(50, 20));
            Check("dragging nothing, or only clicking, changes nothing", s.Document.Marks.Count == 2 && CountUndo(s) == undoSteps);
            s.Clear();

            s.Document.Add(M(Tool.Rectangle, P(50, 50), P(150, 150)));
            Drag(surface, false, P(100, 100), P(110, 100));
            Check("a box can be dragged by its middle", s.Document.Marks[0].Points[0] == P(60, 50));
            s.Document.Add(M(Tool.Pen, P(105, 100)));
            Drag(surface, false, P(105, 100), P(105, 120));
            Check("a mark inside a box is picked before the box", s.Document.Marks[1].Points[0] == P(105, 120) && s.Document.Marks[0].Points[0] == P(60, 50));

            surface.PointerDown(P(105, 120)); surface.PointerMove(P(200, 30), false);
            s.SelectTool(Tool.Pen);
            surface.PointerUp();
            Check("switching tool mid-move leaves the mark where it was", s.Document.Marks[1].Points[0] == P(105, 120) && Pixel(surface, 105, 120).R > 200);
            s.SelectTool(Tool.Move);
            surface.PointerDown(P(105, 120)); surface.PointerMove(P(200, 30), false);
            s.Clear();
            surface.PointerMove(P(220, 30), false); surface.PointerUp();
            Check("clearing mid-move does not bring the mark back", s.Document.Marks.Count == 0);

            s.SelectTool(Tool.Arrow); s.SelectTool(Tool.Move); s.SelectTool(Tool.Cursor);
            s.ToggleBoard(Board.White);
            Check("a board opens with a drawing tool, not Move", s.Tool == Tool.Arrow);
        }

        static int CountUndo(Studio s)
        {
            int steps = 0;
            while (s.Document.CanUndo) { s.Undo(); steps++; }
            for (int i = 0; i < steps; i++) s.Redo();
            return steps;
        }

        static void Reset()
        {
            Studio s = new Studio();
            InkSurface surface = Surface(s);
            s.Document.Add(M(Tool.Pen, P(10, 10), P(90, 90)));
            s.ToggleBoard(Board.White); s.Document.Add(M(Tool.Pen, P(10, 10)));
            s.ToggleBoard(Board.Black); s.Document.Add(M(Tool.Pen, P(10, 10)));
            s.ToggleFading();
            Drag(surface, false, P(10, 10), P(90, 90));
            s.Reset();
            Check("reset goes back to the normal mouse", s.Tool == Tool.Cursor && s.Board == Board.None);
            Check("nothing is left on screen", !surface.HasInk && Pixel(surface, 50, 50).A == 0);
            s.ToggleBoard(Board.White);
            Check("whiteboard is empty", s.Document.Marks.Count == 0);
            s.ToggleBoard(Board.Black);
            Check("blackboard is empty", s.Document.Marks.Count == 0);
            s.SelectTool(Tool.Cursor);
            s.Undo();
            Check("undo rescues an accidental reset", s.Document.Marks.Count == 1);
        }

        static void Fading()
        {
            Near("full at first", 1, InkSurface.FadeOpacity(0));
            Near("full until the hold ends", 1, InkSurface.FadeOpacity(1));
            Near("half way", 0.5, InkSurface.FadeOpacity(1.4));
            Near("gone", 0, InkSurface.FadeOpacity(10));
            Studio s = new Studio();
            InkSurface surface = Surface(s);
            s.SelectTool(Tool.Pen); s.ToggleFading();
            Drag(surface, false, P(10, 10), P(90, 90));
            Check("fading ink is not in the document", s.Document.Marks.Count == 0 && surface.FadingCount == 1 && surface.HasInk);
            surface.StepFade(DateTime.UtcNow.AddSeconds(0.9));
            Check("still there just before 1 second", surface.FadingCount == 1);
            surface.StepFade(DateTime.UtcNow.AddSeconds(2));
            Check("gone at 2 seconds", surface.FadingCount == 0 && !surface.HasInk);
            Drag(surface, false, P(10, 10), P(90, 90));
            s.Clear();
            Check("clear removes fading ink", surface.FadingCount == 0);
        }
    }
}
