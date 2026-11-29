using GDF.ConfigRepository;
using UnityEngine.AddressableAssets;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Config with a typed asset reference.</summary>
    [System.Serializable]
    internal sealed class ReferenceConfig : Config<string>
    {
        public AssetReferenceGameObject Prefab;
    }
}
