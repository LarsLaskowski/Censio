using System.Globalization;

namespace Censio.Server;

/// <summary>
/// Parses the segments of a data page address and builds the links to the data pages and the user guide.
/// </summary>
public static class PageAddress
{
    #region Constants

    /// <summary>
    /// The fragment of the trade routes section of an island's page.
    /// </summary>
    public const string TradeRoutesSection = "trade-routes";

    /// <summary>
    /// The start of the fragment that names a trade route.
    /// </summary>
    private const string TradeRoutePrefix = "route-";

    /// <summary>
    /// The most digits of a route ID in a fragment.
    /// </summary>
    private const int MaxRouteDigits = 10;

    /// <summary>
    /// The address of the Companion section of the user guide, at its English heading.
    /// </summary>
    private const string CompanionGuide = "https://github.com/LarsLaskowski/Censio/blob/main/docs/USER_GUIDE.md#companion";

    /// <summary>
    /// The length of an identity in its 36-character form.
    /// </summary>
    private const int GuidLength = 36;

    /// <summary>
    /// The longest digit run a number of an address may have.
    /// </summary>
    private const int MaxDigits = 10;

    /// <summary>
    /// The start of the address of a profile's pages.
    /// </summary>
    private const string ProfilesPrefix = "profiles/";

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Tries to parse a profile identity.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="profileId">The identity</param>
    /// <returns><see langword="true"/> when the text is an identity</returns>
    public static bool TryParseProfile(string? text, out Guid profileId)
    {
        profileId = Guid.Empty;

        return text is { Length: GuidLength } && Guid.TryParseExact(text, "D", out profileId);
    }

