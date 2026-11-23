using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Custom inspector for <see cref="ConfigImporter"/>: adds <c>Reload</c> and <c>Open in browser</c>
    /// buttons that drive the import pipeline from the editor. The data source and sheet entries are
    /// drawn through the default property field so new <see cref="IDataSource"/> implementations
    /// surface automatically.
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
                if (GUILayout.Button("Reload", GUILayout.Height(28)))
                {
                    ConfigImportRunner.Log($"[ConfigImport] '{importer.name}':", importer.Reload());
                }

                string browseUrl = importer.DataSource?.GetBrowseUrl();
                GUI.enabled = !string.IsNullOrEmpty(browseUrl);
                if (GUILayout.Button("Open in browser", GUILayout.Height(28)))
                {
                    Application.OpenURL(browseUrl);
                }

                GUI.enabled = true;
            }
        }
    }
}
