using System.Collections.Generic;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Import check of <see cref="TestTable"/>: records the typed rows it can read.</summary>
    public sealed class TestTableCheck : ConfigImportCheck<TestTable>
    {
        internal static int TableRowsSeen = -1;
        internal static float SettingsDurationSeen = -1f;

        internal static void Reset()
        {
            TableRowsSeen = -1;
            SettingsDurationSeen = -1f;
        }

        protected override void Validate(TestTable asset, IConfigImportBatch batch, IConfigImportIssues issues)
        {
            if (batch.TryGetConfigs(out IReadOnlyList<TableRow> rows))
                TableRowsSeen = rows.Count;

            if (batch.TryGetConfigs(out IReadOnlyList<SettingsRow> settings))
                SettingsDurationSeen = settings[0].Duration;
        }
    }
}
