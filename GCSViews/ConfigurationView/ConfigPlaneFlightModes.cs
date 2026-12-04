using System;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>The flight modes of a plane in the hairline look: the bands of the switch, where it is now, the mode in each position</summary>
    public class ConfigPlaneFlightModes : HLPage, IDeactivate
    {
        private readonly Timer timer = new Timer();
        private HLModeBand band;
        private HLKeyValue input;
        private double last = -1;

        public ConfigPlaneFlightModes()
        {
            timer.Interval = 250;
            timer.Tick += delegate
            {
                double now = Input();
                if (band != null && Math.Abs(now - last) > 0.5)
                {
                    last = now;
                    band.Invalidate();
                    input.Value = now < 800 ? "no input" : now.ToString("0") + " µs · position " + HLModeBand.Position(now);
                    input.Invalidate();
                }
            };
        }

        /// <summary>The input on the mode channel, as the aircraft reports it</summary>
        private double Input()
        {
            try
            {
                int channel = (int) Current("FLTMODE_CH", 8);
                var property = typeof(CurrentState).GetProperty("ch" + channel + "in");
                return property == null ? 0 : Convert.ToDouble(property.GetValue(MainV2.comPort.MAV.cs, null));
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private string ModeName(int position, Option[] modes)
        {
            int mode = (int) Current("FLTMODE" + position, -1);
            foreach (Option option in modes)
            {
                if ((int) option.Value == mode)
                {
                    return option.Text;
                }
            }
            return mode.ToString();
        }

        protected override void Build(HLStack page)
        {
            Heading("Flight modes", "The mode at each position of the mode switch");
            timer.Stop();
            last = -1;
            Option[] modes = ConfigFBWX.FlightModes();

            var top = Plate(page, "Mode switch", null);
            band = new HLModeBand(position => ModeName(position, modes), Input);
            top.Controls.Add(band);
            input = new HLKeyValue("Input on the mode channel", "");
            top.Controls.Add(input);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);
            var positions = new HLPlate("Positions");
            for (int i = 1; i <= 6; i++)
            {
                Choice(positions, "Flight mode " + i, ConfigFBWX.SwitchBands[i - 1] + " µs", "FLTMODE" + i, modes);
            }
            lower.Add(positions, 1.5f);
            var sw = new HLPlate("Switch");
            Number(sw, "Mode channel", null, "FLTMODE_CH", 1, 16, 1, "");
            Choice(sw, "Initial mode", null, "INITIAL_MODE", modes);
            sw.Controls.Add(new HLText("FBWX does not engage on an airframe without roll and pitch surfaces. Which " +
                                       "profile is tied to each position is on the Profiles page under Config."));
            lower.Add(sw, 1);
            timer.Start();
        }

        public void Deactivate()
        {
            timer.Stop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
