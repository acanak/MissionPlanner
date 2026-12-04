using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>The basic tuning of a plane in the hairline look: rate controllers, speed and throttle, navigation</summary>
    public class ConfigPlaneTuning : HLPage
    {
        private HLPlate Axis(string title, string prefix)
        {
            var plate = new HLPlate(title);
            Number(plate, "Oransal", null, prefix + "_P", 0, 1, 0.001, "");
            Number(plate, "İntegral", null, prefix + "_I", 0, 1, 0.001, "");
            Number(plate, "Türev", null, prefix + "_D", 0, 0.1, 0.001, "");
            Number(plate, "İleri besleme", null, prefix + "_FF", 0, 1, 0.001, "");
            return plate;
        }

        protected override void Build(HLStack page)
        {
            Heading("Temel ayar", "Rate kontrolcüleri, hız ve seyrüsefer");

            var rates = new HLColumns();
            rates.EqualHeight = false;
            page.Controls.Add(rates);
            rates.Add(Axis("Roll", "RLL_RATE"), 1);
            rates.Add(Axis("Pitch", "PTCH_RATE"), 1);
            var yaw = new HLPlate("Yaw");
            Number(yaw, "Sönüm", null, "YAW2SRV_DAMP", 0, 2, 0.05, "");
            Number(yaw, "Kayma integrali", null, "YAW2SRV_INT", 0, 2, 0.05, "");
            Number(yaw, "Yatıştan rudder", null, "YAW2SRV_RLL", 0.8, 1.2, 0.05, "");
            Number(yaw, "Rudder karışımı", null, "KFF_RDDRMIX", 0, 1, 0.05, "");
            rates.Add(yaw, 1);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);
            var speed = new HLPlate("Hız ve gaz");
            speed.Controls.Add(new HLSpeedStrip(() => Current("AIRSPEED_MIN", 10), () => Current("AIRSPEED_MAX", 30),
                () => Current("AIRSPEED_CRUISE", 22)));
            Number(speed, "Seyir hızı", "şeritte kesikli çizgi", "AIRSPEED_CRUISE", 5, 100, 1, "m/s");
            Number(speed, "En düşük hız", null, "AIRSPEED_MIN", 5, 100, 1, "m/s");
            Number(speed, "En yüksek hız", null, "AIRSPEED_MAX", 5, 100, 1, "m/s");
            Number(speed, "Seyir gazı", null, "TRIM_THROTTLE", 0, 100, 1, "%");
            Number(speed, "En düşük gaz", null, "THR_MIN", -100, 100, 1, "%");
            Number(speed, "En yüksek gaz", null, "THR_MAX", 0, 100, 1, "%");
            Number(speed, "Gaz değişim hızı", null, "THR_SLEWRATE", 0, 127, 1, "%/s");
            lower.Add(speed, 1);
            var nav = new HLPlate("Seyrüsefer ve TECS");
            Number(nav, "Yatış sınırı", null, "ROLL_LIMIT_DEG", 0, 90, 1, "°");
            Number(nav, "Yunuslama üst sınırı", null, "PTCH_LIM_MAX_DEG", 0, 90, 1, "°");
            Number(nav, "Yunuslama alt sınırı", null, "PTCH_LIM_MIN_DEG", -90, 0, 1, "°");
            Number(nav, "L1 periyodu", null, "NAVL1_PERIOD", 1, 60, 1, "s");
            Number(nav, "L1 sönümü", null, "NAVL1_DAMPING", 0.6, 1, 0.05, "");
            Number(nav, "En yüksek tırmanma", null, "TECS_CLMB_MAX", 0.1, 20, 0.1, "m/s");
            Number(nav, "En düşük alçalma", null, "TECS_SINK_MIN", 0.1, 10, 0.1, "m/s");
            Number(nav, "En yüksek alçalma", null, "TECS_SINK_MAX", 0, 20, 0.1, "m/s");
            Number(nav, "Yunuslama sönümü", null, "TECS_PTCH_DAMP", 0.1, 1, 0.1, "");
            Number(nav, "Zaman sabiti", null, "TECS_TIME_CONST", 3, 10, 0.5, "s");
            lower.Add(nav, 1);
        }
    }
}
