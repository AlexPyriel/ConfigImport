using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Repository with typed item ID keys.</summary>
    public sealed class TestItemRepository : ConfigRepository<TestItemId, TestItemConfig>
    {
    }
}
