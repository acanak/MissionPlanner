using MissionPlanner.Controls;
using MissionPlanner.Hairline;
using MissionPlanner.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// The compasses in the hairline look: their order of priority, which are
    /// used, and the onboard calibration. The list is built, and the
    /// priorities are written, as the earlier page did.
    /// </summary>
    public class ConfigCompassHL : HLPage, IDeactivate
    {
        private List<ConfigHWCompass2.CompassDeviceInfo> list = new List<ConfigHWCompass2.CompassDeviceInfo>();
        private readonly List<MAVLink.MAVLinkMessage> progress = new List<MAVLink.MAVLinkMessage>();
        private readonly List<MAVLink.MAVLinkMessage> reports = new List<MAVLink.MAVLinkMessage>();
        private readonly Timer timer = new Timer();
        private readonly HLProgress[] bars = new HLProgress[3];
        private HLText result;
        private HLButton accept, cancel;
        private int sub1 = -1, sub2 = -1;
        private bool rebootRequired;
        private bool keepList;

        public ConfigCompassHL()
        {
            timer.Interval = 200;
            timer.Tick += delegate { Tick(); };
        }

        /// <summary>The compasses the aircraft has, those with a priority first; one with a priority which is no longer found is marked missing</summary>
        private void ReadList()
        {
            list = MainV2.comPort.MAV.param.Where(a => a.Name.StartsWith("COMPASS") && a.Name.Contains("DEV_ID") && a.Value != 0)
                .Select((a, b) => new ConfigHWCompass2.CompassDeviceInfo(b, a.Name, (uint) a.Value))
                .OrderBy(a => a.ParamName).ToList();
            var prio = MainV2.comPort.MAV.param.Where(a => a.Name.StartsWith("COMPASS_PRIO") && a.Value != 0)
                .Select((a, b) => new ConfigHWCompass2.CompassDeviceInfo(b, a.Name, (uint) a.Value))
                .OrderBy(a => a.ParamName).ToList();
            foreach (var item in prio)
            {
                item.Missing = !(item.DevID == 0 || list.Any(b => b.DevID == item.DevID));
            }
            list = list.Where(a => !prio.Any(b => b.DevID == a.DevID)).ToList();
            list.InsertRange(0, prio);
        }

        /// <summary>Writes the first three of the list as the priorities, clearing the second and third when the list is shorter</summary>
        private void WritePriorities()
        {
            string[] names = {"COMPASS_PRIO1_ID", "COMPASS_PRIO2_ID", "COMPASS_PRIO3_ID"};
            for (int i = 0; i < 3; i++)
            {
                if (i >= list.Count && i == 0)
                {
                    continue;
                }
                try
                {
                    bool ok = MainV2.comPort.setParam(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent, names[i],
                        i < list.Count ? list[i].DevID : 0);
                    if (!ok && i < list.Count)
                    {
                        CustomMessageBox.Show(Strings.ErrorSettingParameter, Strings.ERROR);
                    }
                }
                catch (Exception)
                {
                    CustomMessageBox.Show(Strings.ErrorSettingParameter, Strings.ERROR);
                }
            }
            rebootRequired = true;
            keepList = true;
            Activate();
        }

        private void Shift(int index, int by)
        {
            int to = index + by;
            if (to < 0 || to >= list.Count)
            {
                return;
            }
            var item = list[index];
            list.RemoveAt(index);
            list.Insert(to, item);
            WritePriorities();
        }

        private bool CheckReboot()
        {
            if (!MainV2.comPort.BaseStream.IsOpen)
            {
                return true;
            }
            if (rebootRequired)
            {
                if (CustomMessageBox.Show(MissionPlanner.Hairline.HLLang.T("A restart is needed. Restart now?"), "Restart",
                        CustomMessageBox.MessageBoxButtons.YesNo) == CustomMessageBox.DialogResult.Yes)
                {
                    try
                    {
                        MainV2.comPort.doReboot();
                        rebootRequired = false;
                    }
                    catch (Exception)
                    {
                        CustomMessageBox.Show(Strings.ErrorCommunicating, Strings.ERROR);
                    }
                    return true;
                }
            }
            return false;
        }

        private void Unsubscribe()
        {
            try
            {
                if (sub1 >= 0)
                {
                    MainV2.comPort.UnSubscribeToPacketType(sub1);
                }
                if (sub2 >= 0)
                {
                    MainV2.comPort.UnSubscribeToPacketType(sub2);
                }
            }
            catch (Exception)
            {
            }
            sub1 = sub2 = -1;
        }

        private void Running(bool on)
        {
            accept.Enabled = on;
            cancel.Enabled = on;
            accept.Invalidate();
            cancel.Invalidate();
        }

        private void Start()
        {
            if (rebootRequired && !CheckReboot())
            {
                return;
            }
            try
            {
                MainV2.comPort.doCommand(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent,
                    MAVLink.MAV_CMD.DO_START_MAG_CAL, 0, 1, 1, 0, 0, 0, 0);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show("Could not start the compass calibration; check that the autopilot responds.\n" + ex.Message,
                    Strings.ERROR);
                return;
            }
            lock (progress)
            {
                progress.Clear();
            }
            lock (reports)
            {
                reports.Clear();
            }
            foreach (HLProgress bar in bars)
            {
                bar.Show(0, "", HL.Amber);
            }
            Unsubscribe();
            sub1 = MainV2.comPort.SubscribeToPacketType(MAVLink.MAVLINK_MSG_ID.MAG_CAL_PROGRESS, Received,
                MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent);
            sub2 = MainV2.comPort.SubscribeToPacketType(MAVLink.MAVLINK_MSG_ID.MAG_CAL_REPORT, Received,
                MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent);
            Running(true);
            result.Text = "Turn the aircraft about each of its axes; the calibration ends when the lines are full.";
            result.Color = HL.Amber;
            Relayout();
            timer.Start();
        }

        private bool Received(MAVLink.MAVLinkMessage packet)
        {
            if (packet.msgid == (uint) MAVLink.MAVLINK_MSG_ID.MAG_CAL_PROGRESS)
            {
                lock (progress)
                {
                    progress.Add(packet);
                }
            }
            else if (packet.msgid == (uint) MAVLink.MAVLINK_MSG_ID.MAG_CAL_REPORT)
            {
                lock (reports)
                {
                    reports.Add(packet);
                }
            }
            return true;
        }

        private void Finish(MAVLink.MAV_CMD command)
        {
            try
            {
                MainV2.comPort.doCommand(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent, command, 0, 0, 1, 0, 0, 0, 0);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.Message, Strings.ERROR);
            }
            Unsubscribe();
            timer.Stop();
            Running(false);
        }

        /// <summary>Shows what the aircraft has reported since the calibration was started</summary>
        private void Tick()
        {
            int compasses = 0, complete = 0;
            lock (progress)
            {
                var latest = new Dictionary<byte, MAVLink.mavlink_mag_cal_progress_t>();
                foreach (var item in progress)
                {
                    var data = (MAVLink.mavlink_mag_cal_progress_t) item.data;
                    latest[data.compass_id] = data;
                }
                foreach (var item in latest)
                {
                    if (item.Key < bars.Length)
                    {
                        bars[item.Key].Show(item.Value.completion_pct, "%" + item.Value.completion_pct, HL.Amber);
                    }
                    compasses++;
                }
            }
            lock (reports)
            {
                var latest = new Dictionary<byte, MAVLink.mavlink_mag_cal_report_t>();
                foreach (var item in reports)
                {
                    var data = (MAVLink.mavlink_mag_cal_report_t) item.data;
                    if (data.compass_id == 0 && data.ofs_x == 0)
                    {
                        continue;
                    }
                    latest[data.compass_id] = data;
                }
                foreach (var data in latest.Values)
                {
                    bool good = (MAVLink.MAG_CAL_STATUS) data.cal_status == MAVLink.MAG_CAL_STATUS.MAG_CAL_SUCCESS;
                    if (data.compass_id < bars.Length)
                    {
                        bars[data.compass_id].Show(100,
                            "x " + data.ofs_x.ToString("0.0") + "  y " + data.ofs_y.ToString("0.0") + "  z " + data.ofs_z.ToString("0.0") +
                            "  fitness " + data.fitness.ToString("0.0"), good ? HL.Accent : HL.Amber);
                    }
                    if (data.autosaved == 1)
                    {
                        complete++;
                    }
                }
            }
            if (compasses == complete && compasses != 0)
            {
                timer.Stop();
                Unsubscribe();
                Running(false);
                rebootRequired = true;
                result.Text = "Calibration saved. Restart the autopilot.";
                result.Color = HL.Accent;
                Relayout();
            }
        }

        private void LargeVehicle()
        {
            double value = 0;
            if (InputBox.Show("Compass · known heading", "Enter the heading of the aircraft now, in degrees.\nNote: GPS lock is needed. The heading is relative to true north, not magnetic.",
                    ref value) == DialogResult.OK)
            {
                try
                {
                    if (MainV2.comPort.doCommand(MainV2.comPort.MAV.sysid, MainV2.comPort.MAV.compid,
                        MAVLink.MAV_CMD.FIXED_MAG_CAL_YAW, (float) value, 0, 0, 0, 0, 0, 0))
                    {
                        result.Text = "Calibration with a known heading done.";
                        result.Color = HL.Accent;
                        Relayout();
                    }
                    else
                    {
                        CustomMessageBox.Show(Strings.CommandFailed, Strings.ERROR);
                    }
                }
                catch (Exception)
                {
                    CustomMessageBox.Show(Strings.CommandFailed, Strings.ERROR);
                }
            }
        }

        private static HLText Cell(string text, System.Drawing.Color color)
        {
            var cell = new HLText(text, color, HL.Ui(9));
            cell.Below = 0;
            cell.Middle = true;
            return cell;
        }

        protected override void Build(HLStack page)
        {
            Heading("Compass", "Priority order, use and calibration");
            timer.Stop();
            if (!keepList)
            {
                ReadList();
            }
            keepList = false;

            var devices = Plate(page, "Compasses",
                "The order sets the priority: the first compass is used as the primary. A change of order is written at once and needs a restart.");
            var grid = new HLGrid(new float[] {24, -1.4f, -1, 110, 90, -1, 50, 50},
                new[] {"#", "COMPASS", "BUS", "ID", "PLACE", "ORIENTATION", "", ""});
            grid.MinWidth = 760;
            bool missing = false;
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                int index = i;
                missing |= item.Missing;
                var up = new HLButton("↑");
                up.Width = 44;
                up.Enabled = i > 0;
                up.Click += delegate { Shift(index, -1); };
                var down = new HLButton("↓");
                down.Width = 44;
                down.Enabled = i < list.Count - 1;
                down.Click += delegate { Shift(index, 1); };
                grid.AddRow(Cell((i + 1).ToString(), HL.Muted),
                    Cell(item.Missing ? item.DevType + " · not found" : item.DevType, item.Missing ? HL.Amber : HL.Text),
                    Cell(item.BusType + " " + item.Bus + " · " + item.Address, HL.Muted),
                    Cell(item.DevID.ToString(), HL.Muted),
                    Cell(item.Missing ? "—" : (item.External ? "external" : "internal"), HL.Muted),
                    Cell(item.Orient ?? "—", HL.Muted), up, down);
            }
            devices.Controls.Add(grid);
            if (list.Count == 0)
            {
                devices.Controls.Add(new HLText("No compass found."));
            }
            if (missing)
            {
                var row = new HLFlow();
                var remove = new HLButton("Remove missing compasses from the list");
                remove.Click += delegate
                {
                    list = list.Where(a => !a.Missing).ToList();
                    WritePriorities();
                };
                row.Controls.Add(remove);
                devices.Controls.Add(new HLText("The compass layout has changed: a compass with a priority can no longer be found.", HL.Amber, HL.Ui(9)));
                devices.Controls.Add(row);
            }

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);

            var cal = new HLPlate("Calibration");
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = new HLProgress("Compass " + (i + 1));
                cal.Controls.Add(bars[i]);
            }
            result = new HLText(" ");
            cal.Controls.Add(result);
            var buttons = new HLFlow();
            var start = new HLButton("Start");
            start.Solid = true;
            start.Click += delegate { Start(); };
            accept = new HLButton("Accept");
            accept.Enabled = false;
            accept.Click += delegate { Finish(MAVLink.MAV_CMD.DO_ACCEPT_MAG_CAL); };
            cancel = new HLButton("Cancel");
            cancel.Enabled = false;
            cancel.Click += delegate { Finish(MAVLink.MAV_CMD.DO_CANCEL_MAG_CAL); };
            var large = new HLButton("Calibrate with known heading");
            large.Click += delegate { LargeVehicle(); };
            buttons.Controls.Add(start);
            buttons.Controls.Add(accept);
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(large);
            cal.Controls.Add(buttons);
            Choice(cal, "Fitness threshold", null, "COMPASS_CAL_FIT", MetaOptions("COMPASS_CAL_FIT"));
            lower.Add(cal, 1.5f);

            var general = new HLPlate("Use");
            Flag(general, "Use compass 1", Named("COMPASS_USE", "COMPASS1_USE"));
            Flag(general, "Use compass 2", Named("COMPASS_USE2", "COMPASS2_USE"));
            Flag(general, "Use compass 3", Named("COMPASS_USE3", "COMPASS3_USE"));
            FlagValue(general, "Learn offsets in flight", "COMPASS_LEARN", 3);
            var rebootRow = new HLFlow();
            var reboot = new HLButton("Restart the autopilot");
            reboot.Click += delegate
            {
                if (CustomMessageBox.Show(MissionPlanner.Hairline.HLLang.T("Restart the autopilot?"), "Restart",
                        CustomMessageBox.MessageBoxButtons.YesNo) == CustomMessageBox.DialogResult.Yes)
                {
                    try
                    {
                        MainV2.comPort.doReboot(false, true);
                        rebootRequired = false;
                    }
                    catch (Exception)
                    {
                        CustomMessageBox.Show(Strings.ErrorCommunicating, Strings.ERROR);
                    }
                }
            };
            rebootRow.Controls.Add(reboot);
            general.Controls.Add(new HLText(" "));
            general.Controls.Add(rebootRow);
            lower.Add(general, 1);
        }

        public void Deactivate()
        {
            timer.Stop();
            Unsubscribe();
            CheckReboot();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
