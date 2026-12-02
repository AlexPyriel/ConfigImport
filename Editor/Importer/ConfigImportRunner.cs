using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GDF.ConfigRepository;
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
        /// error fails the run and writes nothing. A repository the run does not change is not written.
        /// </summary>
        /// <param name="importers">Importers to run.</param>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public static ImportResult ReloadAll(IReadOnlyList<ConfigImporter> importers) => Run(importers, false);

        /// <summary>Runs every check of every importer in the project and reports the changes, writing nothing.</summary>
        /// <returns>The outcome; nothing is ever written.</returns>
        public static ImportResult CheckAll() => CheckAll(FindImporters());

        /// <summary>Runs every check of the given importers and reports the changes, writing nothing.</summary>
        /// <param name="importers">Importers to check.</param>
        /// <returns>The outcome; nothing is ever written.</returns>
        public static ImportResult CheckAll(IReadOnlyList<ConfigImporter> importers) => Run(importers, true);

        /// <summary>Records the typed IDs of every importer in the project as released.</summary>
        /// <returns>The outcome; it fails for an importer that is not saved as an asset.</returns>
        public static ImportResult SnapshotReleasedIds() => SnapshotReleasedIds(FindImporters());

        /// <summary>
        /// Records the typed IDs now in the repositories of the given importers as released, adding them to each
        /// importer's snapshot file; IDs released earlier stay in it. Run it for every public build.
        /// </summary>
        /// <param name="importers">Importers whose IDs are released.</param>
        /// <returns>The outcome; it fails for an importer that is not saved as an asset.</returns>
        public static ImportResult SnapshotReleasedIds(IReadOnlyList<ConfigImporter> importers)
        {
            ImportResult result = ImportResult.Empty();
            foreach (ConfigImporter importer in importers ?? Array.Empty<ConfigImporter>())
            {
                if (importer == null)
                    continue;

                if (ReleasedIds.PathOf(importer) == null)
                {
                    result.Errors.Add($"ConfigImporter '{importer.name}' is not saved as an asset, so it has no snapshot file.");
                    continue;
                }

                HashSet<string> entries = ReleasedIds.TryRead(importer, out HashSet<string> previous) ? previous : new HashSet<string>(StringComparer.Ordinal);
                foreach (ConfigImporter.SheetEntry sheet in importer.Sheets)
                {
                    if (sheet.Target is not IConfigImportTarget target || !ConfigIdFactory.IsIdType(target.KeyType))
                        continue;

                    foreach (object key in target.Keys)
                    {
                        if (key is IConfigId id && !id.IsEmpty)
                            entries.Add(ReleasedIds.Entry(target.KeyType, id.Value));
                    }
                }

                string path = ReleasedIds.Write(importer, entries);
                Debug.Log($"[ConfigImport] '{importer.name}': {entries.Count} released IDs recorded in {path}.");
            }

            result.Success = result.Errors.Count == 0;
            return result;
        }

        private static ImportResult Run(IReadOnlyList<ConfigImporter> importers, bool dryRun)
        {
            ImportResult result = ImportResult.Empty();
            result.DryRun = dryRun;
            if (importers == null || importers.Count == 0)
            {
                result.Errors.Add("No ConfigImporter assets were found.");
                result.Success = false;
                return result;
            }

            Dictionary<UnityEngine.Object, string> owners = new Dictionary<UnityEngine.Object, string>();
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

            IdCatalog catalog = IdCatalog.Build(prepared);
            CheckReferences(prepared, catalog, result.Errors);
            Dictionary<ConfigImporter, List<TombstoneEntry>> tombstones = ReadTombstones(importers, prepared, catalog, result.Errors);
            if (result.Errors.Count == 0)
                CheckRemovals(importers, prepared, tombstones, result.Errors, result.Warnings);

            if (result.Errors.Count > 0)
            {
                result.Success = false;
                return result;
            }

            List<TombstoneEntry> allTombstones = new List<TombstoneEntry>();
            foreach (List<TombstoneEntry> entries in tombstones.Values)
                allTombstones.AddRange(entries);

            ImportBatch batch = new ImportBatch(prepared, allTombstones, catalog);
            ImportIssues issues = new ImportIssues(result.Errors, result.Warnings);
            foreach (PreparedSheet sheet in prepared)
            {
                try
                {
                    sheet.Target.ValidateImport(batch, issues);
                }
                catch (Exception exception)
                {
                    result.Errors.Add($"{sheet.Label}: the check of repository '{sheet.Repository.name}' threw: {exception.Message}");
                }
            }

            if (result.Errors.Count > 0)
            {
                result.Success = false;
                return result;
            }

            List<(PreparedSheet Sheet, RepositoryChanges Changes, List<TombstoneEntry> Retired)> plan = new List<(PreparedSheet, RepositoryChanges, List<TombstoneEntry>)>();
            foreach (PreparedSheet sheet in prepared)
            {
                List<TombstoneEntry> retired = null;
                if (ConfigIdFactory.IsIdType(sheet.Target.KeyType) && tombstones.TryGetValue(sheet.Importer, out List<TombstoneEntry> importerTombstones))
                    retired = importerTombstones.FindAll(entry => entry.IdType == sheet.Target.KeyType);

                RepositoryChanges changes = Diff(sheet, retired);
                plan.Add((sheet, changes, retired));
                result.RowsImported += sheet.Entries.Count;
                if (changes.HasChanges)
                    result.Changes.Add(changes);
            }

            if (dryRun)
            {
                result.Success = true;
                return result;
            }

            foreach ((PreparedSheet sheet, RepositoryChanges changes, List<TombstoneEntry> retired) in plan)
            {
                if (!changes.HasChanges)
                    continue;

                if (changes.Added.Count > 0 || changes.Changed.Count > 0 || changes.Removed.Count > 0)
                {
                    sheet.Target.Clear();
                    foreach (KeyValuePair<object, object> pair in sheet.Entries)
                    {
                        if (!sheet.Target.TrySet(pair.Key, pair.Value))
                            result.Errors.Add($"Repository '{sheet.Repository.name}' rejected key '{pair.Key}'.");
                    }
                }

                if (changes.TombstonesChanged)
                    WriteRetired(sheet, retired, result.Errors);

                EditorUtility.SetDirty(sheet.Repository);
                AssetDatabase.SaveAssetIfDirty(sheet.Repository);
            }

            foreach (PreparedSheet sheet in prepared)
            {
                try
                {
                    sheet.Target.ApplyImport(batch);
                }
                catch (Exception exception)
                {
                    result.Errors.Add($"{sheet.Label}: repository '{sheet.Repository.name}' failed to apply the import: {exception.Message}");
                }

                AssetDatabase.SaveAssetIfDirty(sheet.Repository);
            }

            result.Success = result.Errors.Count == 0;
            return result;
        }

        private static Dictionary<ConfigImporter, List<TombstoneEntry>> ReadTombstones(
            IReadOnlyList<ConfigImporter> importers,
            List<PreparedSheet> prepared,
            IdCatalog catalog,
            List<string> errors)
        {
            Dictionary<ConfigImporter, List<TombstoneEntry>> tombstones = new Dictionary<ConfigImporter, List<TombstoneEntry>>();
            foreach (ConfigImporter importer in importers)
            {
                if (importer == null || !importer.TryFetchTombstones(errors, out string label, out List<List<string>> rows))
                    continue;

                List<Type> idTypes = IdTypesOf(importer, prepared);
                TombstoneReader reader = new TombstoneReader(errors, catalog, idTypes, new Regex(importer.IdPattern, RegexOptions.CultureInvariant));
                tombstones[importer] = reader.Read(importer, label, rows);
            }

            return tombstones;
        }

        private static void CheckRemovals(
            IReadOnlyList<ConfigImporter> importers,
            List<PreparedSheet> prepared,
            Dictionary<ConfigImporter, List<TombstoneEntry>> tombstones,
            List<string> errors,
            List<string> warnings)
        {
            foreach (ConfigImporter importer in importers)
            {
                if (importer == null)
                    continue;

                HashSet<string> retired = new HashSet<string>(StringComparer.Ordinal);
                if (tombstones.TryGetValue(importer, out List<TombstoneEntry> entries))
                {
                    foreach (TombstoneEntry entry in entries)
                        retired.Add(ReleasedIds.Entry(entry.IdType, entry.OldId));
                }

                Dictionary<Type, HashSet<string>> newKeys = new Dictionary<Type, HashSet<string>>();
                foreach (PreparedSheet sheet in prepared)
                {
                    if (sheet.Importer != importer || !ConfigIdFactory.IsIdType(sheet.Target.KeyType))
                        continue;

                    if (!newKeys.TryGetValue(sheet.Target.KeyType, out HashSet<string> keys))
                        newKeys[sheet.Target.KeyType] = keys = new HashSet<string>(StringComparer.Ordinal);

                    foreach (KeyValuePair<object, object> pair in sheet.Entries)
                        keys.Add(((IConfigId)pair.Key).Value);
                }

                bool hasSnapshot = ReleasedIds.TryRead(importer, out HashSet<string> released);
                string tombstonesHint = importer.TombstonesSheet.Length == 0
                    ? "set Tombstones Sheet on the importer and list it there"
                    : $"list it in '{importer.TombstonesSheet}'";
                HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);
                foreach (PreparedSheet sheet in prepared)
                {
                    if (sheet.Importer != importer || sheet.RemovedKeys.Count == 0)
                        continue;

                    if (!ConfigIdFactory.IsIdType(sheet.Target.KeyType))
                    {
                        warnings.Add($"{sheet.Label}: {sheet.RemovedKeys.Count} row(s) leave the sheet and will be removed: {Preview(sheet.RemovedKeys)}.");
                        continue;
                    }

                    foreach (object key in sheet.RemovedKeys)
                    {
                        string id = ((IConfigId)key).Value;
                        string entry = ReleasedIds.Entry(sheet.Target.KeyType, id);
                        if (newKeys[sheet.Target.KeyType].Contains(id) || !reported.Add(entry) || retired.Contains(entry))
                            continue;

                        if (!hasSnapshot)
                            warnings.Add($"{sheet.Label}: {sheet.Target.KeyType.Name} '{id}' leaves the sheet without a tombstone; there is no released IDs snapshot yet.");
                        else if (released.Contains(entry))
                            errors.Add($"{sheet.Label}: {sheet.Target.KeyType.Name} '{id}' was released and leaves the sheet without a tombstone; {tombstonesHint} as alias or removed.");
                        else
                            warnings.Add($"{sheet.Label}: {sheet.Target.KeyType.Name} '{id}' leaves the sheet without a tombstone; it was never released.");
                    }
                }

                if (!hasSnapshot)
                    continue;

                foreach (string entry in released)
                {
                    int separator = entry.IndexOf(':');
                    if (separator <= 0)
                        continue;

                    string typeName = entry.Substring(0, separator);
                    string id = entry.Substring(separator + 1);
                    Type idType = null;
                    foreach (Type type in newKeys.Keys)
                    {
                        if (type.Name == typeName)
                            idType = type;
                    }

                    if (idType == null || newKeys[idType].Contains(id) || retired.Contains(entry) || reported.Contains(entry))
                        continue;

                    errors.Add($"{importer.name}: {entry} was released and has neither a row nor a tombstone; {tombstonesHint}.");
                }
            }
        }

        private static RepositoryChanges Diff(PreparedSheet sheet, List<TombstoneEntry> retired)
        {
            List<string> added = new List<string>();
            List<string> changed = new List<string>();
            foreach (KeyValuePair<object, object> pair in sheet.Entries)
            {
                if (!sheet.Target.TryGet(pair.Key, out object previous) || previous == null)
                    added.Add(pair.Key.ToString());
                else if (EditorJsonUtility.ToJson(previous) != EditorJsonUtility.ToJson(pair.Value))
                    changed.Add(pair.Key.ToString());
            }

            List<string> removed = new List<string>();
            foreach (object key in sheet.RemovedKeys)
                removed.Add(key?.ToString());

            return new RepositoryChanges(sheet.Repository.name, added, changed, removed, retired != null && RetiredDiffers(sheet.Target, retired));
        }

        private static bool RetiredDiffers(IConfigImportTarget target, List<TombstoneEntry> retired)
        {
            Dictionary<string, string> current = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<object, object> pair in target.RetiredKeys)
                current[pair.Key?.ToString() ?? string.Empty] = pair.Value?.ToString();

            if (current.Count != retired.Count)
                return true;

            foreach (TombstoneEntry entry in retired)
            {
                if (!current.TryGetValue(entry.OldId, out string stored) || stored != (entry.IsRemoved ? null : entry.Target))
                    return true;
            }

            return false;
        }

        private static void WriteRetired(PreparedSheet sheet, List<TombstoneEntry> tombstones, List<string> errors)
        {
            sheet.Target.ClearRetired();
            foreach (TombstoneEntry entry in tombstones)
            {
                if (entry.IdType != sheet.Target.KeyType)
                    continue;

                ConfigIdFactory.TryCreate(entry.IdType, entry.OldId, out IConfigId oldId, out _);
                bool written;
                if (entry.IsRemoved)
                {
                    written = sheet.Target.TrySetRemoved(oldId);
                }
                else
                {
                    ConfigIdFactory.TryCreate(entry.IdType, entry.Target, out IConfigId target, out _);
                    written = sheet.Target.TrySetRenamed(oldId, target);
                }

                if (!written)
                    errors.Add($"Repository '{sheet.Repository.name}' rejected the tombstone of '{entry.OldId}'.");
            }
        }

        private static List<Type> IdTypesOf(ConfigImporter importer, List<PreparedSheet> prepared)
        {
            List<Type> types = new List<Type>();
            foreach (PreparedSheet sheet in prepared)
            {
                if (sheet.Importer == importer && ConfigIdFactory.IsIdType(sheet.Target.KeyType) && !types.Contains(sheet.Target.KeyType))
                    types.Add(sheet.Target.KeyType);
            }

            return types;
        }

        private static string Listed(string title, IReadOnlyList<string> keys)
        {
            if (keys.Count == 0)
                return string.Empty;

            List<object> boxed = new List<object>();
            foreach (string key in keys)
                boxed.Add(key);

            return $"{title}: {Preview(boxed)}.";
        }

        private static string Preview(IReadOnlyCollection<object> keys)
        {
            const int SHOWN = 20;
            List<string> names = new List<string>();
            foreach (object key in keys)
            {
                if (names.Count == SHOWN)
                {
                    names.Add($"… and {keys.Count - SHOWN} more");
                    break;
                }

                names.Add(key?.ToString());
            }

            return string.Join(", ", names);
        }

        private static void CheckReferences(List<PreparedSheet> sheets, IdCatalog catalog, List<string> errors)
        {
            foreach (PreparedSheet sheet in sheets)
            {
                foreach (ConfigIdCell cell in sheet.IdCells)
                {
                    if (!catalog.HasCatalog(cell.IdType))
                        errors.Add($"{cell.Address}: no repository has {cell.IdType.Name} keys, so '{cell.Id.Value}' cannot be checked.");
                    else if (!catalog.Contains(cell.IdType, cell.Id.Value))
                        errors.Add($"{cell.Address}: {cell.IdType.Name} '{cell.Id.Value}' does not exist in this import or in the project's repositories.");
                }
            }
        }

        /// <summary>Logs a result: one error line per problem and a summary.</summary>
        /// <param name="prefix">Log prefix, for example <c>[ConfigImport]</c>.</param>
        /// <param name="result">Result to log.</param>
        public static void Log(string prefix, ImportResult result)
        {
            foreach (string error in result.Errors)
                Debug.LogError($"{prefix} {error}");

            if (result.Warnings != null)
            {
                foreach (string warning in result.Warnings)
                    Debug.LogWarning($"{prefix} {warning}");
            }

            if (result.Changes != null)
            {
                foreach (RepositoryChanges changes in result.Changes)
                {
                    string tombstones = changes.TombstonesChanged ? ", tombstones change" : string.Empty;
                    Debug.Log($"{prefix} {changes.Repository}: added {changes.Added.Count}, changed {changes.Changed.Count}, removed {changes.Removed.Count}{tombstones}." +
                              Listed(" Added", changes.Added) + Listed(" Changed", changes.Changed) + Listed(" Removed", changes.Removed));
                }
            }

            string outcome = !result.Success ? "Failed, nothing written" : result.DryRun ? "Checked, nothing written" : "Imported";
            string summary = $"{prefix} {outcome} — rows={result.RowsImported}, repositories changed={result.Changes?.Count ?? 0}, skipped rows={result.RowsSkipped}, warnings={result.Warnings?.Count ?? 0}, errors={result.Errors.Count}.";
            if (result.Success)
                Debug.Log(summary);
            else
                Debug.LogError(summary);
        }
    }
}
