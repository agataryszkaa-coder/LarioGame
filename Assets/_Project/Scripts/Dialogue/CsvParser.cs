using System.Collections.Generic;
using System.Text;

namespace CleanWaters.Dialogue
{
    /// <summary>
    /// Reads CSV text (as saved by Google Sheets, Excel or LibreOffice).
    /// Supports quoted fields with commas, double quotes ("") and line breaks inside.
    /// Plain C#, no Unity parts, so it is easy to test.
    /// </summary>
    public static class CsvParser
    {
        public static List<string[]> Parse(string text)
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(text)) return rows;

            var row = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;
            int i = 0;

            // Skip a UTF-8 byte order mark if the spreadsheet added one.
            if (text[0] == '﻿') i = 1;

            for (; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else field.Append(c);
                    continue;
                }

                switch (c)
                {
                    case '"': inQuotes = true; break;
                    case ',': row.Add(field.ToString()); field.Clear(); break;
                    case '\r': break; // handled by '\n'
                    case '\n': EndRow(rows, row, field); break;
                    default: field.Append(c); break;
                }
            }
            EndRow(rows, row, field);
            return rows;
        }

        static void EndRow(List<string[]> rows, List<string> row, StringBuilder field)
        {
            row.Add(field.ToString());
            field.Clear();
            // Ignore completely empty lines.
            bool empty = true;
            foreach (var f in row)
                if (!string.IsNullOrWhiteSpace(f)) { empty = false; break; }
            if (!empty) rows.Add(row.ToArray());
            row.Clear();
        }
    }
}
