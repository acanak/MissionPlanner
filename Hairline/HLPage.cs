using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Utilities;

namespace MissionPlanner.Hairline
{
    /// <summary>
    /// A page of parameters in the hairline look. A page lists what it shows
    /// in Build(); this class lays it out, shows what has been changed and
    /// writes only those parameters.
    /// </summary>
    [PreventTheming]
    public class HLPage : UserControl, IActivate
    {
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

        protected class Entry
        {
            public string Param;
            public Func<double> Read;
            public Action<double> Show;
            public Action<bool> Mark;
            public Action<bool> Enable;
            public double Loaded;
            public bool Present;
        }

        private class Bar : HLControl
        {
            public string Left;
            public Color LeftColor = HL.Muted;
            public bool Heading;
            public string Sub;

            protected override void Draw(Graphics g)
            {
                if (Heading)
                {
                    HL.Text_(g, Left, HL.UiBold(11), HL.Text, new RectangleF(20, 0, Width - 40, Height), StringAlignment.Near,
                        StringAlignment.Center);
                    float w = HL.Measure(Left, HL.UiBold(11), 800).Width;
                    HL.Text_(g, Sub, HL.Ui(9), HL.Muted, new RectangleF(20 + w + 10, 1, Width - w - 50, Height),
                        StringAlignment.Near, StringAlignment.Center);
                    HL.Stroke(g, HL.Line, 1, 0, Height - 0.5f, Width, Height - 0.5f);
                }
                else
                {
                    HL.Stroke(g, HL.Line, 1, 0, 0.5f, Width, 0.5f);
                    if (LeftColor == HL.Amber)
                    {
                        HL.Dot(g, HL.Amber, 26, Height / 2f, 3.5f);
                    }
                    HL.Text_(g, Left, HL.Ui(9), LeftColor, new RectangleF(LeftColor == HL.Amber ? 38 : 20, 0, Width - 340, Height),
                        StringAlignment.Near, StringAlignment.Center);
                }
            }
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly HLScrollPanel scroll = new HLScrollPanel();
        private readonly HLStack root = new HLStack();
        private readonly Bar header = new Bar();
        private readonly Bar footer = new Bar();
        private readonly HLButton write = new HLButton("Write parameters");
        private readonly HLButton refresh = new HLButton("Refresh from aircraft");
        private bool loading;

        public HLPage()
        {
            BackColor = HL.Ground;
            ForeColor = HL.Text;

            header.Heading = true;
            header.Dock = DockStyle.Top;
            header.Height = 48;

            footer.Dock = DockStyle.Bottom;
            footer.Height = 60;
            write.Solid = true;
            write.Click += delegate { WriteChanged(); };
            refresh.Click += delegate { RefreshFromVehicle(); };
            footer.Controls.Add(write);
            footer.Controls.Add(refresh);
            footer.Resize += delegate { PlaceButtons(); };

            scroll.Dock = DockStyle.Fill;
            scroll.Scrolled += delegate { root.Top = 16 - scroll.Offset; };
            scroll.BackColor = HL.Ground;
            scroll.Controls.Add(root);
            scroll.Resize += delegate { Relayout(); };

            // the control which fills the page has to be added first
            Controls.Add(scroll);
            Controls.Add(footer);
            Controls.Add(header);
            PlaceButtons();
        }

        private void PlaceButtons()
        {
            write.Location = new Point(footer.Width - write.Width - 20, 10);
            refresh.Location = new Point(write.Left - refresh.Width - 10, 10);
        }

        /// <summary>The title of the page and a few words under it</summary>
        protected void Heading(string title, string sub)
        {
            header.Left = title;
            header.Sub = sub;
            header.Invalidate();
        }

        /// <summary>A page set into a part of a screen has no use for the bar with its title</summary>
        protected void HeaderShown(bool shown)
        {
            header.Visible = shown;
        }

        /// <summary>The height of the part of the page which shows, for a page with a list which fills it</summary>
        protected int ViewHeight
        {
            get { return scroll.ClientSize.Height; }
        }

        /// <summary>Changes a page keeps outside the rows of this class, counted with the rest</summary>
        protected virtual int ExtraChanged()
        {
            return 0;
        }

        /// <summary>Writes those changes; the names which could not be written are added to the list</summary>
        protected virtual void WriteExtra(List<string> failed)
        {
        }

        /// <summary>Shows the count of changes again, after a page has changed its own</summary>
        protected void RefreshStatus()
        {
            ShowStatus();
        }

        /// <summary>A page which writes no parameters has no use for the bar at the bottom</summary>
        protected void Footer(bool shown)
        {
            footer.Visible = shown;
        }

