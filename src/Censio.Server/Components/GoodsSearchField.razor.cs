using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace Censio.Server.Components;

/// <summary>
/// The search field of the goods search with its clear button.
/// </summary>
public sealed partial class GoodsSearchField
{
    #region Fields

    /// <summary>
    /// The text field.
    /// </summary>
    private MudTextField<string>? _input;

    /// <summary>
    /// The text in the field, applied or not.
    /// </summary>
    private string? _text;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets or sets the applied search text.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the callback that receives an applied search text.
    /// </summary>
    [Parameter]
    public EventCallback<string> ValueChanged { get; set; }

    /// <summary>
    /// Gets or sets the texts of the language shown.
    /// </summary>
    [CascadingParameter]
    public UiTexts Texts { get; set; } = UiTexts.For(UiLanguage.English);

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Empties the text in the field.
    /// </summary>
    public void Empty()
    {
        _text = string.Empty;
        StateHasChanged();
    }

    /// <summary>
    /// Sets the text in the field back to the applied text, so that a text not yet applied is dropped.
    /// </summary>
    public void DropPendingText()
    {
        _text = Value;
        StateHasChanged();
    }

    /// <summary>
    /// Empties the field, hands the empty text on and puts the focus into the field.
    /// </summary>
    /// <returns>A task that completes when the field has the focus</returns>
    private async Task ClearAsync()
    {
        _text = string.Empty;

        await ValueChanged.InvokeAsync(string.Empty).ConfigureAwait(true);
        await _input!.FocusAsync().ConfigureAwait(true);
    }

    #endregion // Methods

    #region ComponentBase

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _text = Value;
    }

    #endregion // ComponentBase
}