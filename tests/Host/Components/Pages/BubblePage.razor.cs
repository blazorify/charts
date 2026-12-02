using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// One big bubble in the middle of a plot far wider than tall, and a small one in a corner.
/// </summary>
public partial class BubblePage {
	private IReadOnlyList<Blob> Blobs { get; } = [new(50, 50, 100), new(10, 10, 1)];
}
