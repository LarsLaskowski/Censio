using System.Globalization;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="PageAddress" />.
/// </summary>
[TestClass]
public sealed class PageAddressTests
{
    #region Constants

    /// <summary>
    /// A profile identity in the form the addresses carry.
    /// </summary>
    private const string ProfileText = "0f8fad5b-d9cb-469f-a165-70867728950e";

    #endregion // Constants

    #region Properties

    /// <summary>
    /// Gets the texts that are no profile identity: none, empty, short, other GUID forms, markup, surrounding spaces and a
    /// 2,000-character text.
    /// </summary>
    private static IEnumerable<object?[]> MalformedProfiles
    {
        get
        {
            yield return [null];
            yield return [string.Empty];
            yield return ["x"];
            yield return ["0f8fad5bd9cb469fa16570867728950e"];
            yield return ["{" + ProfileText + "}"];
            yield return ["(" + ProfileText + ")"];
            yield return [" " + ProfileText];
            yield return [ProfileText + " "];
            yield return [ProfileText[..35]];
            yield return [ProfileText + "0"];
            yield return ["0f8fad5b-d9cb-469f-a165-70867728950g"];
            yield return ["<b>"];
            yield return ["%3Cb%3E"];
            yield return [new string('a', 2000)];
        }
    }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// The user guide link names the Companion section of the language's part of the guide on main.
    /// </summary>
    /// <param name="language">The language</param>
    /// <param name="expected">The address</param>
    [TestMethod]
    [TestCategory("AC14")]
    [DataRow(UiLanguage.English, "https://github.com/LarsLaskowski/Censio/blob/main/docs/USER_GUIDE.md#companion")]
    [DataRow(UiLanguage.German, "https://github.com/LarsLaskowski/Censio/blob/main/docs/USER_GUIDE.md#companion-1")]
    public void PageAddressUserGuideCompanionLinkNamesSectionOfLanguage(UiLanguage language, string expected)
    {
        // Act
        var address = PageAddress.UserGuideCompanionLink(language);

        // Assert
        Assert.AreEqual(expected, address, "The link should name the language's Companion section");
    }

    /// <summary>
    /// A profile identity in its 36-character form parses to that identity.
    /// </summary>
    [TestMethod]
    [TestCategory("AC9")]
    public void PageAddressTryParseProfileAcceptsIdentity()
    {
        // Act
        var parsed = PageAddress.TryParseProfile(ProfileText, out var profileId);

        // Assert
        Assert.IsTrue(parsed, "The identity should parse");
        Assert.AreEqual(Guid.Parse(ProfileText), profileId, "The parsed identity should be the one given");
    }

    /// <summary>
    /// Any text that is not an identity in its 36-character form is refused.
    /// </summary>
    /// <param name="text">The text</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DynamicData(nameof(MalformedProfiles))]
    public void PageAddressTryParseProfileRefusesMalformedText(string? text)
    {
        // Act
        var parsed = PageAddress.TryParseProfile(text, out _);

        // Assert
        Assert.IsFalse(parsed, "A text that is no identity in its 36-character form should be refused");
    }

    /// <summary>
    /// A session GUID of digits with an optional leading minus parses over the whole range of a 32-bit integer.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="expected">The expected session GUID</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("3245", 3245)]
    [DataRow("0", 0)]
    [DataRow("-5", -5)]
    [DataRow("2147483647", int.MaxValue)]
    [DataRow("-2147483648", int.MinValue)]
    public void PageAddressTryParseSessionAcceptsInteger(string text, int expected)
    {
        // Act
        var parsed = PageAddress.TryParseSession(text, out var sessionGuid);

        // Assert
        Assert.IsTrue(parsed, $"The session GUID {text} should parse");
        Assert.AreEqual(expected, sessionGuid, "The parsed session GUID should be the one given");
    }

