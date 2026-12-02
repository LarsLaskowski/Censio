using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// An island cell of the goods balance of a region: the shown islands as links to the good's page with their deltas, then the count of the others, or a dash.
/// </summary>
public partial class BalanceIslandCell
{
    #region Properties

    /// <summary>
    /// Gets or sets the profile identity.
    /// </summary>
    [Parameter]
    public Guid ProfileId { get; set; }

    /// <summary>
    /// Gets or sets the product GUID of the good.
    /// </summary>
    [Parameter]
    public int ProductGuid { get; set; }

    /// <summary>
    /// Gets or sets the shown islands.
    /// </summary>
    [Parameter]
    public IReadOnlyList<BalanceIsland> Islands { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of islands before the limit.
    /// </summary>
    [Parameter]
    public int Count { get; set; }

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