using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Pages;

/// <summary>
/// The trade routes of a profile.
/// </summary>
public partial class TradeRoutes
{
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

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Builds the options of the filter fields for the shown language.
    /// </summary>
    /// <param name="routes">The trade routes of the shown view</param>
    /// <returns>The options</returns>
    protected virtual TradeRouteFilterOptions BuildOptions(TradeRoutesView routes)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods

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