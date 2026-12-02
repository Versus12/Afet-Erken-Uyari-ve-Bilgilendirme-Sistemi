using System.Text;
using AfetErkenUyari.Web.Business;
using AfetErkenUyari.Web.Entities;

namespace AfetErkenUyari.Tests.Birim;

/// <summary>Hafta 12 metrik mantığı (IstatistikHesap, IstatistikManager.Hesapla) ve CSV dışa aktarma.</summary>
public class IstatistikHesapTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 2, 15, 30, 0);

    // ------------------------------------------------------------------ Yüzde / ortalama

    [Fact]
    public void Yuzde_PaydaSifirsa_NullDoner_YaniYuzdeSifirGosterilmez()
    {
        Assert.Null(IstatistikHesap.Yuzde(0, 0));
    }

    [Theory]
    [InlineData(1, 3, 33.3)]
    [InlineData(2, 3, 66.7)]
    [InlineData(5, 5, 100)]
    [InlineData(0, 7, 0)]
    public void Yuzde_BirOndalikBasamagaYuvarlanir(int pay, int payda, double beklenen)
    {
        Assert.Equal(beklenen, IstatistikHesap.Yuzde(pay, payda));
    }

    [Fact]
    public void Yuzde_NegatifSayidaHataVerir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IstatistikHesap.Yuzde(-1, 5));
    }

    [Fact]
    public void Ortalama_ElemanYoksaNull()
    {
        Assert.Null(IstatistikHesap.Ortalama(0, 0));
        Assert.Equal(1.4, IstatistikHesap.Ortalama(10, 7));
    }

    // ------------------------------------------------------------------ Dönem

    [Fact]
    public void DonemBaslangici_Son7Gun_BugunDahilYediTakvimGunu()
    {
        Assert.Equal(new DateTime(2026, 11, 26), IstatistikHesap.DonemBaslangici(7, Simdi));
    }

    [Fact]
    public void DonemBaslangici_TumZamanlarIcinNull()
    {
        Assert.Null(IstatistikHesap.DonemBaslangici(0, Simdi));
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(1)]
    [InlineData(10000)]
    public void DonemBaslangici_ListedeOlmayanDonemReddedilir(int gun)
    {
        Assert.Throws<IsKuraliHatasi>(() => IstatistikHesap.DonemBaslangici(gun, Simdi));
    }

    // ------------------------------------------------------------------ Dağılımlar

    [Fact]
    public void SeviyeDagilimi_DortSeviyeninHepsiVar_SifirOlanlarDahil()
    {
        var liste = new[] { Uyari(seviye: 2), Uyari(seviye: 2), Uyari(seviye: 4) };
        var d = IstatistikHesap.SeviyeDagilimi(liste);

        Assert.Equal(new[] { "Acil", "Tehlike", "Dikkat", "Bilgi" }, d.Select(s => s.Etiket));
        Assert.Equal(new[] { 1, 0, 2, 0 }, d.Select(s => s.Sayi));
    }

    [Fact]
    public void TurDagilimi_CoktanAza_EsitlikteTanimSirasi()
    {
        var liste = new[] { Uyari(tur: "Sel"), Uyari(tur: "Deprem"), Uyari(tur: "Sel") };
        var d = IstatistikHesap.TurDagilimi(liste);

        Assert.Equal(AfetTurleri.Tumu.Length, d.Count);
        Assert.Equal(("Sel", 2), (d[0].Etiket, d[0].Sayi));
        Assert.Equal(("Deprem", 1), (d[1].Etiket, d[1].Sayi));
        Assert.Equal("Yangın", d[2].Etiket);   // 0 olanlar tanım sırasıyla
    }

    // ------------------------------------------------------------------ Trend

    [Fact]
    public void Trend_KisaDonemdeGunluk_BosGunlerSifirIleDoldurulur()
    {
        var tarihler = new[] { Simdi.AddDays(-6).AddHours(-2), Simdi, Simdi.AddHours(-1) };
        var (satirlar, birim) = IstatistikHesap.Trend(tarihler, IstatistikHesap.DonemBaslangici(7, Simdi), Simdi);

        Assert.Equal("gün", birim);
        Assert.Equal(7, satirlar.Count);                 // 26.11 – 02.12
        Assert.Equal(new[] { 1, 0, 0, 0, 0, 0, 2 }, satirlar.Select(s => s.Sayi));
        Assert.Equal("26.11", satirlar[0].Etiket);
    }

    [Fact]
    public void Trend_UzunDonemdeAylik()
    {
        var tarihler = new[] { new DateTime(2026, 1, 15), new DateTime(2026, 3, 1), new DateTime(2026, 3, 20) };
        var (satirlar, birim) = IstatistikHesap.Trend(tarihler, IstatistikHesap.DonemBaslangici(365, Simdi), Simdi);

        Assert.Equal("ay", birim);
        Assert.Equal(13, satirlar.Count);                // Aralık 2025 – Aralık 2026
        Assert.Equal(3, satirlar.Sum(s => s.Sayi));      // hiçbir uyarı kaybolmaz
        Assert.Equal(2, satirlar[3].Sayi);               // Mart 2026
    }

    [Fact]
    public void Trend_HicUyariYoksaBileBugunGosterilir()
    {
        var (satirlar, _) = IstatistikHesap.Trend(Array.Empty<DateTime>(), null, Simdi);
        Assert.Single(satirlar);
        Assert.Equal(0, satirlar[0].Sayi);
    }

    // ------------------------------------------------------------------ Pano hesabı

    [Fact]
    public void Hesapla_ToplamErisimVeOranlarDogru()
    {
        var genel = new GenelSayilar { VatandasSayisi = 5, AboneKullanici = 4, AktifAbonelik = 8, EpostaKanali = 5, AiTaslak = 0 };
        var uyarilar = new List<UyariErisimi>
        {
            Uyari(seviye: 4, ulasilan: 3, bolgeAbonesi: 3, eposta: 2, basarili: 1, basarisiz: 1),
            Uyari(seviye: 1, ulasilan: 0, bolgeAbonesi: 2),
            Uyari(seviye: 2, ulasilan: 2, bolgeAbonesi: 2, aktif: false)
        };
        var bolgeler = new List<BolgeIstatistigi> { new() { BolgeAdi = "A", AktifAbone = 3, AlanSayisi = 1 }, new() { BolgeAdi = "B" } };

        var p = IstatistikManager.Hesapla(30, IstatistikHesap.DonemBaslangici(30, Simdi), Simdi, genel, bolgeler, uyarilar);

        Assert.Equal(3, p.DonemUyari);
        Assert.Equal(1, p.KaldirilanUyari);
        Assert.Equal(5, p.ToplamErisim);
        Assert.Equal(1.7, p.OrtalamaErisim);
        Assert.Equal(80, p.AboneOrani);
        Assert.Equal(2, p.KullaniciBasinaAbonelik);
        Assert.Equal(50, p.EpostaBasariOrani);
        Assert.Null(p.AiGecerlilikOrani);                               // hiç AI taslağı yok → "—"
        Assert.Equal(new[] { 3, 5 }, p.KanalDagilimi.Select(k => k.Sayi)); // uygulama içi = 8 - 5
        Assert.Equal(2, p.Uyarilar[1].FiltrelenenKisi);
        // Seviye tercihi yüzünden kimseye ulaşmayan uyarı veri notunda açıklanır
        Assert.Contains(p.VeriUyarilari, n => n.Contains("1 uyarı hiçbir aboneye ulaşmadı") && n.Contains("en düşük seviye"));
        Assert.Contains(p.VeriUyarilari, n => n.Contains("1 bölgede hiç aktif abone yok"));
    }

    [Fact]
    public void Hesapla_BosVeritabanindaCokmez()
    {
        var p = IstatistikManager.Hesapla(0, null, Simdi, new GenelSayilar(), new(), new());

        Assert.Equal(0, p.DonemUyari);
        Assert.Null(p.OrtalamaErisim);
        Assert.Null(p.AboneOrani);
        Assert.Null(p.EpostaBasariOrani);
        Assert.Contains("uyarı yayınlanmadı", p.OzetCumleleri[0]);
    }

    // ------------------------------------------------------------------ CSV

    [Fact]
    public void Csv_AyiriciVeTirnakIcerenAlanTirnaklanir()
    {
        Assert.Equal("\"Bingöl; Merkez\"", CsvYazici.Alan("Bingöl; Merkez"));
        Assert.Equal("\"5\"\" kar\"", CsvYazici.Alan("5\" kar"));
        Assert.Equal("\"iki\nsatır\"", CsvYazici.Alan("iki\nsatır"));
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+90 555")]
    [InlineData("-cmd")]
    [InlineData("@SUM(A1)")]
    public void Csv_FormulEnjeksiyonunaKarsiTekTirnakEklenir(string tehlikeli)
    {
        Assert.Equal("'" + tehlikeli, CsvYazici.Alan(tehlikeli));
    }

    [Fact]
    public void Csv_SayiVeTarihBicimi_VeBosDeger()
    {
        Assert.Equal("-5", CsvYazici.Alan(-5));                       // sayı metin değil; tırnak eklenmez
        Assert.Equal("02.12.2026 15:30", CsvYazici.Alan(Simdi));
        Assert.Equal("", CsvYazici.Alan(null));
        Assert.Equal("Evet", CsvYazici.Alan(true));
    }

    [Fact]
    public void Csv_BomIleBaslarVeSatirlarCrlfIleAyrilir()
    {
        string csv = CsvYazici.Olustur(new[] { "A", "B" }, new[] { new object?[] { 1, "x" } });
        Assert.Equal("A;B\r\n1;x\r\n", csv);

        byte[] b = CsvYazici.Baytlar("ş");
        Assert.Equal(Encoding.UTF8.GetPreamble(), b.Take(3));
    }

    private static UyariErisimi Uyari(int seviye = 2, string tur = "Deprem", int ulasilan = 1, int bolgeAbonesi = 1,
                                      int eposta = 0, int basarili = 0, int basarisiz = 0, bool aktif = true) => new()
    {
        Baslik = "Test", AfetTuru = tur, Seviye = seviye, YayinTarihi = Simdi.AddDays(-1), AktifMi = aktif,
        UlasilanKisi = ulasilan, BolgeAbonesi = bolgeAbonesi, EpostaToplam = eposta,
        EpostaBasarili = basarili, EpostaBasarisiz = basarisiz, BolgeSayisi = 1
    };
}
