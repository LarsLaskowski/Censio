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

    /// <summary>
    /// Gets the heading of the page: the goods balance once it is shown.
    /// </summary>
    private string Heading => Mode == PageMode.Ready
                                  ? Texts.GoodsBalance
                                  : Texts.RegionsEntry;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Gives the region delta of a row rounded as the shown text is.
    /// </summary>
    /// <param name="row">The row</param>
    /// <returns>The rounded delta, zero when there is none</returns>
    private static double RoundedDelta(BalanceRow row)
    {
        return row.Delta is { } delta
                   ? PageFormat.Round(delta)
                   : 0;
    }

    /// <summary>
    /// Gives the colour class of a status.
    /// </summary>
    /// <param name="status">The status</param>
    /// <returns>The class, or <see langword="null" /> for the text colour</returns>
    private static string? StatusClass(BalanceStatus status)
    {
        return status switch
               {
                   BalanceStatus.Deficit => "mud-error-text",
                   BalanceStatus.Surplus => "mud-success-text",
                   _ => null
               };
    }

    /// <summary>
    /// Orders the rows by status, rounded region delta (most negative first under deficit, largest first otherwise), shown name and product GUID.
    /// </summary>
    /// <param name="balance">The balance</param>
    /// <returns>The rows</returns>
    private IEnumerable<BalanceRow> OrderedRows(RegionBalanceView balance)
    {
        return balance.Rows.OrderBy(row => row.Status)
                           .ThenBy(row => row.Status == BalanceStatus.Deficit ? RoundedDelta(row) : -RoundedDelta(row))
                           .ThenBy(row => row.Name.For(Language), StringComparer.OrdinalIgnoreCase)
                           .ThenBy(row => row.ProductGuid);
    }

    /// <summary>
    /// Gives the word of a status in the shown language.
    /// </summary>
    /// <param name="status">The status</param>
    /// <returns>The word</returns>
    private string StatusWord(BalanceStatus status)
    {
        return status switch
               {
                   BalanceStatus.Deficit => Texts.StatusDeficit,
                   BalanceStatus.Coverable => Texts.StatusCoverable,
                   _ => Texts.StatusSurplus
               };
    }

    #endregion // Methods

    #region DataPageBase

    /// <inheritdoc />
    protected override object AddressKey => ValueTuple.Create(Profile, Session);

    /// <inheritdoc />
    protected override int? BalanceSession => PageAddress.TryParseSession(Session, out var sessionGuid)
                                                  ? sessionGuid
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
        return view.Balance is { } balance && PageAddress.TryParseSession(Session, out var sessionGuid) && balance.Region.SessionGuids.Contains(sessionGuid);
    }

    #endregion // DataPageBase
}