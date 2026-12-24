namespace Censio.Server;

/// <summary>
/// The link to the goods search of a good a trade route carries.
/// </summary>
public sealed class RouteGoodLink
{
    #region Properties

    /// <summary>
    /// Gets the shown name of the good.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the address of the good's result in the goods search.
    /// </summary>
    public required string Address { get; init; }

    /// <summary>
    /// Gets the position of the good among the goods of the view, ordered as shown.
    /// </summary>
    public required int Rank { get; init; }

    #endregion // Properties
}