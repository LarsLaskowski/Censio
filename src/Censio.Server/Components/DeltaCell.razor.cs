using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// The cell of the delta of a good on an island, marked when trade routes cover its deficit.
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
}