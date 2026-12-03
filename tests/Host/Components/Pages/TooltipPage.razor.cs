using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// Templated tooltips on bars and on pie slices, rendered statically so they must show without a script.
/// </summary>
public partial class TooltipPage {
	private IReadOnlyList<Sale> Sales { get; } = [new("Jan", 40, 0), new("Feb", 80, 0), new("Mar", 60, 0)];

	private IReadOnlyList<Share> Shares { get; } = [new("Desktop", 50), new("Mobile", 30), new("Tablet", 20)];
}
