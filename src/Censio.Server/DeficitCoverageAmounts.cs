using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// The needs and surpluses of one good on the islands of a tick, in whole hundredths.
/// </summary>
internal sealed class DeficitCoverageAmounts
{
    #region Constants

    /// <summary>
    /// The largest need or surplus of a good that is judged, 10,000,000,000 per minute in hundredths.
    /// </summary>
    private const long Limit = 1_000_000_000_000;

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The islands in deficit of the good.
    /// </summary>
    private readonly List<(IslandKey Island, long Need)> _consumers = [];

    /// <summary>
    /// The islands with a surplus of the good.
    /// </summary>
    private readonly List<(IslandKey Island, long Surplus)> _suppliers = [];

    /// <summary>
    /// Whether an island needs or has more than the limit.
    /// </summary>
    private bool _isBeyondLimit;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets the islands in deficit of the good with their need.
    /// </summary>
    public IReadOnlyList<(IslandKey Island, long Need)> Consumers => _consumers;

    /// <summary>
    /// Gets the islands with a surplus of the good with their surplus.
    /// </summary>
    public IReadOnlyList<(IslandKey Island, long Surplus)> Suppliers => _suppliers;

    /// <summary>
    /// Gets a value indicating whether the good has a need and a surplus, none of them beyond the limit.
    /// </summary>
    public bool IsJudged => _isBeyondLimit == false && _consumers.Count > 0 && _suppliers.Count > 0;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Collects the amounts of every good; entries that are no good or have no delta are left out.
    /// </summary>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <returns>The amounts by product GUID</returns>
    public static Dictionary<int, DeficitCoverageAmounts> Collect(IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)
    {
        var goods = new Dictionary<int, DeficitCoverageAmounts>();

        foreach (var (key, island) in tickIslands)
        {
            foreach (var rows in island.Entries.Where(entry => ShownEntries.IsShown(entry) && entry.Delta is not null).GroupBy(entry => entry.ProductGuid))
            {
                if (goods.TryGetValue(rows.Key, out var amounts) == false)
                {
                    amounts = new DeficitCoverageAmounts();
                    goods.Add(rows.Key, amounts);
                }

                amounts.Add(key, rows.Select(entry => Hundredths(entry.Delta.GetValueOrDefault())));
            }
        }

        return goods;
    }

    /// <summary>
    /// Gives a delta as the pages round it, in whole hundredths, cut off just beyond the limit so that no sum overflows.
    /// </summary>
    /// <param name="delta">The delta</param>
    /// <returns>The hundredths</returns>
    private static long Hundredths(float delta)
    {
        return (long)Math.Clamp(Math.Round(PageFormat.Round(delta) * 100), -Limit - 1, Limit + 1);
    }

    /// <summary>
    /// Adds the rows of the good of one island: the island needs the sum of its rows in deficit, and has a surplus only without any.
    /// </summary>
    /// <param name="island">The island</param>
    /// <param name="rows">The deltas of the rows in hundredths</param>
    private void Add(IslandKey island, IEnumerable<long> rows)
    {
        var need = 0L;
        var surplus = 0L;

        foreach (var row in rows)
        {
            if (row < 0)
            {
                need -= row;
            }
            else
            {
                surplus += row;
            }
        }

        if (need > 0)
        {
            _consumers.Add((island, need));
            _isBeyondLimit |= need > Limit;
        }
        else if (surplus > 0)
        {
            _suppliers.Add((island, surplus));
            _isBeyondLimit |= surplus > Limit;
        }
    }

    #endregion // Methods
}