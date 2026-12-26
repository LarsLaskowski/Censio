namespace Censio.Server;

/// <summary>
/// Builds the values the filter fields of a region page offer.
/// </summary>
public static class RegionFilterOptionsBuilder
{
    #region Methods

    /// <summary>
    /// Builds the options of the balance.
    /// </summary>
    /// <param name="statuses">The number of listed goods per status</param>
    /// <param name="products">The product GUIDs of the listed goods</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <returns>The options</returns>
    public static RegionFilterOptions ForBalance(IEnumerable<KeyValuePair<BalanceStatus, int>> statuses, IEnumerable<int> products, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        var counts = statuses.ToDictionary();

        return new RegionFilterOptions
               {
                   Statuses = [.. Enum.GetValues<BalanceStatus>().Select(status => CreateStatus(status, counts.GetValueOrDefault(status)))],
                   Goods = [.. products.Select(product => CreateGood(product, 1, catalog, missingIcons))],
                   Islands = []
               };
    }

    /// <summary>
    /// Builds the options of a page whose rows are goods of islands.
    /// </summary>
    /// <param name="goods">The number of rows per product GUID</param>
    /// <param name="islands">The number of rows per island</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <returns>The options</returns>
    public static RegionFilterOptions ForRows(IEnumerable<KeyValuePair<int, int>> goods, IEnumerable<KeyValuePair<IslandView, int>> islands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return new RegionFilterOptions
               {
                   Statuses = [],
                   Goods = [.. goods.Select(good => CreateGood(good.Key, good.Value, catalog, missingIcons))],
                   Islands = [.. islands.Select(island => CreateIsland(island.Key, island.Value))]
               };
    }

    /// <summary>
    /// Creates the option of a status.
    /// </summary>
    /// <param name="status">The status</param>
    /// <param name="count">The number of goods with the status</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<BalanceStatus> CreateStatus(BalanceStatus status, int count)
    {
        return new RouteFilterOption<BalanceStatus>
               {
                   Key = status,
                   Name = new ShownName
                          {
                              English = StatusName(status, UiTexts.For(UiLanguage.English)),
                              German = StatusName(status, UiTexts.For(UiLanguage.German))
                          },
                   RouteCount = count
               };
    }

    /// <summary>
    /// Gets the name of a status.
    /// </summary>
    /// <param name="status">The status</param>
    /// <param name="texts">The texts of a language</param>
    /// <returns>The name</returns>
    private static string StatusName(BalanceStatus status, UiTexts texts)
    {
        return status switch
               {
                   BalanceStatus.Deficit => texts.StatusDeficit,
                   BalanceStatus.Coverable => texts.StatusCoverable,
                   _ => texts.StatusSurplus
               };
    }

    /// <summary>
    /// Creates the option of a good.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="count">The number of rows of the good</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <returns>The option</returns>
    private static RouteFilterOption<int> CreateGood(int productGuid, int count, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return new RouteFilterOption<int>
               {
                   Key = productGuid,
                   Name = PageNames.Good(productGuid, catalog),
                   IconReference = PageNames.GoodIcon(productGuid, catalog, missingIcons),
                   RouteCount = count
               };
    }

    /// <summary>
    /// Creates the option of an island.
    /// </summary>
    /// <param name="island">The island</param>
    /// <param name="count">The number of rows of the island</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<IslandKey> CreateIsland(IslandView island, int count)
    {
        return new RouteFilterOption<IslandKey>
               {
                   Key = island.Key,
                   Name = new ShownName
                          {
                              English = PageNames.Island(island.Name, UiLanguage.English),
                              German = PageNames.Island(island.Name, UiLanguage.German)
                          },
                   RouteCount = count
               };
    }

    #endregion // Methods
}