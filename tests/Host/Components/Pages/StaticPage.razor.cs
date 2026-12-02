using System.Collections.Generic;

namespace Blazorify.Charts.Tests.Host.Components.Pages;

/// <summary>
/// A chart rendered statically, with no circuit, to prove it draws without interactivity or JavaScript.
/// </summary>
public partial class StaticPage {
	private IReadOnlyList<Sale> Sales { get; } = [new("Jan", 20, 4), new("Feb", 50, 6), new("Mar", 30, 8), new("Apr", 80, 5)];
}
