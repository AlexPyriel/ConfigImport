using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Inspector of <see cref="ConfigImporter"/>: check the sheets without writing, reload them, record the released
    /// IDs before a public build, and open the spreadsheet.
    /// </summary>
    [CustomEditor(typeof(ConfigImporter))]
    public sealed class ConfigImporterEditor : UnityEditor.Editor
    {
        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            ConfigImporter importer = (ConfigImporter)target;

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = importer.DataSource != null;
                if (GUILayout.Button("Check", GUILayout.Height(28)))
                    ConfigImportRunner.Log($"[ConfigImport] '{importer.name}':", importer.Check());

                if (GUILayout.Button("Reload", GUILayout.Height(28)))
                    ConfigImportRunner.Log($"[ConfigImport] '{importer.name}':", importer.Reload());

                string browseUrl = importer.DataSource?.GetBrowseUrl();
                GUI.enabled = !string.IsNullOrEmpty(browseUrl);
                if (GUILayout.Button("Open in browser", GUILayout.Height(28)))
                    Application.OpenURL(browseUrl);

                GUI.enabled = true;
            }

            if (GUILayout.Button("Snapshot released IDs"))
                ConfigImportRunner.Log($"[ConfigImport] '{importer.name}':", importer.SnapshotReleasedIds());
        }
    }
}
