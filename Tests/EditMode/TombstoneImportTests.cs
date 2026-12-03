using GDF.ConfigRepository;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Reading the tombstones tab: aliases, chains, removals and their errors.</summary>
    public sealed class TombstoneImportTests
    {
        private const string HEADER = "old_id,catalog,kind,target\n";

        private IdImportScope _scope;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _scope = new IdImportScope();
        }

        [TearDown]
        public void TearDown() => _scope.Dispose();

        [Test]
        public void Alias_ResolvesOldIdToTarget()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\niron_sword", HEADER + "sword,TestItemId,alias,iron_sword");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_scope.Items.Resolve(new TestItemId("sword"), out TestItemId current), Is.EqualTo(EConfigKeyState.Renamed));
            Assert.That(current.Value, Is.EqualTo("iron_sword"));
        }

        [Test]
        public void AliasChain_CollapsesToFinalId()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\niron_sword", HEADER + "sword,TestItemId,alias,blade\nblade,TestItemId,alias,iron_sword");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            _scope.Items.Resolve(new TestItemId("sword"), out TestItemId current);
            Assert.That(current.Value, Is.EqualTo("iron_sword"));
        }

        [Test]
        public void AliasChain_EndingInRemoval_IsRemoved()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\niron_sword", HEADER + "sword,TestItemId,alias,lamp\nlamp,TestItemId,removed,");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_scope.Items.Resolve(new TestItemId("sword"), out _), Is.EqualTo(EConfigKeyState.Removed));
        }

        [Test]
        public void AliasCycle_Fails()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\niron_sword", HEADER + "sword,TestItemId,alias,blade\nblade,TestItemId,alias,sword");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("loops"));
        }

        [Test]
        public void AliasToMissingId_Fails_WithAddress()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\niron_sword", HEADER + "sword,TestItemId,alias,gold_sword");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("_tombstones!D2").And.Contain("gold_sword"));
        }

        [Test]
        public void RetiredIdStillInCatalog_Fails()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword", HEADER + "sword,TestItemId,removed,");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("still exists"));
        }

        [Test]
        public void UnknownCatalog_Fails()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword", HEADER + "lamp,ItemId,removed,");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("_tombstones!B2").And.Contain("TestItemId"));
        }

        [Test]
        public void UnknownKind_Fails()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword", HEADER + "lamp,TestItemId,deleted,");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("_tombstones!C2"));
        }

        [Test]
        public void ExtraColumns_AreAllowed()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword\nscrap", "old_id,catalog,kind,target,replace_with\nlamp,TestItemId,removed,,scrap");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_scope.Items.Resolve(new TestItemId("lamp"), out _), Is.EqualTo(EConfigKeyState.Removed));
        }

        [Test]
        public void DroppedTombstoneRow_ForgetsTheRetiredKey()
        {
            _scope.Import("Id,Price,UpgradesTo,Parts\nsword", HEADER + "lamp,TestItemId,removed,");

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword", HEADER);

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_scope.Items.Resolve(new TestItemId("lamp"), out _), Is.EqualTo(EConfigKeyState.Unknown));
        }
    }
}
