using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Typed recipe ID with no repository, for the "no catalog" case.</summary>
    [System.Serializable]
    public sealed class TestRecipeId : ConfigId<TestRecipeId>
    {
        public TestRecipeId(string value) : base(value)
        {
        }
    }
}
