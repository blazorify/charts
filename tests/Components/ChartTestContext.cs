using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Blazorify.Charts.Tests.Components;

/// <summary>
/// A bUnit context with the library registered and an English culture, so labels are predictable.
/// </summary>
public abstract class ChartTestContext : BunitContext {
	private readonly CultureInfo culture = CultureInfo.CurrentCulture;

	protected ChartTestContext() {
		this.Services.AddBlazorifyCharts();
		CultureInfo.CurrentCulture = new CultureInfo("en-US");
	}

	protected override void Dispose(bool disposing) {
		CultureInfo.CurrentCulture = this.culture;
		base.Dispose(disposing);
	}

	public sealed record Row(string Label, double? A, double? B = null);

	public sealed record Point(double X, double Y);

	public sealed record Share(string Label, double? Desktop, double? Mobile, double? Tablet);

	public sealed record Day(DateTime Date, int Value);

	public sealed record Blob(double X, double? Y, double? Size);
}