    /// <summary>
    /// Tries to parse a session GUID.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="sessionGuid">The session GUID</param>
    /// <returns><see langword="true"/> when the text is a session GUID</returns>
    public static bool TryParseSession(string? text, out int sessionGuid)
    {
        sessionGuid = 0;

        return text is { Length: > 0 and <= MaxDigits + 1 }
               && IsDigits(text.StartsWith('-') ? text[1..] : text)
               && int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out sessionGuid);
    }

    /// <summary>
    /// Tries to parse a byte.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="value">The value</param>
    /// <returns><see langword="true"/> when the text is a byte</returns>
    public static bool TryParseByte(string? text, out byte value)
    {
        value = 0;

        return text is { Length: > 0 and <= MaxDigits }
               && IsDigits(text)
               && byte.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Gives the address of a profile's region overview.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The address</returns>
    public static string RegionsLink(Guid profileId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/regions");
    }

    /// <summary>
    /// Gives the address of the goods balance of a region.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="sessionGuid">A session GUID of the region</param>
    /// <returns>The address</returns>
    public static string BalanceLink(Guid profileId, int sessionGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/sessions/{sessionGuid}/balance");
    }

    /// <summary>
    /// Gives the address of the efficiency of a region.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="sessionGuid">A session GUID of the region</param>
    /// <returns>The address</returns>
    public static string EfficiencyLink(Guid profileId, int sessionGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/sessions/{sessionGuid}/efficiency");
    }

    /// <summary>
    /// Gives the address of the economics of a region.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="sessionGuid">A session GUID of the region</param>
    /// <returns>The address</returns>
    public static string EconomicsLink(Guid profileId, int sessionGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/sessions/{sessionGuid}/economics");
    }

    /// <summary>
    /// Gives the address of the workforce of a region.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="sessionGuid">A session GUID of the region</param>
    /// <returns>The address</returns>
    public static string WorkforceLink(Guid profileId, int sessionGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/sessions/{sessionGuid}/workforce");
    }

    /// <summary>
    /// Gives the address the Regions navigation entry leads to: the region overview of the profile the address shows, or the one of the newest profile.
    /// </summary>
    /// <param name="relativePath">The base-relative address, query and fragment included</param>
    /// <returns>The address</returns>
    public static string RegionsEntryLink(string? relativePath)
    {
        return TryParseProfileOfAddress(relativePath, out var profileId) ? RegionsLink(profileId) : "/regions";
    }

    /// <summary>
    /// Gives the address of a profile's trade routes.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The address</returns>
    public static string TradeRoutesLink(Guid profileId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/trade-routes");
    }

    /// <summary>
    /// Gives the address the trade-routes navigation entry leads to: the trade routes of the profile the address shows, or the ones of the newest profile.
    /// </summary>
    /// <param name="relativePath">The base-relative address, query and fragment included</param>
    /// <returns>The address</returns>
    public static string TradeRoutesEntryLink(string? relativePath)
    {
        return TryParseProfileOfAddress(relativePath, out var profileId) ? TradeRoutesLink(profileId) : "/trade-routes";
    }

    /// <summary>
    /// Gives the address of the goods search of a profile.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The address</returns>
    public static string GoodsLink(Guid profileId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/goods");
    }

    /// <summary>
    /// Gives the address of the result of a good in the goods search of a profile.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="productGuid">The product GUID of the good</param>
    /// <returns>The address</returns>
    public static string GoodsResultLink(Guid profileId, int productGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/goods/{productGuid}");
    }

    /// <summary>
    /// Gives the address the goods navigation entry leads to: the goods search of the profile the address shows, or the one of the newest profile.
    /// </summary>
    /// <param name="relativePath">The base-relative address, query and fragment included</param>
    /// <returns>The address</returns>
    public static string GoodsEntryLink(string? relativePath)
    {
        return TryParseProfileOfAddress(relativePath, out var profileId) ? GoodsLink(profileId) : "/goods";
    }

    /// <summary>
    /// Gives the address of the island list of the region that holds a session.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="sessionGuid">The session GUID</param>
    /// <returns>The address</returns>
    public static string RegionLink(Guid profileId, int sessionGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/sessions/{sessionGuid}");
    }

    /// <summary>
    /// Gives the address of an island's detail.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="island">The island</param>
    /// <returns>The address</returns>
    public static string IslandLink(Guid profileId, IslandKey island)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/islands/{island.SessionGuid}/{island.IslandId}/{island.AreaIndex}");
    }

    /// <summary>
    /// Tries to parse the product GUID of a good.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="productGuid">The product GUID</param>
    /// <returns><see langword="true"/> when the text is a product GUID</returns>
    public static bool TryParseGood(string? text, out int productGuid)
    {
        return TryParseSession(text, out productGuid);
    }

    /// <summary>
    /// Gives the address of a good's page on an island.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="island">The island</param>
    /// <param name="productGuid">The product GUID of the good</param>
    /// <returns>The address</returns>
    public static string GoodLink(Guid profileId, IslandKey island, int productGuid)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{IslandLink(profileId, island)}/goods/{productGuid}");
    }

    /// <summary>
    /// Gives the element ID of a trade route's row, which is also the fragment that addresses it.
    /// </summary>
    /// <param name="routeId">The route ID</param>
    /// <returns>The element ID</returns>
    public static string TradeRouteTarget(int routeId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{TradeRoutePrefix}{routeId}");
    }

    /// <summary>
    /// Gives the address of a route on the trade routes page of a profile.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="routeId">The route ID</param>
    /// <returns>The address</returns>
    public static string TradeRouteLink(Guid profileId, int routeId)
    {
        return string.Create(CultureInfo.InvariantCulture, $"/profiles/{profileId}/trade-routes#{TradeRouteTarget(routeId)}");
    }

    /// <summary>
    /// Gives the address of the trade routes section of an island's page.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="island">The island</param>
    /// <returns>The address</returns>
    public static string IslandRoutesLink(Guid profileId, IslandKey island)
    {
        return $"{IslandLink(profileId, island)}#{TradeRoutesSection}";
    }

    /// <summary>
    /// Tries to parse the route an address names in its fragment: the form of a route link and no other.
    /// </summary>
    /// <param name="address">The address</param>
    /// <param name="routeId">The route ID</param>
    /// <returns><see langword="true"/> when the fragment names a route</returns>
    public static bool TryParseTradeRoute(string? address, out int routeId)
    {
        routeId = 0;

        var fragment = Fragment(address);

        if (fragment.StartsWith(TradeRoutePrefix, StringComparison.Ordinal) == false)
        {
            return false;
        }

        var number = fragment[TradeRoutePrefix.Length..];
        var digits = number.StartsWith('-') ? number[1..] : number;

        return digits.Length <= MaxRouteDigits
               && IsDigits(digits)
               && int.TryParse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out routeId);
    }

    /// <summary>
    /// Tells whether an address names the trade routes section in its fragment.
    /// </summary>
    /// <param name="address">The address</param>
    /// <returns><see langword="true"/> when the fragment names the section</returns>
    public static bool IsTradeRoutesSection(string? address)
    {
        return string.Equals(Fragment(address), TradeRoutesSection, StringComparison.Ordinal);
    }

    /// <summary>
    /// Gives the address of the Companion section of the user guide in a language.
    /// </summary>
    /// <param name="language">The language</param>
    /// <returns>The address</returns>
    public static string UserGuideCompanionLink(UiLanguage language)
    {
        // The German part comes second in the file, so GitHub numbers its heading
        return language == UiLanguage.German
                   ? CompanionGuide + "-1"
                   : CompanionGuide;
    }

    /// <summary>
    /// Gives the fragment of an address.
    /// </summary>
    /// <param name="address">The address</param>
    /// <returns>The text after the first <c>#</c>, or an empty text</returns>
    private static string Fragment(string? address)
    {
        var start = address?.IndexOf('#', StringComparison.Ordinal) ?? -1;

        return start < 0 ? string.Empty : address![(start + 1)..];
    }

    /// <summary>
    /// Tells whether a text is one or more ASCII digits.
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns><see langword="true"/> when the text is not empty and holds only the digits 0 to 9</returns>
    private static bool IsDigits(string text)
    {
        return text.Length > 0 && text.All(character => character is >= '0' and <= '9');
    }

    /// <summary>
    /// Finds the profile an address shows.
    /// </summary>
    /// <param name="relativePath">The base-relative address, query and fragment included</param>
    /// <param name="profileId">The identity of the profile</param>
    /// <returns><see langword="true"/> when the address starts with the pages of a profile</returns>
    private static bool TryParseProfileOfAddress(string? relativePath, out Guid profileId)
    {
        var path = relativePath ?? string.Empty;
        var end = path.IndexOfAny(['?', '#']);

        if (end >= 0)
        {
            path = path[..end];
        }

        profileId = Guid.Empty;

        if (path.StartsWith(ProfilesPrefix, StringComparison.Ordinal) == false)
        {
            return false;
        }

        var rest = path[ProfilesPrefix.Length..];
        var slash = rest.IndexOf('/', StringComparison.Ordinal);

        return TryParseProfile(slash < 0 ? rest : rest[..slash], out profileId);
    }

    #endregion // Methods
}