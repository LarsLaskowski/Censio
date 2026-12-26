using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// The filter fields of a region page with their reset button and status message.
/// </summary>
public sealed partial class RegionFilterBar
{
    #region Properties

    /// <summary>
    /// Gets or sets the values the fields offer.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public RegionFilterOptions Options { get; set; } = new()
                                                       {
                                                           Statuses = [],
                                                           Goods = [],
                                                           Islands = []
                                                       };

    /// <summary>
    /// Gets or sets the chosen values.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public RegionFilterChoices Choices { get; set; } = new();

    /// <summary>
    /// Gets or sets the status message for assistive technology, empty without a filter.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the callback called after a change of the choices.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public EventCallback Changed { get; set; }

    #endregion // Properties
}