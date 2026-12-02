using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Charts;

/// <summary>
/// A line through one value per item.
/// </summary>
/// <typeparam name="TItem">The chart's item type.</typeparam>
/// <typeparam name="TValue">A number type; a null value leaves a gap in the line.</typeparam>
public sealed class LineSeries<TItem, TValue> : SeriesBase<TItem> {
	/// <summary>
	/// Reads an item's value.
	/// </summary>
	[Parameter, EditorRequired]
	public Func<TItem, TValue> Value { get; set; } = null!;

	/// <summary>
	/// How the line travels between points.
	/// </summary>
	[Parameter]
	public Curve Curve { get; set; } = Curve.Linear;

	/// <summary>
	/// Whether a dot marks each point.
	/// </summary>
	[Parameter]
	public Boolean Markers { get; set; }

	/// <summary>
	/// Whether the line joins across missing values instead of breaking.
	/// </summary>
	[Parameter]
	public Boolean SpanGaps { get; set; }

	/// <summary>
	/// How a line longer than <see cref="MaxPoints"/> is reduced before it is drawn.
	/// </summary>
	[Parameter]
	public Decimation Decimation { get; set; } = Decimation.None;

	/// <summary>
	/// The most points drawn when <see cref="Decimation"/> is on.
	/// </summary>
	[Parameter]
	public Int32 MaxPoints { get; set; } = 1000;

	/// <summary>
	/// Called after a render that changed what the line drew, with how many points it drew and how long its path
	/// is. Interactive render modes only.
	/// </summary>
	[Parameter]
	public EventCallback<LineDrawn> OnDrawn { get; set; }

	internal override SeriesKind Kind {
		get {
			return SeriesKind.Line;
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

	internal override Decimation Reduction {
		get {
			return this.Decimation;
		}
	}

	internal override Int32 ReductionTarget {
		get {
			return this.MaxPoints;
		}
	}

	internal override Task Drawn(Int32 points, Int32 pathLength) {
		return this.OnDrawn.InvokeAsync(new LineDrawn(points, pathLength));
	}

	internal override Double Read(TItem item) {
		return Values.ToDouble(this.Value(item));
	}
}
