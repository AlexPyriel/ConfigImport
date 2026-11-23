namespace GDF.ConfigImport
{
    /// <summary>Which form of a spreadsheet cell a data source returns.</summary>
    public enum ECellValues
    {
        /// <summary>
        /// The calculated value without formatting: <c>0.5</c> for a cell shown as <c>50%</c>. Used for configs, where
        /// numbers must not depend on how a designer formats a column.
        /// </summary>
        Raw = 0,

        /// <summary>The text as the cell shows it: <c>50%</c>. Used for translations, where the shown text is the content.</summary>
        Formatted = 1,
    }
}
