using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// The sums of summed productivity and building counts of the entries of an island or a region.
/// </summary>
internal sealed class EfficiencySum
{
    #region Fields

    /// <summary>
    /// The sum of the summed productivity.
    /// </summary>
    private double _summed;

    /// <summary>
    /// The sum of the building counts.
    /// </summary>
    private long _buildings;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets the productivity in percent, or <see langword="null"/> when the buildings do not add up to above zero.
    /// </summary>
    public double? Value => _buildings > 0
                                ? 100.0 * _summed / _buildings
                                : null;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Adds an entry when its summed productivity is a value.
    /// </summary>
    /// <param name="entry">The entry</param>
    public void Add(ContractTickEntry entry)
    {
        if (entry.SummedProductivity is not { } summed)
        {
            return;
        }

        _summed += summed;
        _buildings += entry.BuildingCount;
    }

    #endregion // Methods
}