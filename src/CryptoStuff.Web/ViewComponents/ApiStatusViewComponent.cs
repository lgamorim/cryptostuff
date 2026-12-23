using CryptoStuff.Web.ApiClient;
using Microsoft.AspNetCore.Mvc;

namespace CryptoStuff.Web.ViewComponents;

/// <summary>The line in every page's rail that says whether the API is ready.</summary>
public sealed class ApiStatusViewComponent(ApiReadinessProbe probe) : ViewComponent
{
    /// <summary>Asks the API and renders what it said.</summary>
    public async Task<IViewComponentResult> InvokeAsync() => View(await probe.CheckAsync(HttpContext.RequestAborted));
}
