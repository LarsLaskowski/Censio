namespace Censio.Server;

/// <summary>
/// A good with its name and icon, as a page shows it.
/// </summary>
public sealed class GoodsItem
{
    #region Properties

    /// <summary>
    /// Gets the product GUID.
    /// </summary>
    public required int ProductGuid { get; init; }

    /// <summary>
    /// Gets the name.
    /// </summary>
    public required ShownName Name { get; init; }

    /// <summary>
    /// Gets the icon reference, or <see langword="null"/> when there is none or it is not stored.
    /// </summary>
    public required string? IconReference { get; init; }

    #endregion // Properties
}