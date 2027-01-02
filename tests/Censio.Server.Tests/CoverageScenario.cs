using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// The data of the page tests of covered deficits: <c>Isle A</c> (island 1) needs 1.00 of a good, and <c>Isle B</c>
/// (island 2) holds a delta of it that one route takes to <c>Isle A</c>.
/// </summary>
internal static class CoverageScenario
{
    #region Constants

    /// <summary>
    /// The session GUID of both islands.
    /// </summary>
    public const int Session = 3245;

    /// <summary>
    /// The product GUID of the good.
    /// </summary>
    public const int Good = 1001;

    /// <summary>
    /// The text of the marker in English.
    /// </summary>
    public const string Marker = "Covered by trade route";

    /// <summary>
    /// The text of the marker of a deficit the production at full output would meet, in English.
    /// </summary>
    public const string SufficientMarker = "Sufficient at full production";

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Creates the tick of both islands.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <param name="supplierDelta">The delta of the good on <c>Isle B</c></param>
    /// <returns>The tick</returns>
    public static ContractTick Tick(Guid profileId, long receiveSeconds, float supplierDelta)
    {
        return PageTestHost.Tick(profileId,
                                 receiveSeconds,
                                 PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(Good, 1f, 2f, -1f, 1, 100f)),
                                 PageTestHost.Island(Session, 2, "Isle B", PageTestHost.Entry(Good, 5f, 1f, supplierDelta, 1, 100f)));
    }

    /// <summary>
    /// Creates the tick of both islands where <c>Isle A</c> produces 1.00 and consumes 2.00, also at full output.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <param name="supplierDelta">The delta of the good on <c>Isle B</c></param>
    /// <param name="perfectGeneration">The production of <c>Isle A</c> at full output</param>
    /// <returns>The tick</returns>
    public static ContractTick FullOutputTick(Guid profileId, long receiveSeconds, float supplierDelta, float perfectGeneration)
    {
        return PageTestHost.Tick(profileId,
                                 receiveSeconds,
                                 PageTestHost.Island(Session, 1, "Isle A", PageTestHost.FullOutputEntry(Good, 1f, 2f, perfectGeneration, 2f)),
                                 PageTestHost.Island(Session, 2, "Isle B", PageTestHost.Entry(Good, 5f, 1f, supplierDelta, 1, 100f)));
    }

    /// <summary>
    /// Stores the route that takes the good from <c>Isle B</c> to <c>Isle A</c>.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="profileId">The profile identity</param>
    /// <returns>A task that completes when the set is stored</returns>
    public static Task StoreRouteAsync(PageTestHost host, Guid profileId)
    {
        var route = new ContractTradeRoute
                    {
                        Id = 1,
                        Name = "Supply",
                        Folder = "F",
                        MajorProblems = 0,
                        MinorProblems = 0,
                        Ships = 1,
                        LostShips = 0,
                        Stations = [Station(2, [Good], []), Station(1, [], [Good])]
                    };

        return host.StoreRoutesAsync(profileId, new DateTimeOffset(2026, 11, 13, 12, 0, 5, TimeSpan.Zero), route);
    }

    /// <summary>
    /// Creates a station in area 0 of the session.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="loads">The products loaded</param>
    /// <param name="unloads">The products unloaded</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation Station(byte islandId, IReadOnlyList<int> loads, IReadOnlyList<int> unloads)
    {
        return new ContractTradeRouteStation
               {
                   SessionGuid = Session,
                   IslandId = islandId,
                   AreaIndex = 0,
                   Loads = loads,
                   Unloads = unloads
               };
    }

    #endregion // Methods
}