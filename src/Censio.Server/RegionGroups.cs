namespace Censio.Server;

/// <summary>
/// The region groups of the navigation: the regions of the shown profile and which of their groups are open.
/// </summary>
public sealed class RegionGroups
{
    #region Properties

#pragma warning disable S2325, CA1065, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Gets the profile whose regions are held, <see cref="Guid.Empty" /> for none.
    /// </summary>
    public Guid ProfileId => throw new NotImplementedException();
#pragma warning restore S2325, CA1065, RH2003

#pragma warning disable S2325, CA1065, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Gets the regions to list.
    /// </summary>
    public IReadOnlyList<NavigationRegion> Regions => throw new NotImplementedException();
#pragma warning restore S2325, CA1065, RH2003

    #endregion // Properties

    #region Events

#pragma warning disable CS0067, S3264 // Skeleton: removed with the implementation
    /// <summary>
    /// Raised after each change of the groups.
    /// </summary>
    public event EventHandler? Changed;
#pragma warning restore CS0067, S3264

    #endregion // Events

    #region Methods

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Takes the opening of a page: the group of the address's session is opened.
    /// </summary>
    /// <param name="profileId">The profile of the address</param>
    /// <param name="sessionGuid">The session of the address, or <see langword="null" /> for none</param>
    /// <param name="page">The region page of the address, or <see langword="null" /> for the island list</param>
    public void Open(Guid profileId, int? sessionGuid, RegionPage? page)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Takes the regions of a read view.
    /// </summary>
    /// <param name="view">The view</param>
    public void Show(ProfileView view)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Lists no region for a profile.
    /// </summary>
    /// <param name="profileId">The profile</param>
    public void Clear(Guid profileId)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Takes a failed read of a profile.
    /// </summary>
    /// <param name="profileId">The profile</param>
    public void Fail(Guid profileId)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Opens a closed group and closes an open one.
    /// </summary>
    /// <param name="region">The region of the group</param>
    public void Toggle(NavigationRegion region)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Checks that the group of a region is open.
    /// </summary>
    /// <param name="region">The region of the group</param>
    /// <returns><see langword="true" /> when the group is open</returns>
    public bool IsOpen(NavigationRegion region)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Checks that an entry of a region's group is the one of the shown page.
    /// </summary>
    /// <param name="region">The region of the group</param>
    /// <param name="page">The region page of the entry, or <see langword="null" /> for the island list</param>
    /// <returns><see langword="true" /> when the entry is marked</returns>
    public bool IsMarked(NavigationRegion region, RegionPage? page)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}