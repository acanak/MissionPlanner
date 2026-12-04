using System.Collections.Generic;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>Flight profiles: which profile is used when</summary>
    public class ConfigPlaneProfiles : FbwxParamPage
    {
        public const int PROFILE_SWITCH = 187;
        public const int MAX_PROFILES = 4;

        public static readonly string[] ProfileNames = {"Normal (temel)", "Profil 1", "Profil 2", "Profil 3", "Profil 4"};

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
                options.Add(new Option(-1, "−1 · Değiştirme"));
            }
            int count = ProfileCount();
            for (int n = 0; n <= count; n++)
            {
                options.Add(new Option(n, n + " · " + ProfileNames[n]));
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

        protected override void Build()
        {
            Heading = "Uçuş profilleri — Seçim";

            if (!HasParam("PRF_ENABLE"))
            {
                Card("Uçuş profilleri", "Bu uçaktaki yazılımda uçuş profilleri yok (PRF_ENABLE parametresi bulunamadı).");
                return;
            }

            var general = Card("Genel", null);
            Choice(general, "Profilleri etkinleştir (yeniden başlatma ister)", "PRF_ENABLE",
                new Option(0, "0 · Kapalı"), new Option(1, "1 · Etkin"));
            if (!HasParam("PRF_DEFAULT"))
            {
                Note(general, "Diğer ayarlar, etkinleştirip uçağı yeniden başlattıktan ve parametreleri yeniledikten sonra görünür.");
                return;
            }
            Choice(general, "Varsayılan profil", "PRF_DEFAULT", Profiles(false));
            Choice(general, "Otomatik modlarda ve RC failsafe'te profil", "PRF_AUTO", Profiles(false));
            Number(general, "Geçiş süresi (0 = harmanlamasız)", "PRF_BLEND_T", 0, 5, 0.1, "s");

            var rc = Card("RC anahtarı",
                "Üç konumlu anahtar: düşük = Normal, orta = Profil 1, yüksek = Profil 2. " +
                "Düşük konum her zaman geri dönüş yoludur.");
            var assigned = Caption("Şu an atanmış: " + SwitchChannels());
            rc.Controls.Add(assigned);
            rc.SetColumnSpan(assigned, rc.ColumnCount);
            for (int n = 5; n <= 16; n++)
            {
                string name = "RC" + n + "_OPTION";
                if ((int) ParamValue(name, 0) == PROFILE_SWITCH)
                {
                    Number(rc, "Kanal " + n + " işlevi (187 = profil anahtarı)", name, 0, 300, 1, "");
                }
            }
            Note(rc, "Yeni bir kanal atamak için o kanalın RCn_OPTION parametresini 187 yapın.");

            var byMode = Card("Uçuş moduna göre profil",
                "Mod anahtarının her konumu için. \"Değiştirme\" o konumda profili olduğu gibi bırakır.");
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
                Choice(byMode, "Konum " + i + modeName, "PRF_MODE" + i, Profiles(true));
            }

            var order = Card("Seçim sırası", null);
            Note(order, "1. Otomatik mod, AUTOTUNE veya uçuşta tuning etkinse: otomatik profil ya da Normal");
            Note(order, "2. RC anahtarı atanmışsa: anahtarın konumu");
            Note(order, "3. Mod anahtarı konumuna atanmış profil");
            Note(order, "4. Varsayılan profil");
            Note(order, "AHRS sağlıksızken, FBWX toparlanırken veya RC failsafe sırasında geçiş bekletilir; " +
                        "5 s içinde olmazsa istek düşer ve yeniden seçmek gerekir.");
            Note(order, "Bir profil devredeyken parametre listesinden \"tüm parametreleri yaz\" kullanmayın: " +
                        "profil değerleri temel ayarın üzerine kalıcı yazılır.");
        }
    }
}
