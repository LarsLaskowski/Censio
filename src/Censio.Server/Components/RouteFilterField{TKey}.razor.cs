using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

using MudBlazor;

namespace Censio.Server.Components;

/// <summary>
/// A filter field with its chosen options.
/// </summary>
/// <typeparam name="TKey">The type of the key of the options</typeparam>
public sealed partial class RouteFilterField<TKey>
    where TKey : notnull
{
    #region Fields

    /// <summary>
    /// The autocomplete field, once rendered.
    /// </summary>
    private MudAutocomplete<RouteFilterOption<TKey>>? _autocomplete;

    /// <summary>
    /// The number of options that matched the last search.
    /// </summary>
    private int _matchCount;

    #endregion // Fields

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
    /// Gets or sets a value indicating whether the options are shown without their number.
    /// </summary>
    [Parameter]
    public bool HidesCount { get; set; }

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

    /// <summary>
    /// Gets or sets the JavaScript runtime.
    /// </summary>
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Puts the focus into the field without scrolling.
    /// </summary>
    /// <returns>A task that completes when the field has been asked to take the focus</returns>
    public async Task FocusAsync()
    {
        try
        {
            await JsRuntime.InvokeVoidAsync("censio.focusField", InputId).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException or OperationCanceledException)
        {
            // The focus stays where it is: moving it is a convenience
        }
    }

    /// <summary>
    /// Empties the typed text of the field.
    /// </summary>
    /// <returns>A task that completes when the field is empty</returns>
    public Task EmptyAsync()
    {
        return _autocomplete?.ClearAsync() ?? Task.CompletedTask;
    }

    /// <summary>
    /// Gets the shown name of an option.
    /// </summary>
    /// <param name="option">The option, or <see langword="null"/></param>
    /// <returns>The name, empty without an option</returns>
    private string NameOf(RouteFilterOption<TKey>? option)
    {
        return option?.Name.For(Language) ?? string.Empty;
    }

    /// <summary>
    /// Finds the options that match the typed text.
    /// </summary>
    /// <param name="text">The typed text</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The options shown</returns>
    private Task<IEnumerable<RouteFilterOption<TKey>>?> SearchAsync(string? text, CancellationToken cancellationToken)
    {
        var match = RouteFilterMatcher.Find(Options, text, Language, MatchesBothLanguages);

        _matchCount = match.Count;

        return Task.FromResult<IEnumerable<RouteFilterOption<TKey>>?>(match.Shown);
    }

    /// <summary>
    /// Adds a chosen option, or replaces the chosen one in a single field, and empties the field.
    /// </summary>
    /// <param name="option">The option, or <see langword="null"/> when the field is emptied</param>
    /// <returns>A task that completes when the choice is handed on</returns>
    private async Task ChooseAsync(RouteFilterOption<TKey>? option)
    {
        if (option is null)
        {
            return;
        }

        var handled = Task.CompletedTask;

        if (Chosen.All(chosen => EqualityComparer<TKey>.Default.Equals(chosen.Key, option.Key) == false))
        {
            handled = ChosenChanged.InvokeAsync(IsSingle ? [option] : [.. Chosen, option]);
        }

        // The field is emptied while the choice is handled, so a text typed meanwhile is kept
        await EmptyAsync().ConfigureAwait(true);
        await handled.ConfigureAwait(true);
    }

    /// <summary>
    /// Removes a chosen option and puts the focus into the field.
    /// </summary>
    /// <param name="option">The option</param>
    /// <returns>A task that completes when the field has been asked to take the focus</returns>
    private async Task RemoveAsync(RouteFilterOption<TKey> option)
    {
        var handled = ChosenChanged.InvokeAsync([.. Chosen.Where(chosen => ReferenceEquals(chosen, option) == false)]);

        await FocusAsync().ConfigureAwait(true);
        await handled.ConfigureAwait(true);
    }

    #endregion // Methods
}