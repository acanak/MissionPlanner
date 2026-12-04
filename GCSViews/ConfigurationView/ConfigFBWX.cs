using System.Collections.Generic;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>FBWX flight mode: mode switch, stick rates, load factor demand and options</summary>
    public class ConfigFBWX : FbwxParamPage
    {
        public const int FBWX_MODE = 27;

        /// <summary>The flight modes of the vehicle, with FBWX which older mode lists do not have</summary>
        public static Option[] FlightModes()
        {
            var options = new List<Option>();
            bool found = false;
            try
            {
                foreach (var mode in MissionPlanner.ArduPilot.Common.getModesList(MainV2.comPort.MAV.cs.firmware))
                {
                    if (mode.Key == FBWX_MODE)
                    {
                        // the mode list of the planner does not know this firmware
                        continue;
                    }
                    options.Add(new Option(mode.Key, mode.Value + " (" + mode.Key + ")"));
                }
            }
            catch (System.Exception)
            {
            }
            if (!found && HasParam("FBWX_RLL_RATE"))
            {
                options.Add(new Option(FBWX_MODE, "FBWX (" + FBWX_MODE + ")"));
            }
            return options.ToArray();
        }

        protected override void Build()
        {
            Heading = "FBWX — Genel";

            var modes = Card("Mod atama",
                "FBWX'i uçuş modu anahtarının bir konumuna atayın. Roll ve pitch yüzeyi olmayan gövdede mod devreye girmez.");
            for (int i = 1; i <= 6; i++)
            {
                Choice(modes, "Uçuş modu " + i, "FLTMODE" + i, FlightModes());
            }

            var rates = Card("Çubuk hızları", "Tam çubukta istenen gövde ekseni hızları.");
            Number(rates, "Roll hızı", "FBWX_RLL_RATE", 10, 720, 1, "°/s");
            Number(rates, "Pitch hızı (geçiş hızının altında)", "FBWX_PIT_RATE", 10, 360, 1, "°/s");
            Number(rates, "Yaw hızı", "FBWX_YAW_RATE", 0, 180, 1, "°/s");
            Number(rates, "Tutum tutma zaman sabiti", "FBWX_HOLD_TC", 0.05, 1, 0.05, "s");

            var load = Card("Yük faktörü komutu",
                "Geçiş hızının üstünde pitch çubuğu g ister. Hızlı uçakta NZ kazançlarını düşük başlatın.");
            Number(load, "En yüksek yük faktörü", "FBWX_G_MAX", 1.5, 12, 0.5, "g");
            Number(load, "En düşük yük faktörü", "FBWX_G_MIN", -8, 0.5, 0.5, "g");
            Number(load, "Geçiş hızı (0 = 1,5 × AIRSPEED_MIN)", "FBWX_XOVER_SPD", -1, 100, 1, "m/s");
            Number(load, "g hatası kazancı", "FBWX_NZ_P", 0, 60, 0.5, "°/s/g");
            Number(load, "g hatası integrali", "FBWX_NZ_I", 0, 120, 0.5, "");
            Number(load, "Dönüş telafisi açısı", "FBWX_TCOMP_ANG", 0, 75, 1, "°");

            var options = Card("Seçenekler", null);
            Bits(options, "FBWX_OPTIONS",
                "Düşük hızda gaz ekle (gaz çubuğu tam kapalıyken çalışmaz)",
                "Aşırı hız koruması",
                "AHRS arızasında FBWA'ya geç",
                "Eksenel roll");
            Number(options, "Sabit yarıçaplı loop hızı (0 = kapalı)", "FBWX_RAD_SPD", 0, 100, 1, "m/s");
        }
    }
}
