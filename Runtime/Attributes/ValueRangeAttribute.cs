using System;
using System.Diagnostics;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Allowed range of a numeric config field (int, long, float, double, or a list or array of them). The importer
    /// compares in the field's own type and rejects the whole import when a cell falls outside the range, so a typo
    /// such as 1000 instead of 100 never reaches the game. Read by the importer in the editor only; the attribute is
    /// not compiled into player builds.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ValueRangeAttribute : Attribute
    {
        /// <summary>Creates the range; both ends are allowed values.</summary>
        /// <param name="min">Smallest allowed value.</param>
        /// <param name="max">Largest allowed value.</param>
        public ValueRangeAttribute(double min, double max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>Smallest allowed value.</summary>
        public double Min { get; }

        /// <summary>Largest allowed value.</summary>
        public double Max { get; }
    }
}
