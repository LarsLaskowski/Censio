using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Selects the entries of an island that the pages treat as goods (record 0131).
/// </summary>
internal static class ShownEntries
{
    #region Methods

    /// <summary>
    /// Determines whether an entry is shown as a good; the entry with product GUID 0 is not (record 0131).
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <returns><see langword="true"/> when the entry is shown</returns>
    public static bool IsShown(ContractTickEntry entry)
    {
        return entry.ProductGuid != 0;
    }

    /// <summary>
    /// Gives the entries of an island that are shown.
    /// </summary>
    /// <param name="island">The island</param>
    /// <returns>The shown entries in tick order</returns>
    public static IReadOnlyList<ContractTickEntry> Of(ContractTickIsland island)
    {
        return [.. island.Entries.Where(IsShown)];
    }

    #endregion // Methods
}