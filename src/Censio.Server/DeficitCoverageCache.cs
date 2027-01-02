using System.Runtime.CompilerServices;

using Censio.Server.Data;

namespace Censio.Server;

/// <summary>
/// Keeps the coverage of each stored profile state, so it is derived once per state.
/// </summary>
public sealed class DeficitCoverageCache
{
    #region Fields

    /// <summary>
    /// Derives the coverage of a state.
    /// </summary>
    private readonly Func<StoredProfileState, DeficitCoverage> _derive;

    /// <summary>
    /// The coverage of each state, gone with the state. Lazy, as the table may run its factory more than once.
    /// </summary>
    private readonly ConditionalWeakTable<StoredProfileState, Lazy<DeficitCoverage>> _coverages = [];

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeficitCoverageCache" /> class that derives with <see cref="DeficitCoverageBuilder.Build" />.
    /// </summary>
    public DeficitCoverageCache()
        : this(DeficitCoverageBuilder.Build)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DeficitCoverageCache" /> class.
    /// </summary>
    /// <param name="derive">Derives the coverage of a state</param>
    public DeficitCoverageCache(Func<StoredProfileState, DeficitCoverage> derive)
    {
        _derive = derive;
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Gives the coverage of a state, deriving it at the first call for that state.
    /// </summary>
    /// <param name="state">The stored state of the profile</param>
    /// <returns>The coverage</returns>
    public DeficitCoverage Get(StoredProfileState state)
    {
        return _coverages.GetValue(state, key => new Lazy<DeficitCoverage>(() => _derive(key), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
    }

    #endregion // Methods
}