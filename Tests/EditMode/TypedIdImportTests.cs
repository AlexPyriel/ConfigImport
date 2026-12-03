using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Typed ID keys, their format, and references from ID fields and ID lists.</summary>
    public sealed class TypedIdImportTests
    {
        private ImporterFixture _fixture;
        private TestItemRepository _items;
        private TestLootRepository _loot;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _fixture = new ImporterFixture();
            _items = _fixture.Repository<TestItemRepository>();
            _loot = _fixture.Repository<TestLootRepository>();
            _fixture.AddSheet("items", _items);
            _fixture.AddSheet("loot", _loot);
            _fixture.Source.Set("loot", "Id,Item,Recipe\nchest,sword,");
        }

        [TearDown]
        public void TearDown() => _fixture.Dispose();

        [Test]
        public void IdKeys_AreImported_AndFoundByEqualId()
        {
            _fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nsword,10,,\nsword_2,20,,");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_items.TryGet(new TestItemId("sword"), out TestItemConfig sword), Is.True);
            Assert.That(sword.Price, Is.EqualTo(10));
            Assert.That(sword.UpgradesTo.IsEmpty, Is.True);
        }

        [Test]
        public void KeyOutsideIdFormat_Fails_WithAddress()
        {
            _fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nSword,10");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("items!A2").And.Contain("Sword"));
        }

        [Test]
        public void CustomIdPattern_AcceptsItsFormat()
        {
            SerializedObject so = new(_fixture.Importer);
            so.FindProperty("_idPattern").stringValue = "^[A-Za-z_]+$";
            so.ApplyModifiedPropertiesWithoutUndo();
            _fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nSword,10\nsword,1");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
        }

        [Test]
        public void References_ToKeysOfThisRun_Pass()
        {
            _fixture.Source.Set("items", "Id,UpgradesTo,Parts,Price\nsword,sword_2,hilt;blade\nsword_2,,\nhilt,,\nblade,,");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            _items.TryGet(new TestItemId("sword"), out TestItemConfig sword);
            Assert.That(sword.UpgradesTo.Value, Is.EqualTo("sword_2"));
            Assert.That(sword.Parts.Count, Is.EqualTo(2));
        }

        [Test]
        public void MissingReference_Fails_WithAddress_AndWritesNothing()
        {
            _fixture.Source.Set("items", "Id,UpgradesTo,Price,Parts\nsword,gold_sword");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("items!B2").And.Contain("gold_sword"));
            Assert.That(_items.Count, Is.EqualTo(0));
        }

        [Test]
        public void MissingReference_InList_Fails()
        {
            _fixture.Source.Set("items", "Id,Parts,Price,UpgradesTo\nsword,hilt;ghost\nhilt,");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("ghost"));
        }

        [Test]
        public void ReferenceFromAnotherSheet_IsChecked()
        {
            _fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nlamp");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("loot!B2").And.Contain("sword"));
        }

        [Test]
        public void ReferenceToCatalogWithoutRepository_Fails()
        {
            _fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nsword");
            _fixture.Source.Set("loot", "Id,Item,Recipe\nchest,sword,bread");

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("TestRecipeId"));
        }
    }
}
