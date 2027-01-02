using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// The cell of the delta of a good on an island, marked when trade routes cover its deficit or when the production at
/// full output would meet it.
/// </summary>
public partial class DeltaCell
{
    #region Properties

    /// <summary>
    /// Gets or sets the delta.
    /// </summary>
    [Parameter]
    public float? Delta { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether trade routes cover the deficit.
    /// </summary>
    [Parameter]
    public bool IsCovered { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the island's production at full output would meet the deficit.
    /// </summary>
    [Parameter]
    public bool IsSufficientAtFullProduction { get; set; }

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
    /// Gives the text of the marker of the deficit; the coverage by trade routes takes precedence.
    /// </summary>
    /// <returns>The text, or <see langword="null"/> without a marker</returns>
    private string? MarkerText()
    {
        if (IsCovered)
        {
            return Texts.CoveredByTradeRoute;
        }

        if (IsSufficientAtFullProduction)
        {
            return Texts.SufficientAtFullProduction;
        }

        return null;
    }

    #endregion // Methods
}