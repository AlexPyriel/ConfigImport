namespace GDF.ConfigImport
{
    /// <summary>
    /// One row of a <c>_tombstones</c> tab as a check sees it. Besides the four columns the importer reads, a game may
    /// add its own (for example what a player gets for a removed item) and read them here. For an alias chain that ends
    /// in a removed ID, the extra columns are read from that final removed row.
    /// </summary>
    public interface IConfigImportTombstone
    {
        /// <summary>The retired ID.</summary>
        public string OldId { get; }

        /// <summary>Name of the ID type of the catalog, for example <c>ItemId</c>.</summary>
        public string Catalog { get; }

        /// <summary><see langword="true"/> for a removed ID; <see langword="false"/> for a renamed one.</summary>
        public bool IsRemoved { get; }

        /// <summary>Final ID of a renamed ID, with rename chains collapsed; empty for a removed ID.</summary>
        public string Target { get; }

        /// <summary>Text of any column of the row, trimmed; of the final removed row for a chain that ends in one.</summary>
        /// <param name="column">Header, compared the way the importer matches headers.</param>
        /// <returns>The cell text; empty when the tab has no such column.</returns>
        public string Cell(string column);

        /// <summary>Address of the cell that <see cref="Cell"/> reads, for example <c>Items / _tombstones!E4</c>.</summary>
        /// <param name="column">Header, compared the way the importer matches headers.</param>
        /// <returns>The cell address; the row address when the tab has no such column.</returns>
        public string AddressOf(string column);
    }
}
