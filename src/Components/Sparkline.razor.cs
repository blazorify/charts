using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Blazorify.Charts.Core.Data;
using Blazorify.Charts.Core.Geometry;
using Blazorify.Charts.Core.Scales;
using Blazorify.Charts.Options;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;

namespace Blazorify.Charts;

/// <summary>
/// A small line without axes, as wide as its container, for a trend in a table cell or a stat tile.
/// </summary>
/// <remarks>
/// The line takes the text colour of where it sits unless <see cref="Color"/> or <c>--bc-color</c> says
/// otherwise. A flat series is drawn in the middle rather than along the bottom.
/// </remarks>
public partial class Sparkline {
	private readonly BlazorifyChartsOptions options;
	private Int32 version;
	private String? lastLine;
	private String? lastArea;
	private String? lineFrom;
	private String? areaFrom;

	/// <summary>
	/// Creates a sparkline that takes its animation defaults from the library options.
	/// </summary>
	public Sparkline(IOptions<BlazorifyChartsOptions> options) {
		this.options = options.Value;
	}

	/// <summary>
	/// The values, oldest first. NaN leaves a gap.
	/// </summary>
	[Parameter]
	public IEnumerable<Double>? Values { get; set; }

	/// <summary>
	/// The value at the bottom, instead of the lowest value.
	/// </summary>
	[Parameter]
	public Double? Min { get; set; }

	/// <summary>
	/// The value at the top, instead of the highest value.
	/// </summary>
	[Parameter]
	public Double? Max { get; set; }

	/// <summary>
	/// Whether the space under the line is filled.
	/// </summary>
	[Parameter]
	public Boolean Area { get; set; }

	/// <summary>
	/// How the line travels between values.
	/// </summary>
	[Parameter]
	public Curve Curve { get; set; } = Curve.Rounded;

	/// <summary>
	/// Any CSS colour, instead of the surrounding text colour.
	/// </summary>
	[Parameter]
	public String? Color { get; set; }

	/// <summary>
	/// The height, as any CSS length. Defaults to <c>2rem</c>, or <c>--bc-height</c> where the site sets it.
	/// </summary>
	[Parameter]
	public String? Height { get; set; }

	/// <summary>
	/// The accessible name, read out by screen readers.
	/// </summary>
	[Parameter]
	public String? Title { get; set; }

	/// <summary>
	/// Whether the first draw and new values animate, instead of the library option.
	/// </summary>
	[Parameter]
	public Boolean? Animate { get; set; }

	/// <summary>
	/// How long animations run, instead of the library option.
	/// </summary>
	[Parameter]
	public TimeSpan? AnimationDuration { get; set; }

	/// <summary>
	/// Attributes for the SVG element, such as <c>class</c>, <c>style</c> or <c>id</c>.
	/// </summary>
	[Parameter(CaptureUnmatchedValues = true)]
	public IReadOnlyDictionary<String, Object>? AdditionalAttributes { get; set; }

	private String RootClass {
		get {
			return this.AdditionalAttributes is not null && this.AdditionalAttributes.TryGetValue("class", out var value) ? $"bc-sparkline {value}" : "bc-sparkline";
		}
	}

	private String RootStyle {
		get {
			var style = $"{(this.Color is null ? null : $"--bc-color:{this.Color};")}{(this.Height is null ? null : $"--bc-height:{this.Height};")}";

			return this.AdditionalAttributes is not null && this.AdditionalAttributes.TryGetValue("style", out var value) ? $"{style}{value}" : style;
		}
	}

	private Drawing Draw() {
		var values = this.Values?.ToList() ?? [];
		var finite = values.Where(Double.IsFinite).ToList();
		var animate = this.Animate ?? this.options.EnableAnimations;
		var duration = $"{((Int32)(this.AnimationDuration ?? this.options.AnimationDuration).TotalMilliseconds).ToString(CultureInfo.InvariantCulture)}ms";

		if (finite.Count == 0) {
			return new Drawing(String.Empty, null, animate, duration);
		}

		var scale = new LinearScale(this.Min ?? finite.Min(), this.Max ?? finite.Max(), nice: false);
		var step = values.Count > 1 ? 100.0 / (values.Count - 1) : 0;
		var points = values.Select((value, i) => new PlotPoint(values.Count > 1 ? i * step : 50, Double.IsFinite(value) ? (1 - scale.Map(value)) * 100 : Double.NaN)).ToList();
		var line = PathBuilder.Line(points, this.Curve);
		var area = this.Area ? PathBuilder.Area(points, [.. points.Select(point => new PlotPoint(point.X, point.IsGap ? Double.NaN : 100))], this.Curve) : null;

		if (line != this.lastLine || area != this.lastArea) {
			this.lineFrom = Morphable(this.lastLine, line) ? this.lastLine : null;
			this.areaFrom = Morphable(this.lastArea, area) ? this.lastArea : null;
			this.lastLine = line;
			this.lastArea = area;
			this.version++;
		}

		return new Drawing(line, area, animate, duration);
	}

	private static Boolean Morphable(String? from, String? to) {
		return !String.IsNullOrEmpty(from) && !String.IsNullOrEmpty(to) && from.Where(Char.IsLetter).SequenceEqual(to.Where(Char.IsLetter));
	}

	private sealed record Drawing(String Line, String? Area, Boolean Animate, String Duration);
}
