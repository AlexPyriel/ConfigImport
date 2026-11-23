using System.Collections.Generic;
using UnityEngine;

namespace GDF.ConfigImport.Tests
{
    /// <summary>In-memory data source: each sheet name maps to CSV text. Unknown sheets fail like a missing tab.</summary>
    internal sealed class FakeDataSource : ScriptableObject, IDataSource
    {
        private readonly Dictionary<string, string> _sheets = new();

        internal void Set(string sheetName, string csv) => _sheets[sheetName] = csv;

        public string Describe() => "FakeDataSource";

        public string GetBrowseUrl() => null;

        /// <summary>Last cell form requested, so tests can check what an importer asks for.</summary>
        internal ECellValues LastRequested { get; private set; }

        public bool TryFetch(string sheetName, ECellValues values, out List<List<string>> rows, out string error)
        {
            LastRequested = values;
            if (_sheets.TryGetValue(sheetName ?? string.Empty, out string csv))
                return CsvParser.TryParse(csv, out rows, out error);

            rows = null;
            error = $"Unknown sheet '{sheetName}'.";
            return false;
        }
    }
}
