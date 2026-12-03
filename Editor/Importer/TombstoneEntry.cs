using System;
using System.Collections.Generic;

namespace GDF.ConfigImport
{
    /// <summary>One read row of a <c>_tombstones</c> tab, with its final target once rename chains are collapsed.</summary>
    internal sealed class TombstoneEntry : IConfigImportTombstone
    {
        private readonly List<string> _row;
        private readonly Dictionary<string, int> _columns;
        private readonly string _label;
        private readonly int _rowIndex;

        internal TombstoneEntry(ConfigImporter importer, string label, int rowIndex, List<string> row, Dictionary<string, int> columns, Type idType, string oldId, bool isRemoved, string rawTarget)
        {
            Importer = importer;
            _label = label;
            _rowIndex = rowIndex;
            _row = row;
            _columns = columns;
            IdType = idType;
            OldId = oldId;
            IsRemoved = isRemoved;
            RawTarget = rawTarget;
            Target = isRemoved ? string.Empty : rawTarget;
            Source = this;
        }

        internal ConfigImporter Importer { get; }

        internal Type IdType { get; }

        internal string RawTarget { get; }

        /// <summary>Entry whose row <see cref="Cell"/> reads: the final removed row of a chain, otherwise this one.</summary>
        private TombstoneEntry Source { get; set; }

        /// <inheritdoc />
        public string OldId { get; }

        /// <inheritdoc />
        public string Catalog => IdType.Name;

        /// <inheritdoc />
        public bool IsRemoved { get; private set; }

        /// <inheritdoc />
        public string Target { get; private set; }

        /// <inheritdoc />
        public string Cell(string column)
        {
            return Source.OwnCell(column);
        }

        /// <inheritdoc />
        public string AddressOf(string column)
        {
            return Source.OwnAddressOf(column);
        }

        /// <summary>Text of a column of this entry's own row, whatever the chain collapsed to.</summary>
        internal string OwnCell(string column)
        {
            return _columns.TryGetValue(HeaderName.Normalize(column), out int index) && index < _row.Count ? (_row[index] ?? string.Empty).Trim() : string.Empty;
        }

        /// <summary>Address of a column of this entry's own row.</summary>
        internal string OwnAddressOf(string column)
        {
            return _columns.TryGetValue(HeaderName.Normalize(column), out int index)
                ? CellAddress.Of(_label, index, _rowIndex)
                : CellAddress.OfRow(_label, _rowIndex);
        }

        internal void Collapse(bool removed, string finalTarget, TombstoneEntry removedRow = null)
        {
            IsRemoved = removed;
            Target = removed ? string.Empty : finalTarget;
            Source = removed && removedRow != null ? removedRow : this;
        }
    }
}
