namespace Censio.Server;

/// <summary>
/// The addresses of the island pages a page's links lead to, for one profile and, on the island page, the island shown.
/// </summary>
public sealed class IslandAddresses
{
    #region Fields

    /// <summary>
    /// The profile the addresses belong to.
    /// </summary>
    private readonly Guid _profileId;

    /// <summary>
    /// The island the page shows, or <see langword="null" /> when it shows none.
    /// </summary>
    private readonly IslandKey? _shownIsland;

    /// <summary>
    /// The addresses built so far, one instance per island for all links that lead to it.
    /// </summary>
    private readonly Dictionary<IslandKey, string> _addresses = [];

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="IslandAddresses" /> class.
    /// </summary>
    /// <param name="profileId">The profile the addresses belong to</param>
    /// <param name="shownIsland">The island the page shows, or <see langword="null" /> when it shows none</param>
    public IslandAddresses(Guid profileId, IslandKey? shownIsland)
    {
        _profileId = profileId;
        _shownIsland = shownIsland;
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Gives the address of the island page of a stop.
    /// </summary>
    /// <param name="stop">The stop</param>
    /// <returns>The address, or <see langword="null" /> for a stop without a name and for the shown island</returns>
    public string? Find(TradeRouteStop stop)
    {
        if (stop.Name is null || stop.Island == _shownIsland)
        {
            return null;
        }

        if (_addresses.TryGetValue(stop.Island, out var address) == false)
        {
            address = PageAddress.IslandLink(_profileId, stop.Island);
            _addresses.Add(stop.Island, address);
        }

        return address;
    }

    /// <summary>
    /// Tells whether the addresses are those of a profile and a shown island.
    /// </summary>
    /// <param name="profileId">The profile</param>
    /// <param name="shownIsland">The island shown, or <see langword="null" /> for none</param>
    /// <returns><see langword="true" /> when both are the ones of this instance</returns>
    public bool IsFor(Guid profileId, IslandKey? shownIsland)
    {
        return _profileId == profileId && _shownIsland == shownIsland;
    }

    #endregion // Methods
}