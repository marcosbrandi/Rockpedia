using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using Rockpedia.Web;
using Rockpedia.Web.Catalog;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The Web container reverse-proxies /api to the API container.
// Keeping the browser client same-origin avoids environment-specific
// API URLs and removes the need for a permissive CORS policy.
builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    Timeout = TimeSpan.FromSeconds(30)
});

builder.Services.AddScoped(_ => new DashboardLiveUpdates(
    new HttpClient
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
        Timeout = Timeout.InfiniteTimeSpan
    }));

builder.Services.AddMudServices();
builder.Services.AddScoped<CatalogApiClient>();
builder.Services.AddScoped<AdminActions>();
builder.Services.AddScoped<CatalogPermissions>();

await builder.Build().RunAsync();
