using NUnit.Framework;

namespace GDF.ConfigImport.Tests
{
    /// <summary>
    /// Covers the RFC 4180 subset <see cref="CsvParser"/> supports: quoted cells, embedded commas,
    /// embedded line breaks, escaped quotes, trailing newlines, mixed row widths.
    /// </summary>
    public sealed class CsvParserTests
    {
        [Test]
        public void Parse_PlainTwoByTwo_ReturnsExpectedCells()
        {
            var rows = Parse("a,b\n1,2");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(new[] { "a", "b" }, rows[0].ToArray());
            Assert.AreEqual(new[] { "1", "2" }, rows[1].ToArray());
        }

        [Test]
        public void Parse_QuotedCell_PreservesEmbeddedComma()
        {
            var rows = Parse("name,desc\n\"Pike\",\"Fast, armored\"");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("Fast, armored", rows[1][1]);
        }

        [Test]
        public void Parse_EscapedQuote_IsReturnedAsSingleQuote()
        {
            var rows = Parse("field\n\"She said \"\"hi\"\"\"");
            Assert.AreEqual("She said \"hi\"", rows[1][0]);
        }

        [Test]
        public void Parse_CrlfLineEndings_SplitsRows()
        {
            var rows = Parse("a,b\r\n1,2\r\n3,4\r\n");
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("4", rows[2][1]);
        }

        [Test]
        public void Parse_EmbeddedNewlineInQuotes_StaysOnTheSameRow()
        {
            var rows = Parse("a,b\n\"line1\nline2\",ok");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("line1\nline2", rows[1][0]);
            Assert.AreEqual("ok", rows[1][1]);
        }

        [Test]
        public void Parse_TrailingEmptyLines_AreDiscarded()
        {
            var rows = Parse("a\n1\n\n\n");
            Assert.AreEqual(2, rows.Count);
        }

        [Test]
        public void Parse_ShortRow_PaddedToHeaderWidth()
        {
            var rows = Parse("a,b,c\n1,2");
            Assert.AreEqual(3, rows[1].Count);
            Assert.AreEqual(string.Empty, rows[1][2]);
        }

        [Test]
        public void Parse_LongRow_IsAnErrorWithItsLine()
        {
            Assert.IsFalse(CsvParser.TryParse("a,b\n1,2\n1,2,3,4", out _, out string error));
            StringAssert.Contains("Line 3", error);
        }

        [Test]
        public void Parse_QuoteInsideACell_IsPlainText()
        {
            Assert.IsTrue(CsvParser.TryParse("size,name\n5,5\" screen", out var rows, out string error), error);
            Assert.AreEqual("5\" screen", rows[1][1]);
        }

        [Test]
        public void Parse_NullOrEmpty_ReturnsEmpty()
        {
            Assert.AreEqual(0, Parse(null).Count);
            Assert.AreEqual(0, Parse(string.Empty).Count);
        }

        [Test]
        public void Parse_FileWithoutTerminatingNewline_StillSplitsLastRow()
        {
            var rows = Parse("a,b\n1,2\n3,4");
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("3", rows[2][0]);
        }

        private static System.Collections.Generic.List<System.Collections.Generic.List<string>> Parse(string input)
        {
            Assert.IsTrue(CsvParser.TryParse(input, out var rows, out string error), error);
            return rows;
        }
    }
}
