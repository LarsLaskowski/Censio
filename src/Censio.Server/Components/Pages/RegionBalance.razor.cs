using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Pages;

/// <summary>
/// The goods balance of a region.
/// </summary>
public partial class RegionBalance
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

    #endregion // Properties

    #region DataPageBase

    /// <inheritdoc />
    protected override object AddressKey => ValueTuple.Create(Profile, Session);

    /// <inheritdoc />
    protected override int? BalanceSession => null;

    /// <inheritdoc />
#pragma warning disable RH2003 // Skeleton: removed with the implementation
    protected override PageMode ResolveTarget(out Guid profileId, out IslandKey? island)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

    /// <inheritdoc />
#pragma warning disable RH2003 // Skeleton: removed with the implementation
    protected override bool IsKnown(ProfileView view)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

    #endregion // DataPageBase
}