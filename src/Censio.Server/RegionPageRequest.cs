namespace Censio.Server;

/// <summary>
/// The region page a read asks for.
/// </summary>
/// <param name="SessionGuid">A session GUID of the region</param>
/// <param name="Page">The page of the region</param>
public sealed record RegionPageRequest(int SessionGuid, RegionPage Page)
{
    #region Properties

    /// <summary>
    /// Gets the selected workforce cell, or <see langword="null"/> for none.
    /// </summary>
    public WorkforceCell? Selected { get; init; }

    /// <summary>
    /// Gets the filter of the rows; only the balance, efficiency and economics pages have one.
    /// </summary>
    public RegionFilter Filter { get; init; } = RegionFilter.None;

    #endregion // Properties
}