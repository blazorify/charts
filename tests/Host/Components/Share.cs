using System;

namespace Blazorify.Charts.Tests.Host.Components;

/// <summary>
/// One slice of the sample pie the browser tests draw.
/// </summary>
public sealed record Share(String Device, Double Visits);
