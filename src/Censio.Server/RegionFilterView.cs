namespace Censio.Server;

/// <summary>
/// The filter of a region page as its view shows it.
/// </summary>
public sealed class RegionFilterView
{
    #region Properties

    /// <summary>
    /// Gets a value that indicates whether the read was filtered.
    /// </summary>
    public required bool IsSet { get; init; }

    /// <summary>
    /// Gets the number of rows without a filter and before the limit.
    /// </summary>
    public required int TotalCount { get; init; }

    /// <summary>
    /// Gets the values the filter fields offer.
    /// </summary>
    public required RegionFilterOptions Options { get; init; }

    #endregion // Properties
}