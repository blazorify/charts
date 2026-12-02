using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// Bars running sideways, categories down the left, rendered statically.
/// </summary>
public partial class HorizontalPage {
	private IReadOnlyList<Sale> Sales { get; } = [new("Jan", 20, 4), new("Feb", 50, 6), new("Mar", 30, 8), new("Apr", 80, 5)];
}
