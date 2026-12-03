using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Check without writing, the change report, unchanged repositories left alone, and the released IDs snapshot.</summary>
    public sealed class ImportReportTests
    {
        private IdImportScope _scope;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _scope = new IdImportScope();
            _scope.Import("Id,Price,UpgradesTo,Parts\nsword,1\nlamp,2\ntorch,3");
        }

        [TearDown]
        public void TearDown() => _scope.Dispose();

        [Test]
        public void Check_ReportsChanges_AndWritesNothing()
        {
            _scope.Fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nsword,1\nlamp,20\nrope,4");

            ImportResult result = _scope.Fixture.Importer.Check();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(result.DryRun, Is.True);
            RepositoryChanges changes = result.Changes.Single();
            Assert.That(changes.Added, Is.EquivalentTo(new[] { "rope" }));
            Assert.That(changes.Changed, Is.EquivalentTo(new[] { "lamp" }));
            Assert.That(changes.Removed, Is.EquivalentTo(new[] { "torch" }));
            Assert.That(_scope.Items.TryGet(new TestItemId("rope"), out _), Is.False);
            Assert.That(_scope.Items.TryGet(new TestItemId("torch"), out _), Is.True);
        }

        [Test]
        public void SameSheetAgain_ChangesNothing_AndLeavesTheAssetClean()
        {
            EditorUtility.ClearDirty(_scope.Items);

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword,1\nlamp,2\ntorch,3");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(result.Changes, Is.Empty);
            Assert.That(EditorUtility.IsDirty(_scope.Items), Is.False);
        }

        [Test]
        public void Snapshot_RecordsIds_KeepingEarlierOnes_Sorted()
        {
            _scope.Snapshot("ghost");

            ImportResult result = _scope.Fixture.Importer.SnapshotReleasedIds();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(File.ReadAllText(ReleasedIds.PathOf(_scope.Fixture.Importer)),
                Is.EqualTo("TestItemId:ghost\nTestItemId:lamp\nTestItemId:sword\nTestItemId:torch\n"));
        }

        [Test]
        public void Snapshot_OfImporterNotSavedAsAsset_Fails()
        {
            ImporterFixture loose = new ImporterFixture();
            try
            {
                Assert.That(loose.Importer.SnapshotReleasedIds().Success, Is.False);
            }
            finally
            {
                loose.Dispose();
            }
        }
    }
}
