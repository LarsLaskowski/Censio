namespace Censio.Server.Components.Pages;

/// <summary>
/// The workforce of a region.
/// </summary>
public partial class RegionWorkforce
{
    #region Properties

    /// <summary>
    /// Gets the heading of the page: the workforce once it is shown.
    /// </summary>
    private string Heading => Mode == PageMode.Ready
                                  ? Texts.Workforce
                                  : Texts.RegionsEntry;

    #endregion // Properties

    #region RegionPageBase

    /// <inheritdoc />
#pragma warning disable CA1065, RH2003 // Skeleton: removed with the implementation
    protected override RegionPage Page => throw new NotImplementedException();
#pragma warning restore CA1065, RH2003

    #endregion // RegionPageBase

    #region DataPageBase

    /// <inheritdoc />
#pragma warning disable CA1065, RH2003 // Skeleton: removed with the implementation
    protected override RegionPageRequest? RegionRequest => throw new NotImplementedException();
#pragma warning restore CA1065, RH2003

    /// <inheritdoc />
    protected override void OnShown(PageMode mode, ProfileView? view)
    {
#pragma warning disable RH2003 // Skeleton: removed with the implementation
        throw new NotImplementedException();
#pragma warning restore RH2003
    }

    #endregion // DataPageBase
}