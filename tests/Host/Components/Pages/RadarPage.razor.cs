using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// Two people's skills on four spokes, in a plot far wider than tall.
/// </summary>
public partial class RadarPage {
	private IReadOnlyList<Skill> Skills { get; } = [new("Speed", 10, 4), new("Power", 6, 8), new("Range", 8, 5), new("Cost", 4, 9)];
}
