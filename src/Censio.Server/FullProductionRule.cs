using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Decides whether an island's production at full output would meet the deficit of a good.
/// </summary>
public static class FullProductionRule
{
    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable RH2003
    /// <summary>
    /// Checks whether the entry is a deficit that the production at full output would meet.
    /// </summary>
    /// <param name="entry">The entry of a good on an island.</param>
    /// <returns><see langword="true"/> when the production at full output is sufficient.</returns>
    public static bool IsSufficient(ContractTickEntry entry)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}