using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// A card of the start page that leads to a data page.
/// </summary>
public sealed partial class StartCard
{
    #region Properties

    /// <summary>
    /// Gets or sets the icon.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Icon { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address the card leads to.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Href { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the name of the page.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the page.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Description { get; set; } = string.Empty;

    #endregion // Properties
}