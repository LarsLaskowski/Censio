using Censio.Server.Data;

using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Pages;

/// <summary>
/// The shared behavior of the data pages: reads the view of its address through the <see cref="PageReader" /> and follows
/// the server state, keeping nothing but the view.
/// </summary>
public abstract class DataPageBase : ComponentBase, IDisposable
{
    #region Fields

    /// <summary>
    /// The cancellation source of the page's reads.
    /// </summary>
    private CancellationTokenSource? _cancellation;

    /// <summary>
    /// The token of <see cref="_cancellation" />, read once so that no notice reads a disposed source.
    /// </summary>
    private CancellationToken _cancellationToken;

    /// <summary>
    /// The cancellation source of the details' reads, replaced when the address changes.
    /// </summary>
    private CancellationTokenSource? _detailsCancellation;

    /// <summary>
    /// The token of <see cref="_detailsCancellation" />, read once so that no read touches a disposed source.
    /// </summary>
    private CancellationToken _detailsToken;

    /// <summary>
    /// A value that indicates whether the page is disposed.
    /// </summary>
    private volatile bool _isDisposed;

    /// <summary>
    /// A value that indicates whether a read is in flight.
    /// </summary>
    private bool _isReading;

    /// <summary>
    /// A value that indicates whether a notice or a new address arrived during a read.
    /// </summary>
    private bool _isPending;

    /// <summary>
    /// A value that indicates whether the next read has to read the details, whatever the shown view.
    /// </summary>
    private bool _isDetailsDue;

    /// <summary>
    /// A value that indicates whether the whole of the next read of the profile runs off the circuit, the build of a held
    /// profile's view included. Without it, the reader still leaves the circuit for a profile not held.
    /// </summary>
    private bool _isReadAside;

    /// <summary>
    /// The address the page last read, or <see langword="null" /> before the first.
    /// </summary>
    private object? _addressKey;

    /// <summary>
    /// The key of the page last opened, or <see langword="null" /> before the first.
    /// </summary>
    private object? _openedPage;

    /// <summary>
    /// A value that indicates whether the read for the region groups failed, which stops the reads of notices.
    /// </summary>
    private bool _isGroupsFailed;

    /// <summary>
    /// A value that indicates whether a read for the region groups of the current address is running.
    /// </summary>
    private bool _isGroupsReading;

    /// <summary>
    /// A value that indicates whether a notice arrived during the read for the region groups.
    /// </summary>
    private bool _isGroupsDue;

    /// <summary>
    /// The profile the page last read, <see cref="Guid.Empty" /> for none.
    /// </summary>
    private Guid _readProfile;

    /// <summary>
    /// The island addresses of the page's links, or <see langword="null" /> before the first view that needs them.
    /// </summary>
    private IslandAddresses? _addresses;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets or sets the language shown.
    /// </summary>
    [CascadingParameter]
    public UiLanguage Language { get; set; }

    /// <summary>
    /// Gets or sets the texts of the language shown.
    /// </summary>
    [CascadingParameter]
    public UiTexts Texts { get; set; } = UiTexts.For(UiLanguage.English);

    /// <summary>
    /// Gets or sets the chart choice of range and time axis.
    /// </summary>
    [CascadingParameter]
    public ChartChoice ChartChoice { get; set; } = ChartChoice.Default;

    /// <summary>
    /// Gets or sets the request the page is rendered for; its abort cancels the page's reads during prerendering.
    /// </summary>
    [CascadingParameter]
    public HttpContext? HttpContext { get; set; }

    /// <summary>
    /// Gets or sets the region groups of the navigation, or <see langword="null" /> when the page is rendered without them.
    /// </summary>
    [CascadingParameter]
    public RegionGroups? RegionGroups { get; set; }

    /// <summary>
    /// Gets the shown view, or <see langword="null" /> when the page shows none.
    /// </summary>
    protected ProfileView? View { get; private set; }

    /// <summary>
    /// Gets the good links of the shown view, or <see langword="null" /> when none are built.
    /// </summary>
    protected RouteGoodLinks? HeldGoodLinks { get; private set; }

