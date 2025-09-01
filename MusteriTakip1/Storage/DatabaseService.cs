// Path: MusteriTakip1/Storage/DatabaseService.cs
using System.IO;
using Microsoft.Maui.Storage;
using SQLite;
using MusteriTakip1.Models;

namespace MusteriTakip1.Storage;

public sealed class DatabaseService
{
    public SQLiteAsyncConnection Connection { get; }
    public string DbPath { get; }

    public DatabaseService()
    {
        DbPath = Path.Combine(FileSystem.AppDataDirectory, "musteri_takip.db3");
        Connection = new SQLiteAsyncConnection(DbPath);

        // Sadece projede kullanılan tabloları oluştur (Customer + Order).
        // MAUI başlangıcında deadlock yaşamamak için GetAwaiter().GetResult() kullanıyoruz.
        Connection.CreateTableAsync<Customer>().GetAwaiter().GetResult();
        Connection.CreateTableAsync<Order>().GetAwaiter().GetResult();
    }
}
