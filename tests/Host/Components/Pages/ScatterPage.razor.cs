using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// Scattered points, two of them at the same X.
/// </summary>
public partial class ScatterPage {
	private IReadOnlyList<Point> Points { get; } = [new(25, 75), new(25, 25), new(75, 50)];
}
