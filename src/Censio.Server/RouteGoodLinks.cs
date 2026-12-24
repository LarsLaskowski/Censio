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

#pragma warning disable S4487 // Skeleton: removed with the implementation
    /// <summary>
    /// The profile the links belong to.
    /// </summary>
    private readonly Guid _profileId;

    /// <summary>
    /// The trade routes of the view.
    /// </summary>
    private readonly TradeRoutesView _routes;
#pragma warning restore S4487 // Skeleton: removed with the implementation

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
        _profileId = profileId;
        _routes = routes;
        Language = language;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the language the names are shown in.
    /// </summary>
    public UiLanguage Language { get; }

    #endregion // Properties

    #region Methods

#pragma warning disable RH2003, S2325 // Skeleton: removed with the implementation
    /// <summary>
    /// Gives the links of the goods a route carries, in the order they are shown.
    /// </summary>
    /// <param name="route">The route</param>
    /// <returns>The links</returns>
    public IReadOnlyList<RouteGoodLink> LinksOf(TradeRouteView route)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003, S2325 // Skeleton: removed with the implementation

    #endregion // Methods
}