    /// <summary>
    /// Gets what the page shows.
    /// </summary>
    protected PageMode Mode { get; private set; } = PageMode.Loading;

    /// <summary>
    /// Gets the text that replaces the figures, or <see langword="null" /> while the page shows them.
    /// </summary>
    protected string? StatusText => Mode switch
                                    {
                                        PageMode.Loading => Texts.Loading,
                                        PageMode.NoData => Texts.NoData,
                                        PageMode.NotFound => Texts.NotFound,
                                        PageMode.Failed => Texts.ReadFailed,
                                        _ => null
                                    };

    /// <summary>
    /// Gets the key of the page's address: two keys of the same address are equal.
    /// </summary>
    protected abstract object AddressKey { get; }

    /// <summary>
    /// Gets the key of the opened page: a change of it opens a page anew.
    /// </summary>
    protected virtual object PageKey => AddressKey;

    /// <summary>
    /// Gets the session of the address, or <see langword="null" /> when the address names none.
    /// </summary>
    protected virtual int? NavigationSession => null;

    /// <summary>
    /// Gets the region page of the address, or <see langword="null" /> for the island list and pages of no region.
    /// </summary>
    protected virtual RegionPage? NavigationPage => null;

    /// <summary>
    /// Gets a value that indicates whether the page shows the newest profile and follows it.
    /// </summary>
    protected virtual bool FollowsNewestProfile => false;

    /// <summary>
    /// Gets a value that indicates whether the page shows the trade routes of the profile.
    /// </summary>
    protected virtual bool ReadsTradeRoutes => false;

    /// <summary>
    /// Gets a value that indicates whether the page shows which deficits the trade routes cover.
    /// </summary>
    protected virtual bool ReadsDeficitCoverage => false;

    /// <summary>
    /// Gets a value that indicates whether the page follows the notices of new trade routes.
    /// </summary>
    protected virtual bool FollowsTradeRoutes => ReadsTradeRoutes || ReadsDeficitCoverage;

    /// <summary>
    /// Gets the region page the page reads, or <see langword="null"/> when the page reads none.
    /// </summary>
    protected virtual RegionPageRequest? RegionRequest => null;

    /// <summary>
    /// Gets the goods search the page reads, or <see langword="null"/> when the page reads none.
    /// </summary>
    protected virtual GoodsRequest? GoodsRequest => null;

    /// <summary>
    /// Gets or sets the server state.
    /// </summary>
    [Inject]
    protected ServerState State { get; set; } = null!;

    /// <summary>
    /// Gets or sets the page reader.
    /// </summary>
    [Inject]
    protected PageReader Reader { get; set; } = null!;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Parses the session segment of an address.
    /// </summary>
    /// <param name="text">The segment</param>
    /// <returns>The session GUID, or <see langword="null" /> when the segment is none</returns>
    protected static int? SessionOf(string? text)
    {
        return PageAddress.TryParseSession(text, out var sessionGuid) ? sessionGuid : null;
    }

    /// <summary>
    /// Resolves the address into what to read.
    /// </summary>
    /// <param name="profileId">The profile to read</param>
    /// <param name="island">The island whose goods to read, or <see langword="null" /> for none</param>
    /// <returns><see cref="PageMode.Loading" /> when there is a profile to read, otherwise the mode to show instead</returns>
    protected abstract PageMode ResolveTarget(out Guid profileId, out IslandKey? island);

    /// <summary>
    /// Checks that the profile's view holds what the address names.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns><see langword="true" /> when the view holds it</returns>
    protected abstract bool IsKnown(ProfileView view);

    /// <summary>
    /// Checks that the profile's view holds data the page shows.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns><see langword="true" /> when the view holds data</returns>
    protected virtual bool HasData(ProfileView view)
    {
        return view.AsOf is not null && view.Regions.Count > 0;
    }

