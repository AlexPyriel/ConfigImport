using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Repository checks before the write and the apply step after it.</summary>
    public sealed class ImportHookTests
    {
        private const string TOMBSTONES = "old_id,catalog,kind,target,replace_with\nlamp,TestItemId,removed,,scrap";

        private IdImportScope _scope;
        private HookItemRepository _repository;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _repository = ScriptableObject.CreateInstance<HookItemRepository>();
            _scope = new IdImportScope(_repository);
            _scope.Seed("sword", "lamp");
        }

        [TearDown]
        public void TearDown() => _scope.Dispose();

        [Test]
        public void Check_SeesEntriesRemovedKeysTombstoneColumnsAndCatalog()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword,1\nscrap,2", TOMBSTONES);

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_repository.ValidateCalls, Is.EqualTo(1));
            Assert.That(_repository.EntriesSeen, Is.EqualTo(2));
            Assert.That(_repository.RemovedSeen, Is.EquivalentTo(new[] { "lamp" }));
            Assert.That(_repository.ReplaceWithSeen, Is.EquivalentTo(new[] { "scrap" }));
            Assert.That(_repository.ReplaceWithAddress, Does.EndWith("_tombstones!E2"));
            Assert.That(_repository.SwordInCatalog, Is.True);
        }

        [Test]
        public void CheckError_StopsTheImport_WithAddress_AndSkipsApply()
        {
            _repository.ErrorToReport = "price is wrong";

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword,5\nscrap,2", TOMBSTONES);

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("items!B2: price is wrong"));
            Assert.That(_repository.TryGet(new TestItemId("scrap"), out _), Is.False);
            Assert.That(_repository.ApplyCalls, Is.EqualTo(0));
        }

        [Test]
        public void Apply_RunsOnceAfterTheWrite_AndReadsExtraColumns()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword,1\nscrap,2", TOMBSTONES);

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_repository.ApplyCalls, Is.EqualTo(1));
            Assert.That(_repository.Compensation, Is.EqualTo("scrap"));
        }

        [Test]
        public void DryRun_CallsTheCheck_ButNotApply()
        {
            _scope.Fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nsword,1\nscrap,2");
            _scope.Fixture.Source.Set("_tombstones", TOMBSTONES);

            ImportResult result = _scope.Fixture.Importer.Check();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_repository.ValidateCalls, Is.EqualTo(1));
            Assert.That(_repository.ApplyCalls, Is.EqualTo(0));
        }

        [Test]
        public void AliasChainEndingInRemoval_ReadsExtraColumnsOfTheRemovedRow()
        {
            const string chain = "old_id,catalog,kind,target,replace_with\nsword,TestItemId,alias,lamp,\nlamp,TestItemId,removed,,scrap";

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nscrap,2", chain);

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_repository.ReplaceWithSeen, Is.EqualTo(new[] { "scrap", "scrap" }), "The alias row has no replace_with; its chain ends in lamp's row.");
            Assert.That(_repository.ReplaceWithAddress, Does.EndWith("_tombstones!E3"));
        }
    }
}