    /// <summary>
    /// A session text with a plus sign, spaces, separators, an exponent, digits of another script, beyond the range or
    /// without digits is refused.
    /// </summary>
    /// <param name="text">The text</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("-")]
    [DataRow("+5")]
    [DataRow(" 5")]
    [DataRow("5 ")]
    [DataRow("1,000")]
    [DataRow("1.0")]
    [DataRow("1e3")]
    [DataRow("0x10")]
    [DataRow("٣")]
    [DataRow("2147483648")]
    [DataRow("-2147483649")]
    [DataRow("%3Cb%3E")]
    public void PageAddressTryParseSessionRefusesMalformedText(string? text)
    {
        // Act
        var parsed = PageAddress.TryParseSession(text, out _);

        // Assert
        Assert.IsFalse(parsed, $"The session text {text} should be refused");
    }

    /// <summary>
    /// An island ID or area index of digits from 0 to 255 parses.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="expected">The expected value</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("0", (byte)0)]
    [DataRow("10", (byte)10)]
    [DataRow("255", (byte)255)]
    public void PageAddressTryParseByteAcceptsByte(string text, byte expected)
    {
        // Act
        var parsed = PageAddress.TryParseByte(text, out var value);

        // Assert
        Assert.IsTrue(parsed, $"The byte {text} should parse");
        Assert.AreEqual(expected, value, "The parsed byte should be the one given");
    }

    /// <summary>
    /// A byte text with a sign, a space, beyond 255 or without digits is refused: the minus belongs to the session GUID
    /// only.
    /// </summary>
    /// <param name="text">The text</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("-1")]
    [DataRow("-0")]
    [DataRow("+1")]
    [DataRow(" 1")]
    [DataRow("256")]
    [DataRow("1.5")]
    [DataRow("x")]
    public void PageAddressTryParseByteRefusesMalformedText(string? text)
    {
        // Act
        var parsed = PageAddress.TryParseByte(text, out _);

        // Assert
        Assert.IsFalse(parsed, $"The byte text {text} should be refused");
    }

    /// <summary>
    /// A good segment is read like a session segment: digits with an optional leading minus over the range of a 32-bit
    /// integer; anything else is refused.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="expectedParsed">Whether the text is a good</param>
    /// <param name="expectedGuid">The expected product GUID of a good</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow("2077", true, 2077)]
    [DataRow("0", true, 0)]
    [DataRow("-5", true, -5)]
    [DataRow("2147483647", true, int.MaxValue)]
    [DataRow("-2147483648", true, int.MinValue)]
    [DataRow(null, false, 0)]
    [DataRow("", false, 0)]
    [DataRow("-", false, 0)]
    [DataRow("+5", false, 0)]
    [DataRow(" 5", false, 0)]
    [DataRow("1,000", false, 0)]
    [DataRow("1e3", false, 0)]
    [DataRow("٣", false, 0)]
    [DataRow("2147483648", false, 0)]
    [DataRow("12345678901", false, 0)]
    [DataRow("%3Cb%3E", false, 0)]
    public void PageAddressTryParseGoodAcceptsSessionForm(string? text, bool expectedParsed, int expectedGuid)
    {
        // Act
        var parsed = PageAddress.TryParseGood(text, out var productGuid);

        // Assert
        Assert.AreEqual(expectedParsed, parsed, $"The good segment '{text}' should be {(expectedParsed ? "accepted" : "refused")}");
        Assert.AreEqual(expectedGuid, productGuid, "The product GUID should be the one given, or 0 for a refused text");
    }

    /// <summary>
    /// The address of a good's page carries the profile, the island's session, ID and area, and the good.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="expectedSuffix">The expected end of the address</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(2077, "/islands/3245/1/0/goods/2077")]
    [DataRow(-5, "/islands/3245/1/0/goods/-5")]
    public void PageAddressGoodLinkCarriesProfileIslandAndGood(int productGuid, string expectedSuffix)
    {
        // Act
        var link = PageAddress.GoodLink(new Guid(ProfileText), new IslandKey(3245, 1, 0), productGuid);

        // Assert
        Assert.AreEqual($"/profiles/{ProfileText}{expectedSuffix}", link, "The good's address should carry the profile, the island and the good");
    }

