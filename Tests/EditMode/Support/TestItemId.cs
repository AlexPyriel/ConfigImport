using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Typed item ID for the import tests.</summary>
    [System.Serializable]
    public sealed class TestItemId : ConfigId<TestItemId>
    {
        public TestItemId(string value) : base(value)
        {
        }
    }
}
