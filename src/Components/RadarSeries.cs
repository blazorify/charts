using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A closed outline with one point per item, each on its own spoke, at a distance from the centre set by the
/// <see cref="YAxis"/>. The <see cref="XAxis{TItem, TValue}"/> names the spokes.
/// </summary>
/// <remarks>
/// A radar series makes the chart round, and the chart then holds radar series only. A value above the axis's
/// maximum sits on the outer ring and one below its minimum at the centre.
/// </remarks>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null value skips its spoke, and the outline joins its neighbours.</typeparam>
public sealed class RadarSeries<TItem, TValue> : SeriesBase<TItem> {
	/// <summary>
	/// Reads an item's value.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	internal override SeriesKind Kind {
		get {
			return SeriesKind.Radar;
		}
	}

	internal override Double Read(TItem item) {
		return Values.ToDouble(this.Value(item));
	}
}
