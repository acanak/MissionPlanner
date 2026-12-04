using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>Flight profiles: the tuning, rates, limits and servo outputs of one profile</summary>
    public class ConfigPlaneProfileEdit : FbwxParamPage, IDeactivate
    {
        // the most servo slots a profile can have
        private const int MAX_SERVO_SLOTS = 16;

        // outputs that move a control surface, the only ones a profile may set up
        private static readonly int[] SurfaceFunctions = {2, 3, 4, 16, 17, 19, 21, 24, 25, 77, 78, 79, 80, 86, 87, 110};

        // their names, for when the parameter descriptions have not been downloaded
        private static readonly string[] SurfaceNames =
        {
            "Flap", "FlapAuto", "Aileron", "DifferentialSpoilerLeft1", "DifferentialSpoilerRight1", "Elevator",
            "Rudder", "FlaperonLeft", "FlaperonRight", "ElevonLeft", "ElevonRight", "VTailLeft", "VTailRight",
            "DifferentialSpoilerLeft2", "DifferentialSpoilerRight2", "Airbrakes"
        };

        private static List<KeyValuePair<int, string>> functionNames = new List<KeyValuePair<int, string>>();

        private readonly List<HorizontalProgressBar2> bars = new List<HorizontalProgressBar2>();
        private readonly Timer timer = new Timer();
        private int profile = 1;
        private Label check;

        public ConfigPlaneProfileEdit()
        {
            timer.Interval = 200;
            timer.Tick += ShowPositions;
        }

        private string P(string name)
        {
            return "PRF" + profile + "_" + name;
        }

        /// <summary>The number of servo slots the firmware gives a profile</summary>
        private int SlotCount()
        {
            int count = 0;
            for (int slot = 1; slot <= MAX_SERVO_SLOTS; slot++)
            {
                if (HasParam(P("S" + slot + "_CH")))
                {
                    count = slot;
                }
            }
            return count;
        }

        /// <summary>
        /// A value of a servo slot. Firmware with more than eight slots
        /// has shorter names for two of them.
        /// </summary>
        private string Field(int slot, string name, string longName)
        {
            string prefix = "S" + slot + "_";
            return HasParam(P(prefix + name)) || !HasParam(P(prefix + longName)) ? P(prefix + name) : P(prefix + longName);
        }

        private static string Base(string name)
        {
            return HasParam(name) ? ParamValue(name, 0).ToString("0.###") : "—";
        }

        private void Selector()
        {
            var card = Card("Profil", "Başka bir profile geçmeden önce değişiklikleri yazın; yazılmayanlar kaybolur.");
            var pick = new ComboBox();
            pick.DropDownStyle = ComboBoxStyle.DropDownList;
            pick.Width = 150;
            int count = ConfigPlaneProfiles.ProfileCount();
            for (int n = 1; n <= count; n++)
            {
                pick.Items.Add(new Option(n, n + " · " + ConfigPlaneProfiles.ProfileNames[n]));
            }
            if (profile > count)
            {
                profile = 1;
            }
            pick.SelectedIndex = profile - 1;
            pick.SelectedIndexChanged += delegate
            {
                profile = pick.SelectedIndex + 1;
                // the page is built again once this event has been handled
                BeginInvoke((MethodInvoker) delegate { Activate(); });
            };
            card.Controls.Add(Caption("Düzenlenen profil"));
            card.Controls.Add(pick);
            card.Controls.Add(Caption(""));
            card.Controls.Add(Caption(""));
            Note(card, "Normal profil temel parametrelerin kendisidir ve bu sayfada düzenlenmez. AUTOTUNE yalnızca Normal profilde çalışır.");
        }

        private void Header(TableLayoutPanel card, params string[] titles)
        {
            foreach (string title in titles)
            {
                card.Controls.Add(Caption(title));
            }
        }

        private void Tune()
        {
            var card = Card("Rate PID ayarı (bit 1)", null, 7);
            Header(card, "Kazanç", "Roll", "temel", "Pitch", "temel", "Yaw", "temel");
            foreach (string gain in new[] {"P", "I", "D", "FF", "IMAX"})
            {
                double max = gain == "IMAX" ? 1 : 5;
                card.Controls.Add(Caption(gain));
                card.Controls.Add(NumberCell(P("RLL_" + gain), 0, max, 0.001));
                card.Controls.Add(Caption(Base("RLL_RATE_" + gain)));
                card.Controls.Add(NumberCell(P("PIT_" + gain), 0, max, 0.001));
                card.Controls.Add(Caption(Base("PTCH_RATE_" + gain)));
                card.Controls.Add(NumberCell(P("YAW_" + gain), 0, max, 0.001));
                card.Controls.Add(Caption(Base("YAW_RATE_" + gain)));
            }
        }

        private void Pair(TableLayoutPanel card, string label, string name, string baseName, double min, double max,
            double step)
        {
            card.Controls.Add(Caption(label));
            card.Controls.Add(Caption(P(name)));
            card.Controls.Add(NumberCell(P(name), min, max, step));
            card.Controls.Add(Caption("temel " + Base(baseName)));
        }

        private void Rates()
        {
            var card = Card("Çubuk hızları ve expo (bit 2)", "ACRO ve FBWX hızlarının ikisinin de yerine geçer.");
            Pair(card, "Roll hızı °/s", "RLL_RATE", "FBWX_RLL_RATE", 10, 720, 1);
            Pair(card, "Pitch hızı °/s", "PIT_RATE", "FBWX_PIT_RATE", 10, 360, 1);
            Pair(card, "Yaw hızı °/s", "YAW_RATE", "FBWX_YAW_RATE", 0, 180, 1);
            Pair(card, "Roll expo %", "EXPO_R", "MAN_EXPO_ROLL", 0, 100, 1);
            Pair(card, "Pitch expo %", "EXPO_P", "MAN_EXPO_PITCH", 0, 100, 1);
            Pair(card, "Yaw expo %", "EXPO_Y", "MAN_EXPO_RUDDER", 0, 100, 1);
        }

        private void Limits()
        {
            var card = Card("FBWX sınırları (bit 3)", null);
            Pair(card, "En yüksek yük faktörü g", "G_MAX", "FBWX_G_MAX", 1.5, 12, 0.5);
            Pair(card, "En düşük yük faktörü g", "G_MIN", "FBWX_G_MIN", -8, 0.5, 0.5);
            Pair(card, "Hücum açısı üst sınırı °", "AOA_MAX", "FBWX_AOA_MAX", -10, 60, 1);
            Pair(card, "Hücum açısı alt sınırı °", "AOA_MIN", "FBWX_AOA_MIN", -60, 10, 1);
            Pair(card, "Seçenekler (bit maskesi)", "OPTIONS", "FBWX_OPTIONS", 0, 65535, 1);
            Pair(card, "Geçiş hızı m/s", "XOVER_SPD", "FBWX_XOVER_SPD", -1, 100, 1);
            Pair(card, "Sabit yarıçaplı loop hızı m/s", "RAD_SPD", "FBWX_RAD_SPD", 0, 100, 1);
        }

        private void Gains()
        {
            var card = Card("FBWX kazançları (bit 4)", null);
            Pair(card, "g hatası kazancı", "NZ_P", "FBWX_NZ_P", 0, 60, 0.5);
            Pair(card, "g hatası integrali", "NZ_I", "FBWX_NZ_I", 0, 120, 0.5);
            Pair(card, "Kayma kazancı", "SSA_P", "FBWX_SSA_P", 0, 10, 0.1);
            Pair(card, "Hücum açısı sınırlayıcı kazancı", "AOA_P", "FBWX_AOA_P", 0, 20, 0.5);
            Pair(card, "Knife-edge kazancı", "KE_GAIN", "FBWX_KE_GAIN", 0, 20, 0.5);
            Pair(card, "Tutum tutma zaman sabiti s", "HOLD_TC", "FBWX_HOLD_TC", 0, 1, 0.05);
        }

        private void MixerAndNozzles()
        {
            var card = Card("Karıştırıcı (bit 5) ve thrust vectoring (bit 6)", null);
            Pair(card, "Elevon / V-kuyruk karışım kazancı", "MIX_GAIN", "MIXING_GAIN", 0.5, 1.2, 0.05);
            Pair(card, "Diferansiyel spoiler rudder oranı %", "DSP_RUDRT", "DSPOILR_RUD_RATE", -100, 100, 1);
            Pair(card, "Nozzle kazancı", "TVC_GAIN", "FBWX_TVC_GAIN", 0, 4, 0.1);
            Pair(card, "Nozzle tam kullanım hızı m/s", "TVC_SPD", "FBWX_TVC_SPD", 0, 100, 1);
        }

        private static string FunctionName(int function)
        {
            foreach (var known in functionNames)
            {
                if (known.Key == function)
                {
                    return known.Value;
                }
            }
            return function.ToString();
        }

        /// <summary>
        /// The names of the servo functions as the servo output page shows
        /// them, with the names of the control surfaces for when the
        /// parameter descriptions have not been downloaded
        /// </summary>
        private static void LoadFunctionNames()
        {
            functionNames = new List<KeyValuePair<int, string>>();
            try
            {
                functionNames.AddRange(ParameterMetaDataRepository.GetParameterOptionsInt("SERVO1_FUNCTION",
                    MainV2.comPort.MAV.cs.firmware.ToString()));
            }
            catch (Exception)
            {
            }
            for (int i = 0; i < SurfaceFunctions.Length; i++)
            {
                bool found = false;
                foreach (var known in functionNames)
                {
                    found |= known.Key == SurfaceFunctions[i];
                }
                if (!found)
                {
                    functionNames.Add(new KeyValuePair<int, string>(SurfaceFunctions[i], SurfaceNames[i]));
                }
            }
        }

        private static Option[] OutputOptions()
        {
            var options = new List<Option>();
            options.Add(new Option(0, "Kullanılmıyor"));
            for (int n = 1; n <= ConfigFBWXThrustVector.MAX_OUTPUTS; n++)
            {
                if (HasParam("SERVO" + n + "_FUNCTION"))
                {
                    int function = (int) ParamValue("SERVO" + n + "_FUNCTION", 0);
                    options.Add(new Option(n, "SERVO" + n + " · " + FunctionName(function)));
                }
            }
            return options.ToArray();
        }

        private static Option[] FunctionOptions()
        {
            var options = new List<Option>();
            options.Add(new Option(0, FunctionName(0) == "0" ? "Disabled" : FunctionName(0)));
            foreach (int function in SurfaceFunctions)
            {
                options.Add(new Option(function, FunctionName(function)));
            }
            return options.ToArray();
        }

        /// <summary>
        /// The servo outputs of the profile, laid out as the servo output
        /// page: position, reverse, function, min, trim, max
        /// </summary>
        private void Servos()
        {
            LoadFunctionNames();
            bars.Clear();
            int slots = SlotCount();
            var card = Card("Servo çıkışları (bit 0)",
                "En çok " + slots + " çıkış bu profilde farklı kurulabilir. Çıkış adının yanında temel ayardaki işlevi yazar. " +
                "Değerler uçakta yalnızca RAM'e uygulanır, SERVOn_ parametreleri kalıcı değişmez.", 8);
            Header(card, "Slot", "Çıkış", "Konum", "Ters", "İşlev", "Min", "Trim", "Max");
            Option[] outputs = OutputOptions();
            Option[] functions = FunctionOptions();
            for (int slot = 1; slot <= slots; slot++)
            {
                string s = "S" + slot + "_";
                card.Controls.Add(Caption(slot.ToString()));

                ComboBox output = ChoiceCell(P(s + "CH"), outputs);
                output.Width = 190;
                card.Controls.Add(output);

                var bar = new HorizontalProgressBar2();
                bar.Minimum = 800;
                bar.Maximum = 2200;
                bar.Value = 800;
                bar.DrawLabel = true;
                bar.Size = new Size(130, 20);
                bar.Margin = new Padding(3, 5, 3, 3);
                bars.Add(bar);
                card.Controls.Add(bar);

                card.Controls.Add(FlagCell(Field(slot, "REV", "REVERSED")));

                ComboBox function = ChoiceCell(Field(slot, "FUNC", "FUNCTION"), functions);
                function.Width = 170;
                card.Controls.Add(function);

                card.Controls.Add(NumberCell(P(s + "MIN"), 800, 2200, 1));
                card.Controls.Add(NumberCell(P(s + "TRIM"), 800, 2200, 1));
                card.Controls.Add(NumberCell(P(s + "MAX"), 800, 2200, 1));
            }
            check = Note(card, "");
            // room for the result of the check, which is written later
            check.MinimumSize = new Size(420, 48);
            check.Font = new Font(check.Font, FontStyle.Bold);
            timer.Start();
        }

        /// <summary>Shows the output each slot is set to, as the aircraft drives it now</summary>
        private void ShowPositions(object sender, EventArgs e)
        {
            try
            {
                for (int slot = 1; slot <= bars.Count; slot++)
                {
                    int output = (int) Current(P("S" + slot + "_CH"), 0);
                    int pwm = 0;
                    if (output > 0)
                    {
                        var property = typeof(CurrentState).GetProperty("ch" + output + "out");
                        if (property != null)
                        {
                            pwm = (int) Convert.ToSingle(property.GetValue(MainV2.comPort.MAV.cs, null));
                        }
                    }
                    HorizontalProgressBar2 bar = bars[slot - 1];
                    bar.Value = Math.Max(bar.Minimum, Math.Min(bar.Maximum, pwm));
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

        protected override void Build()
        {
            Heading = "Uçuş profilleri — Düzenleyici";
            check = null;
            timer.Stop();
            bars.Clear();

            if (ConfigPlaneProfiles.ProfileCount() == 0)
            {
                Card("Uçuş profilleri",
                    "Profil parametreleri bulunamadı. Profilleri etkinleştirin (PRF_ENABLE = 1), uçağı yeniden başlatın ve parametreleri yenileyin.");
                return;
            }

            Selector();

            var use = Card("Bu profil neleri değiştirir", "İşaretlenmeyen gruplar temel ayardan alınır.");
            Bits(use, P("USE"),
                "Servo çıkışları",
                "Rate PID ayarı",
                "Çubuk hızları ve expo",
                "FBWX sınırları",
                "FBWX kazançları",
                "Karıştırıcı",
                "Thrust vectoring");

            Tune();
            Rates();
            Limits();
            Gains();
            MixerAndNozzles();
            Servos();
        }

        private static bool OneOf(int value, int[] list)
        {
            return Array.IndexOf(list, value) >= 0;
        }

        /// <summary>
        /// The checks the aircraft makes on the servo outputs of a profile,
        /// done here on the values in the editors. The aircraft has the last
        /// word: it refuses a profile which fails its own check.
        /// </summary>
        private List<string> ServoProblems()
        {
            var problems = new List<string>();
            var functions = new Dictionary<int, int>();
            for (int n = 1; n <= ConfigFBWXThrustVector.MAX_OUTPUTS; n++)
            {
                if (HasParam("SERVO" + n + "_FUNCTION"))
                {
                    functions[n] = (int) ParamValue("SERVO" + n + "_FUNCTION", 0);
                }
            }
            var used = new List<int>();
            int slots = SlotCount();
            for (int slot = 1; slot <= slots; slot++)
            {
                string s = "S" + slot + "_";
                int output = (int) Current(P(s + "CH"), 0);
                if (output <= 0)
                {
                    continue;
                }
                string name = "S" + slot;
                if (!functions.ContainsKey(output))
                {
                    problems.Add(name + ": SERVO" + output + " çıkışı yok");
                    continue;
                }
                if (used.Contains(output))
                {
                    problems.Add(name + ": SERVO" + output + " iki kez kullanılmış");
                }
                used.Add(output);
                int function = (int) Current(Field(slot, "FUNC", "FUNCTION"), 0);
                if (function != 0 && !OneOf(function, SurfaceFunctions))
                {
                    problems.Add(name + ": işlev " + function + " kontrol yüzeyi değil");
                }
                if (functions[output] != 0 && !OneOf(functions[output], SurfaceFunctions))
                {
                    problems.Add(name + ": SERVO" + output + " temel ayarda kontrol yüzeyi değil");
                }
                double min = Current(P(s + "MIN"), 1100);
                double max = Current(P(s + "MAX"), 1900);
                double trim = Current(P(s + "TRIM"), 1500);
                if (min >= max || trim < min || trim > max)
                {
                    problems.Add(name + ": servo aralığı geçersiz");
                }
                functions[output] = function;
            }
            var assigned = new List<int>(functions.Values);
            bool elevons = assigned.Contains(77) && assigned.Contains(78);
            bool vtail = assigned.Contains(79) && assigned.Contains(80);
            bool spoilers = assigned.Contains(16) && assigned.Contains(17);
            bool flaperons = assigned.Contains(24) && assigned.Contains(25);
            if (!assigned.Contains(4) && !flaperons && !elevons && !spoilers)
            {
                problems.Add("Roll yüzeyi kalmıyor");
            }
            if (!assigned.Contains(19) && !elevons && !vtail && !spoilers)
            {
                problems.Add("Pitch yüzeyi kalmıyor");
            }
            return problems;
        }

        protected override void ValuesChanged()
        {
            if (check == null)
            {
                return;
            }
            if (((long) Current(P("USE"), 0) & 1) == 0)
            {
                check.Text = "Servo çıkışları bu profilde kullanılmıyor (bit 0 kapalı).";
                return;
            }
            List<string> problems = ServoProblems();
            check.Text = problems.Count == 0
                ? "Ön kontrol geçti. Son kontrolü uçak yapar."
                : "Ön kontrol: " + string.Join(" · ", problems.ToArray()) + ". Uçak bu profili reddeder.";
        }
    }
}
