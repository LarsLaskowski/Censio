namespace Censio.Server;

/// <summary>
/// An island of the efficiency of a region.
/// </summary>
public sealed class EfficiencyIsland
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
    /// Gets the productivity of the island, or <see langword="null"/> when none is defined.
    /// </summary>
    public required double? Productivity { get; init; }

    #endregion // Properties
}