using JSopX.Vpn.Shared.Services;
using JSopX.Vpn.Web.Client.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Add device-specific services used by the JSopX.Vpn.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

builder.Services.AddScoped<IVpnService, VpnService>();



await builder.Build().RunAsync();
