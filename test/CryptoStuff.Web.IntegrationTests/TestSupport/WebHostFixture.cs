using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Playwright;

[assembly: AssemblyFixture(typeof(WebHostFixture))]

namespace CryptoStuff.Web.IntegrationTests.TestSupport;

/// <summary>
/// The web host on a real local port, and a Chromium to open it with, shared
/// by every test in the assembly: both are slow to start and hold no state a
/// test could leave behind, since each test opens a browser context of its own.
/// </summary>
public sealed class WebHostFixture : IAsyncLifetime
{
    /// <summary>The viewport height, in CSS pixels, of every page opened.</summary>
    public const int ViewportHeight = 812;

    private readonly WebApplicationFactory<Program> _factory = new();
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    /// <summary>The running host's services.</summary>
    public IServiceProvider Services => _factory.Services;

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        // Port 0 takes any free one, so a run never meets a port in use.
        _factory.UseKestrel(0);
        _factory.StartServer();
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync();
    }

    /// <summary>
    /// Opens a blank page of the given width in a context of its own. The
    /// phone width emulates a phone, which lays a page out at that width only
    /// if the page asks for it with its viewport <c>meta</c> element.
    /// </summary>
    public async Task<IPage> NewPageAsync(int width)
    {
        // `!` is safe: xunit awaits InitializeAsync before any test runs.
        var context = await _browser!.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = _factory.ClientOptions.BaseAddress.ToString(),
            ViewportSize = new ViewportSize { Width = width, Height = ViewportHeight },
            IsMobile = width == Widths.Phone,
            HasTouch = width == Widths.Phone,
        });
        return await context.NewPageAsync();
    }

    /// <summary>Opens a page of the app at the given width, ready to be measured.</summary>
    public async Task<IPage> OpenAsync(string path, int width)
    {
        var page = await NewPageAsync(width);
        await GoToAsync(page, path);
        return page;
    }

    /// <summary>Takes an open page to a path of the app, and fails unless it answers successfully.</summary>
    public static async Task GoToAsync(IPage page, string path)
    {
        var response = await page.GotoAsync(path);

        // `!` is safe: only a navigation within the same document has no response.
        response!.Ok.Should().BeTrue($"{path} answered {response.Status}");

        // The page loads without waiting for its font, and a page measured in
        // the fallback says nothing about the one a user sees.
        await page.EvaluateAsync("async () => { await document.fonts.ready; }");
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
        await _factory.DisposeAsync();
    }
}
