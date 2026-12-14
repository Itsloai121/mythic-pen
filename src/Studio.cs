using System;
using System.Windows.Media;

namespace MythicPen
{
    public enum Board { None, White, Black }

    /// <summary>What the user has chosen. The overlay and the toolbar both follow this.</summary>
    public sealed class Studio
    {
        public const double MinSize = 1, MaxSize = 40;
        public static readonly Color[] Palette =
        {
            Color.FromRgb(0xE8, 0x3F, 0x4F), Color.FromRgb(0xF5, 0xB9, 0x2E), Color.FromRgb(0x2F, 0xBF, 0x71),
            Color.FromRgb(0x2E, 0x8B, 0xF0), Colors.Black, Colors.White
        };

        readonly InkDocument[] _documents = { new InkDocument(), new InkDocument(), new InkDocument() };

        public event Action Changed;
        public event Action Cleared;

        public Studio()
        {
            Tool = Tool.Cursor;
            LastDrawingTool = Tool.Pen;
            Color = Palette[0];
            Size = 4;
        }

        public Tool Tool { get; private set; }
        public Tool LastDrawingTool { get; private set; }
        public Color Color { get; private set; }
        public double Size { get; private set; }
        public Board Board { get; private set; }
        public bool Fading { get; private set; }
        public InkDocument Document { get { return _documents[(int)Board]; } }

        public void SelectTool(Tool tool)
        {
            Tool = tool;
            if (tool == Tool.Cursor) Board = Board.None;
            else if (tool != Tool.Move) LastDrawingTool = tool;
            Raise();
        }

        public void ToggleBoard(Board board)
        {
            Board = Board == board ? Board.None : board;
            if (Board != Board.None)
            {
                if (Tool == Tool.Cursor) Tool = LastDrawingTool;
                if (Board == Board.Black && Color == Colors.Black) Color = Colors.White;
                else if (Board == Board.White && Color == Colors.White) Color = Colors.Black;
            }
            Raise();
        }

        public void SetColor(Color color) { Color = color; Raise(); }

        public void SetSize(double size)
        {
            size = Math.Max(MinSize, Math.Min(MaxSize, Math.Round(size)));
            if (size == Size) return;
            Size = size;
            Raise();
        }

        public void ToggleFading() { Fading = !Fading; Raise(); }
        public void Undo() { Document.Undo(); }
        public void Redo() { Document.Redo(); }

        public void Clear()
        {
            Document.Clear();
            if (Cleared != null) Cleared();
        }

        /// <summary>Wipes the screen and both boards, and gives the mouse back. Each can still be undone.</summary>
        public void Reset()
        {
            SelectTool(Tool.Cursor); // first, so text still being typed is finished and then wiped with the rest
            foreach (InkDocument document in _documents) document.Clear();
            if (Cleared != null) Cleared();
        }

        void Raise() { if (Changed != null) Changed(); }
    }
}
