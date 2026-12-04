using System.Collections.Generic;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>FBWX flight mode: mode switch, stick rates, load factor demand and options</summary>
    public class ConfigFBWX : HLPage
    {
        public const int FBWX_MODE = 27;

        /// <summary>The flight modes of the vehicle, with FBWX which the mode list of the planner does not know</summary>
        public static Option[] FlightModes()
        {
            var options = new List<Option>();
            try
            {
                foreach (var mode in MissionPlanner.ArduPilot.Common.getModesList(MainV2.comPort.MAV.cs.firmware))
                {
                    if (mode.Key != FBWX_MODE)
                    {
                        options.Add(new Option(mode.Key, mode.Value));
                    }
                }
            }
            catch (System.Exception)
            {
            }
            if (HasParam("FBWX_RLL_RATE"))
            {
                options.Add(new Option(FBWX_MODE, "FBWX"));
            }
            return options.ToArray();
        }

        /// <summary>The six positions of the mode switch, each a cell holding a list</summary>
        public static readonly string[] SwitchBands = {"900–1230", "1231–1360", "1361–1490", "1491–1620", "1621–1749", "1750–2100"};

        protected override void Build(HLStack page)
        {
            Heading("FBWX", "Mod, çubuk hızları ve yük faktörü");

            var top = new HLColumns();
            page.Controls.Add(top);
            var figure = new HLPlate();
            var jet = new HLJet("right");
            jet.TagLeft = "stick";
            figure.Controls.Add(jet);
            figure.Controls.Add(new HLText("İşaretçi çubuk gibidir: kuyruk yüzeyleri önce döner, gövde arkadan yatar. " +
                                           "Tam çubukta istenen hızlar yandaki ayarlardır."));
            top.Add(figure, 1);
            var rates = new HLPlate("Çubuk hızları");
            rates.Controls.Add(new HLText("Tam çubukta istenen gövde ekseni hızları."));
            Number(rates, "Roll hızı", null, "FBWX_RLL_RATE", 10, 720, 1, "°/s");
            Number(rates, "Pitch hızı", "geçiş hızının altında", "FBWX_PIT_RATE", 10, 360, 1, "°/s");
            Number(rates, "Yaw hızı", null, "FBWX_YAW_RATE", 0, 180, 1, "°/s");
            Number(rates, "Tutum tutma zaman sabiti", null, "FBWX_HOLD_TC", 0.05, 1, 0.05, "s");
            top.Add(rates, 1.9f);

            var modes = Plate(page, "Mod anahtarı",
                "FBWX'i anahtarın bir konumuna atayın. Roll ve pitch yüzeyi olmayan gövdede mod devreye girmez.");
            var rail = new HLFlow();
            rail.EqualCells = 6;
            Option[] list = FlightModes();
            for (int i = 1; i <= 6; i++)
            {
                rail.Controls.Add(new HLCell(i + " · " + SwitchBands[i - 1], ChoiceCell("FLTMODE" + i, list)));
            }
            modes.Controls.Add(rail);

            var bottom = new HLColumns();
            bottom.EqualHeight = false;
            page.Controls.Add(bottom);
            var load = new HLPlate("Yük faktörü komutu");
            load.Controls.Add(new HLText("Geçiş hızının üstünde pitch çubuğu g ister. Hızlı uçakta NZ kazançlarını düşük başlatın."));
            load.Controls.Add(new HLGScale(() => Current("FBWX_G_MIN", -2), () => Current("FBWX_G_MAX", 4)));
            Number(load, "En yüksek yük faktörü", null, "FBWX_G_MAX", 1.5, 12, 0.5, "g");
            Number(load, "En düşük yük faktörü", null, "FBWX_G_MIN", -8, 0.5, 0.5, "g");
            Number(load, "Geçiş hızı", "0 = 1,5 × AIRSPEED_MIN", "FBWX_XOVER_SPD", 0, 100, 1, "m/s");
            Number(load, "g hatası kazancı", null, "FBWX_NZ_P", 0, 60, 0.5, "°/s/g");
            Number(load, "g hatası integrali", null, "FBWX_NZ_I", 0, 120, 0.5, "");
            Number(load, "Dönüş telafisi açısı", null, "FBWX_TCOMP_ANG", 0, 75, 1, "°");
            bottom.Add(load, 1.4f);

            var options = new HLPlate("Seçenekler");
            options.Controls.Add(new HLText("FBWX_OPTIONS", HL.Muted, HL.Mono(7.5f)));
            Bits(options, "FBWX_OPTIONS",
                "Düşük hızda gaz ekle (gaz çubuğu tam kapalıyken çalışmaz)",
                "Aşırı hız koruması",
                "AHRS arızasında FBWA'ya geç",
                "Eksenel roll");
            Number(options, "Sabit yarıçaplı loop hızı", "0 = kapalı", "FBWX_RAD_SPD", 0, 100, 1, "m/s");
            bottom.Add(options, 1);
        }
    }
}
