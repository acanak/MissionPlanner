using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>The failsafes of a plane in the hairline look: radio, battery and ground station</summary>
    public class ConfigPlaneFailsafe : HLPage
    {
        protected override void Build(HLStack page)
        {
            Heading("Failsafe", "What happens when signal, battery or ground station is lost");

            var top = new HLColumns();
            top.EqualHeight = false;
            page.Controls.Add(top);
            var radio = new HLPlate("Radio");
            radio.Controls.Add(new HLText("When the signal is lost the short action is applied first, and the long action once its time is up."));
            MetaChoice(radio, "Short action", null, "FS_SHORT_ACTN");
            MetaChoice(radio, "Long action", null, "FS_LONG_ACTN");
            Number(radio, "Long time", null, "FS_LONG_TIMEOUT", 1, 300, 1, "s");
            MetaChoice(radio, "Throttle channel failsafe", null, "THR_FAILSAFE");
            Number(radio, "Throttle failsafe value", null, "THR_FS_VALUE", 925, 2200, 1, "µs");
            top.Add(radio, 1);
            var battery = new HLPlate("Battery");
            battery.Controls.Add(new HLText("The action is applied when the voltage or the remaining capacity falls below the threshold. 0 turns a threshold off."));
            Number(battery, "Low voltage", null, "BATT_LOW_VOLT", 0, 60, 0.1, "V");
            Number(battery, "Low capacity", null, "BATT_LOW_MAH", 0, 50000, 50, "mAh");
            MetaChoice(battery, "Low action", null, "BATT_FS_LOW_ACT");
            Number(battery, "Critical voltage", null, "BATT_CRT_VOLT", 0, 60, 0.1, "V");
            Number(battery, "Critical capacity", null, "BATT_CRT_MAH", 0, 50000, 50, "mAh");
            MetaChoice(battery, "Critical action", null, "BATT_FS_CRT_ACT");
            top.Add(battery, 1);

            var gcs = Plate(page, "Ground station",
                "When on, the long action is applied if the ground station heartbeat is missing for a long time.");
            MetaChoice(gcs, "On link loss", null, "FS_GCS_ENABL");
        }
    }
}
