using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// The vertical value axis: the range the series are drawn in, and the labels beside the plot.
/// </summary>
/// <remarks>
/// Without a <see cref="YAxis"/> the chart still scales to its data, but shows no labels. A chart holds one axis
/// per <see cref="Side"/>: a second one on the right scales only the series that name it.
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

	/// <summary>
	/// The side of the plot the axis stands on. Series are scaled by the left axis unless they set
	/// <see cref="SeriesBase{TItem}.Axis"/> to <see cref="AxisSide.Right"/>. A horizontal chart takes no right axis.
	/// </summary>
	[Parameter]
	public AxisSide Side { get; set; }

	/// <inheritdoc />
	public void Dispose() {
		if (this.Parts is null) {
			return;
		}

		if (this.Parts.YAxis == this) {
			this.Parts.YAxis = null;
			this.Parts.Removed();
		} else if (this.Parts.RightYAxis == this) {
			this.Parts.RightYAxis = null;
			this.Parts.Removed();
		}
	}

	/// <inheritdoc />
	protected override void OnInitialized() {
		var parts = ChartParts.Require(this.Parts, nameof(YAxis));

		if ((this.Side == AxisSide.Right ? parts.RightYAxis : parts.YAxis) is not null) {
			throw new InvalidOperationException("A Chart holds one YAxis per side.");
		}

		if (this.Side == AxisSide.Right) {
			parts.RightYAxis = this;
		} else {
			parts.YAxis = this;
		}
	}
}
