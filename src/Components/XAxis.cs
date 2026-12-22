using System;
using System.Threading.Tasks;
using Blazorify.Charts.Core.Scales;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// The horizontal axis: where each item sits along the chart, and the labels under the plot.
/// </summary>
/// <remarks>
/// The scale follows the type <see cref="Value"/> returns: dates (<see cref="DateTime"/>, <see cref="DateOnly"/>,
/// <see cref="DateTimeOffset"/>) give a time axis with calendar ticks, numbers a linear axis, and anything else
/// one category per distinct value, in order of first appearance. A chart with a <see cref="BarSeries{TItem, TValue}"/>
/// always uses categories.
/// A time axis ticks no finer than a day for <see cref="DateOnly"/>, and for moments that are all at midnight unless
/// <see cref="Start"/> or <see cref="End"/> has a time of day.
/// </remarks>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">The type of the value read from each item.</typeparam>
public sealed class XAxis<TItem, TValue> : ComponentBase, IDisposable, IXAxis<TItem> {
	// Start and End are the axis's own type, which may not be nullable, so whether they were set is recorded apart.
	private Boolean hasStart;
	private Boolean hasEnd;

	[CascadingParameter]
	private ChartParts? Parts { get; set; }

	/// <summary>
	/// Reads an item's position on the axis.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	/// <summary>
	/// A .NET format string for the labels, such as <c>MMM yyyy</c> or <c>N1</c>, applied in the current culture.
	/// </summary>
	[Parameter]
	public String? Format { get; set; }

	/// <summary>
	/// A title shown under the labels.
	/// </summary>
	[Parameter]
	public String? Title { get; set; }

	/// <summary>
	/// The lowest value shown on a numeric axis, instead of the lowest in the data.
	/// </summary>
	[Parameter]
	public Double? Min { get; set; }

	/// <summary>
	/// The highest value shown on a numeric axis, instead of the highest in the data.
	/// </summary>
	[Parameter]
	public Double? Max { get; set; }

	/// <summary>
	/// Whether a numeric axis extends to round values, <see cref="Min"/> and <see cref="Max"/> included. Off by
	/// default, so the data reaches both edges.
	/// </summary>
	[Parameter]
	public Boolean Nice { get; set; }

	/// <summary>
	/// About how many ticks a numeric or time axis shows. The ticks fall on round values, so the count is a guide.
	/// </summary>
	[Parameter]
	public Int32? TickCount { get; set; }

	/// <summary>
	/// How a numeric axis spreads its values.
	/// </summary>
	[Parameter]
	public Scale Scale { get; set; } = Scale.Linear;

	/// <summary>
	/// Where a time axis starts, instead of at the earliest date in the data, in the axis's own type. Points
	/// before it are not drawn.
	/// </summary>
	[Parameter]
	public TValue Start { get; set; } = default!;

	/// <summary>
	/// Where a time axis ends, instead of at the latest date in the data, in the axis's own type. Points after it
	/// are not drawn.
	/// </summary>
	[Parameter]
	public TValue End { get; set; } = default!;

	Object? IXAxis<TItem>.Start {
		get {
			return this.hasStart ? this.Start : null;
		}
	}

	Object? IXAxis<TItem>.End {
		get {
			return this.hasEnd ? this.End : null;
		}
	}

	AxisKind IXAxis<TItem>.Kind {
		get {
			return Values.KindOf(typeof(TValue));
		}
	}

	TimeUnit IXAxis<TItem>.FinestTick {
		get {
			return (Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue)) == typeof(DateOnly) ? TimeUnit.Day : TimeUnit.Second;
		}
	}

	Object? IXAxis<TItem>.Read(TItem item) {
		return this.Value(item);
	}

	/// <inheritdoc />
	public void Dispose() {
		if (this.Parts is not null && this.Parts.XAxis == this) {
			this.Parts.XAxis = null;
			this.Parts.Removed();
		}
	}

	/// <inheritdoc />
	public override Task SetParametersAsync(ParameterView parameters) {
		this.hasStart = parameters.TryGetValue<TValue>(nameof(this.Start), out _);
		this.hasEnd = parameters.TryGetValue<TValue>(nameof(this.End), out _);

		return base.SetParametersAsync(parameters);
	}

	/// <inheritdoc />
	protected override void OnInitialized() {
		ChartParts.Require(this.Parts, nameof(XAxis<TItem, TValue>)).XAxis = this;
	}
}
