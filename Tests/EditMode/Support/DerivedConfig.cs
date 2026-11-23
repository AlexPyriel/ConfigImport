namespace GDF.ConfigImport.Tests
{
    /// <summary>Config derived from <see cref="BaseWithPrivateField"/>.</summary>
    [System.Serializable]
    internal sealed class DerivedConfig : BaseWithPrivateField
    {
        public int Own;
    }
}
