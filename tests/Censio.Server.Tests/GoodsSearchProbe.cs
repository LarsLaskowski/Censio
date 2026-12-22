using Censio.Server.Components.Pages;

namespace Censio.Server.Tests;

/// <summary>
/// The goods search page that also gives the goods search of the view it shows, for the tests of what the page keeps, and
/// counts the matches, for the tests of how often the goods are matched.
/// </summary>
public sealed class GoodsSearchProbe : GoodsSearch
{
    #region Properties

    /// <summary>
    /// Gets the goods search of the shown view, or <see langword="null" /> when the page shows none.
    /// </summary>
    public GoodsView? ShownGoods => View?.Goods;

    /// <summary>
    /// Gets the number of times the goods were matched.
    /// </summary>
    public int Matches { get; private set; }

    #endregion // Properties

    #region GoodsSearch

    /// <inheritdoc />
    protected override GoodsMatch FindMatch(GoodsView goods, string text)
    {
        Matches++;

        return base.FindMatch(goods, text);
    }

    #endregion // GoodsSearch
}