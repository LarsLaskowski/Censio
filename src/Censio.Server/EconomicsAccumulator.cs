using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Sums the maintenance, income and profit of entries.
/// </summary>
internal sealed class EconomicsAccumulator
{
    #region Fields

    /// <summary>
    /// The sum of the maintenance.
    /// </summary>
    private long _maintenance;

    /// <summary>
    /// The sum of the incomes that have a value.
    /// </summary>
    private double _income;

    /// <summary>
    /// Whether an income with a value was added.
    /// </summary>
    private bool _hasIncome;

    /// <summary>
    /// The sum of the profit.
    /// </summary>
    private long _profit;

    #endregion // Fields

    #region Methods

    /// <summary>
    /// Adds an entry to the sums.
    /// </summary>
    /// <param name="entry">The entry</param>
    public void Add(ContractTickEntry entry)
    {
        _maintenance += entry.Maintenance;
        _profit += entry.Profit;

        if (entry.Income is { } income)
        {
            _income += income;
            _hasIncome = true;
        }
    }

    /// <summary>
    /// Gives the sums.
    /// </summary>
    /// <returns>The sums</returns>
    public EconomicsSums ToSums()
    {
        return new EconomicsSums
               {
                   Maintenance = _maintenance,
                   Income = _hasIncome ? _income : null,
                   Profit = _profit
               };
    }

    #endregion // Methods
}