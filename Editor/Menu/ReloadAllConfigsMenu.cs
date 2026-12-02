using UnityEditor;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Project-wide commands over every <see cref="ConfigImporter"/> asset, run as one import through
    /// <see cref="ConfigImportRunner"/>: the "one button to rebuild the whole balance" for designers, a check that
    /// writes nothing, and the released IDs snapshot taken for a public build.
    /// </summary>
    public static class ReloadAllConfigsMenu
    {
        private const string RELOAD_PATH = "Tools/GDF/Reload All Configs";
        private const string CHECK_PATH = "Tools/GDF/Check All Configs";
        private const string SNAPSHOT_PATH = "Tools/GDF/Snapshot Released Config IDs";

        [MenuItem(RELOAD_PATH)]
        private static void ReloadAll()
        {
            ConfigImportRunner.Log("[ConfigImport]", ConfigImportRunner.ReloadAll());
        }

        [MenuItem(CHECK_PATH)]
        private static void CheckAll()
        {
            ConfigImportRunner.Log("[ConfigImport]", ConfigImportRunner.CheckAll());
        }

        [MenuItem(SNAPSHOT_PATH)]
        private static void SnapshotReleasedIds()
        {
            ConfigImportRunner.Log("[ConfigImport]", ConfigImportRunner.SnapshotReleasedIds());
        }
    }
}
