namespace Censio.Server;

/// <summary>
/// The economics of a region as a page shows it.
/// </summary>
public sealed class RegionEconomicsView
{
    #region Properties

    /// <summary>
    /// Gets the region.
    /// </summary>
    public required RegionView Region { get; init; }

    /// <summary>
    /// Gets a value that indicates whether an island of the region has values in the latest tick.
    /// </summary>
    public required bool HasValues { get; init; }

    /// <summary>
    /// Gets the shown rows.
    /// </summary>
    public required IReadOnlyList<EconomicsRow> Rows { get; init; }

    /// <summary>
    /// Gets the number of rows that pass the filter, before the limit.
    /// </summary>
    public required int RowCount { get; init; }

    /// <summary>
    /// Gets the islands of the region with entries in the latest tick that pass the filter.
    /// </summary>
    public required IReadOnlyList<EconomicsIsland> Islands { get; init; }

    /// <summary>
    /// Gets the sums of the region.
    /// </summary>
    public required EconomicsSums Total { get; init; }

    /// <summary>
    /// Gets the filter of the rows and the values it offers.
    /// </summary>
    public required RegionFilterView Filter { get; init; }

    #endregion // Properties
}