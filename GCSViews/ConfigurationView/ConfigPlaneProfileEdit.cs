using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>Flight profiles: the tuning, rates, limits and servo outputs of one profile</summary>
    public class ConfigPlaneProfileEdit : HLPage, IDeactivate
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

        private static readonly string[] Attitudes = {"rest", "right", "hard", "left", "climb"};
        private static List<KeyValuePair<int, string>> functionNames = new List<KeyValuePair<int, string>>();

        private readonly List<HLBar> bars = new List<HLBar>();
        private readonly Timer timer = new Timer();
        private int profile = 1;
        private HLText check;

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

        /// <summary>A number of the profile, with the base value it replaces marked on its gauge</summary>
        private void Pair(Control parent, string label, string name, string baseName, double min, double max, double step,
            string unit)
        {
            HLRow row = Number(parent, label, HasParam(baseName) ? "temel " + ParamValue(baseName, 0).ToString("0.###") : null,
                P(name), min, max, step, unit);
            if (HasParam(baseName))
            {
                row.BaseValue = ParamValue(baseName, 0);
            }
        }

        private void Tabs(HLStack page, int count)
        {
            var tabs = new HLFlow();
            for (int n = 1; n <= count; n++)
            {
                int chosen = n;
                var tab = new HLButton(ConfigPlaneProfiles.ProfileNames[n]);
                tab.Selected = n == profile;
                tab.Click += delegate
                {
                    if (chosen != profile)
                    {
                        profile = chosen;
                        // the page is built again once this click has been handled
                        BeginInvoke((MethodInvoker) delegate { Activate(); });
                    }
                };
                tabs.Controls.Add(tab);
            }
            page.Controls.Add(tabs);
            page.Controls.Add(new HLText("Başka bir profile geçmeden önce değişiklikleri yazın; yazılmayanlar kaybolur. " +
                                         "Normal profil temel parametrelerin kendisidir ve burada düzenlenmez. " +
                                         "AUTOTUNE yalnızca Normal profilde çalışır."));
        }

        private void Tune(Control parent)
        {
            var plate = new HLPlate("Rate PID ayarı · bit 1");
            plate.Controls.Add(new HLText("Turuncu değerler yazılmamış değişikliklerdir. Her kutunun yanında temel değer yazar."));
            var grid = new HLGrid(new float[] {46, -1, 70, -1, 70, -1, 70},
                new[] {"", "ROLL", "TEMEL", "PITCH", "TEMEL", "YAW", "TEMEL"});
            foreach (string gain in new[] {"P", "I", "D", "FF", "IMAX"})
            {
                double max = gain == "IMAX" ? 1 : 5;
                grid.AddRow(Cell(gain),
                    NumberCell(P("RLL_" + gain), 0, max, 0.001), Cell(BaseText("RLL_RATE_" + gain)),
                    NumberCell(P("PIT_" + gain), 0, max, 0.001), Cell(BaseText("PTCH_RATE_" + gain)),
                    NumberCell(P("YAW_" + gain), 0, max, 0.001), Cell(BaseText("YAW_RATE_" + gain)));
            }
            plate.Controls.Add(grid);
            parent.Controls.Add(plate);
        }

        private static string BaseText(string name)
        {
            return HasParam(name) ? ParamValue(name, 0).ToString("0.###") : "—";
        }

        private static HLText Cell(string text)
        {
            var cell = new HLText(text, HL.Muted, HL.Mono(8));
            cell.Below = 0;
            cell.Middle = true;
            return cell;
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
        private void Servos(HLStack page)
        {
            LoadFunctionNames();
            bars.Clear();
            int slots = SlotCount();
            var plate = Plate(page, "Servo çıkışları · bit 0",
                "En çok " + slots + " çıkış bu profilde farklı kurulabilir. Çıkış adının yanında temel ayardaki işlevi yazar. " +
                "Değerler uçakta yalnızca RAM'e uygulanır, SERVOn_ parametreleri kalıcı değişmez.");
            var grid = new HLGrid(new float[] {24, -1.3f, -1, 52, -1.1f, 84, 84, 84},
                new[] {"#", "ÇIKIŞ", "KONUM", "TERS", "İŞLEV", "MIN", "TRIM", "MAX"});
            grid.MinWidth = 820;
            Option[] outputs = OutputOptions();
            Option[] functions = FunctionOptions();
            for (int slot = 1; slot <= slots; slot++)
            {
                string s = "S" + slot + "_";
                var bar = new HLBar();
                bars.Add(bar);
                grid.AddRow(Cell(slot.ToString()),
                    ChoiceCell(P(s + "CH"), outputs),
                    bar,
                    FlagCell(Field(slot, "REV", "REVERSED")),
                    ChoiceCell(Field(slot, "FUNC", "FUNCTION"), functions),
                    NumberCell(P(s + "MIN"), 800, 2200, 1),
                    NumberCell(P(s + "TRIM"), 800, 2200, 1),
                    NumberCell(P(s + "MAX"), 800, 2200, 1));
            }
            plate.Controls.Add(grid);
            check = new HLText("", HL.Text, HL.UiBold(9));
            check.Below = 0;
            plate.Controls.Add(check);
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
                    int pwm = -1;
                    if (output > 0)
                    {
                        var property = typeof(CurrentState).GetProperty("ch" + output + "out");
                        if (property != null)
                        {
                            pwm = (int) Convert.ToSingle(property.GetValue(MainV2.comPort.MAV.cs, null));
                        }
                    }
                    bars[slot - 1].Pwm = pwm;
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

        protected override void Build(HLStack page)
        {
            Heading("Profil düzenle", "Bir profilin ayarı, hızları, sınırları ve servo çıkışları");
            check = null;
            timer.Stop();
            bars.Clear();

            int count = ConfigPlaneProfiles.ProfileCount();
            if (count == 0)
            {
                Plate(page, "Uçuş profilleri",
                    "Profil parametreleri bulunamadı. Profilleri etkinleştirin (PRF_ENABLE = 1), uçağı yeniden başlatın ve parametreleri yenileyin.");
                return;
            }
            if (profile > count)
            {
                profile = 1;
            }
            Tabs(page, count);

            var top = new HLColumns();
            page.Controls.Add(top);
            var figure = new HLPlate();
            var jet = new HLJet(Attitudes[profile % Attitudes.Length]);
            jet.TagLeft = ConfigPlaneProfiles.ProfileNames[profile].ToLowerInvariant();
            figure.Controls.Add(jet);
            figure.Controls.Add(new HLText("İşaretlenmeyen gruplar temel ayardan alınır."));
            top.Add(figure, 1);
            var use = new HLPlate("Bu profil neleri değiştirir");
            use.Controls.Add(new HLText(P("USE"), HL.Muted, HL.Mono(7.5f)));
            Bits(use, P("USE"),
                "Servo çıkışları",
                "Rate PID ayarı",
                "Çubuk hızları ve expo",
                "FBWX sınırları",
                "FBWX kazançları",
                "Karıştırıcı",
                "Thrust vectoring");
            top.Add(use, 1.9f);

            var tune = new HLColumns();
            tune.EqualHeight = false;
            page.Controls.Add(tune);
            var left = new HLStack();
            Tune(left);
            tune.Add(left, 1.3f);
            var rates = new HLPlate("Çubuk hızları ve expo · bit 2");
            rates.Controls.Add(new HLText("ACRO ve FBWX hızlarının ikisinin de yerine geçer. Kesikli çizgi temel değerdir."));
            Pair(rates, "Roll hızı", "RLL_RATE", "FBWX_RLL_RATE", 10, 720, 1, "°/s");
            Pair(rates, "Pitch hızı", "PIT_RATE", "FBWX_PIT_RATE", 10, 360, 1, "°/s");
            Pair(rates, "Yaw hızı", "YAW_RATE", "FBWX_YAW_RATE", 0, 180, 1, "°/s");
            Pair(rates, "Roll expo", "EXPO_R", "MAN_EXPO_ROLL", 0, 100, 1, "%");
            Pair(rates, "Pitch expo", "EXPO_P", "MAN_EXPO_PITCH", 0, 100, 1, "%");
            Pair(rates, "Yaw expo", "EXPO_Y", "MAN_EXPO_RUDDER", 0, 100, 1, "%");
            tune.Add(rates, 1);

            var limits = new HLColumns();
            limits.EqualHeight = false;
            page.Controls.Add(limits);
            var lim = new HLPlate("FBWX sınırları · bit 3");
            Pair(lim, "En yüksek yük faktörü", "G_MAX", "FBWX_G_MAX", 1.5, 12, 0.5, "g");
            Pair(lim, "En düşük yük faktörü", "G_MIN", "FBWX_G_MIN", -8, 0.5, 0.5, "g");
            Pair(lim, "Hücum açısı üst sınırı", "AOA_MAX", "FBWX_AOA_MAX", -10, 60, 1, "°");
            Pair(lim, "Hücum açısı alt sınırı", "AOA_MIN", "FBWX_AOA_MIN", -60, 10, 1, "°");
            Pair(lim, "Seçenekler (bit maskesi)", "OPTIONS", "FBWX_OPTIONS", 0, 65535, 1, "");
            Pair(lim, "Geçiş hızı", "XOVER_SPD", "FBWX_XOVER_SPD", 0, 100, 1, "m/s");
            Pair(lim, "Sabit yarıçaplı loop hızı", "RAD_SPD", "FBWX_RAD_SPD", 0, 100, 1, "m/s");
            limits.Add(lim, 1);
            var gains = new HLPlate("FBWX kazançları · bit 4");
            Pair(gains, "g hatası kazancı", "NZ_P", "FBWX_NZ_P", 0, 60, 0.5, "");
            Pair(gains, "g hatası integrali", "NZ_I", "FBWX_NZ_I", 0, 120, 0.5, "");
            Pair(gains, "Kayma kazancı", "SSA_P", "FBWX_SSA_P", 0, 10, 0.1, "");
            Pair(gains, "Hücum açısı sınırlayıcı kazancı", "AOA_P", "FBWX_AOA_P", 0, 20, 0.5, "");
            Pair(gains, "Knife-edge kazancı", "KE_GAIN", "FBWX_KE_GAIN", 0, 20, 0.5, "");
            Pair(gains, "Tutum tutma zaman sabiti", "HOLD_TC", "FBWX_HOLD_TC", 0, 1, 0.05, "s");
            limits.Add(gains, 1);

            var mix = Plate(page, "Karıştırıcı · bit 5 ve thrust vectoring · bit 6", null);
            var mixColumns = new HLColumns();
            mixColumns.Gap = 32;
            mix.Controls.Add(mixColumns);
            var mixLeft = new HLStack();
            mixLeft.Gap = 0;
            Pair(mixLeft, "Elevon / V-kuyruk karışım kazancı", "MIX_GAIN", "MIXING_GAIN", 0.5, 1.2, 0.05, "");
            Pair(mixLeft, "Diferansiyel spoiler rudder oranı", "DSP_RUDRT", "DSPOILR_RUD_RATE", -100, 100, 1, "%");
            mixColumns.Add(mixLeft, 1);
            var mixRight = new HLStack();
            mixRight.Gap = 0;
            Pair(mixRight, "Nozzle kazancı", "TVC_GAIN", "FBWX_TVC_GAIN", 0, 4, 0.1, "");
            Pair(mixRight, "Nozzle tam kullanım hızı", "TVC_SPD", "FBWX_TVC_SPD", 0, 100, 1, "m/s");
            mixColumns.Add(mixRight, 1);

            Servos(page);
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
            string before = check.Text;
            if (((long) Current(P("USE"), 0) & 1) == 0)
            {
                check.Text = "Servo çıkışları bu profilde kullanılmıyor (bit 0 kapalı).";
                check.Color = HL.Muted;
            }
            else
            {
                List<string> problems = ServoProblems();
                check.Text = problems.Count == 0
                    ? "Ön kontrol geçti. Son kontrolü uçak yapar."
                    : "Ön kontrol: " + string.Join(" · ", problems.ToArray()) + ". Uçak bu profili reddeder.";
                check.Color = problems.Count == 0 ? HL.Accent : HL.Amber;
            }
            if (before != check.Text)
            {
                // the text may take more or fewer lines than it did
                Relayout();
            }
        }
    }
}
