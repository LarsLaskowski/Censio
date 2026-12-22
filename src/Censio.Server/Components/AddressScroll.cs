using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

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

    /// <summary>
    /// Gets or sets the JavaScript runtime.
    /// </summary>
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;

    #endregion // Properties

    #region ComponentBase

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender == false || Target is not { } target)
        {
            return;
        }

        try
        {
            await JsRuntime.InvokeVoidAsync("censio.scrollToElement", target).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException or OperationCanceledException)
        {
            // The page stays where it is: the scroll is a convenience
        }
    }

    #endregion // ComponentBase
}