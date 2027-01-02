namespace Censio.Server.Components.Pages;

/// <summary>
/// The start page: the latest data of the newest profile and the way to the data pages.
/// </summary>
public partial class Home
{
    #region Properties

    /// <summary>
    /// Gets the text that replaces the figures of the latest data, or <see langword="null" /> while they show. The page's
    /// address names nothing that could be missing, so a profile that vanished before its read is still loading.
    /// </summary>
    private string? LatestStatus => Mode == PageMode.NotFound
                                        ? Texts.Loading
                                        : StatusText;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Sums a figure over the regions that have figures.
    /// </summary>
    /// <param name="view">The view</param>
    /// <param name="figure">The figure</param>
    /// <returns>The total, or <see langword="null" /> when no region has figures</returns>
    private static long? Total(ProfileView view, Func<KeyFigures, long> figure)
    {
        var figures = view.Regions.Select(region => region.Figures).OfType<KeyFigures>().ToList();

        return figures.Count == 0
                   ? null
                   : figures.Sum(figure);
    }

    #endregion // Methods

    #region DataPageBase

    /// <inheritdoc />
    protected override bool ReadsDeficitCoverage => true;

    /// <inheritdoc />
    protected override object AddressKey => nameof(Home);

    /// <inheritdoc />
    protected override bool FollowsNewestProfile => true;

    /// <inheritdoc />
    protected override PageMode ResolveTarget(out Guid profileId, out IslandKey? island)
    {
        island = null;

        if (State.NewestProfile is { } newest)
        {
            profileId = newest;

            return PageMode.Loading;
        }

        profileId = Guid.Empty;

        return PageMode.NoData;
    }

    /// <inheritdoc />
    protected override bool IsKnown(ProfileView view)
    {
        return true;
    }

    #endregion // DataPageBase
}