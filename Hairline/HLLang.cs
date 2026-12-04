using System;
using System.Collections.Generic;
using System.Threading;

namespace MissionPlanner.Hairline
{
    /// <summary>
    /// The language of the hairline screens. Their texts are written in
    /// English; a table for a language gives its words for them, and the
    /// language the planner is set to chooses the table. A text with no entry
    /// is shown as it is written. To add a language, add a table and name it
    /// in Tables below.
    /// </summary>
    public static class HLLang
    {
        private class Table
        {
            public Dictionary<string, string> Words;
            public List<KeyValuePair<string, string>> Parts;
            public readonly Dictionary<string, string> Made = new Dictionary<string, string>();
        }

        // by the two-letter name of the language
        private static readonly Dictionary<string, Table> Tables = new Dictionary<string, Table>
        {
            {"tr", Load(HLLangTr.Words)},
        };

        private static Table Load(Dictionary<string, string> words)
        {
            var table = new Table();
            table.Words = words;
            table.Parts = new List<KeyValuePair<string, string>>();
            foreach (var pair in words)
            {
                string key = pair.Key;
                // a piece which is joined to a number or a name when it is shown, or a sentence joined to another
                if ((key.Length > 3 && (key != key.Trim() || key.StartsWith(". ") || key.StartsWith(": "))) || key.Length >= 20)
                {
                    table.Parts.Add(pair);
                }
            }
            table.Parts.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            {
                return b.Key.Length.CompareTo(a.Key.Length);
            });
            return table;
        }

        private static Table Now()
        {
            try
            {
                Table table;
                return Tables.TryGetValue(Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName, out table) ? table : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>True when the planner is set to Turkish, whose capitals differ</summary>
        public static bool Turkish
        {
            get
            {
                try
                {
                    return Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName == "tr";
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>A text in the language of the planner</summary>
        public static string T(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            Table table = Now();
            if (table == null)
            {
                return text;
            }
            string found;
            if (table.Words.TryGetValue(text, out found))
            {
                return found;
            }
            if (table.Made.TryGetValue(text, out found))
            {
                return found;
            }
            // a text put together from pieces: the pieces which are known are put in
            found = text;
            foreach (var part in table.Parts)
            {
                if (found.IndexOf(part.Key, StringComparison.Ordinal) >= 0)
                {
                    found = found.Replace(part.Key, part.Value);
                }
            }
            if (table.Made.Count > 4000)
            {
                table.Made.Clear();
            }
            table.Made[text] = found;
            return found;
        }
    }
}
