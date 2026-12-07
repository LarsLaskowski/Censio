using Censio.Server.Components.Pages;

namespace Censio.Server.Tests;

/// <summary>
/// The goods search page that also gives the goods search of the view it shows, for the tests of what the page keeps.
/// </summary>
public sealed class GoodsSearchProbe : GoodsSearch
{
    #region Properties

    /// <summary>
    /// Gets the goods search of the shown view, or <see langword="null" /> when the page shows none.
    /// </summary>
    public GoodsView? ShownGoods => View?.Goods;

    #endregion // Properties
}