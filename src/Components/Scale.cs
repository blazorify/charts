namespace Blazorify.Charts;

/// <summary>
/// How values are spread along a value axis.
/// </summary>
public enum Scale {
	/// <summary>
	/// Equal steps for equal differences.
	/// </summary>
	Linear,

	/// <summary>
	/// Equal steps for equal ratios, one tick per power of ten. Zero and negative values are left out.
	/// </summary>
	Log,
}
