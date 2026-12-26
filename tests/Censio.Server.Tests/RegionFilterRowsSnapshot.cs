namespace Censio.Server.Tests;

/// <summary>
/// What the efficiency and the economics view have in common, so their filter tests share scenarios and assertions.
/// </summary>
/// <param name="Rows">The shown rows as island key and product GUID</param>
/// <param name="RowCount">The number of matching rows</param>
/// <param name="Filter">The filter of the view</param>
/// <param name="Islands">The lines of the table of islands, each starting with the island ID</param>
/// <param name="Figures">The figures of the region</param>
internal sealed record RegionFilterRowsSnapshot(IReadOnlyList<string> Rows, int RowCount, RegionFilterView Filter, IReadOnlyList<string> Islands, string Figures);