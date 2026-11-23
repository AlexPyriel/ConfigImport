using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Regression tests for the import audit (CI-01, 03, 06..10, 14..16, 18).</summary>
    public sealed class ImportAuditTests
    {
        private const string TEMP_FOLDER = "Assets/__ConfigImportAuditTemp";

        private ImporterFixture _fixture;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _fixture = new ImporterFixture();
        }

        [TearDown]
        public void TearDown()
        {
            _fixture.Dispose();
            if (AssetDatabase.IsValidFolder(TEMP_FOLDER))
                AssetDatabase.DeleteAsset(TEMP_FOLDER);
        }

        // CI-01
        [Test]
        public void HeaderOnlySheet_FailsAndKeepsRepository()
        {
            ItemsRepository repository = Seeded();
            _fixture.Source.Set("items", "Id,Hp");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(repository.TryGet("old", out _), Is.True);
        }

        // CI-01
        [Test]
        public void HeaderOnlySheet_AllowedEmpty_ClearsRepository()
        {
            ItemsRepository repository = Seeded();
            _fixture.Source.Set("items", "Id,Hp");
            _fixture.AddSheet("items", repository, allowEmpty: true);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(repository.Count, Is.EqualTo(0));
        }

        // CI-01
        [Test]
        public void ErrorInOneRow_WritesNothing()
        {
            ItemsRepository repository = Seeded();
            _fixture.Source.Set("items", "Id,Hp\na,1\nb,not_a_number");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(repository.Count, Is.EqualTo(1));
            Assert.That(repository.TryGet("a", out _), Is.False);
        }

        // CI-01
        [Test]
        public void FailedImport_LeavesTheAssetFileUntouched()
        {
            if (!AssetDatabase.IsValidFolder(TEMP_FOLDER))
                AssetDatabase.CreateFolder("Assets", "__ConfigImportAuditTemp");
            ItemsRepository repository = ScriptableObject.CreateInstance<ItemsRepository>();
            repository.TrySet("old", new ItemConfig { Hp = 5 });
            string path = TEMP_FOLDER + "/Items.asset";
            AssetDatabase.CreateAsset(repository, path);
            AssetDatabase.SaveAssets();
            byte[] before = File.ReadAllBytes(path);
            _fixture.Source.Set("items", "Id,Hp\na,not_a_number");
            _fixture.AddSheet("items", repository);

            _fixture.Importer.Reload();

            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
        }

        // CI-03
        [Test]
        public void MissingKeyColumn_IsAFailure()
        {
            _fixture.Source.Set("items", "Name,Hp\nPike,1");
            _fixture.AddSheet("items", _fixture.Repository<ItemsRepository>());

            Assert.That(_fixture.Importer.Reload().Success, Is.False);
        }

        // CI-03
        [Test]
        public void UnparsableKey_IsAFailure()
        {
            _fixture.Source.Set("items", "Id,Hp\n,1");
            _fixture.AddSheet("items", _fixture.Repository<ItemsRepository>());

            Assert.That(_fixture.Importer.Reload().Success, Is.False);
        }

        // CI-03
        [Test]
        public void ImporterWithoutSheets_IsAFailure()
        {
            Assert.That(_fixture.Importer.Reload().Success, Is.False);
        }

        // CI-06
        [Test]
        public void UnknownColumn_FailsAndWritesNothing()
        {
            ItemsRepository repository = Seeded();
            _fixture.Source.Set("items", "Id,Hp,Hpp\na,1,2");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(repository.TryGet("a", out _), Is.False);
        }

        // CI-06
        [Test]
        public void NoteColumn_IsIgnored()
        {
            ItemsRepository repository = _fixture.Repository<ItemsRepository>();
            _fixture.Source.Set("items", "Id,Hp,#comment\na,1,balance note");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(repository.TryGet("a", out ItemConfig a) && a.Hp == 1, Is.True);
        }

        // CI-06
        [Test]
        public void PrivateFieldOfBaseClass_IsImported()
        {
            DerivedRepository repository = _fixture.Repository<DerivedRepository>();
            _fixture.Source.Set("derived", "Id,_baseValue,Own\na,7,3");
            _fixture.AddSheet("derived", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(repository.TryGet("a", out DerivedConfig a), Is.True);
            Assert.That(a.BaseValue, Is.EqualTo(7));
            Assert.That(a.Own, Is.EqualTo(3));
        }

        // CI-06
        [Test]
        public void FieldWithoutColumn_KeepsPreviousValue()
        {
            ItemsRepository repository = _fixture.Repository<ItemsRepository>();
            repository.TrySet("a", new ItemConfig { Hp = 5, Speed = 2f, Name = "Hand tuned" });
            _fixture.Source.Set("items", "Id,Hp\na,7");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            repository.TryGet("a", out ItemConfig a);
            Assert.That(a.Hp, Is.EqualTo(7));
            Assert.That(a.Speed, Is.EqualTo(2f));
            Assert.That(a.Name, Is.EqualTo("Hand tuned"));
        }

        // CI-07
        [Test]
        public void EmptyCell_KeepsTheClassDefault()
        {
            DefaultsRepository repository = _fixture.Repository<DefaultsRepository>();
            repository.TrySet("a", new DefaultsConfig { Hp = 1, Speed = 9f, Title = "old" });
            _fixture.Source.Set("defaults", "Id,Hp,Speed,Title\na,,,");
            _fixture.AddSheet("defaults", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            repository.TryGet("a", out DefaultsConfig a);
            Assert.That(a.Hp, Is.EqualTo(100));
            Assert.That(a.Speed, Is.EqualTo(2.5f));
            Assert.That(a.Title, Is.EqualTo(string.Empty));
        }

        // CI-08
        [Test]
        public void DuplicateKey_IsAFailure()
        {
            ItemsRepository repository = Seeded();
            _fixture.Source.Set("items", "Id,Hp\na,1\na,2");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(repository.TryGet("a", out _), Is.False);
        }

        // CI-09
        [Test]
        public void UnclosedQuote_IsAFailure()
        {
            ItemsRepository repository = Seeded();
            _fixture.Source.Set("items", "Id,Name\na,\"oops\nb,x");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("line 2"));
        }

        // CI-09
        [Test]
        public void RowWiderThanHeader_IsAFailure()
        {
            _fixture.Source.Set("items", "Id,Hp\na,1,2");
            _fixture.AddSheet("items", _fixture.Repository<ItemsRepository>());

            Assert.That(_fixture.Importer.Reload().Success, Is.False);
        }

        // CI-14
        [Test]
        public void UndefinedEnumNumber_IsAFailure()
        {
            _fixture.Source.Set("defaults", "Id,Element\na,999");
            _fixture.AddSheet("defaults", _fixture.Repository<DefaultsRepository>());

            Assert.That(_fixture.Importer.Reload().Success, Is.False);
        }

        // CI-14
        [Test]
        public void FlagsEnum_AcceptsCombinationsOfDefinedBits()
        {
            DefaultsRepository repository = _fixture.Repository<DefaultsRepository>();
            _fixture.Source.Set("defaults", "Id,Resist\na,\"Fire, Ice\"\nb,3");
            _fixture.AddSheet("defaults", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            repository.TryGet("a", out DefaultsConfig a);
            Assert.That(a.Resist, Is.EqualTo(EElementFlags.Fire | EElementFlags.Ice));
        }

        // CI-14
        [Test]
        public void UndefinedFlagsBit_IsAFailure()
        {
            _fixture.Source.Set("defaults", "Id,Resist\na,64");
            _fixture.AddSheet("defaults", _fixture.Repository<DefaultsRepository>());

            Assert.That(_fixture.Importer.Reload().Success, Is.False);
        }

        // CI-14
        [Test]
        public void UndefinedEnumNumberInList_IsAFailure()
        {
            ListConverter converter = ScriptableObject.CreateInstance<ListConverter>();
            _fixture.Track(converter);

            Assert.That(converter.TryConvert(typeof(List<EElement>), "Fire;999", out _, out _), Is.False);
        }

        // CI-15
        [Test]
        public void SpacesAroundKeysAndHeaders_AreTrimmed()
        {
            ItemsRepository repository = _fixture.Repository<ItemsRepository>();
            _fixture.Source.Set("items", " Id , Hp \n a ,1");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(repository.TryGet("a", out ItemConfig a) && a.Hp == 1, Is.True);
        }

        // CI-16
        [Test]
        public void EmptyListElement_KeepsItsPosition()
        {
            ListConverter converter = ScriptableObject.CreateInstance<ListConverter>();
            _fixture.Track(converter);

            Assert.That(converter.TryConvert(typeof(List<int>), "1;;3", out _, out _), Is.False, "An empty number has no value.");
            Assert.That(converter.TryConvert(typeof(List<string>), "a;;c", out object words, out _), Is.True);
            Assert.That((List<string>)words, Is.EqualTo(new List<string> { "a", "", "c" }));
        }

        // CI-18
        [Test]
        public void TwoSheetsIntoOneRepository_IsAFailure()
        {
            ItemsRepository repository = Seeded();
            _fixture.Source.Set("items", "Id,Hp\na,1");
            _fixture.Source.Set("more_items", "Id,Hp\nb,2");
            _fixture.AddSheet("items", repository);
            _fixture.AddSheet("more_items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(repository.TryGet("old", out _), Is.True);
        }

        private ItemsRepository Seeded()
        {
            ItemsRepository repository = _fixture.Repository<ItemsRepository>();
            repository.TrySet("old", new ItemConfig { Hp = 5 });
            return repository;
        }
    }
}
