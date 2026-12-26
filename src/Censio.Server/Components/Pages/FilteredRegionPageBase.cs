namespace Censio.Server.Components.Pages;

/// <summary>
/// The shared behavior of the region pages whose rows a filter narrows.
/// </summary>
public abstract class FilteredRegionPageBase : RegionPageBase
{
    #region Fields

    /// <summary>
    /// The filter of the choices, the same instance until the next choice.
    /// </summary>
    private RegionFilter _filter = RegionFilter.None;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets the chosen values.
    /// </summary>
    protected RegionFilterChoices Choices { get; } = new();

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Reads the page again with the filter of the choices.
    /// </summary>
    /// <returns>A task that completes when the read is shown</returns>
    protected Task ApplyFilterAsync()
    {
        _filter = Choices.ToFilter();

        return ReadAgainAsideAsync();
    }

    #endregion // Methods

    #region DataPageBase

    /// <inheritdoc />
    protected override RegionPageRequest? RegionRequest => base.RegionRequest is { } request
                                                               ? request with
                                                                         {
                                                                             Filter = _filter
                                                                         }
                                                               : null;

    /// <inheritdoc />
    protected override void ClearDetails()
    {
        Choices.Clear();
        _filter = RegionFilter.None;
    }

    #endregion // DataPageBase
}