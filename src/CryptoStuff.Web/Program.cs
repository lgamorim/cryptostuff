using CryptoStuff.Web.ApiClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddCryptoStuffApiClient(builder.Configuration);

var app = builder.Build();

// A reverse proxy serving the web UI under a path (`/ui`), forwarding requests
// with that prefix still on, is met by setting PathBase to it, as in the API:
// pages and files then answer beneath it, and every link the pages write
// carries it. Left empty, as by default, UsePathBase adds nothing.
app.UsePathBase(app.Configuration["PathBase"]);

app.MapStaticAssets();
app.MapRazorPages();

await app.RunAsync();
