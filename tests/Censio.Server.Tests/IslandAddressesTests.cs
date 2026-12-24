namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="IslandAddresses" />.
/// </summary>
[TestClass]
public sealed class IslandAddressesTests
{
    #region Methods

    /// <summary>
    /// A stop of a known island gives the address of its page, an empty name included; an unknown island and the shown
    /// island give none.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    [TestCategory("AC4")]
    public void IslandAddressesFindGivesAddressOfKnownIslandOnly()
    {
        // Arrange
        var profile = new Guid("11111111-1111-4111-8111-111111111111");
        var addresses = new IslandAddresses(profile, new IslandKey(20, 4, 0));
        TradeRouteStop[] stops = [
                                     PageTestHost.Stop(1, null),
                                     PageTestHost.Stop(2, string.Empty),
                                     PageTestHost.Stop(3, "Sepat"),
                                     PageTestHost.Stop(4, "Shown")
                                 ];

        // Act
        var found = stops.Select(stop => addresses.Find(stop) ?? "plain").ToList();

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("plain", PageTestHost.IslandAddress(profile, 20, 2), PageTestHost.IslandAddress(profile, 20, 3), "plain"), found, "Only known islands other than the shown one should have an address");
    }

    #endregion // Methods
}