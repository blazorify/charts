using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// Four sources as equal slices whose radius shows their visits, in a plot far wider than tall.
/// </summary>
public partial class PolarPage {
	private IReadOnlyList<Share> Sources { get; } = [new("Search", 10), new("Social", 5), new("Email", 8), new("Direct", 3)];
}
