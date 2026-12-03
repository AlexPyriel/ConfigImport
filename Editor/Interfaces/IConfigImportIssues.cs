namespace GDF.ConfigImport
{
    /// <summary>
    /// Collects the problems a check finds while an import runs. Any error stops the whole import before anything is
    /// written; warnings are reported and the import goes on.
    /// </summary>
    public interface IConfigImportIssues
    {
        /// <summary>Reports a problem that stops the import.</summary>
        /// <param name="address">Where it is, for example <c>Items / items!C12</c>; empty when no cell applies.</param>
        /// <param name="message">What is wrong, in words a designer understands.</param>
        public void AddError(string address, string message);

        /// <summary>Reports a problem that does not stop the import.</summary>
        /// <param name="address">Where it is; empty when no cell applies.</param>
        /// <param name="message">What to look at.</param>
        public void AddWarning(string address, string message);
    }
}
