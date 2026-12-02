using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Charts.Tests.Browser;

/// <summary>
/// Runs the test host on a free port and a Playwright browser of each engine against it.
/// </summary>
/// <remarks>
/// The host runs as its own process from its build output, in Development, so the library's static web assets
/// (the scoped CSS bundle and the script) are served from the project reference as an app would get them.
/// </remarks>
public sealed class HostFixture : IAsyncLifetime {
	private readonly Dictionary<string, IBrowser> browsers = [];
	private Process? host;
	private IPlaywright? playwright;

	public string BaseUrl { get; private set; } = string.Empty;

	public async Task InitializeAsync() {
		var exit = Microsoft.Playwright.Program.Main(["install", "chromium", "firefox", "webkit"]);

		if (exit != 0) {
			throw new InvalidOperationException($"Installing the Playwright browsers failed with exit code {exit}.");
		}

		var output = new DirectoryInfo(AppContext.BaseDirectory);
		var path = Path.Combine(output.Parent!.Parent!.Parent!.Parent!.FullName, "Host", "bin", output.Parent.Name, output.Name, "Blazorify.Charts.Tests.Host.dll");
		var port = FreePort();

		this.BaseUrl = $"http://127.0.0.1:{port}";
		this.host = Process.Start(new ProcessStartInfo("dotnet", [path, "--urls", this.BaseUrl]) {
			WorkingDirectory = Path.GetDirectoryName(path)!,
			Environment = { ["ASPNETCORE_ENVIRONMENT"] = "Development" },
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		})!;
		this.host.BeginOutputReadLine();
		this.host.BeginErrorReadLine();

		using var client = new HttpClient();

		for (var attempt = 0; ; attempt++) {
			try {
				(await client.GetAsync($"{this.BaseUrl}/static")).EnsureSuccessStatusCode();
				break;
			} catch (HttpRequestException) when (attempt < 100) {
				await Task.Delay(200);
			}
		}

		this.playwright = await Playwright.CreateAsync();
	}

	public async Task<IBrowser> Browser(string engine) {
		if (!this.browsers.TryGetValue(engine, out var browser)) {
			browser = await this.playwright![engine].LaunchAsync();
			this.browsers[engine] = browser;
		}

		return browser;
	}

	public async Task DisposeAsync() {
		foreach (var browser in this.browsers.Values) {
			await browser.CloseAsync();
		}

		this.playwright?.Dispose();

		if (this.host is not null && !this.host.HasExited) {
			this.host.Kill(entireProcessTree: true);
			await this.host.WaitForExitAsync();
		}
	}

	private static int FreePort() {
		using var listener = new TcpListener(IPAddress.Loopback, 0);

		listener.Start();

		return ((IPEndPoint)listener.LocalEndpoint).Port;
	}
}
