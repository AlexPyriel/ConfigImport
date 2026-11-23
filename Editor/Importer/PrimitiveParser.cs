using System;
using System.Globalization;

namespace GDF.ConfigImport
{
    /// <summary>Parses cells into the primitive field types and validated enums, shared by the mapper and the list converter.</summary>
    internal static class PrimitiveParser
    {
        internal static bool IsPrimitive(Type type) =>
            type == typeof(string) || type == typeof(int) || type == typeof(long) || type == typeof(float) ||
            type == typeof(double) || type == typeof(bool) || type.IsEnum;

        /// <summary>Parses a non-empty cell. Enums accept member names and numbers, but only defined values (or defined bits for flags).</summary>
        internal static bool TryParse(Type type, string raw, out object result, out string error)
        {
            error = null;
            result = null;

            if (type == typeof(string))
            {
                result = raw ?? string.Empty;
                return true;
            }

            string text = (raw ?? string.Empty).Trim();
            CultureInfo invariant = CultureInfo.InvariantCulture;

            if (type == typeof(int))
            {
                if (int.TryParse(text, NumberStyles.Integer, invariant, out int value)) { result = value; return true; }
                error = $"Value '{raw}' is not a valid int.";
                return false;
            }

            if (type == typeof(long))
            {
                if (long.TryParse(text, NumberStyles.Integer, invariant, out long value)) { result = value; return true; }
                error = $"Value '{raw}' is not a valid long.";
                return false;
            }

            if (type == typeof(float))
            {
                if (float.TryParse(text, NumberStyles.Float, invariant, out float value)) { result = value; return true; }
                error = $"Value '{raw}' is not a valid float.";
                return false;
            }

            if (type == typeof(double))
            {
                if (double.TryParse(text, NumberStyles.Float, invariant, out double value)) { result = value; return true; }
                error = $"Value '{raw}' is not a valid double.";
                return false;
            }

            if (type == typeof(bool))
            {
                if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) || text == "1") { result = true; return true; }
                if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) || text == "0") { result = false; return true; }
                error = $"Value '{raw}' is not a valid bool.";
                return false;
            }

            if (type.IsEnum)
                return TryParseEnum(type, text, out result, out error);

            error = $"Type {type.Name} is not a primitive and requires a converter.";
            return false;
        }

        private static bool TryParseEnum(Type type, string text, out object result, out string error)
        {
            result = null;
            error = null;
            object parsed;
            try
            {
                parsed = Enum.Parse(type, text, ignoreCase: true);
            }
            catch (Exception)
            {
                error = $"Value '{text}' is not a member of enum {type.Name}.";
                return false;
            }

            bool valid;
            if (type.IsDefined(typeof(FlagsAttribute), false))
            {
                ulong all = 0;
                foreach (object member in Enum.GetValues(type))
                    all |= ToBits(type, member);

                valid = (ToBits(type, parsed) & ~all) == 0;
            }
            else
            {
                valid = Enum.IsDefined(type, parsed);
            }

            if (!valid)
            {
                error = $"Value '{text}' is not a defined value of enum {type.Name}.";
                return false;
            }

            result = parsed;
            return true;
        }

        private static ulong ToBits(Type enumType, object value) =>
            Enum.GetUnderlyingType(enumType) == typeof(ulong)
                ? Convert.ToUInt64(value, CultureInfo.InvariantCulture)
                : unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture));
    }
}
