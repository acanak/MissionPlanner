using System.Collections.Generic;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>Flight profiles: which profile is used when</summary>
    public class ConfigPlaneProfiles : HLPage
    {
        public const int PROFILE_SWITCH = 187;
        public const int MAX_PROFILES = 4;

        public static readonly string[] ProfileNames = {"Normal", "Profil 1", "Profil 2", "Profil 3", "Profil 4"};
        private static readonly string[] Attitudes = {"rest", "right", "hard", "left", "climb"};

        /// <summary>The number of profiles the firmware was built with</summary>
        public static int ProfileCount()
        {
            int count = 0;
            for (int n = 1; n <= MAX_PROFILES; n++)
            {
                if (HasParam("PRF" + n + "_USE"))
                {
                    count = n;
                }
            }
            return count;
        }

        private static Option[] Profiles(bool withNoChange)
        {
            var options = new List<Option>();
            if (withNoChange)
            {
                options.Add(new Option(-1, "Değiştirme"));
            }
            int count = ProfileCount();
            for (int n = 0; n <= count; n++)
            {
                options.Add(new Option(n, ProfileNames[n]));
            }
            return options.ToArray();
        }

        private static string SwitchChannels()
        {
            var found = new List<string>();
            for (int n = 1; n <= 16; n++)
            {
                if ((int) ParamValue("RC" + n + "_OPTION", 0) == PROFILE_SWITCH)
                {
                    found.Add("kanal " + n);
                }
            }
            return found.Count == 0 ? "atanmadı" : string.Join(", ", found.ToArray());
        }

        private static string Fact(int profile, int bit, string name, string baseName, string unit)
        {
            string value = profile == 0 || ((long) ParamValue("PRF" + profile + "_USE", 0) & (1L << bit)) == 0
                ? (profile == 0 ? ParamValue(baseName, 0).ToString("0.##") + unit : "temel")
                : ParamValue("PRF" + profile + "_" + name, 0).ToString("0.##") + unit;
            return value;
        }

        /// <summary>A card for a profile: the jet in an attitude of its own, and what the profile sets</summary>
        private HLPlate Card(int profile)
        {
            var card = new HLPlate();
            bool isDefault = (int) ParamValue("PRF_DEFAULT", 0) == profile;
            card.Border = isDefault ? HL.Accent : HL.Line;
            card.TagLeft = profile.ToString();
            card.TagRight = isDefault ? "varsayılan" : "";
            var jet = new HLJet(Attitudes[profile % Attitudes.Length]);
            jet.Answers = false;
            jet.MaxHeight = 190;
            card.Controls.Add(jet);
            card.Controls.Add(new HLText(ProfileNames[profile], HL.Text, HL.UiBold(10)));
            card.Controls.Add(new HLKeyValue("Roll hızı", Fact(profile, 2, "RLL_RATE", "FBWX_RLL_RATE", " °/s")));
            card.Controls.Add(new HLKeyValue("g üst sınırı", Fact(profile, 3, "G_MAX", "FBWX_G_MAX", "")));
            bool servos = profile > 0 && ((long) ParamValue("PRF" + profile + "_USE", 0) & 1) != 0;
            card.Controls.Add(new HLKeyValue("Servo düzeni", servos ? "kendi düzeni" : "temel"));
            return card;
        }

        protected override void Build(HLStack page)
        {
            Heading("Profiller", "Hangi profil ne zaman kullanılır");

            if (!HasParam("PRF_ENABLE"))
            {
                Plate(page, "Uçuş profilleri", "Bu uçaktaki yazılımda uçuş profilleri yok (PRF_ENABLE parametresi bulunamadı).");
                return;
            }

            int count = ProfileCount();
            if (count > 0)
            {
                var cards = new HLColumns();
                page.Controls.Add(cards);
                for (int n = 0; n <= count; n++)
                {
                    cards.Add(Card(n), 1);
                }
            }

            var top = new HLColumns();
            top.EqualHeight = false;
            page.Controls.Add(top);
            var general = new HLPlate("Genel");
            Choice(general, "Profilleri etkinleştir", "yeniden başlatma ister", "PRF_ENABLE", new Option(0, "Kapalı"),
                new Option(1, "Etkin"));
            top.Add(general, 1);
            if (!HasParam("PRF_DEFAULT"))
            {
                general.Controls.Add(new HLText("Diğer ayarlar, etkinleştirip uçağı yeniden başlattıktan ve parametreleri yeniledikten sonra görünür."));
                return;
            }
            Choice(general, "Varsayılan profil", null, "PRF_DEFAULT", Profiles(false));
            Choice(general, "Otomatik modlarda ve RC failsafe'te", null, "PRF_AUTO", Profiles(false));
            Number(general, "Geçiş süresi", "0 = harmanlamasız", "PRF_BLEND_T", 0, 5, 0.1, "s");

            var rc = new HLPlate("RC anahtarı");
            rc.Controls.Add(new HLSwitch3(new[] {ProfileNames[0], ProfileNames[1], ProfileNames[2]}));
            rc.Controls.Add(new HLText("Düşük konum her zaman geri dönüş yoludur. Atamak için kanalın RCn_OPTION parametresini 187 yapın."));
            rc.Controls.Add(new HLKeyValue("Şu an atanmış", SwitchChannels()));
            top.Add(rc, 1);

            var byMode = Plate(page, "Uçuş moduna göre profil",
                "Mod anahtarının her konumu için. \"Değiştirme\" o konumda profili olduğu gibi bırakır.");
            var rail = new HLFlow();
            rail.EqualCells = 6;
            Option[] modes = ConfigFBWX.FlightModes();
            for (int i = 1; i <= 6; i++)
            {
                string modeName = "";
                int mode = (int) ParamValue("FLTMODE" + i, -1);
                foreach (Option option in modes)
                {
                    if ((int) option.Value == mode)
                    {
                        modeName = " · " + option.Text;
                    }
                }
                rail.Controls.Add(new HLCell(i + modeName, ChoiceCell("PRF_MODE" + i, Profiles(true))));
            }
            byMode.Controls.Add(rail);

            var order = Plate(page, "Seçim sırası", null);
            order.Controls.Add(new HLKeyValue("1  Otomatik mod, AUTOTUNE veya uçuşta tuning etkinse", "otomatik profil ya da Normal"));
            order.Controls.Add(new HLKeyValue("2  RC anahtarı atanmışsa", "anahtarın konumu"));
            order.Controls.Add(new HLKeyValue("3  Mod anahtarı konumuna profil atanmışsa", "o profil"));
            order.Controls.Add(new HLKeyValue("4  Hiçbiri değilse", "varsayılan profil"));
            var wait = new HLText("AHRS sağlıksızken, FBWX toparlanırken veya RC failsafe sırasında geçiş bekletilir; " +
                                  "5 s içinde olmazsa istek düşer.");
            order.Controls.Add(wait);
            order.Controls.Add(new HLText("Bir profil devredeyken parametre listesinden \"tüm parametreleri yaz\" kullanmayın: " +
                                          "profil değerleri temel ayarın üzerine kalıcı yazılır.", HL.Amber, HL.Ui(9)));
        }
    }
}
