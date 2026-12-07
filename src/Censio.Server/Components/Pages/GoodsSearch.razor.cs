using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Pages;

/// <summary>
/// The goods search of a profile: the goods the latest tick carries and the islands that carry a selected good.
/// </summary>
public partial class GoodsSearch
{
    #region Properties

    /// <summary>
    /// Gets or sets the profile identity from the address, or <see langword="null"/> for the newest profile.
    /// </summary>
    [Parameter]
    public string? Profile { get; set; }

    /// <summary>
    /// Gets or sets the product GUID of the selected good from the address, or <see langword="null"/> for the list.
    /// </summary>
    [Parameter]
    public string? Good { get; set; }

    #endregion // Properties

    #region DataPageBase

    /// <inheritdoc />
    protected override object AddressKey => ValueTuple.Create(Profile, Good);

    /// <inheritdoc />
    protected override bool FollowsNewestProfile => Profile is null;

    /// <inheritdoc />
    protected override GoodsRequest? GoodsRequest => new(PageAddress.TryParseGood(Good, out var productGuid) ? productGuid : null);

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <inheritdoc />
    protected override bool HasData(ProfileView view)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <inheritdoc />
    protected override PageMode ResolveTarget(out Guid profileId, out IslandKey? island)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <inheritdoc />
    protected override bool IsKnown(ProfileView view)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

    #endregion // DataPageBase
}