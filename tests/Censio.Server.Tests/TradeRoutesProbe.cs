using Censio.Server.Components.Pages;

namespace Censio.Server.Tests;

/// <summary>
/// The trade routes page that counts the builds of its filter options, for the tests of how often they are derived, and gives its held good links, for the tests of what the page keeps.
/// </summary>
public sealed class TradeRoutesProbe : TradeRoutes
{
    #region Properties

    /// <summary>
    /// Gets the number of times the options were built.
    /// </summary>
    public int Builds { get; private set; }

    /// <summary>
    /// Gets the good links the page holds.
    /// </summary>
    public RouteGoodLinks? HeldLinks => HeldGoodLinks;

    #endregion // Properties

    #region TradeRoutes

    /// <inheritdoc />
    protected override TradeRouteFilterOptions BuildOptions(TradeRoutesView routes)
    {
        Builds++;

        return base.BuildOptions(routes);
    }

    #endregion // TradeRoutes
}