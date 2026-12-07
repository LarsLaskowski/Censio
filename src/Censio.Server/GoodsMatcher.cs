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

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Normalizes a typed search text: trimmed and cut to <see cref="MaxTextLength"/> code units without splitting a surrogate pair.
    /// </summary>
    /// <param name="text">The text, or <see langword="null"/></param>
    /// <returns>The normalized text, empty for none</returns>
    public static string Normalize(string? text)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Finds the goods whose English or German name contains a text.
    /// </summary>
    /// <param name="goods">The goods</param>
    /// <param name="text">The normalized text, empty for all goods</param>
    /// <param name="language">The language that orders the goods</param>
    /// <returns>The goods shown and the number of matches</returns>
    public static GoodsMatch Find(IReadOnlyList<GoodsItem> goods, string text, UiLanguage language)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

    #endregion // Methods
}