using System;
using System.Collections.Generic;
using GDF.ConfigRepository;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Keys of every typed ID catalog after an import: the rows of the sheets in the run, and the current keys of
    /// repositories in the project that the run does not fill. Several repositories with one key type form one catalog.
    /// </summary>
    internal sealed class IdCatalog
    {
        private readonly Dictionary<Type, HashSet<string>> _keys = new Dictionary<Type, HashSet<string>>();

        internal static IdCatalog Build(IReadOnlyList<PreparedSheet> sheets)
        {
            IdCatalog catalog = new IdCatalog();
            HashSet<ScriptableObject> inRun = new HashSet<ScriptableObject>();
            foreach (PreparedSheet sheet in sheets)
            {
                inRun.Add(sheet.Repository);
                if (!ConfigIdFactory.IsIdType(sheet.Target.KeyType))
                    continue;

                HashSet<string> keys = catalog.KeysOf(sheet.Target.KeyType);
                foreach (KeyValuePair<object, object> entry in sheet.Entries)
                    keys.Add(((IConfigId)entry.Key).Value);
            }

            foreach (IConfigImportTarget target in FindProjectRepositories(inRun))
            {
                HashSet<string> keys = catalog.KeysOf(target.KeyType);
                foreach (object key in target.Keys)
                {
                    if (key is IConfigId id && !id.IsEmpty)
                        keys.Add(id.Value);
                }
            }

            return catalog;
        }

        internal bool HasCatalog(Type idType)
        {
            return idType != null && _keys.ContainsKey(idType);
        }

        internal bool Contains(Type idType, string id)
        {
            return idType != null && _keys.TryGetValue(idType, out HashSet<string> keys) && keys.Contains(id ?? string.Empty);
        }

        internal Type FindIdType(string name)
        {
            foreach (Type type in _keys.Keys)
            {
                if (string.Equals(type.Name, name, StringComparison.Ordinal))
                    return type;
            }

            return null;
        }

        private HashSet<string> KeysOf(Type idType)
        {
            if (!_keys.TryGetValue(idType, out HashSet<string> keys))
            {
                keys = new HashSet<string>(StringComparer.Ordinal);
                _keys.Add(idType, keys);
            }

            return keys;
        }

        private static IEnumerable<IConfigImportTarget> FindProjectRepositories(HashSet<ScriptableObject> skip)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Type type in TypeCache.GetTypesDerivedFrom<IConfigImportTarget>())
            {
                if (type.IsAbstract || type.IsGenericTypeDefinition || !typeof(ScriptableObject).IsAssignableFrom(type))
                    continue;

                foreach (string guid in AssetDatabase.FindAssets($"t:{type.Name}"))
                {
                    if (!seen.Add(guid))
                        continue;

                    ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (asset is IConfigImportTarget target && !skip.Contains(asset) && ConfigIdFactory.IsIdType(target.KeyType))
                        yield return target;
                }
            }
        }
    }
}
