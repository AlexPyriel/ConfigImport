using System;
using GDF.ConfigRepository;

namespace GDF.ConfigImport
{
    /// <summary>A typed ID read from a cell that refers to a key of its catalog, kept with the cell address.</summary>
    internal sealed class ConfigIdCell
    {
        internal ConfigIdCell(Type idType, IConfigId id, string address)
        {
            IdType = idType;
            Id = id;
            Address = address;
        }

        internal Type IdType { get; }

        internal IConfigId Id { get; }

        internal string Address { get; }
    }
}
