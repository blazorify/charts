using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// A chart on a Blazor Server circuit whose data changes on a button press, to prove updates animate.
/// </summary>
public partial class InteractivePage {
	private IReadOnlyList<Sale> sales = [new("Jan", 10, 10), new("Feb", 20, 20), new("Mar", 10, 10), new("Apr", 20, 20)];

	private void Next() {
		this.sales = [new("Jan", 80, 90), new("Feb", 90, 80), new("Mar", 80, 90), new("Apr", 90, 80)];
	}
}
