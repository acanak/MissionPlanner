using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>The basic tuning of a plane in the hairline look: rate controllers, speed and throttle, navigation</summary>
    public class ConfigPlaneTuning : HLPage
    {
        private HLPlate Axis(string title, string prefix)
        {
            var plate = new HLPlate(title);
            Number(plate, "Proportional", null, prefix + "_P", 0, 1, 0.001, "");
            Number(plate, "Integral", null, prefix + "_I", 0, 1, 0.001, "");
            Number(plate, "Derivative", null, prefix + "_D", 0, 0.1, 0.001, "");
            Number(plate, "Feed forward", null, prefix + "_FF", 0, 1, 0.001, "");
            return plate;
        }

        protected override void Build(HLStack page)
        {
            Heading("Basic tuning", "Rate controllers, speed and navigation");

            var rates = new HLColumns();
            rates.EqualHeight = false;
            page.Controls.Add(rates);
            rates.Add(Axis("Roll", "RLL_RATE"), 1);
            rates.Add(Axis("Pitch", "PTCH_RATE"), 1);
            var yaw = new HLPlate("Yaw");
            Number(yaw, "Damping", null, "YAW2SRV_DAMP", 0, 2, 0.05, "");
            Number(yaw, "Sideslip integral", null, "YAW2SRV_INT", 0, 2, 0.05, "");
            Number(yaw, "Rudder from roll", null, "YAW2SRV_RLL", 0.8, 1.2, 0.05, "");
            Number(yaw, "Rudder mix", null, "KFF_RDDRMIX", 0, 1, 0.05, "");
            rates.Add(yaw, 1);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);
            var speed = new HLPlate("Speed and throttle");
            speed.Controls.Add(new HLSpeedStrip(() => Current("AIRSPEED_MIN", 10), () => Current("AIRSPEED_MAX", 30),
                () => Current("AIRSPEED_CRUISE", 22)));
            Number(speed, "Cruise speed", "dashed line on the strip", "AIRSPEED_CRUISE", 5, 100, 1, "m/s");
            Number(speed, "Lowest speed", null, "AIRSPEED_MIN", 5, 100, 1, "m/s");
            Number(speed, "Highest speed", null, "AIRSPEED_MAX", 5, 100, 1, "m/s");
            Number(speed, "Cruise throttle", null, "TRIM_THROTTLE", 0, 100, 1, "%");
            Number(speed, "Lowest throttle", null, "THR_MIN", -100, 100, 1, "%");
            Number(speed, "Highest throttle", null, "THR_MAX", 0, 100, 1, "%");
            Number(speed, "Throttle slew rate", null, "THR_SLEWRATE", 0, 127, 1, "%/s");
            lower.Add(speed, 1);
            var nav = new HLPlate("Navigation and TECS");
            Number(nav, "Bank limit", null, "ROLL_LIMIT_DEG", 0, 90, 1, "°");
            Number(nav, "Pitch upper limit", null, "PTCH_LIM_MAX_DEG", 0, 90, 1, "°");
            Number(nav, "Pitch lower limit", null, "PTCH_LIM_MIN_DEG", -90, 0, 1, "°");
            Number(nav, "L1 period", null, "NAVL1_PERIOD", 1, 60, 1, "s");
            Number(nav, "L1 damping", null, "NAVL1_DAMPING", 0.6, 1, 0.05, "");
            Number(nav, "Highest climb rate", null, "TECS_CLMB_MAX", 0.1, 20, 0.1, "m/s");
            Number(nav, "Lowest sink rate", null, "TECS_SINK_MIN", 0.1, 10, 0.1, "m/s");
            Number(nav, "Highest sink rate", null, "TECS_SINK_MAX", 0, 20, 0.1, "m/s");
            Number(nav, "Pitch damping", null, "TECS_PTCH_DAMP", 0.1, 1, 0.1, "");
            Number(nav, "Time constant", null, "TECS_TIME_CONST", 3, 10, 0.5, "s");
            lower.Add(nav, 1);
        }
    }
}
