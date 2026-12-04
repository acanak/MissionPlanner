using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MissionPlanner.Hairline
{
    /// <summary>Two controls on one line: the first takes the room, the second keeps its width at the right</summary>
    public class HLPair : HLControl
    {
        private readonly Control wide;
        private readonly Control right;
        public int RightWidth = 110;
        public int Tall = 34;

        public HLPair(Control wide, Control right)
        {
            this.wide = wide;
            this.right = right;
            Controls.Add(wide);
            Controls.Add(right);
        }

        public override int Measure(int width)
        {
            int first = Math.Max(40, width - RightWidth - 8);
            wide.SetBounds(0, 0, first, Tall);
            right.SetBounds(first + 8, 0, Math.Max(20, width - first - 8), Tall);
            return Tall;
        }
    }

    /// <summary>
    /// A control of an earlier screen with a small name: above it, or at its
    /// left when Side is set. The control keeps its own height.
    /// </summary>
    public class HLField : HLControl
    {
        private readonly Control inner;
        public string Caption;
        public bool Side;
        public int CaptionWide = 64;

        public HLField(string caption, Control inner, int width)
        {
            Caption = caption ?? "";
            this.inner = inner;
            Width = width;
            inner.Dock = DockStyle.None;
            inner.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            inner.Margin = Padding.Empty;
            Controls.Add(inner);
        }

        public override int Measure(int width)
        {
            if (Side)
            {
                inner.SetBounds(CaptionWide, 0, Math.Max(20, width - CaptionWide), inner.Height);
                return Math.Max(22, inner.Height);
            }
            inner.SetBounds(0, 16, width, inner.Height);
            return 16 + inner.Height;
        }

        protected override void Draw(Graphics g)
        {
            if (Side)
            {
                HL.Text_(g, HL.Upper(Caption), HL.Mono(7.5f), HL.Muted, new RectangleF(0, 0, CaptionWide, Height), StringAlignment.Near,
                    StringAlignment.Center);
            }
            else
            {
                HL.Text_(g, HL.Upper(Caption), HL.Mono(7.5f), HL.Muted, new RectangleF(0, 0, Width + 40, 14), StringAlignment.Near,
                    StringAlignment.Near);
            }
        }
    }

    /// <summary>
    /// What the aircraft has said, the newest at the top: the time small at the
    /// left, the words beside it. Words of trouble are shown in amber.
    /// </summary>
    public class HLLog : HLControl
    {
        private readonly List<KeyValuePair<string, string>> lines = new List<KeyValuePair<string, string>>();
        private readonly List<int> tops = new List<int>();
        private int total;
        private int top;
        private bool held;
        private int grab;
        private const int TimeWide = 74;

        public HLLog()
        {
            TabStop = true;
        }

        /// <summary>Shows these lines; each is a time and the words said then</summary>
        public void Fill(List<KeyValuePair<string, string>> now)
        {
            lines.Clear();
            lines.AddRange(now);
            Lay();
            Invalidate();
        }

        private void Lay()
        {
            tops.Clear();
            int y = 6;
            int room = Math.Max(60, Width - TimeWide - 30);
            foreach (var line in lines)
            {
                tops.Add(y);
                y += Math.Max(22, (int) Math.Ceiling(HL.Measure(line.Value ?? "", HL.Ui(9), room).Height) + 8);
            }
            total = y + 6;
            top = Math.Max(0, Math.Min(Most, top));
        }

        private int Most
        {
            get { return Math.Max(0, total - Height); }
        }

        private float Long
        {
            get { return Math.Max(24f, Height * (float) Height / Math.Max(1, total)); }
        }

        private float At
        {
            get { return Most == 0 ? 0 : (Height - Long) * top / (float) Most; }
        }

        private void To(int to)
        {
            top = Math.Max(0, Math.Min(Most, to));
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private static bool Trouble(string words)
        {
            string lower = (words ?? "").ToLowerInvariant();
            return lower.Contains("fail") || lower.Contains("error") || lower.Contains("prearm") || lower.Contains("critical") ||
                   lower.Contains("bad ") || lower.Contains("crash") || lower.Contains("lost");
        }

        protected override void Draw(Graphics g)
        {
            if (lines.Count == 0)
            {
                HL.Text_(g, "Henüz mesaj yok.", HL.Ui(9), HL.Muted, new RectangleF(14, 10, Width - 28, 20), StringAlignment.Near,
                    StringAlignment.Near);
                return;
            }
            int room = Math.Max(60, Width - TimeWide - 30);
            for (int i = 0; i < lines.Count; i++)
            {
                int y = tops[i] - top;
                int next = (i + 1 < tops.Count ? tops[i + 1] : total - 6) - top;
                if (next < 0)
                {
                    continue;
                }
                if (y > Height)
                {
                    break;
                }
                HL.Text_(g, lines[i].Key, HL.Mono(7.5f), HL.Muted, new RectangleF(12, y + 5, TimeWide, 16), StringAlignment.Near,
                    StringAlignment.Near);
                HL.Text_(g, lines[i].Value ?? "", HL.Ui(9), Trouble(lines[i].Value) ? HL.Amber : HL.Text,
                    new RectangleF(12 + TimeWide, y + 3, room, next - y), StringAlignment.Near, StringAlignment.Near);
                HL.Stroke(g, HL.Line, 1, 12, next - 0.5f, Width - 18, next - 0.5f);
            }
            if (Most > 0)
            {
                HL.Stroke(g, held ? HL.Text : HL.Mid, 3, Width - 6, At + 3, Width - 6, At + Long - 3);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (Most > 0 && e.X >= Width - 14)
            {
                if (e.Y < At || e.Y > At + Long)
                {
                    To((int) ((e.Y - Long / 2) / Math.Max(1f, Height - Long) * Most));
                }
                held = true;
                grab = e.Y - (int) At;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (held)
            {
                To((int) ((e.Y - grab) / Math.Max(1f, Height - Long) * Most));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            held = false;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            To(top - Math.Sign(e.Delta) * 66);
        }
    }
}
