namespace Censio.Server;

/// <summary>
/// A row of the economics of a region: one product on one island.
/// </summary>
public sealed class EconomicsRow : IRegionRow
{
    #region Properties

    /// <summary>
    /// Gets the icon reference, or <see langword="null"/> when there is none or it is not stored.
    /// </summary>
    public required string? IconReference { get; init; }

    /// <summary>
    /// Gets the maintenance.
    /// </summary>
    public required int Maintenance { get; init; }

    /// <summary>
    /// Gets the income, or <see langword="null"/> for no value.
    /// </summary>
    public required float? Income { get; init; }

    /// <summary>
    /// Gets the profit as the game reports it.
    /// </summary>
    public required int Profit { get; init; }

    /// <summary>
    /// Gets the number of buildings.
    /// </summary>
    public required int Buildings { get; init; }

    #endregion // Properties

    #region IRegionRow

    /// <inheritdoc />
    public required IslandKey Island { get; init; }

    /// <inheritdoc />
    public required string IslandName { get; init; }

    /// <inheritdoc />
    public required ShownName Name { get; init; }

    /// <inheritdoc />
    public required int ProductGuid { get; init; }

    #endregion // IRegionRow
}