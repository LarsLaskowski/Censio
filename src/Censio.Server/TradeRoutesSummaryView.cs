namespace Censio.Server;

/// <summary>
/// The summary of the trade routes as a page shows it.
/// </summary>
public sealed class TradeRoutesSummaryView
{
    #region Properties

    /// <summary>
    /// Gets the summary sentence.
    /// </summary>
    public required string Sentence { get; init; }

    /// <summary>
    /// Gets the formatted number of routes.
    /// </summary>
    public required string RouteCount { get; init; }

    /// <summary>
    /// Gets the label of the route figure.
    /// </summary>
    public required string RouteLabel { get; init; }

    /// <summary>
    /// Gets the formatted number of routes with problems.
    /// </summary>
    public required string ProblemCount { get; init; }

    /// <summary>
    /// Gets the label of the problem figure.
    /// </summary>
    public required string ProblemLabel { get; init; }

    /// <summary>
    /// Gets whether any route has a problem.
    /// </summary>
    public required bool HasProblems { get; init; }

    #endregion // Properties
}