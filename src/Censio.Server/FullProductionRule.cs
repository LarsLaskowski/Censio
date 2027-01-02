using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Decides whether an island's production at full output would meet the deficit of a good.
/// </summary>
public static class FullProductionRule
{
    #region Methods

    /// <summary>
    /// Checks whether the entry is a deficit that the production at full output would meet.
    /// </summary>
    /// <param name="entry">The entry of a good on an island.</param>
    /// <returns><see langword="true"/> when the production at full output is sufficient.</returns>
    public static bool IsSufficient(ContractTickEntry entry)
    {
        if (PageFormat.IsDeficit(entry.Delta) == false
            || entry.Consumption is not { } consumption
            || entry.PerfectGeneration is not { } perfectGeneration)
        {
            return false;
        }

        var needed = entry.PerfectConsumption is { } perfectConsumption
                         ? Math.Max(consumption, perfectConsumption)
                         : consumption;
        var produced = PageFormat.Round(perfectGeneration);

        return produced > 0 && produced >= PageFormat.Round(needed);
    }

    #endregion // Methods
}