using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MissionPlanner.Hairline
{
    /// <summary>A box to type a search in</summary>
    public class HLSearch : HLControl
    {
        private readonly HLTextBox box = new HLTextBox();
        public string Hint = "";
        public event EventHandler Changed;

        public HLSearch()
        {
            Height = 40;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = HL.Ground;
            box.ForeColor = HL.Text;
            box.Font = HL.Ui(9.5f);
            box.TextChanged += delegate
            {
                Invalidate();
                if (Changed != null)
                {
                    Changed(this, EventArgs.Empty);
                }
            };
            box.GotFocus += delegate { Invalidate(); };
            box.LostFocus += delegate { Invalidate(); };
            Controls.Add(box);
        }

        public string Query
        {
            get { return box.Text.Trim(); }
            set { box.Text = value; }
        }

        public override int Measure(int width)
        {
            int h = Math.Max(14, box.PreferredHeight);
            box.SetBounds(14, (40 - h) / 2, Math.Max(20, width - 28), h);
            return 40;
        }

        protected override void Draw(Graphics g)
        {
            HL.RoundRect(g, box.Focused ? HL.Mid : HL.Dim, 1, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10);
            if (box.Text.Length == 0 && !box.Focused)
            {
                // the hint shows through the empty box
                box.Visible = false;
                HL.Text_(g, Hint, HL.Ui(9.5f), HL.Muted, new RectangleF(14, 0, Width - 28, Height), StringAlignment.Near,
                    StringAlignment.Center);
            }
            else
            {
                box.Visible = true;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            box.Visible = true;
            box.Focus();
        }
    }

    /// <summary>A list of names with a count beside each, one of them chosen; it scrolls with the wheel</summary>
    public class HLList : HLControl, IHLWheel
    {
        public readonly List<string> Names = new List<string>();
        public readonly List<string> Counts = new List<string>();
        private int selected;
        private int top;
        private const int Row = 32;
        public Func<int> Tall;
        public event EventHandler SelectedChanged;

        public HLList()
        {
            TabStop = true;
        }

        public int Selected
        {
            get { return selected; }
            set
            {
                selected = Math.Max(0, Math.Min(Names.Count - 1, value));
                Invalidate();
            }
        }

        public override int Measure(int width)
        {
            return Math.Max(160, Tall != null ? Tall() : 300);
        }

        private void Scroll(int by)
        {
            int most = Math.Max(0, Names.Count * Row + 16 - Height);
            top = Math.Max(0, Math.Min(most, top + by));
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Scroll(-Math.Sign(e.Delta) * Row * 3);
        }

        public void Wheel(int delta)
        {
            Scroll(-Math.Sign(delta) * Row * 3);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            // the wheel goes to the control which has the focus
            if (!ContainsFocus && FindForm() != null && Form.ActiveForm == FindForm())
            {
                Focus();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            int index = (e.Y - 8 + top) / Row;
            if (index >= 0 && index < Names.Count && index != selected)
            {
                selected = index;
                Invalidate();
                if (SelectedChanged != null)
                {
                    SelectedChanged(this, EventArgs.Empty);
                }
            }
        }

        protected override void Draw(Graphics g)
        {
            HL.RoundRect(g, HL.Line, 1, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14);
            for (int i = Math.Max(0, top / Row); i < Names.Count; i++)
            {
                float y = 8 + i * Row - top;
                if (y > Height - Row + 6)
                {
                    break;
                }
                if (y < 2)
                {
                    continue;
                }
                bool on = i == selected;
                if (on)
                {
                    HL.RoundRect(g, HL.Line, 1, new RectangleF(6.5f, y + 1.5f, Width - 14, Row - 4), 9);
                }
                HL.Text_(g, Names[i], HL.Ui(9), on ? HL.Text : HL.Muted, new RectangleF(16, y, Width - 76, Row), StringAlignment.Near,
                    StringAlignment.Center);
                HL.Text_(g, i < Counts.Count ? Counts[i] : "", HL.Mono(7.5f), HL.Muted, new RectangleF(Width - 66, y, 50, Row),
                    StringAlignment.Far, StringAlignment.Center);
            }
        }
    }

    /// <summary>A parameter as the table shows it</summary>
    public class HLParamItem
    {
        public string Name;
        public double Value;
        public double Pending;
        public bool Changed;
        public bool Described;
        public string Units = "";
        public string Range = "";
        public string About = "";

        public double Shown
        {
            get { return Changed ? Pending : Value; }
        }
    }

    /// <summary>
    /// The table of parameters. It draws only the rows which show, so a long
    /// list costs nothing, and has one box which is put over the value which
    /// is being typed.
    /// </summary>
    public class HLParamTable : HLControl, IHLWheel
    {
        private const int Row = 34, Head = 26;
        private readonly HLTextBox editor = new HLTextBox();
        private List<HLParamItem> items = new List<HLParamItem>();
        private int top;
        private int editing = -1;
        private int hover = -1;
        private bool dragging;
        public Func<int> Tall;
        public Action<HLParamItem> Describe;
        public event EventHandler Edited;

        public HLParamTable()
        {
            TabStop = true;
            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = HL.Ground;
            editor.ForeColor = HL.Text;
            editor.Font = HL.Mono(9);
            editor.TextAlign = HorizontalAlignment.Right;
            editor.Visible = false;
            editor.Leave += delegate { Commit(true); };
            editor.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Commit(true);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    Commit(false);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            Controls.Add(editor);
        }

        public void Show(List<HLParamItem> list)
        {
            Commit(true);
            items = list;
            top = 0;
            Invalidate();
        }

        public override int Measure(int width)
        {
            return Math.Max(200, Tall != null ? Tall() : 400);
        }

        // the columns: name, value, unit, range, and what is left for the description
        private float NameWidth
        {
            get { return Math.Min(240, Width * 0.26f); }
        }

        private RectangleF ValueCell(int index)
        {
            return new RectangleF(NameWidth + 8, Head + index * Row - top + 4, 104, Row - 8);
        }

        private int Most
        {
            get { return Math.Max(0, items.Count * Row - (Height - Head)); }
        }

        private void Scroll(int to)
        {
            Commit(true);
            top = Math.Max(0, Math.Min(Most, to));
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Scroll(top - Math.Sign(e.Delta) * Row * 3);
        }

        public void Wheel(int delta)
        {
            Scroll(top - Math.Sign(delta) * Row * 3);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!ContainsFocus && FindForm() != null && Form.ActiveForm == FindForm())
            {
                Focus();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1)
            {
                hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
            {
                Scroll((int) ((e.Y - Head) / (float) Math.Max(1, Height - Head) * (items.Count * Row)) - (Height - Head) / 2);
                return;
            }
            int index = e.Y < Head ? -1 : (e.Y - Head + top) / Row;
            if (index != hover)
            {
                hover = index;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.X > Width - 14 && Most > 0)
            {
                dragging = true;
                OnMouseMove(e);
                return;
            }
            int index = e.Y < Head ? -1 : (e.Y - Head + top) / Row;
            if (index < 0 || index >= items.Count)
            {
                return;
            }
            RectangleF cell = ValueCell(index);
            if (e.X >= cell.X && e.X <= cell.Right)
            {
                Commit(true);
                editing = index;
                editor.Text = Text_(items[index].Shown);
                int h = Math.Max(14, editor.PreferredHeight);
                editor.SetBounds((int) cell.X + 8, (int) (cell.Y + (cell.Height - h) / 2), (int) cell.Width - 16, h);
                editor.Visible = true;
                editor.Focus();
                editor.SelectAll();
                Invalidate();
            }
        }

        private static string Text_(double value)
        {
            return value.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Takes what was typed, or drops it</summary>
        private void Commit(bool keep)
        {
            if (editing < 0)
            {
                return;
            }
            int index = editing;
            editing = -1;
            editor.Visible = false;
            double typed;
            if (keep && index < items.Count && HL.Parse(editor.Text, out typed))
            {
                HLParamItem item = items[index];
                typed = Math.Round(typed, 6);
                item.Pending = typed;
                item.Changed = Math.Abs(typed - item.Value) > 0.0000005;
                if (Edited != null)
                {
                    Edited(this, EventArgs.Empty);
                }
            }
            Invalidate();
        }

        private static void OneLine(Graphics g, string text, Font font, Color color, RectangleF box, StringAlignment across)
        {
            if (string.IsNullOrEmpty(text) || box.Width < 4)
            {
                return;
            }
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat())
            {
                format.Alignment = across;
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.NoWrap;
                format.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(text, font, brush, box, format);
            }
        }

        protected override void Draw(Graphics g)
        {
            float name = NameWidth, unitAt = name + 122, rangeAt = unitAt + 62, aboutAt = rangeAt + 122;
            string[] heads = {"NAME", "VALUE", "UNIT", "RANGE", "DESCRIPTION"};
            float[] at = {0, name + 8, unitAt, rangeAt, aboutAt};
            for (int i = 0; i < heads.Length; i++)
            {
                OneLine(g, heads[i], HL.Mono(7.5f), HL.Muted, new RectangleF(at[i], 0, 200, Head - 4), StringAlignment.Near);
            }
            for (int index = top / Row; index < items.Count; index++)
            {
                float y = Head + index * Row - top;
                if (y > Height)
                {
                    break;
                }
                if (y < Head - Row)
                {
                    continue;
                }
                HLParamItem item = items[index];
                if (!item.Described && Describe != null)
                {
                    item.Described = true;
                    try
                    {
                        Describe(item);
                    }
                    catch (Exception)
                    {
                    }
                }
                if (y >= Head)
                {
                    HL.Stroke(g, HL.Line, 1, 0, y + 0.5f, Width - 16, y + 0.5f);
                }
                OneLine(g, item.Name, HL.Mono(8.5f), HL.Text, new RectangleF(0, y, name, Row), StringAlignment.Near);
                RectangleF cell = ValueCell(index);
                if (item.Changed || index == hover || index == editing)
                {
                    HL.RoundRect(g, item.Changed ? HL.Amber : HL.Dim, 1, cell, 8);
                }
                if (index != editing)
                {
                    OneLine(g, Text_(item.Shown), HL.Mono(9), item.Changed ? HL.Amber : HL.Text,
                        new RectangleF(cell.X + 6, cell.Y, cell.Width - 14, cell.Height), StringAlignment.Far);
                }
                OneLine(g, item.Units, HL.Mono(7.5f), HL.Muted, new RectangleF(unitAt, y, 58, Row), StringAlignment.Near);
                OneLine(g, item.Range, HL.Mono(7.5f), HL.Muted, new RectangleF(rangeAt, y, 118, Row), StringAlignment.Near);
                OneLine(g, item.About, HL.Ui(8.5f), HL.Muted, new RectangleF(aboutAt, y, Width - aboutAt - 20, Row), StringAlignment.Near);
            }
            // the head stays over the rows which scroll under it
            using (var ground = new SolidBrush(HL.Ground))
            {
                g.FillRectangle(ground, 0, 0, Width, Head - 2);
            }
            for (int i = 0; i < heads.Length; i++)
            {
                OneLine(g, heads[i], HL.Mono(7.5f), HL.Muted, new RectangleF(at[i], 0, 200, Head - 4), StringAlignment.Near);
            }
            if (Most > 0)
            {
                // where the rows shown are in the whole list
                float track = Height - Head - 4, total = items.Count * Row;
                float thumb = Math.Max(24, track * (Height - Head) / total), y = Head + 2 + (track - thumb) * top / (float) Most;
                HL.Stroke(g, HL.Line, 1, Width - 6, Head + 2, Width - 6, Height - 2);
                HL.Stroke(g, HL.Mid, 3, Width - 6, y, Width - 6, y + thumb);
            }
        }
    }
}
