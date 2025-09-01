// Path: Services/ServiceHelper.cs
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Text.Json;

namespace MusteriTakip1.Services;

public static class ServiceHelper
{
    private static IServiceProvider? _services;

    /// <summary>Projede tekrarlı JsonSerializerOptions oluşturmayı önlemek için ortak ayar.</summary>
    public static readonly JsonSerializerOptions JsonIndentedOptions = new()
    {
        // Var olan JSON sözleşmesini bozmayalım: isimlendirme varsayılan kalsın.
        // Sadece okunabilirlik için girintili yazalım.
        WriteIndented = true
    };

    /// <summary>Uygulama başlarken DI kökünü veriyoruz.</summary>
    public static void Initialize(IServiceProvider services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>Tür güvenli çözümleme.</summary>
    public static T GetService<T>() where T : notnull
    {
        if (_services is null)
            throw new InvalidOperationException("ServiceHelper.Initialize(...) çağrılmadan servis isteniyor.");
        return _services.GetRequiredService<T>();
    }

    /// <summary>Türü çalışma anında verilen servis çözümleme.</summary>
    public static object? GetService(Type serviceType)
    {
        if (_services is null)
            throw new InvalidOperationException("ServiceHelper.Initialize(...) çağrılmadan servis isteniyor.");
        return _services.GetService(serviceType);
    }
}
