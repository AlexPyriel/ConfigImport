using System.Collections.Generic;
using GDF.ConfigRepository;

namespace GDF.ConfigImport
{
    /// <summary>Forwards the problems repository checks report into the errors and warnings of the run.</summary>
    internal sealed class ImportIssues : IConfigImportIssues
    {
        private readonly List<string> _errors;
        private readonly List<string> _warnings;

        internal ImportIssues(List<string> errors, List<string> warnings)
        {
            _errors = errors;
            _warnings = warnings;
        }

        /// <inheritdoc />
        public void AddError(string address, string message)
        {
            _errors.Add(Format(address, message));
        }

        /// <inheritdoc />
        public void AddWarning(string address, string message)
        {
            _warnings.Add(Format(address, message));
        }

        private static string Format(string address, string message)
        {
            return string.IsNullOrEmpty(address) ? message : $"{address}: {message}";
        }
    }
}