    /// <summary>
    /// The address of a region's goods balance carries the profile and the given session of the region.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="expectedSuffix">The expected end of the address</param>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(3245, "/sessions/3245/balance")]
    [DataRow(-5, "/sessions/-5/balance")]
    [DataRow(int.MinValue, "/sessions/-2147483648/balance")]
    public void PageAddressBalanceLinkReturnsBalanceAddress(int sessionGuid, string expectedSuffix)
    {
        // Act
        var link = PageAddress.BalanceLink(new Guid(ProfileText), sessionGuid);

        // Assert
        Assert.AreEqual($"/profiles/{ProfileText}{expectedSuffix}", link, "The balance's address should carry the profile and the session");
    }

    /// <summary>
    /// The address of a region's efficiency carries the profile and the given session of the region.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="expectedSuffix">The expected end of the address</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(3245, "/sessions/3245/efficiency")]
    [DataRow(-5, "/sessions/-5/efficiency")]
    [DataRow(int.MinValue, "/sessions/-2147483648/efficiency")]
    public void PageAddressEfficiencyLinkReturnsEfficiencyAddress(int sessionGuid, string expectedSuffix)
    {
        // Act
        var link = PageAddress.EfficiencyLink(new Guid(ProfileText), sessionGuid);

        // Assert
        Assert.AreEqual($"/profiles/{ProfileText}{expectedSuffix}", link, "The efficiency's address should carry the profile and the session");
    }

    /// <summary>
    /// The address of a region's economics carries the profile and the given session of the region.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="expectedSuffix">The expected end of the address</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(3245, "/sessions/3245/economics")]
    [DataRow(-5, "/sessions/-5/economics")]
    [DataRow(int.MinValue, "/sessions/-2147483648/economics")]
    public void PageAddressEconomicsLinkReturnsEconomicsAddress(int sessionGuid, string expectedSuffix)
    {
        // Act
        var link = PageAddress.EconomicsLink(new Guid(ProfileText), sessionGuid);

        // Assert
        Assert.AreEqual($"/profiles/{ProfileText}{expectedSuffix}", link, "The economics' address should carry the profile and the session");
    }

    /// <summary>
    /// The address of a region's workforce carries the profile and the given session of the region.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="expectedSuffix">The expected end of the address</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(3245, "/sessions/3245/workforce")]
    [DataRow(-5, "/sessions/-5/workforce")]
    [DataRow(int.MinValue, "/sessions/-2147483648/workforce")]
    public void PageAddressWorkforceLinkReturnsWorkforceAddress(int sessionGuid, string expectedSuffix)
    {
        // Act
        var link = PageAddress.WorkforceLink(new Guid(ProfileText), sessionGuid);

        // Assert
        Assert.AreEqual($"/profiles/{ProfileText}{expectedSuffix}", link, "The workforce's address should carry the profile and the session");
    }

    /// <summary>
    /// On an address that carries a profile, the Regions entry links to that profile's overview, query and fragment
    /// ignored.
    /// </summary>
    /// <param name="relativePath">The base-relative address after the profile identity</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow("/regions")]
    [DataRow("/sessions/3245")]
    [DataRow("/islands/3245/1/0")]
    [DataRow("/regions?x=1#top")]
    public void PageAddressRegionsEntryLinkCarriesProfileOfAddress(string relativePath)
    {
        // Act
        var link = PageAddress.RegionsEntryLink($"profiles/{ProfileText}{relativePath}");

        // Assert
        Assert.AreEqual($"/profiles/{ProfileText}/regions", link, $"The Regions entry on profiles/<profile>{relativePath} should carry the profile");
    }

    /// <summary>
    /// On an address that carries no well-formed profile, the Regions entry links to the overview of the newest profile.
    /// </summary>
    /// <param name="relativePath">The base-relative address</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow("")]
    [DataRow("regions")]
    [DataRow("profiles/x/regions")]
    [DataRow("profiles/")]
    [DataRow(null)]
    public void PageAddressRegionsEntryLinkWithoutProfileIsRegions(string? relativePath)
    {
        // Act
        var link = PageAddress.RegionsEntryLink(relativePath);

        // Assert
        Assert.AreEqual("/regions", link, $"The Regions entry on '{relativePath}' should lead to /regions");
    }

