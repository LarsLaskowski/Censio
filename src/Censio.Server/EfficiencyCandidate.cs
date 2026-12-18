using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// The raw figures of one product on one island, before the rows to keep are chosen.
/// </summary>
/// <param name="Island">The island</param>
/// <param name="ProductGuid">The product GUID</param>
/// <param name="Production">The generation, or <see langword="null"/></param>
/// <param name="PerfectProduction">The perfect generation, or <see langword="null"/></param>
/// <param name="Efficiency">The efficiency in percent, or <see langword="null"/></param>
/// <param name="Productivity">The average productivity, or <see langword="null"/></param>
/// <param name="Buildings">The building count</param>
internal readonly record struct EfficiencyCandidate(IslandView Island, int ProductGuid, float? Production, float? PerfectProduction, double? Efficiency, float? Productivity, int Buildings);