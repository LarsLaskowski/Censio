using System.Globalization;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the state of the region groups of the navigation, <see cref="RegionGroups" />.
/// </summary>
[TestClass]
public sealed class RegionGroupsTests
{
    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    private static readonly Guid _profile = new("11111111-1111-4111-8111-111111111111");

    /// <summary>
    /// Another profile.
    /// </summary>
    private static readonly Guid _otherProfile = new("22222222-2222-4222-8222-222222222222");

    #endregion // Fields

    #region Methods

    /// <summary>
    /// Opening pages of one profile opens the group of each and closes none; opening a page of another profile drops the
    /// regions and the open groups.
    /// </summary>
    /// <param name="script">The steps, see <see cref="Run" /></param>
    /// <param name="expected">The open groups after the steps</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow("O- S:3245+6627,700 O6627", "3245+6627")]
    [DataRow("O- S:3245+6627,700 O6627 O700", "700,3245+6627")]
    [DataRow("O- S:3245+6627,700 O700 O-", "700")]
    [DataRow("O- S:3245+6627,700 O700 X S:3245+6627,700", "")]
    public void RegionGroupsOpenKeepsOpenGroupsOfSameProfile(string script, string expected)
    {
        // Arrange
        var groups = new RegionGroups();

        // Act
        Run(groups, script);

        // Assert
        Assert.AreEqual(expected, OpenGroups(groups), "A move within the profile should keep the open groups, another profile none");
    }

    /// <summary>
    /// After a catalog that regroups the regions, exactly the groups holding a session of an open group are open.
    /// </summary>
    /// <param name="script">The steps, see <see cref="Run" /></param>
    /// <param name="expected">The open groups after the steps</param>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow("O3245 S:3245+6627,700 S:3245,6627,700", "3245,6627", DisplayName = "Split of a group opened before its regions are known")]
    [DataRow("O- S:3245+6627,700 O3245 S:3245,6627,700", "3245,6627", DisplayName = "Split of a group opened after its regions are known")]
    [DataRow("O- S:3245+6627,700 T3245 S:3245,6627,700", "3245,6627", DisplayName = "Split of a group opened by its button")]
    [DataRow("O3245 S:3245,700 S:3245+6627,700 S:3245,6627,700", "3245,6627", DisplayName = "Split after a session joined the open group")]
    [DataRow("O- S:3245,6627,700 T3245 S:3245+6627,700 S:3245,6627,700", "3245,6627", DisplayName = "An open and a closed group merged, then split")]
    [DataRow("O- S:3245+6627,700 T3245 T3245 S:3245,6627,700", "", DisplayName = "A closed group split stays closed")]
    public void RegionGroupsShowAfterRegroupingOpensGroupsHoldingOpenSession(string script, string expected)
    {
        // Arrange
        var groups = new RegionGroups();

        // Act
        Run(groups, script);

        // Assert
        Assert.AreEqual(expected, OpenGroups(groups), "Exactly the groups holding a session of an open group should be open");
    }

    /// <summary>
    /// An unknown session of an earlier address is forgotten once regions are shown, so a region that holds it later is
    /// closed.
    /// </summary>
    [TestMethod]
    [TestCategory("AC8")]
    public void RegionGroupsShowForgetsUnknownSessions()
    {
        // Arrange
        var groups = new RegionGroups();

        Run(groups, "O9001 O9002 S:3245");

        // Act
        Run(groups, "S:3245,9001");

        // Assert
        Assert.HasCount(2, groups.Regions, "Both regions should be listed");
        Assert.AreEqual(string.Empty, OpenGroups(groups), "The group of the earlier unknown session should be closed");
    }

    /// <summary>
    /// A failed read of another profile drops the regions of the held one and tells so.
    /// </summary>
    [TestMethod]
    [TestCategory("AC10")]
    public void RegionGroupsFailOfAnotherProfileDropsRegions()
    {
        // Arrange
        var groups = new RegionGroups();
        var changes = 0;

        Run(groups, "O- S:3245,700");
        groups.Changed += (_, _) => changes++;

        // Act
        groups.Fail(_otherProfile);

        // Assert
        Assert.IsEmpty(groups.Regions, "No region of the earlier profile should be listed");
        Assert.AreEqual(1, changes, "The change should be told once");
    }

