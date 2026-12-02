using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A filled area from the baseline, or from the series below it in the same stack, up to one value per item.
/// </summary>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null value leaves a gap in the area.</typeparam>
public sealed class AreaSeries<TItem, TValue> : SeriesBase<TItem> {
	/// <summary>
	/// Reads an item's value.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	/// <summary>
	/// How the top edge travels between points.
	/// </summary>
	[Parameter]
	public Curve Curve { get; set; } = Curve.Linear;

	/// <summary>
	/// Whether a dot marks each point on the top edge.
	/// </summary>
	[Parameter]
	public Boolean Markers { get; set; }

	/// <summary>
	/// Whether the area joins across missing values instead of breaking.
	/// </summary>
	[Parameter]
	public Boolean SpanGaps { get; set; }

	/// <summary>
	/// A name shared by the areas stacked on top of each other, in the order they are declared.
	/// </summary>
	[Parameter]
	public String? Stack { get; set; }

	/// <summary>
	/// Whether the stack adds values up or shows each as a share of the total. Set it on any area in the stack.
	/// </summary>
	[Parameter]
	public StackMode StackMode { get; set; } = StackMode.Normal;

	internal override SeriesKind Kind {
		get {
			return SeriesKind.Area;
		}
	}

	internal override Curve LineCurve {
		get {
			return this.Curve;
		}
	}

	internal override Boolean ShowMarkers {
		get {
			return this.Markers;
		}
	}

	internal override Boolean JoinGaps {
		get {
			return this.SpanGaps;
		}
	}

	internal override String? StackName {
		get {
			return this.Stack;
		}
	}

	internal override StackMode Stacking {
		get {
			return this.StackMode;
		}
	}

	internal override Double Read(TItem item) {
		return Values.ToDouble(this.Value(item));
	}
}