    /// <summary>
    /// Reads what a page shows beyond the profile's view, once the view is ready.
    /// </summary>
    /// <param name="view">The view</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>A task that completes when the details are read</returns>
    protected virtual Task ReadDetailsAsync(ProfileView view, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Reads the page again, as after a change of what the request asks for.
    /// </summary>
    /// <returns>A task that completes when the read is shown</returns>
    protected Task ReadAgainAsync()
    {
        return LoadAsync(false);
    }

    /// <summary>
    /// Reads the page again off the circuit, so that the build of a held profile's view does not keep the page from
    /// rendering either.
    /// </summary>
    /// <returns>A task that completes when the read is shown</returns>
    protected Task ReadAgainAsideAsync()
    {
        _isReadAside = true;

        return LoadAsync(false);
    }

    /// <summary>
    /// Called with every outcome the page shows, right before it is rendered.
    /// </summary>
    /// <param name="mode">The mode shown</param>
    /// <param name="view">The view shown, or <see langword="null" /> for none</param>
    protected virtual void OnShown(PageMode mode, ProfileView? view)
    {
    }

    /// <summary>
    /// Clears what <see cref="ReadDetailsAsync" /> read.
    /// </summary>
    protected virtual void ClearDetails()
    {
    }

    /// <summary>
    /// Gives the shown name of the profile.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The name</returns>
    protected string ProfileLabel(ProfileView view)
    {
        var profiles = State.Profiles.Where(profile => profile.Id != view.ProfileId)
                                     .Append(new StoredProfile
                                             {
                                                 Id = view.ProfileId,
                                                 Name = view.ProfileName
                                             })
                                     .ToList();

        return PageNames.Profiles(profiles, Language, profiles.Count).First(profile => profile.Key == view.ProfileId).Value;
    }

    /// <summary>
    /// Gives the island addresses of the page for a view, the same instance while its profile and island stay.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The addresses</returns>
    protected IslandAddresses AddressesFor(ProfileView view)
    {
        if (_addresses?.IsFor(view.ProfileId, view.Island) != true)
        {
            _addresses = new IslandAddresses(view.ProfileId, view.Island);
        }

        return _addresses;
    }

    /// <summary>
    /// Gives the good links of the page for a view, the same instance while the view and the language stay.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The links, or <see langword="null" /> when the view has no goods to tell</returns>
    protected RouteGoodLinks? GoodLinksFor(ProfileView view)
    {
        if (view.TradeRoutes is not { HasGoods: true } routes)
        {
            return null;
        }

        if (HeldGoodLinks?.Language != Language)
        {
            HeldGoodLinks = new RouteGoodLinks(view.ProfileId, routes, Language);
        }

        return HeldGoodLinks;
    }

    /// <summary>
    /// Checks that a read of a ready view reads the details.
    /// </summary>
    /// <param name="readsDetails"><see langword="true" /> when the read reads them whatever the shown view</param>
    /// <param name="shownAsOf">The latest tick of the view shown before the read, or <see langword="null" /> for none, which counts as different from any tick</param>
    /// <param name="ready">The view the read shows</param>
    /// <returns><see langword="true" /> when the details are read</returns>
    private static bool IsDetailsRead(bool readsDetails, DateTimeOffset? shownAsOf, ProfileView ready)
    {
        return readsDetails || ready.AsOf != shownAsOf;
    }

    /// <summary>
    /// Gives the region groups what a read of a profile found.
    /// </summary>
    /// <param name="groups">The region groups</param>
    /// <param name="profileId">The profile read</param>
    /// <param name="read">The read</param>
    private static void HandOver(RegionGroups groups, Guid profileId, PageRead read)
    {
        if (read.IsFailed)
        {
            groups.Fail(profileId);
        }
        else if (read.View is { } view)
        {
            groups.Show(view);
        }
        else
        {
            groups.Clear(profileId);
        }
    }

    /// <summary>
    /// Determines whether the shown view belongs to another address than the one read.
    /// </summary>
    /// <param name="view">The shown view</param>
    /// <param name="profileId">The profile identity of the address</param>
    /// <param name="island">The island of the address</param>
    /// <param name="region">The region page of the address, or <see langword="null" /></param>
    /// <param name="goods">The goods search of the address, or <see langword="null" /></param>
    /// <returns><see langword="true" /> when the view is dropped before the read</returns>
    private static bool IsShownViewStale(ProfileView view, Guid profileId, IslandKey? island, RegionPageRequest? region, GoodsRequest? goods)
    {
        return view.ProfileId != profileId
               || view.Island != island
               || (region is { } request && view.RegionOf(request.Page)?.SessionGuids.Contains(request.SessionGuid) != true)
               || (goods is not null && view.Goods?.Request != goods);
    }

    /// <summary>
    /// Reads, then reads again while notices arrived during the read.
    /// </summary>
    /// <param name="readsDetails"><see langword="true" /> when the read has to read the details, <see langword="false" /> when it reads them only for a view of another latest tick</param>
    /// <returns>A task that completes when the page shows the newest state</returns>
    private async Task LoadAsync(bool readsDetails)
    {
        _isDetailsDue |= readsDetails;

        if (_isReading)
        {
            _isPending = true;

            return;
        }

        _isReading = true;

        var groupsRead = Task.CompletedTask;

        try
        {
            do
            {
                var details = _isDetailsDue;

                _isDetailsDue = false;
                _isPending = false;

                groupsRead = await ReadOnceAsync(details).ConfigureAwait(true);
            }
            while (_isPending && _cancellationToken.IsCancellationRequested == false);
        }
        catch (OperationCanceledException) when (_cancellationToken.IsCancellationRequested)
        {
            // The page is disposed: nothing to show
        }
        finally
        {
            _isReading = false;
        }

        // Awaited once the page is free to read again, so that this read never delays the one of a later address
        await groupsRead.ConfigureAwait(true);
    }

    /// <summary>
    /// Tells the region groups that a page is opened, unless the address still names the page opened last.
    /// </summary>
    private void OpenPage()
    {
        var key = PageKey;

        if (key.Equals(_openedPage))
        {
            return;
        }

        _openedPage = key;
        _isGroupsFailed = false;

        if (RegionGroups is { } groups)
        {
            ResolveTarget(out var profileId, out _);
            groups.Open(profileId, NavigationSession, NavigationPage);
        }
    }

    /// <summary>
    /// Shows the outcome of an address that is not read, and reads for the region groups what the page does not.
    /// </summary>
    /// <param name="target">The mode to show</param>
    /// <param name="profileId">The profile of the address, <see cref="Guid.Empty" /> for none</param>
    /// <returns>The read for the region groups, completed when none is made</returns>
    private Task ShowWithoutRead(PageMode target, Guid profileId)
    {
        var token = _detailsToken;

        Show(target, null);

        if (target == PageMode.NotFound && profileId != Guid.Empty)
        {
            _readProfile = profileId;

            return RendererInfo.IsInteractive && RegionGroups is { } groups
                       ? ReadGroupsAsync(groups, profileId, token)
                       : Task.CompletedTask;
        }

        RegionGroups?.Clear(Guid.Empty);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Drops the region groups of another profile than the one about to be read.
    /// </summary>
    /// <param name="profileId">The profile read</param>
    private void ClearGroupsOfAnother(Guid profileId)
    {
        if (RegionGroups is { } groups && groups.ProfileId != profileId)
        {
            groups.Clear(profileId);
        }
    }

    /// <summary>
    /// Reads the profile of an address the page does not read, for the region groups only. While such a read of the address
    /// runs, a further call only marks one read to follow it.
    /// </summary>
    /// <param name="groups">The region groups</param>
    /// <param name="profileId">The profile of the address</param>
    /// <param name="token">The token that a new address and disposal cancel</param>
    /// <returns>A task that completes when the groups took the reads, they were dropped, or one is only marked</returns>
    private async Task ReadGroupsAsync(RegionGroups groups, Guid profileId, CancellationToken token)
    {
        if (_isGroupsReading)
        {
            _isGroupsDue = true;

            return;
        }

        _isGroupsReading = true;

        try
        {
            do
            {
                _isGroupsDue = false;
                _isGroupsFailed = false;

                // The build of a held profile's view must not keep the page from rendering either
                var read = await Task.Run(() => Reader.ReadAsync(profileId, null, false, null, null, token), token).ConfigureAwait(true);

                if (_isDisposed || token.IsCancellationRequested)
                {
                    return;
                }

                _isGroupsFailed = read.IsFailed;

                HandOver(groups, profileId, read);
            }
            while (_isGroupsDue);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Another address is shown or the page is disposed
        }
        finally
        {
            // The marks of a cancelled read belong to the address that replaced its own
            if (token.IsCancellationRequested == false)
            {
                _isGroupsReading = false;
            }
        }
    }

    /// <summary>
    /// Reads the profile of the address once and shows the result.
    /// </summary>
    /// <param name="readsDetails"><see langword="true" /> when the details are read whatever the shown view</param>
    /// <returns>A task that completes when the result is shown, and gives the read for the region groups still running</returns>
    private async Task<Task> ReadOnceAsync(bool readsDetails)
    {
        var target = ResolveTarget(out var profileId, out var island);
        var region = RegionRequest;
        var goods = GoodsRequest;

        _readProfile = target == PageMode.Loading ? profileId : Guid.Empty;

        if (target != PageMode.Loading)
        {
            return ShowWithoutRead(target, profileId);
        }

        ClearGroupsOfAnother(profileId);

        if (View is not null && IsShownViewStale(View, profileId, island, region, goods))
        {
            View = null;
        }

        var shownAsOf = Mode == PageMode.Ready ? View?.AsOf : null;

        if (View is null)
        {
            Show(PageMode.Loading, null);
        }

        var detailsToken = _detailsToken;
        var read = await ReadProfileAsync(profileId, island, region, goods).ConfigureAwait(true);

        if (_isDisposed)
        {
            return Task.CompletedTask;
        }

        if (ResolveTarget(out var profileAgain, out var islandAgain) != target || profileAgain != profileId || islandAgain != island || RegionRequest != region || GoodsRequest != goods)
        {
            _isPending = true;
            _isDetailsDue |= readsDetails;

            return Task.CompletedTask;
        }

        if (ShowRead(read) is { } ready && RendererInfo.IsInteractive && IsDetailsRead(readsDetails, shownAsOf, ready))
        {
            try
            {
                await ReadDetailsAsync(ready, detailsToken).ConfigureAwait(true);
            }
            catch (OperationCanceledException) when (detailsToken.IsCancellationRequested && _cancellationToken.IsCancellationRequested == false)
            {
                // A new address cancelled the details' read: the pending read shows the new one
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Reads the profile and takes the mark of the next read. A marked read runs off the circuit as a whole, the build
    /// from a held state included; the reader itself leaves the circuit for a profile not held.
    /// </summary>
    /// <param name="profileId">The profile to read</param>
    /// <param name="island">The island of the address, or <see langword="null" /></param>
    /// <param name="region">The region page of the address, or <see langword="null" /></param>
    /// <param name="goods">The goods search of the address, or <see langword="null" /></param>
    /// <returns>The read</returns>
    private Task<PageRead> ReadProfileAsync(Guid profileId, IslandKey? island, RegionPageRequest? region, GoodsRequest? goods)
    {
        var request = new ProfileViewRequest
                      {
                          Island = island,
                          HasTradeRoutes = ReadsTradeRoutes,
                          HasCoverage = ReadsDeficitCoverage,
                          Region = region,
                          Goods = goods
                      };
        var token = _cancellationToken;

        if (_isReadAside == false)
        {
            return Reader.ReadAsync(profileId, request, token);
        }

        _isReadAside = false;

        return Task.Run(() => Reader.ReadAsync(profileId, request, token), token);
    }

    /// <summary>
    /// Cancels the details' read of the earlier address and gives the next one a source of its own.
    /// </summary>
    private void ReplaceDetailsCancellation()
    {
        var earlier = _detailsCancellation;

        _detailsCancellation = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken);
        _detailsToken = _detailsCancellation.Token;

        earlier?.Cancel();
        earlier?.Dispose();

        _isGroupsReading = false;
        _isGroupsDue = false;
    }

    /// <summary>
    /// Shows the result of the read of the profile.
    /// </summary>
    /// <param name="read">The read</param>
    /// <returns>The view when the page shows it, otherwise <see langword="null" /></returns>
    private ProfileView? ShowRead(PageRead read)
    {
        if (RegionGroups is { } groups)
        {
            HandOver(groups, _readProfile, read);
        }

        if (read.IsFailed)
        {
            Show(PageMode.Failed, null);
        }
        else if (read.View is not { } view)
        {
            Show(PageMode.NotFound, null);
        }
        else if (HasData(view) == false)
        {
            Show(PageMode.NoData, null);
        }
        else if (IsKnown(view))
        {
            Show(PageMode.Ready, view);

            return view;
        }
        else
        {
            Show(PageMode.NotFound, null);
        }

        return null;
    }

    /// <summary>
    /// Shows a mode with a view.
    /// </summary>
    /// <param name="mode">The mode</param>
    /// <param name="view">The view, or <see langword="null" /> for none</param>
    private void Show(PageMode mode, ProfileView? view)
    {
        Mode = mode;
        View = view;
        HeldGoodLinks = null;

        OnShown(mode, view);
        StateHasChanged();
    }

    /// <summary>
    /// Answers a notice of the server state: it only hands the work to the page's context and never blocks the follower.
    /// </summary>
    /// <param name="sender">The server state</param>
    /// <param name="arguments">The notice</param>
    private void OnStateChanged(object? sender, ServerStateChangedEventArgs arguments)
    {
        if (_isDisposed || arguments.Kind == ServerStateChangeKind.Companion || (arguments.Kind == ServerStateChangeKind.TradeRoutes && FollowsTradeRoutes == false))
        {
            return;
        }

        _ = InvokeAsync(() => ReadAfterNoticeAsync(arguments));
    }

    /// <summary>
    /// Clears the region groups when a notice names their profile and the server no longer holds it, without a read.
    /// </summary>
    /// <param name="profileId">The profile the notice names, or <see langword="null" /> for none</param>
    private void ClearGroupsOfDeleted(Guid? profileId)
    {
        if (RegionGroups is { } groups && profileId == groups.ProfileId && State.Profiles.All(profile => profile.Id != groups.ProfileId))
        {
            groups.Clear(groups.ProfileId);
        }
    }

    /// <summary>
    /// Reads again when a notice concerns the page's profile.
    /// </summary>
    /// <param name="arguments">The notice</param>
    /// <returns>A task that completes when the page shows the newest state</returns>
    private async Task ReadAfterNoticeAsync(ServerStateChangedEventArgs arguments)
    {
        if (_isDisposed)
        {
            return;
        }

        if (Mode == PageMode.Failed || _isGroupsFailed)
        {
            ClearGroupsOfDeleted(arguments.ProfileId);

            return;
        }

        var concerns = arguments.Kind == ServerStateChangeKind.Catalog
                       || arguments.ProfileId is null
                       || arguments.ProfileId == _readProfile
                       || (FollowsNewestProfile && State.NewestProfile != _readProfile);

        if (concerns)
        {
            await LoadAsync(arguments.Kind is not (ServerStateChangeKind.Icons or ServerStateChangeKind.TradeRoutes)).ConfigureAwait(true);
        }
    }

    #endregion // Methods

    #region ComponentBase

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _cancellation = CancellationTokenSource.CreateLinkedTokenSource(HttpContext?.RequestAborted ?? CancellationToken.None);
        _cancellationToken = _cancellation.Token;
        ReplaceDetailsCancellation();
        State.Changed += OnStateChanged;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        var key = AddressKey;

        if (key.Equals(_addressKey))
        {
            return Task.CompletedTask;
        }

        _addressKey = key;
        _isReadAside = false;

        OpenPage();
        ReplaceDetailsCancellation();
        ClearDetails();

        return LoadAsync(true);
    }

    #endregion // ComponentBase

    #region IDisposable

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the page's subscription and cancels its reads.
    /// </summary>
    /// <param name="disposing"><see langword="true" /> when called from <see cref="Dispose()" /></param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing == false || _isDisposed)
        {
            return;
        }

        _isDisposed = true;
        State.Changed -= OnStateChanged;
        _cancellation?.Cancel();
        _detailsCancellation?.Cancel();
        _detailsCancellation?.Dispose();
        _cancellation?.Dispose();
    }

    #endregion // IDisposable
}