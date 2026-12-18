namespace Censio.Server;

/// <summary>
/// A row of the efficiency of a region: one product on one island.
/// </summary>
public sealed class EfficiencyRow : IRegionRow
{
    #region Properties

    /// <summary>
    /// Gets the icon reference, or <see langword="null"/> when there is none or it is not stored.
    /// </summary>
    public required string? IconReference { get; init; }

    /// <summary>
    /// Gets the production, or <see langword="null"/> for no value.
    /// </summary>
    public required float? Production { get; init; }

    /// <summary>
    /// Gets the perfect production, or <see langword="null"/> for no value.
    /// </summary>
    public required float? PerfectProduction { get; init; }

    /// <summary>
    /// Gets the efficiency in percent from the raw values, or <see langword="null"/> when it is not defined.
    /// </summary>
    public required double? Efficiency { get; init; }

    /// <summary>
    /// Gets the productivity of the entry, or <see langword="null"/> for no value.
    /// </summary>
    public required float? Productivity { get; init; }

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