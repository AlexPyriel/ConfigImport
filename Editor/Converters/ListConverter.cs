using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Converts a delimited string (default separator <c>;</c>) into a <see cref="List{T}"/> of primitives.
    /// Supports <c>int</c>, <c>long</c>, <c>float</c>, <c>double</c>, <c>bool</c>, <c>string</c> and enums (defined
    /// values only). Element type is inferred from the field type at import time. An empty cell is an empty list;
    /// an empty element keeps its position: an empty string for string lists, an error for other types.
    /// </summary>
    [CreateAssetMenu(menuName = "GDF/Config Import/Converter/List", fileName = "ListConverter", order = 3)]
    public sealed class ListConverter : ConfigValueConverter
    {
        [SerializeField]
        [Tooltip("Delimiter between elements inside the cell. Defaults to ';'.")]
        private string _delimiter = ";";

        [SerializeField]
        [Tooltip("Trim whitespace around each element after splitting.")]
        private bool _trimElements = true;

        /// <inheritdoc />
        public override Type TargetType => typeof(IList);

        /// <inheritdoc />
        public override bool TryConvert(Type fieldType, string raw, out object result, out string error)
        {
            result = null;
            error = null;

            if (fieldType == null || !fieldType.IsGenericType || fieldType.GetGenericTypeDefinition() != typeof(List<>))
            {
                error = $"ListConverter expects List<T>, got {fieldType?.FullName ?? "<null>"}.";
                return false;
            }

            Type elementType = fieldType.GetGenericArguments()[0];
            if (!PrimitiveParser.IsPrimitive(elementType))
            {
                error = $"ListConverter supports primitive and enum elements, got {elementType.Name}.";
                return false;
            }

            IList list = (IList)Activator.CreateInstance(fieldType);
            if (string.IsNullOrEmpty(raw))
            {
                result = list;
                return true;
            }

            string delimiter = string.IsNullOrEmpty(_delimiter) ? ";" : _delimiter;
            string[] parts = raw.Split(new[] { delimiter }, StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++)
            {
                string token = _trimElements ? parts[i].Trim() : parts[i];
                if (token.Length == 0 && elementType != typeof(string))
                {
                    error = $"Element {i} is empty; a {elementType.Name} needs a value.";
                    return false;
                }

                if (!PrimitiveParser.TryParse(elementType, token, out object element, out string elementError))
                {
                    error = $"Element '{token}' at index {i}: {elementError}";
                    return false;
                }

                list.Add(element);
            }

            result = list;
            return true;
        }
    }
}
