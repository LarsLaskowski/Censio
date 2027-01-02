namespace Censio.Server;

/// <summary>
/// The goods of islands whose deficit the trade routes of a profile cover.
/// </summary>
public sealed class DeficitCoverage
{
    #region Fields

#pragma warning disable S4487 // Skeleton: removed with the implementation
    /// <summary>
    /// The covered goods by island and product GUID.
    /// </summary>
    private readonly HashSet<(IslandKey Island, int ProductGuid)> _covered;
#pragma warning restore S4487

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeficitCoverage" /> class.
    /// </summary>
    /// <param name="covered">The islands and goods whose deficit is covered</param>
    public DeficitCoverage(IEnumerable<(IslandKey Island, int ProductGuid)> covered)
    {
        _covered = [.. covered];
    }

    #endregion // Constructors

    #region Properties

#pragma warning disable CA1065, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Gets the coverage that covers nothing.
    /// </summary>
    public static DeficitCoverage None => throw new NotImplementedException();
#pragma warning restore CA1065, RH2003

    #endregion // Properties

    #region Methods

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Tells whether the deficit of a good on an island is covered.
    /// </summary>
    /// <param name="island">The island</param>
    /// <param name="productGuid">The product GUID of the good</param>
    /// <returns><see langword="true" /> when the deficit is covered</returns>
    public bool IsCovered(IslandKey island, int productGuid)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}