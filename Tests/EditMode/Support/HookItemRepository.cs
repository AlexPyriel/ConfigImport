using System.Collections.Generic;
using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Item repository whose import checks are scripted by the tests and record what they saw.</summary>
    public sealed class HookItemRepository : ConfigRepository<TestItemId, TestItemConfig>
    {
        public string ErrorToReport;
        public int ValidateCalls;
        public int ApplyCalls;
        public int EntriesSeen;
        public readonly List<string> RemovedSeen = new();
        public readonly List<string> ReplaceWithSeen = new();
        public string ReplaceWithAddress;
        public bool SwordInCatalog;
        public string Compensation;

        protected override void EditorValidateImport(IConfigImportBatch batch, IConfigImportIssues issues)
        {
            ValidateCalls++;
            batch.TryGetSheet(this, out IConfigImportSheet sheet);
            EntriesSeen = sheet.Entries.Count;
            foreach (object key in sheet.RemovedKeys)
                RemovedSeen.Add(key.ToString());

            foreach (IConfigImportTombstone tombstone in batch.Tombstones)
            {
                ReplaceWithSeen.Add(tombstone.Cell("replace_with"));
                ReplaceWithAddress = tombstone.AddressOf("replace_with");
            }

            SwordInCatalog = batch.Contains(new TestItemId("sword"));
            if (ErrorToReport != null)
                issues.AddError(sheet.AddressOf(new TestItemId("sword"), "price"), ErrorToReport);
        }

        protected override void EditorApplyImport(IConfigImportBatch batch)
        {
            ApplyCalls++;
            Compensation = batch.Tombstones.Count > 0 ? batch.Tombstones[0].Cell("replace_with") : null;
        }
    }
}
