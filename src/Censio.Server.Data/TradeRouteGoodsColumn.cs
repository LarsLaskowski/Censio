using System.Buffers.Binary;

namespace Censio.Server.Data;

/// <summary>
/// The packed form of a goods column of the <c>TradeRouteStations</c> table.
/// </summary>
internal static class TradeRouteGoodsColumn
{
    #region Methods

    /// <summary>
    /// Packs product GUIDs into the bytes of a column.
    /// </summary>
    /// <param name="goods">The product GUIDs</param>
    /// <returns>The bytes</returns>
    public static byte[] Pack(IReadOnlyList<int> goods)
    {
        var column = new byte[goods.Count * sizeof(int)];

        for (var index = 0; index < goods.Count; index++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(column.AsSpan(index * sizeof(int)), goods[index]);
        }

        return column;
    }

    /// <summary>
    /// Unpacks the bytes of a column into product GUIDs.
    /// </summary>
    /// <param name="column">The bytes, or <c>null</c> when the column is empty</param>
    /// <returns>The product GUIDs; bytes after the last complete number are ignored</returns>
    public static IReadOnlyList<int> Unpack(byte[]? column)
    {
        if (column is null)
        {
            return [];
        }

        var goods = new int[column.Length / sizeof(int)];

        for (var index = 0; index < goods.Length; index++)
        {
            goods[index] = BinaryPrimitives.ReadInt32LittleEndian(column.AsSpan(index * sizeof(int)));
        }

        return goods;
    }

    #endregion // Methods
}