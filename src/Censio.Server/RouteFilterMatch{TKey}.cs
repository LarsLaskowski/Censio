namespace Censio.Server;

/// <summary>
/// The options of a filter field that match a typed text.
/// </summary>
/// <typeparam name="TKey">The type of the key</typeparam>
public sealed class RouteFilterMatch<TKey>
    where TKey : notnull
{
    #region Properties

    /// <summary>
    /// Gets the options shown.
    /// </summary>
    public required IReadOnlyList<RouteFilterOption<TKey>> Shown { get; init; }

    /// <summary>
    /// Gets the number of matches.
    /// </summary>
    public required int Count { get; init; }

    #endregion // Properties
}