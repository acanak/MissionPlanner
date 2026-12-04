using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Forms;
using MissionPlanner.Hairline;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    /// <summary>
    /// Every parameter of the aircraft in the hairline look: a search, the
    /// groups, and a table in which a value is typed. Changes are kept until
    /// they are written, and only they are written.
    /// </summary>
    public class ConfigParamListHL : HLPage
    {
        private readonly List<HLParamItem> all = new List<HLParamItem>();
        private readonly List<string> prefixes = new List<string>();
        private HLParamTable table;
        private HLList groups;
        private HLSearch search;
        private HLText note;

        private static string Prefix(string name)
        {
            int cut = name.IndexOf('_');
            return cut > 0 ? name.Substring(0, cut) : name;
        }

        private void Describe(HLParamItem item)
        {
            string vehicle = MainV2.comPort.MAV.cs.firmware.ToString();
            item.Units = ParameterMetaDataRepository.GetParameterMetaData(item.Name, ParameterMetaDataConstants.Units, vehicle) ?? "";
            item.Range = (ParameterMetaDataRepository.GetParameterMetaData(item.Name, ParameterMetaDataConstants.Range, vehicle) ?? "")
                .Trim().Replace(" ", " … ");
            string about = ParameterMetaDataRepository.GetParameterMetaData(item.Name, ParameterMetaDataConstants.DisplayName, vehicle);
            // a value with named choices shows the name of the one it has
            foreach (var option in ParameterMetaDataRepository.GetParameterOptionsInt(item.Name, vehicle))
            {
                if (Math.Abs(option.Key - item.Shown) < 0.0001)
                {
                    about = option.Value + "  ·  " + about;
                    break;
                }
            }
            item.About = about ?? "";
        }

        private int Changed()
        {
            int count = 0;
            foreach (HLParamItem item in all)
            {
                if (item.Changed)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>Shows the parameters of the chosen group which match the search</summary>
        private void Filter()
        {
            string query = search.Query.ToUpperInvariant();
            int group = groups.Selected;
            var shown = new List<HLParamItem>();
            foreach (HLParamItem item in all)
            {
                if (group == 1 && !item.Changed)
                {
                    continue;
                }
                if (group >= 2 && Prefix(item.Name) != prefixes[group - 2])
                {
                    continue;
                }
                if (query.Length > 0 && item.Name.IndexOf(query, StringComparison.Ordinal) < 0)
                {
                    continue;
                }
                shown.Add(item);
            }
            table.Show(shown);
            note.Text = shown.Count + " parameters shown · total " + all.Count;
        }

        private void Counts()
        {
            groups.Counts[0] = all.Count.ToString();
            groups.Counts[1] = Changed().ToString();
            groups.Invalidate();
        }

        private void LoadFile()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = ParamFile.FileMask;
                dialog.RestoreDirectory = true;
                if (dialog.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
                Dictionary<string, double> file;
                try
                {
                    file = ParamFile.loadParamFile(dialog.FileName);
                }
                catch (Exception ex)
                {
                    CustomMessageBox.Show("Could not read the file: " + ex.Message, Strings.ERROR);
                    return;
                }
                int differ = 0, unknown = file.Count;
                foreach (HLParamItem item in all)
                {
                    double value;
                    if (!file.TryGetValue(item.Name, out value))
                    {
                        continue;
                    }
                    unknown--;
                    value = Math.Round(value, 6);
                    item.Pending = value;
                    item.Changed = Math.Abs(value - item.Value) > 0.0000005;
                    item.Described = false;
                    if (item.Changed)
                    {
                        differ++;
                    }
                }
                groups.Selected = 1;
                Counts();
                Filter();
                RefreshStatus();
                note.Text = "From file " + differ + " values differ from the aircraft; review before writing." +
                            (unknown > 0 ? " In the file " + unknown + " parameters are not on this aircraft." : "");
            }
        }

        private void SaveFile()
        {
            using (var dialog = new SaveFileDialog())
            {
                dialog.AddExtension = true;
                dialog.DefaultExt = ".param";
                dialog.RestoreDirectory = true;
                dialog.Filter = "Param List|*.param;*.parm";
                if (dialog.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
                var data = new Hashtable();
                foreach (HLParamItem item in all)
                {
                    data[item.Name] = item.Shown;
                }
                try
                {
                    ParamFile.SaveParamFile(dialog.FileName, data);
                    note.Text = all.Count + " parameters saved to the file.";
                }
                catch (Exception ex)
                {
                    CustomMessageBox.Show("Could not write the file: " + ex.Message, Strings.ERROR);
                }
            }
        }

        protected override int ExtraChanged()
        {
            return Changed();
        }

        protected override void WriteExtra(List<string> failed)
        {
            foreach (HLParamItem item in all)
            {
                if (!item.Changed)
                {
                    continue;
                }
                bool ok = false;
                try
                {
                    ok = MainV2.comPort.setParam(item.Name, item.Pending);
                }
                catch (Exception)
                {
                }
                if (ok)
                {
                    item.Value = item.Pending;
                    item.Changed = false;
                    item.Described = false;
                }
                else
                {
                    failed.Add(item.Name);
                }
            }
            if (groups != null)
            {
                Counts();
                Filter();
            }
        }

        protected override void Build(HLStack page)
        {
            Heading("Parameter list", "All parameters");
            all.Clear();
            prefixes.Clear();

            var names = new List<string>();
            foreach (var parameter in MainV2.comPort.MAV.param)
            {
                names.Add(parameter.Name);
            }
            names.Sort(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>();
            foreach (string name in names)
            {
                var item = new HLParamItem();
                item.Name = name;
                item.Value = Math.Round(MainV2.comPort.MAV.param[name].Value, 6);
                all.Add(item);
                string prefix = Prefix(name);
                if (!counts.ContainsKey(prefix))
                {
                    counts[prefix] = 0;
                    prefixes.Add(prefix);
                }
                counts[prefix]++;
            }

            var top = new HLColumns();
            top.EqualHeight = false;
            page.Controls.Add(top);
            search = new HLSearch();
            search.Hint = "Search in parameter names";
            search.Changed += delegate { Filter(); };
            top.Add(search, 2.2f);
            var files = new HLFlow();
            var load = new HLButton("Install from file");
            load.Click += delegate { LoadFile(); };
            var save = new HLButton("Save to file");
            save.Click += delegate { SaveFile(); };
            files.Controls.Add(load);
            files.Controls.Add(save);
            top.Add(files, 1);

            var body = new HLColumns();
            body.EqualHeight = false;
            page.Controls.Add(body);
            groups = new HLList();
            groups.Tall = () => ViewHeight - 150;
            groups.Names.Add("All");
            groups.Counts.Add("");
            groups.Names.Add("Changed");
            groups.Counts.Add("");
            foreach (string prefix in prefixes)
            {
                groups.Names.Add(prefix);
                groups.Counts.Add(counts[prefix].ToString());
            }
            groups.SelectedChanged += delegate { Filter(); };
            body.Add(groups, 1);

            var plate = new HLPlate();
            note = new HLText("", HL.Muted, HL.Mono(7.5f));
            note.MaxWidth = 2000;
            plate.Controls.Add(note);
            table = new HLParamTable();
            table.Tall = () => ViewHeight - 150 - 76;
            table.Describe = Describe;
            table.Edited += delegate
            {
                Counts();
                RefreshStatus();
            };
            plate.Controls.Add(table);
            body.Add(plate, 4.6f);

            Counts();
            Filter();
        }
    }
}
