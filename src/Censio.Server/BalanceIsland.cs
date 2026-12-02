namespace Censio.Server;

/// <summary>
/// An island named in a cell of the balance of a region.
/// </summary>
public sealed class BalanceIsland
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
    /// Gets the delta of the good on the island.
    /// </summary>
    public required float Delta { get; init; }

    #endregion // Properties
}