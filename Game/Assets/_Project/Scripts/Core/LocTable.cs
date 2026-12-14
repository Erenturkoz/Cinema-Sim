using System.Collections.Generic;
using System.Text;

namespace Cinema.Core
{
    /// <summary>Translation table parsed from CSV: a header "key,tr,en" and one row per key.</summary>
    public class LocTable
    {
        private readonly List<string> languages = new List<string>();
        private readonly Dictionary<string, string[]> rows = new Dictionary<string, string[]>();
        private readonly List<string> keys = new List<string>();

        public IReadOnlyList<string> Languages => languages;
        public IReadOnlyCollection<string> Keys => keys;

        public bool Has(string key) => key != null && rows.ContainsKey(key);

        /// <summary>The text for the key in the language, or "#key" when the key, the language or the text is missing.</summary>
        public string Get(string key, string lang)
        {
            if (key != null && rows.TryGetValue(key, out string[] cells))
            {
                int column = languages.IndexOf(lang);
                if (column >= 0 && column < cells.Length && cells[column].Length > 0) return cells[column];
            }
            return "#" + key;
        }

        public static LocTable Parse(string csv)
        {
            var table = new LocTable();
            List<List<string>> records = Split(csv ?? "");
            bool header = true;
            foreach (List<string> record in records)
            {
                if (header)
                {
                    for (int i = 1; i < record.Count; i++) table.languages.Add(record[i].Trim());
                    header = false;
                    continue;
                }
                string key = record[0].Trim();
                if (key.Length == 0) continue;
                var cells = new string[table.languages.Count];
                for (int i = 0; i < cells.Length; i++) cells[i] = i + 1 < record.Count ? record[i + 1] : "";
                if (!table.rows.ContainsKey(key)) table.keys.Add(key);
                table.rows[key] = cells;
            }
            return table;
        }

        // Splits into records of cells. Quoted cells may hold commas, line breaks and doubled quotes.
        private static List<List<string>> Split(string text)
        {
            var records = new List<List<string>>();
            var record = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;
            int start = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0;
            for (int i = start; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                        else quoted = false;
                    }
                    else cell.Append(c);
                    continue;
                }
                if (c == '"') quoted = true;
                else if (c == ',') { record.Add(cell.ToString()); cell.Clear(); }
                else if (c == '\r') { }
                else if (c == '\n') EndRecord(records, record, cell);
                else cell.Append(c);
            }
            EndRecord(records, record, cell);
            return records;
        }

        private static void EndRecord(List<List<string>> records, List<string> record, StringBuilder cell)
        {
            record.Add(cell.ToString());
            cell.Clear();
            bool blank = true;
            foreach (string value in record) if (value.Trim().Length > 0) blank = false;
            if (!blank) records.Add(new List<string>(record));
            record.Clear();
        }
    }
}
