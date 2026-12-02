using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A bubble per item where its X value, read by the <see cref="XAxis{TItem, TValue}"/>, meets its Y value, with an
/// area proportional to its <see cref="Size"/>.
/// </summary>
/// <remarks>
/// Sizes are compared across every bubble series in the chart: the largest gets <see cref="MaxRadius"/>. Bubbles
/// are drawn largest first, so smaller ones stay in front. To show groups, add a series per group over the same
/// items, with a null value for the items outside it.
/// </remarks>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null value draws no bubble.</typeparam>
/// <typeparam name="TSize">A number type; a null, zero or negative size draws no bubble.</typeparam>
public sealed class BubbleSeries<TItem, TValue, TSize> : SeriesBase<TItem>, IBubbleSeries<TItem> {
	/// <summary>
	/// Reads an item's Y value.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	/// <summary>
	/// Reads an item's size, as data: a bubble's area is proportional to it. When new data changes only a size, the
	/// bubble takes its new size at once; a move to a new position animates.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TSize> Size { get; set; } = null!;

	/// <summary>
	/// The radius, in pixels, of the bubble with the largest size in the chart.
	/// </summary>
	[Parameter]
	public Double MaxRadius { get; set; } = 20;

	internal override SeriesKind Kind {
		get {
			return SeriesKind.Bubble;
		}
	}

	Double IBubbleSeries<TItem>.Radius {
		get {
			return this.MaxRadius;
		}
	}

	internal override Boolean ShowMarkers {
		get {
			return true;
		}
	}

	internal override Double Read(TItem item) {
		return Values.ToDouble(this.Value(item));
	}

	Double IBubbleSeries<TItem>.ReadSize(TItem item) {
		return Values.ToDouble(this.Size(item));
	}
}
