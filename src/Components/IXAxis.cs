using System;
using Blazorify.Charts.Core.Scales;

namespace Blazorify.Charts;

/// <summary>
/// What a chart reads from its X axis without knowing the axis's value type.
/// </summary>
internal interface IXAxis<TItem> {
	AxisKind Kind { get; }

	String? Format { get; }

	String? Title { get; }

	Double? Min { get; }

	Double? Max { get; }

	Boolean Nice { get; }

	Int32? TickCount { get; }

	Scale Scale { get; }

	TimeUnit FinestTick { get; }

	Object? Start { get; }

	Object? End { get; }

	Object? Read(TItem item);
}
