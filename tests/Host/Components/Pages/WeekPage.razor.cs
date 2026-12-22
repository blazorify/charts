using System;
using System.Collections.Generic;
using System.Linq;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// Charts over the seven days of a week, whose labels hold spaces and crowd a phone's width.
/// </summary>
public partial class WeekPage {
	private IReadOnlyList<Visit> Visits { get; } = Enumerable.Range(0, 7).Select(day => new Visit(new(2026, 12, 14 + day), 3 + (day % 3))).ToList();
}
