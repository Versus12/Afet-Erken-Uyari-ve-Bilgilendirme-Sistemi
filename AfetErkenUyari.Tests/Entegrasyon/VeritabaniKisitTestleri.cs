using AfetErkenUyari.Web.Business;
using AfetErkenUyari.Web.Data;
using AfetErkenUyari.Web.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace AfetErkenUyari.Tests.Entegrasyon;

/// <summary>
/// AI günlüğü doğrulaması için eklenen testler (Hafta 4, 6, 7, 9).
/// Veritabanı kısıtlarının (CHECK, UNIQUE, FK) iş katmanı atlansa bile yanlış veriyi reddettiği,
/// uyarı kaydının transaction ile geri alındığı ve abonelik sahiplik kuralı denenir.
/// Kısıt denemeleri ROLLBACK edilen bir transaction içindedir; veritabanında iz bırakmaz.
/// </summary>
[Collection("Veritabani")]
public class VeritabaniKisitTestleri(TestOrtami o)
{
    /// <summary>SQL'i bir transaction içinde çalıştırır, her durumda geri alır; kısıt hatası varsa SqlException fırlar.</summary>
    private void GeriAlinanSql(string sql)
    {
        o.Servis(sp =>
        {
            using var con = sp.GetRequiredService<VeritabaniBaglanti>().BaglantiAc();
            using var tr = con.BeginTransaction();
            try
            {
                using var cmd = new SqlCommand(sql, con, tr);
                cmd.Parameters.AddWithValue("@k", o.Vatandas.Id);
                cmd.Parameters.AddWithValue("@b", o.Bolge.BolgeId);
                cmd.ExecuteNonQuery();
            }
            finally
            {
                tr.Rollback();
            }
            return 0;
        });
    }

    [Theory]
    [InlineData("INSERT INTO dbo.Abonelikler (KullaniciId, BolgeId, BildirimKanali) VALUES (@k, @b, N'SMS')", "CK_Abonelikler_Kanal")]   // H9: SMS kaldırıldı
    [InlineData("INSERT INTO dbo.Abonelikler (KullaniciId, BolgeId, MinSeviye) VALUES (@k, @b, 5)", "CK_Abonelikler_MinSeviye")]
    [InlineData("INSERT INTO dbo.Abonelikler (KullaniciId, BolgeId) VALUES (@k, -1)", "FK_Abonelikler_Bolgeler")]
    [InlineData("INSERT INTO dbo.Bolgeler (Il, Ilce, BolgeAdi, RiskSeviyesi) VALUES (N'X', N'Y', N'X / Y', 9)", "CK_Bolgeler_Risk")]
    [InlineData("INSERT INTO dbo.Uyarilar (Baslik, Mesaj, AfetTuru, Seviye, YayinlayanId) VALUES (N'Başlık', N'Mesaj', N'Tsunami', 2, @k)", "CK_Uyarilar_AfetTuru")]
    [InlineData("INSERT INTO dbo.Uyarilar (Baslik, Mesaj, AfetTuru, Seviye, YayinTarihi, BitisTarihi, YayinlayanId) VALUES (N'B', N'M', N'Sel', 2, GETDATE(), DATEADD(DAY, -1, GETDATE()), @k)", "CK_Uyarilar_Tarih")]
    public void VeritabaniKisitiYanlisVeriyiReddeder(string sql, string kisitAdi)
    {
        var hata = Assert.Throws<SqlException>(() => GeriAlinanSql(sql));
        Assert.Contains(kisitAdi, hata.Message);
    }

    [Fact]
    public void AyniBolgeyeIkinciAbonelikUniqueKisitiylaReddedilir()
    {
        var hata = Assert.Throws<SqlException>(() => GeriAlinanSql(
            "INSERT INTO dbo.Abonelikler (KullaniciId, BolgeId) VALUES (@k, @b); INSERT INTO dbo.Abonelikler (KullaniciId, BolgeId) VALUES (@k, @b);"));
        Assert.Contains("UQ_Abonelikler_KullaniciBolge", hata.Message);
    }

    [Fact]
    public void UyariKaydindaHataOlursaTransactionHepsiniGeriAlir()
    {
        o.Servis(sp =>
        {
            string baslik = "Geri alma testi " + o.Ek;
            var uyari = new Uyari
            {
                Baslik = baslik, Mesaj = "Transaction testi", AfetTuru = "Sel", Seviye = 2,
                YayinTarihi = DateTime.Now, YayinlayanId = o.Yonetici.Id,
                BolgeIdleri = new List<int> { o.Bolge.BolgeId, -1 }   // ikinci bölge yok → FK hatası
            };
            Assert.Throws<SqlException>(() => sp.GetRequiredService<UyariRepository>().Ekle(uyari));

            using var con = sp.GetRequiredService<VeritabaniBaglanti>().BaglantiAc();
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Uyarilar WHERE Baslik = @b", con);
            cmd.Parameters.AddWithValue("@b", baslik);
            Assert.Equal(0, (int)cmd.ExecuteScalar()!);   // ilk INSERT de geri alındı, yarım kayıt yok
            return 0;
        });
    }

    [Fact]
    public void BaskasininAboneliginiDegistiremez()
    {
        o.Servis(sp =>
        {
            var m = sp.GetRequiredService<AbonelikManager>();
            m.AboneOl(o.Vatandas, o.Bolge.BolgeId, BildirimKanallari.Uygulama, 1);
            int id = m.Aboneliklerim(o.Vatandas).Single(a => a.BolgeId == o.Bolge.BolgeId).AbonelikId;
            try
            {
                // Yönetici bile başkasının aboneliğini değiştiremez / silemez (sahiplik kontrolü)
                Assert.Throws<YetkisizErisimHatasi>(() => m.TercihGuncelle(o.Yonetici, id, BildirimKanallari.Eposta, 4, true));
                Assert.Throws<YetkisizErisimHatasi>(() => m.AbonelikIptal(o.Yonetici, id));
                Assert.Throws<IsKuraliHatasi>(() => m.TercihGuncelle(o.Vatandas, id, "SMS", 1, true));   // geçersiz kanal
            }
            finally
            {
                m.AbonelikIptal(o.Vatandas, id);
            }
            return 0;
        });
    }
}
