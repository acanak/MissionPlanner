using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MissionPlanner.Hairline
{
    /// <summary>
    /// The names of the pages of a tab control in one row, drawn in the
    /// hairline look above it. The tab control's own row of tabs is put away;
    /// its pages, and what is done with them, stay as they are. When the
    /// names do not fit, the row moves with the wheel or the marks at its ends.
    /// </summary>
    public class HLTabStrip : HLControl
    {
        private readonly TabControl tabs;
        private readonly List<RectangleF> places = new List<RectangleF>();
        private int shift;
        private int hover = -1;
        private const int Mark = 22;

        /// <summary>Puts a row above a tab control which fills what holds it. False when it could not be done.</summary>
        public static bool Attach(TabControl tabs)
        {
            Control holder = tabs.Parent;
            if (holder == null || tabs.Dock != DockStyle.Fill || tabs.Alignment != TabAlignment.Top ||
                holder is TableLayoutPanel || holder is FlowLayoutPanel)
            {
                return false;
            }
            var strip = new HLTabStrip(tabs);
            strip.Dock = DockStyle.Top;
            strip.Height = 34;
            holder.Controls.Add(strip);
            // the row lies above the tab control and under whatever was at the top already
            holder.Controls.SetChildIndex(strip, holder.Controls.GetChildIndex(tabs) + 1);
            try
            {
                tabs.Appearance = TabAppearance.FlatButtons;
                tabs.SizeMode = TabSizeMode.Fixed;
                tabs.ItemSize = new Size(0, 1);
            }
            catch (Exception)
            {
            }
            return true;
        }

        private HLTabStrip(TabControl tabs)
        {
            this.tabs = tabs;
            ContextMenuStrip = tabs.ContextMenuStrip;
            tabs.SelectedIndexChanged += delegate
            {
                Reveal(tabs.SelectedIndex);
                Invalidate();
            };
            tabs.ControlAdded += delegate { Invalidate(); };
            tabs.ControlRemoved += delegate { Invalidate(); };
            tabs.Disposed += delegate { Dispose(); };
        }

        private float Lay()
        {
            places.Clear();
            float x = 6;
            for (int i = 0; i < tabs.TabCount; i++)
            {
                float w = HL.Measure(tabs.TabPages[i].Text, HL.Ui(8.5f), 600).Width + 22;
                places.Add(new RectangleF(x, 0, w, Height));
                x += w;
            }
            return x + 6;
        }

        private bool Over
        {
            get { return Lay() > Width; }
        }

        private int Most
        {
            get { return (int) Math.Max(0, Lay() - (Width - 2 * Mark)); }
        }

        private void Slide(int to)
        {
            shift = Math.Max(0, Math.Min(Most, to));
            Invalidate();
        }

        /// <summary>Brings the name of a page into sight</summary>
        private void Reveal(int index)
        {
            Lay();
            if (index < 0 || index >= places.Count || !Over)
            {
                return;
            }
            RectangleF r = places[index];
            int room = Width - 2 * Mark;
            if (r.Left - shift < 0)
            {
                Slide((int) r.Left - 6);
            }
            else if (r.Right - shift > room)
            {
                Slide((int) (r.Right - room) + 6);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Slide(shift);
        }

        protected override void Draw(Graphics g)
        {
            bool over = Over;
            if (!over)
            {
                shift = 0;
            }
            float left = over ? Mark : 0;
            for (int i = 0; i < places.Count; i++)
            {
                RectangleF r = places[i];
                r.X += left - shift;
                bool shown = i == tabs.SelectedIndex;
                using (var brush = new SolidBrush(shown ? HL.Bright : (i == hover ? HL.Text : HL.Muted)))
                using (var format = new StringFormat())
                {
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    format.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(tabs.TabPages[i].Text, HL.Ui(8.5f), brush, r, format);
                }
                if (shown)
                {
                    HL.Stroke(g, HL.Accent, 2, r.Left + 8, Height - 2, r.Right - 8, Height - 2);
                }
            }
            if (over)
            {
                // the names which run under the marks are covered there
                using (var ground = new SolidBrush(HL.Ground))
                {
                    g.FillRectangle(ground, 0, 0, Mark, Height);
                    g.FillRectangle(ground, Width - Mark, 0, Mark, Height);
                }
                float mid = Height / 2f;
                using (var pen = new Pen(shift > 0 ? HL.Text : HL.Dim, 1.3f))
                {
                    g.DrawLines(pen, new[] {new PointF(13, mid - 5), new PointF(8, mid), new PointF(13, mid + 5)});
                }
                using (var pen = new Pen(shift < Most ? HL.Text : HL.Dim, 1.3f))
                {
                    g.DrawLines(pen,
                        new[] {new PointF(Width - 13, mid - 5), new PointF(Width - 8, mid), new PointF(Width - 13, mid + 5)});
                }
            }
            HL.Stroke(g, HL.Line, 1, 0, Height - 0.5f, Width, Height - 0.5f);
        }

        private int At(Point point)
        {
            bool over = Over;
            if (over && (point.X < Mark || point.X > Width - Mark))
            {
                return -1;
            }
            float x = point.X - (over ? Mark : 0) + shift;
            for (int i = 0; i < places.Count; i++)
            {
                if (x >= places[i].Left && x < places[i].Right)
                {
                    return i;
                }
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int now = At(e.Location);
            if (now != hover)
            {
                hover = now;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            if (Over && e.X < Mark)
            {
                Slide(shift - 120);
                return;
            }
            if (Over && e.X > Width - Mark)
            {
                Slide(shift + 120);
                return;
            }
            int index = At(e.Location);
            if (index >= 0 && index < tabs.TabCount)
            {
                tabs.SelectedIndex = index;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Slide(shift - Math.Sign(e.Delta) * 90);
        }
    }
}
