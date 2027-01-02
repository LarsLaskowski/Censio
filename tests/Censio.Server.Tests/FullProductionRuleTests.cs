using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="FullProductionRule" />.
/// </summary>
[TestClass]
public sealed class FullProductionRuleTests
{
    #region Methods

    /// <summary>
    /// The production at full output has to meet the consumption of the moment and the consumption at full output, and a
    /// good without buildings produces nothing at full output.
    /// </summary>
    /// <param name="production">The production</param>
    /// <param name="consumption">The consumption</param>
    /// <param name="fullProduction">The production at full output</param>
    /// <param name="fullConsumption">The consumption at full output</param>
    /// <param name="expected">Whether the production at full output is sufficient</param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(1f, 5f, 19f, 6f, true)]
    [DataRow(1f, 5f, 4f, 2f, false)]
    [DataRow(0.94f, 3.68f, 4.98f, 5.80f, false)]
    [DataRow(0f, 5f, 0f, 5f, false)]
    public void FullProductionRuleComparesWithHigherConsumption(float production, float consumption, float fullProduction, float fullConsumption, bool expected)
    {
        AssertRule(production, consumption, fullProduction, fullConsumption, expected, "The production at full output should be compared with the higher consumption");
    }

    /// <summary>
    /// The comparison uses the values rounded to two decimals: equal is sufficient, 0.01 less is not, and a production of
    /// the moment of 0.00 does not prevent it.
    /// </summary>
    /// <param name="production">The production</param>
    /// <param name="consumption">The consumption</param>
    /// <param name="fullProduction">The production at full output</param>
    /// <param name="fullConsumption">The consumption at full output</param>
    /// <param name="expected">Whether the production at full output is sufficient</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(1f, 5f, 5f, 5f, true)]
    [DataRow(1f, 5f, 4.99f, 5f, false)]
    [DataRow(1f, 4f, 4.99f, 5f, false)]
    [DataRow(1f, 5.004f, 4.996f, 5.004f, true)]
    [DataRow(0f, 5f, 19f, 5f, true)]
    public void FullProductionRuleRoundsToTwoDecimals(float production, float consumption, float fullProduction, float fullConsumption, bool expected)
    {
        AssertRule(production, consumption, fullProduction, fullConsumption, expected, "The rounded values should be compared");
    }

    /// <summary>
    /// A missing consumption, a missing or not positive production at full output, and a delta that is no deficit give no
    /// marker. Each row is rejected by one guard alone.
    /// </summary>
    /// <param name="production">The production</param>
    /// <param name="consumption">The consumption</param>
    /// <param name="fullProduction">The production at full output</param>
    /// <param name="fullConsumption">The consumption at full output</param>
    /// <param name="delta">The delta</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(1f, null, 19f, 5f, -1f)]
    [DataRow(1f, 5f, null, 5f, -4f)]
    [DataRow(0f, 0f, 0f, 0f, -1f)]
    [DataRow(6f, 5f, 19f, 5f, 1f)]
    [DataRow(4.996f, 5f, 19f, 5f, -0.004f)]
    public void FullProductionRuleMissingOrZeroValuesGiveNoMarker(float? production, float? consumption, float? fullProduction, float? fullConsumption, float delta)
    {
        // Arrange
        var entry = PageTestHost.FullOutputEntry(1001, production, consumption, fullProduction, fullConsumption, delta);

        // Act
        var isSufficient = FullProductionRule.IsSufficient(entry);

        // Assert
        Assert.IsFalse(isSufficient, "No marker should be given");
    }

    /// <summary>
    /// Without a consumption at full output the consumption of the moment alone decides.
    /// </summary>
    /// <param name="fullProduction">The production at full output</param>
    /// <param name="expected">Whether the production at full output is sufficient</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(5f, true)]
    [DataRow(4.99f, false)]
    public void FullProductionRuleMissingFullConsumptionUsesConsumption(float fullProduction, bool expected)
    {
        // Arrange
        var entry = PageTestHost.FullOutputEntry(1001, 1f, 5f, fullProduction, null);

        // Act
        var isSufficient = FullProductionRule.IsSufficient(entry);

        // Assert
        Assert.AreEqual(expected, isSufficient, "The consumption of the moment should decide");
    }

    /// <summary>
    /// Asserts the decision for an entry of the given values, with the delta of production minus consumption.
    /// </summary>
    /// <param name="production">The production</param>
    /// <param name="consumption">The consumption</param>
    /// <param name="fullProduction">The production at full output</param>
    /// <param name="fullConsumption">The consumption at full output</param>
    /// <param name="expected">Whether the production at full output is sufficient</param>
    /// <param name="message">The assertion message</param>
    private static void AssertRule(float production, float consumption, float fullProduction, float fullConsumption, bool expected, string message)
    {
        var entry = PageTestHost.FullOutputEntry(1001, production, consumption, fullProduction, fullConsumption);

        var isSufficient = FullProductionRule.IsSufficient(entry);

        Assert.AreEqual(expected, isSufficient, message);
    }

    #endregion // Methods
}