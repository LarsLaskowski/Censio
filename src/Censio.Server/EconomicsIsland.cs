namespace Censio.Server;

/// <summary>
/// An island of the economics of a region.
/// </summary>
public sealed class EconomicsIsland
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
    /// Gets the sums of the island.
    /// </summary>
    public required EconomicsSums Sums { get; init; }

    #endregion // Properties
}