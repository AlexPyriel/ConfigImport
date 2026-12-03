using System.Collections.Generic;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// One sheet of an import as a check sees it: the raw rows with their cell addresses, the entries that will be
    /// written and, for a repository, the keys that will disappear.
    /// </summary>
    public interface IConfigImportSheet
    {
        /// <summary>Label of the sheet, for example <c>Items / items</c> (importer and tab).</summary>
        public string Label { get; }

        /// <summary>Asset the sheet fills: a <c>ConfigRepository</c>, <c>ConfigTable</c> or <c>ConfigSettings</c>.</summary>
        public ScriptableObject Asset { get; }

        /// <summary>Raw rows as read from the source, header first.</summary>
        public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

        /// <summary>
        /// Key and config of every row that will be written, in sheet order. The key is <see langword="null"/> for the
        /// rows of a table or settings.
        /// </summary>
        public IReadOnlyList<KeyValuePair<object, object>> Entries { get; }

        /// <summary>Keys in the repository now that the sheet no longer has; empty for a table or settings.</summary>
        public IReadOnlyCollection<object> RemovedKeys { get; }

        /// <summary>Address of the cell of a column in the row of a key, for example <c>Items / items!C12</c>.</summary>
        /// <param name="key">Key of the row.</param>
        /// <param name="column">Header of the column, compared the way the importer matches headers.</param>
        /// <returns>The cell address; the row address when the column is unknown; the label when the key is unknown.</returns>
        public string AddressOf(object key, string column);

        /// <summary>Address of the cell of a column in the row of an entry, for tables and settings.</summary>
        /// <param name="entry">Index of the entry in <see cref="Entries"/>.</param>
        /// <param name="column">Header of the column, compared the way the importer matches headers.</param>
        /// <returns>The cell address; the row address when the column is unknown; the label when the index is out of range.</returns>
        public string AddressOf(int entry, string column);
    }
}
