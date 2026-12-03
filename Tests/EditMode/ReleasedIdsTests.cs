using GDF.ConfigRepository;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Rows that leave a sheet: warnings before a release, errors for released IDs without a tombstone.</summary>
    public sealed class ReleasedIdsTests
    {
        private IdImportScope _scope;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _scope = new IdImportScope();
            _scope.Seed("sword", "lamp");
        }

        [TearDown]
        public void TearDown() => _scope.Dispose();

        [Test]
        public void RemovedId_WithoutSnapshot_IsAWarning()
        {
            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(string.Join(" / ", result.Warnings), Does.Contain("lamp").And.Contain("no released IDs snapshot"));
            Assert.That(_scope.Items.TryGet(new TestItemId("lamp"), out _), Is.False);
        }

        [Test]
        public void ReleasedId_RemovedWithoutTombstone_Fails_AndWritesNothing()
        {
            _scope.Snapshot("sword", "lamp");

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("lamp").And.Contain("released"));
            Assert.That(_scope.Items.TryGet(new TestItemId("lamp"), out _), Is.True);
        }

        [Test]
        public void ReleasedId_RemovedWithTombstone_Passes()
        {
            _scope.Snapshot("sword", "lamp");

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword", "old_id,catalog,kind,target\nlamp,TestItemId,removed,");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_scope.Items.Resolve(new TestItemId("lamp"), out _), Is.EqualTo(EConfigKeyState.Removed));
        }

        [Test]
        public void UnreleasedId_RemovedAfterSnapshot_IsAWarning()
        {
            _scope.Snapshot("sword");

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(string.Join(" / ", result.Warnings), Does.Contain("never released"));
        }

        [Test]
        public void ReleasedId_GoneEarlier_WithoutRowOrTombstone_Fails()
        {
            _scope.Snapshot("sword", "lamp", "torch");

            ImportResult result = _scope.Import("Id,Price,UpgradesTo,Parts\nsword\nlamp");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("TestItemId:torch"));
        }
    }
}