    /// <summary>
    /// The address of a profile's trade routes carries the profile.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void PageAddressTradeRoutesLinkCarriesProfile()
    {
        // Act
        var link = PageAddress.TradeRoutesLink(new Guid(ProfileText));

        // Assert
        Assert.AreEqual($"/profiles/{ProfileText}/trade-routes", link, "The trade routes' address should carry the profile");
    }

    /// <summary>
    /// The trade-routes entry links to the trade routes of the profile an address carries, query and fragment ignored, and
    /// to <c>/trade-routes</c> on an address without a well-formed profile.
    /// </summary>
    /// <param name="relativePath">The base-relative address</param>
    /// <param name="expected">The address the entry should lead to</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow("profiles/" + ProfileText + "/regions", "/profiles/" + ProfileText + "/trade-routes")]
    [DataRow("profiles/" + ProfileText + "/trade-routes", "/profiles/" + ProfileText + "/trade-routes")]
    [DataRow("profiles/" + ProfileText + "/islands/3245/1/0", "/profiles/" + ProfileText + "/trade-routes")]
    [DataRow("profiles/" + ProfileText + "/trade-routes?x=1#top", "/profiles/" + ProfileText + "/trade-routes")]
    [DataRow("profiles/" + ProfileText, "/profiles/" + ProfileText + "/trade-routes")]
    [DataRow("", "/trade-routes")]
    [DataRow("trade-routes", "/trade-routes")]
    [DataRow("regions", "/trade-routes")]
    [DataRow("profiles/x/trade-routes", "/trade-routes")]
    [DataRow("profiles/", "/trade-routes")]
    [DataRow(null, "/trade-routes")]
    public void PageAddressTradeRoutesEntryLinkFollowsProfileAddress(string? relativePath, string expected)
    {
        // Act
        var link = PageAddress.TradeRoutesEntryLink(relativePath);

        // Assert
        Assert.AreEqual(expected, link, $"The trade-routes entry on '{relativePath}' should lead to {expected}");
    }

    /// <summary>
    /// The address of a profile's goods search carries the profile, and the address of a good's result the profile and the
    /// product GUID in the form the good segment parses back.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="expectedSegment">The expected good segment</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(2077, "2077")]
    [DataRow(-5, "-5")]
    [DataRow(int.MinValue, "-2147483648")]
    [DataRow(int.MaxValue, "2147483647")]
    public void PageAddressGoodsLinksCarryProfileAndGood(int productGuid, string expectedSegment)
    {
        // Act
        var searchLink = PageAddress.GoodsLink(new Guid(ProfileText));
        var resultLink = PageAddress.GoodsResultLink(new Guid(ProfileText), productGuid);

        // Assert
        var parsed = PageAddress.TryParseGood(expectedSegment, out var parsedGuid);

        Assert.AreEqual($"/profiles/{ProfileText}/goods", searchLink, "The goods search's address should carry the profile");
        Assert.AreEqual($"/profiles/{ProfileText}/goods/{expectedSegment}", resultLink, "The result's address should carry the profile and the good");
        Assert.IsTrue(parsed, "The good segment of the result's address should parse as the good's page parses it");
        Assert.AreEqual(productGuid, parsedGuid, "The good segment should parse back to the product GUID");
    }

