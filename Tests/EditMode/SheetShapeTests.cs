using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Kit 5: every field has a column or is [ManualField], service columns and rows, lists and arrays inline, ranges in the field type.</summary>
    public sealed class SheetShapeTests
    {
        private ImporterFixture _fixture;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _fixture = new ImporterFixture();
        }

        [TearDown]
        public void TearDown() => _fixture.Dispose();

        [Test]
        public void ManualField_KeepsTheInspectorValue()
        {
            ManualRepository repository = _fixture.Repository<ManualRepository>();
            repository.Put("a", new ManualConfig { Hp = 1, Note = "tuned by hand" });
            _fixture.Source.Set("manual", "Id,Hp\na,7\nb,2");
            _fixture.AddSheet("manual", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            repository.TryGet("a", out ManualConfig a);
            repository.TryGet("b", out ManualConfig b);
            Assert.That(a.Hp, Is.EqualTo(7));
            Assert.That(a.Note, Is.EqualTo("tuned by hand"));
            Assert.That(b.Note, Is.EqualTo("default"));
        }

        [Test]
        public void ColumnForAManualField_IsAFailure()
        {
            _fixture.Source.Set("manual", "Id,Hp,Note\na,7,x");
            _fixture.AddSheet("manual", _fixture.Repository<ManualRepository>());

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("manual!C1").And.Contain("[ManualField]"));
        }

        [Test]
        public void ServiceColumnAndRow_AreSkipped()
        {
            ItemsRepository repository = _fixture.Repository<ItemsRepository>();
            _fixture.Source.Set("items", "Id,Hp,_calc,Speed,Name,IsBoss\n_total,9,sum\na,1,zzz");
            _fixture.AddSheet("items", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(repository.Count, Is.EqualTo(1));
            Assert.That(repository.TryGet("a", out ItemConfig a) && a.Hp == 1, Is.True);
        }

        [Test]
        public void ListsAndArrays_AreReadWithoutAConverter()
        {
            CollectionsRepository repository = _fixture.Repository<CollectionsRepository>();
            _fixture.Source.Set("lists", "Id,Numbers,Words,Elements,Parts,Chances,Edge\na,1;2,x;;z,Fire;Ice,,0.1;0.5,0.1");
            _fixture.AddSheet("lists", repository);

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            repository.TryGet("a", out CollectionsConfig a);
            Assert.That(a.Numbers, Is.EqualTo(new List<int> { 1, 2 }));
            Assert.That(a.Words, Is.EqualTo(new[] { "x", "", "z" }));
            Assert.That(a.Elements, Is.EqualTo(new[] { EElement.Fire, EElement.Ice }));
            Assert.That(a.Parts, Is.Empty);
            Assert.That(a.Chances, Is.EqualTo(new[] { 0.1f, 0.5f }));
            Assert.That(a.Edge, Is.EqualTo(0.1f), "A float equal to the range end is inside: the range is compared in the field type.");
        }

        [TestCase("1;;3", "", "", "", "Numbers")]
        [TestCase("", "Fire;999", "", "", "Elements")]
        [TestCase("", "", "0.6", "", "Chances")]
        [TestCase("", "", "", "0.11", "Edge")]
        public void BadListElementOrRange_IsAFailure(string numbers, string elements, string chances, string edge, string field)
        {
            _fixture.Source.Set("lists", $"Id,Numbers,Words,Elements,Parts,Chances,Edge\na,{numbers},,{elements},,{chances},{(edge.Length == 0 ? "0" : edge)}");
            _fixture.AddSheet("lists", _fixture.Repository<CollectionsRepository>());

            ImportResult result = _fixture.Importer.Reload();

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain($"'{field}'"));
        }
    }
}
