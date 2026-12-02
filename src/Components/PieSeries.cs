using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A slice per item, sized by its share of the total, clockwise from twelve o'clock. An <see cref="InnerRadius"/>
/// makes it a doughnut.
/// </summary>
/// <remarks>
/// A pie fills its chart alone: axes and grid are not drawn, and the legend lists the slices. Slices take
/// <c>--bc-series-1</c>, <c>--bc-series-2</c> … in order, so <see cref="SeriesBase{TItem}.Color"/> does not apply.
/// </remarks>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null, zero or negative value takes no slice.</typeparam>
public sealed class PieSeries<TItem, TValue> : SeriesBase<TItem>, IPieSeries<TItem> {
	/// <summary>
	/// Reads an item's value.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	/// <summary>
	/// Reads an item's name, shown in the legend and the slice's tooltip. Without it slices are numbered.
	/// </summary>
	[Parameter]
	public Func<TItem, Object?>? Label { get; set; }

	/// <summary>
	/// The hole in the middle as a fraction of the radius, from 0 (a pie) to below 1 (a thin ring).
	/// </summary>
	[Parameter]
	public Double InnerRadius { get; set; }

	internal override SeriesKind Kind {
		get {
			return SeriesKind.Pie;
		}
	}

	Double IPieSeries<TItem>.Hole {
		get {
			return Math.Clamp(this.InnerRadius, 0, 0.95);
		}
	}

	IReadOnlyList<String>? IPieSeries<TItem>.LastSlices { get; set; }

	IReadOnlyList<String>? IPieSeries<TItem>.SlicesFrom { get; set; }

	String? IPieSeries<TItem>.ReadLabel(TItem item) {
		return this.Label is null ? null : Values.Format(this.Label(item), null);
	}

	internal override Double Read(TItem item) {
		return Values.ToDouble(this.Value(item));
	}
}
