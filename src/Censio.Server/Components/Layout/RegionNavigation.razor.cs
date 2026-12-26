using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Layout;

/// <summary>
/// The region groups of the navigation.
/// </summary>
public sealed partial class RegionNavigation : IDisposable
{
    #region Properties

    /// <summary>
    /// Gets or sets the region groups shown.
    /// </summary>
    [Parameter]
    public RegionGroups Groups { get; set; } = null!;

    /// <summary>
    /// Gets or sets the language shown.
    /// </summary>
    [Parameter]
    public UiLanguage Language { get; set; }

    /// <summary>
    /// Gets or sets the texts of the language shown.
    /// </summary>
    [Parameter]
    public UiTexts Texts { get; set; } = UiTexts.For(UiLanguage.English);

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Gives the entries of a region's group, each leading to the page of the region's smallest session.
    /// </summary>
    /// <param name="region">The region</param>
    /// <returns>The region page, the address and the text of each entry</returns>
    private IReadOnlyList<(RegionPage? Page, string Address, string Text)> EntriesOf(NavigationRegion region)
    {
        var profileId = Groups.ProfileId;
        var sessionGuid = region.SessionGuids[0];

        return [
                   (null, PageAddress.RegionLink(profileId, sessionGuid), Texts.ColumnIslands),
                   (RegionPage.Balance, PageAddress.BalanceLink(profileId, sessionGuid), Texts.GoodsBalance),
                   (RegionPage.Efficiency, PageAddress.EfficiencyLink(profileId, sessionGuid), Texts.Efficiency),
                   (RegionPage.Economics, PageAddress.EconomicsLink(profileId, sessionGuid), Texts.Economics),
                   (RegionPage.Workforce, PageAddress.WorkforceLink(profileId, sessionGuid), Texts.Workforce)
               ];
    }

    /// <summary>
    /// Follows the groups: it only hands the work to the component's context.
    /// </summary>
    /// <param name="sender">The region groups</param>
    /// <param name="arguments">Nothing</param>
    private void OnGroupsChanged(object? sender, EventArgs arguments)
    {
        _ = InvokeAsync(StateHasChanged);
    }

    #endregion // Methods

    #region ComponentBase

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Groups.Changed += OnGroupsChanged;
    }

    #endregion // ComponentBase

    #region IDisposable

    /// <inheritdoc />
    public void Dispose()
    {
        Groups.Changed -= OnGroupsChanged;
    }

    #endregion // IDisposable
}