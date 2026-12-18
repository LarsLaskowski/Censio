namespace Censio.Server;

/// <summary>
/// The region page a read asks for.
/// </summary>
/// <param name="SessionGuid">A session GUID of the region</param>
/// <param name="Page">The page of the region</param>
public sealed record RegionPageRequest(int SessionGuid, RegionPage Page);