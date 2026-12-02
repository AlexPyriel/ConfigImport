using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Repository of loot rows keyed by string.</summary>
    public sealed class TestLootRepository : ConfigRepository<string, TestLootConfig>
    {
    }
}
