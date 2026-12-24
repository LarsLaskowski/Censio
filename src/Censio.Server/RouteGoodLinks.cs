namespace Censio.Server;

/// <summary>
/// The links to the goods the trade routes of a view carry, one per good, for one profile and language.
/// </summary>
public sealed class RouteGoodLinks
{
    #region Const fields

    /// <summary>
    /// The most UTF-16 code units a link shows of a good's name.
    /// </summary>
    public const int MaxNameLength = 256;

    #endregion // Const fields

    #region Fields

    /// <summary>
    /// The link of each good of the view by product GUID.
    /// </summary>
    private readonly Dictionary<int, RouteGoodLink> _links;

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RouteGoodLinks" /> class.
    /// </summary>
    /// <param name="profileId">The profile the links belong to</param>
    /// <param name="routes">The trade routes of the view</param>
    /// <param name="language">The language the names are shown in</param>
    public RouteGoodLinks(Guid profileId, TradeRoutesView routes, UiLanguage language)
    {
        Language = language;
        _links = routes.Goods.Select(good => (good.ProductGuid, Name: good.Name.For(language)))
                             .OrderBy(good => good.Name, StringComparer.OrdinalIgnoreCase)
                             .ThenBy(good => good.ProductGuid)
                             .Select((good, rank) => (good.ProductGuid,
                                                      Link: new RouteGoodLink
                                                            {
                                                                Name = Cut(good.Name),
                                                                Address = PageAddress.GoodsResultLink(profileId, good.ProductGuid),
                                                                Rank = rank
                                                            }))
                             .ToDictionary(good => good.ProductGuid, good => good.Link);
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the language the names are shown in.
    /// </summary>
    public UiLanguage Language { get; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Gives the links of the goods a route carries, in the order they are shown.
    /// </summary>
    /// <param name="route">The route</param>
    /// <returns>The links</returns>
    public IReadOnlyList<RouteGoodLink> LinksOf(TradeRouteView route)
    {
        return [.. route.Goods.Select(product => _links[product]).OrderBy(link => link.Rank)];
    }

    /// <summary>
    /// Cuts a name to the length a link shows, never inside a surrogate pair.
    /// </summary>
    /// <param name="name">The name</param>
    /// <returns>The name, or its beginning followed by an ellipsis when it is too long</returns>
    private static string Cut(string name)
    {
        if (name.Length <= MaxNameLength)
        {
            return name;
        }

        var length = MaxNameLength - 1;

        if (char.IsHighSurrogate(name[length - 1]))
        {
            length--;
        }

        return $"{name[..length]}\u2026";
    }

    #endregion // Methods
}