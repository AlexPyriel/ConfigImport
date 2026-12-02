using System;
using System.Collections.Generic;
using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// A sheet that was read and converted without errors and waits to be written into its repository, with what
    /// repository checks need: raw rows, cell addresses, the typed IDs it refers to and the keys it drops.
    /// </summary>
    internal sealed class PreparedSheet : IConfigImportSheet
    {
        private readonly List<IReadOnlyList<string>> _rows;
        private readonly Dictionary<object, int> _keyRows;
        private readonly Dictionary<string, int> _columns;
        private readonly List<object> _removedKeys = new List<object>();

        internal PreparedSheet(
            ConfigImporter importer,
            string label,
            ScriptableObject asset,
            IConfigImportTarget target,
            List<List<string>> rows,
            List<KeyValuePair<object, object>> entries,
            Dictionary<object, int> keyRows,
            List<ConfigIdCell> idCells)
        {
            Importer = importer;
            Label = label;
            Repository = asset;
            Target = target;
            Entries = entries;
            IdCells = idCells;
            _rows = rows.ConvertAll(row => (IReadOnlyList<string>)row);
            _keyRows = keyRows;
            _columns = new Dictionary<string, int>(StringComparer.Ordinal);
            if (rows.Count > 0)
            {
                for (int column = 0; column < rows[0].Count; column++)
                    _columns.TryAdd(HeaderName.Normalize(rows[0][column]), column);
            }

            HashSet<object> newKeys = new HashSet<object>();
            foreach (KeyValuePair<object, object> entry in entries)
                newKeys.Add(entry.Key);

            foreach (object key in target.Keys)
            {
                if (!newKeys.Contains(key))
                    _removedKeys.Add(key);
            }
        }

        internal ConfigImporter Importer { get; }

        internal IConfigImportTarget Target { get; }

        internal List<ConfigIdCell> IdCells { get; }

        /// <inheritdoc />
        public string Label { get; }

        /// <inheritdoc />
        public ScriptableObject Repository { get; }

        /// <inheritdoc />
        public IReadOnlyList<IReadOnlyList<string>> Rows => _rows;

        /// <inheritdoc />
        public IReadOnlyList<KeyValuePair<object, object>> Entries { get; }

        /// <inheritdoc />
        public IReadOnlyCollection<object> RemovedKeys => _removedKeys;

        /// <inheritdoc />
        public string AddressOf(object key, string column)
        {
            if (key == null || !_keyRows.TryGetValue(key, out int row))
                return Label;

            return _columns.TryGetValue(HeaderName.Normalize(column), out int index)
                ? CellAddress.Of(Label, index, row)
                : CellAddress.OfRow(Label, row);
        }
    }
}
