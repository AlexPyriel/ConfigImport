using System.Collections.Generic;
using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Config with lists and arrays of every inline element kind.</summary>
    [System.Serializable]
    internal sealed class CollectionsConfig : Config<string>
    {
        public List<int> Numbers = new();
        public string[] Words = new string[0];
        public EElement[] Elements = new EElement[0];
        public TestItemId[] Parts = new TestItemId[0];
        [ValueRange(0, 0.5)] public float[] Chances = new float[0];
        [ValueRange(0, 0.1)] public float Edge;
    }
}
