using System;
using System.Drawing;

namespace MissionPlanner.Controls
{
    /// <summary>
    /// The colours of the hairline look, and the two shapes drawn with them
    /// in this library. The screens of the planner take the same colours from
    /// here, so there is one place which names them.
    /// </summary>
    public static class HairlineInk
    {
        public static readonly Color Ground = Color.FromArgb(11, 12, 14);
        public static readonly Color Line = Color.FromArgb(38, 42, 48);
        public static readonly Color Dim = Color.FromArgb(58, 63, 70);
        public static readonly Color Mid = Color.FromArgb(163, 167, 174);
        public static readonly Color Muted = Color.FromArgb(148, 153, 161);
        public static readonly Color Text = Color.FromArgb(231, 232, 234);
        public static readonly Color Bright = Color.FromArgb(243, 244, 245);
        public static readonly Color Accent = Color.FromArgb(197, 240, 74);
        public static readonly Color Amber = Color.FromArgb(242, 180, 80);

        /// <summary>The outline of a rectangle with round corners, from arcs and lines</summary>
        public static void RoundRect(Graphics g, Color color, float width, RectangleF r, float radius)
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

        public static void Dot(Graphics g, Color color, float x, float y, float radius, bool filled)
        {
            if (filled)
            {
                using (var brush = new SolidBrush(color))
                {
                    g.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
                }
            }
            else
            {
                using (var pen = new Pen(color, 1))
                {
                    g.DrawEllipse(pen, x - radius, y - radius, radius * 2, radius * 2);
                }
            }
        }
    }
}
