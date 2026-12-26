namespace Censio.Server.Components.Pages;

/// <summary>
/// The shared behavior of the region pages whose rows a filter narrows.
/// </summary>
public abstract class FilteredRegionPageBase : RegionPageBase
{
    #region Properties

    /// <summary>
    /// Gets the chosen values.
    /// </summary>
    protected RegionFilterChoices Choices { get; } = new();

    #endregion // Properties

    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable S2325, RH2003
    /// <summary>
    /// Reads the page again with the filter of the choices.
    /// </summary>
    /// <returns>A task that completes when the read is shown</returns>
    protected Task ApplyFilterAsync()
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}