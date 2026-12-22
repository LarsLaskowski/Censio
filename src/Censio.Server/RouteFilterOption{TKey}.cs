namespace Censio.Server;

/// <summary>
/// An option of a filter field of the trade routes page.
/// </summary>
/// <typeparam name="TKey">The type of the key</typeparam>
public sealed class RouteFilterOption<TKey>
    where TKey : notnull
{
    #region Properties

    /// <summary>
    /// Gets the key.
    /// </summary>
    public required TKey Key { get; init; }

    /// <summary>
    /// Gets the name.
    /// </summary>
    public required ShownName Name { get; init; }

    /// <summary>
    /// Gets the icon reference, or <see langword="null"/> when there is none.
    /// </summary>
    public string? IconReference { get; init; }

    /// <summary>
    /// Gets the number of routes of the option.
    /// </summary>
    public required int RouteCount { get; init; }

    #endregion // Properties
}