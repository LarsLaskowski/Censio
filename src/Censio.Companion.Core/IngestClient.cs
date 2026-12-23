using System.Net.WebSockets;

using Censio.Contracts;

namespace Censio.Companion.Core;

/// <summary>
/// One connection to an ingest server: connect, hello, one message in flight, status sends and close. It logs nothing.
/// </summary>
public sealed class IngestClient : IAsyncDisposable
{
    #region Constants

    /// <summary>
    /// The largest size of a reply of the server in bytes.
    /// </summary>
    public const int MaxReplyBytes = 65536;

    /// <summary>
    /// The largest size of the acknowledgement of a catalog upload in bytes.
    /// </summary>
    public const int MaxCatalogReplyBytes = 1179648;

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The time the client waits for the close of the server.
    /// </summary>
    private static readonly TimeSpan _closeTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The connector.
    /// </summary>
    private readonly IReplayServerConnector _connector;

    /// <summary>
    /// The time provider.
    /// </summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// The lock of the state that the receive loop and the sends share.
    /// </summary>
    private readonly Lock _stateLock = new();

    /// <summary>
    /// The lock that lets one message at a time be written to the socket.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2213", Justification = "The semaphore is never waited on through its handle, so it holds nothing to dispose; a send may release it after the disposal")]
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    /// <summary>
    /// The cancellation of the receive loop and the status sends.
    /// </summary>
    private readonly CancellationTokenSource _lifetime = new();

    /// <summary>
    /// The socket, once connected.
    /// </summary>
    private WebSocket? _socket;

    /// <summary>
    /// The receive loop.
    /// </summary>
    private Task _receiveLoop = Task.CompletedTask;

    /// <summary>
    /// The last status send; it never faults.
    /// </summary>
    private Task _statusSend = Task.CompletedTask;

    /// <summary>
    /// The last state that was passed on.
    /// </summary>
    private PipeConnectionState? _lastState;

    /// <summary>
    /// The identity of the message whose acknowledgement is awaited.
    /// </summary>
    private Guid _awaitedId;

    /// <summary>
    /// The acknowledgement that is awaited, if any.
    /// </summary>
    private TaskCompletionSource<ContractAcknowledgement?>? _awaited;

    /// <summary>
    /// The problem that ended the connection, if any.
    /// </summary>
    private ReplaySendProblemKind? _failure;

    /// <summary>
    /// Whether the acknowledgement that is awaited is the one of a catalog upload; set and cleared with <see cref="_awaited" />.
    /// </summary>
    private bool _isCatalogAwaited;

    /// <summary>
    /// Whether the client closes the connection.
    /// </summary>
    private bool _isClosing;

    /// <summary>
    /// Whether the client is disposed.
    /// </summary>
    private bool _isDisposed;

    #endregion // Fields

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the <see cref="IngestClient" /> class.
    /// </summary>
    /// <param name="connector">The connector</param>
    /// <param name="timeProvider">The time provider</param>
    public IngestClient(IReplayServerConnector connector, TimeProvider timeProvider)
    {
        _connector = connector;
        _timeProvider = timeProvider;
    }

    #endregion // Constructor

    #region Events

    /// <summary>
    /// Raised once, synchronously, at the first failure of the connection.
    /// </summary>
    public event EventHandler<ReplaySendProblemKind>? Failed;

    #endregion // Events

    #region Properties

