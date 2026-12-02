using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// Grid lines across the plot at the axis ticks.
/// </summary>
public sealed class Grid : ComponentBase, IDisposable {
	[CascadingParameter]
	private ChartParts? Parts { get; set; }

	/// <summary>
	/// Lines across the plot. By default they are on in a vertical chart, at the value ticks, and off in a
	/// horizontal one, where they would mark the categories.
	/// </summary>
	[Parameter]
	public Boolean Horizontal { get; set; } = true;

	/// <summary>
	/// Lines up the plot. By default they are off in a vertical chart, where they would mark the categories, and on
	/// in a horizontal one, at the value ticks.
	/// </summary>
	[Parameter]
	public Boolean Vertical { get; set; }

	// Whether each was set, so a default can follow the chart's orientation.
	internal Boolean? HorizontalLines { get; private set; }

	internal Boolean? VerticalLines { get; private set; }

	/// <inheritdoc />
	public void Dispose() {
		if (this.Parts is not null && this.Parts.Grid == this) {
			this.Parts.Grid = null;
			this.Parts.Removed();
		}
	}

	/// <inheritdoc />
	public override Task SetParametersAsync(ParameterView parameters) {
		this.HorizontalLines = parameters.TryGetValue<Boolean>(nameof(this.Horizontal), out var horizontal) ? horizontal : null;
		this.VerticalLines = parameters.TryGetValue<Boolean>(nameof(this.Vertical), out var vertical) ? vertical : null;

		return base.SetParametersAsync(parameters);
	}

	/// <inheritdoc />
	protected override void OnInitialized() {
		ChartParts.Require(this.Parts, nameof(Grid)).Grid = this;
	}
}
