using System.Collections.Generic;
using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Everything one import run will write, as checks see it before the write and after it. Lets a check compare its
    /// rows with other sheets (a shop price against the economy) and read the extra columns of the tombstones.
    /// </summary>
    public interface IConfigImportBatch
    {
        /// <summary>Sheets of the run that passed every check of the importer.</summary>
        public IReadOnlyList<IConfigImportSheet> Sheets { get; }

        /// <summary>Rows of every <c>_tombstones</c> tab of the run.</summary>
        public IReadOnlyList<IConfigImportTombstone> Tombstones { get; }

        /// <summary>Finds the sheet that fills an asset.</summary>
        /// <param name="asset">Repository, table or settings asset.</param>
        /// <param name="sheet">The sheet when the asset is filled in this run.</param>
        /// <returns><see langword="true"/> when the run fills the asset.</returns>
        public bool TryGetSheet(ScriptableObject asset, out IConfigImportSheet sheet);

        /// <summary>
        /// Gets the configs or rows of type <typeparamref name="TConfig"/>: the ones this run will write, in sheet
        /// order; when the run does not fill that asset, the ones stored in it now.
        /// </summary>
        /// <param name="configs">The configs of a repository, the rows of a table, or the one row of settings.</param>
        /// <typeparam name="TConfig">Config or row type of exactly one asset in the project.</typeparam>
        /// <returns><see langword="false"/> when no asset or several assets hold that type.</returns>
        public bool TryGetConfigs<TConfig>(out IReadOnlyList<TConfig> configs) where TConfig : class;

        /// <summary>
        /// Whether an ID exists after this import: in a repository of its key type filled by the run, or in such a
        /// repository in the project that the run does not fill.
        /// </summary>
        /// <param name="id">Typed ID to look up.</param>
        /// <returns><see langword="true"/> when the ID is a key of its catalog.</returns>
        public bool Contains(IConfigId id);
    }
}
