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
                    CustomMessageBox.Show("Uçak bir voltaj okumuyor ya da ölçülen değer girilmedi.", Strings.ERROR);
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
            Heading(Second ? "Batarya monitörü 2" : "Batarya monitörü", "Sensör, ölçekleme ve uyarı seviyeleri");
            timer.Stop();
            if (!HasParam(p + "MONITOR"))
            {
                Footer(false);
                var none = Plate(page, "Batarya", null);
                none.Controls.Add(new HLText("Uçakta " + p + "MONITOR parametresi yok."));
                return;
            }
            Footer(true);

            var upper = new HLColumns();
            upper.EqualHeight = false;
            page.Controls.Add(upper);

            var sensor = new HLPlate("Sensör");
            MetaChoice(sensor, "Monitör türü", "neyin okunacağı", p + "MONITOR");
            Number(sensor, "Kapasite", "bataryanın kapasitesi", p + "CAPACITY", 0, 100000, 50, "mAh");
            MetaChoice(sensor, "Voltaj pini", "voltajın okunduğu giriş", p + "VOLT_PIN");
            MetaChoice(sensor, "Akım pini", "akımın okunduğu giriş", p + "CURR_PIN");
            sensor.Controls.Add(new HLText("Monitör türü ya da pin değişirse kart yeniden başlatılmalıdır."));
            upper.Add(sensor, 1.2f);

            var live = new HLPlate("Şu an");
            volts = new HLKeyValue("Voltaj", "—");
            amps = new HLKeyValue("Akım", "—");
            live.Controls.Add(volts);
            live.Controls.Add(amps);
            left = null;
            if (!Second)
            {
                left = new HLKeyValue("Kalan", "—");
                live.Controls.Add(left);
            }
            upper.Add(live, 0.8f);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);

            var scale = new HLPlate("Ölçekleme");
            multiplier = Number(scale, "Voltaj çarpanı", "pindeki voltajdan batarya voltajına", p + "VOLT_MULT", 0, 100, 0.01, "");
            Number(scale, "Volt başına amper", "akım sensörünün ölçeği", p + "AMP_PERVLT", 0, 500, 0.1, "A/V");
            Number(scale, "Akım ofseti", "akım sıfırken sensörün voltajı", p + "AMP_OFFSET", -5, 5, 0.001, "V");
            scale.Controls.Add(new HLText("Bataryayı bir ölçü aletiyle ölçün, değeri yazın: çarpan uçağın aynı değeri okuyacağı şekilde hesaplanır."));
            measured = new HLNumberBox();
            measured.Minimum = 0;
            measured.Maximum = 100;
            measured.Step = 0.01;
            measured.Value = 0;
            var compute = new HLButton("Çarpanı hesapla");
            compute.Click += delegate { Rescale(); };
            var pair = new HLPair(measured, compute);
            pair.RightWidth = 150;
            pair.Tall = 40;
            scale.Controls.Add(pair);
            lower.Add(scale, 1);

            var levels = new HLPlate("Uyarı seviyeleri");
            Number(levels, "Düşük voltaj", "0 kapalı", p + "LOW_VOLT", 0, 100, 0.1, "V");
            Number(levels, "Kritik voltaj", "0 kapalı", p + "CRT_VOLT", 0, 100, 0.1, "V");
            Number(levels, "Düşük kalan kapasite", "0 kapalı", p + "LOW_MAH", 0, 100000, 50, "mAh");
            Number(levels, "Kritik kalan kapasite", "0 kapalı", p + "CRT_MAH", 0, 100000, 50, "mAh");
            Number(levels, "Arm için en düşük voltaj", "0 kapalı", p + "ARM_VOLT", 0, 100, 0.1, "V");
            MetaChoice(levels, "Düşükte yapılacak", "failsafe davranışı", p + "FS_LOW_ACT");
            MetaChoice(levels, "Kritikte yapılacak", "failsafe davranışı", p + "FS_CRT_ACT");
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
