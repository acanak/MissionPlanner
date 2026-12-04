using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using MissionPlanner.ArduPilot;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// Radio calibration in the hairline look. While calibrating, the least
    /// and the most seen on each channel are kept; when it is finished they
    /// are written with the trim, under the checks the earlier page made.
    /// </summary>
    public class ConfigRadioInputHL : HLPage, IDeactivate
    {
        private const int CHANNELS = 16;
        private readonly Timer timer = new Timer();
        private readonly PropertyInfo[] inputs = new PropertyInfo[CHANNELS];
        private readonly float[] least = new float[CHANNELS];
        private readonly float[] most = new float[CHANNELS];
        private readonly List<HLChannelBar> bars = new List<HLChannelBar>();
        private HLGimbal leftStick, rightStick;
        private HLButton start;
        private HLText state;
        private bool running;
        private int roll = 1, pitch = 2, throttle = 3, yaw = 4;
        private float oldRate = -1;

        public ConfigRadioInputHL()
        {
            for (int i = 0; i < CHANNELS; i++)
            {
                inputs[i] = typeof(CurrentState).GetProperty("ch" + (i + 1) + "in");
            }
            timer.Interval = 100;
            timer.Tick += delegate { Tick(); };
        }

        private float Input(int channel)
        {
            try
            {
                PropertyInfo property = inputs[channel - 1];
                return property == null ? 0 : Convert.ToSingle(property.GetValue(MainV2.comPort.MAV.cs, null));
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private void Reset()
        {
            for (int i = 0; i < CHANNELS; i++)
            {
                least[i] = 3000;
                most[i] = 0;
            }
        }

        private static void Rate(int hz)
        {
            try
            {
                MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.RC_CHANNELS, hz);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Where a channel is between its ends as the aircraft has them, from -1 to 1</summary>
        private float Deflection(int channel)
        {
            float input = Input(channel);
            double min = ParamValue("RC" + channel + "_MIN", 1100), max = ParamValue("RC" + channel + "_MAX", 1900);
            if (input < 800 || max <= min)
            {
                return 0;
            }
            return (float) ((input - (min + max) / 2) / ((max - min) / 2));
        }

        private void Tick()
        {
            try
            {
                foreach (HLChannelBar bar in bars)
                {
                    int i = bar.Number - 1;
                    float input = Input(bar.Number);
                    if (running && input > 800 && input < 2200)
                    {
                        least[i] = Math.Min(least[i], input);
                        most[i] = Math.Max(most[i], input);
                    }
                    bool seen = most[i] > 0;
                    bar.Show((int) input, seen ? (int) least[i] : (int) ParamValue("RC" + bar.Number + "_MIN", 0),
                        seen ? (int) most[i] : (int) ParamValue("RC" + bar.Number + "_MAX", 0));
                }
                if (leftStick != null)
                {
                    // the usual layout: throttle and yaw on the left stick, roll and pitch on the right
                    leftStick.Show(Deflection(yaw), Deflection(throttle));
                    rightStick.Show(Deflection(roll), Deflection(pitch));
                }
            }
            catch (Exception)
            {
            }
        }

        private void StartOrFinish()
        {
            if (!running)
            {
                if (CustomMessageBox.Show(
                        "Make sure the transmitter is on and the receiver is connected.\nMake sure the motor has no power and the propellers are off!",
                        "Radio calibration", MessageBoxButtons.OKCancel) != (int) DialogResult.OK)
                {
                    return;
                }
                Reset();
                oldRate = MainV2.comPort.MAV.cs.raterc;
                MainV2.comPort.MAV.cs.raterc = 10;
                Rate(10);
                running = true;
                start.Text = "Finish calibration";
                start.Invalidate();
                state.Text = "Move every stick and switch to its ends. The amber lines are the smallest and largest values seen.";
                state.Color = HL.Amber;
                Relayout();
                return;
            }

            running = false;
            CustomMessageBox.Show(MissionPlanner.Hairline.HLLang.T("Centre the sticks, pull the throttle all the way down and press OK."), "Radio calibration");
            int written = 0;
            var failed = new List<string>();
            for (int i = 0; i < CHANNELS; i++)
            {
                float trim = Math.Min(Math.Max(Input(i + 1), least[i]), most[i]);
                // the checks the earlier page made: a channel which was not seen to move is left alone
                if (!(least[i] < most[i] && least[i] != 0 && most[i] != 0 && trim <= most[i] && trim >= least[i] && trim != 0))
                {
                    continue;
                }
                string rc = "RC" + (i + 1);
                if (!HasParam(rc + "_MIN"))
                {
                    continue;
                }
                try
                {
                    MainV2.comPort.setParam(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent, rc + "_MIN", least[i], true);
                    MainV2.comPort.setParam(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent, rc + "_MAX", most[i], true);
                    MainV2.comPort.setParam(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent, rc + "_TRIM", trim, true);
                    written++;
                }
                catch (Exception)
                {
                    failed.Add(rc);
                }
            }
            Restore();
            string result = written + " channels had their smallest, largest and centre values written." +
                            (failed.Count > 0 ? " Could not write: " + string.Join(", ", failed.ToArray()) + "." : "");
            Activate();
            state.Text = result;
            state.Color = failed.Count > 0 ? HL.Amber : HL.Accent;
            Relayout();
        }

        private void Restore()
        {
            if (oldRate >= 0)
            {
                MainV2.comPort.MAV.cs.raterc = (int) oldRate;
                Rate((int) oldRate);
                oldRate = -1;
            }
        }

        private void Bind(int kind)
        {
            try
            {
                MainV2.comPort.doCommand(MainV2.comPort.sysidcurrent, (byte) MainV2.comPort.compidcurrent,
                    MAVLink.MAV_CMD.START_RX_PAIR, 0, kind, 0, 0, 0, 0, 0);
                CustomMessageBox.Show(Strings.Put_the_transmitter_in_bind_mode__Receiver_is_waiting);
            }
            catch (Exception)
            {
                CustomMessageBox.Show(Strings.Error_binding);
            }
        }

        protected override void Build(HLStack page)
        {
            Heading("Radio calibration", "Ends and directions of the channels");
            timer.Stop();
            bars.Clear();
            running = false;
            Reset();

            roll = (int) ParamValue("RCMAP_ROLL", 1);
            pitch = (int) ParamValue("RCMAP_PITCH", 2);
            throttle = (int) ParamValue("RCMAP_THROTTLE", 3);
            yaw = (int) ParamValue("RCMAP_YAW", 4);

            var top = new HLColumns();
            top.EqualHeight = false;
            page.Controls.Add(top);
            var channels = new HLPlate("Channels");
            state = new HLText("The ring shows the input now. Once calibration is started the smallest and largest values seen are marked.");
            channels.Controls.Add(state);
            for (int n = 1; n <= CHANNELS; n++)
            {
                if (!HasParam("RC" + n + "_MIN"))
                {
                    continue;
                }
                string name = n == roll ? "Roll" : (n == pitch ? "Pitch" : (n == throttle ? "Throttle" : (n == yaw ? "Yaw" : "Channel " + n)));
                var bar = new HLChannelBar(n, name);
                bars.Add(bar);
                channels.Controls.Add(bar);
            }
            var actions = new HLFlow();
            start = new HLButton("Start calibration");
            start.Width = 190;
            start.Solid = true;
            start.Click += delegate { StartOrFinish(); };
            actions.Controls.Add(start);
            channels.Controls.Add(new HLText(""));
            channels.Controls.Add(actions);
            top.Add(channels, 1.6f);

            var side = new HLStack();
            var sticks = new HLPlate("Sticks");
            var pair = new HLFlow();
            pair.Gap = 24;
            leftStick = new HLGimbal();
            rightStick = new HLGimbal();
            pair.Controls.Add(leftStick);
            pair.Controls.Add(rightStick);
            sticks.Controls.Add(pair);
            sticks.Controls.Add(new HLText("Left stick is throttle and yaw, right stick is roll and pitch."));
            side.Controls.Add(sticks);
            if (MainV2.comPort.MAV.cs.firmware != Firmwares.ArduCopter2)
            {
                var reverse = new HLPlate("Direction");
                Flag(reverse, "Roll reversed", "RC" + roll + "_REVERSED");
                Flag(reverse, "Pitch reversed", "RC" + pitch + "_REVERSED");
                Flag(reverse, "Throttle reversed", "RC" + throttle + "_REVERSED");
                Flag(reverse, "Yaw reversed", "RC" + yaw + "_REVERSED");
                side.Controls.Add(reverse);
            }
            var bind = new HLPlate("Spektrum bind");
            var binds = new HLFlow();
            string[] kinds = {"DSM2", "DSMX", "DSM8"};
            for (int k = 0; k < kinds.Length; k++)
            {
                int kind = k;
                var button = new HLButton(kinds[k]);
                button.Click += delegate { Bind(kind); };
                binds.Controls.Add(button);
            }
            bind.Controls.Add(binds);
            side.Controls.Add(bind);
            top.Add(side, 1);

            Rate(2);
            timer.Start();
        }

        public void Deactivate()
        {
            timer.Stop();
            running = false;
            Restore();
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
