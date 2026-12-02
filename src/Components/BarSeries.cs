using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A bar per item, from the baseline, or from the bar below it in the same stack, to its value.
/// </summary>
/// <remarks>
/// Bar series without a shared <see cref="Stack"/> stand side by side within each category.
/// </remarks>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null value draws no bar.</typeparam>
public sealed class BarSeries<TItem, TValue> : SeriesBase<TItem> {
	/// <summary>
	/// Reads an item's value.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	/// <summary>
	/// A name shared by the bars stacked on top of each other, in the order they are declared.
	/// </summary>
	[Parameter]
	public String? Stack { get; set; }

	internal override SeriesKind Kind {
		get {
			return SeriesKind.Bar;
		}
	}

	internal override String? StackName {
		get {
			return this.Stack;
		}
	}

	internal override Double Read(TItem item) {
		return Values.ToDouble(this.Value(item));
	}
}
