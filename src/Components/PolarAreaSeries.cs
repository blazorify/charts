using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A slice per item, each of the same angle clockwise from twelve o'clock, whose radius shows its value on the
/// <see cref="YAxis"/> scale.
/// </summary>
/// <remarks>
/// A polar area fills its chart alone, as a pie does: the legend lists the slices, which take <c>--bc-series-1</c>,
/// <c>--bc-series-2</c> … in order, so <see cref="SeriesBase{TItem}.Color"/> does not apply. A value above the
/// axis's maximum reaches the outer ring.
/// </remarks>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null value, or one at or below the axis's minimum, draws no slice but keeps its angle.</typeparam>
public sealed class PolarAreaSeries<TItem, TValue> : SeriesBase<TItem>, IPieSeries<TItem> {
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

	internal override SeriesKind Kind {
		get {
			return SeriesKind.PolarArea;
		}
	}

	Double IPieSeries<TItem>.Hole {
		get {
			return 0;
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
