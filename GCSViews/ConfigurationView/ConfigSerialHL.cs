using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MissionPlanner.ArduPilot.Mavlink;
using MissionPlanner.Controls;
using MissionPlanner.Hairline;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// The serial ports in the hairline look: speed and protocol of each port
    /// in a table, and the option bits of one port at a time under it.
    /// </summary>
    public class ConfigSerialHL : HLPage
    {
        private static Dictionary<int, string> uartNames;
        private readonly Dictionary<int, HLText> portCells = new Dictionary<int, HLText>();
        private readonly Dictionary<int, HLStack> optionSets = new Dictionary<int, HLStack>();
        private readonly Dictionary<int, HLButton> optionTabs = new Dictionary<int, HLButton>();
        private readonly List<int> ports = new List<int>();
        private HLText warning;

        private static string PortText(int port)
        {
            string name = "SERIAL" + port;
            if (uartNames != null && uartNames.ContainsKey(port))
            {
                name += "  " + uartNames[port];
            }
            double flow = ParamValue("BRD_SER" + port + "_RTSCTS", 0);
            if (flow == 1)
            {
                name += "  RTS/CTS";
            }
            else if (flow == 2)
            {
                name += "  RTS/CTS oto";
            }
            return name;
        }

        /// <summary>The names the board gives its ports, read from the aircraft without holding up the page</summary>
        private void FetchNames()
        {
            if (uartNames != null)
            {
                return;
            }
            uartNames = new Dictionary<int, string>();
            Task.Run(() =>
            {
                try
                {
                    var ftp = new MAVFtp(MainV2.comPort, MainV2.comPort.MAV.sysid, MainV2.comPort.MAV.compid);
                    var cancel = new CancellationTokenSource();
                    MemoryStream file = ftp.GetFile("@SYS/uarts.txt", cancel, false);
                    if (file == null || file.Length == 0)
                    {
                        return;
                    }
                    var found = new Dictionary<int, string>();
                    using (var reader = new StreamReader(file))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            string[] parts = line.Split(' ');
                            int number;
                            if (parts.Length >= 2 && parts[0].Length >= 7 && parts[0].StartsWith("SERIAL") &&
                                int.TryParse(parts[0].Substring(6), out number) && number > 0 && !found.ContainsKey(number))
                            {
                                found.Add(number, parts[1]);
                            }
                        }
                    }
                    if (IsDisposed || !IsHandleCreated)
                    {
                        uartNames = found;
                        return;
                    }
                    BeginInvoke((MethodInvoker) delegate
                    {
                        uartNames = found;
                        foreach (var cell in portCells)
                        {
                            cell.Value.Text = PortText(cell.Key);
                        }
                    });
                }
                catch (Exception)
                {
                }
            });
        }

        private void ShowOptions(int port)
        {
            foreach (int each in ports)
            {
                if (optionSets.ContainsKey(each))
                {
                    optionSets[each].Visible = each == port;
                    optionTabs[each].Selected = each == port;
                }
            }
            Relayout();
        }

        protected override void ValuesChanged()
        {
            if (warning == null)
            {
                return;
            }
            // the aircraft has room for four MAVLink ports beside USB
            int mavlink = 0;
            foreach (int port in ports)
            {
                double protocol = Current("SERIAL" + port + "_PROTOCOL", -1);
                if (protocol == 1 || protocol == 2)
                {
                    mavlink++;
                }
            }
            string text = mavlink > 4
                ? mavlink + " port MAVLink'e ayarlı. USB dışında en çok dört MAVLink portu çalışır."
                : "";
            if (warning.Text != text)
            {
                warning.Text = text;
                Relayout();
            }
        }

        protected override void Build(HLStack page)
        {
            Heading("Seri portlar", "Her portun hızı, protokolü ve seçenekleri");
            portCells.Clear();
            optionSets.Clear();
            optionTabs.Clear();
            ports.Clear();
            warning = null;

            for (int port = 1; port <= 9; port++)
            {
                if (HasParam("SERIAL" + port + "_BAUD"))
                {
                    ports.Add(port);
                }
            }
            if (ports.Count == 0)
            {
                Footer(false);
                var none = Plate(page, "Seri portlar", null);
                none.Controls.Add(new HLText("Uçakta seri port parametresi bulunamadı."));
                return;
            }
            Footer(true);

            var plate = Plate(page, "Portlar", "Değişiklikler kart yeniden başlatıldıktan sonra geçerli olur.");
            var grid = new HLGrid(new float[] {-1.2f, -1, -1.4f}, new[] {"PORT", "HIZ", "PROTOKOL"});
            foreach (int port in ports)
            {
                string name = "SERIAL" + port + "_";
                var cell = new HLText(PortText(port), HL.Text, HL.Mono(8.5f));
                cell.Below = 0;
                cell.Middle = true;
                cell.MaxWidth = 600;
                portCells[port] = cell;
                Option[] speeds = MetaOptions(name + "BAUD");
                Option[] protocols = MetaOptions(name + "PROTOCOL");
                grid.AddRow(cell,
                    speeds.Length > 0 ? (Control) ChoiceCell(name + "BAUD", speeds) : NumberCell(name + "BAUD", 0, 2000000, 1),
                    protocols.Length > 0
                        ? (Control) ChoiceCell(name + "PROTOCOL", protocols)
                        : NumberCell(name + "PROTOCOL", -1, 100, 1));
            }
            plate.Controls.Add(grid);
            warning = new HLText("");
            warning.Color = HL.Amber;
            plate.Controls.Add(warning);

            var options = Plate(page, "Seçenekler", "Bir portun seçenek bitleri. Port seçin; her portun değişikliği birlikte yazılır.");
            var tabs = new HLFlow();
            options.Controls.Add(tabs);
            int first = -1;
            foreach (int port in ports)
            {
                string param = "SERIAL" + port + "_OPTIONS";
                if (!HasParam(param))
                {
                    continue;
                }
                var names = new List<string>();
                try
                {
                    foreach (var bit in ParameterMetaDataRepository.GetParameterBitMaskInt(param,
                        MainV2.comPort.MAV.cs.firmware.ToString()))
                    {
                        while (names.Count < bit.Key)
                        {
                            names.Add("(ayrılmış)");
                        }
                        if (bit.Key == names.Count)
                        {
                            names.Add(bit.Value);
                        }
                    }
                }
                catch (Exception)
                {
                }
                if (names.Count == 0)
                {
                    continue;
                }
                int chosen = port;
                var tab = new HLButton("SERIAL" + port);
                tab.Click += delegate { ShowOptions(chosen); };
                tabs.Controls.Add(tab);
                optionTabs[port] = tab;
                var set = new HLStack();
                set.Gap = 0;
                Bits(set, param, names.ToArray());
                options.Controls.Add(set);
                optionSets[port] = set;
                if (first < 0)
                {
                    first = port;
                }
            }
            if (first < 0)
            {
                options.Controls.Add(new HLText("Bu yazılım port seçeneklerinin adlarını vermiyor."));
            }
            else
            {
                foreach (int port in ports)
                {
                    if (optionSets.ContainsKey(port))
                    {
                        optionSets[port].Visible = port == first;
                        optionTabs[port].Selected = port == first;
                    }
                }
            }
            FetchNames();
        }
    }
}
