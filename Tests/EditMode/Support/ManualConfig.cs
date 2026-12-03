using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Config with a field filled in the inspector.</summary>
    [System.Serializable]
    internal sealed class ManualConfig : Config<string>
    {
        public int Hp;
        [ManualField] public string Note = "default";
    }
}
