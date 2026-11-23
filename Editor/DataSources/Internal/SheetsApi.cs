using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Google Sheets API v4 <c>spreadsheets.values.get</c>: builds the request for one tab by name and turns the
    /// JSON reply into rows. An unknown tab is an error (the API refuses the range), never another tab.
    /// </summary>
    internal static class SheetsApi
    {
        private const string VALUES_URL = "https://sheets.googleapis.com/v4/spreadsheets/{0}/values/{1}?majorDimension=ROWS&valueRenderOption={2}";

        internal static string ValuesUrl(string spreadsheetId, string sheetName, ECellValues values, string apiKey)
        {
            string url = string.Format(
                VALUES_URL,
                Uri.EscapeDataString(spreadsheetId),
                Uri.EscapeDataString(QuoteSheet(sheetName)),
                values == ECellValues.Raw ? "UNFORMATTED_VALUE" : "FORMATTED_VALUE");
            return apiKey == null ? url : url + "&key=" + Uri.EscapeDataString(apiKey);
        }

        // A1 notation: a tab name in single quotes, inner quotes doubled.
        internal static string QuoteSheet(string sheetName) => "'" + sheetName.Replace("'", "''") + "'";

        internal static bool TryReadValues(HttpResponse response, string sheetName, out List<List<string>> rows, out string error)
        {
            rows = null;
            if (response.Status == 0)
            {
                error = $"Could not reach Google Sheets: {response.TransportError}";
                return false;
            }

            if (response.Status != 200)
            {
                string message = ErrorMessage(response.Body);
                error = response.Status == 400 && message.IndexOf("Unable to parse range", StringComparison.OrdinalIgnoreCase) >= 0
                    ? $"Sheet '{sheetName}' does not exist in the spreadsheet."
                    : $"Google Sheets API returned {response.Status}: {message}";
                return false;
            }

            JObject reply;
            try
            {
                reply = JObject.Parse(response.Body ?? string.Empty);
            }
            catch (Exception exception)
            {
                error = $"Google Sheets API returned an unreadable reply: {exception.Message}";
                return false;
            }

            string range = (string)reply["range"] ?? string.Empty;
            if (!string.Equals(SheetOfRange(range), sheetName, StringComparison.Ordinal))
            {
                error = $"Google Sheets API returned range '{range}' for sheet '{sheetName}'.";
                return false;
            }

            rows = new List<List<string>>();
            if (reply["values"] is JArray values)
            {
                foreach (JToken rowToken in values)
                {
                    List<string> row = new List<string>();
                    if (rowToken is JArray cells)
                        foreach (JToken cell in cells)
                            row.Add(CellText(cell));

                    rows.Add(row);
                }
            }

            error = null;
            return true;
        }

        internal static string ErrorMessage(string body)
        {
            try
            {
                JObject reply = JObject.Parse(body ?? string.Empty);
                return (string)reply["error"]?["message"] ?? (string)reply["error_description"] ?? (string)reply["error"] ?? body;
            }
            catch (Exception)
            {
                return body ?? string.Empty;
            }
        }

        private static string SheetOfRange(string range)
        {
            int bang = range.LastIndexOf('!');
            string sheet = bang >= 0 ? range.Substring(0, bang) : range;
            if (sheet.Length >= 2 && sheet[0] == '\'' && sheet[sheet.Length - 1] == '\'')
                sheet = sheet.Substring(1, sheet.Length - 2).Replace("''", "'");

            return sheet;
        }

        private static string CellText(JToken cell)
        {
            switch (cell.Type)
            {
                case JTokenType.Null:
                case JTokenType.Undefined:
                    return string.Empty;
                case JTokenType.Integer:
                    return Convert.ToString(((JValue)cell).Value, CultureInfo.InvariantCulture);
                case JTokenType.Float:
                    return ((double)cell).ToString("R", CultureInfo.InvariantCulture);
                case JTokenType.Boolean:
                    return (bool)cell ? "true" : "false";
                default:
                    return (string)cell ?? string.Empty;
            }
        }
    }
}
