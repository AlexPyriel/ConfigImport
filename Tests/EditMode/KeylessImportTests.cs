using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Kit 5: tables and settings as import targets, typed rows for checks, one ID per sheet, one run at a time.</summary>
    public sealed class KeylessImportTests
    {
        private const string FOLDER = "Assets/__ConfigImportKeylessTemp";

        private ImporterFixture _fixture;
        private TestItemRepository _items;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            TestTableCheck.Reset();
            _fixture = new ImporterFixture();
            _items = _fixture.Repository<TestItemRepository>();
            _fixture.Source.Set("items", "Id,Price,UpgradesTo,Parts\nsword\nshotgun");
            _fixture.AddSheet("items", _items);
        }

        [TearDown]
        public void TearDown()
        {
            _fixture.Dispose();
            AssetDatabase.DeleteAsset(FOLDER);
        }

        [Test]
        public void Table_KeepsSheetOrder()
        {
            TestTable table = _fixture.Repository<TestTable>();
            _fixture.Source.Set("weapons", "Weight,Item\n3,shotgun\n1,sword");
            _fixture.AddSheet("weapons", table);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(table[0].Weight, Is.EqualTo(3));
            Assert.That(table[0].Item.Value, Is.EqualTo("shotgun"));
            Assert.That(table[1].Weight, Is.EqualTo(1));
        }

        [Test]
        public void Table_ReferenceToAMissingItem_IsAFailure()
        {
            TestTable table = _fixture.Repository<TestTable>();
            _fixture.Source.Set("weapons", "Weight,Item\n3,shotgn");
            _fixture.AddSheet("weapons", table);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("weapons!B2").And.Contain("shotgn"));
            Assert.That(table.Count, Is.EqualTo(0));
        }

        [Test]
        public void Table_RowCountOutsideTheBounds_IsAFailure()
        {
            _fixture.Source.Set("weapons", "Weight,Item\n1\n2\n3\n4");
            _fixture.AddSheet("weapons", _fixture.Repository<TestTable>());

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("[RowCount]").And.Contain("4"));
        }

        [Test]
        public void Table_WithAManualField_IsAFailure()
        {
            _fixture.Source.Set("rows", "Weight\n1");
            _fixture.AddSheet("rows", _fixture.Repository<ManualRowTable>());

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("'Note'").And.Contain("[ManualField]"));
        }

        [Test]
        public void Settings_TakeExactlyOneRow_AndKeepTheManualField()
        {
            TestSettings settings = _fixture.Repository<TestSettings>();
            settings.Value.Note = "tuned by hand";
            _fixture.AddSheet("raid", settings);

            _fixture.Source.Set("raid", "Duration\n30\n40");
            Assert.That(_fixture.Importer.Reload().Success, Is.False, "Two rows.");

            _fixture.Source.Set("raid", "Duration\n#note\n45");
            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(settings.Value.Duration, Is.EqualTo(45f));
            Assert.That(settings.Value.Note, Is.EqualTo("tuned by hand"));
        }

        [Test]
        public void Check_ReadsTypedRows_FromTheRunAndFromAnAssetOutsideIt()
        {
            if (!AssetDatabase.IsValidFolder(FOLDER))
                AssetDatabase.CreateFolder("Assets", "__ConfigImportKeylessTemp");

            TestSettings settings = ScriptableObject.CreateInstance<TestSettings>();
            ((GDF.ConfigRepository.IConfigRowsImportTarget)settings).TrySetRows(new object[] { new SettingsRow { Duration = 12f } });
            AssetDatabase.CreateAsset(settings, FOLDER + "/Raid.asset");
            _fixture.Source.Set("weapons", "Weight,Item\n3,shotgun\n1,sword");
            _fixture.AddSheet("weapons", _fixture.Repository<TestTable>());

            ImportResult result = _fixture.Importer.Check();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(TestTableCheck.TableRowsSeen, Is.EqualTo(2));
            Assert.That(TestTableCheck.SettingsDurationSeen, Is.EqualTo(12f));
        }

        [Test]
        public void OneIdInTwoSheets_IsAFailure()
        {
            _fixture.Source.Set("more_items", "Id,Price,UpgradesTo,Parts\nsword");
            _fixture.AddSheet("more_items", _fixture.Repository<HookItemRepository>());

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("more_items!A2").And.Contain("already defined").And.Contain("items!A2"));
        }

        [Test]
        public void SecondRunWhileOneIsGoing_IsRefused()
        {
            FieldInfo running = typeof(ConfigImportRunner).GetField("_running", BindingFlags.Static | BindingFlags.NonPublic);
            running.SetValue(null, true);
            try
            {
                ImportResult result = _fixture.Importer.Reload();

                Assert.That(result.Success, Is.False);
                Assert.That(ImporterFixture.Describe(result), Does.Contain("Another config import is running"));
                Assert.That(_items.Count, Is.EqualTo(0));
            }
            finally
            {
                running.SetValue(null, false);
            }
        }
    }
}
