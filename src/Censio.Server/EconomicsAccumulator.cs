using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Sums the maintenance, income and profit of entries.
/// </summary>
internal sealed class EconomicsAccumulator
{
    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable RH2003, S2325
    /// <summary>
    /// Adds an entry to the sums.
    /// </summary>
    /// <param name="entry">The entry</param>
    public void Add(ContractTickEntry entry)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003, S2325

    // Skeleton: removed with the implementation
#pragma warning disable RH2003, S2325
    /// <summary>
    /// Gives the sums.
    /// </summary>
    /// <returns>The sums</returns>
    public EconomicsSums ToSums()
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003, S2325

    #endregion // Methods
}