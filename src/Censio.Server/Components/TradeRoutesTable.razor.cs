using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// The table of trade routes, with their ships, problems and stations.
/// </summary>
public partial class TradeRoutesTable
{
    #region Properties

    /// <summary>
    /// Gets or sets the routes.
    /// </summary>
    [Parameter]
    public IReadOnlyList<TradeRouteView> Routes { get; set; } = [];

    /// <summary>
    /// Gets or sets the profile the route names link to, or <see langword="null"/> to show them as text.
    /// </summary>
    [Parameter]
    public Guid? LinkProfile { get; set; }

    /// <summary>
    /// Gets or sets the addresses the island names link to, or <see langword="null" /> to show them as text.
    /// </summary>
    [Parameter]
    public IslandAddresses? Addresses { get; set; }

    /// <summary>
    /// Gets or sets the links of the goods column, or <see langword="null" /> to show the table without it.
    /// </summary>
    [Parameter]
    public RouteGoodLinks? GoodLinks { get; set; }

    /// <summary>
    /// Gets or sets the ID of the highlighted route, or <see langword="null"/> for none.
    /// </summary>
    [Parameter]
    public int? HighlightedRoute { get; set; }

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
    /// Shows a count, in the error colour when it is above 0.
    /// </summary>
    /// <param name="value">The count</param>
    /// <returns>The markup of the count</returns>
    private static RenderFragment Count(int value)
    {
        return builder =>
               {
                   if (value > 0)
                   {
                       builder.OpenElement(0, "span");
                       builder.AddAttribute(1, "class", "mud-error-text");
                       builder.AddContent(2, PageFormat.Count(value));
                       builder.CloseElement();
                   }
                   else
                   {
                       builder.AddContent(3, PageFormat.Count(value));
                   }
               };
    }

    /// <summary>
    /// Tells whether a route is the highlighted one.
    /// </summary>
    /// <param name="route">The route</param>
    /// <returns><see langword="true"/> when the route has the highlighted ID</returns>
    private bool IsHighlighted(TradeRouteView route)
    {
        return route.Id == HighlightedRoute;
    }

    #endregion // Methods
}