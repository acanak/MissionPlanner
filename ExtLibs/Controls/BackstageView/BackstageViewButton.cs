using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MissionPlanner.Controls.BackstageView
{
    public class BackstageViewButton : Control
    {
        private bool _isSelected;

        internal Color ContentPageColor = Color.Gray;
        internal Color PencilBorderColor = Color.White;
        internal Color SelectedTextColor = Color.White;
        internal Color UnSelectedTextColor = Color.Gray;
        internal Color HighlightColor1 = SystemColors.Highlight;
        internal Color HighlightColor2 = SystemColors.MenuHighlight;
        private bool _isMouseOver;

        //internal Color HighlightColor1 = Color.FromArgb(0x94, 0xc1, 0x1f);
        //internal Color HighlightColor2 = Color.FromArgb(0xcd, 0xe2, 0x96);

        public BackstageViewButton()
        {
            this.SuspendLayout();

            SetStyle(ControlStyles.ResizeRedraw, true);

            this.Width = 150;
            this.Height = 30;
            
            this.ResumeLayout(false);
        }

        /// <summary>
        /// Whether this button should show the selected style
        /// </summary>
        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;

                    this.Invalidate();
                }
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            base.OnPaintBackground(pevent);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
        }

        /// <summary>The page has pages under it, shown when it is opened</summary>
        public bool IsParent;

        /// <summary>The page is shown under another</summary>
        public bool IsChild;

        public bool IsExpanded;

        private static readonly Font face = new Font("Segoe UI", 9f, FontStyle.Regular);

        /// <summary>
        /// Drawn in the hairline look: a dot and the name, a round outline
        /// around the page which is open, a chevron on a page with pages
        /// under it. The colours given by a theme are not used.
        /// </summary>
        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var ground = new SolidBrush(HairlineInk.Ground))
            {
                g.FillRectangle(ground, ClientRectangle);
            }
            using (var line = new Pen(HairlineInk.Line))
            {
                g.DrawLine(line, Width - 1, 0, Width - 1, Height);
            }

            float mid = Height / 2f;
            float indent = IsChild ? 28 : 16;
            if (_isSelected)
            {
                HairlineInk.RoundRect(g, HairlineInk.Line, 1, new RectangleF(7.5f, 2.5f, Width - 17, Height - 5), 9);
            }
            if (IsParent)
            {
                // a chevron, pointing down once the page is opened
                using (var pen = new Pen(_isSelected || _isMouseOver ? HairlineInk.Text : HairlineInk.Muted, 1.2f))
                {
                    if (IsExpanded)
                    {
                        g.DrawLines(pen, new[] {new PointF(indent - 4, mid - 2), new PointF(indent, mid + 2), new PointF(indent + 4, mid - 2)});
                    }
                    else
                    {
                        g.DrawLines(pen, new[] {new PointF(indent - 2, mid - 4), new PointF(indent + 2, mid), new PointF(indent - 2, mid + 4)});
                    }
                }
            }
            else
            {
                HairlineInk.Dot(g, _isSelected ? HairlineInk.Accent : HairlineInk.Dim, indent, mid, 3.5f, _isSelected);
            }
            Color ink = _isSelected ? HairlineInk.Text : (_isMouseOver ? HairlineInk.Bright : HairlineInk.Muted);
            using (var brush = new SolidBrush(ink))
            using (var format = new StringFormat())
            {
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(Text, face, brush, new RectangleF(indent + 12, 0, Width - indent - 22, Height), format);
            }
        }


        protected override void OnMouseEnter(EventArgs e)
        {
            _isMouseOver = true;
            base.OnMouseEnter(e);
            this.Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isMouseOver = false;
            base.OnMouseLeave(e);
            this.Invalidate();

        }

        /*
        // This IS necessary for transparency - windows only..... remove it
        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TRANSPARENT = 0x20;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT;
                return cp;
            }
        }
         */
    }
}