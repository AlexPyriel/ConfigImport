using System;
using System.Collections.Generic;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Data source for Google spreadsheets shared as "Anyone with the link - Viewer", read through the Google Sheets
    /// API with an API key. A tab is chosen by name; an unknown name is an error. The API key is not stored in the
    /// asset: set it in the inspector (kept in this machine's EditorPrefs) or in the
    /// <c>GDF_GOOGLE_SHEETS_API_KEY</c> environment variable. The key goes in a request header, never in the URL, and
    /// errors show it masked.
    /// </summary>
    [CreateAssetMenu(menuName = "GDF/Config Import/Data Source/Google Sheets (public)", fileName = "GoogleSheetsDataSource", order = 1)]
    public sealed class GoogleSheetsDataSource : ScriptableObject, IDataSource
    {
        private const string OPEN_URL_FORMAT = "https://docs.google.com/spreadsheets/d/{0}";

        [SerializeField]
        [Tooltip("Google Spreadsheet ID. Pulled from the URL between /d/ and /edit (e.g. 1AbCdEf...).")]
        private string _spreadsheetId;

        /// <summary>Spreadsheet id configured in the inspector; used by the importer and the Open button.</summary>
        public string SpreadsheetId => _spreadsheetId;

        internal ISheetsHttp Http { get; set; } = new WebRequestSheetsHttp();

        internal Func<string> ApiKeyProvider { get; set; } = () => GoogleCredentials.ApiKey;

        /// <inheritdoc />
        public string Describe()
        {
            return string.IsNullOrEmpty(_spreadsheetId)
                ? "GoogleSheetsDataSource(<unassigned>)"
                : $"GoogleSheetsDataSource({_spreadsheetId})";
        }

        /// <inheritdoc />
        public string GetBrowseUrl()
        {
            return string.IsNullOrEmpty(_spreadsheetId) ? null : string.Format(OPEN_URL_FORMAT, _spreadsheetId);
        }

        /// <inheritdoc />
        public bool TryFetch(string sheetName, ECellValues values, out List<List<string>> rows, out string error)
        {
            rows = null;
            if (string.IsNullOrEmpty(_spreadsheetId))
            {
                error = "GoogleSheetsDataSource has no spreadsheet id assigned.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(sheetName))
            {
                error = "GoogleSheetsDataSource requires a non-empty sheet name for the entry.";
                return false;
            }

            string apiKey = ApiKeyProvider();
            if (string.IsNullOrEmpty(apiKey))
            {
                error = $"No Google Sheets API key. Enter it on the data source inspector or set {GoogleCredentials.API_KEY_ENVIRONMENT_VARIABLE}.";
                return false;
            }

            string sheet = sheetName.Trim();
            HttpResponse response = Http.Get(SheetsApi.ValuesUrl(_spreadsheetId, sheet, values), apiKey);
            bool read = SheetsApi.TryReadValues(response, sheet, out rows, out error);
            error = GoogleCredentials.Mask(error, apiKey);
            return read;
        }
    }
}
