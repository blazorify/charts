namespace Blazorify.Charts;

/// <summary>
/// Which side of the plot a <see cref="YAxis"/> stands on, and which of the two a series is scaled by.
/// </summary>
public enum AxisSide {
	/// <summary>
	/// Left of the plot. Every series uses it unless it says otherwise, and the grid follows it.
	/// </summary>
	Left,

	/// <summary>
	/// Right of the plot, for series on a different scale, such as orders beside revenue.
	/// </summary>
	Right,
}
