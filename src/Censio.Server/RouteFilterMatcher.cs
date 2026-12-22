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
        ArgumentNullException.ThrowIfNull(options);

        var typed = GoodsMatcher.Normalize(text);

        if (typed.Length == 0)
        {
            return CreateMatch(options);
        }

        return CreateMatch([
                               .. options.Where(option => NamesOf(option, language, matchesBothLanguages).Any(name => name.Contains(typed, StringComparison.OrdinalIgnoreCase)))
                                         .OrderByDescending(option => NamesOf(option, language, matchesBothLanguages).Any(name => string.Equals(name, typed, StringComparison.OrdinalIgnoreCase)))
                           ]);
    }

    /// <summary>
    /// Gets the names of an option that a typed text is matched against.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="option">The option</param>
    /// <param name="language">The shown language</param>
    /// <param name="matchesBothLanguages">Whether the names of both languages are matched</param>
    /// <returns>The names</returns>
    private static string[] NamesOf<TKey>(RouteFilterOption<TKey> option, UiLanguage language, bool matchesBothLanguages)
        where TKey : notnull
    {
        return matchesBothLanguages
                   ? [option.Name.English, option.Name.German]
                   : [option.Name.For(language)];
    }

    /// <summary>
    /// Creates the match of the options found.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="matches">All options found</param>
    /// <returns>The options shown and the number of matches</returns>
    private static RouteFilterMatch<TKey> CreateMatch<TKey>(IReadOnlyList<RouteFilterOption<TKey>> matches)
        where TKey : notnull
    {
        return new RouteFilterMatch<TKey>
               {
                   Shown = [.. matches.Take(MaxShown)],
                   Count = matches.Count
               };
    }

    #endregion // Methods
}