using System.Net.WebSockets;

namespace Censio.Companion.Core.Tests;

/// <summary>
/// A <see cref="WebSocket" /> that passes everything to another socket until its sends are made to fail, as a connection
/// whose writes break while its reads still work.
/// </summary>
public sealed class SendFailingWebSocket : WebSocket
{
    #region Fields

    /// <summary>
    /// The socket everything is passed to.
    /// </summary>
    private readonly WebSocket _inner;

    /// <summary>
    /// Completed when the first send failed.
    /// </summary>
    private readonly TaskCompletionSource _failedSend = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completed when the first send passed to the inner socket after <see cref="TrackPassedSends" /> or
    /// <see cref="HoldPassedSends" /> completed successfully.
    /// </summary>
    private readonly TaskCompletionSource _passedSend = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completed when a send is held.
    /// </summary>
    private readonly TaskCompletionSource _heldSend = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completed when the held sends, failing or passed, are released.
    /// </summary>
    private readonly TaskCompletionSource _releasedSends = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completed when a close frame is held.
    /// </summary>
    private readonly TaskCompletionSource _heldCloseFrame = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completed by <see cref="Abort" />, which ends a held close frame.
    /// </summary>
    private readonly TaskCompletionSource _abortedSocket = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Whether completed sends are recorded in <see cref="PassedSend" />.
    /// </summary>
    private volatile bool _isTrackingPassedSends;

    /// <summary>
    /// Whether a send passed to the inner socket is held after its write until <see cref="ReleaseSends" />.
    /// </summary>
    private volatile bool _isHoldingPassedSends;

    /// <summary>
    /// Whether sends fail.
    /// </summary>
    private volatile bool _isFailingSends;

    /// <summary>
    /// Whether a failing send is held until it is released or cancelled.
    /// </summary>
    private volatile bool _isHoldingSends;

    /// <summary>
    /// Whether the cancellation of a held send aborts the socket first, and an abort ends the pending receive at once.
    /// </summary>
    private volatile bool _isAbortingOnCancellation;

    /// <summary>
    /// Whether a close frame is held until <see cref="Abort" /> or the cancellation of its token.
    /// </summary>
    private volatile bool _isHoldingCloseFrame;

    /// <summary>
    /// Whether <see cref="Abort" /> ends a held send at once, on the aborting thread.
    /// </summary>
    private volatile bool _isEndingOnAbort;

    /// <summary>
    /// Whether <see cref="Abort" /> ends the pending receive at once, on the aborting thread, while sends pass through.
    /// </summary>
    private volatile bool _isEndingReceivesOnAbort;

    /// <summary>
    /// The held send that <see cref="Abort" /> ends, or <see langword="null" />. Created without
    /// <see cref="TaskCreationOptions.RunContinuationsAsynchronously" />.
    /// </summary>
    private volatile TaskCompletionSource? _abortableSend;

    /// <summary>
    /// The receive that is pending now, or <see langword="null" />.
    /// </summary>
    private volatile TaskCompletionSource<WebSocketReceiveResult>? _pendingReceive;

