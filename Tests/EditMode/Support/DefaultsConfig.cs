using System.Collections.Generic;
using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Config with field initializers, an enum, flags and a list.</summary>
    [System.Serializable]
    internal sealed class DefaultsConfig : Config<string>
    {
        public int Hp = 100;
        public float Speed = 2.5f;
        public string Title = "untitled";
        public EElement Element = EElement.Fire;
        public EElementFlags Resist;
        public List<int> Numbers = new();
        public List<string> Words = new();
    }
}
