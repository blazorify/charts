using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazorify.Charts;

/// <summary>
/// Renders its content after the components before it have rendered.
/// </summary>
/// <remarks>
/// Axes and series register with the chart when they initialise, which happens while the chart's own markup is
/// being diffed. Drawing inside this component waits for them, so the first render, static ones included, is
/// already complete.
/// </remarks>
internal sealed class Defer : ComponentBase {
	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder builder) {
		builder.AddContent(0, this.ChildContent);
	}
}
