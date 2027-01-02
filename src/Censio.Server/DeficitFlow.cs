namespace Censio.Server;

/// <summary>
/// The maximum flow from the suppliers of one good to its consumers (Dinic's algorithm), and which consumers every maximum flow
/// serves in full. A supplier can give any amount to each consumer it reaches. Both sides are numbered by rank, those with the
/// fewest partners first.
/// </summary>
internal sealed class DeficitFlow
{
    #region Fields

    /// <summary>
    /// The surplus of each supplier not yet given.
    /// </summary>
    private readonly long[] _remaining;

    /// <summary>
    /// The need of each consumer not yet met.
    /// </summary>
    private readonly long[] _unmet;

    /// <summary>
    /// The position in the input of the consumer of each rank.
    /// </summary>
    private readonly int[] _consumerOrder;

    /// <summary>
    /// The consumers each supplier reaches.
    /// </summary>
    private readonly DeficitFlowSet[] _reach;

    /// <summary>
    /// The suppliers that reach each consumer.
    /// </summary>
    private readonly DeficitFlowSet[] _reachedBy;

    /// <summary>
    /// The suppliers each consumer draws from.
    /// </summary>
    private readonly DeficitFlowSet[] _draws;

    /// <summary>
    /// The amount each supplier gives each consumer.
    /// </summary>
    private readonly long[][] _flow;

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeficitFlow" /> class.
    /// </summary>
    /// <param name="surpluses">The surplus of each supplier</param>
    /// <param name="needs">The need of each consumer</param>
    /// <param name="reach">For each supplier the positions of the consumers it reaches, each once</param>
    public DeficitFlow(IReadOnlyList<long> surpluses, IReadOnlyList<long> needs, IReadOnlyList<IReadOnlyList<int>> reach)
    {
        var supplierCounts = new int[needs.Count];

        foreach (var consumer in reach.SelectMany(consumers => consumers))
        {
            supplierCounts[consumer]++;
        }

        int[] supplierOrder = [.. Enumerable.Range(0, surpluses.Count).OrderBy(supplier => reach[supplier].Count)];

        _consumerOrder = [.. Enumerable.Range(0, needs.Count).OrderBy(consumer => supplierCounts[consumer])];

        var consumerRanks = new int[needs.Count];

        for (var rank = 0; rank < needs.Count; rank++)
        {
            consumerRanks[_consumerOrder[rank]] = rank;
        }

        _remaining = [.. supplierOrder.Select(supplier => surpluses[supplier])];
        _unmet = [.. _consumerOrder.Select(consumer => needs[consumer])];
        _reach = CreateSets(surpluses.Count, needs.Count);
        _reachedBy = CreateSets(needs.Count, surpluses.Count);
        _draws = CreateSets(needs.Count, surpluses.Count);
        _flow = [.. supplierOrder.Select(_ => new long[needs.Count])];

        for (var supplier = 0; supplier < supplierOrder.Length; supplier++)
        {
            foreach (var consumer in reach[supplierOrder[supplier]])
            {
                _reach[supplier].Add(consumerRanks[consumer]);
                _reachedBy[consumerRanks[consumer]].Add(supplier);
            }
        }
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Delivers as much as possible and tells which consumers are served in full however that amount is distributed.
    /// </summary>
    /// <returns>Whether each consumer is covered, in the order of the needs</returns>
    public bool[] FindCovered()
    {
        while (TryBuildLevels(out var supplierLevels, out var consumerLevels))
        {
            Block(supplierLevels, consumerLevels);
        }

        var uncovered = FindUncovered();
        var covered = new bool[uncovered.Length];

        for (var rank = 0; rank < uncovered.Length; rank++)
        {
            covered[_consumerOrder[rank]] = uncovered[rank] == false;
        }

        return covered;
    }

    /// <summary>
    /// Creates empty sets.
    /// </summary>
    /// <param name="count">The number of sets</param>
    /// <param name="size">The number of possible members of each</param>
    /// <returns>The sets</returns>
    private static DeficitFlowSet[] CreateSets(int count, int size)
    {
        return [.. Enumerable.Range(0, count).Select(_ => new DeficitFlowSet(size))];
    }

    /// <summary>
    /// Gives the members of the sets of a level that no earlier level holds, and counts them as held.
    /// </summary>
    /// <param name="level">The members of the level before</param>
    /// <param name="edges">The set each of them leads to</param>
    /// <param name="seen">The members of the earlier levels</param>
    /// <param name="size">The number of possible members of the next level</param>
    /// <returns>The next level</returns>
    private static DeficitFlowSet NextLevel(DeficitFlowSet level, DeficitFlowSet[] edges, DeficitFlowSet seen, int size)
    {
        var next = new DeficitFlowSet(size);

        foreach (var member in level.Members())
        {
            next.UnionWith(edges[member]);
        }

        next.ExceptWith(seen);
        seen.UnionWith(next);

        return next;
    }

    /// <summary>
    /// Extends a path by the first neighbor on the next level, or drops its end as a dead one.
    /// </summary>
    /// <param name="path">The path</param>
    /// <param name="neighbors">The neighbors of the end of the path</param>
    /// <param name="next">The level after the end of the path</param>
    /// <param name="own">The level of the end of the path</param>
    private static void Extend(List<int> path, DeficitFlowSet neighbors, DeficitFlowSet next, DeficitFlowSet own)
    {
        var neighbor = neighbors.FirstCommon(next);

        if (neighbor < 0)
        {
            own.Remove(path[^1]);
            path.RemoveAt(path.Count - 1);
        }
        else
        {
            path.Add(neighbor);
        }
    }

    /// <summary>
    /// Splits the residual graph into levels, from the suppliers with surplus left up to the first consumers with need left.
    /// </summary>
    /// <param name="supplierLevels">The suppliers of each level</param>
    /// <param name="consumerLevels">The consumers of each level</param>
    /// <returns><see langword="true" /> when a consumer with need left is reached</returns>
    private bool TryBuildLevels(out List<DeficitFlowSet> supplierLevels, out List<DeficitFlowSet> consumerLevels)
    {
        var suppliers = new DeficitFlowSet(_remaining.Length);

        for (var supplier = 0; supplier < _remaining.Length; supplier++)
        {
            if (_remaining[supplier] > 0)
            {
                suppliers.Add(supplier);
            }
        }

        var seenSuppliers = new DeficitFlowSet(_remaining.Length);
        var seenConsumers = new DeficitFlowSet(_unmet.Length);

        seenSuppliers.UnionWith(suppliers);
        supplierLevels = [suppliers];
        consumerLevels = [];

        while (supplierLevels[^1].First() >= 0)
        {
            var consumers = NextLevel(supplierLevels[^1], _reach, seenConsumers, _unmet.Length);

            if (consumers.First() < 0)
            {
                break;
            }

            consumerLevels.Add(consumers);

            if (consumers.Members().Any(consumer => _unmet[consumer] > 0))
            {
                return true;
            }

            supplierLevels.Add(NextLevel(consumers, _draws, seenSuppliers, _remaining.Length));
        }

        return false;
    }

    /// <summary>
    /// Delivers along shortest paths until the levels hold none.
    /// </summary>
    /// <param name="supplierLevels">The suppliers of each level</param>
    /// <param name="consumerLevels">The consumers of each level</param>
    private void Block(List<DeficitFlowSet> supplierLevels, List<DeficitFlowSet> consumerLevels)
    {
        var path = new List<int>();

        for (var root = supplierLevels[0].First(); root >= 0; root = supplierLevels[0].First())
        {
            path.Add(root);

            while (path.Count > 0)
            {
                Advance(path, supplierLevels, consumerLevels);
            }
        }
    }

    /// <summary>
    /// Takes one step of the search for a path; the path alternates between suppliers and consumers.
    /// </summary>
    /// <param name="path">The path</param>
    /// <param name="supplierLevels">The suppliers of each level</param>
    /// <param name="consumerLevels">The consumers of each level</param>
    private void Advance(List<int> path, List<DeficitFlowSet> supplierLevels, List<DeficitFlowSet> consumerLevels)
    {
        var level = (path.Count - 1) / 2;
        var end = path[^1];

        if (path.Count % 2 == 1)
        {
            Extend(path, _reach[end], consumerLevels[level], supplierLevels[level]);
        }
        else if (level < consumerLevels.Count - 1)
        {
            Extend(path, _draws[end], supplierLevels[level + 1], consumerLevels[level]);
        }
        else if (_unmet[end] > 0)
        {
            Augment(path, supplierLevels[0]);
        }
        else
        {
            consumerLevels[level].Remove(end);
            path.RemoveAt(path.Count - 1);
        }
    }

    /// <summary>
    /// Delivers as much as a path carries and cuts it back to the part that can still carry something.
    /// </summary>
    /// <param name="path">The path from a supplier to a consumer</param>
    /// <param name="roots">The suppliers of the first level</param>
    private void Augment(List<int> path, DeficitFlowSet roots)
    {
        var first = path[0];
        var last = path[^1];
        var amount = Math.Min(_remaining[first], _unmet[last]);

        for (var step = 2; step < path.Count; step += 2)
        {
            amount = Math.Min(amount, _flow[path[step]][path[step - 1]]);
        }

        _remaining[first] -= amount;
        _unmet[last] -= amount;

        for (var step = 0; step < path.Count; step += 2)
        {
            _flow[path[step]][path[step + 1]] += amount;
            _draws[path[step + 1]].Add(path[step]);
        }

        var keep = path.Count - 1;

        for (var step = path.Count - 2; step >= 2; step -= 2)
        {
            _flow[path[step]][path[step - 1]] -= amount;

            if (_flow[path[step]][path[step - 1]] == 0)
            {
                _draws[path[step - 1]].Remove(path[step]);
                keep = step;
            }
        }

        if (_remaining[first] == 0)
        {
            roots.Remove(first);
            keep = 0;
        }

        path.RemoveRange(keep, path.Count - keep);
    }

    /// <summary>
    /// Finds the consumers some maximum flow leaves short: those with need left, and those that draw from a supplier which
    /// also reaches such a consumer.
    /// </summary>
    /// <returns>Whether each consumer is left short by some distribution, by rank</returns>
    private bool[] FindUncovered()
    {
        var uncovered = new bool[_unmet.Length];
        var pending = new Queue<int>();
        var taken = new DeficitFlowSet(_remaining.Length);

        for (var consumer = 0; consumer < _unmet.Length; consumer++)
        {
            if (_unmet[consumer] > 0)
            {
                uncovered[consumer] = true;
                pending.Enqueue(consumer);
            }
        }

        while (pending.TryDequeue(out var consumer))
        {
            foreach (var supplier in _reachedBy[consumer].Members().Where(candidate => taken.Contains(candidate) == false))
            {
                taken.Add(supplier);

                foreach (var other in _reach[supplier].Members().Where(candidate => uncovered[candidate] == false && _flow[supplier][candidate] > 0))
                {
                    uncovered[other] = true;
                    pending.Enqueue(other);
                }
            }
        }

        return uncovered;
    }

    #endregion // Methods
}