        /// <summary>Pages add their plates and rows to the stack here</summary>
        protected virtual void Build(HLStack page)
        {
        }

        /// <summary>Called after a value has changed, for pages which check their values</summary>
        protected virtual void ValuesChanged()
        {
        }

        public void Activate()
        {
            loading = true;
            entries.Clear();
            var old = new List<Control>();
            foreach (Control control in root.Controls)
            {
                old.Add(control);
            }
            root.Controls.Clear();
            foreach (Control control in old)
            {
                control.Dispose();
            }
            Build(root);
            foreach (Entry entry in entries)
            {
                entry.Present = HasParam(entry.Param);
                entry.Enable(entry.Present);
                if (entry.Present)
                {
                    entry.Loaded = MainV2.comPort.MAV.param[entry.Param].Value;
                    entry.Show(entry.Loaded);
                }
                entry.Mark(false);
            }
            loading = false;
            Relayout();
            ShowStatus();
            ValuesChanged();
        }

        /// <summary>The page is not laid out narrower than this; what does not fit is cut off</summary>
        protected virtual int LeastWidth
        {
            get { return 320; }
        }

        /// <summary>Lays the page out again, after a part of it has changed its size</summary>
        protected void Relayout()
        {
            int width = Math.Max(LeastWidth, Math.Min(1400, scroll.ClientSize.Width - HLScrollPanel.Edge - 32));
            int height = root.Measure(width);
            scroll.Extent(height + 48);
            root.SetBounds(16, 16 - scroll.Offset, width, height + 16);
            root.Invalidate(true);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
        }

        // ------------------------------------------------------------ parameters

        protected static bool HasParam(string name)
        {
            return MainV2.comPort.MAV.param.ContainsKey(name);
        }

        protected static double ParamValue(string name, double fallback)
        {
            return HasParam(name) ? MainV2.comPort.MAV.param[name].Value : fallback;
        }

        /// <summary>The value shown on this page for a parameter, or the aircraft's value</summary>
        protected double Current(string name, double fallback)
        {
            foreach (Entry entry in entries)
            {
                if (entry.Param == name && entry.Present)
                {
                    return entry.Read();
                }
            }
            return ParamValue(name, fallback);
        }

        private static bool Differs(Entry entry)
        {
            return entry.Present && Math.Abs(entry.Read() - entry.Loaded) > 0.00005;
        }

        private void Edited(Entry entry)
        {
            if (loading)
            {
                return;
            }
            entry.Mark(Differs(entry));
            ShowStatus();
            ValuesChanged();
            root.Invalidate(true);
        }

        private Entry Add(string param)
        {
            var entry = new Entry();
            entry.Param = param;
            entries.Add(entry);
            return entry;
        }

        // ------------------------------------------------------------ building blocks

        protected HLPlate Plate(Control parent, string title, string note)
        {
            var plate = new HLPlate(title);
            parent.Controls.Add(plate);
            if (!string.IsNullOrEmpty(note))
            {
                plate.Controls.Add(new HLText(note));
            }
            return plate;
        }

        protected HLText Note(Control parent, string text)
        {
            var note = new HLText(text);
            parent.Controls.Add(note);
            return note;
        }

        /// <summary>A number box bound to a parameter, not yet placed</summary>
        protected HLNumberBox NumberCell(string param, double min, double max, double step)
        {
            var box = new HLNumberBox();
            box.Minimum = min;
            box.Maximum = max;
            box.Step = step;
            Bind(box, param);
            return box;
        }

        private Entry Bind(HLNumberBox box, string param)
        {
            Entry entry = Add(param);
            entry.Read = delegate { return box.Value; };
            entry.Show = delegate(double value) { box.Load(value); };
            entry.Mark = delegate(bool changed) { box.Changed = changed; };
            entry.Enable = delegate(bool present) { box.Present = present; };
            box.ValueChanged += delegate { Edited(entry); };
            return entry;
        }

        protected HLRow Number(Control parent, string label, string sub, string param, double min, double max, double step,
            string unit)
        {
            var row = new HLRow(label, sub, param, min, max, step, unit);
            Entry entry = Bind(row.Box, param);
            row.Edited += delegate { Edited(entry); };
            parent.Controls.Add(row);
            return row;
        }

