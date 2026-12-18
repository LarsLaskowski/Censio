namespace Censio.Server;

/// <summary>
/// A row of a region page that names one good on one island.
/// </summary>
public interface IRegionRow
{
    #region Properties

    /// <summary>
    /// Gets the island.
    /// </summary>
    IslandKey Island { get; }

    /// <summary>
    /// Gets the island name.
    /// </summary>
    string IslandName { get; }

    /// <summary>
    /// Gets the name.
    /// </summary>
    ShownName Name { get; }

    /// <summary>
    /// Gets the product GUID.
    /// </summary>
    int ProductGuid { get; }

    #endregion // Properties
}