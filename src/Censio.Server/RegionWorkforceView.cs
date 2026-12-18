namespace Censio.Server;

/// <summary>
/// The workforce of a region as a page shows it.
/// </summary>
public sealed class RegionWorkforceView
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
    /// Gets the shown workforce types.
    /// </summary>
    public required IReadOnlyList<WorkforceType> Types { get; init; }

    /// <summary>
    /// Gets the number of workforce types before the limit.
    /// </summary>
    public required int TypeCount { get; init; }

    /// <summary>
    /// Gets the islands of the region with entries in the latest tick.
    /// </summary>
    public required IReadOnlyList<WorkforceIsland> Islands { get; init; }

    /// <summary>
    /// Gets the drill-down of the selected cell, or <see langword="null"/> for none.
    /// </summary>
    public WorkforceDrillDown? Selected { get; init; }

    #endregion // Properties
}