using AfetErkenUyari.Web.Business;
using AfetErkenUyari.Web.Data;
using AfetErkenUyari.Web.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace AfetErkenUyari.Tests.Entegrasyon;

/// <summary>
/// Entegrasyon testlerinin ortak ortamı (Hafta 13).
/// - Web uygulamasını bellekte başlatır (WebApplicationFactory; gerçek port açılmaz).
/// - Gerçek veritabanında (appsettings.json → AfetDB) KENDİNE AİT test verisi oluşturur:
///   bir test bölgesi, bir test vatandaşı, bir test yöneticisi. Adları "tst_" ile başlar.
/// - Testler bitince oluşturduğu her şeyi siler (Dispose). Gerçek kullanıcı ve uyarılara dokunmaz.
/// Şifreler her çalıştırmada rastgele üretilir; hiçbir yerde saklanmaz.
/// </summary>
public sealed class TestOrtami : IDisposable
{
    public WebApplicationFactory<Program> Fabrika { get; } = new();

    public string Ek { get; } = Guid.NewGuid().ToString("N")[..8];
    public string Sifre { get; } = "Ts" + Guid.NewGuid().ToString("N")[..10] + "9a";

    public Bolge Bolge { get; private set; } = null!;
    public AktifKullanici Vatandas { get; private set; } = null!;
    public AktifKullanici Yonetici { get; private set; } = null!;

    public TestOrtami()
    {
        using var kapsam = Fabrika.Services.CreateScope();
        var sp = kapsam.ServiceProvider;

        // Veritabanı yoksa testlerin neden başarısız olduğu açıkça yazılsın.
        try { using var con = sp.GetRequiredService<VeritabaniBaglanti>().BaglantiAc(); }
        catch (SqlException ex)
        {
            throw new InvalidOperationException("Entegrasyon testleri için SQL Server ve AfetBilgilendirme veritabanı gerekir: " + ex.Message, ex);
        }

        Bolge = new Bolge { Il = "TestIl", Ilce = "Ilce" + Ek, BolgeAdi = "TestIl / Ilce" + Ek, RiskSeviyesi = 3, Enlem = 38.9m, Boylam = 40.5m };
        Bolge.BolgeId = sp.GetRequiredService<BolgeRepository>().Ekle(Bolge);

        var kimlik = sp.GetRequiredService<KimlikDogrulamaManager>();
        var v = kimlik.KayitOl("tst_v" + Ek, $"tst_v{Ek}@ornek.test", Sifre, Sifre);
        var y = kimlik.KayitOl("tst_y" + Ek, $"tst_y{Ek}@ornek.test", Sifre, Sifre);
        Sql(sp, "UPDATE dbo.Kullanicilar SET Rol = N'Yonetici' WHERE Id = @id", y.Id);   // kayıt ekranı hep Vatandaş verir

        Vatandas = new AktifKullanici(v.Id, v.KullaniciAdi, Roller.Vatandas);
        Yonetici = new AktifKullanici(y.Id, y.KullaniciAdi, Roller.Yonetici);
    }

    /// <summary>Kapsamlı (scoped) bir servisi çalıştırır.</summary>
    public T Servis<T>(Func<IServiceProvider, T> islem)
    {
        using var kapsam = Fabrika.Services.CreateScope();
        return islem(kapsam.ServiceProvider);
    }

    public void Dispose()
    {
        try
        {
            using var kapsam = Fabrika.Services.CreateScope();
            var sp = kapsam.ServiceProvider;
            // Sıra önemli: yabancı anahtarlar (uyarı → yayınlayan, bölge → abonelik/uyarı).
            Sql(sp, "DELETE FROM dbo.Uyarilar WHERE YayinlayanId IN (@a, @b)", Vatandas?.Id ?? 0, Yonetici?.Id ?? 0);
            Sql(sp, "DELETE FROM dbo.YapayZekaKayitlari WHERE KullaniciId IN (@a, @b)", Vatandas?.Id ?? 0, Yonetici?.Id ?? 0);
            Sql(sp, "DELETE FROM dbo.Kullanicilar WHERE Id IN (@a, @b)", Vatandas?.Id ?? 0, Yonetici?.Id ?? 0);   // abonelikler CASCADE
            Sql(sp, "DELETE FROM dbo.Bolgeler WHERE BolgeId = @a", Bolge?.BolgeId ?? 0);
        }
        finally
        {
            Fabrika.Dispose();
        }
    }

    public static int Sql(IServiceProvider sp, string sql, params int[] degerler)
    {
        using var con = sp.GetRequiredService<VeritabaniBaglanti>().BaglantiAc();
        using var cmd = new SqlCommand(sql, con);
        string[] adlar = { "@id", "@a", "@b" };
        foreach (var ad in adlar.Where(sql.Contains))
            cmd.Parameters.AddWithValue(ad, ad == "@b" ? degerler[1] : degerler[0]);
        return cmd.ExecuteNonQuery();
    }
}

[CollectionDefinition("Veritabani")]
public class VeritabaniKoleksiyonu : ICollectionFixture<TestOrtami> { }