    /// <summary>
    /// A view without a tick lists no region, as the overview does, and leaves the open groups.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionGroupsShowWithoutTickListsNoRegion()
    {
        // Arrange
        var groups = new RegionGroups();

        Run(groups, "O3245 S:3245,700");

        // Act
        groups.Show(View("3245,700", null));

        var listed = groups.Regions.Count;

        Run(groups, "S:3245,700");

        // Assert
        Assert.AreEqual(0, listed, "A view without a tick should list no region");
        Assert.AreEqual("3245", OpenGroups(groups), "The open group should stay open");
    }

    /// <summary>
    /// Applies steps to the groups, separated by blanks: <c>O</c> opens a page of the profile with a session or <c>-</c>
    /// for none, <c>X</c> opens a page of another profile, <c>T</c> toggles the group holding a session and <c>S:</c> shows
    /// regions, separated by commas, each of its sessions joined by <c>+</c>.
    /// </summary>
    /// <param name="groups">The groups</param>
    /// <param name="script">The steps</param>
    private static void Run(RegionGroups groups, string script)
    {
        foreach (var step in script.Split(' '))
        {
            Apply(groups, step[0], step[1..]);
        }
    }

    /// <summary>
    /// Applies one step.
    /// </summary>
    /// <param name="groups">The groups</param>
    /// <param name="kind">The kind of the step</param>
    /// <param name="argument">The argument of the step</param>
    private static void Apply(RegionGroups groups, char kind, string argument)
    {
        switch (kind)
        {
            case 'O':
                {
                    groups.Open(_profile, argument == "-" ? null : Number(argument), null);
                }
                break;

            case 'X':
                {
                    groups.Open(_otherProfile, null, null);
                }
                break;

            case 'T':
                {
                    groups.Toggle(groups.Regions.Single(region => region.SessionGuids.Contains(Number(argument))));
                }
                break;

            default:
                {
                    groups.Show(View(argument[1..], DateTimeOffset.UnixEpoch));
                }
                break;
        }
    }

    /// <summary>
    /// Gives a view of the profile with regions.
    /// </summary>
    /// <param name="regions">The regions, separated by commas, each of its sessions joined by <c>+</c></param>
    /// <param name="asOf">The time of the latest tick, or <see langword="null" /> for none</param>
    /// <returns>The view</returns>
    private static ProfileView View(string regions, DateTimeOffset? asOf)
    {
        return new ProfileView
               {
                   ProfileId = _profile,
                   ProfileName = null,
                   AsOf = asOf,
                   Regions = [.. regions.Split(',').Select(Region)],
                   Island = null,
                   Rows = [],
                   RowCount = 0
               };
    }

    /// <summary>
    /// Gives a region of sessions, named after its first.
    /// </summary>
    /// <param name="sessions">The sessions joined by <c>+</c></param>
    /// <returns>The region</returns>
    private static RegionView Region(string sessions)
    {
        var guids = sessions.Split('+').Select(Number).ToList();

        return new RegionView
               {
                   RegionGuid = guids[0],
                   IsSession = false,
                   SessionGuids = guids,
                   Name = new ShownName
                          {
                              English = sessions,
                              German = sessions
                          },
                   Islands = [],
                   Figures = null
               };
    }

    /// <summary>
    /// Describes the open groups by their sessions, ordered by the first.
    /// </summary>
    /// <param name="groups">The groups</param>
    /// <returns>The description</returns>
    private static string OpenGroups(RegionGroups groups)
    {
        return string.Join(',', groups.Regions.Where(groups.IsOpen).OrderBy(region => region.SessionGuids[0]).Select(region => string.Join('+', region.SessionGuids)));
    }

    /// <summary>
    /// Parses a number.
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns>The number</returns>
    private static int Number(string text)
    {
        return int.Parse(text, CultureInfo.InvariantCulture);
    }

    #endregion // Methods
}