using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Blazorify.Charts.Core;
using Blazorify.Charts.Core.Data;
using Blazorify.Charts.Core.Geometry;
using Blazorify.Charts.Core.Scales;
using Blazorify.Charts.Options;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Options;

namespace Blazorify.Charts;

/// <summary>
/// A chart over a list of items, drawn as SVG. Put an <see cref="XAxis{TItem, TValue}"/>, a <see cref="YAxis"/>,
/// a <see cref="Grid"/>, a <see cref="Legend"/> and any number of series inside it.
/// </summary>
/// <remarks>
/// The plot stretches to the width of its container and to <see cref="Height"/>; labels and the legend are HTML
/// laid out around it, so text never scales with the plot. Colours, fonts and sizes come from CSS custom
/// properties (<c>--bc-series-1</c> …, <c>--bc-grid-color</c>, <c>--bc-font-size</c>) the site can set.
/// </remarks>
/// <typeparam name="TItem">The type of the items. Each axis and series reads them through its own selector.</typeparam>
public partial class Chart<TItem> : IDisposable {
	private const String NumberFormat = "#,##0.##";
	private const Int32 MaxHoverPoints = 500;
	private static readonly IReadOnlyDictionary<String, Object> NoClicks = new Dictionary<String, Object>();
	private const Double RadarRadius = 38;
	private const Double RadarLabelReach = 0.45;

	private static readonly String[] Palette = ["#4e79a7", "#f28e2b", "#e15759", "#76b7b2", "#59a14f", "#edc948", "#b07aa1", "#ff9da7"];

	private readonly BlazorifyChartsOptions options;
	private readonly ChartParts parts;
	private readonly List<(SeriesBase<TItem> Series, Int32 Points, Int32 PathLength)> drawn = [];
	private Boolean disposed;

	/// <summary>
	/// Creates a chart that takes its animation defaults from the library options.
	/// </summary>
	public Chart(IOptions<BlazorifyChartsOptions> options) {
		this.options = options.Value;
		this.parts = new ChartParts(this.Redraw);
	}

	/// <summary>
	/// The items to draw. Changes show on the next render, whether the list was replaced or changed in place.
	/// </summary>
	[Parameter]
	public IEnumerable<TItem>? Items { get; set; }

	/// <summary>
	/// Which way the bars run. Horizontal puts the categories down the left and the values along the bottom; the
	/// <see cref="XAxis{TItem, TValue}"/> still reads the categories and the <see cref="YAxis"/> still sets the
	/// values, whichever side they are drawn on. A horizontal chart draws bar series only.
	/// </summary>
	[Parameter]
	public ChartOrientation Orientation { get; set; }

	/// <summary>
	/// The height of the plot, as any CSS length. Defaults to <c>16rem</c>, or <c>--bc-height</c> where the site
	/// sets it.
	/// </summary>
	[Parameter]
	public String? Height { get; set; }

	/// <summary>
	/// The chart's accessible name, read out by screen readers.
	/// </summary>
	[Parameter]
	public String? Title { get; set; }

	/// <summary>
	/// A longer description for screen readers, such as the trend the chart shows.
	/// </summary>
	[Parameter]
	public String? Description { get; set; }

	/// <summary>
	/// Whether the chart animates its first draw and data changes, instead of the library option.
	/// </summary>
	[Parameter]
	public Boolean? Animate { get; set; }

	/// <summary>
	/// How long animations run, instead of the library option.
	/// </summary>
	[Parameter]
	public TimeSpan? AnimationDuration { get; set; }

	/// <summary>
	/// What the plot shows when there are series but no values to draw. Defaults to "No data".
	/// </summary>
	[Parameter]
	public RenderFragment? EmptyContent { get; set; }

	/// <summary>
	/// The axes, grid, legend and series.
	/// </summary>
	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	/// <summary>
	/// Attributes for the chart's root element, such as <c>class</c>, <c>style</c> or <c>id</c>.
	/// </summary>
	[Parameter(CaptureUnmatchedValues = true)]
	public IReadOnlyDictionary<String, Object>? AdditionalAttributes { get; set; }

	private String RootClass {
		get {
			return this.AdditionalAttributes is not null && this.AdditionalAttributes.TryGetValue("class", out var value) ? $"bc-chart {value}" : "bc-chart";
		}
	}

	private String? RootStyle {
		get {
			var height = this.Height is null ? null : $"--bc-height:{this.Height};";

			return this.AdditionalAttributes is not null && this.AdditionalAttributes.TryGetValue("style", out var value) ? $"{height}{value}" : height;
		}
	}

	/// <inheritdoc />
	public void Dispose() {
		this.disposed = true;
	}

