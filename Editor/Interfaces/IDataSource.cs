using System.Collections.Generic;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Source of tabular data for the importers. A data source resolves a sheet name into rows of cells; the first
    /// row is the header. Implementations may hit the network (Google Sheets), the file system (local CSV) or any
    /// other store.
    /// </summary>
    public interface IDataSource
    {
        /// <summary>
        /// Human-readable identifier of the backing document shown in logs and error messages.
        /// For a Google spreadsheet this is the spreadsheet id; for local files — the source asset.
        /// </summary>
        /// <returns>Short description.</returns>
        public string Describe();

        /// <summary>
        /// Returns a URL that opens the data source in the default system browser, or <see langword="null"/>
        /// when the data source has no browseable representation (e.g. local files). The inspector
        /// uses this to render an "Open in browser" button.
        /// </summary>
        /// <returns>URL or <see langword="null"/>.</returns>
        public string GetBrowseUrl();

        /// <summary>
        /// Reads every row of one sheet. An unknown sheet name is an error, never another sheet.
        /// </summary>
        /// <param name="sheetName">Sheet name from the importer entry.</param>
        /// <param name="values">Whether cells come raw (configs) or as displayed (translations); sources without formatting ignore it.</param>
        /// <param name="rows">Rows on success, header first; rows may be shorter than the header. <see langword="null"/> on failure.</param>
        /// <param name="error">Human-readable error on failure; <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the sheet was read.</returns>
        public bool TryFetch(string sheetName, ECellValues values, out List<List<string>> rows, out string error);
    }
}