    /// <summary>
    /// The goods entry links to the goods search of the profile an address carries, query and fragment ignored, and to
    /// <c>/goods</c> on an address without a well-formed profile.
    /// </summary>
    /// <param name="relativePath">The base-relative address</param>
    /// <param name="expected">The address the entry should lead to</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow("profiles/" + ProfileText + "/regions", "/profiles/" + ProfileText + "/goods")]
    [DataRow("profiles/" + ProfileText + "/goods", "/profiles/" + ProfileText + "/goods")]
    [DataRow("profiles/" + ProfileText + "/goods/2077", "/profiles/" + ProfileText + "/goods")]
    [DataRow("profiles/" + ProfileText + "/islands/3245/1/0", "/profiles/" + ProfileText + "/goods")]
    [DataRow("profiles/" + ProfileText + "/trade-routes?x=1#top", "/profiles/" + ProfileText + "/goods")]
    [DataRow("profiles/" + ProfileText, "/profiles/" + ProfileText + "/goods")]
    [DataRow("", "/goods")]
    [DataRow("goods", "/goods")]
    [DataRow("regions", "/goods")]
    [DataRow("trade-routes", "/goods")]
    [DataRow("profiles/x/goods", "/goods")]
    [DataRow("profiles/", "/goods")]
    [DataRow(null, "/goods")]
    public void PageAddressGoodsEntryLinkFollowsProfileOfAddress(string? relativePath, string expected)
    {
        // Act
        var link = PageAddress.GoodsEntryLink(relativePath);

        // Assert
        Assert.AreEqual(expected, link, $"The goods entry on '{relativePath}' should lead to {expected}");
    }

    /// <summary>
    /// The link to a route names it by its ID alone, in the fragment the page reads back, and the link to an island's
    /// section names the section.
    /// </summary>
    /// <param name="routeId">The route ID</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(0)]
    [DataRow(7)]
    [DataRow(-5)]
    [DataRow(int.MaxValue)]
    [DataRow(int.MinValue)]
    public void PageAddressTradeRouteFragmentReadsBack(int routeId)
    {
        // Arrange
        var profile = new Guid("11111111-1111-4111-8111-111111111111");
        var island = new IslandKey(3245, 1, 0);

        // Act
        var link = PageAddress.TradeRouteLink(profile, routeId);
        var isRead = PageAddress.TryParseTradeRoute("http://localhost" + link, out var read);
        var sectionLink = PageAddress.IslandRoutesLink(profile, island);

        // Assert
        var number = routeId.ToString(CultureInfo.InvariantCulture);

        Assert.AreEqual($"/profiles/{profile}/trade-routes#route-{number}", link, "The link should carry the route's ID alone");
        Assert.AreEqual($"route-{number}", PageAddress.TradeRouteTarget(routeId), "The target should be the fragment of the link");
        Assert.IsTrue(isRead, "The fragment of the link should be read");
        Assert.AreEqual(routeId, read, "The ID should read back");
        Assert.AreEqual($"/profiles/{profile}/islands/3245/1/0#trade-routes", sectionLink, "The section link should be the island's address with the section's fragment");
        Assert.AreEqual("trade-routes", PageAddress.TradeRoutesSection, "The section's ID should be the fragment");
        Assert.IsTrue(PageAddress.IsTradeRoutesSection("http://localhost" + sectionLink), "The section link should name the section");
        Assert.IsFalse(PageAddress.IsTradeRoutesSection("http://localhost" + link), "A route link should not name the section");
    }

    /// <summary>
    /// Only a fragment of exactly the form of a route link names a route.
    /// </summary>
    /// <param name="address">The address</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("http://localhost/trade-routes")]
    [DataRow("http://localhost/trade-routes#route-")]
    [DataRow("http://localhost/trade-routes#route-abc")]
    [DataRow("http://localhost/trade-routes#route-5x")]
    [DataRow("http://localhost/trade-routes#route-+5")]
    [DataRow("http://localhost/trade-routes#route- 5")]
    [DataRow("http://localhost/trade-routes#route-2147483648")]
    [DataRow("http://localhost/trade-routes#route-00000000005")]
    [DataRow("http://localhost/trade-routes#Route-5")]
    [DataRow("http://localhost/trade-routes#trade-routes")]
    [DataRow("http://localhost/trade-routes?route-5")]
    public void PageAddressTryParseTradeRouteRefusesOtherFragments(string? address)
    {
        // Act
        var isRead = PageAddress.TryParseTradeRoute(address, out _);

        // Assert
        Assert.IsFalse(isRead, "Only the form of a route link should name a route");
    }

    #endregion // Methods
}