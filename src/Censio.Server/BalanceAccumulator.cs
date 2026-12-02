namespace Censio.Server;

/// <summary>
/// The transient sums and island lists of one good while the balance of a region is built.
/// </summary>
internal sealed class BalanceAccumulator
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="BalanceAccumulator"/> class.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    public BalanceAccumulator(int productGuid)
    {
        ProductGuid = productGuid;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the product GUID.
    /// </summary>
    public int ProductGuid { get; }

    /// <summary>
    /// Gets the sum of the productions, or <see langword="null"/> when no island carries one.
    /// </summary>
    public double? Production { get; private set; }

    /// <summary>
    /// Gets the sum of the consumptions, or <see langword="null"/> when no island carries one.
    /// </summary>
    public double? Consumption { get; private set; }

    /// <summary>
    /// Gets the sum of the deltas, or <see langword="null"/> when no island carries one.
    /// </summary>
    public double? Delta { get; private set; }

    /// <summary>
    /// Gets the islands in deficit.
    /// </summary>
    public List<BalanceIsland> Deficits { get; } = [];

    /// <summary>
    /// Gets the islands in surplus.
    /// </summary>
    public List<BalanceIsland> Surpluses { get; } = [];

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Adds the first entry of the good of an island.
    /// </summary>
    /// <param name="key">The island key</param>
    /// <param name="name">The island name</param>
    /// <param name="production">The production, or <see langword="null"/></param>
    /// <param name="consumption">The consumption, or <see langword="null"/></param>
    /// <param name="delta">The delta, or <see langword="null"/></param>
    public void Add(IslandKey key, string name, float? production, float? consumption, float? delta)
    {
        Production = Sum(Production, production);
        Consumption = Sum(Consumption, consumption);
        Delta = Sum(Delta, delta);

        if (delta is not { } value)
        {
            return;
        }

        var rounded = PageFormat.Round(value);

        if (rounded < 0)
        {
            Deficits.Add(CreateIsland(key, name, value));
        }
        else if (rounded > 0)
        {
            Surpluses.Add(CreateIsland(key, name, value));
        }
    }

    /// <summary>
    /// Adds a value to a sum.
    /// </summary>
    /// <param name="sum">The sum, or <see langword="null"/> when nothing was added yet</param>
    /// <param name="value">The value, or <see langword="null"/> when there is none</param>
    /// <returns>The new sum</returns>
    private static double? Sum(double? sum, float? value)
    {
        return value is { } added
                   ? (sum ?? 0) + added
                   : sum;
    }

    /// <summary>
    /// Creates an island of a cell.
    /// </summary>
    /// <param name="key">The island key</param>
    /// <param name="name">The island name</param>
    /// <param name="delta">The delta</param>
    /// <returns>The island</returns>
    private static BalanceIsland CreateIsland(IslandKey key, string name, float delta)
    {
        return new BalanceIsland
               {
                   Key = key,
                   Name = name,
                   Delta = delta
               };
    }

    #endregion // Methods
}