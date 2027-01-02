using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Builds the goods search of a profile view from its regions and the latest tick.
/// </summary>
public static class GoodsViewBuilder
{
    #region Methods

    /// <summary>
    /// Builds the goods search.
    /// </summary>
    /// <param name="regions">The regions</param>
    /// <param name="tickIslands">The islands of the latest tick</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="request">The request</param>
    /// <param name="coverage">The deficits the trade routes cover</param>
    /// <returns>The goods search</returns>
    public static GoodsView Build(IReadOnlyList<RegionView> regions,
                                  IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands,
                                  PageCatalog? catalog,
                                  IReadOnlySet<string>? missingIcons,
                                  GoodsRequest request,
                                  DeficitCoverage coverage)
    {
        var goods = new Dictionary<int, GoodsItem>();
        var carried = new List<(RegionView Region, List<GoodIslandRow> Rows)>();

        foreach (var region in regions)
        {
            var regionRows = CollectRegion(region, tickIslands, catalog, missingIcons, request, coverage, goods);

            if (regionRows.Count > 0)
            {
                carried.Add((region, regionRows));
            }
        }

        return new GoodsView
               {
                   Request = request,
                   Goods = [.. goods.Values],
                   Result = request.ProductGuid is { } requested
                                ? CreateResult(goods.GetValueOrDefault(requested) ?? CreateItem(requested, catalog, missingIcons), carried)
                                : null
               };
    }

    /// <summary>
    /// Creates the item of a good.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <returns>The item</returns>
    public static GoodsItem CreateItem(int productGuid, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return new GoodsItem
               {
                   ProductGuid = productGuid,
                   Name = PageNames.Good(productGuid, catalog),
                   IconReference = PageNames.GoodIcon(productGuid, catalog, missingIcons)
               };
    }

    /// <summary>
    /// Collects the goods of the islands of a region and the rows of the requested good.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <param name="request">The request</param>
    /// <param name="coverage">The deficits the trade routes cover</param>
    /// <param name="goods">The goods found so far, which the method adds to</param>
    /// <returns>The rows of the islands of the region that carry the requested good</returns>
    private static List<GoodIslandRow> CollectRegion(RegionView region,
                                                     IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands,
                                                     PageCatalog? catalog,
                                                     IReadOnlySet<string>? missingIcons,
                                                     GoodsRequest request,
                                                     DeficitCoverage coverage,
                                                     Dictionary<int, GoodsItem> goods)
    {
        var rows = new List<GoodIslandRow>();

        foreach (var island in region.Islands)
        {
            if (tickIslands.TryGetValue(island.Key, out var tickIsland) == false)
            {
                continue;
            }

            var seen = new HashSet<int>();

            foreach (var entry in tickIsland.Entries.Where(entry => ShownEntries.IsShown(entry) && seen.Add(entry.ProductGuid)))
            {
                if (goods.ContainsKey(entry.ProductGuid) == false)
                {
                    goods[entry.ProductGuid] = CreateItem(entry.ProductGuid, catalog, missingIcons);
                }

                if (entry.ProductGuid == request.ProductGuid)
                {
                    rows.Add(new GoodIslandRow
                             {
                                 Key = island.Key,
                                 Name = island.Name,
                                 Production = entry.Generation,
                                 Consumption = entry.Consumption,
                                 Delta = entry.Delta,
                                 Buildings = entry.BuildingCount,
                                 IsCovered = coverage.IsCoveredDeficit(island.Key, entry.ProductGuid, entry.Delta),
                                 IsSufficientAtFullProduction = FullProductionRule.IsSufficient(entry)
                             });
                }
            }
        }

        return rows;
    }

    /// <summary>
    /// Creates the result of a good.
    /// </summary>
    /// <param name="good">The good</param>
    /// <param name="carried">The regions with the rows of their islands that carry the good</param>
    /// <returns>The result</returns>
    private static GoodResultView CreateResult(GoodsItem good, List<(RegionView Region, List<GoodIslandRow> Rows)> carried)
    {
        return new GoodResultView
               {
                   Good = good,
                   Regions = [
                                 .. carried.Select(item => new GoodRegionView
                                                           {
                                                               Region = item.Region,
                                                               Islands = item.Rows,
                                                               Sum = GoodSums.Of(item.Rows)
                                                           })
                             ],
                   Total = GoodSums.Of(carried.SelectMany(item => item.Rows))
               };
    }

    #endregion // Methods
}