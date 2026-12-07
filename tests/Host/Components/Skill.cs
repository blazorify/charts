using System;

namespace Blazorify.Charts.Tests.Host.Components;

/// <summary>
/// One spoke of the radar the browser tests draw.
/// </summary>
public sealed record Skill(String Name, Double Alice, Double Bob);
