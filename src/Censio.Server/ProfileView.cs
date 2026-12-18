namespace Censio.Server;

/// <summary>
/// A profile as a page shows it.
/// </summary>
public sealed class ProfileView
{
    #region Constants

    /// <summary>
    /// The maximum number of rows shown.
    /// </summary>
    public const int MaxRows = 500;

    #endregion // Constants

    #region Properties

    /// <summary>
    /// Gets the profile identity.
    /// </summary>
    public required Guid ProfileId { get; init; }

    /// <summary>
    /// Gets the profile name.
    /// </summary>
    public required string? ProfileName { get; init; }

    /// <summary>
    /// Gets the receive time of the latest tick.
    /// </summary>
    public required DateTimeOffset? AsOf { get; init; }

    /// <summary>
    /// Gets the regions.
    /// </summary>
    public required IReadOnlyList<RegionView> Regions { get; init; }

    /// <summary>
    /// Gets the shown island.
    /// </summary>
    public required IslandKey? Island { get; init; }

    /// <summary>
    /// Gets the shown rows of the shown island.
    /// </summary>
    public required IReadOnlyList<GoodRow> Rows { get; init; }

    /// <summary>
    /// Gets the number of rows of the shown island before the limit.
    /// </summary>
    public required int RowCount { get; init; }

    /// <summary>
    /// Gets the trade routes, or <see langword="null"/> when the page reads none or none are stored.
    /// </summary>
    public TradeRoutesView? TradeRoutes { get; init; }

    /// <summary>
    /// Gets the balance of the region of the balance session, or <see langword="null"/> when the page asks for none or no region holds the session.
    /// </summary>
    public RegionBalanceView? Balance { get; init; }

    /// <summary>
    /// Gets the efficiency of the region of the efficiency session, or <see langword="null"/> when the page asks for none or no region holds the session.
    /// </summary>
    public RegionEfficiencyView? Efficiency { get; init; }

    /// <summary>
    /// Gets the economics of the region of the economics session, or <see langword="null"/> when the page asks for none or no region holds the session.
    /// </summary>
    public RegionEconomicsView? Economics { get; init; }

    /// <summary>
    /// Gets the workforce of the region of the workforce session, or <see langword="null"/> when the page asks for none or no region holds the session.
    /// </summary>
    public RegionWorkforceView? Workforce { get; init; }

    /// <summary>
    /// Gets the goods search, or <see langword="null"/> when the page asks for none.
    /// </summary>
    public GoodsView? Goods { get; init; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Gets the region a region page of the view shows.
    /// </summary>
    /// <param name="page">The region page</param>
    /// <returns>The region, or <see langword="null"/> when the view carries none for the page</returns>
    public RegionView? RegionOf(RegionPage page)
    {
        return page switch
               {
                   RegionPage.Efficiency => Efficiency?.Region,
                   RegionPage.Economics => Economics?.Region,
                   RegionPage.Workforce => Workforce?.Region,
                   _ => Balance?.Region
               };
    }

    #endregion // Methods
}