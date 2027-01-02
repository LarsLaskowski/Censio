namespace Censio.Server;

/// <summary>
/// The goods of islands whose deficit the trade routes of a profile cover.
/// </summary>
public sealed class DeficitCoverage
{
    #region Fields

    /// <summary>
    /// The covered goods by island and product GUID.
    /// </summary>
    private readonly HashSet<(IslandKey Island, int ProductGuid)> _covered;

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

    /// <summary>
    /// Gets the coverage that covers nothing.
    /// </summary>
    public static DeficitCoverage None { get; } = new([]);

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Tells whether the deficit of a good on an island is covered.
    /// </summary>
    /// <param name="island">The island</param>
    /// <param name="productGuid">The product GUID of the good</param>
    /// <returns><see langword="true" /> when the deficit is covered</returns>
    public bool IsCovered(IslandKey island, int productGuid)
    {
        return _covered.Contains((island, productGuid));
    }

    /// <summary>
    /// Tells whether a delta of a good on an island is a deficit that is covered.
    /// </summary>
    /// <param name="island">The island</param>
    /// <param name="productGuid">The product GUID of the good</param>
    /// <param name="delta">The delta</param>
    /// <returns><see langword="true" /> when the delta is a covered deficit</returns>
    internal bool IsCoveredDeficit(IslandKey island, int productGuid, float? delta)
    {
        return PageFormat.IsDeficit(delta) && IsCovered(island, productGuid);
    }

    #endregion // Methods
}