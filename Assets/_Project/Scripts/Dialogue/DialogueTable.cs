using System.Collections.Generic;

namespace CleanWaters.Dialogue
{
    /// <summary>
    /// All dialogue lines, looked up by ID. Built from the CSV text.
    /// Plain C# (no Unity), so it can be tested on its own.
    /// Expected header: id, speaker, it, en (any order, extra columns like "notes" are ignored).
    /// </summary>
    public class DialogueTable
    {
        readonly Dictionary<string, DialogueLine> lines = new Dictionary<string, DialogueLine>();
        readonly List<string> problems = new List<string>();

        public int Count => lines.Count;

        /// <summary>Things wrong with the CSV (missing columns, duplicate IDs…). Empty = all good.</summary>
        public IReadOnlyList<string> Problems => problems;

        public IEnumerable<string> Ids => lines.Keys;

        public static DialogueTable FromCsv(string csvText)
        {
            var table = new DialogueTable();
            var rows = CsvParser.Parse(csvText);
            if (rows.Count == 0)
            {
                table.problems.Add("CSV is empty.");
                return table;
            }

            string[] header = rows[0];
            int idCol = Find(header, "id"), speakerCol = Find(header, "speaker"), itCol = Find(header, "it"), enCol = Find(header, "en");
            if (idCol < 0 || itCol < 0 || enCol < 0)
            {
                table.problems.Add("CSV header must contain the columns: id, speaker, it, en.");
                return table;
            }

            for (int r = 1; r < rows.Count; r++)
            {
                string[] row = rows[r];
                string id = Cell(row, idCol).Trim();
                if (id.Length == 0 || id.StartsWith("#")) continue; // empty id or comment row

                if (table.lines.ContainsKey(id))
                {
                    table.problems.Add($"Row {r + 1}: duplicate id '{id}' (the first one is used).");
                    continue;
                }

                table.lines.Add(id, new DialogueLine(id, Cell(row, speakerCol).Trim(), Cell(row, itCol).Trim(), Cell(row, enCol).Trim()));
            }
            return table;
        }

        public bool TryGet(string id, out DialogueLine line)
        {
            if (id != null && lines.TryGetValue(id, out line)) return true;
            line = default;
            return false;
        }

        static int Find(string[] header, string name)
        {
            for (int i = 0; i < header.Length; i++)
                if (string.Equals(header[i].Trim(), name, System.StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        static string Cell(string[] row, int col) => col >= 0 && col < row.Length ? row[col] : string.Empty;
    }
}
