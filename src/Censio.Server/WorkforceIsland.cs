namespace Censio.Server;

/// <summary>
/// An island of the workforce of a region.
/// </summary>
public sealed class WorkforceIsland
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
    /// Gets the amount per shown workforce type, in the order of the types.
    /// </summary>
    public required IReadOnlyList<long> Amounts { get; init; }

    #endregion // Properties
}