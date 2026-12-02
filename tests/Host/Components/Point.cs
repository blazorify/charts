using System;

namespace Blazorify.Charts.Tests.Host.Components;

/// <summary>
/// One point of the scatter the browser tests draw.
/// </summary>
public sealed record Point(Double X, Double Y);
