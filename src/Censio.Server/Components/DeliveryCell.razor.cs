using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// The cell of the routes that deliver a good to an island or take it away.
/// </summary>
public partial class DeliveryCell
{
    #region Constants

    /// <summary>
    /// The most routes the cell names.
    /// </summary>
    private const int MaxRoutes = 3;

    #endregion // Constants

    #region Properties

    /// <summary>
    /// Gets or sets the profile identity.
    /// </summary>
    [Parameter]
    public Guid ProfileId { get; set; }

    /// <summary>
    /// Gets or sets the addresses the island names link to, or <see langword="null" /> to show them as text.
    /// </summary>
    [Parameter]
    public IslandAddresses? Addresses { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the routes take the good away instead of delivering it.
    /// </summary>
    [Parameter]
    public bool IsOutgoing { get; set; }

    /// <summary>
    /// Gets or sets the routes of the good in the shown direction.
    /// </summary>
    [Parameter]
    public IReadOnlyList<RouteDelivery> Deliveries { get; set; } = [];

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
}