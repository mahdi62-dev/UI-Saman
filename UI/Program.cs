using System.Diagnostics;
using DAL;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components.Server;
using Serilog;
using Serilog.Debugging;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer;
using Stimulsoft.Base;
using UI.APK;
using UI.Components;

var builder = WebApplication.CreateBuilder(args);

// ───── Razor Components + Interactive Server ─────
// ✅ فقط همین — نه AddServerSideBlazor جداگانه
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        // ✅ Circuit: مدت نگه‌داری بعد از disconnect
        options.RootComponents.MaxJSRootComponents = 100;
    });

// ───── Circuit Options (روش صحیح در Blazor 8) ─────
builder.Services.Configure<CircuitOptions>(options =>
{
    // کاربر تا 30 دقیقه می‌تواند برگردد بدون از دست دادن state
    options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(30);

    // حداکثر Circuit های disconnect شده در حافظه
    options.DisconnectedCircuitMaxRetained = 300;

    // timeout برای JS Interop
    options.JSInteropDefaultCallTimeout = TimeSpan.FromSeconds(60);

    // حداکثر render batch buffer
    options.MaxBufferedUnacknowledgedRenderBatches = 20;

    // جزئیات خطا در Development
    options.DetailedErrors = builder.Environment.IsDevelopment();
});

// ───── DevExpress ─────
builder.Services.AddDevExpressBlazor(options =>
{
    options.BootstrapVersion = BootstrapVersion.v5;
    options.SizeMode = SizeMode.Small;
});

builder.Services.AddMvc();

// ───── App Services ─────
builder.Services.AddScoped<AppDataState>();
builder.Services.AddScoped<UIVal>();
builder.Services.AddBlazorDownloadFile();

// ───── فشرده‌سازی Response ─────
builder.Services.AddResponseCompression(opts =>
{
    opts.MimeTypes = new[] { "application/octet-stream" };
});

// ───── SignalR بهینه (از طریق AddSignalR که Blazor از آن استفاده می‌کند) ─────
// ✅ این بعد از AddRazorComponents باید باشد
builder.Services.AddSignalR(options =>
{
    options.KeepAliveInterval      = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval  = TimeSpan.FromSeconds(120);
    options.MaximumReceiveMessageSize = 10 * 1024 * 1024; // 10MB
});

// ───── Connection String ─────
var appID        = builder.Configuration["SamanSet:SamanApp:AppID"]!;
var serverName   = builder.Configuration["SamanSet:SamanApp:ServerName"]!;
var serverPortal = builder.Configuration["SamanSet:SamanApp:ServerPortalName"]!;
CSet.SetCon(serverName, appID, serverPortal);

// ───── Serilog ─────
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore.SignalR", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore.Http.Connections", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(restrictedToMinimumLevel: LogEventLevel.Warning)
    .WriteTo.MSSqlServer(
        restrictedToMinimumLevel: LogEventLevel.Warning,
        connectionString: CSet.cnStringLog,
        sinkOptions: new MSSqlServerSinkOptions
        {
            TableName          = "LogEvents",
            AutoCreateSqlTable = true,
            BatchPostingLimit  = 50
        })
    .CreateLogger();

Log.Information("Application started");
builder.Host.UseSerilog();
SelfLog.Enable(msg => Debug.WriteLine(msg));

// ───── Report Viewer ─────
builder.Services.AddDevExpressServerSideBlazorReportViewer();

// ───── Stimulsoft License ─────
// لایسنس باید در همه محیط‌ها (Development/Production) و قبل از اجرای گزارش ست شود؛
// وگرنه Viewer پیغام Trial نمایش می‌دهد حتی اگر خطای ImageSharp حل شده باشد.
StiLicense.Key =
    "6vJhGtLLLz2GNviWmUTrhSqnOItdDwjBylQzQcAOiHkgpgFGkUl79uxVs8X+uspx6K+tqdtOB5G1S6PFPRrlVNvMUiSiNYl724EZbrUAWwAYHlGLRbvxMviMExTh2l9xZJ2xc4K1z3ZVudRpQpuDdFq+fe0wKXSKlB6okl0hUd2ikQHfyzsAN8fJltqvGRa5LI8BFkA/f7tffwK6jzW5xYYhHxQpU3hy4fmKo/BSg6yKAoUq3yMZTG6tWeKnWcI6ftCDxEHd30EjMISNn1LCdLN0/4YmedTjM7x+0dMiI2Qif/yI+y8gmdbostOE8S2ZjrpKsgxVv2AAZPdzHEkzYSzx81RHDzZBhKRZc5mwWAmXsWBFRQol9PdSQ8BZYLqvJ4Jzrcrext+t1ZD7HE1RZPLPAqErO9eo+7Zn9Cvu5O73+b9dxhE2sRyAv9Tl1lV2WqMezWRsO55Q3LntawkPq0HvBkd9f8uVuq9zk7VKegetCDLb0wszBAs1mjWzN+ACVHiPVKIk94/QlCkj31dWCg8YTrT5btsKcLibxog7pv1+2e4yocZKWsposmcJbgG0";

var app = builder.Build();

// ───── Middleware ─────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", true);
    app.UseHsts();
}

app.UseResponseCompression();
app.UseStaticFiles();
app.UseAntiforgery();

// ─────────────────────────────────────────────────────
// ✅ MapRazorComponents — بدون MapBlazorHub جداگانه
// در Blazor 8 Web App، MapBlazorHub خودکار است
// ─────────────────────────────────────────────────────
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapControllers();
app.MapGet("/healthz", () => Results.Ok("OK"));

app.Run();
