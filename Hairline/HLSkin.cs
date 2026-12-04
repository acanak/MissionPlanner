using System;
using System.Drawing;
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
    /// anew: ground, hairlines and the same type. It sets colours and borders
    /// only; what the controls do is left alone.
    /// </summary>
    public static class HLSkin
    {
        private static readonly Color Chosen = Color.FromArgb(30, 34, 40);
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Watched =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Control, object>();

        public static void Apply(Control root)
        {
            if (root == null)
            {
                return;
            }
            // what is drawn in the hairline look already is left alone, with all that is in it
            if (root is HLControl || root is GMap.NET.WindowsForms.GMapControl ||
                root.GetType().IsDefined(typeof(MissionPlanner.Utilities.PreventThemingAttribute), true))
            {
                return;
            }
            One(root);
            foreach (Control child in root.Controls)
            {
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
            if (control is HLControl || control is GMap.NET.WindowsForms.GMapControl)
            {
                return;
            }
            var grid = control as DataGridView;
            if (grid != null)
            {
                Grid(grid);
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
                return;
            }
            var text = control as TextBox;
            if (text != null)
            {
                text.BackColor = HL.Ground;
                text.ForeColor = HL.Text;
                text.BorderStyle = BorderStyle.FixedSingle;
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
            if (control is Splitter)
            {
                control.BackColor = HL.Line;
                return;
            }
            var group = control as GroupBox;
            if (group != null)
            {
                group.BackColor = HL.Ground;
                group.ForeColor = HL.Muted;
                group.FlatStyle = FlatStyle.Flat;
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
            // only what holds other controls takes the ground; a control of a
            // kind not known here keeps the colours it was given
            if (control is Panel || control is UserControl || control is TabPage || control is TabControl ||
                control is SplitContainer || control is Form)
            {
                control.BackColor = HL.Ground;
                control.ForeColor = HL.Text;
            }
        }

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
