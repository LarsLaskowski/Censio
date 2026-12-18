namespace Censio.Server;

/// <summary>
/// A workforce type of the workforce of a region.
/// </summary>
public sealed class WorkforceType
{
    #region Properties

    /// <summary>
    /// Gets the workforce GUID.
    /// </summary>
    public required int WorkforceGuid { get; init; }

    /// <summary>
    /// Gets the workforce name.
    /// </summary>
    public required ShownName Name { get; init; }

    /// <summary>
    /// Gets the amount of the region.
    /// </summary>
    public required long Total { get; init; }

    #endregion // Properties
}