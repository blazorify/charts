using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// The vertical value axis: the range the series are drawn in, and the labels beside the plot.
/// </summary>
/// <remarks>
/// Without a <see cref="YAxis"/> the chart still scales to its data, but shows no labels.
/// </remarks>
public sealed class YAxis : ComponentBase, IDisposable {
	[CascadingParameter]
	private ChartParts? Parts { get; set; }

	/// <summary>
	/// The lowest value shown, instead of one worked out from the data.
	/// </summary>
	[Parameter]
	public Double? Min { get; set; }

	/// <summary>
	/// The highest value shown, instead of one worked out from the data.
	/// </summary>
	[Parameter]
	public Double? Max { get; set; }

	/// <summary>
	/// A .NET numeric format string for the labels and tooltips, such as <c>C0</c> or <c>P0</c>, applied in the
	/// current culture.
	/// </summary>
	[Parameter]
	public String? Format { get; set; }

	/// <summary>
	/// A title shown beside the labels.
	/// </summary>
	[Parameter]
	public String? Title { get; set; }

	/// <summary>
	/// How values are spread along the axis.
	/// </summary>
	[Parameter]
	public Scale Scale { get; set; } = Scale.Linear;

	/// <summary>
	/// Whether the range extends to round values, <see cref="Min"/> and <see cref="Max"/> included, so the top
	/// and bottom carry a label. On by default.
	/// </summary>
	[Parameter]
	public Boolean Nice { get; set; } = true;

	/// <summary>
	/// About how many ticks the axis shows. The ticks fall on round values, so the count is a guide.
	/// </summary>
	[Parameter]
	public Int32? TickCount { get; set; }

	/// <inheritdoc />
	public void Dispose() {
		if (this.Parts is not null && this.Parts.YAxis == this) {
			this.Parts.YAxis = null;
			this.Parts.Removed();
		}
	}

	/// <inheritdoc />
	protected override void OnInitialized() {
		ChartParts.Require(this.Parts, nameof(YAxis)).YAxis = this;
	}
}
