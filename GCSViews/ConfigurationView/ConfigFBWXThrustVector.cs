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
            return found.Count == 0 ? "none" : string.Join(", ", found.ToArray());
        }

        private static void Line(HLPlate plate, string label, params int[] functions)
        {
            string outputs = OutputsWith(functions);
            var line = new HLKeyValue(label, outputs);
            line.ValueColor = outputs == "none" ? HL.Muted : HL.Accent;
            plate.Controls.Add(line);
        }

        protected override void Build(HLStack page)
        {
            Heading("FBWX Nozzle", "Thrust vectoring and allocation");

            var top = new HLColumns();
            page.Controls.Add(top);
            var figure = new HLPlate();
            var jet = new HLJet("climb");
            jet.TagLeft = "stick";
            figure.Controls.Add(jet);
            figure.Controls.Add(new HLText("The nozzle angle is a fraction of the surface angle on the same axis. " +
                                           "Left and right nozzles together give pitch; moved apart they give roll."));
            top.Add(figure, 1);
            var gain = new HLPlate("Gain and speed");
            gain.Controls.Add(new HLTvcCurve(() => Current("FBWX_TVC_GAIN", 1), () => Current("FBWX_TVC_SPD", 0)));
            Number(gain, "Nozzle gain", "0 = nozzle stays centred", "FBWX_TVC_GAIN", 0, 4, 0.1, "");
            Number(gain, "Full authority speed", "0 = full at every speed; reduces above it, zero at twice the speed", "FBWX_TVC_SPD", 0, 100, 1,
                "m/s");
            top.Add(gain, 1.9f);

            var bottom = new HLColumns();
            bottom.EqualHeight = false;
            page.Controls.Add(bottom);
            var nozzles = new HLPlate("Nozzle layout");
            nozzles.Controls.Add(new HLText("The layout is taken from the functions assigned to the servo outputs."));
            Line(nozzles, "Pitch nozzle · function 190", 190);
            Line(nozzles, "Yaw nozzle · function 191", 191);
            Line(nozzles, "Left nozzle · function 192", 192);
            Line(nozzles, "Right nozzle · function 193", 193);
            bottom.Add(nozzles, 1);
            var surfaces = new HLPlate("Pitch-priority allocation");
            surfaces.Controls.Add(new HLText("With elevons and a V-tail, pitch is kept when a surface saturates and the other axis is reduced. Needs no setting."));
            Line(surfaces, "Aileron · function 4", 4);
            Line(surfaces, "Elevator · function 19", 19);
            Line(surfaces, "Rudder · function 21", 21);
            Line(surfaces, "Elevon · function 77, 78", 77, 78);
            Line(surfaces, "V-tail · function 79, 80", 79, 80);
            Line(surfaces, "Flaperon · function 24, 25", 24, 25);
            Number(surfaces, "Elevon / V-tail mixing gain", null, "MIXING_GAIN", 0.5, 1.2, 0.05, "");
            bottom.Add(surfaces, 1);
        }
    }
}
