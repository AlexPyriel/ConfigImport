using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Snapshot of the typed IDs a public build has shipped, one file per importer next to its asset:
    /// <c>&lt;Importer&gt;.released-ids.txt</c>, one <c>IdType:id</c> line per ID, sorted, ending with a newline, so
    /// taking it twice gives the same bytes. A released ID that leaves its sheet without a tombstone fails the import.
    /// </summary>
    public static class ReleasedIds
    {
        /// <summary>Suffix of the snapshot file name.</summary>
        public const string FILE_SUFFIX = ".released-ids.txt";

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        /// <summary>Path of the snapshot file of an importer.</summary>
        /// <param name="importer">Importer saved as an asset.</param>
        /// <returns>The project-relative path; <see langword="null"/> when the importer is not an asset.</returns>
        public static string PathOf(ConfigImporter importer)
        {
            string assetPath = importer == null ? null : AssetDatabase.GetAssetPath(importer);
            if (string.IsNullOrEmpty(assetPath))
                return null;

            return Path.Combine(Path.GetDirectoryName(assetPath) ?? string.Empty, Path.GetFileNameWithoutExtension(assetPath) + FILE_SUFFIX).Replace('\\', '/');
        }

        /// <summary>One line of a snapshot.</summary>
        /// <param name="idType">ID type of the catalog.</param>
        /// <param name="id">ID text.</param>
        /// <returns><c>IdType:id</c>.</returns>
        public static string Entry(Type idType, string id)
        {
            return idType.Name + ":" + id;
        }

        internal static bool TryRead(ConfigImporter importer, out HashSet<string> entries)
        {
            entries = null;
            string path = PathOf(importer);
            if (path == null || !File.Exists(path))
                return false;

            entries = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllText(path, Utf8).Split('\n'))
            {
                string entry = line.Trim();
                if (entry.Length > 0)
                    entries.Add(entry);
            }

            return true;
        }

        internal static string Write(ConfigImporter importer, IEnumerable<string> entries)
        {
            string path = PathOf(importer);
            SortedSet<string> sorted = new SortedSet<string>(entries, StringComparer.Ordinal);
            StringBuilder text = new StringBuilder();
            foreach (string entry in sorted)
                text.Append(entry).Append('\n');

            File.WriteAllText(path, text.ToString(), Utf8);
            AssetDatabase.ImportAsset(path);
            return path;
        }
    }
}
