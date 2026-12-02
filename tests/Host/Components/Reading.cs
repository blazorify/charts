using System;

namespace Blazorify.Charts.Tests.Host.Components;

/// <summary>
/// One timed sample, for a chart whose X axis is time.
/// </summary>
public sealed record Reading(DateTime At, Double Value);
