using Censio.Server.Data;

namespace Censio.Server;

/// <summary>
/// Keeps the coverage of each stored profile state, so it is derived once per state.
/// </summary>
public sealed class DeficitCoverageCache
{
    #region Fields

#pragma warning disable S4487 // Skeleton: removed with the implementation
    /// <summary>
    /// Derives the coverage of a state.
    /// </summary>
    private readonly Func<StoredProfileState, DeficitCoverage> _derive;
#pragma warning restore S4487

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

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Gives the coverage of a state, deriving it at the first call for that state.
    /// </summary>
    /// <param name="state">The stored state of the profile</param>
    /// <returns>The coverage</returns>
    public DeficitCoverage Get(StoredProfileState state)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}