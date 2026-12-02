namespace Censio.Server;

/// <summary>
/// A row of the balance of a region.
/// </summary>
public sealed class BalanceRow
{
    #region Properties

    /// <summary>
    /// Gets the product GUID.
    /// </summary>
    public required int ProductGuid { get; init; }

    /// <summary>
    /// Gets the name.
    /// </summary>
    public required ShownName Name { get; init; }

    /// <summary>
    /// Gets the icon reference, or <see langword="null"/> when there is none or it is not stored.
    /// </summary>
    public required string? IconReference { get; init; }

    /// <summary>
    /// Gets the production of the region, or <see langword="null"/> when no island carries one.
    /// </summary>
    public required double? Production { get; init; }

    /// <summary>
    /// Gets the consumption of the region, or <see langword="null"/> when no island carries one.
    /// </summary>
    public required double? Consumption { get; init; }

    /// <summary>
    /// Gets the delta of the region, or <see langword="null"/> when no island carries one.
    /// </summary>
    public required double? Delta { get; init; }

    /// <summary>
    /// Gets the status.
    /// </summary>
    public required BalanceStatus Status { get; init; }

    /// <summary>
    /// Gets the shown islands in deficit.
    /// </summary>
    public required IReadOnlyList<BalanceIsland> Deficits { get; init; }

    /// <summary>
    /// Gets the number of islands in deficit before the limit.
    /// </summary>
    public required int DeficitCount { get; init; }

    /// <summary>
    /// Gets the shown islands in surplus.
    /// </summary>
    public required IReadOnlyList<BalanceIsland> Surpluses { get; init; }

    /// <summary>
    /// Gets the number of islands in surplus before the limit.
    /// </summary>
    public required int SurplusCount { get; init; }

    #endregion // Properties
}