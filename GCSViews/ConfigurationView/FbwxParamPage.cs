using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// Base of the FBWX and flight profile pages. A page lists its
    /// parameters in Build() and this class makes the editors, shows what
    /// has been changed and writes only those parameters.
    /// </summary>
    public class FbwxParamPage : UserControl, IActivate
    {
        protected class Row
        {
            public string Param;
            public Control Editor;
            public Func<double> Read;
            public Action<double> Show;
            public double Loaded;
            public bool Present;
            public Color Normal;
            public Label Flag;
        }

        public class Option
        {
            public double Value;
            public string Text;

            public Option(double value, string text)
            {
                Value = value;
                Text = text;
            }

            public override string ToString()
            {
                return Text;
            }
        }

        private static readonly Color ChangedColor = Color.FromArgb(240, 184, 74);

        private readonly List<Row> rows = new List<Row>();
        private readonly FlowLayoutPanel body = new FlowLayoutPanel();
        private readonly Label heading = new Label();
        private readonly Label status = new Label();
        private bool loading;

        public FbwxParamPage()
        {
            body.Dock = DockStyle.Fill;
            body.AutoScroll = true;
            body.Padding = new Padding(6);

            var footer = new FlowLayoutPanel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 40;
            footer.FlowDirection = FlowDirection.RightToLeft;
            footer.Padding = new Padding(4);

            var write = new MyButton();
            write.Text = "Parametreleri yaz";
            write.Size = new Size(140, 28);
            write.Click += delegate { WriteChanged(); };

            var refresh = new MyButton();
            refresh.Text = "Uçaktan yenile";
            refresh.Size = new Size(120, 28);
            refresh.Click += delegate { RefreshFromVehicle(); };

            status.AutoSize = true;
            status.Margin = new Padding(3, 8, 12, 3);

            footer.Controls.Add(write);
            footer.Controls.Add(refresh);
            footer.Controls.Add(status);

            heading.Dock = DockStyle.Top;
            heading.Height = 30;
            heading.Font = new Font(Font.FontFamily, 11, FontStyle.Bold);
            heading.Padding = new Padding(8, 6, 0, 0);

            // the control which fills the page has to be added first
            Controls.Add(body);
            Controls.Add(footer);
            Controls.Add(heading);
        }

        /// <summary>The title shown at the top of the page</summary>
        protected string Heading
        {
            get { return heading.Text; }
            set { heading.Text = value; }
        }

        /// <summary>Pages add their cards and editors here</summary>
        protected virtual void Build()
        {
        }

        /// <summary>Called after an editor has changed, for pages which check their values</summary>
        protected virtual void ValuesChanged()
        {
        }

        public void Activate()
        {
            loading = true;
            SuspendLayout();
            rows.Clear();
            var old = new List<Control>();
            foreach (Control control in body.Controls)
            {
                old.Add(control);
            }
            body.Controls.Clear();
            foreach (Control control in old)
            {
                control.Dispose();
            }
            Build();
            foreach (var row in rows)
            {
                LoadRow(row);
            }
            ResumeLayout();
            loading = false;
            try
            {
                ThemeManager.ApplyThemeTo(this);
            }
            catch (Exception)
            {
            }
            foreach (var row in rows)
            {
                row.Normal = row.Flag != null ? row.Flag.ForeColor : row.Editor.BackColor;
            }
            ShowStatus();
            ValuesChanged();
            SizeCards();
        }

        /// <summary>
        /// Sizes each card from what it holds. The automatic size of nested
        /// panels cuts the last line off on some platforms.
        /// </summary>
        private void SizeCards()
        {
            foreach (Control box in body.Controls)
            {
                if (box.Controls.Count == 0)
                {
                    continue;
                }
                Control stack = box.Controls[0];
                int width = 0;
                int height = 0;
                foreach (Control item in stack.Controls)
                {
                    // a note which wraps reports the height of one line as its
                    // preferred size on some platforms, its real size is right
                    Size size = item.GetPreferredSize(Size.Empty);
                    size = new Size(Math.Max(size.Width, item.Width), Math.Max(size.Height, item.Height));
                    width = Math.Max(width, size.Width + item.Margin.Horizontal);
                    height += size.Height + item.Margin.Vertical;
                }
                stack.AutoSize = false;
                stack.Size = new Size(width + 4, height + 4);
                box.AutoSize = false;
                box.Size = new Size(Math.Max(440, width + 28), height + 36);
            }
        }

        protected static bool HasParam(string name)
        {
            return MainV2.comPort.MAV.param.ContainsKey(name);
        }

        protected static double ParamValue(string name, double fallback)
        {
            if (!HasParam(name))
            {
                return fallback;
            }
            return MainV2.comPort.MAV.param[name].Value;
        }

        /// <summary>The value in the editor of a parameter on this page, or the vehicle's value</summary>
        protected double Current(string name, double fallback)
        {
            foreach (var row in rows)
            {
                if (row.Param == name && row.Present)
                {
                    return row.Read();
                }
            }
            return ParamValue(name, fallback);
        }

        protected TableLayoutPanel Card(string title, string note)
        {
            return Card(title, note, 4);
        }

        protected TableLayoutPanel Card(string title, string note, int columns)
        {
            var box = new GroupBox();
            box.Text = title;
            box.AutoSize = true;
            box.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            box.MinimumSize = new Size(440, 0);
            box.Margin = new Padding(6);
            box.Padding = new Padding(8, 6, 8, 8);

            var table = new TableLayoutPanel();
            table.AutoSize = true;
            table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            table.ColumnCount = columns;
            table.Margin = new Padding(0);
            for (int i = 0; i < columns; i++)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            }

            // notes and bit lists are stacked with the table, not placed in
            // it: cells which span columns are not laid out the same way
            // on every platform
            var stack = new FlowLayoutPanel();
            stack.FlowDirection = FlowDirection.TopDown;
            stack.WrapContents = false;
            stack.AutoSize = true;
            stack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            stack.Location = new Point(10, 20);
            box.Controls.Add(stack);
            body.Controls.Add(box);

            if (!string.IsNullOrEmpty(note))
            {
                stack.Controls.Add(NoteLabel(note));
            }
            stack.Controls.Add(table);
            return table;
        }

        private static Label NoteLabel(string text)
        {
            var label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.MaximumSize = new Size(420, 0);
            label.Margin = new Padding(3, 3, 3, 6);
            return label;
        }

        /// <summary>A line of text across the card, below its rows</summary>
        protected Label Note(TableLayoutPanel card, string text)
        {
            var label = NoteLabel(text);
            card.Parent.Controls.Add(label);
            return label;
        }

        protected static Label Caption(string text)
        {
            var label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Margin = new Padding(3, 7, 8, 3);
            return label;
        }

        private void AddRow(TableLayoutPanel card, string label, string param, Control editor, string unit)
        {
            card.Controls.Add(Caption(label));
            card.Controls.Add(Caption(param));
            card.Controls.Add(editor);
            card.Controls.Add(Caption(unit));
        }

        /// <summary>A number editor which is not yet placed in a card</summary>
        protected NumericUpDown NumberCell(string param, double min, double max, double step)
        {
            var editor = new NumericUpDown();
            editor.Minimum = (decimal) min;
            editor.Maximum = (decimal) max;
            editor.Increment = (decimal) step;
            editor.DecimalPlaces = step >= 1 ? 0 : (step >= 0.1 ? 1 : (step >= 0.01 ? 2 : 3));
            editor.Width = 80;

            var row = new Row();
            row.Param = param;
            row.Editor = editor;
            row.Read = delegate { return (double) editor.Value; };
            row.Show = delegate(double value)
            {
                decimal shown = (decimal) Math.Round(value, 4);
                if (shown < editor.Minimum)
                {
                    editor.Minimum = shown;
                }
                if (shown > editor.Maximum)
                {
                    editor.Maximum = shown;
                }
                editor.Value = shown;
            };
            editor.ValueChanged += delegate { Edited(row); };
            // a typed value is not reported until the editor is left: read it as it is typed
            editor.KeyUp += delegate { Edited(row); };
            rows.Add(row);
            return editor;
        }

        protected NumericUpDown Number(TableLayoutPanel card, string label, string param, double min, double max,
            double step, string unit)
        {
            var editor = NumberCell(param, min, max, step);
            AddRow(card, label, param, editor, unit);
            return editor;
        }

        /// <summary>A list of choices which is not yet placed in a card</summary>
        protected ComboBox ChoiceCell(string param, params Option[] options)
        {
            var editor = new ComboBox();
            editor.DropDownStyle = ComboBoxStyle.DropDownList;
            editor.Width = 150;
            foreach (var option in options)
            {
                editor.Items.Add(option);
            }

            var row = new Row();
            row.Param = param;
            row.Editor = editor;
            row.Read = delegate
            {
                var option = editor.SelectedItem as Option;
                return option == null ? row.Loaded : option.Value;
            };
            row.Show = delegate(double value)
            {
                foreach (Option option in editor.Items)
                {
                    if (Math.Abs(option.Value - value) < 0.0001)
                    {
                        editor.SelectedItem = option;
                        return;
                    }
                }
                // a value this page does not know is kept as it is
                var unknown = new Option(value, value.ToString());
                editor.Items.Add(unknown);
                editor.SelectedItem = unknown;
            };
            editor.SelectedIndexChanged += delegate { Edited(row); };
            rows.Add(row);
            return editor;
        }

        protected ComboBox Choice(TableLayoutPanel card, string label, string param, params Option[] options)
        {
            var editor = ChoiceCell(param, options);
            AddRow(card, label, param, editor, "");
            return editor;
        }

        /// <summary>A check box which is not yet placed in a card, for a parameter which is 0 or 1</summary>
        protected CheckBox FlagCell(string param)
        {
            var editor = new CheckBox();
            editor.AutoSize = true;
            editor.Margin = new Padding(3, 6, 3, 3);

            var row = new Row();
            row.Param = param;
            row.Editor = editor;
            row.Read = delegate { return editor.Checked ? 1 : 0; };
            row.Show = delegate(double value) { editor.Checked = value > 0.5; };
            editor.CheckedChanged += delegate { Edited(row); };
            rows.Add(row);
            return editor;
        }

        /// <summary>One check box for each named bit of a bitmask parameter</summary>
        protected void Bits(TableLayoutPanel card, string param, params string[] names)
        {
            var boxes = new List<CheckBox>();
            var panel = new FlowLayoutPanel();
            panel.FlowDirection = FlowDirection.TopDown;
            panel.AutoSize = true;
            panel.WrapContents = false;

            var row = new Row();
            row.Param = param;
            row.Editor = panel;
            row.Read = delegate
            {
                // bits which have no check box here are kept
                long value = (long) row.Loaded;
                for (int bit = 0; bit < boxes.Count; bit++)
                {
                    long mask = 1L << bit;
                    value = boxes[bit].Checked ? (value | mask) : (value & ~mask);
                }
                return value;
            };
            row.Show = delegate(double value)
            {
                for (int bit = 0; bit < boxes.Count; bit++)
                {
                    boxes[bit].Checked = (((long) value >> bit) & 1) != 0;
                }
            };
            for (int i = 0; i < names.Length; i++)
            {
                var box = new CheckBox();
                box.Text = names[i] + "  (bit " + i + ")";
                box.AutoSize = true;
                box.CheckedChanged += delegate { Edited(row); };
                boxes.Add(box);
                panel.Controls.Add(box);
            }
            rows.Add(row);

            // above the rows of the card
            var stack = card.Parent;
            var name = Caption(param);
            row.Flag = name;
            stack.Controls.Add(name);
            stack.Controls.SetChildIndex(name, stack.Controls.IndexOf(card));
            stack.Controls.Add(panel);
            stack.Controls.SetChildIndex(panel, stack.Controls.IndexOf(card));
        }

        private void LoadRow(Row row)
        {
            row.Present = HasParam(row.Param);
            row.Editor.Enabled = row.Present;
            if (!row.Present)
            {
                return;
            }
            row.Loaded = MainV2.comPort.MAV.param[row.Param].Value;
            row.Show(row.Loaded);
        }

        private static bool Changed(Row row)
        {
            return row.Present && Math.Abs(row.Read() - row.Loaded) > 0.00005;
        }

        private static void Mark(Row row)
        {
            Color color = Changed(row) ? ChangedColor : row.Normal;
            if (row.Flag != null)
            {
                // a list of check boxes is marked on its name
                row.Flag.ForeColor = color;
            }
            else
            {
                row.Editor.BackColor = color;
            }
        }

        private void Edited(Row row)
        {
            if (loading)
            {
                return;
            }
            Mark(row);
            ShowStatus();
            ValuesChanged();
        }

        private void ShowStatus()
        {
            int changed = 0;
            int missing = 0;
            foreach (var row in rows)
            {
                if (!row.Present)
                {
                    missing++;
                }
                else if (Changed(row))
                {
                    changed++;
                }
            }
            string text = changed == 0 ? "Değişiklik yok" : changed + " parametre değişti, henüz yazılmadı";
            if (missing > 0)
            {
                text += "  ·  " + missing + " parametre uçakta yok";
            }
            status.Text = text;
        }

        private void WriteChanged()
        {
            if (!MainV2.comPort.BaseStream.IsOpen)
            {
                CustomMessageBox.Show("Uçağa bağlı değil", Strings.ERROR);
                return;
            }
            var failed = new List<string>();
            foreach (var row in rows)
            {
                if (!Changed(row))
                {
                    continue;
                }
                double value = row.Read();
                bool ok = false;
                try
                {
                    ok = MainV2.comPort.setParam(row.Param, value);
                }
                catch (Exception)
                {
                }
                if (ok)
                {
                    row.Loaded = value;
                    Mark(row);
                }
                else
                {
                    failed.Add(row.Param);
                }
            }
            ShowStatus();
            if (failed.Count > 0)
            {
                CustomMessageBox.Show("Yazılamadı: " + string.Join(", ", failed.ToArray()), Strings.ERROR);
            }
        }

        private void RefreshFromVehicle()
        {
            if (!MainV2.comPort.BaseStream.IsOpen)
            {
                CustomMessageBox.Show("Uçağa bağlı değil", Strings.ERROR);
                return;
            }
            if (MainV2.comPort.MAV.cs.armed && DialogResult.OK !=
                Common.MessageShowAgain("Refresh Params", Strings.WarningUpdateParamList, true))
            {
                return;
            }
            try
            {
                // reads the list with MAVFTP when the aircraft has it, as the parameter list page does
                MainV2.comPort.getParamList();
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show("Parametreler okunamadı: " + ex.Message, Strings.ERROR);
            }
            Activate();
        }
    }
}
