using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Pages;

/// <summary>
/// The shared behavior of the pages of a region, addressed by a profile and a session GUID of the region.
/// </summary>
public abstract class RegionPageBase : DataPageBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the profile identity from the address.
    /// </summary>
    [Parameter]
    public string? Profile { get; set; }

    /// <summary>
    /// Gets or sets the session GUID of the region from the address.
    /// </summary>
    [Parameter]
    public string? Session { get; set; }

    /// <summary>
    /// Gets the region page the page shows.
    /// </summary>
    protected abstract RegionPage Page { get; }

    #endregion // Properties

    #region DataPageBase

    /// <inheritdoc />
    protected override object AddressKey => ValueTuple.Create(Profile, Session);

    /// <inheritdoc />
    protected override int? NavigationSession => SessionOf(Session);

    /// <inheritdoc />
    protected override RegionPage? NavigationPage => Page;

    /// <inheritdoc />
    protected override RegionPageRequest? RegionRequest => PageAddress.TryParseSession(Session, out var sessionGuid)
                                                               ? new RegionPageRequest(sessionGuid, Page)
                                                               : null;

    /// <inheritdoc />
    protected override PageMode ResolveTarget(out Guid profileId, out IslandKey? island)
    {
        island = null;

        return PageAddress.TryParseProfile(Profile, out profileId) && PageAddress.TryParseSession(Session, out _)
                   ? PageMode.Loading
                   : PageMode.NotFound;
    }

    /// <inheritdoc />
    protected override bool IsKnown(ProfileView view)
    {
        return view.RegionOf(Page) is { } region && PageAddress.TryParseSession(Session, out var sessionGuid) && region.SessionGuids.Contains(sessionGuid);
    }

    #endregion // DataPageBase
}