using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>Inspector for <see cref="GoogleSheetsDataSource"/>: the API key is entered here and stored outside the asset.</summary>
    [CustomEditor(typeof(GoogleSheetsDataSource))]
    public sealed class GoogleSheetsDataSourceEditor : UnityEditor.Editor
    {
        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("API key (this machine only, not saved in the asset)", EditorStyles.boldLabel);
            if (GoogleCredentials.ApiKeyFromEnvironment)
            {
                EditorGUILayout.HelpBox($"Taken from {GoogleCredentials.API_KEY_ENVIRONMENT_VARIABLE}.", MessageType.Info);
                return;
            }

            string current = GoogleCredentials.ApiKey ?? string.Empty;
            string entered = EditorGUILayout.PasswordField("Google Sheets API key", current);
            if (entered != current)
                GoogleCredentials.SetApiKey(entered);

            if (string.IsNullOrEmpty(entered))
                EditorGUILayout.HelpBox("Create an API key in Google Cloud Console (APIs & Services → Credentials) with the Google Sheets API enabled.", MessageType.Warning);
        }
    }
}
