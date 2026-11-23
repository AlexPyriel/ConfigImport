using UnityEditor;

namespace GDF.ConfigImport.Editor
{
    /// <summary>
    /// Static entry points for batchmode. Call with
    /// <c>unity -batchmode -quit -executeMethod GDF.ConfigImport.Editor.Cli.ReloadAll</c>
    /// from a CI pipeline. The process exits with code 1 unless the import succeeded with zero errors.
    /// </summary>
    public static class Cli
    {
        /// <summary>
        /// Reloads every <see cref="ConfigImporter"/> asset in the project as one run. Exits with 0 only when the
        /// run succeeded; no importers, any error, or nothing written exits with 1.
        /// </summary>
        public static void ReloadAll()
        {
            ImportResult result = ConfigImportRunner.ReloadAll();
            ConfigImportRunner.Log("[ConfigImport.Cli]", result);
            EditorApplication.Exit(result.Success ? 0 : 1);
        }
    }
}
