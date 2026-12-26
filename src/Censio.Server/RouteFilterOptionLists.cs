using System.Globalization;

namespace Censio.Server;

/// <summary>
/// Arranges and refreshes the options of filter fields.
/// </summary>
internal static class RouteFilterOptionLists
{
    #region Methods

    /// <summary>
    /// Orders the options of goods and appends the product GUID to equal names.
    /// </summary>
    /// <param name="options">The options with their names without addition</param>
    /// <param name="language">The language that orders the options</param>
    /// <returns>The ordered options</returns>
    public static List<RouteFilterOption<int>> ArrangeGoods(IReadOnlyList<RouteFilterOption<int>> options, UiLanguage language)
    {
        return Arrange(options, language, product => product, product => product.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Orders the options of islands and appends the island key to equal names.
    /// </summary>
    /// <param name="options">The options with their names without addition</param>
    /// <param name="language">The language that orders the options</param>
    /// <returns>The ordered options</returns>
    public static List<RouteFilterOption<IslandKey>> ArrangeIslands(IReadOnlyList<RouteFilterOption<IslandKey>> options, UiLanguage language)
    {
        return Arrange(options,
                       language,
                       key => ((long)key.SessionGuid << 16) | ((long)key.IslandId << 8) | key.AreaIndex,
                       key => string.Create(CultureInfo.InvariantCulture, $"{key.SessionGuid}/{key.IslandId}/{key.AreaIndex}"));
    }

    /// <summary>
    /// Replaces each chosen option by the new one of the same key.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="chosen">The chosen options</param>
    /// <param name="options">The new options</param>
    /// <returns>The chosen options</returns>
    public static IReadOnlyList<RouteFilterOption<TKey>> Replace<TKey>(IReadOnlyList<RouteFilterOption<TKey>> chosen, IReadOnlyList<RouteFilterOption<TKey>> options)
        where TKey : notnull
    {
        if (chosen.Count == 0)
        {
            return chosen;
        }

        var byKey = options.ToDictionary(option => option.Key);

        return [.. chosen.Select(option => byKey.GetValueOrDefault(option.Key, option))];
    }

    /// <summary>
    /// Orders options by their name in a language ignoring letter case, then by the number of their key, and then appends the
    /// key to the names that are equal ignoring letter case, in each language on its own.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="options">The options with their names without addition</param>
    /// <param name="language">The language that orders the options</param>
    /// <param name="number">The number that orders options of equal names</param>
    /// <param name="keyText">The text of a key</param>
    /// <returns>The ordered options</returns>
    private static List<RouteFilterOption<TKey>> Arrange<TKey>(IReadOnlyList<RouteFilterOption<TKey>> options,
                                                               UiLanguage language,
                                                               Func<TKey, long> number,
                                                               Func<TKey, string> keyText)
        where TKey : notnull
    {
        var english = EqualNames(options.Select(option => option.Name.English));
        var german = EqualNames(options.Select(option => option.Name.German));

        return [
                   .. options.OrderBy(option => option.Name.For(language), StringComparer.OrdinalIgnoreCase)
                             .ThenBy(option => number(option.Key))
                             .Select(option => WithKey(option, english, german, keyText))
               ];
    }

    /// <summary>
    /// Finds the names that occur more than once, letter case ignored.
    /// </summary>
    /// <param name="names">The names</param>
    /// <returns>The equal names</returns>
    private static HashSet<string> EqualNames(IEnumerable<string> names)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return names.Where(name => seen.Add(name) == false).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Appends the key to each name of an option that is equal to another one.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="option">The option</param>
    /// <param name="english">The equal English names</param>
    /// <param name="german">The equal German names</param>
    /// <param name="keyText">The text of a key</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<TKey> WithKey<TKey>(RouteFilterOption<TKey> option, HashSet<string> english, HashSet<string> german, Func<TKey, string> keyText)
        where TKey : notnull
    {
        var appendsEnglish = english.Contains(option.Name.English);
        var appendsGerman = german.Contains(option.Name.German);

        if (appendsEnglish == false && appendsGerman == false)
        {
            return option;
        }

        var shownEnglish = appendsEnglish ? $"{option.Name.English} ({keyText(option.Key)})" : option.Name.English;
        string shownGerman;

        if (appendsGerman == false)
        {
            shownGerman = option.Name.German;
        }
        else if (appendsEnglish && string.Equals(option.Name.English, option.Name.German, StringComparison.Ordinal))
        {
            // One text for both languages: the retained memory of long equal island names would double otherwise
            shownGerman = shownEnglish;
        }
        else
        {
            shownGerman = $"{option.Name.German} ({keyText(option.Key)})";
        }

        return new RouteFilterOption<TKey>
               {
                   Key = option.Key,
                   Name = new ShownName
                          {
                              English = shownEnglish,
                              German = shownGerman
                          },
                   IconReference = option.IconReference,
                   RouteCount = option.RouteCount
               };
    }

    #endregion // Methods
}