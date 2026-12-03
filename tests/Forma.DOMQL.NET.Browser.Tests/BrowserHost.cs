namespace Domql.Browser.Tests;

using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

using Microsoft.Playwright;

using Xunit;

/// <summary>
/// The host application, started as a process of its own on a port the system chooses, in the development environment that serves the packages' static assets from where they were built, and Chromium,
/// whose pages the checks open on it. Both end as the checks do.
/// </summary>
public sealed partial class BrowserHost : IAsyncLifetime
{
    private readonly Process _host = new();
    private IPlaywright? _playwright;

    /// <summary>The browser each check opens a page in.</summary>
    public IBrowser Browser { get; private set; } = default!;

    /// <summary>The address the host listens on.</summary>
    public Uri Address { get; private set; } = default!;

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        var assembly = typeof(BrowserHost).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(attribute => attribute.Key == "BrowserHost").Value!;
        var listening = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);

        _host.StartInfo = new ProcessStartInfo("dotnet", [Path.GetFullPath(assembly), "--urls", "http://127.0.0.1:0"])
        {
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(assembly))!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            Environment = { ["ASPNETCORE_ENVIRONMENT"] = "Development", ["DOTNET_NOLOGO"] = "1" },
        };
        _host.OutputDataReceived += (_, line) =>
        {
            if (line.Data is { } text && ListeningAt().Match(text) is { Success: true } match)
            {
                listening.TrySetResult(new Uri(match.Groups[1].Value));
            }
        };
        _host.ErrorDataReceived += (_, line) =>
        {
            if (line.Data is { } text)
            {
                Console.Error.WriteLine($"host: {text}");
            }
        };
        _host.Start();
        _host.BeginOutputReadLine();
        _host.BeginErrorReadLine();

        Address = await listening.Task.WaitAsync(TimeSpan.FromSeconds(60)).ConfigureAwait(false);
        _playwright = await Playwright.CreateAsync().ConfigureAwait(false);
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync().ConfigureAwait(false);
        }

        _playwright?.Dispose();

        if (!_host.HasExited)
        {
            _host.Kill(entireProcessTree: true);
            await _host.WaitForExitAsync().ConfigureAwait(false);
        }

        _host.Dispose();
    }

    [GeneratedRegex(@"Now listening on: (http://\S+)")]
    private static partial Regex ListeningAt();
}
