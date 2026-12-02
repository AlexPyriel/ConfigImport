using System.Collections.Generic;
using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Config for the table and cell rules: a private snake-case-able field, an optional number and ranges.</summary>
    [System.Serializable]
    internal sealed class RulesConfig : Config<string>
    {
        [SerializeField] private int _sellPrice;
        [OptionalCell] public int Bonus = 7;
        [ValueRange(1, 100)] public int Level = 1;
        [ValueRange(0, 1)] public List<float> Chances = new();

        public int SellPrice => _sellPrice;
    }
}
