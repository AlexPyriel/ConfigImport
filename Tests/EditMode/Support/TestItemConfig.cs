using System.Collections.Generic;
using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Item keyed by a typed ID, referring to other items.</summary>
    [System.Serializable]
    public sealed class TestItemConfig : Config<TestItemId>
    {
        [OptionalCell] public int Price;
        public TestItemId UpgradesTo;
        public List<TestItemId> Parts = new();
    }
}
