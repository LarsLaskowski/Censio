namespace Censio.Server.Data;

/// <summary>
/// The packed form of a goods column of the <c>TradeRouteStations</c> table.
/// </summary>
internal static class TradeRouteGoodsColumn
{
    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable RH2003
    /// <summary>
    /// Packs product GUIDs into the bytes of a column.
    /// </summary>
    /// <param name="goods">The product GUIDs</param>
    /// <returns>The bytes</returns>
    public static byte[] Pack(IReadOnlyList<int> goods)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Unpacks the bytes of a column into product GUIDs.
    /// </summary>
    /// <param name="column">The bytes, or <c>null</c> when the column is empty</param>
    /// <returns>The product GUIDs</returns>
    public static IReadOnlyList<int> Unpack(byte[]? column)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}