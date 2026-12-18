namespace Censio.Server;

/// <summary>
/// A cell of the workforce table: a workforce on an island.
/// </summary>
/// <param name="Island">The island key</param>
/// <param name="WorkforceGuid">The workforce GUID</param>
public readonly record struct WorkforceCell(IslandKey Island, int WorkforceGuid);