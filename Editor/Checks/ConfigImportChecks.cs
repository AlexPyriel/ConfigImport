using System;
using System.Collections.Generic;
using UnityEditor;

namespace GDF.ConfigImport
{
    /// <summary>Finds and creates every <see cref="ConfigImportCheck{TAsset}"/> of the project.</summary>
    internal static class ConfigImportChecks
    {
        internal static List<IConfigImportCheck> Create(List<string> errors)
        {
            List<IConfigImportCheck> checks = new List<IConfigImportCheck>();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<IConfigImportCheck>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters)
                    continue;

                if (type.GetConstructor(Type.EmptyTypes) == null)
                {
                    errors.Add($"Import check {type.FullName} needs a public parameterless constructor.");
                    continue;
                }

                try
                {
                    checks.Add((IConfigImportCheck)Activator.CreateInstance(type));
                }
                catch (Exception exception)
                {
                    errors.Add($"Import check {type.FullName} could not be created: {exception.Message}");
                }
            }

            checks.Sort((left, right) => string.CompareOrdinal(left.GetType().FullName, right.GetType().FullName));
            return checks;
        }
    }
}
