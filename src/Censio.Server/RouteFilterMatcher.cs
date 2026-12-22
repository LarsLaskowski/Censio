namespace Censio.Server;

/// <summary>
/// Matches the options of a filter field against a typed text.
/// </summary>
public static class RouteFilterMatcher
{
    #region Constants

    /// <summary>
    /// The maximum number of options shown.
    /// </summary>
    public const int MaxShown = 100;

    #endregion // Constants

    #region Methods

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Finds the options whose text contains a typed text, those equal to it first.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="options">The options</param>
    /// <param name="text">The typed text, or <see langword="null"/></param>
    /// <param name="language">The shown language</param>
    /// <param name="matchesBothLanguages">Whether the names of both languages are matched</param>
    /// <returns>The options shown and the number of matches</returns>
    public static RouteFilterMatch<TKey> Find<TKey>(IReadOnlyList<RouteFilterOption<TKey>> options, string? text, UiLanguage language, bool matchesBothLanguages)
        where TKey : notnull
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}