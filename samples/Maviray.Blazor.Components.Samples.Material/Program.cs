using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Samples.Material.Client.Services;
using Maviray.Blazor.Components.Samples.Material.Components;
using _Imports = Maviray.Blazor.Components.Samples.Material.Client._Imports;

namespace Maviray.Blazor.Components.Samples.Material;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveWebAssemblyComponents();

        // Configure Maviray components
        builder.Services.AddMaviComponents();

        builder.Services.AddScoped<ICircuitStateService, SampleCircuitStateService>();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseWebAssemblyDebugging();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseHttpsRedirection();

        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies(typeof(_Imports).Assembly);

        app.Run();
    }
}