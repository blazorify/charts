using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Charts.Tests.Browser;

/// <summary>
/// What only a real browser shows: layout, hit testing and SVG animation, in Chromium, Firefox and WebKit, the
/// engines behind the browsers the library supports.
/// </summary>
public sealed class ChartBrowserTests : IClassFixture<HostFixture> {
	private readonly HostFixture host;

	public ChartBrowserTests(HostFixture host) {
		this.host = host;
	}

	/// <summary>
	/// A statically rendered chart is complete with JavaScript off: the line, bars and labels are there, and each
	/// label sits on its tick. Static rendering is a render mode any consumer may choose.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task StaticChart_DrawsWithoutJavaScript(string engine) {
		var page = await this.Open(engine, "/static", new() { JavaScriptEnabled = false });

		var line = await Box(page, "path.bc-line");
		var plot = await Box(page, ".bc-plot");

		Assert.True(line.Width > 300, $"The line is {line.Width}px wide.");
		Assert.Equal(4, await page.Locator("rect.bc-bar").CountAsync());
		Assert.Equal(plot.Y, Middle(await Box(page, ".bc-y-labels > span >> text='80'")), 1.5);
		Assert.Equal(Centre(await Box(page, "path.bc-marker >> nth=1")), Centre(await Box(page, ".bc-x-labels > span >> text='Feb'")), 1.5);
	}

	/// <summary>
	/// A right axis puts its labels and title beside the plot's right edge, each label level with its tick, and
	/// the line it scales reaches the top where its value is the axis's maximum.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task RightAxis_LabelsSitRightOfThePlot(string engine) {
		var page = await this.Open(engine, "/axes", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");
		var eight = await Box(page, ".bc-y-labels.bc-right > span >> text='8'");
		var zero = await Box(page, ".bc-y-labels.bc-right > span >> text='0'");
		var title = await Box(page, ".bc-y-title.bc-right");

		Assert.True(eight.X >= plot.X + plot.Width, $"The label starts at {eight.X}px, the plot ends at {plot.X + plot.Width}px.");
		Assert.True(title.X >= eight.X + eight.Width, $"The title starts at {title.X}px, the labels end at {eight.X + eight.Width}px.");
		Assert.Equal(plot.Y, Middle(eight), 1.5);
		Assert.Equal(plot.Y + plot.Height, Middle(zero), 1.5);
		Assert.Equal(plot.Y, Middle(await Box(page, "path.bc-marker >> nth=2")), 1.5);
	}

	/// <summary>
	/// Labels stay on their ticks when the chart is narrow, as on a phone, because they are placed by percentage
	/// and never measured.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task NarrowChart_KeepsLabelsOnTheirTicks(string engine) {
		var page = await this.Open(engine, "/static", new() { JavaScriptEnabled = false, ViewportSize = new() { Width = 360, Height = 700 } });

		var plot = await Box(page, ".bc-plot");

		Assert.True(plot.Width < 300, $"The plot is {plot.Width}px wide.");
		Assert.Equal(Centre(await Box(page, "path.bc-marker >> nth=3")), Centre(await Box(page, ".bc-x-labels > span >> text='Apr'")), 1.5);
		Assert.Equal(plot.Y + plot.Height, Middle(await Box(page, ".bc-y-labels > span >> text='0'")), 1.5);
	}

	/// <summary>
	/// The first and last labels of an axis stay inside the chart, where centring them on the plot's edges would
	/// hang half of each outside it.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task EdgeLabels_StayInsideTheChart(string engine) {
		var page = await this.Open(engine, "/time", new() { JavaScriptEnabled = false });

		var chart = await Box(page, "#timeline");
		var first = await Box(page, "#timeline .bc-x-labels > span >> nth=0");
		var last = await Box(page, "#timeline .bc-x-labels > span >> nth=-1");

		// Half a pixel of slack for engines that lay text out on sub-pixel boundaries.
		Assert.True(first.X >= chart.X - 0.5, $"The first label starts at {first.X}px, the chart at {chart.X}px.");
		Assert.True(last.X + last.Width <= chart.X + chart.Width + 0.5, $"The last label ends at {last.X + last.Width}px, the chart at {chart.X + chart.Width}px.");
	}

	/// <summary>
	/// Shown X labels keep a clear gap between them, even beside an edge label pulled inwards, whatever the font. A
	/// 20rem chart over ninety seconds once printed 09:17:00 over 09:17:15, and on CI's fonts 09:17:30 ran into
	/// 09:17:45; two labels with no gap read as one.
	/// </summary>
	[Theory]
	[InlineData("chromium", "0.75rem")]
	[InlineData("chromium", "0.9rem")]
	[InlineData("firefox", "0.75rem")]
	[InlineData("firefox", "0.9rem")]
	[InlineData("webkit", "0.75rem")]
	[InlineData("webkit", "0.9rem")]
	public async Task XLabels_KeepAGap(string engine, string fontSize) {
		// JavaScript stays on: Playwright adds the style tag by script.
		var page = await this.Open(engine, "/time", new());

		await page.AddStyleTagAsync(new() { Content = $"#timeline {{ --bc-font-size: {fontSize}; }}" });

		var shown = await page.EvalOnSelectorAllAsync<double[][]>("#timeline .bc-x-labels > span", """
			spans => spans.map(span => {
				const range = document.createRange();
				range.selectNodeContents(span);
				return [span.getBoundingClientRect(), range.getBoundingClientRect()];
			})
				// A hidden label sits on a clipped second line; Firefox lets the top of its text box reach over the clip.
				.filter(([span, text]) => (text.top + text.bottom) / 2 < span.bottom)
				.map(([, text]) => [text.left, text.right])
			""");

		Assert.True(shown.Length >= 2, $"Only {shown.Length} labels are shown.");

		for (var i = 1; i < shown.Length; i++) {
			Assert.True(shown[i][0] - shown[i - 1][1] >= MinLabelGap, $"Label {i} starts {shown[i][0] - shown[i - 1][1]}px after label {i - 1} ends.");
		}
	}

	/// <summary>
	/// On a phone, a label that does not fit is left out whole and the rest keep their gap. A week of "Mon 14",
	/// "Tue 15" once printed "Mon 14Tue", the label broken at its space, and longer dates printed over each other.
	/// </summary>
	[Theory]
	[InlineData("chromium", "#week")]
	[InlineData("chromium", "#long-week")]
	[InlineData("firefox", "#week")]
	[InlineData("firefox", "#long-week")]
	[InlineData("webkit", "#week")]
	[InlineData("webkit", "#long-week")]
	public async Task XLabels_OnAPhone_LeaveOutWhatDoesNotFit(string engine, string chart) {
		var page = await this.Open(engine, "/week", new() { ViewportSize = new() { Width = 390, Height = 844 } });

		var labels = await Labels(page, chart);
		var shown = labels.Where(label => label.ShownLines > 0).ToList();

		Assert.All(shown, label => Assert.True(label.ShownLines == label.Lines, $"Only part of \"{label.Text}\" is shown."));
		Assert.InRange(shown.Count, 2, 6);

		for (var i = 1; i < shown.Count; i++) {
			Assert.True(shown[i].Left - shown[i - 1].Right >= MinLabelGap, $"\"{shown[i].Text}\" starts {shown[i].Left - shown[i - 1].Right}px after \"{shown[i - 1].Text}\" ends.");
		}
	}

	/// <summary>
	/// With a desktop's width there is room for all seven days, so none is left out.
	/// </summary>
	[Theory]
	[InlineData("chromium", "#week")]
	[InlineData("chromium", "#long-week")]
	[InlineData("firefox", "#week")]
	[InlineData("firefox", "#long-week")]
	[InlineData("webkit", "#week")]
	[InlineData("webkit", "#long-week")]
	public async Task XLabels_OnADesktop_AreAllShown(string engine, string chart) {
		var page = await this.Open(engine, "/week", new() { ViewportSize = new() { Width = 1600, Height = 900 } });

		var labels = await Labels(page, chart);

		Assert.Equal(7, labels.Count);
		Assert.All(labels, label => Assert.True(label.Lines == 1 && label.ShownLines == 1, $"\"{label.Text}\" is not shown whole."));
	}

	/// <summary>
	/// The site's CSS sets the palette and the font, and a series' Color parameter wins over the palette.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task SiteCss_SetsColoursAndFont_ColorParameterWins(string engine) {
		var page = await this.Open(engine, "/static", new() { ReducedMotion = ReducedMotion.Reduce });

		await page.AddStyleTagAsync(new() { Content = ":root { --bc-series-1: rgb(1, 2, 3); --bc-series-2: rgb(4, 5, 6); --bc-font-family: monospace; }" });

		Assert.Equal("rgb(1, 2, 3)", await page.EvalOnSelectorAsync<string>("path.bc-line", "e => getComputedStyle(e).stroke"));
		Assert.Equal("rgb(10, 20, 30)", await page.EvalOnSelectorAsync<string>("rect.bc-bar", "e => getComputedStyle(e).fill"));
		Assert.Equal("monospace", await page.EvalOnSelectorAsync<string>(".bc-x-labels > span", "e => getComputedStyle(e).fontFamily"));
	}

	/// <summary>
	/// A pie stays round in a chart far wider than it is tall, filling the plot's height.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Pie_IsRound(string engine) {
		var page = await this.Open(engine, "/pie", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");
		var (x, y) = (Centre(plot), Middle(plot));

		Assert.True(plot.Width > plot.Height * 1.5, $"The plot is {plot.Width}px by {plot.Height}px.");

		foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) {
			Assert.Equal(plot.Height / 2, await Radius(page, x, y, dx, dy), 1.5);
		}
	}

	/// <summary>
	/// A slice is filled solid to its middle, with no seam where its two halves meet.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Pie_SlicesAreSolid(string engine) {
		var page = await this.Open(engine, "/pie", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");

		// Desktop's middle is three o'clock; halfway through the ring is where a seam would show.
		Assert.Equal("78,121,167", await ColourAt(page, Centre(plot) + (plot.Height * 0.375), Middle(plot)));
	}

	/// <summary>
	/// Pointing into a slice hits that slice, whose title names it with its value and share; the doughnut's hole
	/// hits nothing.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Pie_SliceIsWhatThePointerHits(string engine) {
		var page = await this.Open(engine, "/pie", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");
		var (x, y, radius) = (Centre(plot), Middle(plot), plot.Height / 2);

		// Desktop runs from twelve to six o'clock, so three o'clock at three quarters of the radius is inside it.
		Assert.Equal("Desktop: 50 (50%)", await TitleAt(page, x + (radius * 0.75), y));
		Assert.Equal("Tablet: 20 (20%)", await TitleAt(page, x - (radius * 0.4), y - (radius * 0.7)));
		Assert.Null(await TitleAt(page, x, y));
	}

	/// <summary>
	/// The pie grows from its centre on first draw.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Pie_FirstDraw_GrowsFromTheCentre(string engine) {
		var page = await this.Open(engine, "/pie", new());
		var plot = await Box(page, ".bc-plot");

		await page.WaitForTimeoutAsync(400);

		var early = await Radius(page, Centre(plot), Middle(plot), 1, 0);

		await page.WaitForTimeoutAsync(2200);

		var final = await Radius(page, Centre(plot), Middle(plot), 1, 0);

		Assert.True(early < final * 0.9, $"Early {early}px, final {final}px.");
	}

	/// <summary>
	/// In a horizontal chart each category label sits level with its bar, and the value labels run along the bottom
	/// from the plot's left edge to its right.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Horizontal_LabelsSitOnTheirBars(string engine) {
		var page = await this.Open(engine, "/horizontal", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");
		var march = await Box(page, "rect.bc-bar >> nth=2");
		var zero = await Box(page, ".bc-x-labels > span >> nth=0");
		var hundred = await Box(page, ".bc-x-labels > span >> nth=-1");

		Assert.Equal(Middle(march), Middle(await Box(page, ".bc-y-labels > span >> text='Mar'")), 1.5);
		Assert.Equal(plot.X + (plot.Width * 0.3), march.X + march.Width, 1.5);
		Assert.Equal(plot.X, zero.X, 1.5);
		Assert.Equal(plot.X + plot.Width, hundred.X + hundred.Width, 1.5);
		Assert.True(zero.Y > plot.Y + plot.Height, "The value labels are below the plot.");
	}

	/// <summary>
	/// A horizontal chart's bars grow from the left edge on first draw.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Horizontal_FirstDraw_GrowsFromTheLeft(string engine) {
		var page = await this.Open(engine, "/horizontal", new());
		var plot = await Box(page, ".bc-plot");

		await page.WaitForTimeoutAsync(400);

		var early = await Box(page, "rect.bc-bar >> nth=3");

		await page.WaitForTimeoutAsync(2200);

		var final = await Box(page, "rect.bc-bar >> nth=3");

		Assert.True(early.Width < final.Width * 0.9, $"Early {early.Width}px, final {final.Width}px.");
		Assert.Equal(plot.X, early.X, 1.5);
	}

	/// <summary>
	/// Markers are round 7px dots although the plot is stretched to any aspect ratio, where a circle would become
	/// an ellipse. Measured on a screenshot, since engines disagree on the bounding box and the hit area of a
	/// non-scaling stroke: the width and height of the coloured pixels, with everything else hidden.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Markers_AreRoundDots(string engine) {
		var page = await this.Open(engine, "/static", new() { ReducedMotion = ReducedMotion.Reduce });

		await page.AddStyleTagAsync(new() { Content = ".bc-line, .bc-grid, .bc-axis-line, rect { visibility: hidden }" });

		var marker = await Box(page, "path.bc-marker >> nth=0");
		var png = await page.ScreenshotAsync(new() { Clip = new() { X = Centre(marker) - 10, Y = Middle(marker) - 10, Width = 20, Height = 20 } });
		var size = await page.EvaluateAsync<int[]>(Extent, $"data:image/png;base64,{Convert.ToBase64String(png)}");

		Assert.InRange(size[0], 6, 8);
		Assert.InRange(size[1], 6, 8);
		Assert.True(Math.Abs(size[0] - size[1]) <= 1, $"The dot is {size[0]}px wide and {size[1]}px tall.");
	}

	/// <summary>
	/// The point under the pointer is the marker carrying the tooltip, so hovering shows the value.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Marker_IsWhatThePointerHits(string engine) {
		var page = await this.Open(engine, "/static", new() { ReducedMotion = ReducedMotion.Reduce });

		var marker = await Box(page, "path.bc-marker >> nth=2");

		Assert.Equal("Revenue · Mar: 30", await TitleAt(page, Centre(marker), Middle(marker)));
	}

	/// <summary>
	/// Each scatter dot sits where its values meet and is what the pointer hits there, two dots at one X included.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Scatter_DotIsWhatThePointerHits(string engine) {
		var page = await this.Open(engine, "/scatter", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");
		var x = plot.X + (plot.Width * 0.25);

		Assert.Equal("Points · 25: 75", await TitleAt(page, x, plot.Y + (plot.Height * 0.25)));
		Assert.Equal("Points · 25: 25", await TitleAt(page, x, plot.Y + (plot.Height * 0.75)));
		Assert.Null(await TitleAt(page, x, plot.Y + (plot.Height * 0.5)));
	}

	/// <summary>
	/// A bubble is a circle of MaxRadius in a plot far wider than tall, and pointing into it shows its tooltip.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Bubble_IsRoundAtMaxRadius(string engine) {
		var page = await this.Open(engine, "/bubble", new() { ReducedMotion = ReducedMotion.Reduce });

		await page.AddStyleTagAsync(new() { Content = ".bc-grid, .bc-axis-line { visibility: hidden }" });

		var plot = await Box(page, ".bc-plot");
		var (x, y) = (Centre(plot), Middle(plot));
		var png = await page.ScreenshotAsync(new() { Clip = new() { X = x - 30, Y = y - 30, Width = 60, Height = 60 } });
		var size = await page.EvaluateAsync<int[]>(Extent, $"data:image/png;base64,{Convert.ToBase64String(png)}");

		Assert.True(plot.Width > plot.Height * 1.5, $"The plot is {plot.Width}px by {plot.Height}px.");
		Assert.InRange(size[0], 38, 42);
		Assert.InRange(size[1], 38, 42);
		Assert.Equal("Blobs · 50: 50 (Size 100)", await TitleAt(page, x + 15, y));
	}

	/// <summary>
	/// A radar stays round in a plot far wider than tall: its spoke labels sit as far right of the centre as above
	/// it, and the point at the top of the scale is what the pointer hits there.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Radar_IsRoundAndItsPointsAreHit(string engine) {
		var page = await this.Open(engine, "/radar", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");
		var (x, y) = (Centre(plot), Middle(plot));
		var top = await Box(page, ".bc-spoke >> text='Speed'");
		var right = await Box(page, ".bc-spoke >> text='Power'");

		Assert.True(plot.Width > plot.Height * 1.5, $"The plot is {plot.Width}px by {plot.Height}px.");
		Assert.Equal(y - Middle(top), Centre(right) - x, 1.5);
		Assert.Equal(plot.Height * 0.45, y - Middle(top), 1.5);
		Assert.Equal("Alice · Speed: 10", await TitleAt(page, x, y - (plot.Height * 0.38)));
	}

	/// <summary>
	/// An earlier series' point inside a later series' filled area still shows its own tooltip: Alice's Power of 6
	/// lies under Bob's area, which reaches 8 there. On blazorify.local such points showed no tooltip at all.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task Radar_PointUnderALaterAreaShowsItsTooltip(string engine) {
		var page = await this.Open(engine, "/radar", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");

		Assert.Equal("Alice · Power: 6", await TitleAt(page, Centre(plot) + (plot.Height * 0.38 * 0.6), Middle(plot)));
	}

	/// <summary>
	/// A polar area's slices reach as far as their values in a plot far wider than tall: pointing inside a slice's
	/// radius hits it, and just beyond a shorter slice's edge hits nothing.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task PolarArea_RadiusShowsTheValue(string engine) {
		var page = await this.Open(engine, "/polar", new() { ReducedMotion = ReducedMotion.Reduce });

		var plot = await Box(page, ".bc-plot");
		var (x, y, side) = (Centre(plot), Middle(plot), plot.Height);
		var diagonal = Math.Sqrt(0.5);

		Assert.True(plot.Width > plot.Height * 1.5, $"The plot is {plot.Width}px by {plot.Height}px.");
		Assert.Equal("Search: 10", await TitleAt(page, x + (side * 0.3 * diagonal), y - (side * 0.3 * diagonal)));
		Assert.Equal("Social: 5", await TitleAt(page, x + (side * 0.15 * diagonal), y + (side * 0.15 * diagonal)));
		Assert.Null(await TitleAt(page, x + (side * 0.25 * diagonal), y + (side * 0.25 * diagonal)));
	}

	/// <summary>
	/// The ring labels sit over the first slice, yet pointing at one still hits the slice and shows its tooltip.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task PolarArea_SliceUnderARingLabelShowsItsTooltip(string engine) {
		var page = await this.Open(engine, "/polar", new() { ReducedMotion = ReducedMotion.Reduce });

		var label = await Box(page, ".bc-ring >> text='4'");

		Assert.Equal("Search: 10", await TitleAt(page, Centre(label), Middle(label)));
	}

	/// <summary>
	/// The first draw grows from the baseline: early on the line is still low, and later it is at full height.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task FirstDraw_GrowsFromTheBaseline(string engine) {
		var page = await this.Open(engine, "/static", new());

		await page.WaitForTimeoutAsync(400);

		var early = await Box(page, "path.bc-line");

		await page.WaitForTimeoutAsync(2200);

		var final = await Box(page, "path.bc-line");

		Assert.True(early.Height < final.Height * 0.9, $"Early {early.Height}px, final {final.Height}px.");
	}

	/// <summary>
	/// With reduced motion asked for, the chart is drawn at its final size straight away.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task ReducedMotion_DrawsAtOnce(string engine) {
		var page = await this.Open(engine, "/static", new() { ReducedMotion = ReducedMotion.Reduce });

		await page.WaitForTimeoutAsync(400);

		var early = await Box(page, "path.bc-line");

		await page.WaitForTimeoutAsync(2200);

		var final = await Box(page, "path.bc-line");

		Assert.Equal(final.Height, early.Height, 1);
	}

	/// <summary>
	/// New data on a Blazor Server circuit morphs the line and grows the bars, rather than jumping to the end.
	/// </summary>
	[Theory]
	[InlineData("chromium")]
	[InlineData("firefox")]
	[InlineData("webkit")]
	public async Task DataChange_AnimatesToTheNewValues(string engine) {
		var errors = new List<string>();
		var page = await this.Open(engine, "/interactive", new());

		page.Console += (_, message) => {
			if (message.Type == "error") {
				errors.Add(message.Text);
			}
		};

		await page.WaitForTimeoutAsync(2500);

		var before = await page.GetAttributeAsync("path.bc-line", "d");

		// The circuit may still be connecting; the button sets fixed data, so pressing it again is harmless.
		for (var attempt = 0; await page.GetAttributeAsync("path.bc-line", "d") == before; attempt++) {
			Assert.True(attempt < 20, "The data never changed.");
			await page.ClickAsync("#next");
			await page.WaitForTimeoutAsync(250);
		}

		await page.WaitForTimeoutAsync(300);

		var line = await Box(page, "path.bc-line");
		var bar = await Box(page, "rect.bc-bar >> nth=0");

		await page.WaitForTimeoutAsync(2500);

		var finalLine = await Box(page, "path.bc-line");
		var finalBar = await Box(page, "rect.bc-bar >> nth=0");

		Assert.True(line.Y > finalLine.Y + 10, $"Line top mid-way {line.Y}px, final {finalLine.Y}px.");
		Assert.True(bar.Height < finalBar.Height * 0.9, $"Bar mid-way {bar.Height}px, final {finalBar.Height}px.");
		Assert.Empty(errors);
	}

	private async Task<IPage> Open(string engine, string path, BrowserNewContextOptions options) {
		var browser = await this.host.Browser(engine);
		var context = await browser.NewContextAsync(options);
		var page = await context.NewPageAsync();

		await page.GotoAsync($"{this.host.BaseUrl}{path}");

		return page;
	}

	// The stylesheet's default gap between X labels is 0.5rem, 8px.
	private const double MinLabelGap = 8;

	// Each X label with where its text lies, on how many lines, and how many of those are not clipped away. Firefox
	// lets the top of a clipped line reach over the clip, so a line counts by its middle.
	private static async Task<List<Label>> Labels(IPage page, string chart) {
		var labels = await page.EvalOnSelectorAllAsync<Label[]>($"{chart} .bc-x-labels > span", """
			spans => spans.map(span => {
				const range = document.createRange();
				range.selectNodeContents(span);
				const box = range.getBoundingClientRect();
				const lines = [...new Set([...range.getClientRects()].map(line => (line.top + line.bottom) / 2))];
				const shown = lines.filter(middle => middle < span.getBoundingClientRect().bottom);
				return { text: span.textContent, left: box.left, right: box.right, lines: lines.length, shownLines: shown.length };
			})
			""");

		return [.. labels];
	}

	private static async Task<LocatorBoundingBoxResult> Box(IPage page, string selector) {
		var box = await page.Locator(selector).BoundingBoxAsync();

		Assert.NotNull(box);

		return box;
	}

	private const string Extent = """
		async source => {
			const image = new Image();
			image.src = source;
			await image.decode();
			const canvas = document.createElement('canvas');
			[canvas.width, canvas.height] = [image.width, image.height];
			const context = canvas.getContext('2d');
			context.drawImage(image, 0, 0);
			const data = context.getImageData(0, 0, image.width, image.height).data;
			const xs = [], ys = [];
			for (let y = 0; y < image.height; y++) {
				for (let x = 0; x < image.width; x++) {
					const i = (y * image.width + x) * 4;
					if (data[i] + data[i + 1] + data[i + 2] < 600) {
						xs.push(x);
						ys.push(y);
					}
				}
			}
			return [Math.max(...xs) - Math.min(...xs) + 1, Math.max(...ys) - Math.min(...ys) + 1];
		}
		""";

	// How far from a centre, in one direction, the outermost point that hits a slice lies: a pie's radius measured
	// by hit testing, since engines size the bounding box of an arc differently.
	private static async Task<double> Radius(IPage page, double x, double y, int dx, int dy) {
		return await page.EvaluateAsync<double>(
			"""
			({ x, y, dx, dy }) => {
				for (let distance = 400; distance > 0; distance -= 0.5) {
					if (document.elementFromPoint(x + (dx * distance), y + (dy * distance))?.closest('.bc-slice')) {
						return distance;
					}
				}
				return 0;
			}
			""",
			new { x, y, dx, dy }
		);
	}

	// The colour of the pixel at a point, read from a screenshot.
	private static async Task<string> ColourAt(IPage page, double x, double y) {
		var png = await page.ScreenshotAsync(new() { Clip = new() { X = (float)x, Y = (float)y, Width = 1, Height = 1 } });

		return await page.EvaluateAsync<string>(
			"""
			async source => {
				const image = new Image();
				image.src = source;
				await image.decode();
				const canvas = document.createElement('canvas');
				[canvas.width, canvas.height] = [image.width, image.height];
				const context = canvas.getContext('2d');
				context.drawImage(image, 0, 0);
				return [...context.getImageData(0, 0, 1, 1).data.slice(0, 3)].join(',');
			}
			""",
			$"data:image/png;base64,{Convert.ToBase64String(png)}"
		);
	}

	private static async Task<string?> TitleAt(IPage page, double x, double y) {
		return await page.EvaluateAsync<string?>(
			"point => document.elementFromPoint(point.x, point.y)?.closest('path, rect')?.querySelector('title')?.textContent ?? null",
			new { x, y }
		);
	}

	private static float Centre(LocatorBoundingBoxResult box) {
		return box.X + (box.Width / 2);
	}

	private static float Middle(LocatorBoundingBoxResult box) {
		return box.Y + (box.Height / 2);
	}

	private sealed class Label {
		public string Text { get; set; } = string.Empty;

		public double Left { get; set; }

		public double Right { get; set; }

		public int Lines { get; set; }

		public int ShownLines { get; set; }
	}
}
