using System;

namespace Blazorify.Charts.Tests.Host.Components;

/// <summary>
/// One month of the sample data the browser tests draw.
/// </summary>
public sealed record Sale(String Month, Double Revenue, Double Orders);
