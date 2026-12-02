using System;
using System.Collections.Generic;

namespace Blazorify.Charts;

/// <summary>
/// The axes, grid, legend and series registered with one chart, in the order they were added.
/// </summary>
internal sealed class ChartParts {
	private readonly Action removed;

	public ChartParts(Action removed) {
		this.removed = removed;
	}

	public Object? XAxis { get; set; }

	public YAxis? YAxis { get; set; }

	public YAxis? RightYAxis { get; set; }

	public Grid? Grid { get; set; }

	public Legend? Legend { get; set; }

	public List<Object> Series { get; } = [];

	/// <summary>
	/// Redraws the chart after a part left it, since nothing else would.
	/// </summary>
	public void Removed() {
		this.removed();
	}

	public static ChartParts Require(ChartParts? parts, String component) {
		if (parts is null) {
			throw new InvalidOperationException($"{component} must be placed inside a Chart.");
		}

		return parts;
	}
}
