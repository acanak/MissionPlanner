using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>FBWX air data vanes, angle of attack limits and speed protection</summary>
    public class ConfigFBWXEnvelope : HLPage
    {
        protected override void Build(HLStack page)
        {
            Heading("FBWX Envelope", "Speed, angle of attack and air data");

            var speed = Plate(page, "Speed band",
                "Low-speed protection only adds throttle and does not act with the throttle stick fully closed. Protection is active in the amber regions.");
            speed.Controls.Add(new HLSpeedStrip(() => Current("AIRSPEED_MIN", 10), () => Current("AIRSPEED_MAX", 30),
                () => Current("FBWX_XOVER_SPD", 0)));
            var limits = new HLColumns();
            limits.Gap = 32;
            speed.Controls.Add(limits);
            var low = new HLStack();
            low.Gap = 0;
            Number(low, "Lowest speed", "throttle is raised below 1.15 times", "AIRSPEED_MIN", 0, 100, 1, "m/s");
            limits.Add(low, 1);
            var high = new HLStack();
            high.Gap = 0;
            Number(high, "Highest speed", "throttle is reduced up to 1.1 times", "AIRSPEED_MAX", 0, 100, 1, "m/s");
            limits.Add(high, 1);

            var aoa = new HLColumns();
            aoa.EqualHeight = false;
            page.Controls.Add(aoa);
            var dial = new HLPlate("Angle of attack limits");
            dial.Controls.Add(new HLAoaDial(() => Current("FBWX_AOA_MIN", -8), () => Current("FBWX_AOA_MAX", 12),
                () => Current("FBWX_AOA_SHOW", 25)));
            dial.Controls.Add(new HLText("The limit is not applied below half of AIRSPEED_MIN. " +
                                         "The dashed line is the upper limit of the demo sub-mode."));
            aoa.Add(dial, 1);
            var limiter = new HLPlate("Limiter");
            Number(limiter, "Upper limit", null, "FBWX_AOA_MAX", -10, 60, 1, "°");
            Number(limiter, "Lower limit", null, "FBWX_AOA_MIN", -60, 10, 1, "°");
            Number(limiter, "Limiter gain", null, "FBWX_AOA_P", 0.5, 20, 0.5, "");
            Number(limiter, "Demo sub-mode upper limit", null, "FBWX_AOA_SHOW", -10, 90, 1, "°");
            Number(limiter, "Demo switch channel", "0 = off", "FBWX_SHOW_CH", 0, 16, 1, "");
            aoa.Add(limiter, 1.2f);

            var vanes = new HLColumns();
            vanes.EqualHeight = false;
            page.Controls.Add(vanes);
            var a = new HLPlate("Angle of attack vane");
            a.Controls.Add(new HLVaneChart(() => Current("FBWX_AOA_VZERO", 2.5), () => Current("FBWX_AOA_SCALE", 20)));
            a.Controls.Add(new HLText("An estimate is used when there is no sensor or it disagrees with the AHRS."));
            Number(a, "Analog pin", "−1 = no sensor", "FBWX_AOA_PIN", -1, 127, 1, "");
            Number(a, "Voltage at zero angle", null, "FBWX_AOA_VZERO", 0, 6.6, 0.01, "V");
            Number(a, "Scale", "a negative value reverses the direction", "FBWX_AOA_SCALE", -200, 200, 0.5, "°/V");
            vanes.Add(a, 1);
            var s = new HLPlate("Sideslip vane");
            s.Controls.Add(new HLVaneChart(() => Current("FBWX_SSA_VZERO", 2.5), () => Current("FBWX_SSA_SCALE", 20)));
            s.Controls.Add(new HLText("Used for coordination and knife-edge."));
            Number(s, "Analog pin", "−1 = no sensor", "FBWX_SSA_PIN", -1, 127, 1, "");
            Number(s, "Voltage at zero angle", null, "FBWX_SSA_VZERO", 0, 6.6, 0.01, "V");
            Number(s, "Scale", null, "FBWX_SSA_SCALE", -200, 200, 0.5, "°/V");
            Number(s, "Sideslip at full rudder stick", null, "FBWX_SSA_MAX", 0, 45, 1, "°");
            Number(s, "Sideslip gain", null, "FBWX_SSA_P", 0, 10, 0.1, "");
            Number(s, "Knife-edge gain", null, "FBWX_KE_GAIN", 0, 20, 0.5, "");
            vanes.Add(s, 1);
        }
    }
}
