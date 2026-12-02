using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// The name and colour of every series, in the order they are declared.
/// </summary>
public sealed class Legend : ComponentBase, IDisposable {
	[CascadingParameter]
	private ChartParts? Parts { get; set; }

	/// <summary>
	/// Where the legend sits.
	/// </summary>
	[Parameter]
	public LegendPosition Position { get; set; } = LegendPosition.Bottom;

	/// <inheritdoc />
	public void Dispose() {
		if (this.Parts is not null && this.Parts.Legend == this) {
			this.Parts.Legend = null;
			this.Parts.Removed();
		}
	}

	/// <inheritdoc />
	protected override void OnInitialized() {
		ChartParts.Require(this.Parts, nameof(Legend)).Legend = this;
	}
}
