namespace GDF.ConfigImport.Tests
{
    /// <summary>Table row with a manual field, which tables do not allow.</summary>
    [System.Serializable]
    public sealed class ManualRow
    {
        public int Weight;
        [ManualField] public string Note;
    }
}
