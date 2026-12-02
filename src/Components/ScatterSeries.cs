using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A dot per item where its X value, read by the <see cref="XAxis{TItem, TValue}"/>, meets its Y value. The dots are
/// never joined or sorted, and two at the same X both draw.
/// </summary>
/// <remarks>
/// To show groups, add a series per group over the same items, with a null value for the items outside it.
/// </remarks>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null value draws no dot.</typeparam>
public sealed class ScatterSeries<TItem, TValue> : SeriesBase<TItem> {
	/// <summary>
	/// Reads an item's Y value.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	internal override SeriesKind Kind {
		get {
			return SeriesKind.Scatter;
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
}