    /// <summary>
    /// Gets the time the client waits for a reply of the server.
    /// </summary>
    public static TimeSpan ReplyTimeout { get; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets the problem that ended the connection, or <see langword="null" /> when it did not fail.
    /// </summary>
    public ReplaySendProblemKind? Failure => GetFailure();

    /// <summary>
    /// Gets the identity of the catalog the server holds, as its hello reply named it, or <see langword="null" />.
    /// </summary>
    public string? ServerCatalogIdentity { get; private set; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Connects to the server and sends the hello.
    /// </summary>
    /// <param name="address">The address of the server</param>
    /// <param name="hello">The hello</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The problem, or <c>null</c> if the server accepted the hello</returns>
    public async Task<ReplaySendProblemKind?> OpenAsync(Uri address, ContractHello hello, CancellationToken cancellationToken)
    {
        try
        {
            return await OpenCoreAsync(address, hello, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            EndLifetimeAndAbort();

            throw;
        }
        catch (Exception)
        {
            return Fail(ReplaySendProblemKind.ConnectionLost);
        }
    }

    /// <summary>
    /// Passes a change of the connection state on to the server.
    /// </summary>
    /// <param name="state">The state</param>
    public void NotifyState(PipeConnectionState state)
    {
        Task previous;

        lock (_stateLock)
        {
            if (_socket is null || _failure is not null || _isClosing || _isDisposed || _lastState == state)
            {
                return;
            }

            _lastState = state;
            previous = _statusSend;
            _statusSend = Task.Run(() => SendStatusAsync(previous, state), CancellationToken.None);
        }
    }

    /// <summary>
    /// Sends a catalog upload and waits for its acknowledgement, which may be larger than other replies.
    /// </summary>
    /// <param name="utf8Json">The bytes of the message</param>
    /// <param name="id">The identity of the message</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The acknowledgement, or <c>null</c> if the connection failed, see <see cref="Failure" /></returns>
    public Task<ContractAcknowledgement?> SendCatalogUploadAsync(ReadOnlyMemory<byte> utf8Json, Guid id, CancellationToken cancellationToken)
    {
        return SendMessageAsync(utf8Json, id, true, cancellationToken);
    }

    /// <summary>
    /// Sends a message and waits for its acknowledgement.
    /// </summary>
    /// <param name="utf8Json">The bytes of the message</param>
    /// <param name="id">The identity of the message</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The acknowledgement, or <c>null</c> if the connection failed, see <see cref="Failure" /></returns>
    public Task<ContractAcknowledgement?> SendAsync(ReadOnlyMemory<byte> utf8Json, Guid id, CancellationToken cancellationToken)
    {
        return SendMessageAsync(utf8Json, id, false, cancellationToken);
    }

    /// <summary>
    /// Closes the connection.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The problem, or <c>null</c> if there is none</returns>
    public async Task<ReplaySendProblemKind?> CloseAsync(CancellationToken cancellationToken)
    {
        WebSocket? socket;
        Task receiveLoop;
        Task statusSend;

        lock (_stateLock)
        {
            socket = _socket;
            receiveLoop = _receiveLoop;
            statusSend = _statusSend;
        }

        if (socket is null)
        {
            await statusSend.ConfigureAwait(false);

            return GetFailure();
        }

        using (var closeTimeout = new CancellationTokenSource(_closeTimeout, _timeProvider))
            using (var closeCancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, closeTimeout.Token))
                using (closeTimeout.Token.Register(EndLifetimeAndAbort))
                {
                    try
                    {
                        return await CloseCoreAsync(socket, statusSend, receiveLoop, closeCancel.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        EndLifetimeAndAbort();

                        throw;
                    }
                    catch (Exception) when (closeTimeout.IsCancellationRequested)
                    {
                        EndLifetimeAndAbort();

                        return GetFailure();
                    }
                    catch (Exception)
                    {
                        return Fail(ReplaySendProblemKind.ConnectionLost);
                    }
                }
    }

    /// <summary>
    /// Ends the run with a problem: the first problem is raised and the connection is aborted.
    /// </summary>
    /// <param name="problem">The problem</param>
    /// <returns>The problem the run ended with</returns>
    internal ReplaySendProblemKind Fail(ReplaySendProblemKind problem)
    {
        WebSocket? socket;
        TaskCompletionSource<ContractAcknowledgement?>? awaited;
        bool isFirst;

        lock (_stateLock)
        {
            isFirst = _failure is null;
            _failure ??= problem;
            socket = _socket;
            awaited = _awaited;
            _awaited = null;
            _isCatalogAwaited = false;
        }

        if (isFirst)
        {
            Failed?.Invoke(this, problem);
        }

        socket?.Abort();
        awaited?.TrySetResult(null);

        return GetFailure() ?? problem;
    }

    /// <summary>
    /// Waits for the receive of an unfinished read to end, so that its exception is observed; the socket is aborted when
    /// the read does not end.
    /// </summary>
    /// <param name="receiving">The read</param>
    /// <param name="socket">The socket</param>
    /// <returns>A task that completes when the read ended</returns>
    private static async Task ObserveAsync(Task receiving, WebSocket socket)
    {
        if (receiving.IsCompleted == false)
        {
            socket.Abort();
        }

        try
        {
            await receiving.ConfigureAwait(false);
        }
        catch (Exception)
        {
            // The read ended with the abort of the socket; the problem is the one of the caller.
        }
    }

    /// <summary>
    /// Reads one message of the server, at most <see cref="MaxReplyBytes" /> bytes long, or <see cref="MaxCatalogReplyBytes" />
    /// while the acknowledgement of a catalog upload is awaited and <paramref name="canGrow" /> is set; it never throws.
    /// </summary>
    /// <param name="socket">The socket</param>
    /// <param name="buffer">The buffer of <see cref="MaxReplyBytes" /> plus one byte</param>
    /// <param name="canGrow">Whether the message may use a larger buffer when a catalog acknowledgement is awaited</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The message or the problem</returns>
    private async Task<(ContractMessage? Message, ReplaySendProblemKind? Problem)> ReadMessageAsync(WebSocket socket, byte[] buffer, bool canGrow, CancellationToken cancellationToken)
    {
        try
        {
            var length = 0;
            var limit = MaxReplyBytes;
            var current = buffer;
            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(new ArraySegment<byte>(current, length, current.Length - length), cancellationToken).ConfigureAwait(false);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return (null, ReplaySendProblemKind.ConnectionLost);
                }

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    return (null, ReplaySendProblemKind.InvalidReply);
                }

                if (result.EndOfMessage == false && length + result.Count >= limit)
                {
                    if (limit != MaxReplyBytes || canGrow == false || IsCatalogAwaited() == false)
                    {
                        return (null, ReplaySendProblemKind.InvalidReply);
                    }

                    limit = MaxCatalogReplyBytes;
                    current = new byte[MaxCatalogReplyBytes + 1];
                    buffer.AsSpan(0, length + result.Count).CopyTo(current);
                }

                length += result.Count;
            }
            while (result.EndOfMessage == false);

            if (length > limit)
            {
                return (null, ReplaySendProblemKind.InvalidReply);
            }

            var read = ContractReader.Read(current.AsSpan(0, length));

            return read.Message is null
                       ? (null, ReplaySendProblemKind.InvalidReply)
                       : (read.Message, null);
        }
        catch (Exception)
        {
            return (null, ReplaySendProblemKind.ConnectionLost);
        }
    }

