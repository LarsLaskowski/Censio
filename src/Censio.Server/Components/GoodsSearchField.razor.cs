using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// The search field of the goods search with its clear button.
/// </summary>
public sealed partial class GoodsSearchField
{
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

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Empties the text in the field.
    /// </summary>
    public void Empty()
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Sets the text in the field back to the applied text, so that a text not yet applied is dropped.
    /// </summary>
    public void DropPendingText()
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}