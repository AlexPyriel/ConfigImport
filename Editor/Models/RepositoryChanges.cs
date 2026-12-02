using System.Collections.Generic;

namespace GDF.ConfigImport
{
    /// <summary>What an import changes in one repository: added, changed and removed keys, and whether its tombstones change.</summary>
    public sealed class RepositoryChanges
    {
        /// <summary>Creates the report of one repository.</summary>
        /// <param name="repository">Repository asset name.</param>
        /// <param name="added">Keys that are new.</param>
        /// <param name="changed">Keys whose config changes.</param>
        /// <param name="removed">Keys that leave the repository.</param>
        /// <param name="tombstonesChanged">Whether the renamed and removed keys change.</param>
        public RepositoryChanges(string repository, IReadOnlyList<string> added, IReadOnlyList<string> changed, IReadOnlyList<string> removed, bool tombstonesChanged)
        {
            Repository = repository;
            Added = added;
            Changed = changed;
            Removed = removed;
            TombstonesChanged = tombstonesChanged;
        }

        /// <summary>Repository asset name.</summary>
        public string Repository { get; }

        /// <summary>Keys that are new.</summary>
        public IReadOnlyList<string> Added { get; }

        /// <summary>Keys whose config changes.</summary>
        public IReadOnlyList<string> Changed { get; }

        /// <summary>Keys that leave the repository.</summary>
        public IReadOnlyList<string> Removed { get; }

        /// <summary>Whether the renamed and removed keys change.</summary>
        public bool TombstonesChanged { get; }

        /// <summary>Whether the import changes anything in the repository; an unchanged repository is not written.</summary>
        public bool HasChanges => Added.Count > 0 || Changed.Count > 0 || Removed.Count > 0 || TombstonesChanged;
    }
}
