namespace Censio.Server;

/// <summary>
/// The sums of maintenance, income and profit.
/// </summary>
public sealed class EconomicsSums
{
    #region Properties

    /// <summary>
    /// Gets the sum of the maintenance.
    /// </summary>
    public required long Maintenance { get; init; }

    /// <summary>
    /// Gets the sum of the incomes that have a value, or <see langword="null"/> when none has.
    /// </summary>
    public required double? Income { get; init; }

    /// <summary>
    /// Gets the sum of the profit as the game reports it.
    /// </summary>
    public required long Profit { get; init; }

    #endregion // Properties
}