namespace Censio.Server;

/// <summary>
/// The sums of the figures of a good over a set of islands.
/// </summary>
public sealed class GoodSums
{
    #region Properties

    /// <summary>
    /// Gets the sum of the productions, or <see langword="null"/> when no island carries one.
    /// </summary>
    public required double? Production { get; init; }

    /// <summary>
    /// Gets the sum of the consumptions, or <see langword="null"/> when no island carries one.
    /// </summary>
    public required double? Consumption { get; init; }

    /// <summary>
    /// Gets the sum of the deltas, or <see langword="null"/> when no island carries one.
    /// </summary>
    public required double? Delta { get; init; }

    /// <summary>
    /// Gets the sum of the buildings.
    /// </summary>
    public required long Buildings { get; init; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Sums the figures of islands.
    /// </summary>
    /// <param name="rows">The islands</param>
    /// <returns>The sums</returns>
    public static GoodSums Of(IEnumerable<GoodIslandRow> rows)
    {
        double? production = null;
        double? consumption = null;
        double? delta = null;
        long buildings = 0;

        foreach (var row in rows)
        {
            production = FigureSum.Add(production, row.Production);
            consumption = FigureSum.Add(consumption, row.Consumption);
            delta = FigureSum.Add(delta, row.Delta);
            buildings += row.Buildings;
        }

        return new GoodSums
               {
                   Production = production,
                   Consumption = consumption,
                   Delta = delta,
                   Buildings = buildings
               };
    }

    #endregion // Methods
}