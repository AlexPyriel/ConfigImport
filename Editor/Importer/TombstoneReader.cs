using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Reads the <c>_tombstones</c> tab of an importer: <c>old_id | catalog | kind | target</c>, where <c>catalog</c>
    /// is the name of the ID type and <c>kind</c> is <c>alias</c> (renamed) or <c>removed</c>. Other columns are left
    /// to repository checks. Rename chains collapse to their final ID; a chain that ends in a removal becomes that
    /// removal. Every problem is an error with its cell address.
    /// </summary>
    internal sealed class TombstoneReader
    {
        private const string OLD_ID = "old_id";
        private const string CATALOG = "catalog";
        private const string KIND = "kind";
        private const string TARGET = "target";
        private const string ALIAS = "alias";
        private const string REMOVED = "removed";

        private readonly List<string> _errors;
        private readonly IdCatalog _catalog;
        private readonly IReadOnlyCollection<Type> _idTypes;
        private readonly Regex _idFormat;

        internal TombstoneReader(List<string> errors, IdCatalog catalog, IReadOnlyCollection<Type> idTypes, Regex idFormat)
        {
            _errors = errors;
            _catalog = catalog;
            _idTypes = idTypes;
            _idFormat = idFormat;
        }

        internal List<TombstoneEntry> Read(ConfigImporter importer, string label, List<List<string>> rows)
        {
            List<TombstoneEntry> entries = new List<TombstoneEntry>();
            if (rows == null || rows.Count == 0)
            {
                _errors.Add($"{label}: the tombstones tab is empty, there is no header row.");
                return entries;
            }

            Dictionary<string, int> columns = MapHeader(label, rows[0]);
            if (columns == null)
                return entries;

            Dictionary<(Type, string), TombstoneEntry> byOldId = new Dictionary<(Type, string), TombstoneEntry>();
            Dictionary<(Type, string), int> firstRows = new Dictionary<(Type, string), int>();
            for (int r = 1; r < rows.Count; r++)
            {
                List<string> row = rows[r];
                if (row.TrueForAll(string.IsNullOrWhiteSpace) || (row.Count > 0 && HeaderName.IsSkipped(row[0])))
                    continue;

                TombstoneEntry entry = ReadRow(importer, label, r, row, columns);
                if (entry == null)
                    continue;

                if (firstRows.TryGetValue((entry.IdType, entry.OldId), out int first))
                {
                    _errors.Add($"{CellAddress.Of(label, columns[OLD_ID], r)}: '{entry.OldId}' is already listed at {CellAddress.Of(label, columns[OLD_ID], first)}.");
                    continue;
                }

                firstRows.Add((entry.IdType, entry.OldId), r);
                byOldId.Add((entry.IdType, entry.OldId), entry);
                entries.Add(entry);
            }

            List<TombstoneEntry> collapsed = new List<TombstoneEntry>();
            foreach (TombstoneEntry entry in entries)
            {
                if (entry.IsRemoved || TryCollapse(entry, byOldId))
                    collapsed.Add(entry);
            }

            return collapsed;
        }

        private Dictionary<string, int> MapHeader(string label, List<string> header)
        {
            int errorsBefore = _errors.Count;
            Dictionary<string, int> columns = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> all = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int column = 0; column < header.Count; column++)
            {
                string name = (header[column] ?? string.Empty).Trim();
                if (name.Length == 0 || HeaderName.IsSkipped(name))
                    continue;

                string normalized = HeaderName.Normalize(name);
                if (!all.TryAdd(normalized, column))
                {
                    _errors.Add($"{CellAddress.Of(label, column, 0)}: column '{name}' repeats column {CellAddress.Of(label, all[normalized], 0)}.");
                    continue;
                }

                foreach (string known in new[] { OLD_ID, CATALOG, KIND, TARGET })
                {
                    if (HeaderName.Normalize(known) == normalized)
                        columns[known] = column;
                }
            }

            foreach (string known in new[] { OLD_ID, CATALOG, KIND, TARGET })
            {
                if (!columns.ContainsKey(known))
                    _errors.Add($"{CellAddress.OfRow(label, 0)}: no column '{known}'.");
            }

            if (_errors.Count != errorsBefore)
                return null;

            foreach (KeyValuePair<string, int> pair in all)
                columns.TryAdd(pair.Key, pair.Value);

            return columns;
        }

        private TombstoneEntry ReadRow(ConfigImporter importer, string label, int r, List<string> row, Dictionary<string, int> columns)
        {
            string Cell(string column) => columns[column] < row.Count ? (row[columns[column]] ?? string.Empty).Trim() : string.Empty;
            string At(string column) => CellAddress.Of(label, columns[column], r);

            int errorsBefore = _errors.Count;
            string oldId = Cell(OLD_ID);
            if (!_idFormat.IsMatch(oldId))
                _errors.Add($"{At(OLD_ID)}: '{oldId}' is not a valid ID (format {_idFormat}).");

            string catalogName = Cell(CATALOG);
            Type idType = _idTypes.FirstOrDefault(type => string.Equals(type.Name, catalogName, StringComparison.Ordinal));
            if (idType == null)
            {
                string known = _idTypes.Count == 0 ? "this importer fills no repository with typed ID keys" : "expected one of: " + string.Join(", ", _idTypes.Select(type => type.Name));
                _errors.Add($"{At(CATALOG)}: unknown catalog '{catalogName}' ({known}).");
            }
            else if (_catalog.Contains(idType, oldId))
            {
                _errors.Add($"{At(OLD_ID)}: '{oldId}' is retired but still exists in the {idType.Name} catalog.");
            }

            string kind = Cell(KIND);
            bool removed = string.Equals(kind, REMOVED, StringComparison.OrdinalIgnoreCase);
            if (!removed && !string.Equals(kind, ALIAS, StringComparison.OrdinalIgnoreCase))
                _errors.Add($"{At(KIND)}: kind must be '{ALIAS}' or '{REMOVED}', not '{kind}'.");
            else if (!removed && Cell(TARGET).Length == 0)
                _errors.Add($"{At(TARGET)}: an alias needs a target ID.");

            if (_errors.Count != errorsBefore)
                return null;

            return new TombstoneEntry(importer, label, r, row, columns, idType, oldId, removed, Cell(TARGET));
        }

        private bool TryCollapse(TombstoneEntry entry, Dictionary<(Type, string), TombstoneEntry> byOldId)
        {
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal) { entry.OldId };
            string target = entry.RawTarget;
            while (byOldId.TryGetValue((entry.IdType, target), out TombstoneEntry next))
            {
                if (!visited.Add(target))
                {
                    _errors.Add($"{entry.AddressOf(TARGET)}: the alias chain from '{entry.OldId}' loops back to '{target}'.");
                    return false;
                }

                if (IsRemovedKind(next))
                {
                    entry.Collapse(true, string.Empty, next);
                    return true;
                }

                target = next.RawTarget;
            }

            if (!_catalog.Contains(entry.IdType, target))
            {
                _errors.Add($"{entry.AddressOf(TARGET)}: alias '{entry.OldId}' leads to '{target}', which is not in the {entry.IdType.Name} catalog.");
                return false;
            }

            entry.Collapse(false, target);
            return true;
        }

        private static bool IsRemovedKind(TombstoneEntry entry)
        {
            return string.Equals(entry.OwnCell(KIND), REMOVED, StringComparison.OrdinalIgnoreCase);
        }
    }
}
