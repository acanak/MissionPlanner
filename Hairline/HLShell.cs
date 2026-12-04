using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MissionPlanner.Hairline
{
    /// <summary>
    /// The top bar in the hairline look: the names of the screens as plain
    /// text, a line under the one which is open, and the connect button as an
    /// outline with a dot which lights when the link is up.
    /// </summary>
    public class HLMenuRenderer : ToolStripRenderer
    {
        /// <summary>The screen which is open</summary>
        public static ToolStripItem Selected;

        /// <summary>The item which opens and closes the link</summary>
        public static ToolStripItem Connect;

        private static bool lined;
        private static readonly System.Collections.Generic.List<ComboBox> mirrored = new System.Collections.Generic.List<ComboBox>();

        private static bool Connected()
        {
            try
            {
                return MainV2.comPort != null && MainV2.comPort.BaseStream != null && MainV2.comPort.BaseStream.IsOpen;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string Shown(string text)
        {
            // the names come in capitals: shown with one capital, as the rest of the look writes
            text = (text ?? "").Replace("&", "").Trim();
            return text.Length < 2 ? text : text.Substring(0, 1).ToUpperInvariant() + text.Substring(1).ToLowerInvariant();
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var ground = new SolidBrush(HL.Ground))
            {
                e.Graphics.FillRectangle(ground, e.AffectedBounds);
            }
            using (var line = new Pen(HL.Line))
            {
                e.Graphics.DrawLine(line, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            ToolStripItem item = e.Item;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var ground = new SolidBrush(HL.Ground))
            {
                g.FillRectangle(ground, 0, 0, item.Width, item.Height - 1);
            }
            if (item == Connect)
            {
                HL.RoundRect(g, Connected() ? HL.Accent : (item.Selected ? HL.Mid : HL.Dim), 1,
                    new RectangleF(4.5f, 7.5f, item.Width - 10, item.Height - 17), 10);
                HL.Dot(g, Connected() ? HL.Accent : HL.Dim, 20, (item.Height - 1) / 2f, 3.5f);
            }
            else if (item == Selected)
            {
                HL.Stroke(g, HL.Accent, 1.6f, 10, item.Height - 2.5f, item.Width - 10, item.Height - 2.5f);
            }
        }

        protected override void OnRenderLabelBackground(ToolStripItemRenderEventArgs e)
        {
            using (var ground = new SolidBrush(HL.Ground))
            {
                e.Graphics.FillRectangle(ground, 0, 0, e.Item.Width, e.Item.Height - 1);
            }
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            base.OnRenderItemImage(e);
            if (!(e.Item.Owner is ToolStripDropDown))
            {
                // an image which fills its item is not to break the line under the bar
                using (var line = new Pen(HL.Line))
                {
                    e.Graphics.DrawLine(line, 0, e.Item.Height - 1, e.Item.Width, e.Item.Height - 1);
                }
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            ToolStripItem item = e.Item;
            if (item.Owner is ToolStripDropDown)
            {
                // a menu which drops down keeps the look it has
                base.OnRenderItemText(e);
                return;
            }
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            bool connect = item == Connect;
            Color ink = connect ? HL.Text : (item == Selected ? HL.Text : (item.Selected ? HL.Bright : HL.Muted));
            var box = connect
                ? new RectangleF(30, 0, item.Width - 38, item.Height - 1)
                : new RectangleF(0, 0, item.Width, item.Height - 1);
            HL.Text_(e.Graphics, Shown(e.Text), HL.Ui(9.5f), ink, box, connect ? StringAlignment.Near : StringAlignment.Center,
                StringAlignment.Center);
        }

        /// <summary>
        /// Puts the top bar into the hairline look. Called again whenever the
        /// planner has put its icons and colours back.
        /// </summary>
        public static void Style(MenuStrip menu, ToolStripItem connect, ToolStripItem[] screens, Control connection)
        {
            HLDropRenderer.Use();
            // the first screen is named for what is done there
            try
            {
                if (screens != null && screens.Length > 0)
                {
                    screens[0].Text = HLLang.T("FLIGHT");
                }
            }
            catch (Exception)
            {
            }
            try
            {
                Connect = connect;
                if (!(menu.Renderer is HLMenuRenderer))
                {
                    menu.Renderer = new HLMenuRenderer();
                }
                menu.BackgroundImage = null;
                menu.BackColor = HL.Ground;
                menu.ForeColor = HL.Text;
                menu.AutoSize = false;
                menu.Height = 52;
                menu.Padding = new Padding(8, 0, 8, 0);
                foreach (ToolStripItem item in screens)
                {
                    item.DisplayStyle = ToolStripItemDisplayStyle.Text;
                    item.BackgroundImage = null;
                    item.BackColor = HL.Ground;
                    item.AutoSize = false;
                    item.Size = new Size((int) HL.Measure(Shown(item.Text), HL.Ui(9.5f), 400).Width + 30, 51);
                }
                connect.DisplayStyle = ToolStripItemDisplayStyle.Text;
                connect.BackgroundImage = null;
                connect.BackColor = HL.Ground;
                connect.AutoSize = false;
                connect.Size = new Size(132, 51);
                if (connection != null)
                {
                    connection.BackgroundImage = null;
                    connection.BackColor = HL.Ground;
                    connection.ForeColor = HL.Text;
                    var lists = new System.Collections.Generic.List<ComboBox>();
                    foreach (Control inner in connection.Controls)
                    {
                        var list = inner as ComboBox;
                        if (list != null && !mirrored.Contains(list))
                        {
                            mirrored.Add(list);
                            lists.Add(list);
                        }
                        var link = inner as LinkLabel;
                        if (link != null)
                        {
                            link.LinkColor = HL.Muted;
                            link.ActiveLinkColor = HL.Text;
                            link.VisitedLinkColor = HL.Muted;
                            link.BackColor = HL.Ground;
                        }
                    }
                    foreach (ComboBox list in lists)
                    {
                        // drawn in the hairline look; the list box itself stays what the planner reads and sets
                        new HLComboMirror(list);
                    }
                    if (!lined)
                    {
                        // the line under the bar runs on under the lists as well
                        lined = true;
                        connection.Paint += delegate(object sender, PaintEventArgs e)
                        {
                            var host = (Control) sender;
                            using (var line = new Pen(HL.Line))
                            {
                                e.Graphics.DrawLine(line, 0, host.Height - 1, host.Width, host.Height - 1);
                            }
                        };
                    }
                }
                menu.Invalidate();
            }
            catch (Exception)
            {
                // the bar keeps the look it had
            }
        }
    }

    /// <summary>
    /// Menus which open under the pointer or drop from another menu, in the
    /// hairline look: the ground, a thin edge, the entry under the pointer on
    /// a slightly lighter band, ticks and arrows in the accent.
    /// </summary>
    public class HLDropRenderer : ToolStripRenderer
    {
        private static bool used;

        /// <summary>Has every menu which names no renderer of its own drawn here</summary>
        public static void Use()
        {
            if (used)
            {
                return;
            }
            used = true;
            try
            {
                ToolStripManager.Renderer = new HLDropRenderer();
            }
            catch (Exception)
            {
            }
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var ground = new SolidBrush(HL.Ground))
            {
                e.Graphics.FillRectangle(ground, e.AffectedBounds);
            }
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using (var ground = new SolidBrush(HL.Ground))
            {
                e.Graphics.FillRectangle(ground, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var edge = new Pen(HL.Dim))
            {
                e.Graphics.DrawRectangle(edge, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        private static void Band(ToolStripItemRenderEventArgs e)
        {
            bool lit = e.Item.Enabled && (e.Item.Selected || e.Item.Pressed);
            using (var back = new SolidBrush(lit ? HL.Line : HL.Ground))
            {
                e.Graphics.FillRectangle(back, 2, 0, e.Item.Width - 4, e.Item.Height);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Band(e);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            Band(e);
        }

        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e)
        {
            Band(e);
        }

        protected override void OnRenderLabelBackground(ToolStripItemRenderEventArgs e)
        {
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? HL.Dim : (e.Item.Selected || e.Item.Pressed ? HL.Bright : HL.Text);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (var line = new Pen(HL.Line))
            {
                if (e.Vertical)
                {
                    e.Graphics.DrawLine(line, e.Item.Width / 2, 4, e.Item.Width / 2, e.Item.Height - 4);
                }
                else
                {
                    e.Graphics.DrawLine(line, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
                }
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item != null && !e.Item.Enabled ? HL.Dim : HL.Muted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // a tick in the accent
            Rectangle r = e.ImageRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            using (var pen = new Pen(HL.Accent, 1.6f))
            {
                e.Graphics.DrawLines(pen, new[] {new PointF(cx - 4, cy), new PointF(cx - 1, cy + 3), new PointF(cx + 4.5f, cy - 3.5f)});
            }
        }
    }
}
