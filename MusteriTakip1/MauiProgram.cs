using CommunityToolkit.Maui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Extensions.Http;
using Polly.Retry;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace MusteriTakip1;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit() // Toolkit (Popup vb.) için
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // ---- Logging ----
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
#if DEBUG
        builder.Logging.AddDebug();
#endif

        // 1) Genel amaçlı HttpClient
        builder.Services
            .AddHttpClient("default", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.Clear();
                client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MusteriTakip1", "1.0"));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                MaxConnectionsPerServer = 10
            })
            .AddPolicyHandler(GetRetryPolicy());

        // 2) Posta kodu servisi için typed HttpClient (ctor: HttpClient, ILogger)
        builder.Services
            .AddHttpClient<MusteriTakip1.Services.IPostcodeLookupService, MusteriTakip1.Services.PdkAddressService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.Clear();
                client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MusteriTakip1", "1.0"));
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                MaxConnectionsPerServer = 10
            })
            .AddPolicyHandler(GetRetryPolicy());

        // ----------------------------
        // DI – Repositories & Services
        // ----------------------------
        builder.Services.AddSingleton<Storage.DatabaseService>();
        builder.Services.AddSingleton<MusteriTakip1.Services.INotifier, MusteriTakip1.Services.Notifier>();

#if DEBUG
        builder.Services.AddScoped<MusteriTakip1.Services.ICustomerRepository, MusteriTakip1.Services.CustomerRepository>();
        builder.Services.AddScoped<MusteriTakip1.Services.IOrderRepository, MusteriTakip1.Services.OrderRepository>();
        builder.Services.AddScoped<MusteriTakip1.Services.IStockRepository, MusteriTakip1.Services.StockRepository>();
#else
        builder.Services.AddScoped<MusteriTakip1.Services.ICustomerRepository, MusteriTakip1.Services.CustomerRepositorySqlite>();
        builder.Services.AddScoped<MusteriTakip1.Services.IOrderRepository, MusteriTakip1.Services.OrderRepositorySqlite>();
        builder.Services.AddScoped<MusteriTakip1.Services.IStockRepository, MusteriTakip1.Services.StockRepositorySqlite>();
#endif

        // (İsteğe bağlı) Normalize/delege servisi
        builder.Services.AddScoped<MusteriTakip1.Services.PostcodeLookupService>();

        // ----------------------------
        // DI – Shell & Sayfalar
        // ----------------------------
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<MusteriTakip1.Pages.LoginPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.MainMenuPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.NewCustomerPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.OrdersPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.OrderFormPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.OrderDetailPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.StockPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.DashboardPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.DiagnosticsPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.FinanceReportPage>();
        builder.Services.AddTransient<MusteriTakip1.Pages.UrunKataloguPage>(); // ürün kataloğu

        var app = builder.Build();

        // ServiceProvider'ı statik yardımcıya ver
        Services.ServiceHelper.Initialize(app.Services);

        return app;
    }

    // CA1859: Performans için dönüş tipini AsyncRetryPolicy<HttpResponseMessage> yap
    private static AsyncRetryPolicy<HttpResponseMessage> GetRetryPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError() // 5xx, 408 ve HttpRequestException
            .OrResult(r => r.StatusCode == HttpStatusCode.TooManyRequests) // 429
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt =>
                {
                    // üstel backoff + jitter
                    var backoff = TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * 200);
                    var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 300));
                    return backoff + jitter;
                },
                onRetry: (outcome, delay, attempt, context) =>
                {
#if DEBUG
                    System.Diagnostics.Debug.WriteLine(
                        $"[Retry] attempt={attempt}, delay={delay.TotalMilliseconds}ms, status={(int?)outcome.Result?.StatusCode}");
#endif
                });
}
