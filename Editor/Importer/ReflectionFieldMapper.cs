using System;
using System.Collections.Generic;
using System.Reflection;
using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Matches sheet columns onto the fields Unity serializes on a config type (public fields and
    /// <see cref="SerializeField"/> fields, including private fields of base classes) and writes parsed cells into
    /// them. Primitive and enum fields are converted inline; anything else goes through an
    /// <see cref="IConfigValueConverter"/>. Every problem is reported as an error, never as a silently skipped value.
    /// </summary>
    public static class ReflectionFieldMapper
    {
        /// <summary>Columns whose header starts with this prefix are notes for people and are not imported.</summary>
        public const string NOTE_COLUMN_PREFIX = "#";

        private const BindingFlags DECLARED_INSTANCE = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        /// <summary>Parses the key cell, trimmed, into the repository key type.</summary>
        /// <param name="keyType">Type of the repository key.</param>
        /// <param name="rawKey">Raw cell holding the key.</param>
        /// <param name="result">Boxed parsed key on success.</param>
        /// <param name="error">Human-readable error on failure.</param>
        /// <returns><see langword="true"/> on success.</returns>
        public static bool TryParseKey(Type keyType, string rawKey, out object result, out string error)
        {
            result = null;
            if (keyType == null)
            {
                error = "Key type is null.";
                return false;
            }

            string key = rawKey?.Trim();
            if (string.IsNullOrEmpty(key))
            {
                error = "Key cell is empty.";
                return false;
            }

            if (!PrimitiveParser.IsPrimitive(keyType))
            {
                error = $"Key type {keyType.Name} is not supported; use a string, number or enum key.";
                return false;
            }

            return PrimitiveParser.TryParse(keyType, key, out result, out error);
        }

        /// <summary>Finds the serialized field named like a column, searching the config type and its base classes.</summary>
        /// <param name="configType">Config wrapper type.</param>
        /// <param name="name">Column name, already trimmed.</param>
        /// <returns>The field, or <see langword="null"/> when the type has no serialized field with that name.</returns>
        public static FieldInfo FindField(Type configType, string name)
        {
            for (Type type = configType; type != null && type != typeof(object); type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Config<>))
                    break;

                foreach (FieldInfo field in type.GetFields(DECLARED_INSTANCE))
                {
                    if (field.Name == name && IsSerialized(field))
                        return field;
                }
            }

            return null;
        }

        /// <summary>
        /// Maps every header column except the key column and note columns onto a field. A column that matches no
        /// field, or a repeated column, is an error.
        /// </summary>
        /// <param name="configType">Config wrapper type.</param>
        /// <param name="header">Header row.</param>
        /// <param name="keyColumnName">Key column, excluded from the map.</param>
        /// <param name="errors">Receives one message per bad column.</param>
        /// <returns>Pairs of column index and field.</returns>
        public static List<(int ColumnIndex, FieldInfo Field)> BuildFieldMap(Type configType, IReadOnlyList<string> header, string keyColumnName, List<string> errors)
        {
            List<(int, FieldInfo)> map = new List<(int, FieldInfo)>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int column = 0; column < header.Count; column++)
            {
                string name = (header[column] ?? string.Empty).Trim();
                if (name.Length == 0 || name.StartsWith(NOTE_COLUMN_PREFIX, StringComparison.Ordinal))
                    continue;

                if (!seen.Add(name))
                {
                    errors.Add($"Column '{name}' appears twice.");
                    continue;
                }

                if (name == keyColumnName)
                    continue;

                FieldInfo field = FindField(configType, name);
                if (field == null)
                {
                    errors.Add($"Column '{name}' matches no serialized field of {configType.Name}. Rename it, or start the header with '{NOTE_COLUMN_PREFIX}' for a note column.");
                    continue;
                }

                map.Add((column, field));
            }

            return map;
        }

        /// <summary>
        /// Writes one row into <paramref name="target"/>. An empty cell takes the value of the same field on
        /// <paramref name="defaults"/> (a fresh instance, so field initializers apply); an empty string cell is an
        /// empty string. Fields without a column are not touched.
        /// </summary>
        /// <param name="target">Config instance being populated.</param>
        /// <param name="defaults">Fresh instance of the config type supplying the default values.</param>
        /// <param name="row">Row cells; may be shorter than the header.</param>
        /// <param name="fieldMap">Column/field pairs from <see cref="BuildFieldMap"/>.</param>
        /// <param name="converters">Available value converters; may be <see langword="null"/>.</param>
        /// <param name="errors">Receives one message per bad cell.</param>
        /// <returns><see langword="true"/> when every cell was written.</returns>
        public static bool PopulateFields(
            object target,
            object defaults,
            IReadOnlyList<string> row,
            List<(int ColumnIndex, FieldInfo Field)> fieldMap,
            IReadOnlyList<IConfigValueConverter> converters,
            List<string> errors)
        {
            bool clean = true;
            foreach ((int column, FieldInfo field) in fieldMap)
            {
                string raw = column < row.Count ? row[column] ?? string.Empty : string.Empty;
                if (!TryConvertCell(field, raw, defaults, converters, out object value, out string error))
                {
                    errors.Add($"Field '{field.Name}' (value '{raw}'): {error}");
                    clean = false;
                    continue;
                }

                try
                {
                    field.SetValue(target, value);
                }
                catch (Exception exception)
                {
                    errors.Add($"Field '{field.Name}' (value '{raw}'): {exception.Message}");
                    clean = false;
                }
            }

            return clean;
        }

        private static bool TryConvertCell(
            FieldInfo field,
            string raw,
            object defaults,
            IReadOnlyList<IConfigValueConverter> converters,
            out object value,
            out string error)
        {
            Type type = field.FieldType;
            error = null;

            if (raw.Length == 0)
            {
                value = type == typeof(string) ? string.Empty : field.GetValue(defaults);
                return true;
            }

            if (PrimitiveParser.IsPrimitive(type))
                return PrimitiveParser.TryParse(type, raw, out value, out error);

            value = null;
            IConfigValueConverter converter = PickConverter(converters, type);
            if (converter == null)
            {
                error = $"No converter is registered for type {type.Name}.";
                return false;
            }

            try
            {
                if (!converter.TryConvert(type, raw, out value, out error))
                    return false;
            }
            catch (Exception exception)
            {
                error = $"{converter.GetType().Name} threw: {exception.Message}";
                return false;
            }

            if (value != null && !type.IsInstanceOfType(value))
            {
                error = $"{converter.GetType().Name} returned {value.GetType().Name}, which does not fit {type.Name}.";
                return false;
            }

            return true;
        }

        private static IConfigValueConverter PickConverter(IReadOnlyList<IConfigValueConverter> converters, Type fieldType)
        {
            if (converters == null)
                return null;

            foreach (IConfigValueConverter candidate in converters)
                if (candidate != null && candidate.TargetType == fieldType)
                    return candidate;

            foreach (IConfigValueConverter candidate in converters)
                if (candidate != null && candidate.TargetType != null && candidate.TargetType.IsAssignableFrom(fieldType))
                    return candidate;

            return null;
        }

        private static bool IsSerialized(FieldInfo field) =>
            !field.IsStatic && !field.IsInitOnly && !field.IsNotSerialized &&
            (field.IsPublic || field.IsDefined(typeof(SerializeField), true));
    }
}
