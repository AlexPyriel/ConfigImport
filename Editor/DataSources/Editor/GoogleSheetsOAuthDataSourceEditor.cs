using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>Inspector for <see cref="GoogleSheetsOAuthDataSource"/>: client secret and sign-out, stored outside the asset.</summary>
    [CustomEditor(typeof(GoogleSheetsOAuthDataSource))]
    public sealed class GoogleSheetsOAuthDataSourceEditor : UnityEditor.Editor
    {
        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            GoogleSheetsOAuthDataSource source = (GoogleSheetsOAuthDataSource)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Client secret (this machine only, not saved in the asset)", EditorStyles.boldLabel);
            if (GoogleCredentials.ClientSecretFromEnvironment)
            {
                EditorGUILayout.HelpBox($"Taken from {GoogleCredentials.CLIENT_SECRET_ENVIRONMENT_VARIABLE}.", MessageType.Info);
            }
            else
            {
                string current = GoogleCredentials.ClientSecret(source.ClientId) ?? string.Empty;
                string entered = EditorGUILayout.PasswordField("Client secret", current);
                if (entered != current)
                    GoogleCredentials.SetClientSecret(source.ClientId, entered);
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Sign out on this machine"))
                source.SignOut();
        }
    }
}
