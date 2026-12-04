using System;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// The battery monitor in the hairline look: which sensor is read, how its
    /// readings are scaled, and the levels at which the aircraft warns. What
    /// the aircraft measures now is shown while the page is open.
    /// </summary>
    public class ConfigBatteryHL : HLPage, IDeactivate
    {
        private readonly Timer timer = new Timer();
        private HLKeyValue volts, amps, left;
        private HLNumberBox measured;
        private HLRow multiplier;

        /// <summary>The start of the names of this battery's parameters</summary>
        protected virtual string Prefix
        {
            get { return "BATT_"; }
        }

        protected virtual bool Second
        {
            get { return false; }
        }

        public ConfigBatteryHL()
        {
            timer.Interval = 500;
            timer.Tick += delegate { ShowLive(); };
        }

        private void ShowLive()
        {
            try
            {
                var cs = MainV2.comPort.MAV.cs;
                double v = Second ? cs.battery_voltage2 : cs.battery_voltage;
                double a = Second ? cs.current2 : cs.current;
                volts.Value = v.ToString("0.00") + " V";
                amps.Value = a.ToString("0.00") + " A";
                volts.Invalidate();
                amps.Invalidate();
                if (left != null)
                {
                    left.Value = cs.battery_remaining + " %";
                    left.Invalidate();
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>From a voltage measured by hand, the multiplier which makes the aircraft read the same</summary>
        private void Rescale()
        {
            try
            {
                var cs = MainV2.comPort.MAV.cs;
                double shown = Second ? cs.battery_voltage2 : cs.battery_voltage;
                double now = ParamValue(Prefix + "VOLT_MULT", 0);
                if (shown < 0.5 || now <= 0 || measured.Value < 0.5)
                {
                    CustomMessageBox.Show(MissionPlanner.Hairline.HLLang.T("The aircraft reads no voltage, or no measured value was entered."), Strings.ERROR);
                    return;
                }
                multiplier.Box.Enter(measured.Value / shown * now);
            }
            catch (Exception)
            {
            }
        }

        protected override void Build(HLStack page)
        {
            string p = Prefix;
            Heading(Second ? "Battery monitor 2" : "Battery monitor", "Sensor, scaling and warning levels");
            timer.Stop();
            if (!HasParam(p + "MONITOR"))
            {
                Footer(false);
                var none = Plate(page, "Battery", null);
                none.Controls.Add(new HLText("The aircraft has no " + p + "MONITOR parameter."));
                return;
            }
            Footer(true);

            var upper = new HLColumns();
            upper.EqualHeight = false;
            page.Controls.Add(upper);

            var sensor = new HLPlate("Sensor");
            MetaChoice(sensor, "Monitor type", "what is read", p + "MONITOR");
            Number(sensor, "Capacity", "capacity of the battery", p + "CAPACITY", 0, 100000, 50, "mAh");
            MetaChoice(sensor, "Voltage pin", "input the voltage is read from", p + "VOLT_PIN");
            MetaChoice(sensor, "Current pin", "input the current is read from", p + "CURR_PIN");
            sensor.Controls.Add(new HLText("The board must be restarted after the monitor type or a pin is changed."));
            upper.Add(sensor, 1.2f);

            var live = new HLPlate("Now");
            volts = new HLKeyValue("Voltage", "—");
            amps = new HLKeyValue("Current", "—");
            live.Controls.Add(volts);
            live.Controls.Add(amps);
            left = null;
            if (!Second)
            {
                left = new HLKeyValue("Remaining", "—");
                live.Controls.Add(left);
            }
            upper.Add(live, 0.8f);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);

            var scale = new HLPlate("Scaling");
            multiplier = Number(scale, "Voltage multiplier", "from the voltage at the pin to the battery voltage", p + "VOLT_MULT", 0, 100, 0.01, "");
            Number(scale, "Amps per volt", "scale of the current sensor", p + "AMP_PERVLT", 0, 500, 0.1, "A/V");
            Number(scale, "Current offset", "sensor voltage at zero current", p + "AMP_OFFSET", -5, 5, 0.001, "V");
            scale.Controls.Add(new HLText("Measure the battery with a meter and type the value: the multiplier is worked out so the aircraft reads the same."));
            measured = new HLNumberBox();
            measured.Minimum = 0;
            measured.Maximum = 100;
            measured.Step = 0.01;
            measured.Value = 0;
            var compute = new HLButton("Work out multiplier");
            compute.Click += delegate { Rescale(); };
            var pair = new HLPair(measured, compute);
            pair.RightWidth = 150;
            pair.Tall = 40;
            scale.Controls.Add(pair);
            lower.Add(scale, 1);

            var levels = new HLPlate("Warning levels");
            Number(levels, "Low voltage", "0 off", p + "LOW_VOLT", 0, 100, 0.1, "V");
            Number(levels, "Critical voltage", "0 off", p + "CRT_VOLT", 0, 100, 0.1, "V");
            Number(levels, "Low remaining capacity", "0 off", p + "LOW_MAH", 0, 100000, 50, "mAh");
            Number(levels, "Critical remaining capacity", "0 off", p + "CRT_MAH", 0, 100000, 50, "mAh");
            Number(levels, "Lowest voltage to arm", "0 off", p + "ARM_VOLT", 0, 100, 0.1, "V");
            MetaChoice(levels, "Action when low", "failsafe behaviour", p + "FS_LOW_ACT");
            MetaChoice(levels, "Action when critical", "failsafe behaviour", p + "FS_CRT_ACT");
            lower.Add(levels, 1);

            ShowLive();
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
                timer.Stop();
                timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>The second battery: the same page for the parameters which begin with BATT2_</summary>
    public class ConfigBattery2HL : ConfigBatteryHL
    {
        protected override string Prefix
        {
            get { return "BATT2_"; }
        }

        protected override bool Second
        {
            get { return true; }
        }
    }
}
