namespace GDF.ConfigImport.Tests
{
    /// <summary>Row of a keyless test table, with a reference to an item.</summary>
    [System.Serializable]
    public sealed class TableRow
    {
        public int Weight;
        public TestItemId Item;
    }
}
