using System;
using System.Collections.Generic;
using System.Reflection;
using GDF.ConfigRepository;

namespace GDF.ConfigImport
{
    /// <summary>Creates typed IDs (<see cref="IConfigId"/>) from cell text through their constructor taking the text.</summary>
    internal static class ConfigIdFactory
    {
        private static readonly Dictionary<Type, ConstructorInfo> Constructors = new Dictionary<Type, ConstructorInfo>();

        internal static bool IsIdType(Type type)
        {
            return type != null && typeof(IConfigId).IsAssignableFrom(type) && !type.IsAbstract;
        }

        internal static bool TryCreate(Type idType, string text, out IConfigId id, out string error)
        {
            id = null;
            error = null;
            if (!Constructors.TryGetValue(idType, out ConstructorInfo constructor))
            {
                constructor = idType.GetConstructor(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(string) }, null);
                Constructors[idType] = constructor;
            }

            if (constructor == null)
            {
                error = $"ID type {idType.Name} needs a constructor taking the ID text.";
                return false;
            }

            id = (IConfigId)constructor.Invoke(new object[] { (text ?? string.Empty).Trim() });
            return true;
        }
    }
}
