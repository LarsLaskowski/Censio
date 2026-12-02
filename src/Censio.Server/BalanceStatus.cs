namespace Censio.Server;

/// <summary>
/// The status of a good in the balance of a region.
/// </summary>
public enum BalanceStatus
{
    #region Values

    /// <summary>
    /// The rounded region delta is below zero.
    /// </summary>
    Deficit = 0,

    /// <summary>
    /// The region delta is not below zero, but an island is in deficit.
    /// </summary>
    Coverable,

    /// <summary>
    /// No island is in deficit and the region delta is above zero.
    /// </summary>
    Surplus

    #endregion // Values
}