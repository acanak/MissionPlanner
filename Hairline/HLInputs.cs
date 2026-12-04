using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner.Hairline
{
    [PreventTheming]
    public class HLTextBox : TextBox
    {
    }

    /// <summary>The list which drops down under a hairline list box: a small window drawn in the same look</summary>
    [PreventTheming]
    internal class HLDropForm : Form
    {
        /// <summary>The rows of the list, drawn here, with a thin line at the right when there are more than fit</summary>
        private class Rows : HLControl
        {
            public const int Row = 26;
            public string[] Texts = new string[0];
            public int Selected = -1;
            public Action<int> Picked;
            public Action Cancelled;
            private int hover = -1;
            private int top;
            private bool held;
            private int grab;

            public Rows()
            {
                TabStop = true;
            }

            private int Most
            {
                get { return Math.Max(0, Texts.Length * Row - Height); }
            }

            private float Long
            {
                get { return Math.Max(24f, Height * (float) Height / Math.Max(1, Texts.Length * Row)); }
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

            /// <summary>Brings a row into sight</summary>
            public void Reveal(int index)
            {
                if (index < 0)
                {
                    return;
                }
                if (index * Row < top)
                {
                    To(index * Row);
                }
                else if ((index + 1) * Row > top + Height)
                {
                    To((index + 1) * Row - Height);
                }
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                Reveal(Selected);
            }

            protected override void Draw(Graphics g)
            {
                for (int i = Math.Max(0, top / Row); i < Texts.Length && i * Row - top < Height; i++)
                {
                    float y = i * Row - top;
                    bool on = i == Selected || i == hover;
                    if (on)
                    {
                        using (var back = new SolidBrush(HL.Line))
                        {
                            g.FillRectangle(back, 0, y, Width, Row);
                        }
                    }
                    HL.Text_(g, Texts[i], HL.Ui(9), i == Selected ? HL.Bright : HL.Text, new RectangleF(10, y, Width - 24, Row),
                        StringAlignment.Near, StringAlignment.Center);
                }
                if (Most > 0)
                {
                    HL.Stroke(g, held ? HL.Text : HL.Mid, 3, Width - 5.5f, At + 3, Width - 5.5f, At + Long - 3);
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (Most > 0 && e.X >= Width - 12)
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
                    return;
                }
                int over = (e.Y + top) / Row;
                if (over != hover)
                {
                    hover = over;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hover = -1;
                Invalidate();
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (held)
                {
                    held = false;
                    Invalidate();
                    return;
                }
                int index = (e.Y + top) / Row;
                if (e.Button == MouseButtons.Left && index >= 0 && index < Texts.Length && Picked != null)
                {
                    Picked(index);
                }
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                To(top - Math.Sign(e.Delta) * Row * 3);
            }

            protected override bool IsInputKey(Keys keyData)
            {
                return keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Enter || keyData == Keys.Escape ||
                       base.IsInputKey(keyData);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
                {
                    Selected = Math.Max(0, Math.Min(Texts.Length - 1, Selected + (e.KeyCode == Keys.Down ? 1 : -1)));
                    Reveal(Selected);
                    Invalidate();
                }
                else if (e.KeyCode == Keys.Enter && Selected >= 0 && Picked != null)
                {
                    Picked(Selected);
                }
                else if (e.KeyCode == Keys.Escape && Cancelled != null)
                {
                    Cancelled();
                }
            }
        }

        private readonly Rows rows = new Rows();
        private readonly Action<int> chosen;
        private bool done;

        private HLDropForm(string[] texts, int selected, Action<int> chosen)
        {
            this.chosen = chosen;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = HL.Dim;
            Padding = new Padding(1);

            rows.Dock = DockStyle.Fill;
            rows.Texts = texts;
            rows.Selected = selected >= 0 && selected < texts.Length ? selected : -1;
            rows.Picked = Pick;
            rows.Cancelled = Close;
            Controls.Add(rows);
            Deactivate += delegate
            {
                if (!done)
                {
                    done = true;
                    Close();
                }
            };
        }

        private void Pick(int index)
        {
            if (done)
            {
                return;
            }
            done = true;
            Close();
            chosen(index);
        }

        /// <summary>Drops a list under a control, or over it when there is no room under</summary>
        public static void Drop(Control anchor, string[] texts, int selected, int minWidth, Action<int> chosen)
        {
            if (texts.Length == 0)
            {
                return;
            }
            var form = new HLDropForm(texts, selected, chosen);
            int width = Math.Max(anchor.Width, minWidth);
            foreach (string text in texts)
            {
                width = Math.Max(width, (int) HL.Measure(text, HL.Ui(9), 900).Width + 30);
            }
            int height = Math.Min(texts.Length, 14) * 26 + 2;
            Point at = anchor.PointToScreen(new Point(0, anchor.Height + 2));
            try
            {
                Rectangle screen = Screen.FromControl(anchor).WorkingArea;
                if (at.Y + height > screen.Bottom)
                {
                    at.Y = anchor.PointToScreen(Point.Empty).Y - height - 2;
                }
                if (at.X + width > screen.Right)
                {
                    at.X = screen.Right - width;
                }
            }
            catch (Exception)
            {
            }
            form.Bounds = new Rectangle(at.X, at.Y, width, height);
            Form owner = anchor.FindForm();
            if (owner != null)
            {
                form.Show(owner);
            }
            else
            {
                form.Show();
            }
            form.rows.Focus();
        }
    }

    /// <summary>
    /// A list of choices, drawn as a round box with a chevron. The list
    /// drops down in the same look. The arrow keys step through the choices.
    /// </summary>
    public class HLCombo : HLControl
    {
        public readonly List<object> Items = new List<object>();
        private int selected = -1;
        private bool changed;
        public int Radius = 10;
        public float FaceSize = 9;
        public event EventHandler SelectedIndexChanged;

        /// <summary>False for a parameter the aircraft does not have: drawn dim and not to be opened</summary>
        public bool Available = true;

        public HLCombo()
        {
            Height = 36;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public int SelectedIndex
        {
            get { return selected; }
            set { Select(value, false); }
        }

        public object SelectedItem
        {
            get { return selected >= 0 && selected < Items.Count ? Items[selected] : null; }
            set { Select(Items.IndexOf(value), false); }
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

        /// <summary>What the box shows; a list of another control gives its own text here</summary>
        protected virtual string Shown
        {
            get { return SelectedItem == null ? "" : SelectedItem.ToString(); }
        }

        protected virtual string[] Choices()
        {
            var texts = new string[Items.Count];
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i] = Items[i] == null ? "" : Items[i].ToString();
            }
            return texts;
        }

        protected virtual int Current
        {
            get { return selected; }
        }

        protected virtual void Choose(int index)
        {
            Select(index, true);
        }

        private void Select(int index, bool notify)
        {
            if (index < -1 || index >= Items.Count || index == selected)
            {
                return;
            }
            selected = index;
            Invalidate();
            // a change made from code is reported too, as a list box does
            if (SelectedIndexChanged != null)
            {
                SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        private void Open()
        {
            if (!Available)
            {
                return;
            }
            Focus();
            HLDropForm.Drop(this, Choices(), Current, 0, Choose);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Open();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Open();
            }
            else if (e.KeyCode == Keys.Down && Current < Choices().Length - 1)
            {
                Choose(Current + 1);
            }
            else if (e.KeyCode == Keys.Up && Current > 0)
            {
                Choose(Current - 1);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);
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

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void Draw(Graphics g)
        {
            Color edge = changed ? HL.Amber : (!Available ? HL.Line : (Focused ? HL.Mid : HL.Dim));
            HL.RoundRect(g, edge, 1, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Radius);
            Color ink = changed ? HL.Amber : (Available ? HL.Text : HL.Muted);
            // one line: a name too long for the box is cut with an ellipsis
            using (var brush = new SolidBrush(ink))
            using (var format = new StringFormat())
            {
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.NoWrap;
                format.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(HLLang.T(Shown), HL.Ui(FaceSize), brush, new RectangleF(10, 0, Width - 32, Height), format);
            }
            float x = Width - 16, y = Height / 2f;
            using (var pen = new Pen(Available ? HL.Muted : HL.Dim, 1.2f))
            {
                g.DrawLines(pen, new[] {new PointF(x - 4, y - 2), new PointF(x, y + 2), new PointF(x + 4, y - 2)});
            }
        }
    }

    /// <summary>
    /// Stands in for a list box of the planner: drawn in the hairline look in
    /// its place, while the list box itself stays the one the code reads and
    /// sets. Opening it lets the list box fill itself first, as a click would.
    /// </summary>
    public class HLComboMirror : HLCombo
    {
        private readonly ComboBox target;

        public HLComboMirror(ComboBox target)
        {
            this.target = target;
            Radius = 6;
            FaceSize = 8.5f;
            Bounds = target.Bounds;
            Anchor = target.Anchor;
            Available = target.Enabled;
            target.Visible = false;
            target.SelectedIndexChanged += delegate { Invalidate(); };
            target.TextChanged += delegate { Invalidate(); };
            target.EnabledChanged += delegate
            {
                Available = target.Enabled;
                Invalidate();
            };
            target.Parent.Controls.Add(this);
            BringToFront();
        }

        protected override string Shown
        {
            get { return target.SelectedItem != null ? target.GetItemText(target.SelectedItem) : target.Text; }
        }

        protected override string[] Choices()
        {
            // the list box fills itself when it is clicked or dropped down: let it
            foreach (string handler in new[] {"OnClick", "OnDropDown"})
            {
                try
                {
                    var method = typeof(ComboBox).GetMethod(handler,
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                        null, new[] {typeof(EventArgs)}, null);
                    if (method != null)
                    {
                        method.Invoke(target, new object[] {EventArgs.Empty});
                    }
                }
                catch (Exception)
                {
                }
            }
            var texts = new string[target.Items.Count];
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i] = target.GetItemText(target.Items[i]);
            }
            return texts;
        }

        protected override int Current
        {
            get { return target.SelectedIndex; }
        }

        protected override void Choose(int index)
        {
            if (index >= 0 && index < target.Items.Count)
            {
                target.SelectedIndex = index;
                Invalidate();
            }
        }
    }

    /// <summary>
    /// Lies over a list box of an earlier page and is drawn in its place. The
    /// list box stays where it is and stays shown, so the page which owns it
    /// can go on hiding, moving and filling it; this follows what it does.
    /// </summary>
    public class HLComboCover : HLCombo
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, HLComboCover> Covers =
            new System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, HLComboCover>();

        private readonly ComboBox target;
        private readonly List<Control> between = new List<Control>();
        private Control home;

        /// <summary>Covers a list box from which one of its entries is chosen; one in which text is typed is left</summary>
        public static bool Cover(ComboBox target)
        {
            if (target == null || target.IsDisposed || target.DropDownStyle != ComboBoxStyle.DropDownList || target.Parent == null)
            {
                return false;
            }
            HLComboCover have;
            if (Covers.TryGetValue(target, out have))
            {
                have.Settle();
                return true;
            }
            Covers.Add(target, new HLComboCover(target));
            return true;
        }

        private HLComboCover(ComboBox target)
        {
            this.target = target;
            Radius = 5;
            FaceSize = 8.5f;
            target.TabStop = false;
            target.SelectedIndexChanged += delegate { Invalidate(); };
            target.TextChanged += delegate { Invalidate(); };
            target.EnabledChanged += delegate { Place(); };
            target.VisibleChanged += delegate { Place(); };
            target.LocationChanged += delegate { Place(); };
            target.SizeChanged += delegate { Place(); };
            target.ParentChanged += delegate { Settle(); };
            target.Disposed += delegate { Dispose(); };
            Settle();
        }

        private void Moved(object sender, EventArgs e)
        {
            Place();
        }

        /// <summary>Finds the control to lie in: the nearest one above the list box which does not arrange what it holds</summary>
        private void Settle()
        {
            if (IsDisposed)
            {
                return;
            }
            foreach (Control was in between)
            {
                was.LocationChanged -= Moved;
                was.SizeChanged -= Moved;
            }
            between.Clear();
            Control holder = target.IsDisposed ? null : target.Parent;
            while (holder != null && (holder is TableLayoutPanel || holder is FlowLayoutPanel))
            {
                between.Add(holder);
                holder = holder.Parent;
            }
            if (holder == null)
            {
                between.Clear();
                home = null;
                Visible = false;
                return;
            }
            foreach (Control now in between)
            {
                now.LocationChanged += Moved;
                now.SizeChanged += Moved;
            }
            home = holder;
            if (Parent != holder)
            {
                holder.Controls.Add(this);
            }
            Place();
        }

        private void Place()
        {
            if (IsDisposed || home == null || target.IsDisposed || target.Parent == null)
            {
                return;
            }
            var at = target.Location;
            for (Control up = target.Parent; up != null && up != home; up = up.Parent)
            {
                at.Offset(up.Location);
            }
            var bounds = new Rectangle(at, target.Size);
            if (Bounds != bounds)
            {
                Bounds = bounds;
            }
            Available = target.Enabled;
            if (Visible != target.Visible)
            {
                Visible = target.Visible;
            }
            if (Visible && home.Controls.GetChildIndex(this, false) != 0)
            {
                BringToFront();
            }
            Invalidate();
        }

        protected override string Shown
        {
            get { return target.SelectedItem != null ? target.GetItemText(target.SelectedItem) : target.Text; }
        }

        private void Raise(string handler)
        {
            try
            {
                var method = typeof(ComboBox).GetMethod(handler,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null, new[] {typeof(EventArgs)}, null);
                if (method != null)
                {
                    method.Invoke(target, new object[] {EventArgs.Empty});
                }
            }
            catch (Exception)
            {
            }
        }

        protected override string[] Choices()
        {
            // a page may fill the list as it drops down: let it
            Raise("OnDropDown");
            var texts = new string[target.Items.Count];
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i] = target.GetItemText(target.Items[i]);
            }
            return texts;
        }

        protected override int Current
        {
            get { return target.SelectedIndex; }
        }

        protected override void Choose(int index)
        {
            if (index >= 0 && index < target.Items.Count)
            {
                bool differs = target.SelectedIndex != index;
                target.SelectedIndex = index;
                if (differs)
                {
                    // the page is told as it is when the choice is made with the list box itself
                    Raise("OnSelectionChangeCommitted");
                }
                Raise("OnDropDownClosed");
                Invalidate();
            }
        }
    }

    /// <summary>A number in a round box. The value is taken when the box is left or Enter is pressed; the arrow keys step it.</summary>
    public class HLNumberBox : HLControl
    {
        private readonly HLTextBox box = new HLTextBox();
        private double value;
        private bool changed;
        private bool present = true;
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
            get { return present; }
            set
            {
                present = value;
                box.Enabled = value;
                Invalidate();
            }
        }

        /// <summary>Puts a value in the box as if it had been typed there, and tells those who listen</summary>
        public void Enter(double typed)
        {
            Set(typed, true);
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
            HL.RoundRect(g, changed ? HL.Amber : (present ? HL.Dim : HL.Line), 1,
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

        /// <summary>False for a parameter the aircraft does not have</summary>
        public bool Available = true;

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
            if (!Available)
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
            Color tone = !Available ? HL.Line : (on ? HL.Accent : HL.Dim);
            HL.RoundRect(g, Focused ? HL.Bright : tone, 1, new RectangleF(x + 0.5f, y + 0.5f, 33, 19), 10);
            HL.Dot(g, tone, x + (on ? 24 : 10), y + 10, 6);
            if (Compact)
            {
                return;
            }
            Color ink = changed ? HL.Amber : (Available ? HL.Text : HL.Muted);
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
            HL.Text_(g, Box.Present ? Param : Param + "  ·  not on the aircraft", HL.Mono(7.5f), HL.Muted,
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
            HL.Text_(g, Text, HL.Ui(9), Box.Available ? HL.Text : HL.Muted, new RectangleF(0, y, textWidth, 18),
                StringAlignment.Near, StringAlignment.Near);
            y += 18;
            if (!string.IsNullOrEmpty(Sub))
            {
                HL.Text_(g, Sub, HL.Ui(8), HL.Muted, new RectangleF(0, y, textWidth, 16), StringAlignment.Near,
                    StringAlignment.Near);
                y += 15;
            }
            HL.Text_(g, Box.Available ? Param : Param + "  ·  not on the aircraft", HL.Mono(7.5f), HL.Muted,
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
