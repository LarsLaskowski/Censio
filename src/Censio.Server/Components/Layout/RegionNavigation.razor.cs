using Microsoft.AspNetCore.Components;

namespace Censio.Server.Components.Layout;

/// <summary>
/// The region groups of the navigation.
/// </summary>
public sealed partial class RegionNavigation : IDisposable
{
    #region Properties

    /// <summary>
    /// Gets or sets the region groups shown.
    /// </summary>
    [Parameter]
    public RegionGroups Groups { get; set; } = null!;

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

    #region IDisposable

    /// <inheritdoc />
    public void Dispose()
    {
        // Skeleton: nothing is subscribed yet
    }

    #endregion // IDisposable
}