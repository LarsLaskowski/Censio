namespace Censio.Server;

/// <summary>
/// The breadth-first searches of one good over its numbered islands and routes. All searches share the arrays.
/// </summary>
internal sealed class DeficitCoverageSearch
{
    #region Fields

    /// <summary>
    /// For each island number the numbers of the routes that load the good there.
    /// </summary>
    private readonly List<List<int>> _loading;

    /// <summary>
    /// For each route number the numbers of the islands the route unloads the good at.
    /// </summary>
    private readonly List<List<int>> _unloading;

    /// <summary>
    /// For each island number the position of its consumer, -1 for none.
    /// </summary>
    private readonly int[] _consumerOf;

    /// <summary>
    /// For each island number the last search that visited it.
    /// </summary>
    private readonly int[] _islandMarks;

    /// <summary>
    /// For each route number the last search that took it.
    /// </summary>
    private readonly int[] _routeMarks;

    /// <summary>
    /// The islands of the running search, each once.
    /// </summary>
    private readonly int[] _queue;

    /// <summary>
    /// The number of the running search.
    /// </summary>
    private int _search;

    /// <summary>
    /// The count of islands queued by the running search.
    /// </summary>
    private int _queued;

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeficitCoverageSearch" /> class.
    /// </summary>
    /// <param name="loading">For each island number the routes that load the good there</param>
    /// <param name="unloading">For each route number the islands the route unloads the good at</param>
    /// <param name="consumerOf">For each island number the position of its consumer, -1 for none</param>
    public DeficitCoverageSearch(List<List<int>> loading, List<List<int>> unloading, int[] consumerOf)
    {
        _loading = loading;
        _unloading = unloading;
        _consumerOf = consumerOf;
        _islandMarks = new int[loading.Count];
        _routeMarks = new int[unloading.Count];
        _queue = new int[loading.Count];
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Gives the consumers the good of an island can be brought to.
    /// </summary>
    /// <param name="start">The number of the island the good comes from</param>
    /// <returns>The positions of the reached consumers, each once</returns>
    public List<int> Find(int start)
    {
        var reached = new List<int>();

        _search++;
        _islandMarks[start] = _search;
        _queue[0] = start;
        _queued = 1;

        for (var next = 0; next < _queued; next++)
        {
            foreach (var route in _loading[_queue[next]])
            {
                if (_routeMarks[route] != _search)
                {
                    _routeMarks[route] = _search;
                    Visit(_unloading[route], reached);
                }
            }
        }

        return reached;
    }

    /// <summary>
    /// Queues the islands not visited yet and notes their consumers.
    /// </summary>
    /// <param name="islands">The numbers of the islands a route unloads at</param>
    /// <param name="reached">The consumers reached so far</param>
    private void Visit(List<int> islands, List<int> reached)
    {
        foreach (var island in islands)
        {
            if (_islandMarks[island] == _search)
            {
                continue;
            }

            _islandMarks[island] = _search;
            _queue[_queued++] = island;

            if (_consumerOf[island] >= 0)
            {
                reached.Add(_consumerOf[island]);
            }
        }
    }

    #endregion // Methods
}