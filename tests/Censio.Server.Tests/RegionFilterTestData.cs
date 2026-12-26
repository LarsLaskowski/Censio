using System.Globalization;

using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// The hand-built regions, ticks and filters the tests of the region page filters share.
/// </summary>
internal static class RegionFilterTestData
{
    #region Methods

    /// <summary>
    /// Creates a region of the islands, in the given order.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The region</returns>
    public static RegionView Region(params IslandView[] islands)
    {
        var sessions = islands.Select(island => island.Key.SessionGuid).Distinct().Order().ToList();

        return new RegionView
               {
                   RegionGuid = sessions[0],
                   IsSession = true,
                   SessionGuids = sessions,
                   Name = new ShownName
                          {
                              English = "Latium",
                              German = "Latium DE"
                          },
                   Islands = islands,
                   Figures = null
               };
    }

    /// <summary>
    /// Creates a listed island of session 10 in area 0.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="name">The name</param>
    /// <returns>The island</returns>
    public static IslandView Listed(byte islandId, string name)
    {
        return new IslandView
               {
                   Key = Key(islandId),
                   Name = name,
                   Figures = null
               };
    }

    /// <summary>
    /// Gives the key of an island of session 10 in area 0.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <returns>The key</returns>
    public static IslandKey Key(byte islandId)
    {
        return new IslandKey(10, islandId, 0);
    }

    /// <summary>
    /// Creates the islands of a tick by key.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The islands by key</returns>
    public static Dictionary<IslandKey, ContractTickIsland> Tick(params ContractTickIsland[] islands)
    {
        return islands.ToDictionary(island => new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex));
    }

    /// <summary>
    /// Creates an island of the tick of session 10 in area 0.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="entries">The entries</param>
    /// <returns>The island</returns>
    public static ContractTickIsland Island(byte islandId, params ContractTickEntry[] entries)
    {
        return new ContractTickIsland
               {
                   SessionGuid = 10,
                   IslandId = islandId,
                   AreaIndex = 0,
                   SessionId = 1,
                   Name = $"Isle {islandId}",
                   Entries = entries
               };
    }

    /// <summary>
    /// Creates an entry with an efficiency of 50 percent unless the generation says otherwise.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="delta">The delta, which decides the balance status</param>
    /// <param name="generation">The generation, against a perfect generation of 2</param>
    /// <param name="profit">The profit, which orders the economics rows</param>
    /// <returns>The entry</returns>
    public static ContractTickEntry Entry(int productGuid, float delta = 1f, float generation = 1f, int profit = -10)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = generation,
                   Consumption = 1f,
                   Delta = delta,
                   PerfectGeneration = 2f,
                   PerfectConsumption = 1f,
                   BuildingCount = 1,
                   Maintenance = 40,
                   Income = 12.5f,
                   Profit = profit,
                   SummedProductivity = 2.5f,
                   AverageProductivity = 80f,
                   WorkforceAmounts = new Dictionary<int, int>(),
                   BuildingAmounts = new Dictionary<int, int>()
               };
    }

    /// <summary>
    /// Creates entries of the goods with the GUIDs of a range.
    /// </summary>
    /// <param name="first">The first product GUID</param>
    /// <param name="count">The number of goods</param>
    /// <param name="generation">The generation of each</param>
    /// <param name="profit">The profit of each</param>
    /// <returns>The entries</returns>
    public static ContractTickEntry[] Entries(int first, int count, float generation = 1f, int profit = -10)
    {
        return [.. Enumerable.Range(first, count).Select(guid => Entry(guid, 1f, generation, profit))];
    }

    /// <summary>
    /// Creates a filter of chosen values; a field left out has none chosen.
    /// </summary>
    /// <param name="statuses">The chosen statuses</param>
    /// <param name="goods">The chosen product GUIDs</param>
    /// <param name="islands">The chosen islands</param>
    /// <returns>The filter</returns>
    public static RegionFilter Choose(BalanceStatus[]? statuses = null, int[]? goods = null, IslandKey[]? islands = null)
    {
        return new RegionFilter
               {
                   Statuses = new HashSet<BalanceStatus>(statuses ?? []),
                   Goods = new HashSet<int>(goods ?? []),
                   Islands = new HashSet<IslandKey>(islands ?? [])
               };
    }

    /// <summary>
    /// Describes a row of an island by island key and product GUID.
    /// </summary>
    /// <param name="island">The island key</param>
    /// <param name="productGuid">The product GUID</param>
    /// <returns>The text</returns>
    public static string Row(IslandKey island, int productGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{island.SessionGuid}/{island.IslandId}/{island.AreaIndex} {productGuid}");
    }

    /// <summary>
    /// Describes options by key, both names and number, ordered by the text of the key.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="options">The options</param>
    /// <returns>The lines</returns>
    public static List<string> ByKey<TKey>(IEnumerable<RouteFilterOption<TKey>> options)
        where TKey : notnull
    {
        return [.. options.Select(Describe).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Describes an option by key, both names and number.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="option">The option</param>
    /// <returns>The text</returns>
    public static string Describe<TKey>(RouteFilterOption<TKey> option)
        where TKey : notnull
    {
        return string.Create(CultureInfo.InvariantCulture, $"{option.Key} {option.Name.English}|{option.Name.German} x{option.RouteCount}");
    }

    #endregion // Methods
}