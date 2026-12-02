namespace GDF.ConfigImport
{
    /// <summary>Spreadsheet-style cell addresses for error messages, for example <c>Items / items!C12</c>.</summary>
    public static class CellAddress
    {
        /// <summary>Builds the address of a cell.</summary>
        /// <param name="label">Importer and tab, for example <c>Items / items</c>.</param>
        /// <param name="column">Zero-based column index.</param>
        /// <param name="row">Zero-based row index; the header is row 0.</param>
        /// <returns>The address with a column letter and a one-based row number.</returns>
        public static string Of(string label, int column, int row)
        {
            return $"{label}!{ColumnLetters(column)}{row + 1}";
        }

        /// <summary>Builds the address of a whole row.</summary>
        /// <param name="label">Importer and tab.</param>
        /// <param name="row">Zero-based row index.</param>
        /// <returns>The address with a one-based row number.</returns>
        public static string OfRow(string label, int row)
        {
            return $"{label}!{row + 1}";
        }

        private static string ColumnLetters(int column)
        {
            string letters = string.Empty;
            for (int n = column + 1; n > 0; n = (n - 1) / 26)
                letters = (char)('A' + (n - 1) % 26) + letters;

            return letters;
        }
    }
}
