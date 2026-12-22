using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// A filter field of the trade routes page with its chosen options.
/// </summary>
/// <typeparam name="TKey">The type of the key of the options</typeparam>
public sealed partial class RouteFilterField<TKey>
    where TKey : notnull
{
    #region Properties

    /// <summary>
    /// Gets or sets the ID of the input.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string InputId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the label of the field.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the options of the field.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<RouteFilterOption<TKey>> Options { get; set; } = [];

    /// <summary>
    /// Gets or sets the chosen options.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<RouteFilterOption<TKey>> Chosen { get; set; } = [];

    /// <summary>
    /// Gets or sets the callback that receives the chosen options.
    /// </summary>
    [Parameter]
    public EventCallback<IReadOnlyList<RouteFilterOption<TKey>>> ChosenChanged { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only one option can be chosen.
    /// </summary>
    [Parameter]
    public bool IsSingle { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the typed text is matched against the names of both languages.
    /// </summary>
    [Parameter]
    public bool MatchesBothLanguages { get; set; }

    /// <summary>
    /// Gets or sets the language shown.
    /// </summary>
    [CascadingParameter]
    public UiLanguage Language { get; set; }

    /// <summary>
    /// Gets or sets the texts of the language shown.
    /// </summary>
    [CascadingParameter]
    public UiTexts Texts { get; set; } = UiTexts.For(UiLanguage.English);

    #endregion // Properties

    #region Methods

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Puts the focus into the field without scrolling.
    /// </summary>
    /// <returns>A task that completes when the field has been asked to take the focus</returns>
    public Task FocusAsync()
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Empties the typed text of the field.
    /// </summary>
    /// <returns>A task that completes when the field is empty</returns>
    public Task EmptyAsync()
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}