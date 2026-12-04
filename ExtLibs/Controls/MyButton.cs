using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;


using System.Drawing.Drawing2D;

namespace MissionPlanner.Controls
{
    public class MyButton : Button
    {
        bool _mouseover = false;
        bool _mousedown = false;

        internal Color _BGGradTop;
        internal Color _BGGradBot;
        internal Color _TextColor;
        internal Color _TextColorNotEnabled;
        internal Color _Outline;
        internal Color _ColorNotEnabled;
        internal Color _ColorMouseOver;
        internal Color _ColorMouseDown;

        bool inOnPaint = false;

        // The colours of the hairline look. They are repeated here because this
        // file is also built into a project which has no other part of it.
        static readonly Color InkGround = Color.FromArgb(11, 12, 14);
        static readonly Color InkLine = Color.FromArgb(38, 42, 48);
        static readonly Color InkDim = Color.FromArgb(58, 63, 70);
        static readonly Color InkMid = Color.FromArgb(163, 167, 174);
        static readonly Color InkText = Color.FromArgb(231, 232, 234);
        static readonly Color InkAccent = Color.FromArgb(197, 240, 74);

        static void InkRoundRect(Graphics g, Color color, float width, RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            using (var pen = new Pen(color, width))
            {
                if (d < 2)
                {
                    g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                    return;
                }
                float rad = d / 2;
                g.DrawArc(pen, r.X, r.Y, d, d, 180, 90);
                g.DrawArc(pen, r.Right - d, r.Y, d, d, 270, 90);
                g.DrawArc(pen, r.Right - d, r.Bottom - d, d, d, 0, 90);
                g.DrawArc(pen, r.X, r.Bottom - d, d, d, 90, 90);
                g.DrawLine(pen, r.X + rad, r.Y, r.Right - rad, r.Y);
                g.DrawLine(pen, r.Right, r.Y + rad, r.Right, r.Bottom - rad);
                g.DrawLine(pen, r.X + rad, r.Bottom, r.Right - rad, r.Bottom);
                g.DrawLine(pen, r.X, r.Y + rad, r.X, r.Bottom - rad);
            }
        }

        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        [DefaultValue(typeof(Color), "0x94, 0xc1, 0x1f")]
        public Color BGGradTop { get { return _BGGradTop; } set { _BGGradTop = value; this.Invalidate(); } }
        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        [DefaultValue(typeof(Color), "0xcd, 0xe2, 0x96")]
        public Color BGGradBot { get { return _BGGradBot; } set { _BGGradBot = value; this.Invalidate(); } }
        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        [DefaultValue(typeof(Color), "73, 0x2b, 0x3a, 0x03")]
        public Color ColorNotEnabled { get { return _ColorNotEnabled; } set { _ColorNotEnabled = value; this.Invalidate(); } }
        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        [DefaultValue(typeof(Color), "73, 0x2b, 0x3a, 0x03")]
        public Color ColorMouseOver { get { return _ColorMouseOver; } set { _ColorMouseOver = value; this.Invalidate(); } }
        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        [DefaultValue(typeof(Color), "150, 0x2b, 0x3a, 0x03")]
        public Color ColorMouseDown { get { return _ColorMouseDown; } set { _ColorMouseDown = value; this.Invalidate(); } }

        // i want to ignore forecolor
        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        [DefaultValue(typeof(Color), "0x40, 0x57, 0x04")]
        public Color TextColor { get { return _TextColor; } set { _TextColor = value; this.Invalidate(); } }
        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        public Color TextColorNotEnabled { get { return (_TextColorNotEnabled.IsEmpty) ? _TextColor : _TextColorNotEnabled; } set { _TextColorNotEnabled = value; this.Invalidate(); } }
        [System.ComponentModel.Browsable(true), System.ComponentModel.Category("Colors")]
        [DefaultValue(typeof(Color), "0x79, 0x94, 0x29")]
        public Color Outline { get { return _Outline; } set { _Outline = value; this.Invalidate(); } }

        protected override Size DefaultSize => base.DefaultSize;

        public MyButton()
        {
            _BGGradTop = Color.FromArgb(0x94, 0xc1, 0x1f);
            _BGGradBot = Color.FromArgb(0xcd, 0xe2, 0x96);
            _TextColor = Color.FromArgb(0x40, 0x57, 0x04);
            _Outline = Color.FromArgb(0x79, 0x94, 0x29);
            _ColorNotEnabled = Color.FromArgb(73, 0x2b, 0x3a, 0x03);
            _ColorMouseOver = Color.FromArgb(73, 0x2b, 0x3a, 0x03);
            _ColorMouseDown = Color.FromArgb(150, 0x2b, 0x3a, 0x03);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            //base.OnPaint(pevent);

            if (inOnPaint)
                return;

            inOnPaint = true;

            try
            {
                // Drawn in the hairline look: a thin round outline on the colour
                // of what the button lies on. The colours of a theme are not used.
                Graphics gr = pevent.Graphics;

                Color back = this.Parent != null && this.Parent.BackColor.A == 255
                    ? this.Parent.BackColor
                    : InkGround;
                bool light = back.GetBrightness() > 0.6f;

                gr.Clear(back);

                gr.SmoothingMode = SmoothingMode.AntiAlias;
                // letters set on the pixel grid: sharp on Windows
                gr.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                RectangleF outside = new RectangleF(0, 0, this.Width, this.Height);
                RectangleF edge = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
                float radius = Math.Max(2, Math.Min(8, this.Height / 2f - 1));

                Color line;
                if (!this.Enabled)
                    line = InkLine;
                else if (_mousedown)
                    line = InkAccent;
                else if (_mouseover || this.Focused)
                    line = InkMid;
                else
                    line = light ? InkMid : InkDim;

                InkRoundRect(gr, line, 1, edge, radius);

                Color ink;
                if (light)
                    ink = this.Enabled ? InkGround : InkMid;
                else
                    ink = this.Enabled ? (_mousedown ? InkAccent : InkText) : InkDim;

                StringFormat stringFormat = new StringFormat();
                stringFormat.Alignment = StringAlignment.Center;
                stringFormat.LineAlignment = StringAlignment.Center;

                string display = this.Text;
                int amppos = display.IndexOf('&');
                if (amppos != -1)
                    display = display.Remove(amppos, 1);

                using (SolidBrush mybrush = new SolidBrush(ink))
                    gr.DrawString(display, this.Font, mybrush, outside, stringFormat);
            }
            catch { }

            inOnPaint = false;
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            //base.OnPaintBackground(pevent);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _mouseover = true;
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _mouseover = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            _mousedown = true;
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _mousedown = false;
            base.OnMouseUp(mevent);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
        }
    }
}
