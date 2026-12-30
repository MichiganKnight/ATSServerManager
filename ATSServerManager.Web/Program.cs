using System.Net;
using System.Text.Json.Serialization;
using ATSServerManager.Core.Interfaces;
using ATSServerManager.Core.Options;
using ATSServerManager.Infrastructure.Processes;
using ATSServerManager.Infrastructure.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddSignalR();

builder.Services.Configure<AtsServerOptions>(builder.Configuration.GetSection(AtsServerOptions.SectionName));

builder.Services.AddSingleton<IServerEnvironmentService, ServerEnvironmentService>();

builder.Services.AddSingleton<ServerProcessLocator>();
builder.Services.AddSingleton<ServerHostService>();

builder.Services.AddSingleton<IServerHostService>(provider => provider.GetRequiredService<ServerHostService>());
builder.Services.AddHostedService<ServerHostService>(provider => provider.GetRequiredService<ServerHostService>());

WebApplication app = builder.Build();

app.Use(async (context, next) =>
{
    IPAddress? remoteAddress = context.Connection.RemoteIpAddress;

    if (remoteAddress is null || !IPAddress.IsLoopback(remoteAddress))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        return;
    }

    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}


if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();