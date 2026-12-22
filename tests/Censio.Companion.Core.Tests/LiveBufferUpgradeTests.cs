using System.Text;

using Censio.Contracts;

namespace Censio.Companion.Core.Tests;

/// <summary>
/// Tests for <see cref="LiveBufferUpgrade" />.
/// </summary>
[TestClass]
public sealed class LiveBufferUpgradeTests
{
    #region Properties

    /// <summary>
    /// Gets the buffered messages of version 3 that are raised: the name of the case, the message and its type.
    /// </summary>
    private static IEnumerable<object[]> RaisedRows
    {
        get
        {
            yield return new object[] { "tick", Version3Examples.Tick, typeof(ContractTick) };
            yield return new object[] { "tick whose island name holds the version text", Version3Examples.Tick.Replace("\"name\":\"Isle\"", "\"name\":\"\\\"contractVersion\\\":3\"", StringComparison.Ordinal), typeof(ContractTick) };
            yield return new object[] { "session start", Version3Examples.SessionStart, typeof(ContractSessionStart) };
            yield return new object[] { "session end", Version3Examples.SessionEnd, typeof(ContractSessionEnd) };
        }
    }

    /// <summary>
    /// Gets the buffered entries that give no message: the name of the case and the text.
    /// </summary>
    private static IEnumerable<object[]> RefusedRows
    {
        get
        {
            yield return new object[] { "trade routes", Version3Examples.TradeRoutes };
            yield return new object[] { "trade routes without routes", Version3Examples.TradeRoutes[..Version3Examples.TradeRoutes.IndexOf("\"routes\":", StringComparison.Ordinal)] + "\"routes\":[]}" };
            yield return new object[] { "trade routes with a route without stations", Version3Examples.TradeRoutes[..Version3Examples.TradeRoutes.IndexOf("\"stations\":", StringComparison.Ordinal)] + "\"stations\":[]}]}" };
            yield return new object[] { "profile deletion", Version3Examples.ProfileDeletion };
            yield return new object[] { "tick cut off", Version3Examples.Tick[..^10] };
            yield return new object[] { "tick with an unknown property", Version3Examples.Tick.Replace("\"gameTime\":42", "\"gameTime\":42,\"future\":1", StringComparison.Ordinal) };
            yield return new object[] { "tick of version 2", Version3Examples.Tick.Replace("\"contractVersion\":3", "\"contractVersion\":2", StringComparison.Ordinal) };
            yield return new object[] { "not JSON", "not json" };
        }
    }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// A buffered tick or session event of version 3 is raised: the bytes to send differ in the version number alone, the
    /// message is read from them, and the buffered bytes stay as they were.
    /// </summary>
    /// <param name="label">The name of the case</param>
    /// <param name="text">The buffered message</param>
    /// <param name="type">The type of the message</param>
    [TestMethod]
    [TestCategory("AC12")]
    [DynamicData(nameof(RaisedRows))]
    public void LiveBufferUpgradeRaisesVersionThreeMessage(string label, string text, Type type)
    {
        // Arrange
        var buffered = Encoding.UTF8.GetBytes(text);
        var root = text.IndexOf("\"contractVersion\":3", StringComparison.Ordinal);
        var expected = string.Concat(text.AsSpan(0, root), "\"contractVersion\":4", text.AsSpan(root + "\"contractVersion\":3".Length));

        // Act
        var result = LiveBufferUpgrade.Read(buffered);

        // Assert
        Assert.IsNotNull(result.Message, $"The message should be raised: {label}");
        Assert.AreEqual(type, result.Message.GetType(), $"The message should keep its type: {label}");
        Assert.AreEqual(expected, Encoding.UTF8.GetString(result.Utf8Json.Span), $"Only the version number should differ: {label}");
        Assert.AreEqual(text, Encoding.UTF8.GetString(buffered), $"The buffered bytes should stay as they were: {label}");
    }

    /// <summary>
    /// A buffered trade-routes message of version 3, any other message that is not a tick or a session event, and an entry
    /// that cannot be read give no message.
    /// </summary>
    /// <param name="label">The name of the case</param>
    /// <param name="text">The buffered entry</param>
    [TestMethod]
    [TestCategory("AC12")]
    [DynamicData(nameof(RefusedRows))]
    public void LiveBufferUpgradeRefusesTradeRoutesAndDamagedMessage(string label, string text)
    {
        // Arrange
        var buffered = Encoding.UTF8.GetBytes(text);

        // Act
        var result = LiveBufferUpgrade.Read(buffered);

        // Assert
        Assert.IsNull(result.Message, $"The entry should give no message: {label}");
    }

    #endregion // Methods
}