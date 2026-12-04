using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>FBWX air data vanes, angle of attack limits and speed protection</summary>
    public class ConfigFBWXEnvelope : HLPage
    {
        protected override void Build(HLStack page)
        {
            Heading("FBWX Zarf", "Hız, hücum açısı ve hava verisi");

            var speed = Plate(page, "Hız bandı",
                "Düşük hız koruması yalnızca gaz ekler ve gaz çubuğu tam kapalıyken çalışmaz. Turuncu bölgelerde koruma devrededir.");
            speed.Controls.Add(new HLSpeedStrip(() => Current("AIRSPEED_MIN", 10), () => Current("AIRSPEED_MAX", 30),
                () => Current("FBWX_XOVER_SPD", 0)));
            var limits = new HLColumns();
            limits.Gap = 32;
            speed.Controls.Add(limits);
            var low = new HLStack();
            low.Gap = 0;
            Number(low, "En düşük hız", "1,15 katının altında gaz yükseltilir", "AIRSPEED_MIN", 0, 100, 1, "m/s");
            limits.Add(low, 1);
            var high = new HLStack();
            high.Gap = 0;
            Number(high, "En yüksek hız", "1,1 katına kadar gaz kısılır", "AIRSPEED_MAX", 0, 100, 1, "m/s");
            limits.Add(high, 1);

            var aoa = new HLColumns();
            aoa.EqualHeight = false;
            page.Controls.Add(aoa);
            var dial = new HLPlate("Hücum açısı sınırları");
            dial.Controls.Add(new HLAoaDial(() => Current("FBWX_AOA_MIN", -8), () => Current("FBWX_AOA_MAX", 12),
                () => Current("FBWX_AOA_SHOW", 25)));
            dial.Controls.Add(new HLText("Hız AIRSPEED_MIN'in yarısının altındayken sınır uygulanmaz. " +
                                         "Kesikli çizgi gösteri alt modunun üst sınırıdır."));
            aoa.Add(dial, 1);
            var limiter = new HLPlate("Sınırlayıcı");
            Number(limiter, "Üst sınır", null, "FBWX_AOA_MAX", -10, 60, 1, "°");
            Number(limiter, "Alt sınır", null, "FBWX_AOA_MIN", -60, 10, 1, "°");
            Number(limiter, "Sınırlayıcı kazancı", null, "FBWX_AOA_P", 0.5, 20, 0.5, "");
            Number(limiter, "Gösteri alt modu üst sınırı", null, "FBWX_AOA_SHOW", -10, 90, 1, "°");
            Number(limiter, "Gösteri anahtarı kanalı", "0 = kapalı", "FBWX_SHOW_CH", 0, 16, 1, "");
            aoa.Add(limiter, 1.2f);

            var vanes = new HLColumns();
            vanes.EqualHeight = false;
            page.Controls.Add(vanes);
            var a = new HLPlate("Hücum açısı kanatçığı");
            a.Controls.Add(new HLVaneChart(() => Current("FBWX_AOA_VZERO", 2.5), () => Current("FBWX_AOA_SCALE", 20)));
            a.Controls.Add(new HLText("Sensör yoksa veya AHRS ile uyuşmuyorsa tahmin kullanılır."));
            Number(a, "Analog pin", "−1 = sensör yok", "FBWX_AOA_PIN", -1, 127, 1, "");
            Number(a, "Sıfır açıdaki gerilim", null, "FBWX_AOA_VZERO", 0, 6.6, 0.01, "V");
            Number(a, "Ölçek", "eksi değer yönü çevirir", "FBWX_AOA_SCALE", -200, 200, 0.5, "°/V");
            vanes.Add(a, 1);
            var s = new HLPlate("Kayma açısı kanatçığı");
            s.Controls.Add(new HLVaneChart(() => Current("FBWX_SSA_VZERO", 2.5), () => Current("FBWX_SSA_SCALE", 20)));
            s.Controls.Add(new HLText("Koordinasyon ve knife-edge için kullanılır."));
            Number(s, "Analog pin", "−1 = sensör yok", "FBWX_SSA_PIN", -1, 127, 1, "");
            Number(s, "Sıfır açıdaki gerilim", null, "FBWX_SSA_VZERO", 0, 6.6, 0.01, "V");
            Number(s, "Ölçek", null, "FBWX_SSA_SCALE", -200, 200, 0.5, "°/V");
            Number(s, "Tam rudder çubuğunda kayma", null, "FBWX_SSA_MAX", 0, 45, 1, "°");
            Number(s, "Kayma kazancı", null, "FBWX_SSA_P", 0, 10, 0.1, "");
            Number(s, "Knife-edge kazancı", null, "FBWX_KE_GAIN", 0, 20, 0.5, "");
            vanes.Add(s, 1);
        }
    }
}
