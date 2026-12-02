using System;
using System.Collections.Generic;
using System.Linq;
using afet_erken_uyarı_ve_bilgilendirme_sistemi.Business;
using afet_erken_uyarı_ve_bilgilendirme_sistemi.Entities;
using Xunit;

namespace AfetErkenUyari.Masaustu.Tests
{
    /// <summary>
    /// Masaüstü sürümün iş kuralları web sürümünden ayrı bir kopyadır; aynı kurallar burada da test edilir
    /// ki iki sürüm birbirinden habersiz farklılaşmasın (regresyon). Veritabanı gerekmez.
    /// </summary>
    public class MasaustuIsKuraliTestleri
    {
        private static readonly DateTime Simdi = new DateTime(2026, 12, 2, 15, 30, 0);

        // ---------------------------------------------------------------- Hafta 12 · istatistik

        [Fact]
        public void Yuzde_PaydaSifirsaNull()
        {
            Assert.Null(IstatistikHesap.Yuzde(0, 0));
            Assert.Equal(33.3, IstatistikHesap.Yuzde(1, 3));
        }

        [Fact]
        public void DonemBaslangici_GecersizDonemReddedilir()
        {
            Assert.Equal(new DateTime(2026, 11, 26), IstatistikHesap.DonemBaslangici(7, Simdi));
            Assert.Null(IstatistikHesap.DonemBaslangici(0, Simdi));
            Assert.Throws<IsKuraliHatasi>(() => IstatistikHesap.DonemBaslangici(-1, Simdi));
        }

        [Fact]
        public void Trend_BosGunlerSifirla_UzunDonemAylik()
        {
            string birim;
            var gunluk = IstatistikHesap.Trend(new[] { Simdi }, IstatistikHesap.DonemBaslangici(7, Simdi), Simdi, out birim);
            Assert.Equal("gün", birim);
            Assert.Equal(new[] { 0, 0, 0, 0, 0, 0, 1 }, gunluk.Select(s => s.Sayi));

            var aylik = IstatistikHesap.Trend(new[] { new DateTime(2026, 3, 5) }, IstatistikHesap.DonemBaslangici(365, Simdi), Simdi, out birim);
            Assert.Equal("ay", birim);
            Assert.Equal(13, aylik.Count);
            Assert.Equal(1, aylik.Sum(s => s.Sayi));
        }

        [Fact]
        public void Hesapla_WebSurumuyleAyniSonuc()
        {
            var genel = new GenelSayilar { VatandasSayisi = 5, AboneKullanici = 4, AktifAbonelik = 8, EpostaKanali = 5 };
            var uyarilar = new List<UyariErisimi>
            {
                new UyariErisimi { AfetTuru = "Deprem", Seviye = 4, YayinTarihi = Simdi, AktifMi = true, UlasilanKisi = 3, BolgeAbonesi = 3, EpostaToplam = 2, EpostaBasarili = 1, EpostaBasarisiz = 1 },
                new UyariErisimi { AfetTuru = "Sel", Seviye = 1, YayinTarihi = Simdi, AktifMi = true, UlasilanKisi = 0, BolgeAbonesi = 2 },
                new UyariErisimi { AfetTuru = "Deprem", Seviye = 2, YayinTarihi = Simdi, AktifMi = false, UlasilanKisi = 2, BolgeAbonesi = 2 }
            };
            var p = IstatistikManager.Hesapla(30, IstatistikHesap.DonemBaslangici(30, Simdi), Simdi, genel, new List<BolgeIstatistigi>(), uyarilar);

            Assert.Equal(5, p.ToplamErisim);
            Assert.Equal(1.7, p.OrtalamaErisim);
            Assert.Equal(80, p.AboneOrani);
            Assert.Equal(50, p.EpostaBasariOrani);
            Assert.Equal(1, p.KaldirilanUyari);
            Assert.Equal(new[] { 1, 0, 1, 1 }, p.SeviyeDagilimi.Select(s => s.Sayi));
            Assert.Equal("Deprem", p.TurDagilimi[0].Etiket);
        }

        [Fact]
        public void Csv_TirnakAyiriciVeFormulEnjeksiyonu()
        {
            Assert.Equal("\"a;b\"", CsvYazici.Alan("a;b"));
            Assert.Equal("'=HYPERLINK(1)", CsvYazici.Alan("=HYPERLINK(1)"));
            Assert.Equal("-5", CsvYazici.Alan(-5));
            Assert.Equal("Uyarı No;Başlık\r\n1;\"x\"\"y\"\r\n",
                CsvYazici.Olustur(new[] { "Uyarı No", "Başlık" }, new[] { new object[] { 1, "x\"y" } }));
        }

        // ---------------------------------------------------------------- Hafta 5 · şifre ve yetki

        [Theory]
        [InlineData("kisa1A")]
        [InlineData("tumukucuk1")]
        [InlineData("BUYUKHARF1")]
        [InlineData("RakamYokkk")]
        public void ZayifSifreReddedilir(string sifre)
        {
            Assert.Throws<IsKuraliHatasi>(() => KimlikDogrulamaManager.SifreKurallariniDogrula(sifre));
        }

        [Fact]
        public void OturumYoksaVeyaVatandassaPanoAcilmaz()
        {
            Oturum.Kapat();
            Assert.Throws<YetkisizErisimHatasi>(() => new IstatistikManager().Pano(30));

            Oturum.Baslat(new Kullanici { Id = 1, KullaniciAdi = "v", Rol = Roller.Vatandas });
            Assert.Throws<YetkisizErisimHatasi>(() => new IstatistikManager().Pano(30));
            Oturum.Kapat();
        }

        // ---------------------------------------------------------------- Hafta 10 · AI doğrulama

        [Fact]
        public void UydurmaSayiliAiCiktisiReddedilir_KuralTabanliYedekGecerli()
        {
            var bolgeler = new List<Bolge> { new Bolge { BolgeId = 1, Il = "Bingöl", Ilce = "Merkez", BolgeAdi = "Bingöl / Merkez" } };
            const string kaynak = "Bingöl merkezde 4,8 büyüklüğünde deprem oldu. Artçı sarsıntılar bekleniyor.";

            var uydurma = CiktiDogrulayici.JsonuDogrula(
                "{\"uygun\":true,\"baslik\":\"Bingöl'de deprem\",\"mesaj\":\"Bingöl'de 6,1 büyüklüğünde deprem oldu. Dikkatli olun.\",\"seviye\":3,\"afet_turu\":\"Deprem\",\"gerekce\":\"\"}",
                kaynak, bolgeler);
            Assert.False(uydurma.Gecerli);

            var yedek = KuralTabanliOzetleyici.Olustur(kaynak, bolgeler, null);
            Assert.True(yedek.Gecerli, string.Join(" | ", yedek.Hatalar));
        }

        // ---------------------------------------------------------------- Hafta 11 · Haversine

        [Fact]
        public void HaversineBilinenMesafeler()
        {
            Assert.Equal(0, KonumHesap.MesafeKm(38.88, 40.49, 38.88, 40.49), 6);
            Assert.InRange(KonumHesap.MesafeKm(41.0082, 28.9784, 39.9334, 32.8597), 345, 355);   // İstanbul – Ankara ≈ 349 km
            Assert.Equal(60, KonumHesap.YurumeDakika(4.5));
            Assert.Throws<IsKuraliHatasi>(() => KonumHesap.Dogrula(95m, 40m));
        }
    }
}