    /// <summary>
    /// The number of sends that failed or were held.
    /// </summary>
    private int _failedSendCount;

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SendFailingWebSocket" /> class.
    /// </summary>
    /// <param name="inner">The socket everything is passed to</param>
    public SendFailingWebSocket(WebSocket inner)
    {
        _inner = inner;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets a task that completes when the first send failed.
    /// </summary>
    public Task FailedSend => _failedSend.Task;

    /// <summary>
    /// Gets a task that completes when the first send passed to the inner socket after <see cref="TrackPassedSends" /> or
    /// <see cref="HoldPassedSends" /> completed successfully.
    /// </summary>
    public Task PassedSend => _passedSend.Task;

    /// <summary>
    /// Gets a task that completes when the first send was held.
    /// </summary>
    public Task HeldSend => _heldSend.Task;

    /// <summary>
    /// Gets a task that completes when the first close frame was held.
    /// </summary>
    public Task HeldCloseFrame => _heldCloseFrame.Task;

    /// <summary>
    /// Gets the number of message sends that failed or were held.
    /// </summary>
    public int FailedSendCount => Volatile.Read(ref _failedSendCount);

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Starts recording the sends passed to the inner socket in <see cref="PassedSend" />; the sends before it, such as
    /// the hello, are not recorded.
    /// </summary>
    public void TrackPassedSends()
    {
        _isTrackingPassedSends = true;
    }

    /// <summary>
    /// Makes every following message send pass to the inner socket, complete <see cref="PassedSend" /> once the inner
    /// write completed, and then wait until <see cref="ReleaseSends" /> before it returns successfully. The wait ignores
    /// the send's token and <see cref="Abort" />, as the write is already done. A held status send therefore blocks the
    /// client's disposal until <see cref="ReleaseSends" />.
    /// </summary>
    public void HoldPassedSends()
    {
        _isTrackingPassedSends = true;
        _isHoldingPassedSends = true;
    }

    /// <summary>
    /// Makes every following send, the close frame included, fail with an <see cref="IOException" />.
    /// </summary>
    public void FailSends()
    {
        _isFailingSends = true;
    }

    /// <summary>
    /// Makes every following message send wait until <see cref="ReleaseSends" /> and then fail with an
    /// <see cref="IOException" />, or end with the cancellation of its token, as a write that hangs and then breaks.
    /// </summary>
    public void HoldSends()
    {
        _isHoldingSends = true;
        _isFailingSends = true;
    }

    /// <summary>
    /// Makes every following message send wait as by <see cref="HoldSends" />, except that the cancellation of a held
    /// send's token, in one callback, first aborts the socket and then ends the held send, as the real socket does when
    /// the token of a pending write is cancelled. While this mode is on, <see cref="Abort" /> also ends the pending
    /// receive of <see cref="ReceiveAsync(ArraySegment{byte}, CancellationToken)" /> at once, on the aborting thread:
    /// a deliberate worst-case ordering (the real receive ends asynchronously) that lets a receive loop reach its
    /// failure before the send path on every run.
    /// </summary>
    public void HoldSendsAbortingOnCancellation()
    {
        _isAbortingOnCancellation = true;
        HoldSends();
    }

    /// <summary>
    /// Makes every following message send wait as by <see cref="HoldSends" />, except that <see cref="Abort" /> ends a
    /// held send at once with an <see cref="OperationCanceledException" />, and the send's continuation runs on the
    /// aborting thread. It models an abort that completes the write inline. The token of the held send still ends it.
    /// </summary>
    public void HoldSendsEndingOnAbort()
    {
        _isEndingOnAbort = true;
        HoldSends();
    }

    /// <summary>
    /// Makes <see cref="Abort" /> end the pending receive of <see cref="ReceiveAsync(ArraySegment{byte}, CancellationToken)" />
    /// at once, on the aborting thread, with an <see cref="OperationCanceledException" />, while writes pass through: a
    /// deliberate worst-case ordering (the real receive ends asynchronously) that lets a receive loop reach its failure
    /// before the code that aborted the socket continues.
    /// </summary>
    public void EndReceivesOnAbort()
    {
        _isEndingReceivesOnAbort = true;
    }

    /// <summary>
    /// Makes every following <see cref="CloseOutputAsync" /> wait until <see cref="Abort" /> or the cancellation of its
    /// token and then throw an <see cref="OperationCanceledException" />, as a close frame a peer does not take, which
    /// only the abort ends. <see cref="HeldCloseFrame" /> completes when a close frame is held.
    /// </summary>
    public void HoldCloseFrame()
    {
        _isHoldingCloseFrame = true;
    }

    /// <summary>
    /// Ends the held sends: those of <see cref="HoldPassedSends" /> return successfully, all others fail.
    /// </summary>
    public void ReleaseSends()
    {
        _releasedSends.TrySetResult();
    }

    /// <summary>
    /// Passes the outcome of the inner receive to the receive handed out, unless that one already ended.
    /// </summary>
    /// <param name="inner">The inner receive</param>
    /// <param name="receive">The receive handed out</param>
    private static void ForwardReceive(Task<WebSocketReceiveResult> inner, TaskCompletionSource<WebSocketReceiveResult> receive)
    {
        if (inner.IsCanceled)
        {
            receive.TrySetCanceled();
        }
        else if (inner.IsFaulted)
        {
            receive.TrySetException(inner.Exception.InnerExceptions);
        }
        else
        {
            receive.TrySetResult(inner.Result);
        }
    }

    /// <summary>
    /// Holds a close frame until the socket is aborted or the token is cancelled, then ends it with a cancellation.
    /// </summary>
    /// <param name="cancellationToken">The token of the close frame</param>
    /// <returns>A task that is cancelled when the socket is aborted or the token is cancelled</returns>
    /// <exception cref="OperationCanceledException">The socket was aborted or the token was cancelled</exception>
    private async Task HoldCloseFrameAsync(CancellationToken cancellationToken)
    {
        _heldCloseFrame.TrySetResult();

        await _abortedSocket.Task.WaitAsync(cancellationToken).ConfigureAwait(false);

        throw new OperationCanceledException("The socket was aborted.");
    }

    /// <summary>
    /// Passes a send to the inner socket, records that it completed, and holds it if <see cref="HoldPassedSends" /> was
    /// called before it.
    /// </summary>
    /// <param name="buffer">The message</param>
    /// <param name="messageType">The type of the message</param>
    /// <param name="endOfMessage">Whether the message ends here</param>
    /// <param name="cancellationToken">The token of the send</param>
    /// <returns>A task that completes when the inner send completed and a hold of it was released</returns>
    private async ValueTask PassSendAsync(ReadOnlyMemory<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
    {
        var isHeld = _isHoldingPassedSends;

        await _inner.SendAsync(buffer, messageType, endOfMessage, cancellationToken).ConfigureAwait(false);

        if (_isTrackingPassedSends)
        {
            _passedSend.TrySetResult();
        }

        if (isHeld)
        {
            // Neither the token nor an abort ends this wait: the write is done and must not turn into a failure.
            await _releasedSends.Task.ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Holds a send until it is released or its token is cancelled, then fails it.
    /// </summary>
    /// <param name="cancellationToken">The token of the send</param>
    /// <returns>A task that fails when the send is released or cancelled</returns>
    /// <exception cref="IOException">The send was released</exception>
    private async ValueTask HoldAsync(CancellationToken cancellationToken)
    {
        _heldSend.TrySetResult();

        if (_isEndingOnAbort)
        {
            // Deliberately without RunContinuationsAsynchronously: ending the send in Abort runs its continuation inline.
            var aborted = new TaskCompletionSource();

            _abortableSend = aborted;

            using var cancellation = cancellationToken.Register(() => aborted.TrySetCanceled(cancellationToken));

            _ = _releasedSends.Task.ContinueWith(_ => aborted.TrySetException(new IOException("The connection's writes failed.")),
                                                 CancellationToken.None,
                                                 TaskContinuationOptions.ExecuteSynchronously,
                                                 TaskScheduler.Default);

            await aborted.Task.ConfigureAwait(false);
        }

        if (_isAbortingOnCancellation)
        {
            var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            // One callback: the abort first, then the end of the held send.
            using var registration = cancellationToken.Register(() =>
                                                                {
                                                                    Abort();
                                                                    cancelled.TrySetResult();
                                                                });

            var finished = await Task.WhenAny(_releasedSends.Task, cancelled.Task).ConfigureAwait(false);

            if (ReferenceEquals(finished, cancelled.Task))
            {
                throw new OperationCanceledException(cancellationToken);
            }
        }
        else
        {
            await _releasedSends.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        throw new IOException("The connection's writes failed.");
    }

    #endregion // Methods

    #region WebSocket

    /// <inheritdoc />
    public override WebSocketCloseStatus? CloseStatus => _inner.CloseStatus;

    /// <inheritdoc />
    public override string? CloseStatusDescription => _inner.CloseStatusDescription;

    /// <inheritdoc />
    public override WebSocketState State => _inner.State;

    /// <inheritdoc />
    public override string? SubProtocol => _inner.SubProtocol;

    /// <inheritdoc />
    public override void Abort()
    {
        _inner.Abort();
        _abortedSocket.TrySetResult();

        _abortableSend?.TrySetException(new OperationCanceledException("The socket was aborted."));

        if (_isAbortingOnCancellation || _isEndingReceivesOnAbort)
        {
            _pendingReceive?.TrySetException(new OperationCanceledException("The socket was aborted."));
        }
    }

    /// <inheritdoc />
    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
    {
        return _inner.CloseAsync(closeStatus, statusDescription, cancellationToken);
    }

    /// <inheritdoc />
    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
    {
        if (_isHoldingCloseFrame)
        {
            return HoldCloseFrameAsync(cancellationToken);
        }

        if (_isFailingSends)
        {
            _failedSend.TrySetResult();

            return Task.FromException(new IOException("The connection's writes failed."));
        }

        return _inner.CloseOutputAsync(closeStatus, statusDescription, cancellationToken);
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        _inner.Dispose();
    }

    /// <inheritdoc />
    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
    {
        // Deliberately without RunContinuationsAsynchronously: ending the receive in Abort runs the awaiting receive loop inline.
        var receive = new TaskCompletionSource<WebSocketReceiveResult>();
        var inner = _inner.ReceiveAsync(buffer, cancellationToken);

        _pendingReceive = receive;

        _ = inner.ContinueWith(task => ForwardReceive(task, receive),
                               CancellationToken.None,
                               TaskContinuationOptions.ExecuteSynchronously,
                               TaskScheduler.Default);

        return receive.Task;
    }

    /// <inheritdoc />
    public override ValueTask<ValueWebSocketReceiveResult> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        return _inner.ReceiveAsync(buffer, cancellationToken);
    }

    /// <inheritdoc />
    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
    {
        return SendAsync(buffer.AsMemory(), messageType, endOfMessage, cancellationToken).AsTask();
    }

    /// <inheritdoc />
    public override ValueTask SendAsync(ReadOnlyMemory<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
    {
        if (_isFailingSends)
        {
            Interlocked.Increment(ref _failedSendCount);
        }

        if (_isHoldingSends)
        {
            return HoldAsync(cancellationToken);
        }

        if (_isFailingSends)
        {
            _failedSend.TrySetResult();

            return ValueTask.FromException(new IOException("The connection's writes failed."));
        }

        return PassSendAsync(buffer, messageType, endOfMessage, cancellationToken);
    }

    #endregion // WebSocket
}