namespace Censio.Companion.Core.Tests;

/// <summary>
/// The examples of contract version 3 in <c>docs/areas/contract.md</c> at tag <c>v1.1.1</c>, copied as they stand: what a
/// Companion of that release leaves in its buffer.
/// </summary>
internal static class Version3Examples
{
    #region Constants

    /// <summary>
    /// The identity of the tick, trade-routes message and session start examples.
    /// </summary>
    public const string Id = "11111111-2222-4333-8444-555555555555";

    /// <summary>
    /// The identity of the session end example.
    /// </summary>
    public const string SessionEndId = "66666666-7777-4888-9999-000000000001";

    /// <summary>
    /// The profile of the examples.
    /// </summary>
    public const string Profile = "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee";

    /// <summary>
    /// The example tick.
    /// </summary>
    public const string Tick = """{"type":"tick","contractVersion":3,"id":"11111111-2222-4333-8444-555555555555","profileId":"aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee","receiveTime":"2026-11-12T10:20:30.1234567Z","gameTime":42,"islands":[{"sessionGuid":180023,"islandId":1,"areaIndex":0,"sessionId":2,"name":"Isle","entries":[{"productGuid":1010017,"generation":1.5,"consumption":0.25,"delta":1.25,"perfectGeneration":2,"perfectConsumption":0,"buildingCount":3,"maintenance":-20,"income":null,"profit":7,"summedProductivity":300,"averageProductivity":1,"workforceAmounts":[[1010052,40]],"buildingAmounts":[]}]}]}""";

    /// <summary>
    /// The example trade-routes message.
    /// </summary>
    public const string TradeRoutes = """{"type":"tradeRoutes","contractVersion":3,"id":"11111111-2222-4333-8444-555555555555","profileId":"aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee","receiveTime":"2026-11-12T10:20:30.1234567Z","routes":[{"id":7,"name":"Wood to the capital","folder":"","majorProblems":0,"minorProblems":1,"ships":2,"lostShips":0,"stations":[{"sessionGuid":180023,"islandId":1,"areaIndex":0},{"sessionGuid":180023,"islandId":2,"areaIndex":0}]}]}""";

    /// <summary>
    /// The example profile deletion.
    /// </summary>
    public const string ProfileDeletion = """{"type":"profileDeletion","contractVersion":3,"id":"11111111-2222-4333-8444-555555555555","profileId":"aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee"}""";

    /// <summary>
    /// The example session start.
    /// </summary>
    public const string SessionStart = """{"type":"sessionStart","contractVersion":3,"id":"11111111-2222-4333-8444-555555555555","profileId":"aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee","receiveTime":"2026-11-12T10:20:30.1234567Z"}""";

    /// <summary>
    /// The example session end.
    /// </summary>
    public const string SessionEnd = """{"type":"sessionEnd","contractVersion":3,"id":"66666666-7777-4888-9999-000000000001","profileId":"aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee","receiveTime":"2026-11-12T10:25:00.0000000Z"}""";

    #endregion // Constants
}