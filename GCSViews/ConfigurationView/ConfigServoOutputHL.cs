using System;
using System.Collections.Generic;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>The servo outputs in the hairline look: position, reverse, function, min, trim, max</summary>
    public class ConfigServoOutputHL : HLPage, IDeactivate
    {
        private readonly List<HLBar> bars = new List<HLBar>();
        private readonly Timer timer = new Timer();

        public ConfigServoOutputHL()
        {
            timer.Interval = 200;
            timer.Tick += ShowPositions;
        }

        protected override void Build(HLStack page)
        {
            Heading("Servo output", "Function, direction and end points of each output");
            timer.Stop();
            bars.Clear();

            int count = ParamValue("SERVO_32_ENABLE", 0) > 0 ? 32 : 16;
            var plate = Plate(page, "Servo outputs",
                "The position bar shows where the aircraft is driving that output now.");
            var grid = new HLGrid(new float[] {24, -1.2f, 52, -1.2f, 84, 84, 84},
                new[] {"#", "POSITION", "REV", "FUNCTION", "MIN", "TRIM", "MAX"});
            grid.MinWidth = 760;
            Option[] functions = MetaOptions("SERVO1_FUNCTION");
            for (int n = 1; n <= count; n++)
            {
                string servo = "SERVO" + n + "_";
                if (!HasParam(servo + "FUNCTION"))
                {
                    continue;
                }
                var number = new HLText(n.ToString(), HL.Muted, HL.Mono(8));
                number.Below = 0;
                number.Middle = true;
                var bar = new HLBar();
                bar.Tag = n;
                bars.Add(bar);
                Control function = functions.Length > 0
                    ? (Control) ChoiceCell(servo + "FUNCTION", functions)
                    : NumberCell(servo + "FUNCTION", 0, 300, 1);
                grid.AddRow(number, bar, FlagCell(servo + "REVERSED"), function,
                    NumberCell(servo + "MIN", 800, 2200, 1),
                    NumberCell(servo + "TRIM", 800, 2200, 1),
                    NumberCell(servo + "MAX", 800, 2200, 1));
            }
            plate.Controls.Add(grid);
            timer.Start();
        }

        private void ShowPositions(object sender, EventArgs e)
        {
            try
            {
                foreach (HLBar bar in bars)
                {
                    var property = typeof(CurrentState).GetProperty("ch" + (int) bar.Tag + "out");
                    bar.Pwm = property == null ? -1 : (int) Convert.ToSingle(property.GetValue(MainV2.comPort.MAV.cs, null));
                }
            }
            catch (Exception)
            {
            }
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
