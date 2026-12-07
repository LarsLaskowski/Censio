namespace Censio.Server;

/// <summary>
/// The goods search a page asks the view to carry.
/// </summary>
/// <param name="ProductGuid">The product GUID of the good whose result the view carries, or <see langword="null"/> for the list only</param>
public sealed record GoodsRequest(int? ProductGuid);