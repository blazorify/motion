using Blazorify.Motion.Tests.Client.Pages;
using Blazorify.Motion.Tests.Host.Components;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();
builder.Services.AddBlazorifyMotion();

var app = builder.Build();

// The site also answers under a folder, as an app that is not at the root of its domain does.
app.UsePathBase("/sub");
app.UseRouting();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode().AddInteractiveWebAssemblyRenderMode().AddAdditionalAssemblies(typeof(WebAssemblyPage).Assembly);

app.Run();