    /// <summary>
    /// Sends a message and waits for its acknowledgement.
    /// </summary>
    /// <param name="utf8Json">The bytes of the message</param>
    /// <param name="id">The identity of the message</param>
    /// <param name="isCatalog">Whether the message is a catalog upload, whose acknowledgement may be larger</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The acknowledgement, or <c>null</c> if the connection failed, see <see cref="Failure" /></returns>
    private async Task<ContractAcknowledgement?> SendMessageAsync(ReadOnlyMemory<byte> utf8Json, Guid id, bool isCatalog, CancellationToken cancellationToken)
    {
        try
        {
            return await SendCoreAsync(utf8Json, id, isCatalog, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            EndLifetimeAndAbort();

            throw;
        }
        catch (TimeoutException)
        {
            Fail(ReplaySendProblemKind.NoAnswer);

            return null;
        }
        catch (Exception)
        {
            Fail(ReplaySendProblemKind.ConnectionLost);

            return null;
        }
        finally
        {
            lock (_stateLock)
            {
                _awaited = null;
                _isCatalogAwaited = false;
            }
        }
    }

    /// <summary>
    /// Connects, sends the hello and waits for its answer.
    /// </summary>
    /// <param name="address">The address of the server</param>
    /// <param name="hello">The hello</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The problem, or <c>null</c> if there is none</returns>
    private async Task<ReplaySendProblemKind?> OpenCoreAsync(Uri address, ContractHello hello, CancellationToken cancellationToken)
    {
        var socket = await _connector.ConnectAsync(address, cancellationToken).ConfigureAwait(false);

        if (socket is null)
        {
            return Fail(ReplaySendProblemKind.ServerUnreachable);
        }

        lock (_stateLock)
        {
            _socket = socket;
        }

        var written = ContractWriter.Write(hello);

        if (written.Error is not null)
        {
            return Fail(ReplaySendProblemKind.ConnectionLost);
        }

        (ContractMessage? Message, ReplaySendProblemKind? Problem) outcome;

        // One deadline bounds the hello's write and the wait for its answer: the answer is due ReplyTimeout after the hello's write began.
        // The registration is disposed before the reply is handled, so a deadline that fires later cannot fail an accepted hello.
        using (var helloTimeout = new CancellationTokenSource(ReplyTimeout, _timeProvider))
            using (var helloCancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                using (RegisterNoAnswerTimeout(helloTimeout, helloCancel))
                {
                    await socket.SendAsync(written.Utf8Json, WebSocketMessageType.Text, true, helloCancel.Token).ConfigureAwait(false);

                    var receiving = ReadMessageAsync(socket, new byte[MaxReplyBytes + 1], false, _lifetime.Token);

                    try
                    {
                        outcome = await receiving.WaitAsync(helloCancel.Token).ConfigureAwait(false);
                    }
                    finally
                    {
                        await ObserveAsync(receiving, socket).ConfigureAwait(false);
                    }
                }
            }

        // Disposing the registration waited for a deadline callback running on another thread: one that fired after the answer arrived has recorded NoAnswer.
        if (GetFailure() is { } failure)
        {
            return failure;
        }

        return HandleHelloReply(socket, outcome);
    }

    /// <summary>
    /// Handles the first message of the server.
    /// </summary>
    /// <param name="socket">The socket</param>
    /// <param name="outcome">The outcome of reading the message</param>
    /// <returns>The problem, or <c>null</c> if the hello is accepted</returns>
    private ReplaySendProblemKind? HandleHelloReply(WebSocket socket, (ContractMessage? Message, ReplaySendProblemKind? Problem) outcome)
    {
        if (outcome.Problem is not null)
        {
            return Fail(outcome.Problem.Value);
        }

        switch (outcome.Message)
        {
            case ContractHelloAccepted accepted:
                {
                    ServerCatalogIdentity = accepted.CatalogIdentity;
                    _receiveLoop = Task.Run(() => ReceiveLoopAsync(socket, _lifetime.Token), CancellationToken.None);

                    return null;
                }

            case ContractHelloRefused refused:
                {
                    return Fail(refused.Reason switch
                                {
                                    ContractHelloRefusal.TokenRefused => ReplaySendProblemKind.TokenRefused,
                                    ContractHelloRefusal.CompanionConnected => ReplaySendProblemKind.CompanionConnected,
                                    _ => ReplaySendProblemKind.VersionNotSupported
                                });
                }

            default:
                {
                    return Fail(ReplaySendProblemKind.InvalidReply);
                }
        }
    }

    /// <summary>
    /// Records no answer when a timeout ends, then cancels the work it bounds.
    /// </summary>
    /// <param name="timeout">The timeout</param>
    /// <param name="cancel">The source that cancels the bounded work</param>
    /// <returns>The registration of the callback</returns>
    private CancellationTokenRegistration RegisterNoAnswerTimeout(CancellationTokenSource timeout, CancellationTokenSource cancel)
    {
        return timeout.Token.Register(() =>
                                      {
                                          Fail(ReplaySendProblemKind.NoAnswer);

                                          try
                                          {
                                              cancel.Cancel();
                                          }
                                          catch (ObjectDisposedException)
                                          {
                                              // the bounded work already ended inside the abort and left its scope
                                          }
                                      });
    }

    /// <summary>
    /// Waits for the last status send, writes the close frame and waits for the server's close.
    /// </summary>
    /// <param name="socket">The socket</param>
    /// <param name="statusSend">The last status send</param>
    /// <param name="receiveLoop">The receive loop</param>
    /// <param name="cancellationToken">The token of the caller and the close deadline</param>
    /// <returns>The problem, or <c>null</c> if there is none</returns>
    private async Task<ReplaySendProblemKind?> CloseCoreAsync(WebSocket socket, Task statusSend, Task receiveLoop, CancellationToken cancellationToken)
    {
        await statusSend.WaitAsync(cancellationToken).ConfigureAwait(false);

        lock (_stateLock)
        {
            if (_failure is not null)
            {
                return _failure;
            }

            _isClosing = true;
        }

        await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken).ConfigureAwait(false);
        await receiveLoop.WaitAsync(cancellationToken).ConfigureAwait(false);

        return null;
    }

