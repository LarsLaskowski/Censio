using System.Runtime.CompilerServices;

using Censio.Server.Data;

namespace Censio.Server;

/// <summary>
/// Reads the view of a profile for a page, one read at a time. A profile the source does not hold is read off the
/// caller's thread.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "The semaphore is never waited on through its handle, so it holds nothing to dispose")]
public sealed class PageReader
{
    #region Fields

    /// <summary>
    /// The source of the profile states.
    /// </summary>
    private readonly IProfileStateSource _source;

    /// <summary>
    /// The gate that lets one read at a time reach the source.
    /// </summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PageReader"/> class.
    /// </summary>
    /// <param name="source">The source of the profile states</param>
    public PageReader(IProfileStateSource source)
    {
        _source = source;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the lookup over the catalog document, or <see langword="null"/> when the catalog is not usable.
    /// </summary>
    public PageCatalog? Catalog => _source.Catalog.Lookup;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Reads the view of a profile.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The read result</returns>
    public Task<PageRead> ReadAsync(Guid profileId, IslandKey? island, CancellationToken cancellationToken)
    {
        return ReadAsync(profileId, island, false, cancellationToken);
    }

    /// <summary>
    /// Reads the view of a profile.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="tradeRoutes">Whether the view carries the trade routes</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The read result</returns>
    public Task<PageRead> ReadAsync(Guid profileId, IslandKey? island, bool tradeRoutes, CancellationToken cancellationToken)
    {
        return ReadAsync(profileId, island, tradeRoutes, null, cancellationToken);
    }

    /// <summary>
    /// Reads the view of a profile.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="tradeRoutes">Whether the view carries the trade routes</param>
    /// <param name="balanceSession">A session GUID of the region whose balance the view carries, or <see langword="null"/> for none</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The read result</returns>
    public Task<PageRead> ReadAsync(Guid profileId, IslandKey? island, bool tradeRoutes, int? balanceSession, CancellationToken cancellationToken)
    {
        return ReadAsync(profileId, island, tradeRoutes, balanceSession is { } session ? new RegionPageRequest(session, RegionPage.Balance) : null, null, cancellationToken);
    }

    /// <summary>
    /// Reads the view of a profile. A held profile is built before this method returns; a profile not held is read and
    /// built off the caller's thread.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="tradeRoutes">Whether the view carries the trade routes</param>
    /// <param name="region">The region page the view carries, or <see langword="null"/> for none</param>
    /// <param name="goods">The goods search the view carries, or <see langword="null"/> for none</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The read result</returns>
    public async Task<PageRead> ReadAsync(Guid profileId, IslandKey? island, bool tradeRoutes, RegionPageRequest? region, GoodsRequest? goods, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_source.TryGetHeld(profileId, out var held) && held is not null)
        {
            return Build(held, island, tradeRoutes, region, goods);
        }

        // The source can block its thread, which must not be the caller's: it serves the caller's circuit
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.ForceYielding);

        try
        {
            var read = await _source.ReadProfileStateAsync(profileId, cancellationToken).ConfigureAwait(false);

            if (read.State is { } state)
            {
                return Build(state, island, tradeRoutes, region, goods);
            }

            return new PageRead
                   {
                       View = null,
                       IsFailed = read.Failure is not null
                   };
        }
        finally
        {
            _gate.Release();
        }
    }

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Reads the view of a profile as a request asks for it. A literal null second argument keeps meaning no island.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="request">What the view carries</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The read result</returns>
    [OverloadResolutionPriority(-1)]
    public Task<PageRead> ReadAsync(Guid profileId, ProfileViewRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    /// <summary>
    /// Builds the view of a profile state with the catalog the source holds.
    /// </summary>
    /// <param name="state">The profile state</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="tradeRoutes">Whether the view carries the trade routes</param>
    /// <param name="region">The region page the view carries, or <see langword="null"/> for none</param>
    /// <param name="goods">The goods search the view carries, or <see langword="null"/> for none</param>
    /// <returns>The read result</returns>
    private PageRead Build(StoredProfileState state, IslandKey? island, bool tradeRoutes, RegionPageRequest? region, GoodsRequest? goods)
    {
        var catalog = _source.Catalog;

        return new PageRead
               {
                   View = ProfileViewBuilder.Build(state, catalog.Lookup, catalog.MissingIcons, island, tradeRoutes, region, goods),
                   IsFailed = false
               };
    }

    #endregion // Methods
}