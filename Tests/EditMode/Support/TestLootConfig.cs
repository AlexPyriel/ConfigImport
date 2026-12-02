using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Loot row that refers to an item and to a recipe.</summary>
    [System.Serializable]
    public sealed class TestLootConfig : Config<string>
    {
        public TestItemId Item;
        public TestRecipeId Recipe;
    }
}
