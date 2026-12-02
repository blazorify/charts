using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A bar per item, from the baseline, or from the bar below it in the same stack, or from <see cref="From"/>, to its
/// value.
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
	/// Reads where an item's bar starts instead of the baseline, so the bar spans a range: a low to a high, a start
	/// to an end. A null start draws no bar.
	/// </summary>
	/// <remarks>
	/// A bar with <see cref="From"/> cannot <see cref="Stack"/>. Such bars stand on nothing, so the value axis fits
	/// their ranges without reaching down to zero; set <c>Min="0"</c> on the <see cref="YAxis"/> to bring zero back.
	/// </remarks>
	[Parameter]
	public Func<TItem, TValue>? From { get; set; }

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

	internal override Boolean Floats {
		get {
			return this.From is not null;
		}
	}

	internal override Double ReadFrom(TItem item) {
		return this.From is null ? Double.NaN : Values.ToDouble(this.From(item));
	}

	internal override Double Read(TItem item) {
		return Values.ToDouble(this.Value(item));
	}
}
