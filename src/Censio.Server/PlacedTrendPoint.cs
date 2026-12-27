namespace Censio.Server;

/// <summary>
/// A point of a trend chart with its place on the game-time axis.
/// </summary>
public sealed class PlacedTrendPoint
{
    #region Properties

    /// <summary>
    /// Gets the point.
    /// </summary>
    public required TrendPoint Point { get; init; }

    /// <summary>
    /// Gets the place of the point on the axis.
    /// </summary>
    public required DateTime Place { get; init; }

    /// <summary>
    /// Gets a value indicating whether the line breaks before the point; <see langword="false"/> for the first point.
    /// </summary>
    public required bool IsInterrupted { get; init; }

    #endregion // Properties
}