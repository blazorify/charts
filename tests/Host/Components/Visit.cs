using System;

namespace Blazorify.Charts.Tests.Host.Components;

/// <summary>
/// The visits of one day.
/// </summary>
public sealed record Visit(DateOnly Day, Int32 Count);
