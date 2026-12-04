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
                    input.Value = now < 800 ? "giriş yok" : now.ToString("0") + " µs · konum " + HLModeBand.Position(now);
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
            Heading("Uçuş modları", "Mod anahtarının her konumundaki mod");
            timer.Stop();
            last = -1;
            Option[] modes = ConfigFBWX.FlightModes();

            var top = Plate(page, "Mod anahtarı", null);
            band = new HLModeBand(position => ModeName(position, modes), Input);
            top.Controls.Add(band);
            input = new HLKeyValue("Mod kanalındaki giriş", "");
            top.Controls.Add(input);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);
            var positions = new HLPlate("Konumlar");
            for (int i = 1; i <= 6; i++)
            {
                Choice(positions, "Uçuş modu " + i, ConfigFBWX.SwitchBands[i - 1] + " µs", "FLTMODE" + i, modes);
            }
            lower.Add(positions, 1.5f);
            var sw = new HLPlate("Anahtar");
            Number(sw, "Mod kanalı", null, "FLTMODE_CH", 1, 16, 1, "");
            Choice(sw, "Başlangıç modu", null, "INITIAL_MODE", modes);
            sw.Controls.Add(new HLText("FBWX roll ve pitch yüzeyi olmayan gövdede devreye girmez. Her konuma hangi " +
                                       "profilin bağlı olduğu Config altındaki Profiller sayfasındadır."));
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
