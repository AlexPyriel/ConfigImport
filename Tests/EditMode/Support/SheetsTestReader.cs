using System.Collections.Generic;
using NUnit.Framework;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Reads a sheet through the <see cref="IDataSource"/> contract.</summary>
    internal static class SheetsTestReader
    {
        internal static string Cell(IDataSource source, string sheet, int row, int column)
        {
            bool read = source.TryFetch(sheet, ECellValues.Raw, out List<List<string>> rows, out string error);
            Assert.That(read, Is.True, error);
            return rows[row][column];
        }

        internal static bool Fails(IDataSource source, string sheet) => !source.TryFetch(sheet, ECellValues.Raw, out _, out _);
    }
}
