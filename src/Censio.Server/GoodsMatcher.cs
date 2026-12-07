namespace Censio.Server;

/// <summary>
/// Matches the goods of the goods search against a typed text.
/// </summary>
public static class GoodsMatcher
{
    #region Constants

    /// <summary>
    /// The maximum number of UTF-16 code units of a search text.
    /// </summary>
    public const int MaxTextLength = 100;

    /// <summary>
    /// The maximum number of goods shown.
    /// </summary>
    public const int MaxShown = 500;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Normalizes a typed search text: trimmed and cut to <see cref="MaxTextLength"/> code units without splitting a surrogate pair.
    /// </summary>
    /// <param name="text">The text, or <see langword="null"/></param>
    /// <returns>The normalized text, empty for none</returns>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var trimmed = text.Trim();

        if (trimmed.Length <= MaxTextLength)
        {
            return trimmed;
        }

        var length = char.IsHighSurrogate(trimmed[MaxTextLength - 1]) ? MaxTextLength - 1 : MaxTextLength;

        return trimmed[..length];
    }

    /// <summary>
    /// Finds the goods whose English or German name contains a text.
    /// </summary>
    /// <param name="goods">The goods</param>
    /// <param name="text">The normalized text, empty for all goods</param>
    /// <param name="language">The language that orders the goods</param>
    /// <returns>The goods shown and the number of matches</returns>
    public static GoodsMatch Find(IReadOnlyList<GoodsItem> goods, string text, UiLanguage language)
    {
        var matches = goods.Where(good => text.Length == 0
                                          || good.Name.English.Contains(text, StringComparison.OrdinalIgnoreCase)
                                          || good.Name.German.Contains(text, StringComparison.OrdinalIgnoreCase))
                           .OrderBy(good => good.Name.For(language), StringComparer.OrdinalIgnoreCase)
                           .ThenBy(good => good.ProductGuid)
                           .ToList();

        return new GoodsMatch
               {
                   Shown = [.. matches.Take(MaxShown)],
                   Count = matches.Count
               };
    }

    #endregion // Methods
}