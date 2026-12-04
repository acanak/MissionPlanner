using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MissionPlanner.Hairline
{
    /// <summary>A screen which keeps its earlier controls and wants them shown in the hairline look</summary>
    public interface IHLSkinned
    {
        /// <summary>Called each time the screen has been shown or coloured anew</summary>
        void HairlineSkin();
    }

    /// <summary>
    /// The hairline look for the controls of a screen which has not been drawn
    /// anew: ground, hairlines and the same type. It sets colours and borders,
    /// lays a drawn list box over each list box and draws the tabs; what the
    /// controls do is left alone.
    /// </summary>
    public static class HLSkin
    {
        private static readonly Color Chosen = Color.FromArgb(30, 34, 40);
        private static readonly ConditionalWeakTable<Control, object> Watched = new ConditionalWeakTable<Control, object>();
        private static readonly ConditionalWeakTable<Control, object> Grouped = new ConditionalWeakTable<Control, object>();
        private static readonly ConditionalWeakTable<Control, object> Tabbed = new ConditionalWeakTable<Control, object>();
        private static readonly ConditionalWeakTable<Control, object> Darkened = new ConditionalWeakTable<Control, object>();

        // instruments and drawings which have colours of their own
        private static readonly HashSet<string> Own = new HashSet<string>
        {
            "HUD", "GLControl", "SKControl", "SKGLControl", "HSI", "WindDir", "DistanceBar", "AGauge", "QuickView",
            "ZedGraphControl", "GMapControl", "HLControl", "HLPage", "HLScrollPanel", "Gimbal", "VideoControl"
        };

        private static bool Left(Control control)
        {
            for (Type type = control.GetType(); type != null && type != typeof(Control); type = type.BaseType)
            {
                if (Own.Contains(type.Name))
                {
                    return true;
                }
            }
            return control.GetType().IsDefined(typeof(MissionPlanner.Utilities.PreventThemingAttribute), true);
        }

        public static void Apply(Control root)
        {
            if (root == null || root.IsDisposed)
            {
                return;
            }
            // a heading of an earlier page which draws itself: it takes the ground and the quiet ink
            if (root.GetType().Name == "MyLabel")
            {
                root.BackColor = HL.Ground;
                root.ForeColor = HL.Muted;
                return;
            }
            // what is drawn in the hairline look already, or has colours of its own, is left alone with all that is in it
            if (Left(root))
            {
                return;
            }
            One(root);
            if (root is DataGridView)
            {
                return;
            }
            bool map = false;
            foreach (Control child in root.Controls)
            {
                if (child is GMap.NET.WindowsForms.GMapControl)
                {
                    map = true;
                }
            }
            // a copy: laying a list box cover adds to the controls while they are gone through
            var children = new Control[root.Controls.Count];
            root.Controls.CopyTo(children, 0);
            foreach (Control child in children)
            {
                // a label lying on a map is a key to its colours
                if (map && child is Label)
                {
                    continue;
                }
                Apply(child);
            }
            // a page may add rows later, coloured before they are put in: they take the look as they arrive
            if (root is Panel || root is UserControl || root is GroupBox || root is TabPage || root is Form)
            {
                object seen;
                if (!Watched.TryGetValue(root, out seen))
                {
                    Watched.Add(root, null);
                    root.ControlAdded += delegate(object sender, ControlEventArgs e)
                    {
                        try
                        {
                            Apply(e.Control);
                        }
                        catch (Exception)
                        {
                        }
                    };
                }
            }
        }

        private static void One(Control control)
        {
            var grid = control as DataGridView;
            if (grid != null)
            {
                Grid(grid);
                Dark(grid);
                foreach (Control bar in grid.Controls)
                {
                    if (bar is ScrollBar)
                    {
                        Dark(bar);
                    }
                }
                return;
            }
            if (control is MissionPlanner.Controls.MyButton)
            {
                control.Font = HL.Ui(8.5f);
                control.BackColor = HL.Ground;
                return;
            }
            var link = control as LinkLabel;
            if (link != null)
            {
                link.BackColor = HL.Ground;
                link.LinkColor = HL.Accent;
                link.ActiveLinkColor = HL.Bright;
                link.VisitedLinkColor = HL.Accent;
                link.LinkBehavior = LinkBehavior.HoverUnderline;
                return;
            }
            if (control is Label)
            {
                control.BackColor = HL.Ground;
                control.ForeColor = HL.Muted;
                // a bold face made up from another font smears: the face of the look has a real one
                try
                {
                    if (control.Font.Bold)
                    {
                        control.Font = HL.UiBold(Math.Max(7f, Math.Min(12f, control.Font.SizeInPoints)));
                        control.ForeColor = HL.Text;
                    }
                }
                catch (Exception)
                {
                }
                return;
            }
            var text = control as TextBox;
            if (text != null)
            {
                text.BackColor = HL.Ground;
                text.ForeColor = HL.Text;
                text.BorderStyle = BorderStyle.FixedSingle;
                if (text.Multiline)
                {
                    Dark(text);
                }
                return;
            }
            var rich = control as RichTextBox;
            if (rich != null)
            {
                rich.BackColor = HL.Ground;
                rich.ForeColor = HL.Text;
                rich.BorderStyle = BorderStyle.None;
                Dark(rich);
                return;
            }
            var number = control as NumericUpDown;
            if (number != null)
            {
                number.BackColor = HL.Ground;
                number.ForeColor = HL.Text;
                number.BorderStyle = BorderStyle.FixedSingle;
                return;
            }
            var list = control as ComboBox;
            if (list != null)
            {
                list.FlatStyle = FlatStyle.Flat;
                list.BackColor = HL.Ground;
                list.ForeColor = HL.Text;
                HLComboCover.Cover(list);
                return;
            }
            var check = control as CheckBox;
            if (check != null)
            {
                check.FlatStyle = FlatStyle.Flat;
                check.BackColor = HL.Ground;
                check.ForeColor = HL.Text;
                return;
            }
            var radio = control as RadioButton;
            if (radio != null)
            {
                radio.FlatStyle = FlatStyle.Flat;
                radio.BackColor = HL.Ground;
                radio.ForeColor = HL.Text;
                return;
            }
            var rows = control as ListBox;
            if (rows != null)
            {
                rows.BackColor = HL.Ground;
                rows.ForeColor = HL.Text;
                rows.BorderStyle = BorderStyle.FixedSingle;
                Dark(rows);
                return;
            }
            if (control is TreeView || control is ListView)
            {
                control.BackColor = HL.Ground;
                control.ForeColor = HL.Text;
                Dark(control);
                return;
            }
            if (control is Splitter)
            {
                control.BackColor = HL.Line;
                return;
            }
            if (control is TrackBar)
            {
                control.BackColor = HL.Ground;
                return;
            }
            if (control is ScrollBar)
            {
                Dark(control);
                return;
            }
            if (control is ProgressBar)
            {
                return;
            }
            var group = control as GroupBox;
            if (group != null)
            {
                group.BackColor = HL.Ground;
                group.ForeColor = HL.Muted;
                group.FlatStyle = FlatStyle.Flat;
                Groups(group);
                return;
            }
            var tabs = control as TabControl;
            if (tabs != null)
            {
                tabs.BackColor = HL.Ground;
                tabs.ForeColor = HL.Text;
                Tabs(tabs);
                return;
            }
            // only what holds other controls takes the ground; a control of a
            // kind not known here keeps the colours it was given
            if (control is Panel || control is UserControl || control is TabPage || control is SplitContainer || control is Form)
            {
                control.BackColor = HL.Ground;
                control.ForeColor = HL.Text;
                if (control is ScrollableControl && ((ScrollableControl) control).AutoScroll)
                {
                    Dark(control);
                }
            }
        }

        // ------------------------------------------------------------ groups

        /// <summary>A group is drawn as a plate: a thin round outline with its name small at the top</summary>
        private static void Groups(GroupBox group)
        {
            object seen;
            if (Grouped.TryGetValue(group, out seen))
            {
                return;
            }
            Grouped.Add(group, null);
            Own_(group);
            group.Paint += delegate(object sender, PaintEventArgs e)
            {
                try
                {
                    var g = e.Graphics;
                    g.Clear(HL.Ground);
                    HL.Smooth(g);
                    string name = HL.Upper(group.Text ?? "");
                    float from = name == "" ? 0.5f : 7.5f;
                    HL.RoundRect(g, HL.Line, 1, new RectangleF(0.5f, from, group.Width - 1.5f, group.Height - from - 1f), 8);
                    if (name != "")
                    {
                        float wide = HL.Measure(name, HL.Mono(7.5f), 600).Width + 10;
                        using (var ground = new SolidBrush(HL.Ground))
                        {
                            g.FillRectangle(ground, 10, 0, wide, 15);
                        }
                        HL.Text_(g, name, HL.Mono(7.5f), HL.Muted, new RectangleF(14, 1, wide, 14), StringAlignment.Near,
                            StringAlignment.Near);
                    }
                }
                catch (Exception)
                {
                }
            };
        }

        // ------------------------------------------------------------ tabs

        /// <summary>The tabs are drawn here: names on the ground, a line of the accent under the one which shows</summary>
        private static void Tabs(TabControl tabs)
        {
            object seen;
            if (Tabbed.TryGetValue(tabs, out seen))
            {
                return;
            }
            Tabbed.Add(tabs, null);
            // a tab control which fills its place has its names drawn in a row of our own above it
            try
            {
                if (HLTabStrip.Attach(tabs))
                {
                    // the tab control draws nothing of its own any more: no edge round its pages
                    Own_(tabs);
                    tabs.Paint += delegate(object sender, PaintEventArgs e) { e.Graphics.Clear(HL.Ground); };
                    return;
                }
            }
            catch (Exception)
            {
            }
            Own_(tabs);
            tabs.Paint += PaintTabs;
            tabs.SelectedIndexChanged += delegate { tabs.Invalidate(); };
        }

        /// <summary>Has a control leave its drawing to those who listen for it</summary>
        private static void Own_(Control tabs)
        {
            try
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var set = typeof(Control).GetMethod("SetStyle", flags, null, new[] {typeof(ControlStyles), typeof(bool)}, null);
                var update = typeof(Control).GetMethod("UpdateStyles", flags, null, Type.EmptyTypes, null);
                if (set != null)
                {
                    set.Invoke(tabs,
                        new object[] {ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true});
                }
                if (update != null)
                {
                    update.Invoke(tabs, null);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void PaintTabs(object sender, PaintEventArgs e)
        {
            try
            {
                var tabs = (TabControl) sender;
                var g = e.Graphics;
                g.Clear(HL.Ground);
                HL.Smooth(g);
                int under = 0;
                for (int i = 0; i < tabs.TabCount; i++)
                {
                    Rectangle r = tabs.GetTabRect(i);
                    bool shown = i == tabs.SelectedIndex;
                    under = Math.Max(under, r.Bottom);
                    using (var brush = new SolidBrush(shown ? HL.Bright : HL.Muted))
                    using (var format = new StringFormat())
                    {
                        // one line: a name too long for its tab is cut, not broken in two
                        format.Alignment = StringAlignment.Center;
                        format.LineAlignment = StringAlignment.Center;
                        format.FormatFlags = StringFormatFlags.NoWrap;
                        format.Trimming = StringTrimming.EllipsisCharacter;
                        g.DrawString(tabs.TabPages[i].Text, HL.Ui(8.5f), brush, new RectangleF(r.X, r.Y, r.Width, r.Height), format);
                    }
                    if (shown)
                    {
                        HL.Stroke(g, HL.Accent, 2, r.Left + 5, r.Bottom - 1.5f, r.Right - 5, r.Bottom - 1.5f);
                    }
                }
                if (tabs.Alignment == TabAlignment.Top && under > 0)
                {
                    HL.Stroke(g, HL.Line, 1, 0, under + 0.5f, tabs.Width, under + 0.5f);
                }
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------ scroll bars of the system

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr window, string application, string ids);

        private static bool noThemes = Environment.OSVersion.Platform != PlatformID.Win32NT || Type.GetType("Mono.Runtime") != null;

        /// <summary>
        /// Asks Windows to draw the scroll bars of a control dark. Nothing is done
        /// on a system which has no such thing.
        /// </summary>
        public static void Dark(Control control)
        {
            if (noThemes || control == null)
            {
                return;
            }
            object seen;
            if (Darkened.TryGetValue(control, out seen))
            {
                return;
            }
            Darkened.Add(control, null);
            if (control.IsHandleCreated)
            {
                Darken(control);
            }
            control.HandleCreated += delegate { Darken(control); };
        }

        private static void Darken(Control control)
        {
            try
            {
                SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            }
            catch (Exception)
            {
                noThemes = true;
            }
        }

        // ------------------------------------------------------------ tables

        private static void Grid(DataGridView grid)
        {
            grid.BackgroundColor = HL.Ground;
            grid.GridColor = HL.Line;
            grid.BorderStyle = BorderStyle.None;
            grid.EnableHeadersVisualStyles = false;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            var head = new DataGridViewCellStyle(grid.ColumnHeadersDefaultCellStyle);
            head.BackColor = HL.Ground;
            head.ForeColor = HL.Muted;
            head.SelectionBackColor = HL.Ground;
            head.SelectionForeColor = HL.Muted;
            head.Font = HL.Mono(7.5f);
            grid.ColumnHeadersDefaultCellStyle = head;

            var rowHead = new DataGridViewCellStyle(grid.RowHeadersDefaultCellStyle);
            rowHead.BackColor = HL.Ground;
            rowHead.ForeColor = HL.Muted;
            rowHead.SelectionBackColor = Chosen;
            rowHead.SelectionForeColor = HL.Accent;
            rowHead.Font = HL.Mono(7.5f);
            grid.RowHeadersDefaultCellStyle = rowHead;

            foreach (DataGridViewCellStyle cells in new[] {grid.DefaultCellStyle, grid.RowsDefaultCellStyle, grid.AlternatingRowsDefaultCellStyle})
            {
                cells.BackColor = HL.Ground;
                cells.ForeColor = HL.Text;
                cells.SelectionBackColor = Chosen;
                cells.SelectionForeColor = HL.Bright;
            }
            grid.DefaultCellStyle.Font = HL.Mono(8.5f);

            foreach (DataGridViewColumn column in grid.Columns)
            {
                var combo = column as DataGridViewComboBoxColumn;
                if (combo != null)
                {
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton;
                }
                var button = column as DataGridViewButtonColumn;
                if (button != null)
                {
                    button.FlatStyle = FlatStyle.Flat;
                }
                if (column.HasDefaultCellStyle)
                {
                    column.DefaultCellStyle.BackColor = HL.Ground;
                    column.DefaultCellStyle.ForeColor = HL.Text;
                    column.DefaultCellStyle.SelectionBackColor = Chosen;
                    column.DefaultCellStyle.SelectionForeColor = HL.Bright;
                }
            }
        }
    }
}
