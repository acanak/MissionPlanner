using System.Collections.Generic;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>Flight profiles: which profile is used when</summary>
    public class ConfigPlaneProfiles : HLPage
    {
        public const int PROFILE_SWITCH = 187;
        public const int MAX_PROFILES = 4;

        public static readonly string[] ProfileNames = {"Normal", "Profile 1", "Profile 2", "Profile 3", "Profile 4"};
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
                options.Add(new Option(-1, "No change"));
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
                    found.Add("channel " + n);
                }
            }
            return found.Count == 0 ? "not assigned" : string.Join(", ", found.ToArray());
        }

        private static string Fact(int profile, int bit, string name, string baseName, string unit)
        {
            string value = profile == 0 || ((long) ParamValue("PRF" + profile + "_USE", 0) & (1L << bit)) == 0
                ? (profile == 0 ? ParamValue(baseName, 0).ToString("0.##") + unit : "base")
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
            card.TagRight = isDefault ? "default" : "";
            var jet = new HLJet(Attitudes[profile % Attitudes.Length]);
            jet.Answers = false;
            jet.MaxHeight = 190;
            card.Controls.Add(jet);
            card.Controls.Add(new HLText(ProfileNames[profile], HL.Text, HL.UiBold(10)));
            card.Controls.Add(new HLKeyValue("Roll rate", Fact(profile, 2, "RLL_RATE", "FBWX_RLL_RATE", " °/s")));
            card.Controls.Add(new HLKeyValue("g upper limit", Fact(profile, 3, "G_MAX", "FBWX_G_MAX", "")));
            bool servos = profile > 0 && ((long) ParamValue("PRF" + profile + "_USE", 0) & 1) != 0;
            card.Controls.Add(new HLKeyValue("Servo layout", servos ? "own layout" : "base"));
            return card;
        }

        protected override void Build(HLStack page)
        {
            Heading("Profiles", "Which profile is used when");

            if (!HasParam("PRF_ENABLE"))
            {
                Plate(page, "Flight profiles", "The software on this aircraft has no flight profiles (PRF_ENABLE parameter not found).");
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
            var general = new HLPlate("General");
            Choice(general, "Enable profiles", "needs a restart", "PRF_ENABLE", new Option(0, "Off"),
                new Option(1, "Enabled"));
            top.Add(general, 1);
            if (!HasParam("PRF_DEFAULT"))
            {
                general.Controls.Add(new HLText("The other settings show after enabling, restarting the aircraft and refreshing the parameters."));
                return;
            }
            Choice(general, "Default profile", null, "PRF_DEFAULT", Profiles(false));
            Choice(general, "In automatic modes and in RC failsafe", null, "PRF_AUTO", Profiles(false));
            Number(general, "Transition time", "0 = no blending", "PRF_BLEND_T", 0, 5, 0.1, "s");

            var rc = new HLPlate("RC switch");
            rc.Controls.Add(new HLSwitch3(new[] {ProfileNames[0], ProfileNames[1], ProfileNames[2]}));
            rc.Controls.Add(new HLText("The low position is always the way back. To assign, set the channel's RCn_OPTION parameter to 187."));
            rc.Controls.Add(new HLKeyValue("Assigned now", SwitchChannels()));
            top.Add(rc, 1);

            var byMode = Plate(page, "Profile by flight mode",
                "For each position of the mode switch. \"No change\" leaves the profile as it is in that position.");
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

            var order = Plate(page, "Order of choice", null);
            order.Controls.Add(new HLKeyValue("1  In an automatic mode, AUTOTUNE or in-flight tuning", "automatic profile or Normal"));
            order.Controls.Add(new HLKeyValue("2  If an RC switch is assigned", "position of the switch"));
            order.Controls.Add(new HLKeyValue("3  If a profile is assigned to the mode switch position", "that profile"));
            order.Controls.Add(new HLKeyValue("4  If none of these", "default profile"));
            var wait = new HLText("A change is held while the AHRS is unhealthy, FBWX is recovering or during RC failsafe; " +
                                  "if it cannot be made within 5 s the request is dropped.");
            order.Controls.Add(wait);
            order.Controls.Add(new HLText("Do not use \"write all parameters\" from the parameter list while a profile is active: " +
                                          "the profile values would be written permanently over the base setup.", HL.Amber, HL.Ui(9)));
        }
    }
}
