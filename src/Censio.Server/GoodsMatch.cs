namespace Censio.Server;

/// <summary>
/// The goods a search shows.
/// </summary>
public sealed class GoodsMatch
{
    #region Properties

    /// <summary>
    /// Gets the goods shown, at most the cap.
    /// </summary>
    public required IReadOnlyList<GoodsItem> Shown { get; init; }

    /// <summary>
    /// Gets the number of matching goods before the cap.
    /// </summary>
    public required int Count { get; init; }

    #endregion // Properties
}