        /// <summary>A list bound to a parameter, not yet placed</summary>
        protected HLCombo ChoiceCell(string param, params Option[] options)
        {
            var box = new HLCombo();
            foreach (Option option in options)
            {
                box.Items.Add(option);
            }
            Entry entry = Add(param);
            entry.Read = delegate
            {
                var option = box.SelectedItem as Option;
                return option == null ? entry.Loaded : option.Value;
            };
            entry.Show = delegate(double value)
            {
                foreach (Option option in box.Items)
                {
                    if (Math.Abs(option.Value - value) < 0.0001)
                    {
                        box.SelectedItem = option;
                        return;
                    }
                }
                // a value this page does not know is kept as it is
                var unknown = new Option(value, value.ToString("0.###"));
                box.Items.Add(unknown);
                box.SelectedItem = unknown;
            };
            entry.Mark = delegate(bool changed) { box.Changed = changed; };
            entry.Enable = delegate(bool present) { box.Available = present; };
            box.SelectedIndexChanged += delegate { Edited(entry); };
            return box;
        }

        protected HLChoiceRow Choice(Control parent, string label, string sub, string param, params Option[] options)
        {
            var row = new HLChoiceRow(label, sub, param);
            foreach (Option option in options)
            {
                row.Box.Items.Add(option);
            }
            Entry entry = Add(param);
            HLCombo box = row.Box;
            entry.Read = delegate
            {
                var option = box.SelectedItem as Option;
                return option == null ? entry.Loaded : option.Value;
            };
            entry.Show = delegate(double value)
            {
                foreach (Option option in box.Items)
                {
                    if (Math.Abs(option.Value - value) < 0.0001)
                    {
                        box.SelectedItem = option;
                        return;
                    }
                }
                var unknown = new Option(value, value.ToString("0.###"));
                box.Items.Add(unknown);
                box.SelectedItem = unknown;
            };
            entry.Mark = delegate(bool changed) { box.Changed = changed; };
            entry.Enable = delegate(bool present)
            {
                box.Available = present;
                row.Invalidate();
            };
            box.SelectedIndexChanged += delegate { Edited(entry); };
            parent.Controls.Add(row);
            return row;
        }

        private HLToggle BindFlag(HLToggle toggle, string param)
        {
            Entry entry = Add(param);
            entry.Read = delegate { return toggle.Checked ? 1 : 0; };
            entry.Show = delegate(double value) { toggle.Checked = value > 0.5; };
            entry.Mark = delegate(bool changed) { toggle.Changed = changed; };
            entry.Enable = delegate(bool present) { toggle.Available = present; };
            toggle.CheckedChanged += delegate { Edited(entry); };
            return toggle;
        }

        /// <summary>A switch for a parameter which is 0 or 1</summary>
        protected HLToggle Flag(Control parent, string label, string param)
        {
            var toggle = BindFlag(new HLToggle(label, param), param);
            parent.Controls.Add(toggle);
            return toggle;
        }

        /// <summary>A switch for a parameter which takes a value of its own when on, and 0 when off</summary>
        protected HLToggle FlagValue(Control parent, string label, string param, double on)
        {
            var toggle = new HLToggle(label, param);
            Entry entry = Add(param);
            entry.Read = delegate { return toggle.Checked ? on : 0; };
            entry.Show = delegate(double value) { toggle.Checked = value > 0.5; };
            entry.Mark = delegate(bool changed) { toggle.Changed = changed; };
            entry.Enable = delegate(bool present) { toggle.Available = present; };
            toggle.CheckedChanged += delegate { Edited(entry); };
            parent.Controls.Add(toggle);
            return toggle;
        }

        /// <summary>The first of the names the aircraft has: a parameter may have been renamed between firmware versions</summary>
        protected static string Named(params string[] names)
        {
            foreach (string name in names)
            {
                if (HasParam(name))
                {
                    return name;
                }
            }
            return names[0];
        }

        /// <summary>A switch without a label, for a table</summary>
        protected HLToggle FlagCell(string param)
        {
            var toggle = new HLToggle("", null);
            toggle.Compact = true;
            return BindFlag(toggle, param);
        }

        /// <summary>One switch for each named bit of a bitmask parameter; bits without a switch are kept</summary>
        protected List<HLToggle> Bits(Control parent, string param, params string[] names)
        {
            var toggles = new List<HLToggle>();
            Entry entry = Add(param);
            entry.Read = delegate
            {
                long value = (long) entry.Loaded;
                for (int bit = 0; bit < toggles.Count; bit++)
                {
                    long mask = 1L << bit;
                    value = toggles[bit].Checked ? (value | mask) : (value & ~mask);
                }
                return value;
            };
            entry.Show = delegate(double value)
            {
                for (int bit = 0; bit < toggles.Count; bit++)
                {
                    toggles[bit].Checked = (((long) value >> bit) & 1) != 0;
                }
            };
            entry.Mark = delegate
            {
                for (int bit = 0; bit < toggles.Count; bit++)
                {
                    toggles[bit].Changed = entry.Present && toggles[bit].Checked != ((((long) entry.Loaded >> bit) & 1) != 0);
                }
            };
            entry.Enable = delegate(bool present)
            {
                foreach (HLToggle toggle in toggles)
                {
                    toggle.Available = present;
                }
            };
            for (int i = 0; i < names.Length; i++)
            {
                var toggle = new HLToggle(names[i], "bit " + i);
                toggle.CheckedChanged += delegate { Edited(entry); };
                toggles.Add(toggle);
                parent.Controls.Add(toggle);
            }
            return toggles;
        }