    /// <summary>
    /// Writes a message and waits for its acknowledgement.
    /// </summary>
    /// <param name="data">The bytes of the message</param>
    /// <param name="id">The identity of the message</param>
    /// <param name="isCatalog">Whether the message is a catalog upload</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The acknowledgement, or <c>null</c> if the run failed</returns>
    private async Task<ContractAcknowledgement?> SendCoreAsync(ReadOnlyMemory<byte> data, Guid id, bool isCatalog, CancellationToken cancellationToken)
    {
        var awaited = new TaskCompletionSource<ContractAcknowledgement?>(TaskCreationOptions.RunContinuationsAsynchronously);
        WebSocket socket;

        lock (_stateLock)
        {
            if (_socket is null || _failure is not null)
            {
                return null;
            }

            socket = _socket;
            _awaitedId = id;
            _awaited = awaited;
            _isCatalogAwaited = isCatalog;
        }

        // A frame of the server that arrived before this send is read by the receive loop first.
        await Task.Yield();

        // Taking the send lock and writing the message are bounded by the reply timeout, like the acknowledgement.
        // The timeout records NoAnswer before it cancels the write: cancelling a pending write aborts a real socket, and
        // the receive loop would then record ConnectionLost first.
        // The caller's cancellation ends the client's lifetime, which cancels the write: a real socket that aborts on that
        // cancellation does so with the lifetime already ended, so the receive loop records no failure.
        // Disposing the registration does not wait for a callback running on its own thread: the abort inside Fail can end the write, which then
        // disposes writeCancel before the callback cancels it.
        using (var writeTimeout = new CancellationTokenSource(ReplyTimeout, _timeProvider))
            using (var writeCancel = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token))
                using (RegisterNoAnswerTimeout(writeTimeout, writeCancel))
                    using (cancellationToken.Register(EndLifetime))
                    {
                        try
                        {
                            await _sendLock.WaitAsync(writeCancel.Token).ConfigureAwait(false);

                            try
                            {
                                if (GetFailure() is not null)
                                {
                                    return null;
                                }

                                await socket.SendAsync(data, WebSocketMessageType.Text, true, writeCancel.Token).ConfigureAwait(false);
                            }
                            finally
                            {
                                _sendLock.Release();
                            }
                        }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested == false && writeTimeout.IsCancellationRequested)
                        {
                            throw new TimeoutException("The server did not take the message in time.");
                        }
                    }

        return await awaited.Task.WaitAsync(ReplyTimeout, _timeProvider, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sends the status of a state after the earlier status sends; it never throws.
    /// </summary>
    /// <param name="previous">The earlier status send</param>
    /// <param name="state">The state</param>
    /// <returns>A task that completes when the status is sent or the run failed</returns>
    private async Task SendStatusAsync(Task previous, PipeConnectionState state)
    {
        await previous.ConfigureAwait(false);

        try
        {
            var written = ContractWriter.Write(ContractMessageConverter.ToStatus(state));
            WebSocket? socket;

            lock (_stateLock)
            {
                socket = _failure is null ? _socket : null;
            }

            if (socket is null || written.Error is not null)
            {
                return;
            }

            await _sendLock.WaitAsync(_lifetime.Token).ConfigureAwait(false);

            try
            {
                await socket.SendAsync(written.Utf8Json, WebSocketMessageType.Text, true, _lifetime.Token).ConfigureAwait(false);
            }
            finally
            {
                _sendLock.Release();
            }
        }
        catch (Exception) when (_lifetime.IsCancellationRequested)
        {
            // The owner ended the connection: nothing more is recorded.
        }
        catch (Exception)
        {
            Fail(ReplaySendProblemKind.ConnectionLost);
        }
    }

    /// <summary>
    /// Reads the messages of the server from the hello's acceptance to the end of the connection.
    /// </summary>
    /// <param name="socket">The socket</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>A task that completes when the connection ended</returns>
    private async Task ReceiveLoopAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxReplyBytes + 1];

        while (cancellationToken.IsCancellationRequested == false)
        {
            var outcome = await ReadMessageAsync(socket, buffer, true, cancellationToken).ConfigureAwait(false);

            if (cancellationToken.IsCancellationRequested || IsClosing())
            {
                return;
            }

            var problem = outcome.Problem ?? Deliver(outcome.Message);

            if (problem is not null)
            {
                Fail(problem.Value);

                return;
            }
        }
    }

    /// <summary>
    /// Hands an acknowledgement to the send that awaits it.
    /// </summary>
    /// <param name="message">The message of the server</param>
    /// <returns>The problem, or <c>null</c> if the message is the awaited acknowledgement</returns>
    private ReplaySendProblemKind? Deliver(ContractMessage? message)
    {
        lock (_stateLock)
        {
            if (message is not ContractAcknowledgement acknowledgement || _awaited is null || acknowledgement.Id != _awaitedId)
            {
                return ReplaySendProblemKind.InvalidReply;
            }

            var awaited = _awaited;

            _awaited = null;
            _isCatalogAwaited = false;
            awaited.TrySetResult(acknowledgement);

            return null;
        }
    }

    /// <summary>
    /// Gets the problem that ended the run.
    /// </summary>
    /// <returns>The problem, or <c>null</c> if the run did not fail</returns>
    private ReplaySendProblemKind? GetFailure()
    {
        lock (_stateLock)
        {
            return _failure;
        }
    }

    /// <summary>
    /// Checks whether the acknowledgement that is awaited is the one of a catalog upload.
    /// </summary>
    /// <returns><c>true</c> if a catalog acknowledgement is awaited</returns>
    private bool IsCatalogAwaited()
    {
        lock (_stateLock)
        {
            return _awaited is not null && _isCatalogAwaited;
        }
    }

    /// <summary>
    /// Checks whether the sender closes the connection.
    /// </summary>
    /// <returns><c>true</c> if the close was started</returns>
    private bool IsClosing()
    {
        lock (_stateLock)
        {
            return _isClosing;
        }
    }

    /// <summary>
    /// Ends the lifetime of the client, which silences the receive loop and the status sends.
    /// </summary>
    private void EndLifetime()
    {
        try
        {
            _lifetime.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The client is already disposed, its lifetime ended.
        }
    }

    /// <summary>
    /// Ends the lifetime, then aborts the socket, on behalf of the caller's cancellation or the close deadline.
    /// </summary>
    private void EndLifetimeAndAbort()
    {
        EndLifetime();
        AbortSocket();
    }

    /// <summary>
    /// Aborts the socket, if there is one.
    /// </summary>
    private void AbortSocket()
    {
        WebSocket? socket;

        lock (_stateLock)
        {
            socket = _socket;
        }

        socket?.Abort();
    }

    #endregion // Methods

    #region IAsyncDisposable

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        WebSocket? socket;
        Task receiveLoop;

        lock (_stateLock)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            socket = _socket;
            receiveLoop = _receiveLoop;
        }

        await _lifetime.CancelAsync().ConfigureAwait(false);

        socket?.Abort();

        await _statusSend.ConfigureAwait(false);
        await receiveLoop.ConfigureAwait(false);

        socket?.Dispose();
        _lifetime.Dispose();
    }

    #endregion // IAsyncDisposable
}