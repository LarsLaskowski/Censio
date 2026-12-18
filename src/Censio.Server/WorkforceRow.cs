namespace Censio.Server;

/// <summary>
/// A good of a selected workforce cell.
/// </summary>
public sealed class WorkforceRow
{
    #region Properties

    /// <summary>
    /// Gets the product GUID.
    /// </summary>
    public required int ProductGuid { get; init; }

    /// <summary>
    /// Gets the good name.
    /// </summary>
    public required ShownName Name { get; init; }

    /// <summary>
    /// Gets the icon reference, or <see langword="null"/> for none.
    /// </summary>
    public required string? IconReference { get; init; }

    /// <summary>
    /// Gets the number of buildings.
    /// </summary>
    public required int Buildings { get; init; }

    /// <summary>
    /// Gets the workforce amount.
    /// </summary>
    public required int Amount { get; init; }

    #endregion // Properties
}