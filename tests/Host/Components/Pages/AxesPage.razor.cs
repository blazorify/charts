using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// Bars on the left axis and a line on the right, each on its own scale.
/// </summary>
public partial class AxesPage {
	private IReadOnlyList<Sale> Sales { get; } = [new("Jan", 20, 4), new("Feb", 50, 6), new("Mar", 30, 8), new("Apr", 80, 5)];
}
