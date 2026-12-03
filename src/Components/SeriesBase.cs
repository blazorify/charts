using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// What every series shares: its name, colour and animation.
/// </summary>
/// <typeparam name="TItem">The chart's item type.</typeparam>
public abstract class SeriesBase<TItem> : ComponentBase, IDisposable {
	[CascadingParameter]
	private ChartParts? Parts { get; set; }

	/// <summary>
	/// The name shown in the legend and in tooltips. Unnamed series are numbered.
	/// </summary>
	[Parameter]
	public String? Name { get; set; }

	/// <summary>
	/// Any CSS colour. Without it the series takes <c>--bc-series-1</c>, <c>--bc-series-2</c> … by position, with a
	/// built-in palette behind them.
	/// </summary>
	[Parameter]
	public String? Color { get; set; }

	/// <summary>
	/// A CSS class added to the series' SVG group.
	/// </summary>
	[Parameter]
	public String? Class { get; set; }

	/// <summary>
	/// Whether data changes animate, instead of the chart's setting.
	/// </summary>
	[Parameter]
	public Boolean? Animate { get; set; }

	/// <summary>
	/// How long a data change animates, instead of the chart's setting.
	/// </summary>
	[Parameter]
	public TimeSpan? AnimationDuration { get; set; }

	/// <summary>
	/// The Y axis the series is scaled by. <see cref="AxisSide.Right"/> needs a <see cref="YAxis"/> with that
	/// <see cref="YAxis.Side"/>. Series stack only with series on the same axis.
	/// </summary>
	[Parameter]
	public AxisSide Axis { get; set; }

	/// <summary>
	/// Raised with the item behind the bar, point, bubble or slice that was clicked, or pressed with Enter or Space.
	/// </summary>
	/// <remarks>
	/// Interactive render modes only: statically rendered HTML stays inert. With a handler, every target is a tab
	/// stop, so a line of hundreds of points is hundreds of presses of Tab to walk past.
	/// </remarks>
	[Parameter]
	public EventCallback<TItem> OnClick { get; set; }

	/// <summary>
	/// Your own markup for an item's tooltip, shown over the chart while its bar, point, bubble or slice is hovered
	/// or focused. Without it the tooltip is a line of plain text.
	/// </summary>
	/// <remarks>
	/// Shown by CSS alone, so it works in statically rendered HTML with no script. The plain text stays as each
	/// target's accessible name. Every tooltip is rendered with the chart and hidden until shown, so a line of
	/// hundreds of points renders hundreds of them.
	/// </remarks>
	[Parameter]
	public RenderFragment<TItem>? Tooltip { get; set; }

	internal abstract SeriesKind Kind { get; }

	internal Boolean Clickable {
		get {
			return this.OnClick.HasDelegate && this.RendererInfo.IsInteractive;
		}
	}

	internal virtual Curve LineCurve {
		get {
			return Curve.Linear;
		}
	}

	internal virtual Boolean ShowMarkers {
		get {
			return false;
		}
	}

	internal virtual Boolean JoinGaps {
		get {
			return false;
		}
	}

	// A floating bar starts where ReadFrom says instead of the baseline.
	internal virtual Boolean Floats {
		get {
			return false;
		}
	}

	internal virtual Double ReadFrom(TItem item) {
		return Double.NaN;
	}

	internal virtual String? StackName {
		get {
			return null;
		}
	}

	internal virtual StackMode Stacking {
		get {
			return StackMode.Normal;
		}
	}

	internal virtual Decimation Reduction {
		get {
			return Decimation.None;
		}
	}

	internal virtual Int32 ReductionTarget {
		get {
			return Int32.MaxValue;
		}
	}

	// What was drawn last, so the next change can animate from it. Version keys the animation elements: a new
	// version makes Blazor insert fresh ones, which the script then plays.
	internal Int32 Version { get; set; }

	internal String? LastSignature { get; set; }

	internal String? LastLine { get; set; }

	internal String? LastArea { get; set; }

	internal IReadOnlyList<String>? LastMarkers { get; set; }

	internal IReadOnlyDictionary<Int32, (Double Start, Double Length)>? LastBars { get; set; }

	internal String? LineFrom { get; set; }

	internal String? AreaFrom { get; set; }

	internal IReadOnlyList<String>? MarkersFrom { get; set; }

	internal IReadOnlyDictionary<Int32, (Double Start, Double Length)>? BarsFrom { get; set; }

	internal (Int32 Points, Int32 PathLength)? LastDrawn { get; set; }

	internal abstract Double Read(TItem item);

	internal virtual Task Drawn(Int32 points, Int32 pathLength) {
		return Task.CompletedTask;
	}

	/// <inheritdoc />
	public void Dispose() {
		if (this.Parts is not null && this.Parts.Series.Remove(this)) {
			this.Parts.Removed();
		}
	}

	/// <inheritdoc />
	protected override void OnInitialized() {
		ChartParts.Require(this.Parts, this.GetType().Name).Series.Add(this);
	}
}
