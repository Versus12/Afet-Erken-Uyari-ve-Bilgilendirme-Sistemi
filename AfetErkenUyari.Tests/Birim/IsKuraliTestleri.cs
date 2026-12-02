using AfetErkenUyari.Web.Business;
using AfetErkenUyari.Web.Entities;

namespace AfetErkenUyari.Tests.Birim;

/// <summary>
/// Önceki haftaların kritik iş kuralları: kimlik doğrulama (H5), doğrulama yardımcıları (H6-7),
/// harita API yanıtı (H9), yapay zekâ çıktı doğrulaması (H10), en yakın alan / Haversine (H11).
/// </summary>
public class IsKuraliTestleri
{
    // ------------------------------------------------------------------ H5 · şifre ve giriş kilidi

    [Theory]
    [InlineData("")]
    [InlineData("Kisa1")]            // 8 karakterden kısa
    [InlineData("tumukucuk1")]       // büyük harf yok
    [InlineData("TUMUBUYUK1")]       // küçük harf yok
    [InlineData("RakamYokkk")]       // rakam yok
    public void ZayifSifreReddedilir(string sifre)
    {
        Assert.Throws<IsKuraliHatasi>(() => KimlikDogrulamaManager.SifreKurallariniDogrula(sifre));
    }

    [Theory]
    [InlineData("Guclu123")]
    [InlineData("Çiçek2026")]        // Türkçe büyük harf de sayılır
    public void GucluSifreKabulEdilir(string sifre)
    {
        KimlikDogrulamaManager.SifreKurallariniDogrula(sifre);
    }

    [Fact]
    public void BesHataliDenemedenSonraHesapKilitlenir()
    {
        var takip = new GirisDenemeTakibi();
        for (int i = 1; i < GirisDenemeTakibi.MaksimumHataliDeneme; i++)
            Assert.Equal(GirisDenemeTakibi.MaksimumHataliDeneme - i, takip.HataliDenemeKaydet("ali"));

        Assert.Null(takip.KalanKilit("ali"));
        Assert.Equal(0, takip.HataliDenemeKaydet("ali"));          // 5. deneme → kilit
        Assert.NotNull(takip.KalanKilit("ALI"));                    // büyük/küçük harf duyarsız
        Assert.Null(takip.KalanKilit("veli"));                      // başka kullanıcı etkilenmez
    }

    [Fact]
    public void VatandasYoneticiIslemiYapamaz()
    {
        var vatandas = new AktifKullanici(1, "v", Roller.Vatandas);
        Assert.Throws<YetkisizErisimHatasi>(vatandas.YoneticiOlmali);
        new AktifKullanici(2, "y", Roller.Yonetici).YoneticiOlmali();
    }

    // ------------------------------------------------------------------ H6/H7 · doğrulama

    [Fact]
    public void MetinUzunlukSinirlariUygulanirVeBosluklarKirpilir()
    {
        Assert.Equal("Deprem", Dogrula.Metin("  Deprem  ", "Başlık", 5, 150));
        Assert.Throws<IsKuraliHatasi>(() => Dogrula.Metin("Dep", "Başlık", 5, 150));
        Assert.Throws<IsKuraliHatasi>(() => Dogrula.Metin(null, "Başlık", 5, 150));
    }

    [Theory]
    [InlineData(39.0, null)]          // yalnızca enlem
    [InlineData(91.0, 40.0)]          // enlem sınır dışı
    [InlineData(39.0, 181.0)]         // boylam sınır dışı
    public void HataliKoordinatReddedilir(double? enlem, double? boylam)
    {
        Assert.Throws<IsKuraliHatasi>(() => Dogrula.Koordinat((decimal?)enlem, (decimal?)boylam));
    }

    // ------------------------------------------------------------------ H9 · harita API yanıtı

    [Fact]
    public void NominatimYanitiAyristirilir()
    {
        var s = HaritaServisi.Ayristir("""[{"lat":"38.8847123","lon":"40.4939","display_name":"Bingöl, Türkiye"}]""", "Bingöl");
        Assert.Equal(38.884712m, s.Enlem);
        Assert.Equal(40.4939m, s.Boylam);
    }

    [Theory]
    [InlineData("[]")]                          // sonuç yok
    [InlineData("<html>hata</html>")]           // JSON değil
    [InlineData("""[{"display_name":"x"}]""")]  // koordinat yok
    public void BozukHaritaYanitiIsKuraliHatasiOlur(string json)
    {
        Assert.Throws<IsKuraliHatasi>(() => HaritaServisi.Ayristir(json, "x"));
    }

