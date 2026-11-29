using Microsoft.Data.Sqlite;

namespace Censio.Server.Data;

/// <summary>
/// A deferred read transaction: it takes no write lock and shows one snapshot until it is disposed.
/// </summary>
internal sealed class ReadTransaction : IDisposable
{
    #region Fields

    /// <summary>
    /// The connection of the transaction
    /// </summary>
    private readonly SqliteConnection _connection;

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Creates a new instance of <see cref="ReadTransaction"/>.
    /// </summary>
    /// <param name="connection">The connection that began the transaction</param>
    private ReadTransaction(SqliteConnection connection)
    {
        _connection = connection;
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Begins a deferred transaction; the async transaction API of the connection can only begin an immediate one.
    /// </summary>
    /// <param name="connection">The connection</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The transaction, which ends with a rollback when disposed</returns>
    public static async Task<ReadTransaction> BeginAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await StoreAccess.ExecuteAsync(connection, "BEGIN DEFERRED;", cancellationToken).ConfigureAwait(false);

        return new ReadTransaction(connection);
    }

    #endregion // Methods

    #region IDisposable

    /// <inheritdoc/>
    public void Dispose()
    {
        StoreAccess.Rollback(_connection);
    }

    #endregion // IDisposable
}