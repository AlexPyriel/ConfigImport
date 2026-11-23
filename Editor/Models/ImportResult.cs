using System.Collections.Generic;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Outcome of an import run. Returned by every reload entry point so callers (inspector, menu item, batch-mode
    /// CLI) can tell a clean run from a failure. A run with any error writes nothing.
    /// </summary>
    public struct ImportResult
    {
        /// <summary>Whether the run had no errors and its data was written.</summary>
        public bool Success;

        /// <summary>Number of rows written into target repositories.</summary>
        public int RowsImported;

        /// <summary>Number of fully blank rows ignored.</summary>
        public int RowsSkipped;

        /// <summary>Human-readable error messages. Empty on success.</summary>
        public List<string> Errors;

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
            };
        }
    }
}
