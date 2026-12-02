using System;
using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// A chart over a time axis, whose long labels sit on both edges of the plot.
/// </summary>
public partial class TimePage {
	private IReadOnlyList<Reading> Readings { get; } = [new(new(2026, 1, 1, 9, 17, 0), 3), new(new(2026, 1, 1, 9, 17, 45), 5), new(new(2026, 1, 1, 9, 18, 30), 4)];
}
