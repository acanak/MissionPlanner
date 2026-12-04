using System.Collections.Generic;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>FBWX thrust vectoring nozzles and the surfaces found on the outputs</summary>
    public class ConfigFBWXThrustVector : HLPage
    {
        public const int MAX_OUTPUTS = 16;

        /// <summary>The outputs which have one of the given functions, as "SERVO2, SERVO5"</summary>
        public static string OutputsWith(params int[] functions)
        {
            var found = new List<string>();
            for (int n = 1; n <= MAX_OUTPUTS; n++)
            {
                int function = (int) ParamValue("SERVO" + n + "_FUNCTION", -1);
                foreach (int wanted in functions)
                {
                    if (function == wanted)
                    {
                        found.Add("SERVO" + n);
                    }
                }
            }
            return found.Count == 0 ? "yok" : string.Join(", ", found.ToArray());
        }

        private static void Line(HLPlate plate, string label, params int[] functions)
        {
            string outputs = OutputsWith(functions);
            var line = new HLKeyValue(label, outputs);
            line.ValueColor = outputs == "yok" ? HL.Muted : HL.Accent;
            plate.Controls.Add(line);
        }

        protected override void Build(HLStack page)
        {
            Heading("FBWX Nozzle", "Thrust vectoring ve tahsis");

            var top = new HLColumns();
            page.Controls.Add(top);
            var figure = new HLPlate();
            var jet = new HLJet("climb");
            jet.TagLeft = "stick";
            figure.Controls.Add(jet);
            figure.Controls.Add(new HLText("Nozzle açısı, aynı eksendeki yüzey açısının bir oranıdır. " +
                                           "Sol ve sağ nozzle birlikte pitch, ayrı hareket edince roll verir."));
            top.Add(figure, 1);
            var gain = new HLPlate("Kazanç ve hız");
            gain.Controls.Add(new HLTvcCurve(() => Current("FBWX_TVC_GAIN", 1), () => Current("FBWX_TVC_SPD", 0)));
            Number(gain, "Nozzle kazancı", "0 = nozzle ortada kalır", "FBWX_TVC_GAIN", 0, 4, 0.1, "");
            Number(gain, "Tam kullanım hızı", "0 = her hızda tam; üstünde azalır, iki katında sıfır", "FBWX_TVC_SPD", 0, 100, 1,
                "m/s");
            top.Add(gain, 1.9f);

            var bottom = new HLColumns();
            bottom.EqualHeight = false;
            page.Controls.Add(bottom);
            var nozzles = new HLPlate("Nozzle düzeni");
            nozzles.Controls.Add(new HLText("Düzen, servo çıkışlarına atanan işlevlerden belirlenir."));
            Line(nozzles, "Pitch nozzle · işlev 190", 190);
            Line(nozzles, "Yaw nozzle · işlev 191", 191);
            Line(nozzles, "Sol nozzle · işlev 192", 192);
            Line(nozzles, "Sağ nozzle · işlev 193", 193);
            bottom.Add(nozzles, 1);
            var surfaces = new HLPlate("Pitch öncelikli tahsis");
            surfaces.Controls.Add(new HLText("Elevon ve V-kuyrukta yüzey doyduğunda pitch korunur, diğer eksen kısılır. Ayar gerektirmez."));
            Line(surfaces, "Aileron · işlev 4", 4);
            Line(surfaces, "Elevator · işlev 19", 19);
            Line(surfaces, "Rudder · işlev 21", 21);
            Line(surfaces, "Elevon · işlev 77, 78", 77, 78);
            Line(surfaces, "V-kuyruk · işlev 79, 80", 79, 80);
            Line(surfaces, "Flaperon · işlev 24, 25", 24, 25);
            Number(surfaces, "Elevon / V-kuyruk karışım kazancı", null, "MIXING_GAIN", 0.5, 1.2, 0.05, "");
            bottom.Add(surfaces, 1);
        }
    }
}
