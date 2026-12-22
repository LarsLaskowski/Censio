namespace Censio.Server.Data.Tests;

/// <summary>
/// Tests for <see cref="TradeRouteGoodsColumn" />.
/// </summary>
[TestClass]
public class TradeRouteGoodsColumnTests
{
    #region Methods

    /// <summary>
    /// Product GUIDs are packed as little-endian 32-bit numbers in their order, negative ones included.
    /// </summary>
    [TestMethod]
    [TestCategory("AC11")]
    public void TradeRouteGoodsColumnPackWritesLittleEndianNumbers()
    {
        // Arrange
        int[] goods = [1, -2, int.MaxValue];
        byte[] expected = [1, 0, 0, 0, 0xFE, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F];

        // Act
        var column = TradeRouteGoodsColumn.Pack(goods);

        // Assert
        Assert.AreSequenceEqual(expected, column, "Each product should take four little-endian bytes");
    }

    /// <summary>
    /// A packed column reads back as the products in their order.
    /// </summary>
    [TestMethod]
    [TestCategory("AC11")]
    public void TradeRouteGoodsColumnUnpackReadsPackedProducts()
    {
        // Arrange
        int[] goods = [int.MinValue, 0, 1010200, 1010200];
        var column = TradeRouteGoodsColumn.Pack(goods);

        // Act
        var result = TradeRouteGoodsColumn.Unpack(column);

        // Assert
        Assert.AreSequenceEqual(goods, result, "The products should read back in order");
    }

    /// <summary>
    /// A column of a row without stored goods reads as no goods.
    /// </summary>
    [TestMethod]
    [TestCategory("AC11")]
    public void TradeRouteGoodsColumnUnpackNullReadsNoGoods()
    {
        // Act
        var result = TradeRouteGoodsColumn.Unpack(null);

        // Assert
        Assert.IsEmpty(result, "A missing column should read as no goods");
    }

    /// <summary>
    /// Bytes after the last complete number are ignored.
    /// </summary>
    [TestMethod]
    [TestCategory("AC11")]
    public void TradeRouteGoodsColumnUnpackIgnoresIncompleteNumber()
    {
        // Arrange
        byte[] column = [7, 0, 0, 0, 9, 9, 9];
        int[] expected = [7];

        // Act
        var result = TradeRouteGoodsColumn.Unpack(column);

        // Assert
        Assert.AreSequenceEqual(expected, result, "Only the complete number should be read");
    }

    #endregion // Methods
}