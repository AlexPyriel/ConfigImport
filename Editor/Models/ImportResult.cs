using System.Collections.Generic;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Outcome of an import run. Returned by every reload entry point so callers (inspector, menu item, batch-mode
    /// CLI) can tell a clean run from a failure. A run with any error writes nothing.
    /// </summary>
    public struct ImportResult
    {
        /// <summary>Whether the run had no errors; a reload then wrote its data, a check wrote nothing.</summary>
        public bool Success;

        /// <summary>Whether the run only checked the sheets and wrote nothing.</summary>
        public bool DryRun;

        /// <summary>Number of rows the imported sheets hold.</summary>
        public int RowsImported;

        /// <summary>Number of fully blank rows ignored.</summary>
        public int RowsSkipped;

        /// <summary>Human-readable error messages. Empty on success.</summary>
        public List<string> Errors;

        /// <summary>Problems that did not stop the run, for example rows that leave a sheet without a tombstone before any release.</summary>
        public List<string> Warnings;

        /// <summary>What the run changes, one report per repository that changes; empty on failure.</summary>
        public List<RepositoryChanges> Changes;

        /// <summary>Returns an empty result with an initialized error list.</summary>
        /// <returns>Result with no rows and no errors.</returns>
        public static ImportResult Empty()
        {
            return new ImportResult
            {
                Success = true,
                RowsImported = 0,
                RowsSkipped = 0,
                Errors = new List<string>(),
                Warnings = new List<string>(),
                Changes = new List<RepositoryChanges>(),
            };
        }
    }
}
