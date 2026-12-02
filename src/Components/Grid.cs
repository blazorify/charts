using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// Grid lines across the plot at the axis ticks.
/// </summary>
public sealed class Grid : ComponentBase, IDisposable {
	[CascadingParameter]
	private ChartParts? Parts { get; set; }

	/// <summary>
	/// Lines across at each value tick. On by default.
	/// </summary>
	[Parameter]
	public Boolean Horizontal { get; set; } = true;

	/// <summary>
	/// Lines up at each X tick.
	/// </summary>
	[Parameter]
	public Boolean Vertical { get; set; }

	/// <inheritdoc />
	public void Dispose() {
		if (this.Parts is not null && this.Parts.Grid == this) {
			this.Parts.Grid = null;
			this.Parts.Removed();
		}
	}

	/// <inheritdoc />
	protected override void OnInitialized() {
		ChartParts.Require(this.Parts, nameof(Grid)).Grid = this;
	}
}
