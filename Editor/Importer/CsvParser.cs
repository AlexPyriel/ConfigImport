using System.Collections.Generic;
using System.Text;

namespace GDF.ConfigImport
{
    /// <summary>
    /// RFC 4180 CSV parser. Supports quoted fields, embedded commas, embedded line breaks (CR/LF/CRLF) and escaped
    /// quotes (<c>""</c>). A quote opens a quoted field only at the start of a cell; elsewhere it is plain text.
    /// Malformed input is an error with its line number, never a silently shifted table.
    /// </summary>
    public static class CsvParser
    {
        /// <summary>
        /// Parses the input into rows. Empty trailing lines are discarded. Rows shorter than the header are padded
        /// with empty strings.
        /// </summary>
        /// <param name="input">CSV payload. <see langword="null"/> or empty produces an empty table.</param>
        /// <param name="rows">Parsed table, header first, on success; <see langword="null"/> on failure.</param>
        /// <param name="error">An unclosed quote or a row wider than the header, with the line number; <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the input is well formed.</returns>
        public static bool TryParse(string input, out List<List<string>> rows, out string error)
        {
            rows = new List<List<string>>();
            error = null;
            if (string.IsNullOrEmpty(input))
                return true;

            List<int> rowLines = new List<int>();
            List<string> current = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool inQuotes = false;
            bool cellStarted = false;
            int line = 1;
            int rowLine = 1;
            int quoteLine = 0;
            int i = 0;

            while (i < input.Length)
            {
                char c = input[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < input.Length && input[i + 1] == '"')
                        {
                            cell.Append('"');
                            i += 2;
                            continue;
                        }

                        inQuotes = false;
                        i++;
                        continue;
                    }

                    if (c == '\n' || (c == '\r' && !(i + 1 < input.Length && input[i + 1] == '\n')))
                        line++;

                    cell.Append(c);
                    i++;
                    continue;
                }

                if (c == '"' && !cellStarted)
                {
                    inQuotes = true;
                    cellStarted = true;
                    quoteLine = line;
                    i++;
                    continue;
                }

                if (c == ',')
                {
                    current.Add(cell.ToString());
                    cell.Clear();
                    cellStarted = false;
                    i++;
                    continue;
                }

                if (c == '\r' || c == '\n')
                {
                    current.Add(cell.ToString());
                    cell.Clear();
                    cellStarted = false;
                    rows.Add(current);
                    rowLines.Add(rowLine);
                    current = new List<string>();
                    i += c == '\r' && i + 1 < input.Length && input[i + 1] == '\n' ? 2 : 1;
                    line++;
                    rowLine = line;
                    continue;
                }

                cell.Append(c);
                cellStarted = true;
                i++;
            }

            if (inQuotes)
            {
                rows = null;
                error = $"Unclosed quote starting on line {quoteLine}.";
                return false;
            }

            if (cell.Length > 0 || current.Count > 0)
            {
                current.Add(cell.ToString());
                rows.Add(current);
                rowLines.Add(rowLine);
            }

            while (rows.Count > 0 && rows[rows.Count - 1].Count == 1 && rows[rows.Count - 1][0].Length == 0)
            {
                rows.RemoveAt(rows.Count - 1);
                rowLines.RemoveAt(rowLines.Count - 1);
            }

            if (rows.Count == 0)
                return true;

            int width = rows[0].Count;
            for (int r = 1; r < rows.Count; r++)
            {
                List<string> row = rows[r];
                if (row.Count > width)
                {
                    error = $"Line {rowLines[r]} has {row.Count} cells, the header has {width}.";
                    rows = null;
                    return false;
                }

                while (row.Count < width)
                    row.Add(string.Empty);
            }

            return true;
        }
    }
}
