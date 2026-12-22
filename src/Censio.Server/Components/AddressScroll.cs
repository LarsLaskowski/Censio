using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// Scrolls once to the element an address names; renders nothing.
/// </summary>
public sealed class AddressScroll : ComponentBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the ID of the element to scroll to, or <see langword="null"/> for none.
    /// </summary>
    [Parameter]
    public string? Target { get; set; }

    #endregion // Properties
}