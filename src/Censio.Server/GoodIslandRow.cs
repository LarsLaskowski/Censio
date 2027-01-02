namespace Censio.Server;

/// <summary>
/// The first entry of a good on an island.
/// </summary>
public sealed class GoodIslandRow
{
    #region Properties

    /// <summary>
    /// Gets the island key.
    /// </summary>
    public required IslandKey Key { get; init; }

    /// <summary>
    /// Gets the island name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the production.
    /// </summary>
    public required float? Production { get; init; }

    /// <summary>
    /// Gets the consumption.
    /// </summary>
    public required float? Consumption { get; init; }

    /// <summary>
    /// Gets the delta.
    /// </summary>
    public required float? Delta { get; init; }

    /// <summary>
    /// Gets the number of buildings.
    /// </summary>
    public required int Buildings { get; init; }

    /// <summary>
    /// Gets a value that indicates whether the row is a deficit that trade routes cover.
    /// </summary>
    public bool IsCovered { get; init; }

    /// <summary>
    /// Gets a value that indicates whether the row is a deficit that the island's production at full output would meet.
    /// </summary>
    public bool IsSufficientAtFullProduction { get; init; }

    #endregion // Properties
}