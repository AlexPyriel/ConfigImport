using System;
using System.Diagnostics;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Allowed number of rows of a sheet imported into a <c>ConfigTable</c>: put it on the table class. An import with
    /// fewer or more rows fails, so a sheet that lost its rows never empties the table. Read by the importer in the
    /// editor only; the attribute is not compiled into player builds.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class RowCountAttribute : Attribute
    {
        /// <summary>Creates the bounds; both are allowed counts.</summary>
        /// <param name="min">Smallest allowed number of rows.</param>
        /// <param name="max">Largest allowed number of rows.</param>
        public RowCountAttribute(int min, int max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>Smallest allowed number of rows.</summary>
        public int Min { get; }

        /// <summary>Largest allowed number of rows.</summary>
        public int Max { get; }
    }
}
