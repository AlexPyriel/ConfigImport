using System.IO;
using GDF.ConfigRepository;
using UnityEditor;

namespace GDF.ConfigImport.Tests
{
    /// <summary>
    /// An importer saved as an asset in a temporary folder (so it has a released IDs snapshot path), filling an item
    /// repository keyed by typed IDs, with a tombstones tab.
    /// </summary>
    internal sealed class IdImportScope
    {
        private const string FOLDER = "Assets/__ConfigImportIdTemp";

        internal IdImportScope(ConfigRepository<TestItemId, TestItemConfig> repository = null)
        {
            if (!AssetDatabase.IsValidFolder(FOLDER))
                AssetDatabase.CreateFolder("Assets", "__ConfigImportIdTemp");

            Fixture = new ImporterFixture();
            AssetDatabase.CreateAsset(Fixture.Importer, FOLDER + "/Items.asset");
            Items = repository == null ? Fixture.Repository<TestItemRepository>() : Fixture.Track(repository);
            AssetDatabase.CreateAsset(Items, FOLDER + "/ItemsRepository.asset");
            Fixture.AddSheet("items", Items);
            SerializedObject so = new(Fixture.Importer);
            so.FindProperty("_tombstonesSheet").stringValue = "_tombstones";
            so.ApplyModifiedPropertiesWithoutUndo();
            Fixture.Source.Set("_tombstones", "old_id,catalog,kind,target");
        }

        internal ImporterFixture Fixture { get; }

        internal ConfigRepository<TestItemId, TestItemConfig> Items { get; }

        internal IConfigImportTarget Target => Items;

        internal void Seed(params string[] ids)
        {
            foreach (string id in ids)
                Items.TrySet(new TestItemId(id), new TestItemConfig());
        }

        internal void Snapshot(params string[] ids)
        {
            File.WriteAllText(ReleasedIds.PathOf(Fixture.Importer), string.Join("\n", System.Array.ConvertAll(ids, id => "TestItemId:" + id)) + "\n");
        }

        internal ImportResult Import(string items, string tombstones = null)
        {
            Fixture.Source.Set("items", items);
            if (tombstones != null)
                Fixture.Source.Set("_tombstones", tombstones);

            return Fixture.Importer.Reload();
        }

        internal void Dispose()
        {
            Fixture.Dispose();
            AssetDatabase.DeleteAsset(FOLDER);
        }
    }
}
