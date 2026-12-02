using System;
using System.Collections.Generic;

namespace Blazorify.Charts;

/// <summary>
/// What the chart needs from a pie series without knowing its value type.
/// </summary>
internal interface IPieSeries<TItem> {
	Double Hole { get; }

	// The slice paths drawn last, and the ones the current draw animates from.
	IReadOnlyList<String>? LastSlices { get; set; }

	IReadOnlyList<String>? SlicesFrom { get; set; }

	String? ReadLabel(TItem item);
}
