using Censio.Server.Data;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="DeficitCoverageCache" />.
/// </summary>
[TestClass]
public sealed class DeficitCoverageCacheTests
{
    #region Constants

    /// <summary>
    /// The number of callers that ask for one state at once.
    /// </summary>
    private const int Callers = 8;

    #endregion // Constants

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeficitCoverageCacheTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public DeficitCoverageCacheTests(TestContext testContext)
    {
        TestContext = testContext;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the test context.
    /// </summary>
    public TestContext TestContext { get; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// One state is derived once, another state on its own.
    /// </summary>
    [TestMethod]
    [TestCategory("AC15")]
    public void DeficitCoverageCacheDerivesOncePerState()
    {
        var derived = new List<StoredProfileState>();
        var cache = new DeficitCoverageCache(state =>
                                             {
                                                 derived.Add(state);

                                                 return new DeficitCoverage([]);
                                             });
        var first = State();
        var second = State();

        DeficitCoverage[] results = [cache.Get(first), cache.Get(first), cache.Get(second), cache.Get(second)];

        Assert.AreSequenceEqual([first, second], derived, "Each state should be derived once");
        Assert.AreSame(results[0], results[1], "The first state should keep its coverage");
        Assert.AreSame(results[2], results[3], "The second state should keep its coverage");
        Assert.AreNotSame(results[0], results[2], "Each state should have its own coverage");
    }

    /// <summary>
    /// A cache created without a derivation derives the coverage of the state's trade routes.
    /// </summary>
    [TestMethod]
    [TestCategory("AC15")]
    public void DeficitCoverageCacheDefaultDerivesFromTradeRoutes()
    {
        var cache = new DeficitCoverageCache();
        var state = DeficitCoverageBuilderTests.State([DeficitCoverageBuilderTests.Island(1, 2.00f), DeficitCoverageBuilderTests.Island(2, -2.00f)],
                                                      [],
                                                      [DeficitCoverageBuilderTests.Supply(1, 2)]);

        var coverage = cache.Get(state);

        Assert.IsTrue(coverage.IsCovered(new IslandKey(10, 2, 0), 1), "The route should cover the deficit of island 2");
    }

    /// <summary>
    /// Callers that ask for one state at once wait for one derivation.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC15")]
    public async Task DeficitCoverageCacheConcurrentCallersDeriveOnce()
    {
        var derivations = 0;
        using var release = new ManualResetEventSlim();
        var cache = new DeficitCoverageCache(_ =>
                                             {
                                                 Interlocked.Increment(ref derivations);
                                                 release.Wait(PageTestHost.WaitBound, TestContext.CancellationToken);

                                                 return new DeficitCoverage([]);
                                             });
        var state = State();
        var threads = new Thread?[Callers];
        var calls = Enumerable.Range(0, Callers)
                              .Select(caller => Task.Factory.StartNew(() =>
                                                                      {
                                                                          Volatile.Write(ref threads[caller], Thread.CurrentThread);

                                                                          return cache.Get(state);
                                                                      },
                                                                      TestContext.CancellationToken,
                                                                      TaskCreationOptions.LongRunning,
                                                                      TaskScheduler.Default))
                              .ToArray();

        var allWaiting = SpinWait.SpinUntil(() => AreWaitingOrDone(threads, calls), PageTestHost.WaitBound);

        release.Set();

        var results = await Task.WhenAll(calls).WaitAsync(TestContext.CancellationToken);

        Assert.IsTrue(allWaiting, "Every caller should have reached the cache while the first derivation was held");
        Assert.AreEqual(1, Volatile.Read(ref derivations), "One caller should derive for all");
        Assert.HasCount(1, results.Distinct().ToList(), "Every caller should get the same coverage");
    }

    /// <summary>
    /// Creates a state without islands.
    /// </summary>
    /// <returns>The state</returns>
    private static StoredProfileState State()
    {
        return DeficitCoverageBuilderTests.State([], [], []);
    }

    /// <summary>
    /// Tells whether every caller has started and is blocked or has ended.
    /// </summary>
    /// <param name="threads">The threads of the callers, <see langword="null" /> for one not started</param>
    /// <param name="calls">The calls of the callers</param>
    /// <returns><see langword="true" /> when none of them still runs towards the cache</returns>
    private static bool AreWaitingOrDone(Thread?[] threads, Task[] calls)
    {
        return calls.Select((call, caller) => call.IsCompleted || IsBlocked(Volatile.Read(ref threads[caller])))
                    .All(isSettled => isSettled);
    }

    /// <summary>
    /// Tells whether a thread is blocked.
    /// </summary>
    /// <param name="thread">The thread, <see langword="null" /> for one not started</param>
    /// <returns><see langword="true" /> when the thread waits</returns>
    private static bool IsBlocked(Thread? thread)
    {
        return thread is not null && (thread.ThreadState & ThreadState.WaitSleepJoin) != 0;
    }

    #endregion // Methods
}