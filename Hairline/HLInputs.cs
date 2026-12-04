using System;
using System.Drawing;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner.Hairline
{
    [PreventTheming]
    public class HLTextBox : TextBox
    {
    }

    /// <summary>A list of choices. A plain flat list box: it is the control which behaves the same on every platform.</summary>
    [PreventTheming]
    public class HLCombo : ComboBox
    {
        private bool changed;

        public HLCombo()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = HL.Ground;
            ForeColor = HL.Text;
            Font = HL.Ui(9);
            Height = 24;
        }

        public bool Changed
        {
            get { return changed; }
            set
            {
                changed = value;
                ForeColor = value ? HL.Amber : HL.Text;
            }
        }
    }

    /// <summary>A number in a round box. The value is taken when the box is left or Enter is pressed; the arrow keys step it.</summary>
    public class HLNumberBox : HLControl
    {
        private readonly HLTextBox box = new HLTextBox();
        private double value;
        private bool changed;
        public double Minimum = 0;
        public double Maximum = 100;
        public double Step = 1;
        public event EventHandler ValueChanged;

        public HLNumberBox()
        {
            Size = new Size(84, 36);
            box.BorderStyle = BorderStyle.None;
            box.BackColor = HL.Ground;
            box.ForeColor = HL.Text;
            box.Font = HL.Mono(9.5f);
            box.TextAlign = HorizontalAlignment.Right;
            box.Leave += delegate { Commit(); };
            box.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Commit();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
                {
                    Commit();
                    Set(value + (e.KeyCode == Keys.Up ? Step : -Step), true);
                    e.Handled = true;
                }
            };
            Controls.Add(box);
            Place();
        }

        public double Value
        {
            get
            {
                // a value which is being typed counts as it stands
                double typed;
                return box.Focused && HL.Parse(box.Text, out typed) ? typed : value;
            }
            set { Set(value, false); }
        }

        public bool Changed
        {
            get { return changed; }
            set
            {
                if (changed != value)
                {
                    changed = value;
                    box.ForeColor = value ? HL.Amber : HL.Text;
                    Invalidate();
                }
            }
        }

        public bool Present
        {
            get { return box.Enabled; }
            set
            {
                box.Enabled = value;
                Invalidate();
            }
        }

        /// <summary>Shows a value read from the aircraft. A value outside the range widens the range.</summary>
        public void Load(double loaded)
        {
            Minimum = Math.Min(Minimum, loaded);
            Maximum = Math.Max(Maximum, loaded);
            Set(loaded, false);
        }

        private void Set(double next, bool notify)
        {
            next = Math.Max(Minimum, Math.Min(Maximum, next));
            // a parameter is a float: six decimals keep all of it, and the value is never rounded to the step
            next = Math.Round(next, 6);
            bool differs = Math.Abs(next - value) > 0.0000005;
            value = next;
            string text = HL.Number(value, HL.Decimals(Step));
            double shown;
            if (!HL.Parse(text, out shown) || Math.Abs(shown - value) > 0.0000005)
            {
                // finer than the step: every digit is shown, so what is written back is what was read
                text = value.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
            }
            box.Text = text;
            if (differs && notify && ValueChanged != null)
            {
                ValueChanged(this, EventArgs.Empty);
            }
        }

        private void Commit()
        {
            double typed;
            if (HL.Parse(box.Text, out typed))
            {
                Set(typed, true);
            }
            else
            {
                Set(value, false);
            }
        }

        private void Place()
        {
            int h = Math.Max(14, box.PreferredHeight);
            box.SetBounds(10, Math.Max(2, (Height - h) / 2), Math.Max(10, Width - 20), h);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Place();
        }

        protected override void Draw(Graphics g)
        {
            HL.RoundRect(g, changed ? HL.Amber : (box.Enabled ? HL.Dim : HL.Line), 1,
                new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10);
        }
    }

    /// <summary>An on-off switch with a label beside it</summary>
    public class HLToggle : HLControl
    {
        private bool on;
        private bool changed;
        public string Sub;
        public bool Divider = true;
        public bool Compact;
        public event EventHandler CheckedChanged;

        public HLToggle(string text, string sub)
        {
            Text = text;
            Sub = sub;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public bool Checked
        {
            get { return on; }
            set
            {
                if (on != value)
                {
                    on = value;
                    Invalidate();
                }
            }
        }

        public bool Changed
        {
            get { return changed; }
            set
            {
                if (changed != value)
                {
                    changed = value;
                    Invalidate();
                }
            }
        }

        public override int Measure(int width)
        {
            return Compact ? 40 : (string.IsNullOrEmpty(Sub) ? 46 : 54);
        }

        private void Flip()
        {
            if (!Enabled)
            {
                return;
            }
            on = !on;
            Invalidate();
            if (CheckedChanged != null)
            {
                CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            Flip();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Flip();
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void Draw(Graphics g)
        {
            if (Divider && !Compact)
            {
                HL.Stroke(g, HL.Line, 1, 0, 0.5f, Width, 0.5f);
            }
            float x = Compact ? (Width - 34) / 2f : 0;
            float y = (Height - 20) / 2f;
            Color tone = !Enabled ? HL.Line : (on ? HL.Accent : HL.Dim);
            HL.RoundRect(g, Focused ? HL.Bright : tone, 1, new RectangleF(x + 0.5f, y + 0.5f, 33, 19), 10);
            HL.Dot(g, tone, x + (on ? 24 : 10), y + 10, 6);
            if (Compact)
            {
                return;
            }
            Color ink = changed ? HL.Amber : (Enabled ? HL.Text : HL.Muted);
            if (string.IsNullOrEmpty(Sub))
            {
                HL.Text_(g, Text, HL.Ui(9), ink, new RectangleF(46, 0, Width - 46, Height), StringAlignment.Near,
                    StringAlignment.Center);
            }
            else
            {
                HL.Text_(g, Text, HL.Ui(9), ink, new RectangleF(46, 8, Width - 46, 18), StringAlignment.Near,
                    StringAlignment.Near);
                HL.Text_(g, Sub, HL.Ui(8), HL.Muted, new RectangleF(46, 27, Width - 46, 18), StringAlignment.Near,
                    StringAlignment.Near);
            }
        }
    }

    /// <summary>A button: an outline, or solid for the one action which matters</summary>
    public class HLButton : HLControl
    {
        public bool Solid;
        private bool selected;
        private bool hover;

        public HLButton(string text)
        {
            Text = text;
            TabStop = true;
            Cursor = Cursors.Hand;
            Height = 40;
            Width = (int) HL.Measure(text, HL.UiBold(9), 600).Width + 38;
        }

        public bool Selected
        {
            get { return selected; }
            set
            {
                selected = value;
                Invalidate();
            }
        }

        public override int Measure(int width)
        {
            return 40;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            // takes the focus, so a number being typed elsewhere is taken first
            Focus();
            base.OnMouseDown(e);
        }

        protected override void Draw(Graphics g)
        {
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color ink;
            if (Solid)
            {
                HL.FillRoundRect(g, hover ? Color.White : HL.Bright, r, 10);
                ink = HL.Ground;
            }
            else
            {
                HL.RoundRect(g, selected ? HL.Accent : (hover || Focused ? HL.Mid : HL.Dim), 1, r, 10);
                ink = selected ? HL.Accent : (Enabled ? HL.Text : HL.Muted);
            }
            HL.Text_(g, Text, Solid ? HL.UiBold(9) : HL.Ui(9), ink, new RectangleF(0, 0, Width, Height), StringAlignment.Center,
                StringAlignment.Center);
        }
    }

    /// <summary>
    /// A parameter: its label and name, a gauge showing where the value sits
    /// in its range, and the number. The gauge can be dragged.
    /// </summary>
    public class HLRow : HLControl
    {
        public readonly HLNumberBox Box = new HLNumberBox();
        public string Sub;
        public string Param;
        public string Unit;
        public double BaseValue = double.NaN;
        private bool dragging;

        public HLRow(string label, string sub, string param, double min, double max, double step, string unit)
        {
            Text = label;
            Sub = sub;
            Param = param;
            Unit = unit;
            Box.Minimum = min;
            Box.Maximum = max;
            Box.Step = step;
            Box.ValueChanged += delegate { Invalidate(); };
            Controls.Add(Box);
        }

        public override int Measure(int width)
        {
            int h = string.IsNullOrEmpty(Sub) ? 58 : 72;
            Box.SetBounds(width - 84 - 38, (h - 36) / 2, 84, 36);
            return h;
        }

        private RectangleF Gauge
        {
            get
            {
                float left = Width * 0.44f, right = Width - 84 - 38 - 18;
                return right - left < 70 ? RectangleF.Empty : new RectangleF(left, 0, right - left, Height);
            }
        }

        private float At(RectangleF gauge, double v)
        {
            double span = Box.Maximum - Box.Minimum;
            double t = span <= 0 ? 0 : Math.Max(0, Math.Min(1, (v - Box.Minimum) / span));
            return gauge.X + 6 + (gauge.Width - 12) * (float) t;
        }

        private void Drag(int x)
        {
            RectangleF gauge = Gauge;
            if (gauge.IsEmpty || !Box.Present)
            {
                return;
            }
            double t = Math.Max(0, Math.Min(1, (x - gauge.X - 6) / (gauge.Width - 12)));
            double v = Box.Minimum + t * (Box.Maximum - Box.Minimum);
            v = Math.Round(v / Box.Step) * Box.Step;
            if (Math.Abs(v - Box.Value) > 0.000001)
            {
                Box.Value = v;
                Invalidate();
                if (Edited != null)
                {
                    Edited(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>Raised when the gauge moved the value; the box raises its own event when typed in</summary>
        public event EventHandler Edited;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            RectangleF gauge = Gauge;
            if (!gauge.IsEmpty && e.X >= gauge.X && e.X <= gauge.Right)
            {
                Focus();
                dragging = true;
                Drag(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
            {
                Drag(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }

        protected override void Draw(Graphics g)
        {
            HL.Stroke(g, HL.Line, 1, 0, 0.5f, Width, 0.5f);
            float textWidth = Width * 0.44f - 8;
            float y = 10;
            HL.Text_(g, Text, HL.Ui(9), Box.Present ? HL.Text : HL.Muted, new RectangleF(0, y, textWidth, 18),
                StringAlignment.Near, StringAlignment.Near);
            y += 18;
            if (!string.IsNullOrEmpty(Sub))
            {
                HL.Text_(g, Sub, HL.Ui(8), HL.Muted, new RectangleF(0, y, textWidth, 16), StringAlignment.Near,
                    StringAlignment.Near);
                y += 15;
            }
            HL.Text_(g, Box.Present ? Param : Param + "  ·  uçakta yok", HL.Mono(7.5f), HL.Muted,
                new RectangleF(0, y + 1, textWidth, 16), StringAlignment.Near, StringAlignment.Near);

            HL.Text_(g, Unit, HL.Mono(7.5f), HL.Muted, new RectangleF(Width - 34, 0, 34, Height), StringAlignment.Near,
                StringAlignment.Center);

            RectangleF gauge = Gauge;
            if (gauge.IsEmpty)
            {
                return;
            }
            float mid = Height / 2f;
            Color tone = !Box.Present ? HL.Dim : (Box.Changed ? HL.Amber : HL.Accent);
            HL.Stroke(g, HL.Dim, 1, gauge.X + 6, mid, gauge.Right - 6, mid);
            for (int k = 0; k <= 4; k++)
            {
                float x = gauge.X + 6 + (gauge.Width - 12) * k / 4f;
                HL.Stroke(g, HL.Dim, 1, x, mid + 3, x, mid + (k == 0 || k == 4 ? 9 : 7));
            }
            if (!double.IsNaN(BaseValue))
            {
                float bx = At(gauge, BaseValue);
                HL.Dashed(g, HL.Mid, bx, mid - 9, bx, mid - 1);
            }
            float vx = At(gauge, Box.Value);
            HL.Stroke(g, tone, 1.5f, gauge.X + 6, mid, vx, mid);
            HL.Ring(g, tone, vx, mid, 5);
        }
    }

    /// <summary>A parameter chosen from a list: its label and name, and the list</summary>
    public class HLChoiceRow : HLControl
    {
        public readonly HLCombo Box = new HLCombo();
        public string Sub;
        public string Param;

        public HLChoiceRow(string label, string sub, string param)
        {
            Text = label;
            Sub = sub;
            Param = param;
            Controls.Add(Box);
        }

        public override int Measure(int width)
        {
            int h = string.IsNullOrEmpty(Sub) ? 58 : 72;
            int w = Math.Max(120, (int) (width * 0.46f));
            Box.SetBounds(width - w, (h - Box.Height) / 2, w, Box.Height);
            return h;
        }

        protected override void Draw(Graphics g)
        {
            HL.Stroke(g, HL.Line, 1, 0, 0.5f, Width, 0.5f);
            float textWidth = Width * 0.52f - 8;
            float y = 10;
            HL.Text_(g, Text, HL.Ui(9), Box.Enabled ? HL.Text : HL.Muted, new RectangleF(0, y, textWidth, 18),
                StringAlignment.Near, StringAlignment.Near);
            y += 18;
            if (!string.IsNullOrEmpty(Sub))
            {
                HL.Text_(g, Sub, HL.Ui(8), HL.Muted, new RectangleF(0, y, textWidth, 16), StringAlignment.Near,
                    StringAlignment.Near);
                y += 15;
            }
            HL.Text_(g, Box.Enabled ? Param : Param + "  ·  uçakta yok", HL.Mono(7.5f), HL.Muted,
                new RectangleF(0, y + 1, textWidth, 16), StringAlignment.Near, StringAlignment.Near);
        }
    }

    /// <summary>Where a servo output is now, on a track from 800 to 2200</summary>
    public class HLBar : HLControl
    {
        private int pwm = -1;

        public int Pwm
        {
            get { return pwm; }
            set
            {
                if (pwm != value)
                {
                    pwm = value;
                    Invalidate();
                }
            }
        }

        protected override void Draw(Graphics g)
        {
            float mid = Height / 2f, left = 4, right = Width - 44;
            if (pwm <= 0)
            {
                HL.Dashed(g, HL.Dim, left, mid, right, mid);
                HL.Text_(g, "—", HL.Mono(8), HL.Muted, new RectangleF(right, 0, 44, Height), StringAlignment.Far,
                    StringAlignment.Center);
                return;
            }
            float centre = (left + right) / 2;
            float x = left + (right - left) * Math.Max(0, Math.Min(1, (pwm - 800) / 1400f));
            HL.Stroke(g, HL.Dim, 1, left, mid, right, mid);
            HL.Stroke(g, HL.Dim, 1, centre, mid - 5, centre, mid + 5);
            HL.Stroke(g, HL.Accent, 1.6f, centre, mid, x, mid);
            HL.Ring(g, HL.Accent, x, mid, 4);
            HL.Text_(g, pwm.ToString(), HL.Mono(8), HL.Text, new RectangleF(right, 0, 44, Height), StringAlignment.Far,
                StringAlignment.Center);
        }
    }

    /// <summary>Rows of controls in columns: fixed widths, and weights which share what is left</summary>
    public class HLGrid : HLControl
    {
        private readonly float[] columns;
        private readonly string[] headers;
        private int rows;
        public int RowHeight = 44;
        public int Gap = 10;
        public int MinWidth = 0;

        /// <param name="columns">a width in pixels, or a negative number for a weight</param>
        public HLGrid(float[] columns, string[] headers)
        {
            this.columns = columns;
            this.headers = headers;
        }

        public void AddRow(params Control[] cells)
        {
            foreach (Control cell in cells)
            {
                Controls.Add(cell);
            }
            rows++;
        }

        private float[] Edges(int width)
        {
            float fixedWidth = Gap * (columns.Length - 1), weight = 0;
            foreach (float c in columns)
            {
                if (c > 0)
                {
                    fixedWidth += c;
                }
                else
                {
                    weight -= c;
                }
            }
            float free = Math.Max(0, Math.Max(width, MinWidth) - fixedWidth);
            var edges = new float[columns.Length + 1];
            float x = 0;
            for (int i = 0; i < columns.Length; i++)
            {
                edges[i] = x;
                x += (columns[i] > 0 ? columns[i] : free * -columns[i] / weight) + Gap;
            }
            edges[columns.Length] = x;
            return edges;
        }

        public override int Measure(int width)
        {
            float[] edges = Edges(width);
            int top = headers != null ? 24 : 0;
            for (int i = 0; i < Controls.Count; i++)
            {
                int row = i / columns.Length, col = i % columns.Length;
                Control cell = Controls[i];
                int w = (int) (edges[col + 1] - edges[col] - Gap);
                int h = cell is HLCombo ? cell.Height : Math.Min(RowHeight - 6, cell is HLNumberBox ? 36 : RowHeight - 6);
                cell.SetBounds((int) edges[col], top + row * RowHeight + (RowHeight - h) / 2, w, h);
            }
            return top + rows * RowHeight;
        }

        protected override void Draw(Graphics g)
        {
            if (headers == null)
            {
                return;
            }
            float[] edges = Edges(Width);
            for (int i = 0; i < headers.Length && i < columns.Length; i++)
            {
                HL.Text_(g, headers[i], HL.Mono(7.5f), HL.Muted, new RectangleF(edges[i], 0, edges[i + 1] - edges[i], 20),
                    StringAlignment.Near, StringAlignment.Near);
            }
        }
    }
}
