using System;
using System.Diagnostics;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Marks a config field that is filled in the inspector, not from the sheet: the sheet has no column for it and an
    /// import keeps its current value. Every other serialized field needs a column, so a column deleted from the sheet
    /// fails the import instead of leaving a stale value. Not allowed in the rows of a <c>ConfigTable</c>: they have no
    /// key to find the current value by. Read by the importer in the editor only; the attribute is not compiled into
    /// player builds.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ManualFieldAttribute : Attribute
    {
    }
}
