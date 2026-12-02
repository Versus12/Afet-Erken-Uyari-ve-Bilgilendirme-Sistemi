using AfetErkenUyari.Web.Business;
using AfetErkenUyari.Web.Data;
using AfetErkenUyari.Web.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace AfetErkenUyari.Tests.Entegrasyon;

/// <summary>
/// İş katmanı + veri katmanı + gerçek SQL Server birlikte (entegrasyon).
/// En kritik akış: abonelik → uyarı yayını → kime ulaştı → panoda doğru sayıldı mı?
/// </summary>
[Collection("Veritabani")]
public class VeritabaniEntegrasyonTestleri(TestOrtami o)
{
    [Fact]
    public void SifreHashliSaklanir_DogruSifreyleGirilir_YanlisSifreReddedilir()
    {
        o.Servis(sp =>
        {
            var k = sp.GetRequiredService<KullaniciRepository>().KullaniciAdiIleGetir(o.Vatandas.KullaniciAdi)!;
            Assert.NotEqual(o.Sifre, k.SifreHash);
            Assert.StartsWith("$2", k.SifreHash);                     // BCrypt biçimi (tuz içinde)

            var kimlik = sp.GetRequiredService<KimlikDogrulamaManager>();
            Assert.Equal(k.Id, kimlik.GirisYap(o.Vatandas.KullaniciAdi, o.Sifre).Id);
            var hata = Assert.Throws<IsKuraliHatasi>(() => kimlik.GirisYap(o.Vatandas.KullaniciAdi, "Yanlis12345"));
            Assert.Contains("hatalı", hata.Message);
            kimlik.GirisYap(o.Vatandas.KullaniciAdi, o.Sifre);        // sayacı sıfırla
            return 0;
        });
    }

    [Fact]
    public void AyniKullaniciAdiylaIkinciKayitYapilamaz()
    {
        o.Servis(sp => Assert.Throws<IsKuraliHatasi>(() =>
            sp.GetRequiredService<KimlikDogrulamaManager>().KayitOl(o.Vatandas.KullaniciAdi, "baska@ornek.test", o.Sifre, o.Sifre)));
    }

    [Fact]
    public void VatandasUyariYayinlayamaz_VePanoyuGoremez()
    {
        o.Servis(sp =>
        {
            Assert.Throws<YetkisizErisimHatasi>(() => sp.GetRequiredService<UyariManager>().Yayinla(o.Vatandas, YeniUyari(4)));
            Assert.Throws<YetkisizErisimHatasi>(() => sp.GetRequiredService<IstatistikManager>().Pano(o.Vatandas, 30));
            return 0;
        });
    }

    [Fact]
    public void SeviyeTercihi_UyariErisiminiVePanoyuDogruEtkiler()
    {
        o.Servis(sp =>
        {
            // Vatandaş test bölgesine "en az Tehlike (3)" tercihiyle abone olur; ikinci kez abone olamaz.
            var abonelik = sp.GetRequiredService<AbonelikManager>();
            abonelik.AboneOl(o.Vatandas, o.Bolge.BolgeId, BildirimKanallari.Uygulama, 3);
            Assert.Throws<IsKuraliHatasi>(() => abonelik.AboneOl(o.Vatandas, o.Bolge.BolgeId, BildirimKanallari.Uygulama, 1));

            var uyariManager = sp.GetRequiredService<UyariManager>();
            var dikkat = uyariManager.Yayinla(o.Yonetici, YeniUyari(2));   // seviye 2 < 3 → ulaşmamalı
            var acil = uyariManager.Yayinla(o.Yonetici, YeniUyari(4));     // seviye 4 ≥ 3 → ulaşmalı

            Assert.Equal(0, dikkat.AliciSayisi);
            Assert.Equal(1, acil.AliciSayisi);

            var gordukleri = uyariManager.Uyarilarim(o.Vatandas).Select(u => u.UyariId).ToList();
            Assert.Contains(acil.UyariId, gordukleri);
            Assert.DoesNotContain(dikkat.UyariId, gordukleri);

            // Pano aynı kuralla sayıyor mu? (Panoyu besleyen veri = uyarının gerçekten görüldüğü kural)
            var pano = sp.GetRequiredService<IstatistikManager>().Pano(o.Yonetici, 7);
            var pDikkat = pano.Uyarilar.Single(u => u.UyariId == dikkat.UyariId);
            var pAcil = pano.Uyarilar.Single(u => u.UyariId == acil.UyariId);
            Assert.Equal((1, 0, 1), (pDikkat.BolgeAbonesi, pDikkat.UlasilanKisi, pDikkat.FiltrelenenKisi));
            Assert.Equal((1, 1, 0), (pAcil.BolgeAbonesi, pAcil.UlasilanKisi, pAcil.FiltrelenenKisi));

            var bolge = pano.Bolgeler.Single(b => b.BolgeId == o.Bolge.BolgeId);
            Assert.Equal(1, bolge.AktifAbone);
            Assert.Equal(2, bolge.UyariSayisi);
            Assert.Equal(0, bolge.AlanSayisi);

            // Abonelik durdurulursa erişim 0'a düşer (pano bugünkü aboneliklere bakar)
            var ab = abonelik.Aboneliklerim(o.Vatandas).Single(a => a.BolgeId == o.Bolge.BolgeId);
            abonelik.TercihGuncelle(o.Vatandas, ab.AbonelikId, BildirimKanallari.Uygulama, 3, aktifMi: false);
            var pano2 = sp.GetRequiredService<IstatistikManager>().Pano(o.Yonetici, 7);
            Assert.Equal(0, pano2.Uyarilar.Single(u => u.UyariId == acil.UyariId).UlasilanKisi);
            abonelik.AbonelikIptal(o.Vatandas, ab.AbonelikId);
            return 0;
        });
    }

    [Fact]
    public void GecersizUyariYayinlanmaz()
    {
        o.Servis(sp =>
        {
            var m = sp.GetRequiredService<UyariManager>();
            var bolgesiz = YeniUyari(2); bolgesiz.BolgeIdleri.Clear();
            Assert.Throws<IsKuraliHatasi>(() => m.Yayinla(o.Yonetici, bolgesiz));

            var gecmisBitis = YeniUyari(2); gecmisBitis.BitisTarihi = DateTime.Now.AddHours(-1);
            Assert.Throws<IsKuraliHatasi>(() => m.Yayinla(o.Yonetici, gecmisBitis));

            var cokUzun = YeniUyari(2); cokUzun.BitisTarihi = DateTime.Now.AddDays(UyariManager.MaksimumGecerlilikGun + 1);
            Assert.Throws<IsKuraliHatasi>(() => m.Yayinla(o.Yonetici, cokUzun));

            var gecersizSeviye = YeniUyari(9);
            Assert.Throws<IsKuraliHatasi>(() => m.Yayinla(o.Yonetici, gecersizSeviye));
            return 0;
        });
    }

    private Uyari YeniUyari(int seviye) => new()
    {
        Baslik = "Test uyarısı " + o.Ek,
        Mesaj = "Otomatik test tarafından oluşturuldu; test bitince silinir.",
        AfetTuru = "Deprem",
        Seviye = seviye,
        BolgeIdleri = new List<int> { o.Bolge.BolgeId },
        BitisTarihi = DateTime.Now.AddDays(1)
    };
}
