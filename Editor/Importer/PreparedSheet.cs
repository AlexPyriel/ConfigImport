using System;
using System.Collections.Generic;
using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// A sheet that was read and converted without errors and waits to be written into its asset, with what checks
    /// need: raw rows, cell addresses, the typed IDs it refers to and, for a repository, the keys it drops. The asset is
    /// a repository (<see cref="Target"/>) or a table or settings (<see cref="RowsTarget"/>).
    /// </summary>
    internal sealed class PreparedSheet : IConfigImportSheet
    {
        private readonly List<IReadOnlyList<string>> _rows;
        private readonly Dictionary<object, int> _keyRows;
        private readonly List<int> _entryRows;
        private readonly Dictionary<string, int> _columns;
        private readonly List<object> _removedKeys = new List<object>();

        internal PreparedSheet(
            ConfigImporter importer,
            string label,
            ScriptableObject asset,
            IConfigImportTarget target,
            IConfigRowsImportTarget rowsTarget,
            List<List<string>> rows,
            List<KeyValuePair<object, object>> entries,
            List<int> entryRows,
            Dictionary<object, int> keyRows,
            int keyColumn,
            List<ConfigIdCell> idCells)
        {
            Importer = importer;
            Label = label;
            Asset = asset;
            Target = target;
            RowsTarget = rowsTarget;
            Entries = entries;
            IdCells = idCells;
            KeyColumn = keyColumn;
            _rows = rows.ConvertAll(row => (IReadOnlyList<string>)row);
            _keyRows = keyRows;
            _entryRows = entryRows;
            _columns = new Dictionary<string, int>(StringComparer.Ordinal);
            if (rows.Count > 0)
            {
                for (int column = 0; column < rows[0].Count; column++)
                    _columns.TryAdd(HeaderName.Normalize(rows[0][column]), column);
            }

            if (target == null)
                return;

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

        /// <summary>Repository bridge; <see langword="null"/> for a table or settings.</summary>
        internal IConfigImportTarget Target { get; }

        /// <summary>Table or settings bridge; <see langword="null"/> for a repository.</summary>
        internal IConfigRowsImportTarget RowsTarget { get; }

        /// <summary><see langword="true"/> for a repository, whose rows have keys.</summary>
        internal bool IsKeyed => Target != null;

        /// <summary><see langword="true"/> for a repository keyed by a typed ID.</summary>
        internal bool IsIdKeyed => Target != null && ConfigIdFactory.IsIdType(Target.KeyType);

        /// <summary>Type of the configs or rows the sheet writes.</summary>
        internal Type ConfigType => Target != null ? Target.ConfigType : RowsTarget.RowType;

        /// <summary>Column index of the key; -1 for a table or settings.</summary>
        internal int KeyColumn { get; }

        internal List<ConfigIdCell> IdCells { get; }

        public string Label { get; }

        public ScriptableObject Asset { get; }

        public IReadOnlyList<IReadOnlyList<string>> Rows => _rows;

        public IReadOnlyList<KeyValuePair<object, object>> Entries { get; }

        public IReadOnlyCollection<object> RemovedKeys => _removedKeys;

        public string AddressOf(object key, string column)
        {
            if (key == null || !_keyRows.TryGetValue(key, out int row))
                return Label;

            return AddressIn(row, column);
        }

        public string AddressOf(int entry, string column)
        {
            if (entry < 0 || entry >= _entryRows.Count)
                return Label;

            return AddressIn(_entryRows[entry], column);
        }

        /// <summary>Address of the key cell of a key's row.</summary>
        internal string KeyAddress(object key)
        {
            return _keyRows.TryGetValue(key, out int row) ? CellAddress.Of(Label, KeyColumn, row) : Label;
        }

        /// <summary>Values of the entries in sheet order: configs or rows.</summary>
        internal List<object> Values()
        {
            List<object> values = new List<object>(Entries.Count);
            foreach (KeyValuePair<object, object> entry in Entries)
                values.Add(entry.Value);

            return values;
        }

        private string AddressIn(int row, string column)
        {
            return _columns.TryGetValue(HeaderName.Normalize(column), out int index)
                ? CellAddress.Of(Label, index, row)
                : CellAddress.OfRow(Label, row);
        }
    }
}
