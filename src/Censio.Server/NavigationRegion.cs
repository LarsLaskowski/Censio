namespace Censio.Server;

/// <summary>
/// A region as the navigation keeps it: its names and GUIDs only.
/// </summary>
public sealed class NavigationRegion : INamedRegion
{
    #region Properties

    /// <summary>
    /// Gets the GUIDs of the sessions of the region.
    /// </summary>
    public required IReadOnlyList<int> SessionGuids { get; init; }

    #endregion // Properties

    #region INamedRegion

    /// <inheritdoc />
    public required int RegionGuid { get; init; }

    /// <inheritdoc />
    public required ShownName Name { get; init; }

    #endregion // INamedRegion
}