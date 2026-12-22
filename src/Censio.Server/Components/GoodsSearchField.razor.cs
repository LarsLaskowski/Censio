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

    /// <summary>
    /// A rejected text, given to the text field as its value only while the field takes its state back.
    /// </summary>
    private string? _rejected;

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
    /// Hands a text on only while the field still holds it. The text field applies a text it read before the text was
    /// dropped; such a text is not handed on, and the text field is given its state from before again.
    /// </summary>
    /// <param name="value">The text the text field applies</param>
    /// <returns>A task that completes when the text has been handled</returns>
    private Task ApplyAsync(string? value)
    {
        var text = value ?? string.Empty;
        var held = _text;

        if (text == (held ?? string.Empty))
        {
            return ValueChanged.InvokeAsync(text);
        }

        // The text field takes a parameter only when it differs from the one before, so it is shown the text first.
        RenderState(text, text);
        RenderState(held, null);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Renders the text field with a text in the field and, when one was rejected, that text as its value.
    /// </summary>
    /// <param name="text">The text in the field</param>
    /// <param name="rejected">The rejected text, or <see langword="null"/> to show the applied text as the value</param>
    private void RenderState(string? text, string? rejected)
    {
        _text = text;
        _rejected = rejected;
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