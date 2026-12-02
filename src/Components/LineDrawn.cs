using System;

namespace Blazorify.Charts;

/// <summary>
/// What a line drew on its last render.
/// </summary>
/// <param name="Points">The points drawn, after decimation.</param>
/// <param name="PathLength">The length of the SVG path data in characters, which is roughly what it costs to send.</param>
public sealed record LineDrawn(Int32 Points, Int32 PathLength);
