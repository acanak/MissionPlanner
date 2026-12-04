using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MissionPlanner.Controls.BackstageView
{
    public class BackStageViewMenuPanel : Panel
    {
        internal Color GradColor = Color.White;
        internal Color PencilBorderColor = Color.White;

        private const int GradientWidth = 20;

        public BackStageViewMenuPanel()
        {
            this.SetStyle(ControlStyles.UserPaint, true);

            HorizontalScroll.Enabled = false;
            HorizontalScroll.Visible = false;
            HorizontalScroll.Maximum = 0;
            HScroll = false;
            AutoScroll = true;
        }

        /// <summary>The ground of the hairline look, and one line down the right edge</summary>
        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using (var ground = new SolidBrush(HairlineInk.Ground))
            {
                pevent.Graphics.FillRectangle(ground, ClientRectangle);
            }
            using (var line = new Pen(HairlineInk.Line))
            {
                pevent.Graphics.DrawLine(line, Width - 1, 0, Width - 1, Height);
            }
        }

        protected override void OnResize(System.EventArgs eventargs)
        {
            base.OnResize(eventargs);
            this.Invalidate();
        }

        public void PaintBackground(PaintEventArgs pevent)
        {
            OnPaintBackground(pevent);
        }
    }
}