namespace Censio.Server;

/// <summary>
/// The goods of a selected workforce cell.
/// </summary>
public sealed class WorkforceDrillDown
{
    #region Properties

    /// <summary>
    /// Gets the selected cell.
    /// </summary>
    public required WorkforceCell Cell { get; init; }

    /// <summary>
    /// Gets the workforce name.
    /// </summary>
    public required ShownName WorkforceName { get; init; }

    /// <summary>
    /// Gets the island name.
    /// </summary>
    public required string IslandName { get; init; }

    /// <summary>
    /// Gets the shown rows.
    /// </summary>
    public required IReadOnlyList<WorkforceRow> Rows { get; init; }

    /// <summary>
    /// Gets the number of rows before the limit.
    /// </summary>
    public required int RowCount { get; init; }

    #endregion // Properties
}