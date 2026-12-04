using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// Accelerometer calibration in the hairline look. The aircraft asks for
    /// six positions in turn; each is drawn, and the one it asks for now is
    /// marked. The commands sent are those of the earlier page.
    /// </summary>
    public class ConfigAccelCalibrationHL : HLPage, IDeactivate
    {
        private static readonly string[] Attitudes = {"acc_level", "acc_leftside", "acc_rightside", "acc_nosedown", "acc_noseup", "acc_back"};
        private static readonly string[] Names = {"Level", "On its left side", "On its right side", "Nose down", "Nose up", "On its back"};

        private readonly List<HLPlate> tiles = new List<HLPlate>();
        private readonly List<HLKeyValue> labels = new List<HLKeyValue>();
        private HLButton start;
        private HLText message;
        private bool calibrating;
        private int asked;
        private int sub1 = -1, sub2 = -1;

        private void Mark()
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                int position = i + 1;
                bool now = calibrating && asked == position, done = calibrating && asked > position;
                tiles[i].Border = now ? HL.Amber : (done ? HL.Accent : HL.Line);
                labels[i].Value = now ? "now" : (done ? "done" : "");
                labels[i].ValueColor = now ? HL.Amber : HL.Accent;
                tiles[i].Invalidate(true);
            }
        }

        private void Say(string text, System.Drawing.Color color)
        {
            message.Text = text;
            message.Color = color;
            Relayout();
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

        private void StartOrConfirm()
        {
            if (calibrating)
            {
                try
                {
                    // tells the aircraft it has been put where it asked to be
                    MainV2.comPort.sendPacket(
                        new MAVLink.mavlink_command_long_t {param1 = asked, command = (ushort) MAVLink.MAV_CMD.ACCELCAL_VEHICLE_POS},
                        MainV2.comPort.sysidcurrent, MainV2.comPort.compidcurrent);
                }
                catch (Exception)
                {
                    CustomMessageBox.Show(Strings.CommandFailed, Strings.ERROR);
                }
                return;
            }
            try
            {
                if (MainV2.comPort.doCommand(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent,
                    MAVLink.MAV_CMD.PREFLIGHT_CALIBRATION, 0, 0, 0, 0, 1, 0, 0))
                {
                    calibrating = true;
                    asked = 0;
                    sub1 = MainV2.comPort.SubscribeToPacketType(MAVLink.MAVLINK_MSG_ID.STATUSTEXT, Received,
                        MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent);
                    sub2 = MainV2.comPort.SubscribeToPacketType(MAVLink.MAVLINK_MSG_ID.COMMAND_LONG, Received,
                        MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent);
                    start.Text = "Confirm this position";
                    start.Invalidate();
                    Say("Waiting for the position the aircraft asks for…", HL.Amber);
                    Mark();
                }
                else
                {
                    CustomMessageBox.Show(Strings.CommandFailed, Strings.ERROR);
                }
            }
            catch (Exception)
            {
                calibrating = false;
                CustomMessageBox.Show(Strings.CommandFailed, Strings.ERROR);
            }
        }

        /// <summary>What the aircraft says while it calibrates. Called on the thread which reads the link.</summary>
        private bool Received(MAVLink.MAVLinkMessage packet)
        {
            try
            {
                if (packet.msgid == (uint) MAVLink.MAVLINK_MSG_ID.STATUSTEXT)
                {
                    string text = Encoding.ASCII.GetString(packet.ToStructure<MAVLink.mavlink_statustext_t>().text).TrimEnd('\0');
                    string lower = text.ToLower();
                    bool ended = lower.Contains("calibration successful") || lower.Contains("calibration failed");
                    if (ended || lower.Contains("place vehicle") || lower.Contains("calibration"))
                    {
                        BeginInvoke((MethodInvoker) delegate
                        {
                            if (ended)
                            {
                                bool good = lower.Contains("successful");
                                if (good)
                                {
                                    asked = 7;
                                    Mark();
                                }
                                calibrating = false;
                                Unsubscribe();
                                start.Text = "Start calibration";
                                start.Invalidate();
                                if (!good)
                                {
                                    Mark();
                                }
                                Say(good ? "Calibration successful." : "Calibration failed: " + text, good ? HL.Accent : HL.Amber);
                            }
                            else
                            {
                                Say(text, HL.Amber);
                            }
                        });
                    }
                }
                else if (packet.msgid == (uint) MAVLink.MAVLINK_MSG_ID.COMMAND_LONG)
                {
                    var command = packet.ToStructure<MAVLink.mavlink_command_long_t>();
                    if (command.command == (ushort) MAVLink.MAV_CMD.ACCELCAL_VEHICLE_POS)
                    {
                        int position = (int) command.param1;
                        BeginInvoke((MethodInvoker) delegate
                        {
                            if (position >= 1 && position <= 6)
                            {
                                asked = position;
                                Mark();
                                Say("Put the aircraft in this position and hold it still: " + Names[position - 1] + ". Then confirm.", HL.Amber);
                            }
                        });
                    }
                }
            }
            catch (Exception)
            {
            }
            return true;
        }

        private void Send(float kind, string done)
        {
            try
            {
                if (MainV2.comPort.doCommand(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent,
                    MAVLink.MAV_CMD.PREFLIGHT_CALIBRATION, 0, 0, 0, 0, kind, 0, 0))
                {
                    Say(done, HL.Accent);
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

        protected override void Build(HLStack page)
        {
            Heading("Accelerometer calibration", "Six-position calibration, level and simple calibration");
            Footer(false);
            tiles.Clear();
            labels.Clear();
            calibrating = false;
            asked = 0;

            var six = Plate(page, "Six positions", "Put the aircraft in six positions in turn, hold it still in each and confirm.");
            var row = new HLFlow();
            row.EqualCells = 6;
            for (int i = 0; i < 6; i++)
            {
                var tile = new HLPlate();
                tile.Pad = 12;
                var jet = new HLJet(Attitudes[i]);
                jet.Answers = false;
                jet.Wide = true;
                jet.MaxHeight = 150;
                tile.Controls.Add(jet);
                var label = new HLKeyValue(Names[i], "");
                tile.Controls.Add(label);
                tiles.Add(tile);
                labels.Add(label);
                row.Controls.Add(tile);
            }
            six.Controls.Add(row);
            message = new HLText("");
            six.Controls.Add(new HLText(" "));
            six.Controls.Add(message);
            var actions = new HLFlow();
            start = new HLButton("Start calibration");
            start.Width = 190;
            start.Solid = true;
            start.Click += delegate { StartOrConfirm(); };
            actions.Controls.Add(start);
            six.Controls.Add(actions);

            var lower = new HLColumns();
            lower.EqualHeight = false;
            page.Controls.Add(lower);
            var level = new HLPlate("Level");
            level.Controls.Add(new HLText("Put the aircraft in its level flight attitude. Removes the small tilt of the controller relative to the airframe."));
            var levelButton = new HLButton("Calibrate level");
            levelButton.Click += delegate { Send(2, "Level calibration done."); };
            var levelRow = new HLFlow();
            levelRow.Controls.Add(levelButton);
            level.Controls.Add(levelRow);
            lower.Add(level, 1);
            var simple = new HLPlate("Simple calibration");
            simple.Controls.Add(new HLText("Done in one step with the aircraft level and still. Not as accurate as the six-position calibration."));
            var simpleButton = new HLButton("Do simple calibration");
            simpleButton.Click += delegate { Send(4, "Simple calibration done."); };
            var simpleRow = new HLFlow();
            simpleRow.Controls.Add(simpleButton);
            simple.Controls.Add(simpleRow);
            lower.Add(simple, 1);
        }

        public void Deactivate()
        {
            calibrating = false;
            Unsubscribe();
            try
            {
                MainV2.comPort.giveComport = false;
            }
            catch (Exception)
            {
            }
        }
    }
}
