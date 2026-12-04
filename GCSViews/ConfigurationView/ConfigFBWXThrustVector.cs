using System.Collections.Generic;
using System.Windows.Forms;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>FBWX thrust vectoring nozzles and the surfaces found on the outputs</summary>
    public class ConfigFBWXThrustVector : FbwxParamPage
    {
        public const int MAX_OUTPUTS = 16;

        private const int TV_PITCH = 190;
        private const int TV_YAW = 191;
        private const int TV_LEFT = 192;
        private const int TV_RIGHT = 193;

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

        private void Line(TableLayoutPanel card, string label, string value)
        {
            var name = Caption(label);
            card.Controls.Add(name);
            card.SetColumnSpan(name, 2);
            var text = Caption(value);
            card.Controls.Add(text);
            card.SetColumnSpan(text, 2);
        }

        protected override void Build()
        {
            Heading = "FBWX — Thrust vectoring ve tahsis";

            var nozzles = Card("Nozzle düzeni",
                "Düzen, servo çıkışlarına atanan işlevlerden belirlenir. Atamayı servo çıkışı ekranından " +
                "veya parametre listesinden SERVOn_FUNCTION ile yapın.");
            Line(nozzles, "Pitch nozzle (işlev 190)", OutputsWith(TV_PITCH));
            Line(nozzles, "Yaw nozzle (işlev 191)", OutputsWith(TV_YAW));
            Line(nozzles, "Sol nozzle (işlev 192)", OutputsWith(TV_LEFT));
            Line(nozzles, "Sağ nozzle (işlev 193)", OutputsWith(TV_RIGHT));
            Note(nozzles, "Sol ve sağ nozzle birlikte pitch, ayrı hareket edince roll verir.");

            var gain = Card("Kazanç ve hız", "Nozzle açısı, aynı eksendeki yüzey açısının bir oranıdır.");
            Number(gain, "Nozzle kazancı (0 = nozzle ortada kalır)", "FBWX_TVC_GAIN", 0, 4, 0.1, "");
            Number(gain, "Tam kullanım hızı (0 = her hızda tam)", "FBWX_TVC_SPD", 0, 100, 1, "m/s");
            Note(gain, "Bu hızın üstünde nozzle açısı azalır ve iki katında sıfır olur.");

            var surfaces = Card("Pitch öncelikli tahsis",
                "Elevon ve V-kuyrukta yüzey doyduğunda pitch korunur, diğer eksen kısılır. Ayar gerektirmez.");
            Line(surfaces, "Aileron (işlev 4)", OutputsWith(4));
            Line(surfaces, "Elevator (işlev 19)", OutputsWith(19));
            Line(surfaces, "Rudder (işlev 21)", OutputsWith(21));
            Line(surfaces, "Elevon (işlev 77, 78)", OutputsWith(77, 78));
            Line(surfaces, "V-kuyruk (işlev 79, 80)", OutputsWith(79, 80));
            Line(surfaces, "Flaperon (işlev 24, 25)", OutputsWith(24, 25));
            Number(surfaces, "Elevon / V-kuyruk karışım kazancı", "MIXING_GAIN", 0.5, 1.2, 0.05, "");
        }
    }
}
