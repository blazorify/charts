using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// A doughnut in a chart much wider than it is tall, rendered statically.
/// </summary>
public partial class PiePage {
	private IReadOnlyList<Share> Shares { get; } = [new("Desktop", 50), new("Mobile", 30), new("Tablet", 20)];
}
