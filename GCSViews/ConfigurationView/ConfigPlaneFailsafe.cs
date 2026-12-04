using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>The failsafes of a plane in the hairline look: radio, battery and ground station</summary>
    public class ConfigPlaneFailsafe : HLPage
    {
        protected override void Build(HLStack page)
        {
            Heading("Failsafe", "Sinyal, batarya ve yer istasyonu kesilince ne olur");

            var top = new HLColumns();
            top.EqualHeight = false;
            page.Controls.Add(top);
            var radio = new HLPlate("Radyo");
            radio.Controls.Add(new HLText("Sinyal kesilince önce kısa, süre dolunca uzun eylem uygulanır."));
            MetaChoice(radio, "Kısa eylem", null, "FS_SHORT_ACTN");
            Number(radio, "Kısa süre", null, "FS_SHORT_TIMEOUT", 1, 100, 0.5, "s");
            MetaChoice(radio, "Uzun eylem", null, "FS_LONG_ACTN");
            Number(radio, "Uzun süre", null, "FS_LONG_TIMEOUT", 1, 300, 1, "s");
            MetaChoice(radio, "Gaz kanalı failsafe", null, "THR_FAILSAFE");
            Number(radio, "Gaz failsafe değeri", null, "THR_FS_VALUE", 925, 2200, 1, "µs");
            top.Add(radio, 1);
            var battery = new HLPlate("Batarya");
            battery.Controls.Add(new HLText("Gerilim ya da kalan kapasite eşiğin altına düşünce eylem uygulanır. 0 eşiği kapatır."));
            Number(battery, "Düşük gerilim", null, "BATT_LOW_VOLT", 0, 60, 0.1, "V");
            Number(battery, "Düşük kapasite", null, "BATT_LOW_MAH", 0, 50000, 50, "mAh");
            MetaChoice(battery, "Düşük eylemi", null, "BATT_FS_LOW_ACT");
            Number(battery, "Kritik gerilim", null, "BATT_CRT_VOLT", 0, 60, 0.1, "V");
            Number(battery, "Kritik kapasite", null, "BATT_CRT_MAH", 0, 50000, 50, "mAh");
            MetaChoice(battery, "Kritik eylemi", null, "BATT_FS_CRT_ACT");
            top.Add(battery, 1);

            var gcs = Plate(page, "Yer istasyonu",
                "Açıkken yer istasyonu heartbeat'i uzun süre gelmezse uzun eylem uygulanır.");
            MetaChoice(gcs, "Bağlantı kesilince", null, "FS_GCS_ENABL");
        }
    }
}
