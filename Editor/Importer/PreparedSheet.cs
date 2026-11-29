using System.Collections.Generic;
using GDF.ConfigRepository;

namespace GDF.ConfigImport
{
    /// <summary>A sheet that was read and converted without errors and waits to be written into its repository.</summary>
    internal sealed class PreparedSheet
    {
        internal PreparedSheet(UnityEngine.Object asset, IConfigImportTarget target, List<KeyValuePair<object, object>> entries)
        {
            Asset = asset;
            Target = target;
            Entries = entries;
        }

        internal UnityEngine.Object Asset { get; }

        internal IConfigImportTarget Target { get; }

        internal List<KeyValuePair<object, object>> Entries { get; }
    }
}
