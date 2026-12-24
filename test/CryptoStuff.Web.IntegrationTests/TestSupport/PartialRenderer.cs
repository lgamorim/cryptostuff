using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Web.IntegrationTests.TestSupport;

/// <summary>Renders a partial view on its own, for what no page of the app shows yet.</summary>
internal static class PartialRenderer
{
    /// <summary>The markup the view at <paramref name="path"/>, from its project's root, writes for <paramref name="model"/>.</summary>
    public static async Task<string> RenderAsync<TModel>(IServiceProvider services, string path, TModel model)
    {
        await using var scope = services.CreateAsyncScope();
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var view = scope.ServiceProvider.GetRequiredService<IRazorViewEngine>()
            .GetView(executingFilePath: null, path, isMainPage: false)
            .EnsureSuccessful(originalLocations: [])
            .View;
        var viewData = new ViewDataDictionary<TModel>(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = model };
        var tempData = new TempDataDictionary(httpContext, scope.ServiceProvider.GetRequiredService<ITempDataProvider>());

        await using var markup = new StringWriter();
        // `!` is safe: a successful result holds its view.
        await view!.RenderAsync(
            new ViewContext(actionContext, view, viewData, tempData, markup, new HtmlHelperOptions()));
        return markup.ToString();
    }
}
