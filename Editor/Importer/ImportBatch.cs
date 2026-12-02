using System.Collections.Generic;
using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>The run as repository checks see it: its sheets, its tombstones and the typed ID catalogs after it.</summary>
    internal sealed class ImportBatch : IConfigImportBatch
    {
        private readonly IdCatalog _catalog;
        private readonly List<IConfigImportSheet> _sheets;
        private readonly List<IConfigImportTombstone> _tombstones;

        internal ImportBatch(List<PreparedSheet> sheets, IEnumerable<TombstoneEntry> tombstones, IdCatalog catalog)
        {
            _catalog = catalog;
            _sheets = sheets.ConvertAll(sheet => (IConfigImportSheet)sheet);
            _tombstones = new List<IConfigImportTombstone>(tombstones);
        }

        /// <inheritdoc />
        public IReadOnlyList<IConfigImportSheet> Sheets => _sheets;

        /// <inheritdoc />
        public IReadOnlyList<IConfigImportTombstone> Tombstones => _tombstones;

        /// <inheritdoc />
        public bool TryGetSheet(ScriptableObject repository, out IConfigImportSheet sheet)
        {
            sheet = _sheets.Find(candidate => candidate.Repository == repository);
            return sheet != null;
        }

        /// <inheritdoc />
        public bool Contains(IConfigId id)
        {
            return id != null && !id.IsEmpty && _catalog.Contains(id.GetType(), id.Value);
        }
    }
}
