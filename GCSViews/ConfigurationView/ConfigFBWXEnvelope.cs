namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>FBWX air data vanes, angle of attack limits and speed protection</summary>
    public class ConfigFBWXEnvelope : FbwxParamPage
    {
        protected override void Build()
        {
            Heading = "FBWX — Zarf koruması ve hava verisi";

            var aoa = Card("Hücum açısı kanatçığı", "Sensör yoksa veya AHRS ile uyuşmuyorsa tahmin kullanılır.");
            Number(aoa, "Analog pin (−1 = sensör yok)", "FBWX_AOA_PIN", -1, 127, 1, "");
            Number(aoa, "Sıfır açıdaki gerilim", "FBWX_AOA_VZERO", 0, 6.6, 0.01, "V");
            Number(aoa, "Ölçek (eksi değer yönü çevirir)", "FBWX_AOA_SCALE", -200, 200, 0.5, "°/V");

            var ssa = Card("Kayma açısı kanatçığı", "Koordinasyon ve knife-edge için kullanılır.");
            Number(ssa, "Analog pin (−1 = sensör yok)", "FBWX_SSA_PIN", -1, 127, 1, "");
            Number(ssa, "Sıfır açıdaki gerilim", "FBWX_SSA_VZERO", 0, 6.6, 0.01, "V");
            Number(ssa, "Ölçek", "FBWX_SSA_SCALE", -200, 200, 0.5, "°/V");
            Number(ssa, "Tam rudder çubuğunda kayma", "FBWX_SSA_MAX", 0, 45, 1, "°");
            Number(ssa, "Kayma kazancı", "FBWX_SSA_P", 0, 10, 0.1, "");
            Number(ssa, "Knife-edge kazancı", "FBWX_KE_GAIN", 0, 20, 0.5, "");

            var limits = Card("Hücum açısı sınırları",
                "Hız AIRSPEED_MIN'in yarısının altındayken sınır uygulanmaz.");
            Number(limits, "Üst sınır", "FBWX_AOA_MAX", -10, 60, 1, "°");
            Number(limits, "Alt sınır", "FBWX_AOA_MIN", -60, 10, 1, "°");
            Number(limits, "Sınırlayıcı kazancı", "FBWX_AOA_P", 0.5, 20, 0.5, "");
            Number(limits, "Gösteri alt modu üst sınırı", "FBWX_AOA_SHOW", -10, 90, 1, "°");
            Number(limits, "Gösteri anahtarı kanalı (0 = kapalı)", "FBWX_SHOW_CH", 0, 16, 1, "");

            var speed = Card("Hız koruması",
                "Düşük hız koruması yalnızca gaz ekler ve gaz çubuğu tam kapalıyken çalışmaz. " +
                "İtkisi ağırlığından az uçakta dikey manevrada hızı tutmaz.");
            Number(speed, "En düşük hız (1,15 katının altında gaz yükseltilir)", "AIRSPEED_MIN", 0, 300, 1, "m/s");
            Number(speed, "En yüksek hız (1,1 katına kadar gaz kısılır)", "AIRSPEED_MAX", 0, 400, 1, "m/s");
        }
    }
}
