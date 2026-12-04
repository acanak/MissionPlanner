using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner.Hairline
{
    /// <summary>
    /// The look of the hairline screens: one dark ground, thin lines, one
    /// accent for what is chosen and one for what has been changed. It does
    /// not use the theme tables of the planner, and the controls built on it
    /// are skipped when a theme is applied.
    /// Only plain drawing calls are used (lines, arcs, ellipses, polygons and
    /// text), so the same code draws on Windows, on mono and on the drawing
    /// layer of the Mac and Android builds.
    /// </summary>
    public static class HL
    {
        public static readonly Color Ground = MissionPlanner.Controls.HairlineInk.Ground;
        public static readonly Color Line = MissionPlanner.Controls.HairlineInk.Line;
        public static readonly Color Dim = MissionPlanner.Controls.HairlineInk.Dim;
        public static readonly Color Mid = MissionPlanner.Controls.HairlineInk.Mid;
        public static readonly Color Muted = MissionPlanner.Controls.HairlineInk.Muted;
        public static readonly Color Text = MissionPlanner.Controls.HairlineInk.Text;
        public static readonly Color Bright = MissionPlanner.Controls.HairlineInk.Bright;
        public static readonly Color Accent = MissionPlanner.Controls.HairlineInk.Accent;
        public static readonly Color Amber = MissionPlanner.Controls.HairlineInk.Amber;

        private static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        private static Bitmap scratch;
        private static Graphics scratchGraphics;

        private static Font Cached(string family, float size, FontStyle style)
        {
            string key = family + "|" + size.ToString(CultureInfo.InvariantCulture) + "|" + (int) style;
            Font font;
            if (!fonts.TryGetValue(key, out font))
            {
                font = new Font(family, size, style);
                fonts[key] = font;
            }
            return font;
        }

        /// <summary>The font of labels and text</summary>
        public static Font Ui(float size)
        {
            return Cached("Segoe UI", size, FontStyle.Regular);
        }

        public static Font UiBold(float size)
        {
            return Cached("Segoe UI", size, FontStyle.Bold);
        }

        /// <summary>The font of parameter names and numbers</summary>
        public static Font Mono(float size)
        {
            return Cached("Consolas", size, FontStyle.Regular);
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        }

        /// <summary>The size a text takes when wrapped to a width</summary>
        public static SizeF Measure(string text, Font font, int width)
        {
            text = HLLang.T(text);
            if (string.IsNullOrEmpty(text))
            {
                return SizeF.Empty;
            }
            try
            {
                if (scratchGraphics == null)
                {
                    scratch = new Bitmap(8, 8);
                    scratchGraphics = Graphics.FromImage(scratch);
                }
                return scratchGraphics.MeasureString(text, font, Math.Max(10, width));
            }
            catch (Exception)
            {
                // a rough size, should the text not be measurable on a platform
                float line = font.Size * 1.7f;
                float perLine = Math.Max(1, width / (font.Size * 0.62f));
                return new SizeF(Math.Min(width, text.Length * font.Size * 0.62f), line * (float) Math.Ceiling(text.Length / perLine));
            }
        }

        public static void Text_(Graphics g, string text, Font font, Color color, RectangleF box, StringAlignment across,
            StringAlignment down)
        {
            text = HLLang.T(text);
            if (string.IsNullOrEmpty(text) || box.Width <= 0 || box.Height <= 0)
            {
                return;
            }
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat())
            {
                format.Alignment = across;
                format.LineAlignment = down;
                g.DrawString(text, font, brush, box, format);
            }
        }

        /// <summary>The outline of a rectangle with round corners</summary>
        public static void RoundRect(Graphics g, Color color, float width, RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            using (var pen = new Pen(color, width))
            {
                if (d < 2)
                {
                    g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                    return;
                }
                float rad = d / 2;
                g.DrawArc(pen, r.X, r.Y, d, d, 180, 90);
                g.DrawArc(pen, r.Right - d, r.Y, d, d, 270, 90);
                g.DrawArc(pen, r.Right - d, r.Bottom - d, d, d, 0, 90);
                g.DrawArc(pen, r.X, r.Bottom - d, d, d, 90, 90);
                g.DrawLine(pen, r.X + rad, r.Y, r.Right - rad, r.Y);
                g.DrawLine(pen, r.Right, r.Y + rad, r.Right, r.Bottom - rad);
                g.DrawLine(pen, r.X + rad, r.Bottom, r.Right - rad, r.Bottom);
                g.DrawLine(pen, r.X, r.Y + rad, r.X, r.Bottom - rad);
            }
        }

        public static void FillRoundRect(Graphics g, Color color, RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            float rad = d / 2;
            using (var brush = new SolidBrush(color))
            {
                g.FillRectangle(brush, r.X + rad, r.Y, r.Width - d, r.Height);
                g.FillRectangle(brush, r.X, r.Y + rad, r.Width, r.Height - d);
                g.FillEllipse(brush, r.X, r.Y, d, d);
                g.FillEllipse(brush, r.Right - d, r.Y, d, d);
                g.FillEllipse(brush, r.Right - d, r.Bottom - d, d, d);
                g.FillEllipse(brush, r.X, r.Bottom - d, d, d);
            }
        }

        public static void Stroke(Graphics g, Color color, float width, float x1, float y1, float x2, float y2)
        {
            using (var pen = new Pen(color, width))
            {
                g.DrawLine(pen, x1, y1, x2, y2);
            }
        }

        public static void Dashed(Graphics g, Color color, float x1, float y1, float x2, float y2)
        {
            // drawn as short strokes, not with a pen pattern, so it looks the same everywhere
            float dx = x2 - x1, dy = y2 - y1;
            float length = (float) Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.5f)
            {
                return;
            }
            using (var pen = new Pen(color, 1))
            {
                for (float at = 0; at < length; at += 6)
                {
                    float to = Math.Min(length, at + 3);
                    g.DrawLine(pen, x1 + dx * at / length, y1 + dy * at / length, x1 + dx * to / length,
                        y1 + dy * to / length);
                }
            }
        }

        /// <summary>The ring which marks a value: filled with the ground, stroked in a colour</summary>
        public static void Ring(Graphics g, Color color, float x, float y, float radius)
        {
            using (var brush = new SolidBrush(Ground))
            using (var pen = new Pen(color, 1.5f))
            {
                g.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
                g.DrawEllipse(pen, x - radius, y - radius, radius * 2, radius * 2);
            }
        }

        public static void Dot(Graphics g, Color color, float x, float y, float radius)
        {
            using (var brush = new SolidBrush(color))
            {
                g.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
            }
        }

        /// <summary>Capitals as the language of the screens writes them: i becomes İ and ı becomes I</summary>
        public static string Upper(string text)
        {
            text = HLLang.T(text ?? "");
            // Turkish has its own capitals for i
            return HLLang.Turkish ? text.Replace('i', '\u0130').Replace('\u0131', 'I').ToUpperInvariant() : text.ToUpperInvariant();
        }

        public static string Number(double value, int decimals)
        {
            return value.ToString("F" + Math.Max(0, decimals), CultureInfo.InvariantCulture);
        }

        /// <summary>The decimals a step calls for</summary>
        public static int Decimals(double step)
        {
            return step >= 1 ? 0 : (step >= 0.1 ? 1 : (step >= 0.01 ? 2 : 3));
        }

        public static bool Parse(string text, out double value)
        {
            return double.TryParse((text ?? "").Trim().Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value);
        }
    }

    /// <summary>Base of every hairline control: painted by itself, measured for a width</summary>
    [PreventTheming]
    public class HLControl : Control
    {
        public HLControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = HL.Ground;
            ForeColor = HL.Text;
            Font = HL.Ui(9);
            TabStop = false;
        }

        /// <summary>Lays the control out for a width and returns the height it takes</summary>
        public virtual int Measure(int width)
        {
            return Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            HL.Smooth(e.Graphics);
            Draw(e.Graphics);
        }

        protected virtual void Draw(Graphics g)
        {
        }
    }

    /// <summary>Children one under the other, each as wide as the stack</summary>
    public class HLStack : HLControl
    {
        public int Pad = 0;
        public int Gap = 16;

        protected virtual int TopInset
        {
            get { return Pad; }
        }

        public override int Measure(int width)
        {
            int inner = Math.Max(40, width - Pad * 2);
            int y = TopInset;
            bool any = false;
            foreach (Control child in Controls)
            {
                if (!child.Visible)
                {
                    continue;
                }
                var item = child as HLControl;
                int h = item != null ? item.Measure(inner) : child.Height;
                child.SetBounds(Pad, y, inner, h);
                y += h + Gap;
                any = true;
            }
            return (any ? y - Gap : y) + Pad;
        }
    }

    /// <summary>A plate: a round hairline border, a small title, and what it holds</summary>
    public class HLPlate : HLStack
    {
        public string Title;
        public Color Border = HL.Line;
        public string TagLeft;
        public string TagRight;

        public HLPlate()
        {
            Pad = 20;
            Gap = 0;
        }

        public HLPlate(string title) : this()
        {
            Title = title;
        }

        protected override int TopInset
        {
            get
            {
                bool tags = !string.IsNullOrEmpty(TagLeft) || !string.IsNullOrEmpty(TagRight);
                return string.IsNullOrEmpty(Title) ? (tags ? Pad + 12 : Pad) : Pad + 26;
            }
        }

        protected override void Draw(Graphics g)
        {
            HL.RoundRect(g, Border, 1, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14);
            if (!string.IsNullOrEmpty(Title))
            {
                HL.Text_(g, HL.Upper(Title), HL.Mono(7.5f), HL.Muted, new RectangleF(Pad, Pad - 2, Width - Pad * 2, 18),
                    StringAlignment.Near, StringAlignment.Near);
            }
            if (!string.IsNullOrEmpty(TagLeft))
            {
                HL.Text_(g, TagLeft, HL.Mono(7.5f), HL.Muted, new RectangleF(16, 12, Width / 2f, 16), StringAlignment.Near,
                    StringAlignment.Near);
            }
            if (!string.IsNullOrEmpty(TagRight))
            {
                HL.Text_(g, TagRight, HL.Mono(7.5f), HL.Text, new RectangleF(Width / 2f, 12, Width / 2f - 16, 16),
                    StringAlignment.Far, StringAlignment.Near);
            }
        }
    }

    /// <summary>Children side by side by weight, one under the other when the width is short</summary>
    public class HLColumns : HLControl
    {
        public int Gap = 16;
        public int StackBelow = 760;
        public bool EqualHeight = true;
        private readonly List<float> weights = new List<float>();

        public void Add(Control child, float weight)
        {
            weights.Add(weight);
            Controls.Add(child);
        }

        public override int Measure(int width)
        {
            int n = Controls.Count;
            if (n == 0)
            {
                return 0;
            }
            if (width < StackBelow)
            {
                int y = 0;
                foreach (Control child in Controls)
                {
                    var item = child as HLControl;
                    int h = item != null ? item.Measure(width) : child.Height;
                    child.SetBounds(0, y, width, h);
                    y += h + Gap;
                }
                return y - Gap;
            }
            float total = 0;
            foreach (float w in weights)
            {
                total += w;
            }
            int free = width - Gap * (n - 1);
            int x = 0, tallest = 0;
            var heights = new int[n];
            var widths = new int[n];
            for (int i = 0; i < n; i++)
            {
                widths[i] = i == n - 1 ? width - x : (int) (free * weights[i] / total);
                var item = Controls[i] as HLControl;
                heights[i] = item != null ? item.Measure(widths[i]) : Controls[i].Height;
                tallest = Math.Max(tallest, heights[i]);
                x += widths[i] + Gap;
            }
            x = 0;
            for (int i = 0; i < n; i++)
            {
                Controls[i].SetBounds(x, 0, widths[i], EqualHeight ? tallest : heights[i]);
                x += widths[i] + Gap;
            }
            return tallest;
        }
    }

    /// <summary>Children in a line, wrapping, each at its own width</summary>
    public class HLFlow : HLControl
    {
        public int Gap = 8;
        public int EqualCells = 0;
        public int MinCell = 110;

        public override int Measure(int width)
        {
            int x = 0, y = 0, line = 0;
            int cell = EqualCells > 0 ? Math.Max(MinCell, (width - Gap * (EqualCells - 1)) / EqualCells) : 0;
            foreach (Control child in Controls)
            {
                var item = child as HLControl;
                int w = cell > 0 ? cell : child.Width;
                int h = item != null ? item.Measure(w) : child.Height;
                if (x > 0 && x + w > width)
                {
                    x = 0;
                    y += line + Gap;
                    line = 0;
                }
                child.SetBounds(x, y, w, h);
                x += w + Gap;
                line = Math.Max(line, h);
            }
            return y + line;
        }
    }

    /// <summary>A line or a paragraph of text</summary>
    public class HLText : HLControl
    {
        public Color Color = HL.Muted;
        public Font Face = HL.Ui(9);
        public int Below = 8;
        public int MaxWidth = 560;
        public bool Middle;

        public HLText(string text)
        {
            Text = text;
        }

        public HLText(string text, Color color, Font face) : this(text)
        {
            Color = color;
            Face = face;
        }

        public override int Measure(int width)
        {
            if (string.IsNullOrEmpty(Text))
            {
                return 0;
            }
            return (int) Math.Ceiling(HL.Measure(Text, Face, Math.Min(MaxWidth, width)).Height) + 2 + Below;
        }

        protected override void Draw(Graphics g)
        {
            HL.Text_(g, Text, Face, Color, new RectangleF(0, 0, Math.Min(MaxWidth, Width), Height), StringAlignment.Near,
                Middle ? StringAlignment.Center : StringAlignment.Near);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }
    }

    /// <summary>A name on the left and a value on the right, under a hairline</summary>
    public class HLKeyValue : HLControl
    {
        public string Key;
        public string Value;
        public Color ValueColor = HL.Text;

        public HLKeyValue(string key, string value)
        {
            Key = key;
            Value = value;
        }

        public override int Measure(int width)
        {
            return 40;
        }

        protected override void Draw(Graphics g)
        {
            HL.Stroke(g, HL.Line, 1, 0, 0.5f, Width, 0.5f);
            HL.Text_(g, Key, HL.Ui(9), HL.Muted, new RectangleF(0, 0, Width * 0.6f, Height), StringAlignment.Near,
                StringAlignment.Center);
            HL.Text_(g, Value, HL.Mono(8.5f), ValueColor, new RectangleF(Width * 0.35f, 0, Width * 0.65f, Height),
                StringAlignment.Far, StringAlignment.Center);
        }
    }

    /// <summary>A list which scrolls itself when the wheel is turned over it</summary>
    public interface IHLWheel
    {
        void Wheel(int delta);
    }

    /// <summary>
    /// The part of a page which scrolls. It moves what it holds itself and
    /// shows where the page stands with a thin line at its right edge, so no
    /// scroll bar of the system is drawn.
    /// </summary>
    [MissionPlanner.Utilities.PreventTheming]
    public class HLScrollPanel : Panel, IMessageFilter
    {
        private class Thumb : HLControl
        {
            public HLScrollPanel Owner;
            private bool held;
            private int grab;

            private float Long
            {
                get { return Math.Max(30f, Height * (float) Owner.ClientSize.Height / Math.Max(1, Owner.total)); }
            }

            private float At
            {
                get { return Owner.Most == 0 ? 0 : (Height - Long) * Owner.Offset / (float) Owner.Most; }
            }

            protected override void Draw(Graphics g)
            {
                HL.Stroke(g, held ? HL.Text : HL.Mid, 3, Width / 2f, At + 3, Width / 2f, At + Long - 3);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Y < At || e.Y > At + Long)
                {
                    // a click beside the line moves it there
                    Owner.ScrollTo((int) ((e.Y - Long / 2) / Math.Max(1f, Height - Long) * Owner.Most));
                }
                held = true;
                grab = e.Y - (int) At;
                Invalidate();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (held)
                {
                    Owner.ScrollTo((int) ((e.Y - grab) / Math.Max(1f, Height - Long) * Owner.Most));
                }
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                held = false;
                Invalidate();
            }
        }

        private readonly Thumb thumb = new Thumb();
        private int total;
        public int Offset;
        public event EventHandler Scrolled;

        /// <summary>The width kept free at the right edge for the line</summary>
        public const int Edge = 12;

        public HLScrollPanel()
        {
            BackColor = HL.Ground;
            thumb.Owner = this;
            thumb.Cursor = Cursors.Default;
            Controls.Add(thumb);
        }

        private int Most
        {
            get { return Math.Max(0, total - ClientSize.Height); }
        }

        /// <summary>Tells the height of what is held, after it has been laid out</summary>
        public void Extent(int height)
        {
            total = height;
            Offset = Math.Max(0, Math.Min(Most, Offset));
            thumb.SetBounds(ClientSize.Width - Edge, 0, Edge, ClientSize.Height);
            thumb.Visible = Most > 0;
            thumb.BringToFront();
            thumb.Invalidate();
        }

        public void ScrollTo(int to)
        {
            to = Math.Max(0, Math.Min(Most, to));
            if (to != Offset)
            {
                Offset = to;
                thumb.Invalidate();
                if (Scrolled != null)
                {
                    Scrolled(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollTo(Offset - Math.Sign(e.Delta) * 96);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Application.AddMessageFilter(this);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            Application.RemoveMessageFilter(this);
            base.OnHandleDestroyed(e);
        }

        /// <summary>
        /// The wheel turns the page whichever control the pointer is over. A list
        /// under the pointer which scrolls itself is turned in place of the page.
        /// </summary>
        public bool PreFilterMessage(ref Message m)
        {
            const int WheelMessage = 0x020A;
            if (m.Msg != WheelMessage || IsDisposed || !Visible)
            {
                return false;
            }
            try
            {
                Form form = FindForm();
                if (form == null || Form.ActiveForm != form)
                {
                    return false;
                }
                Point screen = Cursor.Position;
                if (!RectangleToScreen(ClientRectangle).Contains(screen))
                {
                    return false;
                }
                int delta = unchecked((short) ((m.WParam.ToInt64() >> 16) & 0xffff));
                if (delta == 0)
                {
                    return false;
                }
                Control at = this;
                for (int depth = 0; depth < 24; depth++)
                {
                    Control child = at.GetChildAtPoint(at.PointToClient(screen), GetChildAtPointSkip.Invisible);
                    if (child == null)
                    {
                        break;
                    }
                    at = child;
                    var wheel = at as IHLWheel;
                    if (wheel != null)
                    {
                        wheel.Wheel(delta);
                        return true;
                    }
                    if (at is HLScrollPanel)
                    {
                        return false;
                    }
                }
                ScrollTo(Offset - Math.Sign(delta) * 96);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
