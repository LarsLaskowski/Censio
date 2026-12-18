namespace Censio.Server.Components.Pages;

/// <summary>
/// The workforce of a region.
/// </summary>
public partial class RegionWorkforce
{
    #region Fields

    /// <summary>
    /// The selected cell, or <see langword="null" /> for none.
    /// </summary>
    private WorkforceCell? _selection;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets the heading of the page: the workforce once it is shown.
    /// </summary>
    private string Heading => Mode == PageMode.Ready
                                  ? Texts.Workforce
                                  : Texts.RegionsEntry;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Orders the islands by shown name and key.
    /// </summary>
    /// <param name="workforce">The workforce</param>
    /// <returns>The islands</returns>
    private IReadOnlyList<WorkforceIsland> OrderedIslands(RegionWorkforceView workforce)
    {
        return PageNames.OrderIslands(workforce.Islands, island => island.Key, island => island.Name, Language);
    }

    /// <summary>
    /// Selects a cell, or closes the drill-down when the cell is already selected.
    /// </summary>
    /// <param name="cell">The cell</param>
    /// <returns>A task that completes when the drill-down is shown</returns>
    private Task SelectAsync(WorkforceCell cell)
    {
        if (_selection == cell)
        {
            _selection = null;

            return Task.CompletedTask;
        }

        _selection = cell;

        return ReadAgainAsync();
    }

    #endregion // Methods

    #region RegionPageBase

    /// <inheritdoc />
    protected override RegionPage Page => RegionPage.Workforce;

    #endregion // RegionPageBase

    #region DataPageBase

    /// <inheritdoc />
    protected override RegionPageRequest? RegionRequest => base.RegionRequest is { } request
                                                               ? request with
                                                                         {
                                                                             Selected = _selection
                                                                         }
                                                               : null;

    /// <inheritdoc />
    protected override void OnShown(PageMode mode, ProfileView? view)
    {
        if (_selection is { } cell && mode != PageMode.Loading && (mode != PageMode.Ready || view?.Workforce?.Selected?.Cell != cell))
        {
            _selection = null;
        }
    }

    #endregion // DataPageBase
}