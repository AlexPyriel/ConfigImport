using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GDF.ConfigRepository;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Matches sheet columns onto the fields Unity serializes on a config type (public fields and
    /// <see cref="SerializeField"/> fields, including private fields of base classes) and writes parsed cells into
    /// them. Headers match field names the way <see cref="HeaderName"/> compares them. Primitive, enum and typed ID
    /// fields (<see cref="IConfigId"/>) and lists and arrays of any supported element are converted inline; anything
    /// else goes through an <see cref="IConfigValueConverter"/>. Every problem is reported as an error, never as a
    /// silently skipped value: a field without a column is an error unless it has <see cref="ManualFieldAttribute"/>,
    /// an empty number, bool or enum cell is an error unless the field has <see cref="OptionalCellAttribute"/>, and a
    /// number outside <see cref="ValueRangeAttribute"/> is an error.
    /// </summary>
    public static class ReflectionFieldMapper
    {
        /// <summary>Columns whose header starts with this prefix are notes for people and are not imported.</summary>
        public const string NOTE_COLUMN_PREFIX = HeaderName.NOTE_PREFIX;

        /// <summary>Separator of the elements of a list or an array in one cell.</summary>
        public const char LIST_SEPARATOR = ';';

        private const BindingFlags DECLARED_INSTANCE = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        /// <summary>Parses the key cell, trimmed, into the repository key type.</summary>
        /// <param name="keyType">Type of the repository key: string, number, enum or a typed ID.</param>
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

            if (ConfigIdFactory.IsIdType(keyType))
            {
                bool created = ConfigIdFactory.TryCreate(keyType, key, out IConfigId id, out error);
                result = id;
                return created;
            }

            if (!PrimitiveParser.IsPrimitive(keyType))
            {
                error = $"Key type {keyType.Name} is not supported; use a string, number, enum or typed ID key.";
                return false;
            }

            return PrimitiveParser.TryParse(keyType, key, out result, out error);
        }

        /// <summary>Finds the serialized field a header names, searching the config type and its base classes.</summary>
        /// <param name="configType">Config wrapper type.</param>
        /// <param name="name">Header text.</param>
        /// <returns>The field, or <see langword="null"/> when no serialized field matches the header.</returns>
        public static FieldInfo FindField(Type configType, string name)
        {
            CollectFields(configType, null).TryGetValue(HeaderName.Normalize(name), out FieldInfo field);
            return field;
        }

        /// <summary>
        /// Maps every header column except the key column and skipped columns onto a field. A column that matches no
        /// field, two columns that match one field, two fields that one header would match, a serialized field without
        /// a column (unless it has <see cref="ManualFieldAttribute"/>) and a column for a manual field are errors.
        /// </summary>
        /// <param name="configType">Config wrapper type.</param>
        /// <param name="header">Header row.</param>
        /// <param name="keyColumnName">Key column, excluded from the map; <see langword="null"/> for a sheet without keys.</param>
        /// <param name="errors">Receives one message per bad column.</param>
        /// <param name="label">Importer and tab used for cell addresses; without it messages carry no address.</param>
        /// <returns>Pairs of column index and field.</returns>
        public static List<(int ColumnIndex, FieldInfo Field)> BuildFieldMap(
            Type configType,
            IReadOnlyList<string> header,
            string keyColumnName,
            List<string> errors,
            string label = null)
        {
            return BuildFieldMap(configType, header, keyColumnName, errors, label, true);
        }

        internal static List<(int ColumnIndex, FieldInfo Field)> BuildFieldMap(
            Type configType,
            IReadOnlyList<string> header,
            string keyColumnName,
            List<string> errors,
            string label,
            bool allowManual)
        {
            List<(int, FieldInfo)> map = new List<(int, FieldInfo)>();
            Dictionary<string, FieldInfo> fields = CollectFields(configType, errors);
            Dictionary<string, int> seen = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<FieldInfo> mapped = new HashSet<FieldInfo>();
            string key = keyColumnName == null ? null : HeaderName.Normalize(keyColumnName);
            for (int column = 0; column < header.Count; column++)
            {
                string name = (header[column] ?? string.Empty).Trim();
                if (name.Length == 0 || HeaderName.IsSkipped(name))
                    continue;

                string at = label == null ? string.Empty : CellAddress.Of(label, column, 0) + ": ";
                string normalized = HeaderName.Normalize(name);
                if (seen.TryGetValue(normalized, out int first))
                {
                    errors.Add($"{at}Column '{name}' repeats column '{(header[first] ?? string.Empty).Trim()}'.");
                    continue;
                }

                seen[normalized] = column;
                if (normalized == key)
                    continue;

                if (!fields.TryGetValue(normalized, out FieldInfo field))
                {
                    errors.Add($"{at}Column '{name}' matches no serialized field of {configType.Name}. Rename it, or start the header with '{NOTE_COLUMN_PREFIX}' or '{HeaderName.SERVICE_PREFIX}' for a column that is not imported.");
                    continue;
                }

                if (field.IsDefined(typeof(ManualFieldAttribute), true))
                {
                    errors.Add($"{at}Column '{name}' fills field '{field.Name}', which is [ManualField] and filled in the inspector. Remove the column or the attribute.");
                    continue;
                }

                mapped.Add(field);
                map.Add((column, field));
            }

            string where = label == null ? string.Empty : CellAddress.OfRow(label, 0) + ": ";
            foreach (FieldInfo field in fields.Values)
            {
                if (mapped.Contains(field))
                    continue;

                bool manual = field.IsDefined(typeof(ManualFieldAttribute), true);
                if (manual && !allowManual)
                    errors.Add($"{where}Field '{field.Name}' of {configType.Name} is [ManualField], which a table row cannot have: rows have no key, so the value set in the inspector cannot be kept.");
                else if (!manual && !seen.ContainsKey(HeaderName.Normalize(field.Name)))
                    errors.Add($"{where}Field '{field.Name}' of {configType.Name} has no column. Add a column '{field.Name}', or mark the field [ManualField] when it is filled in the inspector.");
            }

            return map;
        }

        /// <summary>
        /// Writes one row into <paramref name="target"/>. An empty string cell is an empty string, an empty typed ID
        /// cell is an empty ID, an empty number, bool or enum cell takes the value of the same field on
        /// <paramref name="defaults"/> only when the field has <see cref="OptionalCellAttribute"/>. Fields without a
        /// column are not touched.
        /// </summary>
        /// <param name="target">Config instance being populated.</param>
        /// <param name="defaults">Fresh instance of the config type supplying the default values.</param>
        /// <param name="row">Row cells; may be shorter than the header.</param>
        /// <param name="fieldMap">Column/field pairs from <see cref="BuildFieldMap"/>.</param>
        /// <param name="converters">Available value converters; may be <see langword="null"/>.</param>
        /// <param name="errors">Receives one message per bad cell.</param>
        /// <param name="addressOf">Returns the address of a cell of this row by column index; without it messages carry no address.</param>
        /// <returns><see langword="true"/> when every cell was written.</returns>
        public static bool PopulateFields(
            object target,
            object defaults,
            IReadOnlyList<string> row,
            List<(int ColumnIndex, FieldInfo Field)> fieldMap,
            IReadOnlyList<IConfigValueConverter> converters,
            List<string> errors,
            Func<int, string> addressOf = null)
        {
            return PopulateFields(target, defaults, row, fieldMap, converters, errors, addressOf, null);
        }

        internal static bool PopulateFields(
            object target,
            object defaults,
            IReadOnlyList<string> row,
            List<(int ColumnIndex, FieldInfo Field)> fieldMap,
            IReadOnlyList<IConfigValueConverter> converters,
            List<string> errors,
            Func<int, string> addressOf,
            List<ConfigIdCell> idCells)
        {
            bool clean = true;
            foreach ((int column, FieldInfo field) in fieldMap)
            {
                string raw = column < row.Count ? row[column] ?? string.Empty : string.Empty;
                string at = addressOf == null ? string.Empty : addressOf(column) + ": ";
                if (!TryConvertCell(field, raw, defaults, converters, out object value, out string error) ||
                    !TryCheckRange(field, raw, value, out error))
                {
                    errors.Add($"{at}Field '{field.Name}' (value '{raw}'): {error}");
                    clean = false;
                    continue;
                }

                try
                {
                    field.SetValue(target, value);
                }
                catch (Exception exception)
                {
                    errors.Add($"{at}Field '{field.Name}' (value '{raw}'): {exception.Message}");
                    clean = false;
                    continue;
                }

                if (idCells != null)
                    CollectIds(field.FieldType, value, addressOf == null ? string.Empty : addressOf(column), idCells);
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
            if (ConfigIdFactory.IsIdType(type))
            {
                bool created = ConfigIdFactory.TryCreate(type, raw, out IConfigId id, out error);
                value = id;
                return created;
            }

            Type element = CollectionElement(type);
            if (element != null)
                return TryParseCollection(type, element, raw, converters, out value, out error);

            if (raw.Trim().Length == 0)
            {
                if (type == typeof(string))
                {
                    value = string.Empty;
                    return true;
                }

                if (PrimitiveParser.IsPrimitive(type) && !field.IsDefined(typeof(OptionalCellAttribute), true))
                {
                    value = null;
                    error = $"The cell is empty; a {type.Name} needs a value. Mark the field [OptionalCell] if an empty cell means its default.";
                    return false;
                }

                value = field.GetValue(defaults);
                return true;
            }

            if (PrimitiveParser.IsPrimitive(type))
                return PrimitiveParser.TryParse(type, raw, out value, out error);

            return TryConvertWithConverter(type, raw, converters, out value, out error);
        }

        private static bool TryConvertWithConverter(Type type, string raw, IReadOnlyList<IConfigValueConverter> converters, out object value, out string error)
        {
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

        private static bool TryParseCollection(
            Type collectionType,
            Type elementType,
            string raw,
            IReadOnlyList<IConfigValueConverter> converters,
            out object value,
            out string error)
        {
            error = null;
            List<object> elements = new List<object>();
            if (raw.Trim().Length > 0)
            {
                string[] parts = raw.Split(LIST_SEPARATOR);
                for (int i = 0; i < parts.Length; i++)
                {
                    string token = parts[i].Trim();
                    if (token.Length == 0 && elementType != typeof(string))
                    {
                        value = null;
                        error = $"Element {i} is empty; a {elementType.Name} needs a value. Remove the extra '{LIST_SEPARATOR}'.";
                        return false;
                    }

                    if (!TryParseElement(elementType, token, converters, out object element, out string elementError))
                    {
                        value = null;
                        error = $"Element '{token}' at index {i}: {elementError}";
                        return false;
                    }

                    elements.Add(element);
                }
            }

            if (collectionType.IsArray)
            {
                Array array = Array.CreateInstance(elementType, elements.Count);
                for (int i = 0; i < elements.Count; i++)
                    array.SetValue(elements[i], i);

                value = array;
                return true;
            }

            IList list = (IList)Activator.CreateInstance(collectionType);
            foreach (object element in elements)
                list.Add(element);

            value = list;
            return true;
        }

        private static bool TryParseElement(Type elementType, string token, IReadOnlyList<IConfigValueConverter> converters, out object element, out string error)
        {
            if (ConfigIdFactory.IsIdType(elementType))
            {
                bool created = ConfigIdFactory.TryCreate(elementType, token, out IConfigId id, out error);
                element = id;
                return created;
            }

            if (PrimitiveParser.IsPrimitive(elementType))
                return PrimitiveParser.TryParse(elementType, token, out element, out error);

            return TryConvertWithConverter(elementType, token, converters, out element, out error);
        }

        private static bool TryCheckRange(FieldInfo field, string raw, object value, out string error)
        {
            error = null;
            ValueRangeAttribute range = field.GetCustomAttribute<ValueRangeAttribute>(true);
            if (range == null || raw.Trim().Length == 0)
                return true;

            if (value is IList list)
            {
                foreach (object element in list)
                {
                    if (!IsInRange(element, range, out error))
                        return false;
                }

                return true;
            }

            return IsInRange(value, range, out error);
        }

        private static bool IsInRange(object value, ValueRangeAttribute range, out string error)
        {
            error = null;
            bool inside;
            switch (value)
            {
                case float number:
                    inside = number >= (float)range.Min && number <= (float)range.Max;
                    break;
                case double number:
                    inside = number >= range.Min && number <= range.Max;
                    break;
                case int number:
                    inside = number >= range.Min && number <= range.Max;
                    break;
                case long number:
                    inside = number >= range.Min && number <= range.Max;
                    break;
                default:
                    error = $"[ValueRange] needs a number field, not {value?.GetType().Name ?? "null"}.";
                    return false;
            }

            if (inside)
                return true;

            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            error = $"{text} is outside the allowed range {range.Min.ToString(CultureInfo.InvariantCulture)}…{range.Max.ToString(CultureInfo.InvariantCulture)}.";
            return false;
        }

        private static void CollectIds(Type fieldType, object value, string address, List<ConfigIdCell> idCells)
        {
            if (value is IConfigId id)
            {
                if (!id.IsEmpty)
                    idCells.Add(new ConfigIdCell(fieldType, id, address));

                return;
            }

            Type element = CollectionElement(fieldType);
            if (element == null || !ConfigIdFactory.IsIdType(element) || value is not IList list)
                return;

            foreach (object item in list)
            {
                if (item is IConfigId listed && !listed.IsEmpty)
                    idCells.Add(new ConfigIdCell(element, listed, address));
            }
        }

        private static Type CollectionElement(Type type)
        {
            if (type.IsArray && type.GetArrayRank() == 1)
                return type.GetElementType();

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                return type.GetGenericArguments()[0];

            return null;
        }

        private static Dictionary<string, FieldInfo> CollectFields(Type configType, List<string> errors)
        {
            Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);
            for (Type type = configType; type != null && type != typeof(object); type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Config<>))
                    break;

                foreach (FieldInfo field in type.GetFields(DECLARED_INSTANCE))
                {
                    if (!IsSerialized(field))
                        continue;

                    string normalized = HeaderName.Normalize(field.Name);
                    if (fields.TryGetValue(normalized, out FieldInfo other))
                    {
                        errors?.Add($"Fields '{other.Name}' and '{field.Name}' of {configType.Name} match the same header; rename one of them.");
                        continue;
                    }

                    fields[normalized] = field;
                }
            }

            return fields;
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
