using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Keyless table of one to three rows.</summary>
    [RowCount(1, 3)]
    public sealed class TestTable : ConfigTable<TableRow>
    {
    }
}
