namespace Blazorify.Charts;

/// <summary>
/// How a long line is reduced before it is drawn.
/// </summary>
public enum Decimation {
	/// <summary>
	/// Every point is drawn.
	/// </summary>
	None,

	/// <summary>
	/// Largest-Triangle-Three-Buckets: keeps the overall shape of the line, peaks included.
	/// </summary>
	Lttb,

	/// <summary>
	/// Keeps the first, lowest, highest and last point of each bucket, so no extreme is lost.
	/// </summary>
	MinMax,
}
