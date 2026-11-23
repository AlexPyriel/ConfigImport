using UnityEditor;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Project-wide reload: runs every <see cref="ConfigImporter"/> asset as one import through
    /// <see cref="ConfigImportRunner"/>. The "one button to rebuild the whole balance" for designers.
    /// </summary>
    public static class ReloadAllConfigsMenu
    {
        private const string MENU_PATH = "Tools/GDF/Reload All Configs";

        [MenuItem(MENU_PATH)]
        private static void ReloadAll()
        {
            ConfigImportRunner.Log("[ConfigImport]", ConfigImportRunner.ReloadAll());
        }
    }
}
