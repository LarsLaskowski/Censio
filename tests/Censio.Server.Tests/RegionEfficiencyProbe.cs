using Censio.Server.Components.Pages;

namespace Censio.Server.Tests;

/// <summary>
/// The efficiency page that also gives the offered values of the view it shows, for the tests of what the page keeps.
/// </summary>
public sealed class RegionEfficiencyProbe : RegionEfficiency
{
    #region Properties

    /// <summary>
    /// Gets the offered values of the shown view, or <see langword="null" /> when the page shows none.
    /// </summary>
    public RegionFilterOptions? ShownOptions => View?.Efficiency?.Filter.Options;

    #endregion // Properties
}