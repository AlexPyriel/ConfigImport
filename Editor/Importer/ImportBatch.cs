using System;
using System.Collections.Generic;
using GDF.ConfigRepository;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>The run as checks see it: its sheets, its tombstones, the typed ID catalogs after it, and typed rows.</summary>
    internal sealed class ImportBatch : IConfigImportBatch
    {
        private readonly IdCatalog _catalog;
        private readonly List<PreparedSheet> _prepared;
        private readonly List<IConfigImportSheet> _sheets;
        private readonly List<IConfigImportTombstone> _tombstones;
        private readonly Dictionary<Type, object> _configs = new Dictionary<Type, object>();

        internal ImportBatch(List<PreparedSheet> sheets, IEnumerable<TombstoneEntry> tombstones, IdCatalog catalog)
        {
            _catalog = catalog;
            _prepared = sheets;
            _sheets = sheets.ConvertAll(sheet => (IConfigImportSheet)sheet);
            _tombstones = new List<IConfigImportTombstone>(tombstones);
        }

        public IReadOnlyList<IConfigImportSheet> Sheets => _sheets;

        public IReadOnlyList<IConfigImportTombstone> Tombstones => _tombstones;

        public bool TryGetSheet(ScriptableObject asset, out IConfigImportSheet sheet)
        {
            sheet = _sheets.Find(candidate => candidate.Asset == asset);
            return sheet != null;
        }

        public bool TryGetConfigs<TConfig>(out IReadOnlyList<TConfig> configs) where TConfig : class
        {
            if (!_configs.TryGetValue(typeof(TConfig), out object cached))
            {
                cached = Collect<TConfig>();
                _configs[typeof(TConfig)] = cached;
            }

            configs = cached as IReadOnlyList<TConfig>;
            return configs != null;
        }

        public bool Contains(IConfigId id)
        {
            return id != null && !id.IsEmpty && _catalog.Contains(id.GetType(), id.Value);
        }

        private List<TConfig> Collect<TConfig>() where TConfig : class
        {
            List<PreparedSheet> inRun = _prepared.FindAll(sheet => sheet.ConfigType == typeof(TConfig));
            if (inRun.Count == 1)
                return inRun[0].Values().ConvertAll(value => (TConfig)value);

            if (inRun.Count > 1)
                return null;

            List<ScriptableObject> assets = FindAssetsHolding(typeof(TConfig));
            if (assets.Count != 1)
                return null;

            List<TConfig> configs = new List<TConfig>();
            if (assets[0] is IConfigImportTarget target)
            {
                foreach (object key in target.Keys)
                {
                    if (target.TryGet(key, out object config) && config is TConfig typed)
                        configs.Add(typed);
                }
            }
            else if (assets[0] is IConfigRowsImportTarget rows)
            {
                foreach (object row in rows.Rows)
                {
                    if (row is TConfig typed)
                        configs.Add(typed);
                }
            }

            return configs;
        }

        private static List<ScriptableObject> FindAssetsHolding(Type configType)
        {
            List<ScriptableObject> assets = new List<ScriptableObject>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<Type> types = new List<Type>(TypeCache.GetTypesDerivedFrom<IConfigImportTarget>());
            types.AddRange(TypeCache.GetTypesDerivedFrom<IConfigRowsImportTarget>());
            foreach (Type type in types)
            {
                if (type.IsAbstract || type.ContainsGenericParameters || !typeof(ScriptableObject).IsAssignableFrom(type))
                    continue;

                foreach (string guid in AssetDatabase.FindAssets($"t:{type.Name}"))
                {
                    if (!seen.Add(guid))
                        continue;

                    ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                    Type held = asset is IConfigImportTarget keyed ? keyed.ConfigType : asset is IConfigRowsImportTarget rows ? rows.RowType : null;
                    if (held == configType)
                        assets.Add(asset);
                }
            }

            return assets;
        }
    }
}
