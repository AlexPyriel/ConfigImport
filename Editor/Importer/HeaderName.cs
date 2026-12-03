using System;
using System.Text;

namespace GDF.ConfigImport
{
    /// <summary>
    /// How sheet headers are compared with field names: case, underscores, dashes and spaces are ignored, so
    /// <c>sell_price</c>, <c>Sell Price</c> and the field <c>_sellPrice</c> are one name. A header or a row that starts
    /// with <c>#</c> (a note for people) or <c>_</c> (a service column or row) is not imported.
    /// </summary>
    public static class HeaderName
    {
        /// <summary>Prefix of note columns and note rows, which are not imported.</summary>
        public const string NOTE_PREFIX = "#";

        /// <summary>Prefix of service columns and service rows, which are not imported.</summary>
        public const string SERVICE_PREFIX = "_";

        /// <summary>Reduces a header or a field name to the form headers are compared in.</summary>
        /// <param name="name">Header or field name.</param>
        /// <returns>Lower-case letters and digits only.</returns>
        public static string Normalize(string name)
        {
            StringBuilder text = new StringBuilder();
            foreach (char symbol in name ?? string.Empty)
            {
                if (symbol == '_' || symbol == '-' || char.IsWhiteSpace(symbol))
                    continue;

                text.Append(char.ToLowerInvariant(symbol));
            }

            return text.ToString();
        }

        /// <summary>Whether a header or the first cell of a row marks a note or a service column or row.</summary>
        /// <param name="text">Header or cell text.</param>
        /// <returns><see langword="true"/> when the trimmed text starts with <see cref="NOTE_PREFIX"/> or
        /// <see cref="SERVICE_PREFIX"/>.</returns>
        public static bool IsSkipped(string text)
        {
            string trimmed = (text ?? string.Empty).TrimStart();
            return trimmed.StartsWith(NOTE_PREFIX, StringComparison.Ordinal) || trimmed.StartsWith(SERVICE_PREFIX, StringComparison.Ordinal);
        }
    }
}
