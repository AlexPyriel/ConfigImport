using System;
using System.Collections.Generic;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Data source backed by CSV <see cref="TextAsset"/>s stored in the project, one file per sheet name. Useful
    /// for CSV files baked into the repository, for tests, and as a fallback when a Google Sheet is unavailable.
    /// An unknown sheet name is an error.
    /// </summary>
    [CreateAssetMenu(menuName = "GDF/Config Import/Data Source/Local CSV", fileName = "LocalCsvDataSource", order = 0)]
    public sealed class LocalCsvDataSource : ScriptableObject, IDataSource
    {
        [SerializeField]
        [Tooltip("CSV file per sheet name. Importer entries refer to these names.")]
        private List<SheetFile> _sheets = new List<SheetFile>();

        /// <inheritdoc />
        public string Describe() => $"LocalCsvDataSource({name}, {_sheets.Count} sheets)";

        /// <inheritdoc />
        public string GetBrowseUrl() => null;

        /// <inheritdoc />
        public bool TryFetch(string sheetName, ECellValues values, out List<List<string>> rows, out string error)
        {
            rows = null;
            string wanted = sheetName?.Trim() ?? string.Empty;
            foreach (SheetFile sheet in _sheets)
            {
                if (!string.Equals(sheet.SheetName?.Trim(), wanted, StringComparison.Ordinal))
                    continue;

                if (sheet.Csv == null)
                {
                    error = $"Sheet '{wanted}' has no CSV file assigned.";
                    return false;
                }

                return CsvParser.TryParse(sheet.Csv.text, out rows, out error);
            }

            error = $"Sheet '{wanted}' is not listed on {name}.";
            return false;
        }

        /// <summary>One sheet name and the CSV file that holds it.</summary>
        [Serializable]
        public struct SheetFile
        {
            /// <summary>Sheet name used by importer entries.</summary>
            [Tooltip("Sheet name used by importer entries.")]
            public string SheetName;

            /// <summary>CSV file with the sheet, UTF-8.</summary>
            [Tooltip("CSV file with the sheet, UTF-8.")]
            public TextAsset Csv;
        }
    }
}
