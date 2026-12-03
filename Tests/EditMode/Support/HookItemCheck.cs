namespace GDF.ConfigImport.Tests
{
    /// <summary>Import check of <see cref="HookItemRepository"/>: records the batch on the asset and reports a set error.</summary>
    public sealed class HookItemCheck : ConfigImportCheck<HookItemRepository>
    {
        protected override void Validate(HookItemRepository asset, IConfigImportBatch batch, IConfigImportIssues issues)
        {
            asset.ValidateCalls++;
            batch.TryGetSheet(asset, out IConfigImportSheet sheet);
            asset.EntriesSeen = sheet.Entries.Count;
            foreach (object key in sheet.RemovedKeys)
                asset.RemovedSeen.Add(key.ToString());

            foreach (IConfigImportTombstone tombstone in batch.Tombstones)
            {
                asset.ReplaceWithSeen.Add(tombstone.Cell("replace_with"));
                asset.ReplaceWithAddress = tombstone.AddressOf("replace_with");
            }

            asset.SwordInCatalog = batch.Contains(new TestItemId("sword"));
            if (asset.ErrorToReport != null)
                issues.AddError(sheet.AddressOf(new TestItemId("sword"), "price"), asset.ErrorToReport);
        }

        protected override void Apply(HookItemRepository asset, IConfigImportBatch batch)
        {
            asset.ApplyCalls++;
            asset.Compensation = batch.Tombstones.Count > 0 ? batch.Tombstones[0].Cell("replace_with") : null;
        }
    }
}
