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
            Heading("FBWX", "Mode, stick rates and load factor");

            var top = new HLColumns();
            page.Controls.Add(top);
            var figure = new HLPlate();
            var jet = new HLJet("right");
            jet.TagLeft = "stick";
            figure.Controls.Add(jet);
            figure.Controls.Add(new HLText("The pointer is the stick: the tail surfaces turn first, the body banks after. " +
                                           "The rates asked for at full stick are the settings beside it."));
            top.Add(figure, 1);
            var rates = new HLPlate("Stick rates");
            rates.Controls.Add(new HLText("Body-axis rates asked for at full stick."));
            Number(rates, "Roll rate", null, "FBWX_RLL_RATE", 10, 720, 1, "°/s");
            Number(rates, "Pitch rate", "below the blend speed", "FBWX_PIT_RATE", 10, 360, 1, "°/s");
            Number(rates, "Yaw rate", null, "FBWX_YAW_RATE", 0, 180, 1, "°/s");
            Number(rates, "Attitude hold time constant", null, "FBWX_HOLD_TC", 0.05, 1, 0.05, "s");
            top.Add(rates, 1.9f);

            var modes = Plate(page, "Mode switch",
                "Assign FBWX to a position of the switch. The mode does not engage on an airframe without roll and pitch surfaces.");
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
            var load = new HLPlate("Load factor command");
            load.Controls.Add(new HLText("Above the blend speed the pitch stick asks for g. On a fast aircraft start with low NZ gains."));
            load.Controls.Add(new HLGScale(() => Current("FBWX_G_MIN", -2), () => Current("FBWX_G_MAX", 4)));
            Number(load, "Highest load factor", null, "FBWX_G_MAX", 1.5, 12, 0.5, "g");
            Number(load, "Lowest load factor", null, "FBWX_G_MIN", -8, 0.5, 0.5, "g");
            Number(load, "Blend speed", "0 = 1.5 × AIRSPEED_MIN", "FBWX_XOVER_SPD", 0, 100, 1, "m/s");
            Number(load, "g error gain", null, "FBWX_NZ_P", 0, 60, 0.5, "°/s/g");
            Number(load, "g error integral", null, "FBWX_NZ_I", 0, 120, 0.5, "");
            Number(load, "Turn compensation angle", null, "FBWX_TCOMP_ANG", 0, 75, 1, "°");
            bottom.Add(load, 1.4f);

            var options = new HLPlate("Options");
            options.Controls.Add(new HLText("FBWX_OPTIONS", HL.Muted, HL.Mono(7.5f)));
            Bits(options, "FBWX_OPTIONS",
                "Add throttle at low speed (does not act with the throttle stick fully closed)",
                "Overspeed protection",
                "Switch to FBWA on AHRS failure",
                "Axial roll");
            Number(options, "Constant-radius loop speed", "0 = off", "FBWX_RAD_SPD", 0, 100, 1, "m/s");
            bottom.Add(options, 1);
        }
    }
}
