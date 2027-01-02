using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Net.Code.EpcQr.Playground.App>("#app");
await builder.Build().RunAsync();
