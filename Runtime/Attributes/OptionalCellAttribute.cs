using System;
using System.Diagnostics;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Lets a number, bool or enum field of a config take an empty cell: the field then gets its default value. Without
    /// it an empty cell of such a field fails the import, so a wiped number never turns into a silent 0. Read by the
    /// importer in the editor only; the attribute is not compiled into player builds.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OptionalCellAttribute : Attribute
    {
    }
}
