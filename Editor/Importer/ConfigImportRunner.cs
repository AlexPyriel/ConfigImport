using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Runs one or more <see cref="ConfigImporter"/> assets as one unit: every sheet of every importer is read and
    /// checked first, and repositories are written only when the whole run has no errors. The menu, the inspector
    /// and the batch-mode CLI all go through it.
    /// </summary>
    public static class ConfigImportRunner
    {
        /// <summary>Finds every <see cref="ConfigImporter"/> asset in the project.</summary>
        /// <returns>Importers in asset database order.</returns>
        public static List<ConfigImporter> FindImporters()
        {
            List<ConfigImporter> importers = new List<ConfigImporter>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(ConfigImporter)}"))
            {
                ConfigImporter importer = AssetDatabase.LoadAssetAtPath<ConfigImporter>(AssetDatabase.GUIDToAssetPath(guid));
                if (importer != null)
                    importers.Add(importer);
            }

            return importers;
        }

        /// <summary>Reloads every importer in the project as one run.</summary>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public static ImportResult ReloadAll() => ReloadAll(FindImporters());

        /// <summary>
        /// Reloads the given importers as one run. No importers, a repository filled by two sheets, or any sheet
        /// error fails the run and writes nothing.
        /// </summary>
        /// <param name="importers">Importers to run.</param>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public static ImportResult ReloadAll(IReadOnlyList<ConfigImporter> importers)
        {
            ImportResult result = ImportResult.Empty();
            if (importers == null || importers.Count == 0)
            {
                result.Errors.Add("No ConfigImporter assets were found.");
                result.Success = false;
                return result;
            }

            Dictionary<Object, string> owners = new Dictionary<Object, string>();
            foreach (ConfigImporter importer in importers)
            {
                if (importer == null)
                    continue;

                foreach (ConfigImporter.SheetEntry entry in importer.Sheets)
                {
                    if (entry.Target == null)
                        continue;

                    string owner = $"{importer.name} / {entry.SheetName}";
                    if (owners.TryGetValue(entry.Target, out string first))
                        result.Errors.Add($"Repository '{entry.Target.name}' is filled by both '{first}' and '{owner}'; the second import would erase the first.");
                    else
                        owners[entry.Target] = owner;
                }
            }

            List<PreparedSheet> prepared = new List<PreparedSheet>();
            int blankRows = 0;
            if (result.Errors.Count == 0)
            {
                foreach (ConfigImporter importer in importers)
                    if (importer != null)
                        prepared.AddRange(importer.Prepare(result.Errors, ref blankRows));
            }

            result.RowsSkipped = blankRows;
            if (result.Errors.Count > 0)
            {
                result.Success = false;
                return result;
            }

            foreach (PreparedSheet sheet in prepared)
            {
                sheet.Target.Clear();
                foreach (KeyValuePair<object, object> pair in sheet.Entries)
                {
                    if (sheet.Target.TrySet(pair.Key, pair.Value))
                        result.RowsImported++;
                    else
                        result.Errors.Add($"Repository '{sheet.Asset.name}' rejected key '{pair.Key}'.");
                }

                EditorUtility.SetDirty(sheet.Asset);
                AssetDatabase.SaveAssetIfDirty(sheet.Asset);
            }

            result.Success = result.Errors.Count == 0;
            return result;
        }

        /// <summary>Logs a result: one error line per problem and a summary.</summary>
        /// <param name="prefix">Log prefix, for example <c>[ConfigImport]</c>.</param>
        /// <param name="result">Result to log.</param>
        public static void Log(string prefix, ImportResult result)
        {
            foreach (string error in result.Errors)
                Debug.LogError($"{prefix} {error}");

            string summary = $"{prefix} {(result.Success ? "Imported" : "Failed, nothing written")} — rows={result.RowsImported}, blank rows={result.RowsSkipped}, errors={result.Errors.Count}.";
            if (result.Success)
                Debug.Log(summary);
            else
                Debug.LogError(summary);
        }
    }
}
