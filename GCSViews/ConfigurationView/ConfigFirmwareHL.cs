using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MissionPlanner.ArduPilot;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// Firmware installation in the hairline look. Finding the board, the
    /// download and the upload are done by the earlier page, which this one
    /// holds without showing; only what is seen is new.
    /// </summary>
    public class ConfigFirmwareHL : HLPage, IDeactivate
    {
        private static readonly APFirmware.MAV_TYPE[] Types =
        {
            APFirmware.MAV_TYPE.FIXED_WING, APFirmware.MAV_TYPE.Copter, APFirmware.MAV_TYPE.HELICOPTER,
            APFirmware.MAV_TYPE.GROUND_ROVER, APFirmware.MAV_TYPE.SUBMARINE, APFirmware.MAV_TYPE.ANTENNA_TRACKER
        };

        private static readonly string[] Kinds = {"plane", "copter", "heli", "rover", "sub", "tracker"};
        private static readonly string[] Names = {"Plane", "Copter", "Helicopter", "Rover", "Sub", "Antenna tracker"};

        private static readonly APFirmware.RELEASE_TYPES[] Releases =
        {
            APFirmware.RELEASE_TYPES.OFFICIAL, APFirmware.RELEASE_TYPES.BETA, APFirmware.RELEASE_TYPES.DEV
        };

        private static readonly string[] ReleaseNames = {"Stable", "Beta", "Development"};

        private readonly ConfigFirmwareManifest engine = new ConfigFirmwareManifest();
        private readonly List<HLText> versions = new List<HLText>();
        private readonly List<HLButton> installs = new List<HLButton>();
        private readonly List<HLButton> channels = new List<HLButton>();
        private HLButton every;
        private HLProgress progress;
        private HLText state;
        private int percent;
        private int asked;

        public ConfigFirmwareHL()
        {
            engine.Visible = false;
            engine.SetBounds(0, 0, 0, 0);
            Controls.Add(engine);
            engine.Sink = Progress;
        }

        /// <summary>Called by the uploader, on the thread of the window, while that thread is busy uploading</summary>
        private void Progress(int done, string text)
        {
            if (progress == null || progress.IsDisposed)
            {
                return;
            }
            if (done >= 0)
            {
                percent = done;
            }
            progress.Show(percent, percent + " %", percent >= 100 ? HL.Accent : HL.Amber);
            state.Text = text ?? "";
            state.Color = HL.Text;
            progress.Update();
            state.Update();
        }

        private void Say(string text, System.Drawing.Color color)
        {
            state.Text = text;
            state.Color = color;
            Relayout();
        }

        private void Fetch()
        {
            int mine = ++asked;
            var release = engine.Release;
            foreach (HLButton button in installs)
            {
                button.Enabled = false;
                button.Invalidate();
            }
            every.Enabled = false;
            every.Invalidate();
            foreach (HLText version in versions)
            {
                version.Text = "getting the list…";
            }
            for (int i = 0; i < channels.Count; i++)
            {
                channels[i].Selected = Releases[i] == release;
            }
            Task.Run(() =>
            {
                string[] texts = null;
                try
                {
                    APFirmware.GetList("https://firmware.oborne.me/manifest.json.gz");
                    var options = APFirmware.GetRelease(release);
                    texts = new string[Types.Length];
                    for (int i = 0; i < Types.Length; i++)
                    {
                        string type = Types[i].ToString();
                        var ofType = options.Where(a => a.MavType == type).ToList();
                        if (ofType.Count == 0)
                        {
                            continue;
                        }
                        var newest = ofType.Max(a => a.MavFirmwareVersion);
                        var first = ofType.First(a => a.MavFirmwareVersion == newest);
                        texts[i] = (string.IsNullOrEmpty(first.MavFirmwareVersionStr)
                                       ? first.MavFirmwareVersion.ToString()
                                       : first.MavFirmwareVersionStr) + " " + first.MavFirmwareVersionType;
                    }
                }
                catch (Exception)
                {
                    texts = null;
                }
                try
                {
                    if (IsDisposed || !IsHandleCreated)
                    {
                        return;
                    }
                    BeginInvoke((MethodInvoker) delegate
                    {
                        if (mine != asked)
                        {
                            return;
                        }
                        for (int i = 0; i < versions.Count; i++)
                        {
                            bool there = texts != null && texts[i] != null;
                            versions[i].Text = there ? texts[i] : "none";
                            installs[i].Enabled = there;
                            installs[i].Invalidate();
                        }
                        every.Enabled = texts != null;
                        every.Invalidate();
                        if (texts == null)
                        {
                            Say("Could not get the firmware list. Check the internet connection.", HL.Amber);
                        }
                    });
                }
                catch (Exception)
                {
                }
            });
        }

        private void Install(int index)
        {
            var answer = CustomMessageBox.Show(
                Strings.AreYouSureYouWantToUpload + Names[index] + " " + versions[index].Text + Strings.QuestionMark,
                Strings.Continue, MessageBoxButtons.YesNo);
            if (answer != (int) DialogResult.Yes)
            {
                return;
            }
            percent = 0;
            engine.Upload(Types[index], false);
        }

        protected override void Build(HLStack page)
        {
            Heading("Install firmware", "Loading ArduPilot software onto the board");
            Footer(false);
            versions.Clear();
            installs.Clear();
            channels.Clear();
            percent = 0;

            var channel = Plate(page, "Release channel", "The stable release is recommended for flying. Beta and development releases may contain untested changes.");
            var channelRow = new HLFlow();
            for (int i = 0; i < Releases.Length; i++)
            {
                var release = Releases[i];
                var button = new HLButton(ReleaseNames[i]);
                button.Width = 130;
                button.Click += delegate
                {
                    if (release == APFirmware.RELEASE_TYPES.DEV && engine.Release != release)
                    {
                        CustomMessageBox.Show(Strings.TrunkWarning, Strings.Trunk);
                    }
                    engine.Release = release;
                    Fetch();
                };
                channels.Add(button);
                channelRow.Controls.Add(button);
            }
            channel.Controls.Add(channelRow);

            var vehicles = Plate(page, "Vehicle",
                "Plug the board in over USB and wait on this screen without connecting. When a vehicle is chosen the board is found and the software is downloaded and installed.");
            var tiles = new HLFlow();
            tiles.EqualCells = 6;
            for (int i = 0; i < Types.Length; i++)
            {
                int index = i;
                var tile = new HLPlate();
                tile.Pad = 12;
                tile.Gap = 6;
                tile.Controls.Add(new HLVehicle(Kinds[i]));
                var name = new HLText(Names[i], HL.Text, HL.UiBold(9.5f));
                name.Below = 0;
                tile.Controls.Add(name);
                var version = new HLText("", HL.Muted, HL.Mono(8));
                tile.Controls.Add(version);
                versions.Add(version);
                var install = new HLButton("Install");
                install.Width = 90;
                install.Click += delegate { Install(index); };
                installs.Add(install);
                var installRow = new HLFlow();
                installRow.Controls.Add(install);
                tile.Controls.Add(installRow);
                tiles.Controls.Add(tile);
            }
            vehicles.Controls.Add(tiles);

            var status = Plate(page, "Status", null);
            progress = new HLProgress("Upload");
            progress.Show(0, "waiting", HL.Accent);
            status.Controls.Add(progress);
            state = new HLText("A board shows here when it is plugged in.");
            state.MaxWidth = 1200;
            status.Controls.Add(state);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);

            var other = new HLPlate("Other software");
            other.Controls.Add(new HLText("Choose among every board and release in the list, or install a firmware file from this computer."));
            var otherRow = new HLFlow();
            every = new HLButton("All options");
            every.Click += delegate
            {
                percent = 0;
                engine.Upload(APFirmware.MAV_TYPE.Copter, true);
            };
            otherRow.Controls.Add(every);
            var file = new HLButton("Install from file");
            file.Click += delegate
            {
                percent = 0;
                engine.UploadFile();
            };
            otherRow.Controls.Add(file);
            other.Controls.Add(otherRow);
            lower.Add(other, 1);

            var boot = new HLPlate("Bootloader");
            var warning = new HLText("If a bootloader update is interrupted the board may become unusable. Do it only when needed.");
            warning.Color = HL.Amber;
            boot.Controls.Add(warning);
            var bootRow = new HLFlow();
            var enter = new HLButton("Enter bootloader");
            enter.Click += delegate { engine.EnterBootloader(); };
            bootRow.Controls.Add(enter);
            var update = new HLButton("Update bootloader");
            update.Click += delegate { engine.UpdateBootloader(); };
            bootRow.Controls.Add(update);
            boot.Controls.Add(bootRow);
            lower.Add(boot, 1);

            engine.Watch(true);
            Fetch();
        }

        public void Deactivate()
        {
            asked++;
            engine.Watch(false);
            engine.Release = APFirmware.RELEASE_TYPES.OFFICIAL;
        }
    }
}
