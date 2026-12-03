namespace GDF.ConfigImport.Tests
{
    /// <summary>Settings row with a field filled in the inspector.</summary>
    [System.Serializable]
    public sealed class SettingsRow
    {
        public float Duration;
        [ManualField] public string Note;
    }
}
