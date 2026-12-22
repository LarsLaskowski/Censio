using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Pages;

/// <summary>
/// The trade routes of a profile.
/// </summary>
public partial class TradeRoutes
{
    #region Fields

    /// <summary>
    /// The chosen filters.
    /// </summary>
    private readonly TradeRouteFilter _filter = new();

    /// <summary>
    /// The options of the filter fields, or <see langword="null"/> when they have to be built.
    /// </summary>
    private TradeRouteFilterOptions? _options;

    /// <summary>
    /// The trade routes the options were built from.
    /// </summary>
    private TradeRoutesView? _optionsRoutes;

    /// <summary>
    /// The language the options were built for.
    /// </summary>
    private UiLanguage _optionsLanguage;

    /// <summary>
    /// The profile of the last shown view, or <see langword="null"/> before the first.
    /// </summary>
    private Guid? _shownProfile;

    /// <summary>
    /// The address under which the routes were last rendered, which is not scrolled to again.
    /// </summary>
    private string? _scrolledAddress;

    /// <summary>
    /// The folder field, once rendered.
    /// </summary>
    private RouteFilterField<string>? _folderField;

    /// <summary>
    /// The station field, once rendered.
    /// </summary>
    private RouteFilterField<IslandKey>? _stationField;

    /// <summary>
    /// The good field, once rendered.
    /// </summary>
    private RouteFilterField<int>? _goodField;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets or sets the profile identity from the address, or <see langword="null"/> for the newest profile.
    /// </summary>
    [Parameter]
    public string? Profile { get; set; }

    /// <summary>
    /// Gets or sets the navigation, which holds the address with its fragment.
    /// </summary>
    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    /// <summary>
    /// Gets the heading of the page.
    /// </summary>
    private string Heading => Texts.TradeRoutesEntry;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Builds the options of the filter fields for the shown language.
    /// </summary>
    /// <param name="routes">The trade routes of the shown view</param>
    /// <returns>The options</returns>
    protected virtual TradeRouteFilterOptions BuildOptions(TradeRoutesView routes)
    {
        return TradeRouteOptionsBuilder.Build(routes, Language);
    }

    /// <summary>
    /// Gets the options, built again only when the trade routes or the language changed, with the chosen ones renamed to them.
    /// </summary>
    /// <param name="routes">The trade routes of the shown view</param>
    /// <returns>The options</returns>
    private TradeRouteFilterOptions GetOptions(TradeRoutesView routes)
    {
        if (_options is null || ReferenceEquals(_optionsRoutes, routes) == false || _optionsLanguage != Language)
        {
            _options = BuildOptions(routes);
            _optionsRoutes = routes;
            _optionsLanguage = Language;
            _filter.Refresh(_options);
        }

        return _options;
    }

    /// <summary>
    /// Gets the text of the status message of the filters.
    /// </summary>
    /// <param name="listed">The number of listed routes</param>
    /// <param name="total">The number of all routes</param>
    /// <returns>The text, empty without a filter</returns>
    private string StatusMessage(int listed, int total)
    {
        if (_filter.IsSet == false)
        {
            return string.Empty;
        }

        return listed == 0
                   ? Texts.NoRouteMatches
                   : PageNames.FilteredTradeRoutesCount(listed, total, Language);
    }

    /// <summary>
    /// Clears every filter and typed text and puts the focus into the folder field.
    /// </summary>
    /// <returns>A task that completes when the folder field has been asked to take the focus</returns>
    private async Task ResetAsync()
    {
        await _folderField!.EmptyAsync().ConfigureAwait(true);
        await _stationField!.EmptyAsync().ConfigureAwait(true);

        if (_goodField is { } goodField)
        {
            await goodField.EmptyAsync().ConfigureAwait(true);
        }

        _filter.Clear();

        await _folderField.FocusAsync().ConfigureAwait(true);
    }

    #endregion // Methods

    #region ComponentBase

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        if (StatusText is null && View?.TradeRoutes is { Routes.Count: > 0 })
        {
            _scrolledAddress = Navigation.Uri;
        }
    }

    #endregion // ComponentBase

    #region DataPageBase

    /// <inheritdoc />
    protected override object AddressKey => ValueTuple.Create(Profile);

    /// <inheritdoc />
    protected override bool FollowsNewestProfile => Profile is null;

    /// <inheritdoc />
    protected override bool ReadsTradeRoutes => true;

    /// <inheritdoc />
    protected override bool HasData(ProfileView view)
    {
        return true;
    }

    /// <inheritdoc />
    protected override void OnShown(PageMode mode, ProfileView? view)
    {
        if (ReferenceEquals(view?.TradeRoutes, _optionsRoutes) == false)
        {
            _options = null;
            _optionsRoutes = null;
        }

        if (view is null || view.ProfileId == _shownProfile)
        {
            return;
        }

        if (_shownProfile is not null)
        {
            _filter.Clear();
        }

        _shownProfile = view.ProfileId;
    }

    /// <inheritdoc />
    protected override PageMode ResolveTarget(out Guid profileId, out IslandKey? island)
    {
        island = null;

        if (Profile is not null)
        {
            return PageAddress.TryParseProfile(Profile, out profileId)
                       ? PageMode.Loading
                       : PageMode.NotFound;
        }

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