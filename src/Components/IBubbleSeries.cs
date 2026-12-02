using System;

namespace Blazorify.Charts;

/// <summary>
/// What the chart needs from a bubble series without knowing its size type.
/// </summary>
internal interface IBubbleSeries<TItem> {
	Double Radius { get; }

	Double ReadSize(TItem item);
}
