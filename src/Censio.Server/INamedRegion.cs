namespace Censio.Server;

/// <summary>
/// A region that has a name to be shown and ordered by.
/// </summary>
public interface INamedRegion
{
    #region Properties

    /// <summary>
    /// Gets the region GUID.
    /// </summary>
    int RegionGuid { get; }

    /// <summary>
    /// Gets the name.
    /// </summary>
    ShownName Name { get; }

    #endregion // Properties
}