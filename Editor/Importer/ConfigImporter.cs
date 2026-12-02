using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using GDF.ConfigRepository;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Single-asset entry point for a spreadsheet import. Pairs a <see cref="IDataSource"/> (where to pull data) with
    /// a list of <see cref="SheetEntry"/> values (which sheet goes into which repository). One asset = one
    /// spreadsheet / data set; a project can hold any number of importers. Converters registered on the asset handle
    /// non-primitive field types.
    /// </summary>
    /// <remarks>
    /// Every sheet is read and converted first; the repositories are written only when nothing failed, so a broken
    /// sheet never leaves a half-updated or emptied repository. The sheet is the source of truth for which rows
    /// exist; a field without a column keeps its previous value, and an empty cell takes the field's default.
    /// </remarks>
    [CreateAssetMenu(menuName = "GDF/Config Importer", fileName = "ConfigImporter", order = 0)]
    public sealed class ConfigImporter : ScriptableObject
    {
        private const string DEFAULT_KEY_COLUMN = "Id";

        /// <summary>Default format of typed ID keys: lower-case letters, digits and '_', 1–64 characters, not starting with '_'.</summary>
        public const string DEFAULT_ID_PATTERN = "^[a-z0-9][a-z0-9_]{0,63}$";

        [SerializeReference]
        [Tooltip("Pluggable data source (Google Sheets, local CSV files, …). Assign a ScriptableObject implementing IDataSource.")]
        private ScriptableObject _dataSourceAsset;

        [SerializeField]
        [Tooltip("Sheets to import. Each entry pairs a sheet name with a target ConfigRepository.")]
        private List<SheetEntry> _sheets = new List<SheetEntry>();

        [SerializeField]
        [Tooltip("Optional value converters for non-primitive field types (Color, Sprite, AssetReference, List<T>). " +
                 "The importer picks the first converter whose TargetType matches a field.")]
        private List<ConfigValueConverter> _converters = new List<ConfigValueConverter>();

        [SerializeField]
        [Tooltip("Regular expression every typed ID key must match. Defaults to snake_case: lower-case letters, digits and '_', 1–64 characters.")]
        private string _idPattern = DEFAULT_ID_PATTERN;

        [SerializeField]
        [Tooltip("Tab with the renamed and removed typed IDs: old_id | catalog | kind | target (alias or removed). Empty when the spreadsheet has none yet.")]
        private string _tombstonesSheet = string.Empty;

        /// <summary>Data source cast to the interface; <see langword="null"/> when unassigned or of a wrong type.</summary>
        public IDataSource DataSource => _dataSourceAsset as IDataSource;

        /// <summary>Sheet entries configured in the inspector.</summary>
        public IReadOnlyList<SheetEntry> Sheets => _sheets;

        /// <summary>Converters configured in the inspector.</summary>
        public IReadOnlyList<ConfigValueConverter> Converters => _converters;

        /// <summary>Format every typed ID key must match; <see cref="DEFAULT_ID_PATTERN"/> when left empty.</summary>
        public string IdPattern => string.IsNullOrWhiteSpace(_idPattern) ? DEFAULT_ID_PATTERN : _idPattern;

        /// <summary>Name of the tombstones tab; empty when the importer has none.</summary>
        public string TombstonesSheet => (_tombstonesSheet ?? string.Empty).Trim();

        /// <summary>
        /// Reads every sheet of this importer and, when nothing failed, replaces the content of the target
        /// repositories and saves them.
        /// </summary>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public ImportResult Reload()
        {
            return ConfigImportRunner.ReloadAll(new[] { this });
        }

        /// <summary>Runs every check of this importer and reports the changes, writing nothing.</summary>
        /// <returns>The outcome; nothing is ever written.</returns>
        public ImportResult Check()
        {
            return ConfigImportRunner.CheckAll(new[] { this });
        }

        /// <summary>Records the typed IDs now in this importer's repositories as released.</summary>
        /// <returns>The outcome; it fails when the importer is not saved as an asset.</returns>
        public ImportResult SnapshotReleasedIds()
        {
            return ConfigImportRunner.SnapshotReleasedIds(new[] { this });
        }

        /// <summary>Reads and converts every sheet without writing anything.</summary>
        internal List<PreparedSheet> Prepare(List<string> errors, ref int blankRows)
        {
            List<PreparedSheet> prepared = new List<PreparedSheet>();
            IDataSource source = DataSource;
            if (source == null)
            {
                errors.Add($"ConfigImporter '{name}' has no data source assigned.");
                return prepared;
            }

            if (_sheets.Count == 0)
            {
                errors.Add($"ConfigImporter '{name}' has no sheets.");
                return prepared;
            }

            Regex idFormat;
            try
            {
                idFormat = new Regex(IdPattern, RegexOptions.CultureInvariant);
            }
            catch (ArgumentException exception)
            {
                errors.Add($"ConfigImporter '{name}': the ID pattern '{IdPattern}' is not a valid regular expression ({exception.Message}).");
                return prepared;
            }

            List<IConfigValueConverter> converters = BuildConverterList();
            foreach (SheetEntry entry in _sheets)
            {
                string label = $"{name} / {(string.IsNullOrEmpty(entry.SheetName) ? "<unnamed>" : entry.SheetName)}";
                if (entry.Target == null)
                {
                    errors.Add($"{label}: no target repository assigned.");
                    continue;
                }

                if (entry.Target is not IConfigImportTarget target)
                {
                    errors.Add($"{label}: target {entry.Target.name} does not implement IConfigImportTarget.");
                    continue;
                }

                if (!source.TryFetch(entry.SheetName, ECellValues.Raw, out List<List<string>> rows, out string fetchError))
                {
                    errors.Add($"{label}: {fetchError}");
                    continue;
                }

                Dictionary<object, int> keyRows = new Dictionary<object, int>();
                List<ConfigIdCell> idCells = new List<ConfigIdCell>();
                List<KeyValuePair<object, object>> entries = BuildEntries(label, entry, target, rows, converters, idFormat, keyRows, idCells, errors, ref blankRows);
                if (entries != null)
                    prepared.Add(new PreparedSheet(this, label, entry.Target, target, rows, entries, keyRows, idCells));
            }

            return prepared;
        }

        private static List<KeyValuePair<object, object>> BuildEntries(
            string label,
            SheetEntry entry,
            IConfigImportTarget target,
            List<List<string>> rows,
            List<IConfigValueConverter> converters,
            Regex idFormat,
            Dictionary<object, int> keyRows,
            List<ConfigIdCell> idCells,
            List<string> errors,
            ref int blankRows)
        {
            if (rows == null || rows.Count == 0)
            {
                errors.Add($"{label}: the sheet is empty, there is no header row.");
                return null;
            }

            int errorsBefore = errors.Count;
            List<string> header = rows[0];
            string keyColumn = string.IsNullOrWhiteSpace(entry.KeyColumnName) ? DEFAULT_KEY_COLUMN : entry.KeyColumnName.Trim();
            string keyName = HeaderName.Normalize(keyColumn);
            int keyIndex = header.FindIndex(cell => !HeaderName.IsNote(cell) && HeaderName.Normalize(cell) == keyName);
            if (keyIndex < 0)
            {
                errors.Add($"{label}: the key column '{keyColumn}' is missing. Headers: {string.Join(", ", header)}.");
                return null;
            }

            Type configType = target.ConfigType;
            List<string> columnErrors = new List<string>();
            List<(int ColumnIndex, FieldInfo Field)> fieldMap = ReflectionFieldMapper.BuildFieldMap(configType, header, keyColumn, columnErrors, label);
            errors.AddRange(columnErrors);

            if (columnErrors.Count > 0)
                return null;

            List<KeyValuePair<object, object>> entries = new List<KeyValuePair<object, object>>();
            for (int r = 1; r < rows.Count; r++)
            {
                List<string> row = rows[r];
                if (row.TrueForAll(string.IsNullOrWhiteSpace) || (row.Count > 0 && HeaderName.IsNote(row[0])))
                {
                    blankRows++;
                    continue;
                }

                int rowIndex = r;
                string keyAddress = CellAddress.Of(label, keyIndex, rowIndex);
                string rawKey = keyIndex < row.Count ? row[keyIndex] : string.Empty;
                if (!ReflectionFieldMapper.TryParseKey(target.KeyType, rawKey, out object key, out string keyError))
                {
                    errors.Add($"{keyAddress}: {keyError}");
                    continue;
                }

                if (key is IConfigId id && !idFormat.IsMatch(id.Value))
                {
                    errors.Add($"{keyAddress}: '{id.Value}' is not a valid ID (format {idFormat}).");
                    continue;
                }

                if (keyRows.TryGetValue(key, out int firstRow))
                {
                    errors.Add($"{keyAddress}: key '{key}' already appears at {CellAddress.Of(label, keyIndex, firstRow)}.");
                    continue;
                }

                keyRows[key] = rowIndex;
                object defaults = Activator.CreateInstance(configType);
                object config = Activator.CreateInstance(configType);
                if (target.TryGet(key, out object previous) && previous != null)
                    EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(previous), config);

                List<string> rowErrors = new List<string>();
                ReflectionFieldMapper.PopulateFields(config, defaults, row, fieldMap, converters, rowErrors, column => CellAddress.Of(label, column, rowIndex), idCells);
                errors.AddRange(rowErrors);

                entries.Add(new KeyValuePair<object, object>(key, config));
            }

            return errors.Count == errorsBefore ? entries : null;
        }

        /// <summary>Reads the tombstones tab, when the importer has one.</summary>
        internal bool TryFetchTombstones(List<string> errors, out string label, out List<List<string>> rows)
        {
            label = $"{name} / {TombstonesSheet}";
            rows = null;
            if (TombstonesSheet.Length == 0)
                return false;

            IDataSource source = DataSource;
            if (source == null)
                return false;

            if (!source.TryFetch(TombstonesSheet, ECellValues.Raw, out rows, out string error))
            {
                errors.Add($"{label}: {error}");
                return false;
            }

            return true;
        }

        private List<IConfigValueConverter> BuildConverterList()
        {
            List<IConfigValueConverter> list = new List<IConfigValueConverter>();
            foreach (ConfigValueConverter converter in _converters)
                if (converter != null)
                    list.Add(converter);

            return list;
        }

        /// <summary>
        /// Single sheet-to-repository binding. Serialized inline on <see cref="ConfigImporter"/>.
        /// </summary>
        [Serializable]
        public struct SheetEntry
        {
            /// <summary>Sheet name passed to the data source; for Google Sheets the tab name.</summary>
            [Tooltip("Sheet identifier passed to the data source. For Google Sheets — tab name. For local CSV files — the name listed on the source.")]
            public string SheetName;

            /// <summary>Repository that receives the rows; one repository takes rows from one sheet only.</summary>
            [Tooltip("Target ConfigRepository<TKey, TConfig> asset. One repository can be filled by one sheet only.")]
            public ScriptableObject Target;

            /// <summary>Column that supplies the repository key; <c>Id</c> when empty.</summary>
            [Tooltip("Column that supplies the repository key (TKey). Defaults to 'Id' when left empty.")]
            public string KeyColumnName;
        }
    }
}
