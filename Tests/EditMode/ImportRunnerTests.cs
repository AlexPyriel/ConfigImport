using NUnit.Framework;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>The whole-project run: no importers fails (CI-03), two importers into one repository fail (CI-18).</summary>
    public sealed class ImportRunnerTests
    {
        [Test]
        public void NoImporters_IsAFailure()
        {
            Assert.That(ConfigImportRunner.ReloadAll(new ConfigImporter[0]).Success, Is.False);
        }

        [Test]
        public void TwoImportersIntoOneRepository_FailAndWriteNothing()
        {
            LogAssert.ignoreFailingMessages = true;
            ImporterFixture first = new();
            ImporterFixture second = new();
            try
            {
                ItemsRepository repository = first.Repository<ItemsRepository>();
                repository.Put("old", new ItemConfig { Hp = 5 });
                first.Source.Set("items", "Id,Hp,Speed,Name,IsBoss\na,1");
                second.Source.Set("items", "Id,Hp,Speed,Name,IsBoss\nb,2");
                first.AddSheet("items", repository);
                second.AddSheet("items", repository);

                ImportResult result = ConfigImportRunner.ReloadAll(new[] { first.Importer, second.Importer });

                Assert.That(result.Success, Is.False);
                Assert.That(repository.TryGet("old", out _), Is.True);
            }
            finally
            {
                first.Dispose();
                second.Dispose();
            }
        }

        [Test]
        public void ConfigImporter_AsksForRawValues()
        {
            ImporterFixture fixture = new();
            try
            {
                fixture.Source.Set("items", "Id,Hp,Speed,Name,IsBoss\na,1");
                fixture.AddSheet("items", fixture.Repository<ItemsRepository>());

                fixture.Importer.Reload();

                Assert.That(fixture.Source.LastRequested, Is.EqualTo(ECellValues.Raw));
            }
            finally
            {
                fixture.Dispose();
            }
        }
    }
}
