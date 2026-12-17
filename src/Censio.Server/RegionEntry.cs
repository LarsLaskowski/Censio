using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// The first entry of a product on an island of a region.
/// </summary>
/// <param name="Island">The island</param>
/// <param name="Entry">The entry</param>
internal readonly record struct RegionEntry(IslandView Island, ContractTickEntry Entry);