    // ------------------------------------------------------------------ H10 · AI çıktı doğrulama

    private static readonly List<Bolge> Bingol = new() { new Bolge { BolgeId = 1, Il = "Bingöl", Ilce = "Merkez", BolgeAdi = "Bingöl / Merkez" } };
    private const string Kaynak = "Bingöl merkezde 4,8 büyüklüğünde deprem oldu. Artçı sarsıntılar bekleniyor, vatandaşların dikkatli olması gerekir.";

    [Fact]
    public void GecerliAiCiktisiKabulEdilir()
    {
        var t = CiktiDogrulayici.JsonuDogrula("""
            {"uygun":true,"baslik":"Bingöl'de deprem","mesaj":"Bingöl'de 4,8 büyüklüğünde deprem oldu. Artçılara karşı dikkatli olun.","seviye":2,"afet_turu":"Deprem","gerekce":"artçı bekleniyor"}
            """, Kaynak, Bingol);
        Assert.True(t.Gecerli, string.Join(" | ", t.Hatalar));
    }

    [Fact]
    public void KaynaktaOlmayanSayiUydurmaSayilir()
    {
        var t = CiktiDogrulayici.JsonuDogrula("""
            {"uygun":true,"baslik":"Bingöl'de deprem","mesaj":"Bingöl'de 6,2 büyüklüğünde deprem oldu. 120 bina yıkıldı.","seviye":4,"afet_turu":"Deprem","gerekce":""}
            """, Kaynak, Bingol);
        Assert.False(t.Gecerli);
        Assert.Contains(t.Hatalar, h => h.Contains("6,2"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bu json değil")]
    [InlineData("""{"uygun":false,"gerekce":"reklam metni"}""")]
    public void BosBozukVeyaUygunOlmayanCiktiReddedilir(string? json)
    {
        Assert.False(CiktiDogrulayici.JsonuDogrula(json, Kaynak, Bingol).Gecerli);
    }

    [Fact]
    public void BolgeAdiGecmeyenMetinBolgeyeOzelSayilmaz()
    {
        var t = CiktiDogrulayici.JsonuDogrula("""
            {"uygun":true,"baslik":"Deprem uyarısı","mesaj":"Bölgenizde 4,8 büyüklüğünde deprem oldu. Dikkatli olun.","seviye":2,"afet_turu":"Deprem","gerekce":""}
            """, Kaynak, Bingol);
        Assert.Contains(t.Hatalar, h => h.Contains("bölgeye özel"));
    }

    [Fact]
    public void KuralTabanliYedekGecerliTaslakUretir()
    {
        var t = KuralTabanliOzetleyici.Olustur(Kaynak, Bingol, null);
        Assert.True(t.Gecerli, string.Join(" | ", t.Hatalar));
        Assert.Equal("Deprem", t.AfetTuru);
        Assert.Equal(2, t.Seviye);   // "bekleniyor" → Dikkat
    }

    [Fact]
    public void KurumAdindakiAcilKelimesiSeviyeyiAcilYapmaz()
    {
        var t = KuralTabanliOzetleyici.Olustur("Afet ve Acil Durum Yönetimi Başkanlığı duyurusu: Bingöl için kuvvetli rüzgâr bekleniyor.", Bingol, null);
        Assert.Equal("Fırtına", t.AfetTuru);
        Assert.NotEqual(4, t.Seviye);
    }

    // ------------------------------------------------------------------ H11 · Haversine

    [Fact]
    public void AyniNoktaArasiMesafeSifir()
    {
        Assert.Equal(0, KonumHesap.MesafeKm(38.88, 40.49, 38.88, 40.49), 6);
    }

    [Fact]
    public void BingolElazigMesafesiYaklasik()
    {
        // Bingöl (38.885, 40.498) – Elazığ (38.675, 39.223): kuş uçuşu ≈ 112 km
        double km = KonumHesap.MesafeKm(38.885, 40.498, 38.675, 39.223);
        Assert.InRange(km, 108, 116);
    }

    [Fact]
    public void MesafeSimetrik()
    {
        Assert.Equal(KonumHesap.MesafeKm(41.0, 29.0, 39.9, 32.8), KonumHesap.MesafeKm(39.9, 32.8, 41.0, 29.0), 9);
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(4.5, 60)]        // 4,5 km/sa yürüyüş hızı
    [InlineData(0.1, 2)]         // yukarı yuvarlanır (1,33 dk → 2)
    public void YurumeSuresiYukariYuvarlanir(double km, int dakika)
    {
        Assert.Equal(dakika, KonumHesap.YurumeDakika(km));
    }
}
