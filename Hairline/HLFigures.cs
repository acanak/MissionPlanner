using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace MissionPlanner.Hairline
{
    /// <summary>
    /// The jet of the "stick" figure, drawn in the attitude asked for. Moving
    /// the pointer over it banks and pitches it, as the stick would.
    /// </summary>
    public class HLJet : HLControl
    {
        private class Piece
        {
            public char Kind;
            public bool Fill;
            public List<PointF[]> Runs = new List<PointF[]>();
            public List<bool> Closed = new List<bool>();
        }

        private static readonly Dictionary<string, List<Piece>> parsed = new Dictionary<string, List<Piece>>();
        private string pose = "rest";
        private string rest = "rest";
        public string TagLeft;
        public string TagRight;
        public bool Answers = true;
        public int MaxHeight = 300;

        /// <summary>Draw the whole frame of the figure: for the attitudes which reach past the usual part</summary>
        public bool Wide;

        public HLJet(string pose)
        {
            this.pose = pose;
            rest = pose;
        }

        private static List<Piece> Parse(string name)
        {
            List<Piece> pieces;
            if (parsed.TryGetValue(name, out pieces))
            {
                return pieces;
            }
            pieces = new List<Piece>();
            int index = Array.IndexOf(HLJetData.Names, name);
            if (index >= 0)
            {
                foreach (string entry in HLJetData.Poses[index])
                {
                    var piece = new Piece();
                    piece.Kind = entry[0];
                    piece.Fill = entry[1] == 'f';
                    foreach (string run in entry.Substring(3).Split(new[] {'M'}, StringSplitOptions.RemoveEmptyEntries))
                    {
                        bool closed = run.EndsWith("Z");
                        var points = new List<PointF>();
                        foreach (string pair in run.TrimEnd('Z').Split(new[] {'L'}, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string[] xy = pair.Trim().Split(' ');
                            if (xy.Length == 2)
                            {
                                points.Add(new PointF(float.Parse(xy[0], CultureInfo.InvariantCulture),
                                    float.Parse(xy[1], CultureInfo.InvariantCulture)));
                            }
                        }
                        if (points.Count > 1)
                        {
                            piece.Runs.Add(points.ToArray());
                            piece.Closed.Add(closed);
                        }
                    }
                    pieces.Add(piece);
                }
            }
            parsed[name] = pieces;
            return pieces;
        }

        public override int Measure(int width)
        {
            return Math.Min(MaxHeight, (int) (width * 240f / 260f));
        }

        private void Pose(string next)
        {
            if (next != pose)
            {
                pose = next;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!Answers)
            {
                return;
            }
            float x = e.X / (float) Math.Max(1, Width), y = e.Y / (float) Math.Max(1, Height);
            Pose(x < 0.33f ? "left" : (x > 0.67f ? (y < 0.4f ? "hard" : "right") : (y < 0.4f ? "climb" : "rest")));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Pose(rest);
        }

        protected override void Draw(Graphics g)
        {
            // the part of the figure's frame which holds the jet in every attitude
            float left = Wide ? 30 : 70, top = Wide ? 0 : 60, wide = Wide ? 340 : 260, high = Wide ? 320 : 240;
            float scale = Math.Min(Width / wide, Height / high);
            float ox = (Width - wide * scale) / 2 - left * scale, oy = (Height - high * scale) / 2 - top * scale;
            using (var ground = new SolidBrush(HL.Ground))
            {
                foreach (Piece piece in Parse(pose))
                {
                    Color color = piece.Kind == 'H' ? HL.Accent : (piece.Kind == 'S' ? HL.Bright : (piece.Kind == 'M' ? HL.Mid : HL.Dim));
                    float width = piece.Kind == 'H' ? 1.6f : (piece.Kind == 'S' ? 1.2f : 1f);
                    for (int r = 0; r < piece.Runs.Count; r++)
                    {
                        PointF[] source = piece.Runs[r];
                        var points = new PointF[source.Length];
                        for (int i = 0; i < source.Length; i++)
                        {
                            points[i] = new PointF(ox + source[i].X * scale, oy + source[i].Y * scale);
                        }
                        if (piece.Kind == 'D')
                        {
                            for (int i = 1; i < points.Length; i++)
                            {
                                HL.Dashed(g, color, points[i - 1].X, points[i - 1].Y, points[i].X, points[i].Y);
                            }
                            continue;
                        }
                        using (var pen = new Pen(color, width))
                        {
                            if (piece.Closed[r] && points.Length > 2)
                            {
                                if (piece.Fill)
                                {
                                    g.FillPolygon(ground, points);
                                }
                                g.DrawPolygon(pen, points);
                            }
                            else
                            {
                                g.DrawLines(pen, points);
                            }
                        }
                    }
                }
            }
            if (!string.IsNullOrEmpty(TagLeft))
            {
                HL.Text_(g, TagLeft, HL.Mono(7.5f), HL.Muted, new RectangleF(0, 0, Width / 2f, 16), StringAlignment.Near,
                    StringAlignment.Near);
            }
            if (!string.IsNullOrEmpty(TagRight))
            {
                HL.Text_(g, TagRight, HL.Mono(7.5f), HL.Text, new RectangleF(Width / 2f, 0, Width / 2f, 16),
                    StringAlignment.Far, StringAlignment.Near);
            }
        }
    }

    /// <summary>Base of the small drawings which show values: they read the values when they are painted</summary>
    public abstract class HLChart : HLControl
    {
        protected int Tall = 80;

        public override int Measure(int width)
        {
            return Tall;
        }

        protected static void Label(Graphics g, string text, float x, float y, Color color, StringAlignment across)
        {
            float w = 120;
            float left = across == StringAlignment.Center ? x - w / 2 : (across == StringAlignment.Far ? x - w : x);
            HL.Text_(g, text, HL.Mono(7.5f), color, new RectangleF(left, y, w, 14), across, StringAlignment.Near);
        }

        protected static string Num(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The load factor range allowed, on a scale from -8 to +12 g</summary>
    public class HLGScale : HLChart
    {
        private readonly Func<double> lo, hi;

        public HLGScale(Func<double> lo, Func<double> hi)
        {
            this.lo = lo;
            this.hi = hi;
            Tall = 70;
        }

        protected override void Draw(Graphics g)
        {
            float left = 16, right = Math.Min(Width - 16, 620), y = 30;
            Func<double, float> at = v => left + (right - left) * (float) ((Math.Max(-8, Math.Min(12, v)) + 8) / 20);
            HL.Stroke(g, HL.Dim, 1, left, y, right, y);
            for (int v = -8; v <= 12; v++)
            {
                HL.Stroke(g, HL.Dim, 1, at(v), y, at(v), y + (v % 4 == 0 ? 8 : 4));
                if (v % 4 == 0)
                {
                    Label(g, (v > 0 ? "+" : "") + v, at(v), y + 12, HL.Muted, StringAlignment.Center);
                }
            }
            HL.Dashed(g, HL.Mid, at(1), y - 14, at(1), y - 3);
            Label(g, "1 g", at(1), y - 30, HL.Muted, StringAlignment.Center);
            HL.Stroke(g, HL.Accent, 1.6f, at(lo()), y, at(hi()), y);
            HL.Ring(g, HL.Accent, at(lo()), y, 5);
            HL.Ring(g, HL.Accent, at(hi()), y, 5);
        }
    }

    /// <summary>The speed band: minimum, crossover and maximum, and where the protections work</summary>
    public class HLSpeedStrip : HLChart
    {
        private readonly Func<double> min, max, cross;

        public HLSpeedStrip(Func<double> min, Func<double> max, Func<double> cross)
        {
            this.min = min;
            this.max = max;
            this.cross = cross;
            Tall = 84;
        }

        protected override void Draw(Graphics g)
        {
            double lo = min(), hi = max(), top = Math.Max(10, Math.Ceiling(hi * 1.3 / 10) * 10);
            double xo = cross() > 0 ? cross() : lo * 1.5;
            float left = 16, right = Width - 16, y = 46;
            Func<double, float> at = v => left + (right - left) * (float) (Math.Max(0, Math.Min(top, v)) / top);
            HL.Stroke(g, HL.Dim, 1, left, y, right, y);
            int step = top > 100 ? 20 : (top > 50 ? 10 : 5);
            for (int v = 0; v <= top; v += step)
            {
                HL.Stroke(g, HL.Dim, 1, at(v), y, at(v), y + 8);
                Label(g, v.ToString(), at(v), y + 12, HL.Muted, StringAlignment.Center);
            }
            HL.Stroke(g, HL.Accent, 1.6f, at(lo), y, at(hi), y);
            HL.Stroke(g, HL.Amber, 1.4f, at(lo), y - 6, at(lo * 1.15), y - 6);
            HL.Stroke(g, HL.Amber, 1.4f, at(hi), y - 6, at(hi * 1.1), y - 6);
            HL.Dashed(g, HL.Mid, at(xo), y - 20, at(xo), y);
            Label(g, "geçiş", at(xo), y - 36, HL.Muted, StringAlignment.Center);
            Label(g, "MIN", at(lo), y - 36, HL.Text, StringAlignment.Center);
            Label(g, "MAX", at(hi), y - 36, HL.Text, StringAlignment.Center);
            HL.Ring(g, HL.Accent, at(lo), y, 5);
            HL.Ring(g, HL.Accent, at(hi), y, 5);
        }
    }

    /// <summary>The angle of attack limits on a dial, over a wing section</summary>
    public class HLAoaDial : HLChart
    {
        private readonly Func<double> lo, hi, show;

        public HLAoaDial(Func<double> lo, Func<double> hi, Func<double> show)
        {
            this.lo = lo;
            this.hi = hi;
            this.show = show;
            Tall = 210;
        }

        protected override void Draw(Graphics g)
        {
            float radius = Math.Min(150, Width * 0.42f);
            float cx = Math.Min(Width - 60, Width / 2f + radius * 0.25f) - radius * 0.2f, cy = Height - 62;
            Func<double, float, PointF> on = (a, r) =>
                new PointF(cx + r * (float) Math.Cos(a * Math.PI / 180), cy - r * (float) Math.Sin(a * Math.PI / 180));
            var box = new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2);
            using (var dim = new Pen(HL.Dim, 1))
            using (var accent = new Pen(HL.Accent, 1.6f))
            {
                // angles on screen run clockwise from the right, so an angle of attack is drawn negated
                g.DrawArc(dim, box, -45, 65);
                double a0 = Math.Max(-20, lo()), a1 = Math.Min(45, hi());
                if (a1 > a0)
                {
                    g.DrawArc(accent, box, (float) -a1, (float) (a1 - a0));
                }
            }
            for (int a = -20; a <= 45; a += 5)
            {
                PointF p = on(a, radius - 4), q = on(a, radius + (a % 10 == 0 ? 6 : 3));
                HL.Stroke(g, HL.Dim, 1, p.X, p.Y, q.X, q.Y);
                if (a % 10 == 0)
                {
                    PointF t = on(a, radius + 22);
                    Label(g, a + "°", t.X, t.Y - 7, HL.Muted, StringAlignment.Center);
                }
            }
            HL.Dashed(g, HL.Dim, cx - radius, cy, cx + radius - 10, cy);
            foreach (double a in new[] {lo(), hi()})
            {
                PointF tip = on(Math.Max(-20, Math.Min(45, a)), radius);
                HL.Stroke(g, HL.Accent, 1, cx, cy, tip.X, tip.Y);
                HL.Ring(g, HL.Accent, tip.X, tip.Y, 5);
            }
            PointF s = on(Math.Max(-20, Math.Min(45, show())), radius);
            HL.Dashed(g, HL.Mid, cx, cy, s.X, s.Y);
            HL.Ring(g, HL.Mid, s.X, s.Y, 5);
            // a wing section, its trailing edge at the centre of the dial
            var wing = new[]
            {
                new PointF(cx - radius, cy + 3), new PointF(cx - radius * 0.86f, cy - 6), new PointF(cx - radius * 0.6f, cy - 10),
                new PointF(cx - radius * 0.2f, cy - 7), new PointF(cx, cy), new PointF(cx - radius * 0.4f, cy + 5),
                new PointF(cx - radius * 0.8f, cy + 6)
            };
            using (var ground = new SolidBrush(HL.Ground))
            using (var bright = new Pen(HL.Bright, 1.2f))
            {
                g.FillPolygon(ground, wing);
                g.DrawPolygon(bright, wing);
            }
            Label(g, "hava akışı →", cx - radius, cy + 22, HL.Muted, StringAlignment.Near);
        }
    }

    /// <summary>What a vane reads: the angle against the voltage</summary>
    public class HLVaneChart : HLChart
    {
        private readonly Func<double> zero, scale;

        public HLVaneChart(Func<double> zero, Func<double> scale)
        {
            this.zero = zero;
            this.scale = scale;
            Tall = 150;
        }

        protected override void Draw(Graphics g)
        {
            float left = 30, right = Math.Min(Width - 20, 330), mid = 70, half = 56;
            double vz = zero(), k = scale();
            double a0 = (0 - vz) * k, a1 = (5 - vz) * k, span = Math.Max(1, Math.Max(Math.Abs(a0), Math.Abs(a1)));
            Func<double, float> ax = v => left + (right - left) * (float) (v / 5);
            Func<double, float> ay = a => mid - half * (float) (a / span);
            HL.Stroke(g, HL.Dim, 1, left, mid, right, mid);
            HL.Stroke(g, HL.Dim, 1, left, mid - half - 6, left, mid + half + 6);
            HL.Stroke(g, HL.Bright, 1.2f, ax(0), ay(a0), ax(5), ay(a1));
            float zx = ax(Math.Max(0, Math.Min(5, vz)));
            HL.Dashed(g, HL.Mid, zx, mid, zx, mid + half + 6);
            HL.Ring(g, HL.Accent, zx, mid, 5);
            Label(g, Num(vz) + " V", zx, mid + half + 8, HL.Muted, StringAlignment.Center);
            Label(g, "5 V", right, mid + 4, HL.Muted, StringAlignment.Far);
            Label(g, Num(Math.Max(a0, a1)) + "°", left + 6, mid - half - 8, HL.Muted, StringAlignment.Near);
            Label(g, Num(Math.Min(a0, a1)) + "°", left + 6, mid + half - 8, HL.Muted, StringAlignment.Near);
        }
    }

    /// <summary>How much the nozzles are used against airspeed: full up to a speed, none at twice that</summary>
    public class HLTvcCurve : HLChart
    {
        private readonly Func<double> gain, speed;

        public HLTvcCurve(Func<double> gain, Func<double> speed)
        {
            this.gain = gain;
            this.speed = speed;
            Tall = 190;
        }

        protected override void Draw(Graphics g)
        {
            float left = 36, right = Math.Min(Width - 16, 520), bottom = Height - 34, top = 22;
            double gn = Math.Max(0, Math.Min(4, gain())), sp = speed();
            double far = sp > 0 ? Math.Max(60, Math.Ceiling(sp * 2.4 / 20) * 20) : 60;
            Func<double, float> ax = v => left + (right - left) * (float) (Math.Min(far, v) / far);
            Func<double, float> ay = v => bottom - (bottom - top) * (float) (v / 4);
            HL.Stroke(g, HL.Dim, 1, left, bottom, right, bottom);
            HL.Stroke(g, HL.Dim, 1, left, top, left, bottom);
            for (int v = 0; v <= far; v += (int) (far / 6))
            {
                HL.Stroke(g, HL.Dim, 1, ax(v), bottom, ax(v), bottom + 5);
                Label(g, v.ToString(), ax(v), bottom + 8, HL.Muted, StringAlignment.Center);
            }
            for (int v = 0; v <= 4; v++)
            {
                Label(g, v.ToString(), left - 8, ay(v) - 7, HL.Muted, StringAlignment.Far);
            }
            using (var pen = new Pen(HL.Accent, 1.6f))
            {
                if (sp <= 0)
                {
                    g.DrawLine(pen, ax(0), ay(gn), ax(far), ay(gn));
                }
                else
                {
                    g.DrawLines(pen, new[]
                    {
                        new PointF(ax(0), ay(gn)), new PointF(ax(sp), ay(gn)), new PointF(ax(sp * 2), ay(0)),
                        new PointF(ax(far), ay(0))
                    });
                    HL.Dashed(g, HL.Mid, ax(sp), ay(gn), ax(sp), bottom);
                    HL.Ring(g, HL.Accent, ax(sp), ay(gn), 5);
                }
            }
            Label(g, "nozzle / yüzey açısı", left + 6, 4, HL.Muted, StringAlignment.Near);
            Label(g, "m/s", right, bottom + 20, HL.Muted, StringAlignment.Far);
        }
    }

    /// <summary>The three positions of the profile switch</summary>
    public class HLSwitch3 : HLChart
    {
        private readonly string[] names;

        public HLSwitch3(string[] names)
        {
            this.names = names;
            Tall = 90;
        }

        protected override void Draw(Graphics g)
        {
            float left = 50, right = Math.Min(Width - 50, 330), y = 30;
            string[] where = {"düşük", "orta", "yüksek"};
            HL.Stroke(g, HL.Dim, 1, left, y, right, y);
            for (int i = 0; i < 3; i++)
            {
                float x = left + (right - left) * i / 2f;
                HL.Ring(g, HL.Mid, x, y, 5);
                Label(g, where[i], x, y + 14, HL.Muted, StringAlignment.Center);
                if (i < names.Length)
                {
                    HL.Text_(g, names[i], HL.Ui(8.5f), HL.Text, new RectangleF(x - 70, y + 30, 140, 18), StringAlignment.Center,
                        StringAlignment.Near);
                }
            }
        }
    }

    /// <summary>A radio channel: its name, where its input is now, and the least and most seen while calibrating</summary>
    public class HLChannelBar : HLControl
    {
        public int Number;
        public int Input;
        public int Least;
        public int Most;

        public HLChannelBar(int number, string name)
        {
            Number = number;
            Text = name;
        }

        public override int Measure(int width)
        {
            return 34;
        }

        /// <summary>Shows new values, painting only when one has changed</summary>
        public void Show(int input, int least, int most)
        {
            if (input != Input || least != Least || most != Most)
            {
                Input = input;
                Least = least;
                Most = most;
                Invalidate();
            }
        }

        protected override void Draw(Graphics g)
        {
            HL.Stroke(g, HL.Line, 1, 0, 0.5f, Width, 0.5f);
            float mid = Height / 2f, left = Math.Min(170, Width * 0.3f), right = Width - 56;
            HL.Text_(g, Number.ToString(), HL.Mono(7.5f), HL.Muted, new RectangleF(0, 0, 24, Height), StringAlignment.Near,
                StringAlignment.Center);
            HL.Text_(g, Text, HL.Ui(9), HL.Text, new RectangleF(26, 0, left - 30, Height), StringAlignment.Near,
                StringAlignment.Center);
            Func<double, float> at = v => left + (right - left) * (float) ((Math.Max(800, Math.Min(2200, v)) - 800) / 1400);
            HL.Stroke(g, HL.Dim, 1, left, mid, right, mid);
            bool live = Input >= 800;
            if (Most > Least && Least >= 800)
            {
                HL.Stroke(g, HL.Mid, 1.2f, at(Least), mid, at(Most), mid);
                HL.Stroke(g, HL.Amber, 1, at(Least), mid - 6, at(Least), mid + 6);
                HL.Stroke(g, HL.Amber, 1, at(Most), mid - 6, at(Most), mid + 6);
            }
            if (live)
            {
                HL.Ring(g, HL.Accent, at(Input), mid, 4.5f);
            }
            HL.Text_(g, live ? Input.ToString() : "—", HL.Mono(8), live ? HL.Text : HL.Muted, new RectangleF(right, 0, 56, Height),
                StringAlignment.Far, StringAlignment.Center);
        }
    }

    /// <summary>How far something has got: a name, a line which fills, and a few words on its state</summary>
    public class HLProgress : HLControl
    {
        private int percent;
        private string state = "";
        private Color tone = HL.Accent;

        public HLProgress(string name)
        {
            Text = name;
        }

        public override int Measure(int width)
        {
            return 38;
        }

        public void Show(int percent, string state, Color tone)
        {
            percent = Math.Max(0, Math.Min(100, percent));
            if (percent != this.percent || state != this.state || tone != this.tone)
            {
                this.percent = percent;
                this.state = state;
                this.tone = tone;
                Invalidate();
            }
        }

        protected override void Draw(Graphics g)
        {
            HL.Stroke(g, HL.Line, 1, 0, 0.5f, Width, 0.5f);
            float mid = Height / 2f, left = Math.Min(150, Width * 0.25f), right = Width - Math.Min(260, Width * 0.4f);
            HL.Text_(g, Text, HL.Ui(9), HL.Text, new RectangleF(0, 0, left - 8, Height), StringAlignment.Near, StringAlignment.Center);
            HL.Stroke(g, HL.Dim, 1, left, mid, right, mid);
            float x = left + (right - left) * percent / 100f;
            HL.Stroke(g, tone, 1.6f, left, mid, x, mid);
            HL.Ring(g, tone, x, mid, 4.5f);
            HL.Text_(g, state, HL.Mono(8), HL.Muted, new RectangleF(right + 12, 0, Width - right - 12, Height), StringAlignment.Far,
                StringAlignment.Center);
        }
    }

    /// <summary>A stick of the transmitter seen from above: where it is held, from -1 to 1 on each axis</summary>
    public class HLGimbal : HLControl
    {
        private float across, up;

        public HLGimbal()
        {
            Size = new Size(130, 130);
        }

        public override int Measure(int width)
        {
            return 130;
        }

        public void Show(float x, float y)
        {
            x = Math.Max(-1, Math.Min(1, x));
            y = Math.Max(-1, Math.Min(1, y));
            if (Math.Abs(x - across) > 0.01f || Math.Abs(y - up) > 0.01f)
            {
                across = x;
                up = y;
                Invalidate();
            }
        }

        protected override void Draw(Graphics g)
        {
            float side = Math.Min(Width, Height) - 10, cx = Width / 2f, cy = Height / 2f, reach = side / 2 - 12;
            HL.RoundRect(g, HL.Dim, 1, new RectangleF(cx - side / 2, cy - side / 2, side, side), 14);
            HL.Stroke(g, HL.Line, 1, cx, cy - side / 2 + 6, cx, cy + side / 2 - 6);
            HL.Stroke(g, HL.Line, 1, cx - side / 2 + 6, cy, cx + side / 2 - 6, cy);
            float x = cx + across * reach, y = cy - up * reach;
            HL.Stroke(g, HL.Mid, 1, cx, cy, x, y);
            HL.Ring(g, HL.Accent, x, y, 7);
        }
    }

    /// <summary>The six bands of the mode switch, the mode in each, and where the switch is now</summary>
    public class HLModeBand : HLChart
    {
        private static readonly int[] edges = {900, 1231, 1361, 1491, 1621, 1750, 2100};
        private readonly Func<int, string> name;
        private readonly Func<double> pwm;

        public HLModeBand(Func<int, string> name, Func<double> pwm)
        {
            this.name = name;
            this.pwm = pwm;
            Tall = 78;
        }

        /// <summary>The position of the switch, from 1, for an input; 0 when there is no input</summary>
        public static int Position(double input)
        {
            if (input < 800)
            {
                return 0;
            }
            for (int i = 1; i < 6; i++)
            {
                if (input < edges[i])
                {
                    return i;
                }
            }
            return 6;
        }

        protected override void Draw(Graphics g)
        {
            float left = 16, right = Width - 16, y = 34;
            Func<double, float> at = v => left + (right - left) * (float) ((Math.Max(900, Math.Min(2100, v)) - 900) / 1200);
            double input = pwm();
            int now = Position(input);
            for (int i = 0; i < 6; i++)
            {
                bool on = now == i + 1;
                float a = at(edges[i]) + 3, b = at(edges[i + 1]) - 3;
                HL.Stroke(g, on ? HL.Accent : HL.Mid, on ? 2f : 1.2f, a, y, b, y);
                Label(g, (i + 1).ToString(), (a + b) / 2, y - 22, HL.Muted, StringAlignment.Center);
                HL.Text_(g, name(i + 1), HL.Ui(8.5f), on ? HL.Text : HL.Muted, new RectangleF(a - 10, y + 12, b - a + 20, 18),
                    StringAlignment.Center, StringAlignment.Near);
            }
            if (now > 0)
            {
                HL.Stroke(g, HL.Accent, 1, at(input), y - 8, at(input), y + 8);
                HL.Ring(g, HL.Accent, at(input), y, 5);
            }
        }
    }

    /// <summary>A small plate holding a caption and one control: a cell of the mode rail</summary>
    public class HLCell : HLControl
    {
        public string Caption;
        public Color Border = HL.Line;
        private readonly Control inner;

        public HLCell(string caption, Control inner)
        {
            Caption = caption;
            this.inner = inner;
            Controls.Add(inner);
        }

        public override int Measure(int width)
        {
            inner.SetBounds(12, 36, Math.Max(40, width - 24), inner.Height);
            return 36 + inner.Height + 14;
        }

        protected override void Draw(Graphics g)
        {
            HL.RoundRect(g, Border, 1, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10);
            HL.Text_(g, Caption, HL.Mono(7.5f), HL.Muted, new RectangleF(12, 12, Width - 24, 16), StringAlignment.Near,
                StringAlignment.Near);
        }
    }

    /// <summary>A vehicle drawn in a few lines, seen from above: plane, copter, heli, rover, sub or tracker</summary>
    public class HLVehicle : HLControl
    {
        public string Kind;
        public Color Ink = HL.Mid;
        public int Tall = 96;

        public HLVehicle(string kind)
        {
            Kind = kind;
        }

        public override int Measure(int width)
        {
            return Tall;
        }

        private static void Closed(Graphics g, Pen pen, float cx, float cy, float s, params float[] xy)
        {
            var points = new PointF[xy.Length / 2];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new PointF(cx + xy[i * 2] * s, cy + xy[i * 2 + 1] * s);
            }
            g.DrawPolygon(pen, points);
        }

        protected override void Draw(Graphics g)
        {
            float cx = Width / 2f, cy = Height / 2f, s = Math.Min(Width, Height) / 2f - 10;
            if (s < 8)
            {
                return;
            }
            using (var pen = new Pen(Ink, 1.3f))
            {
                switch (Kind)
                {
                    case "plane":
                        Closed(g, pen, cx, cy, s, 0, -1f, 0.09f, -0.75f, 0.09f, 0.8f, 0, 0.95f, -0.09f, 0.8f, -0.09f, -0.75f);
                        Closed(g, pen, cx, cy, s, 0.09f, -0.3f, 1f, 0.12f, 1f, 0.26f, 0.09f, 0.1f);
                        Closed(g, pen, cx, cy, s, -0.09f, -0.3f, -1f, 0.12f, -1f, 0.26f, -0.09f, 0.1f);
                        Closed(g, pen, cx, cy, s, 0.09f, 0.6f, 0.42f, 0.8f, 0.42f, 0.9f, 0.09f, 0.8f);
                        Closed(g, pen, cx, cy, s, -0.09f, 0.6f, -0.42f, 0.8f, -0.42f, 0.9f, -0.09f, 0.8f);
                        break;
                    case "copter":
                        g.DrawLine(pen, cx - 0.6f * s, cy - 0.6f * s, cx + 0.6f * s, cy + 0.6f * s);
                        g.DrawLine(pen, cx + 0.6f * s, cy - 0.6f * s, cx - 0.6f * s, cy + 0.6f * s);
                        for (int i = 0; i < 4; i++)
                        {
                            float x = cx + (i % 2 == 0 ? -0.6f : 0.6f) * s, y = cy + (i < 2 ? -0.6f : 0.6f) * s;
                            g.DrawEllipse(pen, x - 0.34f * s, y - 0.34f * s, 0.68f * s, 0.68f * s);
                        }
                        HL.Dot(g, HL.Ground, cx, cy, 0.2f * s);
                        g.DrawEllipse(pen, cx - 0.2f * s, cy - 0.2f * s, 0.4f * s, 0.4f * s);
                        break;
                    case "heli":
                        g.DrawEllipse(pen, cx - 0.22f * s, cy - 0.75f * s, 0.44f * s, 0.8f * s);
                        g.DrawLine(pen, cx, cy + 0.05f * s, cx, cy + 0.95f * s);
                        g.DrawLine(pen, cx - 0.2f * s, cy + 0.9f * s, cx + 0.2f * s, cy + 0.9f * s);
                        // the rotor: two blades crossing over the cabin
                        g.DrawLine(pen, cx - 0.95f * s, cy - 0.62f * s, cx + 0.95f * s, cy - 0.08f * s);
                        g.DrawLine(pen, cx + 0.95f * s, cy - 0.62f * s, cx - 0.95f * s, cy - 0.08f * s);
                        HL.Dot(g, Ink, cx, cy - 0.35f * s, 2.2f);
                        break;
                    case "rover":
                        HL.RoundRect(g, Ink, 1.3f, new RectangleF(cx - 0.42f * s, cy - 0.85f * s, 0.84f * s, 1.7f * s), 6);
                        for (int i = 0; i < 4; i++)
                        {
                            float x = cx + (i % 2 == 0 ? -0.72f : 0.5f) * s, y = cy + (i < 2 ? -0.7f : 0.3f) * s;
                            HL.RoundRect(g, Ink, 1.3f, new RectangleF(x, y, 0.22f * s, 0.4f * s), 2);
                        }
                        g.DrawLine(pen, cx - 0.25f * s, cy - 0.45f * s, cx + 0.25f * s, cy - 0.45f * s);
                        break;
                    case "sub":
                        g.DrawEllipse(pen, cx - 0.3f * s, cy - 0.95f * s, 0.6f * s, 1.75f * s);
                        HL.RoundRect(g, Ink, 1.3f, new RectangleF(cx - 0.1f * s, cy - 0.45f * s, 0.2f * s, 0.4f * s), 3);
                        g.DrawLine(pen, cx - 0.5f * s, cy + 0.55f * s, cx + 0.5f * s, cy + 0.55f * s);
                        g.DrawLine(pen, cx, cy + 0.8f * s, cx, cy + 0.98f * s);
                        g.DrawLine(pen, cx - 0.2f * s, cy + 0.98f * s, cx + 0.2f * s, cy + 0.98f * s);
                        break;
                    default:
                        // a dish on a mast, seen from the side
                        g.DrawLine(pen, cx - 0.5f * s, cy + 0.9f * s, cx + 0.5f * s, cy + 0.9f * s);
                        g.DrawLine(pen, cx, cy + 0.9f * s, cx, cy + 0.1f * s);
                        g.DrawArc(pen, cx - 0.7f * s, cy - 0.9f * s, 1.4f * s, 1.4f * s, 45, 180);
                        g.DrawLine(pen, cx - 0.5f * s, cy + 0.3f * s, cx + 0.5f * s, cy - 0.7f * s);
                        g.DrawLine(pen, cx, cy - 0.2f * s, cx + 0.4f * s, cy - 0.6f * s + 0.0f * s);
                        HL.Dot(g, HL.Accent, cx + 0.42f * s, cy - 0.62f * s, 2.5f);
                        break;
                }
            }
        }
    }
}
