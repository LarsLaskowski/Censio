using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components;

/// <summary>
/// The filter fields of a region page with their reset button and status message.
/// </summary>
public sealed partial class RegionFilterBar
{
    #region Fields

    /// <summary>
    /// The options the arranged ones were built from.
    /// </summary>
    private RegionFilterOptions? _source;

    /// <summary>
    /// The language the options were arranged for.
    /// </summary>
    private UiLanguage _arrangedLanguage;

    /// <summary>
    /// The options in the order shown.
    /// </summary>
    private RegionFilterOptions _arranged = new()
                                            {
                                                Statuses = [],
                                                Goods = [],
                                                Islands = []
                                            };

    /// <summary>
    /// The status field, once rendered.
    /// </summary>
    private RouteFilterField<BalanceStatus>? _statusField;

    /// <summary>
    /// The good field, once rendered.
    /// </summary>
    private RouteFilterField<int>? _goodField;

    /// <summary>
    /// The island field, once rendered.
    /// </summary>
    private RouteFilterField<IslandKey>? _islandField;

    #endregion // Fields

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

    /// <summary>
    /// Takes the chosen statuses and reports the change.
    /// </summary>
    /// <param name="chosen">The chosen statuses</param>
    /// <returns>A task that completes when the change is handled</returns>
    private Task ChooseStatusesAsync(IReadOnlyList<RouteFilterOption<BalanceStatus>> chosen)
    {
        Choices.Statuses = chosen;

        return Changed.InvokeAsync();
    }

    /// <summary>
    /// Takes the chosen goods and reports the change.
    /// </summary>
    /// <param name="chosen">The chosen goods</param>
    /// <returns>A task that completes when the change is handled</returns>
    private Task ChooseGoodsAsync(IReadOnlyList<RouteFilterOption<int>> chosen)
    {
        Choices.Goods = chosen;

        return Changed.InvokeAsync();
    }

    /// <summary>
    /// Takes the chosen islands and reports the change.
    /// </summary>
    /// <param name="chosen">The chosen islands</param>
    /// <returns>A task that completes when the change is handled</returns>
    private Task ChooseIslandsAsync(IReadOnlyList<RouteFilterOption<IslandKey>> chosen)
    {
        Choices.Islands = chosen;

        return Changed.InvokeAsync();
    }

    /// <summary>
    /// Clears every choice and typed text and puts the focus into the first field.
    /// </summary>
    /// <returns>A task that completes when the change is handled</returns>
    private async Task ResetAsync()
    {
        await (_statusField?.EmptyAsync() ?? Task.CompletedTask).ConfigureAwait(true);
        await (_goodField?.EmptyAsync() ?? Task.CompletedTask).ConfigureAwait(true);
        await (_islandField?.EmptyAsync() ?? Task.CompletedTask).ConfigureAwait(true);

        Choices.Clear();

        var handled = Changed.InvokeAsync();

        await FocusFirstAsync().ConfigureAwait(true);
        await handled.ConfigureAwait(true);
    }

    /// <summary>
    /// Puts the focus into the first field: the status field, or the good field where there is none.
    /// </summary>
    /// <returns>A task that completes when the field has been asked to take the focus</returns>
    private Task FocusFirstAsync()
    {
        return _statusField?.FocusAsync() ?? _goodField?.FocusAsync() ?? Task.CompletedTask;
    }

    #endregion // Methods

    #region ComponentBase

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (ReferenceEquals(_source, Options) && _arrangedLanguage == Language)
        {
            return;
        }

        _source = Options;
        _arrangedLanguage = Language;
        _arranged = Options.Arrange(Language);
        Choices.Refresh(_arranged);
    }

    #endregion // ComponentBase
}