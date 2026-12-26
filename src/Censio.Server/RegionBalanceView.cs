namespace Censio.Server;

/// <summary>
/// The balance of a region as a page shows it.
/// </summary>
public sealed class RegionBalanceView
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
    public required IReadOnlyList<BalanceRow> Rows { get; init; }

    /// <summary>
    /// Gets the number of listed goods that pass the filter, before the limit.
    /// </summary>
    public required int RowCount { get; init; }

    /// <summary>
    /// Gets the filter of the rows and the values it offers.
    /// </summary>
    public required RegionFilterView Filter { get; init; }

    #endregion // Properties
}