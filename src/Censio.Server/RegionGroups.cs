namespace Censio.Server;

/// <summary>
/// The region groups of the navigation: the regions of the shown profile and which of their groups are open.
/// </summary>
public sealed class RegionGroups
{
    #region Fields

    /// <summary>
    /// The sessions of the open groups; a group is open when it holds one of them.
    /// </summary>
    private readonly HashSet<int> _openSessions = [];

    /// <summary>
    /// The session of the address last opened, or <see langword="null" /> for none.
    /// </summary>
    private int? _sessionGuid;

    /// <summary>
    /// The region page of the address last opened, or <see langword="null" /> for the island list.
    /// </summary>
    private RegionPage? _page;

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets the profile whose regions are held, <see cref="Guid.Empty" /> for none.
    /// </summary>
    public Guid ProfileId { get; private set; }

    /// <summary>
    /// Gets the regions to list.
    /// </summary>
    public IReadOnlyList<NavigationRegion> Regions { get; private set; } = [];

    #endregion // Properties

    #region Events

    /// <summary>
    /// Raised after each change of the groups.
    /// </summary>
    public event EventHandler? Changed;

    #endregion // Events

    #region Methods

    /// <summary>
    /// Takes the opening of a page: the group of the address's session is opened.
    /// </summary>
    /// <param name="profileId">The profile of the address</param>
    /// <param name="sessionGuid">The session of the address, or <see langword="null" /> for none</param>
    /// <param name="page">The region page of the address, or <see langword="null" /> for the island list</param>
    public void Open(Guid profileId, int? sessionGuid, RegionPage? page)
    {
        SwitchProfile(profileId);

        _sessionGuid = sessionGuid;
        _page = page;

        if (sessionGuid is { } session)
        {
            _openSessions.Add(session);
        }

        CompleteOpenGroups();
        DropLeftovers();
        OnChanged();
    }

    /// <summary>
    /// Takes the regions of a read view.
    /// </summary>
    /// <param name="view">The view</param>
    public void Show(ProfileView view)
    {
        SwitchProfile(view.ProfileId);

        Regions = view.AsOf is null
                      ? []
                      : [
                            .. view.Regions.Select(region => new NavigationRegion
                                                             {
                                                                 RegionGuid = region.RegionGuid,
                                                                 SessionGuids = [.. region.SessionGuids],
                                                                 Name = region.Name
                                                             })
                        ];

        CompleteOpenGroups();

        if (view.AsOf is not null)
        {
            DropLeftovers();
        }

        OnChanged();
    }

    /// <summary>
    /// Lists no region for a profile.
    /// </summary>
    /// <param name="profileId">The profile</param>
    public void Clear(Guid profileId)
    {
        SwitchProfile(profileId);

        Regions = [];

        OnChanged();
    }

    /// <summary>
    /// Takes a failed read of a profile.
    /// </summary>
    /// <param name="profileId">The profile</param>
    public void Fail(Guid profileId)
    {
        if (SwitchProfile(profileId))
        {
            OnChanged();
        }
    }

    /// <summary>
    /// Opens a closed group and closes an open one.
    /// </summary>
    /// <param name="region">The region of the group</param>
    public void Toggle(NavigationRegion region)
    {
        if (IsOpen(region))
        {
            _openSessions.ExceptWith(region.SessionGuids);
        }
        else
        {
            _openSessions.UnionWith(region.SessionGuids);
        }

        OnChanged();
    }

    /// <summary>
    /// Checks that the group of a region is open.
    /// </summary>
    /// <param name="region">The region of the group</param>
    /// <returns><see langword="true" /> when the group is open</returns>
    public bool IsOpen(NavigationRegion region)
    {
        return region.SessionGuids.Any(_openSessions.Contains);
    }

    /// <summary>
    /// Checks that an entry of a region's group is the one of the shown page.
    /// </summary>
    /// <param name="region">The region of the group</param>
    /// <param name="page">The region page of the entry, or <see langword="null" /> for the island list</param>
    /// <returns><see langword="true" /> when the entry is marked</returns>
    public bool IsMarked(NavigationRegion region, RegionPage? page)
    {
        return _sessionGuid is { } session && _page == page && region.SessionGuids.Contains(session);
    }

    /// <summary>
    /// Drops everything held of another profile.
    /// </summary>
    /// <param name="profileId">The profile</param>
    /// <returns><see langword="true" /> when the held profile was another one</returns>
    private bool SwitchProfile(Guid profileId)
    {
        if (ProfileId == profileId)
        {
            return false;
        }

        ProfileId = profileId;
        Regions = [];
        _openSessions.Clear();
        _sessionGuid = null;
        _page = null;

        return true;
    }

    /// <summary>
    /// Adds every session of each open group, so that whatever a catalog splits off an open group is open.
    /// </summary>
    private void CompleteOpenGroups()
    {
        foreach (var region in Regions.Where(IsOpen))
        {
            _openSessions.UnionWith(region.SessionGuids);
        }
    }

    /// <summary>
    /// Keeps only the sessions of the held regions and the one of the address, so that the set stays bounded.
    /// </summary>
    private void DropLeftovers()
    {
        var held = Regions.SelectMany(region => region.SessionGuids).ToHashSet();

        _openSessions.RemoveWhere(session => held.Contains(session) == false && session != _sessionGuid);
    }

    /// <summary>
    /// Raises <see cref="Changed" />.
    /// </summary>
    private void OnChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    #endregion // Methods
}