        /// <summary>The choices the parameter descriptions give for a parameter; none when they are not there</summary>
        protected static Option[] MetaOptions(string param)
        {
            var options = new List<Option>();
            try
            {
                foreach (var pair in ParameterMetaDataRepository.GetParameterOptionsInt(param,
                    MainV2.comPort.MAV.cs.firmware.ToString()))
                {
                    options.Add(new Option(pair.Key, pair.Value));
                }
            }
            catch (Exception)
            {
            }
            return options.ToArray();
        }

        /// <summary>A parameter chosen from the list its description gives, or typed as a number when it gives none</summary>
        protected Control MetaChoice(Control parent, string label, string sub, string param)
        {
            Option[] options = MetaOptions(param);
            if (options.Length > 0)
            {
                return Choice(parent, label, sub, param, options);
            }
            return Number(parent, label, sub, param, -1, 1000, 1, "");
        }

        // ------------------------------------------------------------ reading and writing

        private void ShowStatus()
        {
            int changed = 0, missing = 0;
            foreach (Entry entry in entries)
            {
                if (!entry.Present)
                {
                    missing++;
                }
                else if (Differs(entry))
                {
                    changed++;
                }
            }
            changed += ExtraChanged();
            string text = changed == 0 ? "No changes" : changed + " parameters changed, not written yet";
            if (missing > 0)
            {
                text += "  ·  " + missing + " parameters not on the aircraft";
            }
            footer.Left = text;
            footer.LeftColor = changed == 0 ? HL.Muted : HL.Amber;
            footer.Invalidate();
        }

        private void WriteChanged()
        {
            if (!MainV2.comPort.BaseStream.IsOpen)
            {
                CustomMessageBox.Show(MissionPlanner.Hairline.HLLang.T("Not connected to the aircraft"), Strings.ERROR);
                return;
            }
            var failed = new List<string>();
            foreach (Entry entry in entries)
            {
                if (!Differs(entry))
                {
                    continue;
                }
                double value = entry.Read();
                bool ok = false;
                try
                {
                    ok = MainV2.comPort.setParam(entry.Param, value);
                }
                catch (Exception)
                {
                }
                if (ok)
                {
                    entry.Loaded = value;
                    entry.Mark(false);
                }
                else
                {
                    failed.Add(entry.Param);
                }
            }
            WriteExtra(failed);
            ShowStatus();
            root.Invalidate(true);
            if (failed.Count > 0)
            {
                CustomMessageBox.Show("Could not write: " + string.Join(", ", failed.ToArray()), Strings.ERROR);
            }
        }

        private void RefreshFromVehicle()
        {
            if (!MainV2.comPort.BaseStream.IsOpen)
            {
                CustomMessageBox.Show(MissionPlanner.Hairline.HLLang.T("Not connected to the aircraft"), Strings.ERROR);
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
                CustomMessageBox.Show("Could not read the parameters: " + ex.Message, Strings.ERROR);
            }
            Activate();
        }
    }

    /// <summary>
    /// A page whose content is built by the screen which holds it: used where
    /// a screen keeps part of its earlier self, such as a map, beside the new look.
    /// </summary>
    public class HLHostPage : HLPage
    {
        public string Title = "";
        public string Sub = "";
        public Action<HLStack> Content;

        /// <summary>True for a page without the bar which holds its title</summary>
        public bool Bare;

        /// <summary>The least width the page is laid out for; small for a page set into a narrow panel</summary>
        public int Least = 320;

        protected override int LeastWidth
        {
            get { return Least; }
        }

        protected override void Build(HLStack page)
        {
            Heading(Title, Sub);
            HeaderShown(!Bare);
            Footer(false);
            if (Content != null)
            {
                Content(page);
            }
        }

        public void Again()
        {
            Relayout();
        }

        /// <summary>
        /// Lays the page out once more a moment later. A screen is filled while it
        /// is still being put in its place, before it has its size.
        /// </summary>
        public void Later()
        {
            var timer = new Timer();
            timer.Interval = 120;
            timer.Tick += delegate
            {
                timer.Stop();
                timer.Dispose();
                if (!IsDisposed)
                {
                    Relayout();
                    Invalidate(true);
                }
            };
            timer.Start();
        }
    }
}
