using Microsoft.AspNetCore.ResponseCompression;
using MudBlazor.Services;
using dashboard_sc;
using dashboard_sc.Services;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using dashboard_sc.Components;
using dashboard_sc.Models;

class Program
{
    public static IConfigurationRoot ConfigurationRoot { get; set; } = null!;

    private class ThreadIdEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(
                "ThreadID", Environment.CurrentManagedThreadId.ToString("D4")));
        }
    }

    static void Main(string[] args)
    {
        MainAsync(args).GetAwaiter().GetResult();
    }

    static async Task MainAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        ConfigurationRoot = builder.Configuration;

        Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "log"));

        Environment.SetEnvironmentVariable("BASEDIR", AppContext.BaseDirectory);

        builder.Host.UseSystemd();

        builder.Host.UseSerilog();
        //builder.Logging.AddSerilog();

        Log.Logger = new LoggerConfiguration()
            .Enrich.With(new ThreadIdEnricher())
            .WriteTo.Console()
            .ReadFrom.Configuration(configuration: ConfigurationRoot)
            .CreateLogger();

        Log.Information("Starting up!");

        Log.Information("Logging enabled");

        Log.Information(AppContext.BaseDirectory);

        builder.WebHost.UseUrls();

        builder.WebHost.ConfigureKestrel(serverOptions =>
        {
            var port = ConfigurationRoot.GetValue<int>("Port");

            serverOptions.Listen(IPAddress.Loopback, port);

            foreach (var item in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (!item.Description.Contains("virtual", StringComparison.OrdinalIgnoreCase) &&
                    item.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    item.OperationalStatus == OperationalStatus.Up)
                {
                    foreach (var ip in item.GetIPProperties().UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            var macAddress = item.GetPhysicalAddress();

                            serverOptions.Listen(ip.Address, port);
                        }
                    }
                }
            }

        });

        builder.WebHost.UseStaticWebAssets();

        builder.Services.AddHttpClient();

        builder.Services.AddRazorPages();
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        //builder.Services.AddServerSideBlazor();
        builder.Services.AddMudServices();

        // Add services to manage API controller
        builder.Services.AddControllers();

        builder.Services.AddCors();

        builder.Services.AddScoped<LayoutService>();


        builder.Services.AddSingleton<MyEventService>();

        builder.Services.AddHostedService<TelemetryWorker>();

        builder.Services.AddSingleton<TelemetryService>();

        builder.Services.AddSignalR();

        builder.Services.AddResponseCompression(opts =>
        {
            opts.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
                ["application/octet-stream"]);
        });


        var app = builder.Build();

        // workaround for [Violation] Permissions policy violation: unload is not allowed in this document.
        app.Use(async (context, next) =>
        {
            context.Response.Headers.Append("Permissions-Policy", "unload=*");
            await next();
        });

        if (!app.Environment.IsDevelopment()) // response compression currently conflicts with dotnet watch browser reload
        {
            app.UseResponseCompression();
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

        app.MapStaticAssets();

        app.UseRouting();

        // global cors policy
        app.UseCors(x => x
            .AllowAnyMethod()
            .AllowAnyHeader()
            .SetIsOriginAllowed(origin => true) // allow any origin
            .AllowCredentials()); // allow credentials

        app.MapControllers();

        //app.MapBlazorHub();

        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.MapRazorPages();

        app.Lifetime.ApplicationStopped.Register(OnShutdown);
        app.Lifetime.ApplicationStopping.Register(OnShutdown);
        
        await app.RunAsync();
    }

    static void OnShutdown()
    {
        #if !DEBUG
        OnShutdownAsync().GetAwaiter().GetResult();
        #endif
        Log.Information("Shutdown");

    }

    #if !DEBUG
    static async Task OnShutdownAsync()
    {
        if (MyImageService._browser != null)
        {
            foreach (var page in await MyImageService._browser.PagesAsync())
            {
                await page.CloseAsync();
            }
            await MyImageService._browser.CloseAsync();
            MyImageService._browser = null;
        }
    }
    #endif
}
