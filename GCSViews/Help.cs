using MissionPlanner.Controls;
using MissionPlanner.Properties;
using MissionPlanner.Utilities;
using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace MissionPlanner.GCSViews
{
    public partial class Help : MyUserControl, IActivate
    {
        private readonly MissionPlanner.Hairline.HLHostPage page = new MissionPlanner.Hairline.HLHostPage();

        public Help()
        {
            InitializeComponent();

            // the earlier controls are kept out of sight; the page drawn here calls what they did
            var kept = new Panel();
            kept.SetBounds(-6000, -6000, 600, 400);
            kept.TabStop = false;
            foreach (Control old in new Control[] {richTextBox1, CHK_showconsole, BUT_updatecheck, linkLabel1, BUT_betaupdate})
            {
                old.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                old.TabStop = false;
                old.Parent = kept;
            }
            Controls.Add(kept);

            page.Title = "Yardım";
            page.Sub = "Güncelleme, konsol ve kısa bilgiler";
            page.Content = BuildPage;
            page.Dock = DockStyle.Fill;
            Controls.Add(page);
        }

        private void BuildPage(MissionPlanner.Hairline.HLStack stack)
        {
            var upper = new MissionPlanner.Hairline.HLColumns();
            upper.EqualHeight = false;
            stack.Controls.Add(upper);

            var update = new MissionPlanner.Hairline.HLPlate("Güncelleme");
            update.Controls.Add(new MissionPlanner.Hairline.HLText(
                "Mission Planner'ın yeni sürümü olup olmadığına bakar. Beta sürümü denenmemiş değişiklikler içerebilir."));
            var updateRow = new MissionPlanner.Hairline.HLFlow();
            if (!Program.WindowsStoreApp)
            {
                var check = new MissionPlanner.Hairline.HLButton("Güncelleme denetle");
                check.Click += delegate { BUT_updatecheck_Click(this, EventArgs.Empty); };
                updateRow.Controls.Add(check);
                var beta = new MissionPlanner.Hairline.HLButton("Beta sürümüne geç");
                beta.Click += delegate { BUT_betaupdate_Click(this, EventArgs.Empty); };
                updateRow.Controls.Add(beta);
            }
            var log = new MissionPlanner.Hairline.HLButton("Değişiklik günlüğü");
            log.Click += delegate { linkLabel1_LinkClicked(this, null); };
            updateRow.Controls.Add(log);
            update.Controls.Add(updateRow);
            upper.Add(update, 1);

            var console = new MissionPlanner.Hairline.HLPlate("Konsol");
            var show = new MissionPlanner.Hairline.HLToggle("Konsol penceresini göster", "bir sonraki açılışta geçerli olur");
            show.Divider = false;
            try
            {
                show.Checked = Settings.Instance.GetBoolean("showconsole");
            }
            catch (Exception)
            {
            }
            show.CheckedChanged += delegate
            {
                Settings.Instance["showconsole"] = show.Checked.ToString();
                show.Changed = false;
            };
            console.Controls.Add(show);
            upper.Add(console, 1);

            string words = "";
            try
            {
                using (var reader = new RichTextBox())
                {
                    reader.Rtf = Resources.help_text;
                    words = reader.Text.Trim();
                }
            }
            catch (Exception)
            {
            }
            if (words != "")
            {
                var about = new MissionPlanner.Hairline.HLPlate("Bilgi");
                var text = new MissionPlanner.Hairline.HLText(words);
                text.MaxWidth = 900;
                about.Controls.Add(text);
                stack.Controls.Add(about);
            }
        }

        public void Activate()
        {
            try
            {
                CHK_showconsole.Checked = Settings.Instance.GetBoolean("showconsole");
            }
            catch
            {
            }

            if (Program.WindowsStoreApp)
            {
                BUT_betaupdate.Visible = false;
                BUT_updatecheck.Visible = false;
            }

            page.Activate();
            page.Later();
        }

        public void BUT_updatecheck_Click(object sender, EventArgs e)
        {
            try
            {
                if (Program.WindowsStoreApp)
                {
                    return;
                }
                Utilities.Update.CheckForUpdate(true);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.ToString(), Strings.ERROR);
            }
        }

        private void CHK_showconsole_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["showconsole"] = CHK_showconsole.Checked.ToString();
        }

        private void Help_Load(object sender, EventArgs e)
        {
            richTextBox1.Rtf = Resources.help_text;
            ThemeManager.ApplyThemeTo(richTextBox1);
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://firmware.ardupilot.org/Tools/MissionPlanner/upgrade/ChangeLog.txt") { UseShellExecute = true });
        }

        private void BUT_betaupdate_Click(object sender, EventArgs e)
        {
            try
            {
                Utilities.Update.dobeta = true;
                if (Control.ModifierKeys == Keys.Control)
                {
                    Utilities.Update.domaster = true;
                    CustomMessageBox.Show("This will update to MASTER release");
                }

                Utilities.Update.DoUpdate();
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.ToString(), Strings.ERROR);
            }
        }
    }
}