	// Draws inside a Defer, after the axes and series in ChildContent have registered.
	private RenderFragment AfterParts(RenderFragment content) {
		return builder => {
			builder.OpenComponent<Defer>(0);
			builder.AddComponentParameter(1, nameof(Defer.ChildContent), content);
			builder.CloseComponent();
		};
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(Boolean firstRender) {
		// Reported after the render, never during it, so a handler that re-renders the page draws the chart again
		// with nothing new to report.
		if (this.drawn.Count > 0) {
			var drawn = this.drawn.ToList();

			this.drawn.Clear();

			foreach (var (series, points, length) in drawn) {
				await series.Drawn(points, length);
			}
		}
	}

	private void Redraw() {
		if (!this.disposed) {
			_ = this.InvokeAsync(this.StateHasChanged);
		}
	}

	private Drawing Draw() {
		var items = this.Items?.ToList() ?? [];
		var xAxis = this.parts.XAxis as IXAxis<TItem>;
		var yAxis = this.parts.YAxis;
		var rightAxis = this.parts.RightYAxis;
		var series = this.parts.Series.OfType<SeriesBase<TItem>>().ToList();
		var kind = xAxis is null || series.Any(s => s.Kind == SeriesKind.Bar) ? AxisKind.Band : xAxis.Kind;
		var chartAnimate = this.Animate ?? this.options.EnableAnimations;
		var chartDuration = this.AnimationDuration ?? this.options.AnimationDuration;
		var sideways = this.Orientation == ChartOrientation.Horizontal;

		if (sideways && series.Any(s => s.Kind != SeriesKind.Bar)) {
			throw new InvalidOperationException("Orientation.Horizontal draws bar series only.");
		}

		if (sideways && rightAxis is not null) {
			throw new InvalidOperationException("Orientation.Horizontal takes no right YAxis.");
		}

		if (series.FirstOrDefault(s => s.Kind is SeriesKind.Pie or SeriesKind.PolarArea) is { } round) {
			if (series.Count > 1) {
				throw new InvalidOperationException($"A Chart with a {(round.Kind == SeriesKind.Pie ? "PieSeries" : "PolarAreaSeries")} cannot hold other series.");
			}

			return this.DrawPie(items, round, yAxis, chartAnimate, chartDuration);
		}

		if (series.Any(s => s.Kind == SeriesKind.Radar)) {
			if (series.Any(s => s.Kind != SeriesKind.Radar)) {
				throw new InvalidOperationException("A Chart with a RadarSeries holds only RadarSeries.");
			}

			return this.DrawRadar(items, xAxis, yAxis, series, chartAnimate, chartDuration);
		}

		if (series.Any(s => s.Floats && s.StackName is not null)) {
			throw new InvalidOperationException("A BarSeries with From cannot Stack: a range has no place in a stack.");
		}

		if (rightAxis is null && series.Any(s => s.Axis == AxisSide.Right)) {
			throw new InvalidOperationException("A series on AxisSide.Right needs a YAxis with Side=\"AxisSide.Right\".");
		}

		// X: each item's key, its position from 0 to 1, and its label.
		var keys = new Object?[items.Count];
		var positions = new Double[items.Count];
		var labels = new String[items.Count];
		var xTicks = new List<Tick>();
		BandScale<Object>? band = null;

		for (var i = 0; i < items.Count; i++) {
			var key = xAxis is null ? i : xAxis.Read(items[i]);

			keys[i] = kind == AxisKind.Time ? Values.ToDateTime(key) : key;
			positions[i] = Double.NaN;
		}

		switch (kind) {
			case AxisKind.Band: {
				band = new BandScale<Object>(keys.OfType<Object>());

				for (var i = 0; i < items.Count; i++) {
					if (keys[i] is not null) {
						positions[i] = band.Map(keys[i]!);
						labels[i] = Values.Format(keys[i], xAxis?.Format);
					}
				}

				if (xAxis is not null) {
					xTicks.AddRange(band.Keys.Select(key => new Tick(band.Map(key), Values.Format(key, xAxis.Format))));
				}

				break;
			}
			case AxisKind.Linear: {
				var numbers = keys.Select(Values.ToDouble).Where(Double.IsFinite).ToList();
				var (place, ticks) = Fit(numbers, xAxis!.Min, xAxis.Max, xAxis.Scale, xAxis.Nice, xAxis.TickCount);

				for (var i = 0; i < items.Count; i++) {
					var number = Values.ToDouble(keys[i]);

					if (Double.IsFinite(number)) {
						positions[i] = place(number);
						labels[i] = number.ToString(xAxis.Format ?? NumberFormat, CultureInfo.CurrentCulture);
					}
				}

				xTicks.AddRange(ticks.Select(tick => new Tick(place(tick), tick.ToString(xAxis.Format ?? NumberFormat, CultureInfo.CurrentCulture))));
				break;
			}
			default: {
				var dates = keys.OfType<DateTime>().ToList();
				var start = Values.ToDateTime(xAxis!.Start) ?? (dates.Count > 0 ? dates.Min() : null);
				var end = Values.ToDateTime(xAxis.End) ?? (dates.Count > 0 ? dates.Max() : null);

				if (start is null || end is null) {
					break;
				}

				var scale = new TimeScale(start.Value, end.Value, xAxis.TickCount ?? 6);
				var format = xAxis.Format ?? scale.Interval().Unit switch {
					TimeUnit.Year => "yyyy",
					TimeUnit.Month => "MMM",
					TimeUnit.Week or TimeUnit.Day => "MMM d",
					TimeUnit.Second => "HH:mm:ss",
					_ => "HH:mm",
				};

				for (var i = 0; i < items.Count; i++) {
					if (keys[i] is DateTime date && date >= start && date <= end) {
						positions[i] = scale.Map(date);
						labels[i] = date.ToString(xAxis.Format ?? "g", CultureInfo.CurrentCulture);
					}
				}

				xTicks.AddRange(scale.Ticks().Select(tick => new Tick(scale.Map(tick), tick.ToString(format, CultureInfo.CurrentCulture))));
				break;
			}
		}

		// Values: what each series reads, and where stacked series start and end.
		var raw = new Double[series.Count][];
		var lows = new Double[series.Count][];
		var highs = new Double[series.Count][];

		for (var s = 0; s < series.Count; s++) {
			raw[s] = new Double[items.Count];
			lows[s] = new Double[items.Count];

			for (var i = 0; i < items.Count; i++) {
				raw[s][i] = Double.IsNaN(positions[i]) ? Double.NaN : series[s].Read(items[i]);
				lows[s][i] = Double.NaN;
			}

			highs[s] = (Double[])raw[s].Clone();

			if (series[s].Floats) {
				for (var i = 0; i < items.Count; i++) {
					lows[s][i] = Double.IsNaN(positions[i]) ? Double.NaN : series[s].ReadFrom(items[i]);

					// A range missing either end has nothing to draw, not a bar from the baseline.
					if (!Double.IsFinite(lows[s][i])) {
						highs[s][i] = Double.NaN;
					}
				}
			}
		}

		var placed = Enumerable.Range(0, items.Count).Where(i => !Double.IsNaN(positions[i])).ToList();
		var stacks = Enumerable.Range(0, series.Count)
			.Where(s => series[s].Kind != SeriesKind.Line && series[s].StackName is not null)
			.GroupBy(s => (series[s].Kind, series[s].StackName, series[s].Axis));

		foreach (var stack in stacks) {
			var members = stack.ToList();
			var mode = members.Any(s => series[s].Stacking == StackMode.Percent) ? StackMode.Percent : StackMode.Normal;
			// A missing value in a stack of areas counts as zero, so its area pinches shut instead of cutting a hole
			// the areas above would fall into.
			var missing = stack.Key.Kind == SeriesKind.Area ? 0 : (Double?)null;
			var input = members
				.Select(s => (IReadOnlyList<(Object Key, Double? Value)>)placed.Select(i => (keys[i]!, Double.IsFinite(raw[s][i]) ? raw[s][i] : missing)).ToList())
				.ToList();
			var stacked = Stacker.Stack(input, mode);

			for (var m = 0; m < members.Count; m++) {
				for (var p = 0; p < placed.Count; p++) {
					lows[members[m]][placed[p]] = stacked[m][p].Low;
					highs[members[m]][placed[p]] = stacked[m][p].High;
				}
			}
		}

		// Y: each axis covers every value drawn on it, and zero wherever something is filled or stands on the baseline.
		var left = FitAxis(yAxis, Enumerable.Range(0, series.Count).Where(s => series[s].Axis == AxisSide.Left), series, lows, highs);
		var right = FitAxis(rightAxis, Enumerable.Range(0, series.Count).Where(s => series[s].Axis == AxisSide.Right), series, lows, highs);
		var yTicks = left.Ticks;
		var grid = new StringBuilder();

		// Grid lines name screen directions; by default they mark the value ticks, whichever way those run.
		if (this.parts.Grid is { } lines) {
			if (lines.HorizontalLines ?? !sideways) {
				foreach (var y in sideways ? xTicks.Select(tick => tick.Position * 100) : yTicks.Select(tick => Plot(tick.Position))) {
					grid.Append("M0 ").Append(SvgNumber.Format(y)).Append("H100");
				}
			}

			if (lines.VerticalLines ?? sideways) {
				foreach (var tick in sideways ? yTicks : xTicks) {
					grid.Append('M').Append(SvgNumber.Format(tick.Position * 100)).Append(" 0V100");
				}
			}
		}

		// Bubbles: the largest size in the chart gets each series' MaxRadius.
		var largest = series.OfType<IBubbleSeries<TItem>>().SelectMany(bubble => placed.Select(i => bubble.ReadSize(items[i]))).Where(size => size > 0).DefaultIfEmpty(1).Max();

		// Shapes: one group per series, in declared order.
		var slots = series.Where(s => s.Kind == SeriesKind.Bar).Select(s => Slot(s, series.IndexOf(s))).Distinct().ToList();
		var shapes = new List<Shape>(series.Count);
		var order = placed.OrderBy(i => positions[i]).ToList();

		for (var s = 0; s < series.Count; s++) {
			var current = series[s];
			var shape = new Shape {
				Series = current,
				Name = current.Name ?? $"Series {s + 1}",
				Style = Swatch(s, current.Color),
				Class = current.Class,
				Animate = current.Animate ?? chartAnimate,
				Duration = Duration(current.AnimationDuration ?? chartDuration),
				ShowMarkers = current.ShowMarkers,
			};
			var bars = new Dictionary<Int32, (Double Start, Double Length)>();
			var (map, baseline, yFormat) = current.Axis == AxisSide.Right ? (right.Map, right.Baseline, right.Format) : (left.Map, left.Baseline, left.Format);

			if (current.Kind == SeriesKind.Bar) {
				var slot = slots.IndexOf(Slot(current, s));
				var width = band!.Bandwidth / slots.Count;

				foreach (var i in order) {
					var high = map(highs[s][i]);

					if (!Double.IsFinite(high)) {
						continue;
					}

					var low = Double.IsFinite(lows[s][i]) ? map(lows[s][i]) : baseline;
					var start = sideways ? Math.Min(low, high) * 100 : Plot(Math.Max(low, high));
					var length = Math.Abs(high - low) * 100;

					var across = (band.Start(keys[i]!) + ((slot + 0.5) * width)) * 100;
					var tip = sideways ? Tip(shape, s, i, items[i], $"left:{SvgNumber.Format(start + length)}%;top:{SvgNumber.Format(across)}%") : Tip(shape, s, i, items[i], $"left:{SvgNumber.Format(across)}%;top:{SvgNumber.Format(start)}%");

					bars[i] = (start, length);
					shape.Bars.Add(new Bar(
						i,
						items[i],
						SvgNumber.Format((band.Start(keys[i]!) + (slot * width)) * 100),
						SvgNumber.Format(width * 100),
						start,
						length,
						current.Floats
							? $"{shape.Name} · {labels[i]}: {lows[s][i].ToString(yFormat, CultureInfo.CurrentCulture)} – {raw[s][i].ToString(yFormat, CultureInfo.CurrentCulture)}"
							: $"{shape.Name} · {labels[i]}: {raw[s][i].ToString(yFormat, CultureInfo.CurrentCulture)}",
						tip
					));
				}
			} else if (current is IBubbleSeries<TItem> bubble) {
				var sized = placed.Select(i => (Index: i, Size: bubble.ReadSize(items[i]))).Where(entry => entry.Size > 0).OrderByDescending(entry => entry.Size);

				foreach (var (i, size) in sized) {
					var y = Plot(map(raw[s][i]));

					if (Double.IsFinite(y)) {
						shape.Markers.Add(new Marker(
							items[i],
							$"M{SvgNumber.Format(positions[i] * 100)} {SvgNumber.Format(y)}h0",
							$"{shape.Name} · {labels[i]}: {raw[s][i].ToString(yFormat, CultureInfo.CurrentCulture)} (Size {size.ToString(NumberFormat, CultureInfo.CurrentCulture)})",
							$"stroke-width:{SvgNumber.Format(2 * bubble.Radius * Math.Sqrt(size / largest))}px",
							Tip(shape, s, i, items[i], $"left:{SvgNumber.Format(positions[i] * 100)}%;top:{SvgNumber.Format(y)}%")
						));
					}
				}
			} else if (current.Kind == SeriesKind.Scatter) {
				foreach (var i in placed) {
					var y = Plot(map(raw[s][i]));

					if (Double.IsFinite(y)) {
						shape.Markers.Add(new Marker(
							items[i],
							$"M{SvgNumber.Format(positions[i] * 100)} {SvgNumber.Format(y)}h0",
							$"{shape.Name} · {labels[i]}: {raw[s][i].ToString(yFormat, CultureInfo.CurrentCulture)}",
							TipID: Tip(shape, s, i, items[i], $"left:{SvgNumber.Format(positions[i] * 100)}%;top:{SvgNumber.Format(y)}%")
						));
					}
				}
			} else {
				var top = order.Select(i => new PlotPoint(positions[i] * 100, Plot(map(highs[s][i])))).ToList();
				var points = top;

				if (current.Kind == SeriesKind.Area) {
					var bottom = order.Select(i => new PlotPoint(positions[i] * 100, Plot(Double.IsFinite(lows[s][i]) ? map(lows[s][i]) : (Double.IsFinite(highs[s][i]) ? baseline : Double.NaN)))).ToList();

					shape.Area = PathBuilder.Area(top, bottom, current.LineCurve, spanGaps: current.JoinGaps);
				} else if (current.Reduction != Decimation.None) {
					points = [.. current.Reduction == Decimation.Lttb ? Decimator.Lttb(top, current.ReductionTarget) : Decimator.MinMax(top, current.ReductionTarget)];
				}

				shape.Line = PathBuilder.Line(points, current.LineCurve, spanGaps: current.JoinGaps);

				var drawn = (points.Count(point => !point.IsGap), shape.Line.Length);

				if (drawn != current.LastDrawn) {
					current.LastDrawn = drawn;
					this.drawn.Add((current, drawn.Item1, drawn.Item2));
				}

				if (points.Count(point => !point.IsGap) <= MaxHoverPoints) {
					var indexes = new Dictionary<PlotPoint, Int32>();

					for (var p = 0; p < top.Count; p++) {
						indexes.TryAdd(top[p], order[p]);
					}

					foreach (var point in points.Where(point => !point.IsGap)) {
						var i = indexes[point];

						if (!Double.IsFinite(raw[s][i])) {
							continue;
						}

						shape.Markers.Add(new Marker(
							items[i],
							$"M{SvgNumber.Format(point.X)} {SvgNumber.Format(point.Y)}h0",
							$"{shape.Name} · {labels[i]}: {raw[s][i].ToString(yFormat, CultureInfo.CurrentCulture)}",
							TipID: Tip(shape, s, i, items[i], $"left:{SvgNumber.Format(point.X)}%;top:{SvgNumber.Format(point.Y)}%")
						));
					}
				}
			}

			Track(current, shape, bars);
			shapes.Add(shape);
		}

		return new Drawing(
			xTicks,
			yTicks,
			right.Ticks,
			grid.ToString(),
			shapes,
			shapes.Select(shape => new Key(shape.Name, shape.Style)).ToList(),
			series.Count > 0 && !highs.Any(values => values.Any(Double.IsFinite)),
			chartAnimate,
			Duration(chartDuration),
			false,
			sideways,
			false
		);
	}

	// A pie in a square space of -50..50 about its centre, so it stays round whatever the chart's width.
	// A pie, or a polar area, in a square space of -50..50 about its centre, so it stays round whatever the chart's
	// width. A pie's slices share the turn by value; a polar area's share it equally and reach out by value, to
	// RadarRadius at the axis's maximum so the ring labels fit beside them.
	private Drawing DrawPie(List<TItem> items, SeriesBase<TItem> series, YAxis? yAxis, Boolean chartAnimate, TimeSpan chartDuration) {
		var pie = (IPieSeries<TItem>)series;
		var polar = series.Kind == SeriesKind.PolarArea;
		var values = items.Select(series.Read).ToList();
		var total = values.Where(value => value > 0).Sum();
		var format = yAxis?.Format ?? NumberFormat;
		var (map, ticks) = polar ? Fit(values.Where(Double.IsFinite).Append(0).ToList(), yAxis?.Min, yAxis?.Max, yAxis?.Scale ?? Scale.Linear, yAxis?.Nice ?? true, yAxis?.TickCount) : (null, []);
		var shape = new Shape {
			Series = series,
			Name = series.Name ?? "Series 1",
			Animate = series.Animate ?? chartAnimate,
			Duration = Duration(series.AnimationDuration ?? chartDuration),
		};
		var start = 0d;

		for (var i = 0; i < items.Count; i++) {
			var name = pie.ReadLabel(items[i]) ?? $"Slice {i + 1}";

			if (polar) {
				var reach = Double.IsFinite(values[i]) ? Math.Clamp(map!(values[i]), 0, 1) : 0;

				if (reach > 0) {
					shape.Slices.Add(new Slice(
						items[i],
						PathBuilder.Slice(0, 0, reach * RadarRadius, 0, i * 360d / items.Count, (i + 1) * 360d / items.Count),
						name,
						Swatch(i, null),
						$"{name}: {values[i].ToString(format, CultureInfo.CurrentCulture)}",
						Tip(shape, 0, i, items[i], Radial((i + 0.5) * 360d / items.Count, reach * RadarRadius / 2))
					));
				}

				continue;
			}

			// Not "<= 0": a NaN compares false either way and must take no slice too.
			if (!(values[i] > 0)) {
				continue;
			}

			var end = start + (values[i] / total * 360);
			var share = (values[i] / total).ToString("0%", CultureInfo.CurrentCulture);

			shape.Slices.Add(new Slice(
				items[i],
				PathBuilder.Slice(0, 0, 50, 50 * pie.Hole, start, end),
				name,
				Swatch(i, null),
				$"{name}: {values[i].ToString(NumberFormat, CultureInfo.CurrentCulture)} ({share})",
				Tip(shape, 0, i, items[i], Radial((start + end) / 2, 25 + (25 * pie.Hole)))
			));
			start = end;
		}

		var grid = new StringBuilder();

		if (polar && this.parts.Grid is not null) {
			foreach (var reach in ticks.Select(tick => Math.Clamp(map!(tick), 0, 1) * RadarRadius).Where(reach => reach > 0)) {
				var radius = SvgNumber.Format(reach);

				grid.Append($"M0 -{radius}A{radius} {radius} 0 1 1 0 {radius}A{radius} {radius} 0 1 1 0 -{radius}");
			}
		}

		var paths = shape.Slices.Select(slice => slice.Path).ToList();

		if (pie.LastSlices is null || !pie.LastSlices.SequenceEqual(paths)) {
			pie.SlicesFrom = pie.LastSlices is not null && pie.LastSlices.Count == paths.Count ? pie.LastSlices : null;
			pie.LastSlices = paths;
			series.Version++;
		}

		shape.Version = series.Version;

		return new Drawing(
			[],
			ticks.Select(tick => new Tick(Math.Clamp(map!(tick), 0, 1), tick.ToString(format, CultureInfo.CurrentCulture))).ToList(),
			[],
			grid.ToString(),
			[shape],
			shape.Slices.Select(slice => new Key(slice.Name, slice.Style)).ToList(),
			shape.Slices.Count == 0,
			chartAnimate,
			Duration(chartDuration),
			true,
			false,
			false
		);
	}

	private static void Track(SeriesBase<TItem> current, Shape shape, IReadOnlyDictionary<Int32, (Double Start, Double Length)> bars) {
		// A change of shape starts a new version, animated from what was drawn before when the two have the
		// same structure: SVG can only interpolate paths whose commands match one for one.
		var markers = shape.Markers.Select(marker => marker.Path).ToList();
		var signature = $"{shape.Line}|{shape.Area}|{String.Join(';', bars.Select(bar => $"{bar.Key}:{bar.Value.Start}:{bar.Value.Length}"))}|{String.Join(';', markers)}";

		if (signature != current.LastSignature) {
			current.LineFrom = Morphable(current.LastLine, shape.Line) ? current.LastLine : null;
			current.AreaFrom = Morphable(current.LastArea, shape.Area) ? current.LastArea : null;
			current.MarkersFrom = current.LastMarkers is not null && current.LastMarkers.Count == markers.Count ? current.LastMarkers : null;
			current.BarsFrom = current.LastBars;
			current.LastSignature = signature;
			current.LastLine = shape.Line;
			current.LastArea = shape.Area;
			current.LastMarkers = markers;
			current.LastBars = bars;
			current.Version++;
		}

		shape.Version = current.Version;
	}

	// A radar in a square space of -50..50 about its centre, its outer ring at RadarRadius so the spoke labels fit
	// around it. Spoke k of n points k/n of a turn clockwise from twelve o'clock.
	private Drawing DrawRadar(List<TItem> items, IXAxis<TItem>? xAxis, YAxis? yAxis, List<SeriesBase<TItem>> series, Boolean chartAnimate, TimeSpan chartDuration) {
		var count = items.Count;
		var values = series.Select(current => items.Select(current.Read).ToList()).ToList();
		var found = values.SelectMany(list => list).Where(Double.IsFinite).Append(0).ToList();
		var format = yAxis?.Format ?? NumberFormat;
		var (map, ticks) = Fit(found, yAxis?.Min, yAxis?.Max, yAxis?.Scale ?? Scale.Linear, yAxis?.Nice ?? true, yAxis?.TickCount);
		var labels = items.Select((item, i) => xAxis is null ? (i + 1).ToString(CultureInfo.CurrentCulture) : Values.Format(xAxis.Read(item), xAxis.Format)).ToList();

		String At(Int32 k, Double reach) {
			var angle = 2 * Math.PI * k / count;

			return $"{SvgNumber.Format(Math.Sin(angle) * reach * RadarRadius)} {SvgNumber.Format(-Math.Cos(angle) * reach * RadarRadius)}";
		}

		var grid = new StringBuilder();

		if (this.parts.Grid is not null && count > 0) {
			foreach (var reach in ticks.Select(tick => Math.Clamp(map(tick), 0, 1)).Where(reach => reach > 0)) {
				grid.Append(Outline(Enumerable.Range(0, count).Select(k => At(k, reach))));
			}

			for (var k = 0; k < count; k++) {
				grid.Append("M0 0L").Append(At(k, 1));
			}
		}

		var shapes = new List<Shape>(series.Count);

		for (var s = 0; s < series.Count; s++) {
			var current = series[s];
			var shape = new Shape {
				Series = current,
				Name = current.Name ?? $"Series {s + 1}",
				Style = Swatch(s, current.Color),
				Class = current.Class,
				Animate = current.Animate ?? chartAnimate,
				Duration = Duration(current.AnimationDuration ?? chartDuration),
				ShowMarkers = true,
			};
			var points = new List<String>();

			for (var k = 0; k < count; k++) {
				if (!Double.IsFinite(values[s][k])) {
					continue;
				}

				var reach = Math.Clamp(map(values[s][k]), 0, 1);
				var point = At(k, reach);

				points.Add(point);
				shape.Markers.Add(new Marker(
					items[k],
					$"M{point}h0",
					$"{shape.Name} · {labels[k]}: {values[s][k].ToString(format, CultureInfo.CurrentCulture)}",
					TipID: Tip(shape, s, k, items[k], Radial(k * 360d / count, reach * RadarRadius))
				));
			}

			if (points.Count > 0) {
				shape.Line = Outline(points);
				shape.Area = shape.Line;
			}

			Track(current, shape, new Dictionary<Int32, (Double Start, Double Length)>());
			shapes.Add(shape);
		}

		return new Drawing(
			Enumerable.Range(0, count).Select(k => new Tick((Double)k / count, labels[k])).ToList(),
			ticks.Select(tick => new Tick(Math.Clamp(map(tick), 0, 1), tick.ToString(format, CultureInfo.CurrentCulture))).ToList(),
			[],
			grid.ToString(),
			shapes,
			shapes.Select(shape => new Key(shape.Name, shape.Style)).ToList(),
			series.Count > 0 && !values.Any(list => list.Any(Double.IsFinite)),
			chartAnimate,
			Duration(chartDuration),
			false,
			false,
			true
		);
	}

	private static String Outline(IEnumerable<String> points) {
		return $"M{String.Join("L", points)}Z";
	}

	private static (Func<Double, Double> Map, Double Baseline, String Format, IReadOnlyList<Tick> Ticks) FitAxis(YAxis? axis, IEnumerable<Int32> members, List<SeriesBase<TItem>> series, Double[][] lows, Double[][] highs) {
		var on = members.ToList();
		var found = on.SelectMany(s => highs[s].Concat(lows[s])).Where(Double.IsFinite).ToList();
		var format = axis?.Format ?? NumberFormat;
		var scale = axis?.Scale ?? Scale.Linear;

		if (scale == Scale.Linear && on.Any(s => series[s].Kind is SeriesKind.Area or SeriesKind.Bar && !series[s].Floats)) {
			found.Add(0);
		}

		var (map, values) = Fit(found, axis?.Min, axis?.Max, scale, axis?.Nice ?? true, axis?.TickCount);
		var baseline = scale == Scale.Log ? 0 : Math.Clamp(map(0), 0, 1);

		return (map, baseline, format, values.Select(value => new Tick(map(value), value.ToString(format, CultureInfo.CurrentCulture))).ToList());
	}

	// Bars share a slot in their category when they share a stack on the same axis.
	private static String Slot(SeriesBase<TItem> series, Int32 index) {
		return series.StackName is null ? $"\0{index}" : $"{series.Axis}\0{series.StackName}";
	}

	private static String Swatch(Int32 index, String? color) {
		return $"--bc-color:{color ?? $"var(--bc-series-{(index % Palette.Length) + 1}, {Palette[index % Palette.Length]})"}";
	}

	// A value axis over the values found, or over Min and Max where they are given. Nice rounds the ends outwards
	// whichever way they were set.
	private static (Func<Double, Double> Map, IReadOnlyList<Double> Ticks) Fit(IReadOnlyCollection<Double> values, Double? min, Double? max, Scale scale, Boolean nice, Int32? tickCount) {
		if (scale == Scale.Log) {
			var positive = values.Where(value => value > 0).ToList();
			var rounded = new LogScale(min ?? (positive.Count > 0 ? positive.Min() : 1), max ?? (positive.Count > 0 ? positive.Max() : 10), nice);
			var log = new LogScale(min ?? rounded.Min, max ?? rounded.Max, false);

			return (log.Map, log.Ticks());
		}

		// Nice rounds only the bounds found in the data; a Min or Max the developer gave is kept as given.
		var count = tickCount ?? 5;
		var extended = new LinearScale(min ?? (values.Count > 0 ? values.Min() : 0), max ?? (values.Count > 0 ? values.Max() : 1), nice, count);
		var linear = new LinearScale(min ?? extended.Min, max ?? extended.Max, false, count);

		return (linear.Map, linear.Ticks());
	}

	// Plot space runs 0..100 with Y growing downwards, as SVG draws it.
	private static Double Plot(Double position) {
		return Double.IsFinite(position) ? (1 - position) * 100 : Double.NaN;
	}

	private static String Duration(TimeSpan duration) {
		return $"{((Int32)duration.TotalMilliseconds).ToString(CultureInfo.InvariantCulture)}ms";
	}

	private static Boolean Morphable(String? from, String? to) {
		return !String.IsNullOrEmpty(from) && !String.IsNullOrEmpty(to) && from.Where(Char.IsLetter).SequenceEqual(to.Where(Char.IsLetter));
	}

	private static String? EdgeClass(Double position) {
		if (position < 0.01) {
			return "bc-start";
		}

		if (position > 0.99) {
			return "bc-end";
		}

		return null;
	}

	// A clickable target behaves as a button: focusable, pressed by a click, by Enter as it goes down and by Space as
	// it comes up. Anything else gets no handlers at all, so a chart nobody clicks costs the circuit nothing.
	private IReadOnlyDictionary<String, Object> Clicks(SeriesBase<TItem> series, TItem item) {
		if (!series.Clickable) {
			return NoClicks;
		}

		return new Dictionary<String, Object> {
			["tabindex"] = "0",
			["role"] = "button",
			["onclick"] = EventCallback.Factory.Create<MouseEventArgs>(this, () => {
				return series.OnClick.InvokeAsync(item);
			}),
			["onkeydown"] = EventCallback.Factory.Create<KeyboardEventArgs>(this, args => {
				return args.Key == "Enter" ? series.OnClick.InvokeAsync(item) : Task.CompletedTask;
			}),
			["onkeyup"] = EventCallback.Factory.Create<KeyboardEventArgs>(this, args => {
				return args.Key == " " ? series.OnClick.InvokeAsync(item) : Task.CompletedTask;
			}),
		};
	}

	// Records where an item's templated tooltip goes, if its series has one, and returns the ID that pairs the
	// tooltip with its target. The ID is a CSS identifier, so the rules that show it need no quotes.
	private static String? Tip(Shape shape, Int32 series, Int32 index, TItem item, String style) {
		if (shape.Series.Tooltip is null) {
			return null;
		}

		var id = $"bc-tip-{series}-{index}";

		shape.Tips.Add(new TipAnchor(id, item, style));

		return id;
	}

	// A point in a round chart's -50..50 space, as a fraction of the plot's shorter side, from its angle clockwise
	// from twelve o'clock and its distance from the centre.
	private static String Radial(Double degrees, Double distance) {
		var angle = degrees * Math.PI / 180;

		return $"--bc-x:{SvgNumber.Format(Math.Sin(angle) * distance / 100)};--bc-y:{SvgNumber.Format(-Math.Cos(angle) * distance / 100)}";
	}

	// One rule per tooltip shows it while its target is hovered or focused. :has() ties the two together inside the
	// plot, so no script is needed and several charts on a page do not show each other's.
	private static String TipRules(IEnumerable<Shape> shapes) {
		var rules = new StringBuilder();

		foreach (var tip in shapes.SelectMany(shape => shape.Tips)) {
			rules.Append($".bc-plot:has([data-bc-tip={tip.ID}]:hover,[data-bc-tip={tip.ID}]:focus-visible) .bc-tip[data-bc-for={tip.ID}]{{visibility:visible}}");
		}

		return rules.ToString();
	}

	private static String Percent(Double position) {
		return $"{SvgNumber.Format(position * 100)}%";
	}

	private sealed record Drawing(IReadOnlyList<Tick> XTicks, IReadOnlyList<Tick> YTicks, IReadOnlyList<Tick> RightTicks, String Grid, IReadOnlyList<Shape> Shapes, IReadOnlyList<Key> Keys, Boolean Empty, Boolean Animate, String Duration, Boolean Pie, Boolean Sideways, Boolean Radar);

	private sealed record Key(String Name, String Style);

	private sealed record Slice(TItem Item, String Path, String Name, String Style, String Title, String? TipID);

	private sealed record Tick(Double Position, String Label);

	// A bubble's Size is its stroke width: a zero-length round-capped stroke is a circle that stays round.
	private sealed record Marker(TItem Item, String Path, String Title, String? Size = null, String? TipID = null);

	// Across and Thickness place a bar in its category; Start and Length along the value axis, which runs up the
	// plot in a vertical chart and across it in a horizontal one.
	private sealed record Bar(Int32 Index, TItem Item, String Across, String Thickness, Double Start, Double Length, String Title, String? TipID);

	// Where a templated tooltip is shown, and the ID its target carries.
	private sealed record TipAnchor(String ID, TItem Item, String Style);

	private sealed class Shape {
		public SeriesBase<TItem> Series { get; init; } = null!;

		public String Name { get; init; } = String.Empty;

		public String Style { get; init; } = String.Empty;

		public String? Class { get; init; }

		public Boolean Animate { get; init; }

		public String Duration { get; init; } = String.Empty;

		public Boolean ShowMarkers { get; init; }

		public Int32 Version { get; set; }

		public String? Line { get; set; }

		public String? Area { get; set; }

		public List<Marker> Markers { get; } = [];

		public List<Bar> Bars { get; } = [];

		public List<Slice> Slices { get; } = [];

		public List<TipAnchor> Tips { get; } = [];
	}
}
