namespace Censio.Server.Components.Pages;

/// <summary>
/// The economics of a region.
/// </summary>
public partial class RegionEconomics
{
    #region Properties

    /// <summary>
    /// Gets the heading of the page: the economics once it is shown.
    /// </summary>
    private string Heading => Mode == PageMode.Ready
                                  ? Texts.Economics
                                  : Texts.RegionsEntry;

    #endregion // Properties

    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable RH2003
    /// <summary>
    /// Gives the CSS class of a profit.
    /// </summary>
    /// <param name="profit">The profit</param>
    /// <returns>The error text class for a negative profit, otherwise <see langword="null"/></returns>
    internal static string? ProfitClass(long profit)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods

    #region RegionPageBase

    /// <inheritdoc />
    protected override RegionPage Page => RegionPage.Economics;

    #endregion // RegionPageBase
}