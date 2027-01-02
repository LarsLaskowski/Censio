using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Pages;

/// <summary>
/// The goods search of a profile: the goods the latest tick carries and the islands that carry a selected good.
/// </summary>
public partial class GoodsSearch
{
    #region Fields

    /// <summary>
    /// The good of the address the page last showed.
    /// </summary>
    private string? _shownGood;

    /// <summary>
    /// The applied text of the search field.
    /// </summary>
    private string _searchText = string.Empty;

    /// <summary>
    /// The search field, once rendered.
    /// </summary>
    private GoodsSearchField? _field;

    /// <summary>
    /// The match of the last search, held only while the list is shown.
    /// </summary>
    private GoodsMatch? _match;

    /// <summary>
    /// The goods the last search ran over, held only while the list is shown.
    /// </summary>
    private GoodsView? _matchedGoods;

    /// <summary>
    /// The normalized text of the last search.
    /// </summary>
    private string _matchedText = string.Empty;

    /// <summary>
    /// The language of the last search.
    /// </summary>
    private UiLanguage _matchedLanguage;

    #endregion // Fields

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

    /// <summary>
    /// Gets the heading of the page: the goods search while it shows figures, else the regions heading of the data pages.
    /// </summary>
    private string Heading => Mode == PageMode.Ready ? Texts.GoodsEntry : Texts.RegionsEntry;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Finds the goods that match a normalized search text.
    /// </summary>
    /// <param name="goods">The goods search of the shown view</param>
    /// <param name="text">The normalized search text</param>
    /// <returns>The match</returns>
    protected virtual GoodsMatch FindMatch(GoodsView goods, string text)
    {
        return GoodsMatcher.Find(goods.Goods, text, Language);
    }

    /// <summary>
    /// Empties the applied text and the field, so that a text not yet applied never takes effect.
    /// </summary>
    private void EmptySearch()
    {
        _searchText = string.Empty;
        _field?.Empty();
    }

    /// <summary>
    /// Determines whether the list of goods is shown in place of the result.
    /// </summary>
    /// <param name="goods">The goods search of the shown view</param>
    /// <returns><see langword="true"/> when the field holds a text or no good is addressed</returns>
    private bool IsListShown(GoodsView goods)
    {
        return GoodsMatcher.Normalize(_searchText).Length > 0 || goods.Request.ProductGuid is null;
    }

    /// <summary>
    /// Gets the goods that match the search text, found again only when the text, the goods or the language changed.
    /// </summary>
    /// <param name="goods">The goods search of the shown view</param>
    /// <returns>The match</returns>
    private GoodsMatch GetMatch(GoodsView goods)
    {
        var text = GoodsMatcher.Normalize(_searchText);

        if (_match is null || ReferenceEquals(_matchedGoods, goods) == false || _matchedText != text || _matchedLanguage != Language)
        {
            _match = FindMatch(goods, text);
            _matchedGoods = goods;
            _matchedText = text;
            _matchedLanguage = Language;
        }

        return _match;
    }

    /// <summary>
    /// Gives the tables of a result: one per region with islands, then the total when there are two or more regions.
    /// </summary>
    /// <param name="result">The result</param>
    /// <returns>The tables with their region, island rows, label of the sum row and sums</returns>
    private IEnumerable<(GoodRegionView? Region, IReadOnlyList<GoodIslandRow> Rows, string Label, GoodSums Sums)> ResultTables(GoodResultView result)
    {
        foreach (var region in PageNames.OrderRegions(result.Regions, item => item.Region, Language))
        {
            yield return (region, PageNames.OrderIslands(region.Islands, row => row.Key, row => row.Name, Language), Texts.RowSum, region.Sum);
        }

        if (result.Regions.Count > 1)
        {
            yield return (null, [], Texts.RowTotal, result.Total);
        }
    }

    #endregion // Methods

    #region ComponentBase

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        if (View?.Goods is not { } goods || IsListShown(goods) == false)
        {
            _match = null;
            _matchedGoods = null;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Good != _shownGood)
        {
            _shownGood = Good;
            EmptySearch();
        }
    }

    #endregion // ComponentBase

    #region DataPageBase

    /// <inheritdoc />
    protected override object AddressKey => ValueTuple.Create(Profile, Good);

    /// <inheritdoc />
    protected override bool FollowsNewestProfile => Profile is null;

    /// <inheritdoc />
    protected override GoodsRequest? GoodsRequest => new(PageAddress.TryParseGood(Good, out var productGuid) ? productGuid : null);

    /// <inheritdoc />
    protected override bool ReadsDeficitCoverage => GoodsRequest?.ProductGuid is not null;

    /// <inheritdoc />
    protected override bool HasData(ProfileView view)
    {
        return view.AsOf is not null;
    }

    /// <inheritdoc />
    protected override PageMode ResolveTarget(out Guid profileId, out IslandKey? island)
    {
        island = null;

        if (Profile is not null)
        {
            return PageAddress.TryParseProfile(Profile, out profileId) && (Good is null || PageAddress.TryParseGood(Good, out _))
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
        return view.Goods is not null;
    }

    #endregion // DataPageBase
}