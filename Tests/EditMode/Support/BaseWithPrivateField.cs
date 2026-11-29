using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Base config whose private serialized field must be importable from a derived config.</summary>
    [System.Serializable]
    internal abstract class BaseWithPrivateField : Config<string>
    {
        [SerializeField]
        private int _baseValue;

        public int BaseValue => _baseValue;
    }
}
