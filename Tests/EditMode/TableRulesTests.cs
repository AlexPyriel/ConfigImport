using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Header matching, note rows and columns, cell addresses, empty cells and value ranges.</summary>
    public sealed class TableRulesTests
    {
        private ImporterFixture _fixture;
        private RulesRepository _repository;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _fixture = new ImporterFixture();
            _repository = _fixture.Repository<RulesRepository>();
            _fixture.AddSheet("rules", _repository);
        }

        [TearDown]
        public void TearDown() => _fixture.Dispose();

        private ImportResult Import(string csv)
        {
            _fixture.Source.Set("rules", csv);
            return _fixture.Importer.Reload();
        }

        [Test]
        public void SnakeCaseHeader_FillsPrivateCamelCaseField()
        {
            ImportResult result = Import("id,sell_price,level,bonus,chances\na,12,3");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_repository.TryGet("a", out RulesConfig a), Is.True);
            Assert.That(a.SellPrice, Is.EqualTo(12));
        }

        [Test]
        public void TwoHeadersForOneField_Fail()
        {
            ImportResult result = Import("Id,Sell Price,sell_price,Level\na,1,2,3");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("!C1"));
        }

        [Test]
        public void NoteRowAndNoteColumn_AreSkipped()
        {
            ImportResult result = Import("Id,SellPrice,Level,#comment,Bonus,Chances\n# a note row,x,y,z\na,1,2,whatever");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            Assert.That(_repository.Count, Is.EqualTo(1));
        }

        [Test]
        public void BadNumber_ErrorCarriesCellAddress()
        {
            ImportResult result = Import("Id,SellPrice,Level,Bonus,Chances\na,1,2\nb,oops,2");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("!B3"));
        }

        [Test]
        public void EmptyNumber_WithoutOptionalCell_Fails()
        {
            ImportResult result = Import("Id,SellPrice,Level,Bonus,Chances\na,,2");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("!B2"));
        }

        [Test]
        public void EmptyNumber_WithOptionalCell_TakesTheDefault()
        {
            ImportResult result = Import("Id,SellPrice,Bonus,Level,Chances\na,1,,2");

            Assert.That(result.Success, Is.True, ImporterFixture.Describe(result));
            _repository.TryGet("a", out RulesConfig a);
            Assert.That(a.Bonus, Is.EqualTo(7));
        }

        [Test]
        public void NumberOutsideRange_Fails()
        {
            ImportResult result = Import("Id,SellPrice,Level,Bonus,Chances\na,1,101");

            Assert.That(result.Success, Is.False);
            Assert.That(ImporterFixture.Describe(result), Does.Contain("!C2").And.Contain("101"));
        }

        [Test]
        public void ListElementOutsideRange_Fails_InsideRangePasses()
        {
            Assert.That(Import("Id,SellPrice,Level,Chances,Bonus\na,1,2,0.5;1").Success, Is.True);
            Assert.That(Import("Id,SellPrice,Level,Chances,Bonus\na,1,2,0.5;1.5").Success, Is.False);
        }
    }
}
