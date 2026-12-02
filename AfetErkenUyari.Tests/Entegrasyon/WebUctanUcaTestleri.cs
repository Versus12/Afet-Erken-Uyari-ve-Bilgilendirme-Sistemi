using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AfetErkenUyari.Tests.Entegrasyon;

/// <summary>
/// Uçtan uca HTTP testleri: tarayıcının yaptığı gibi sayfa ister, formu (CSRF jetonuyla) gönderir,
/// çerezle oturum açar. Kimlik doğrulama, rol tabanlı erişim ve pano / CSV birlikte denenir.
/// </summary>
[Collection("Veritabani")]
public class WebUctanUcaTestleri(TestOrtami o)
{
    private HttpClient YeniIstemci() => o.Fabrika.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    [Fact]
    public async Task AnaSayfaHerkeseAcik()
    {
        var yanit = await YeniIstemci().GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
    }

    [Theory]
    [InlineData("/Panel")]
    [InlineData("/Istatistik")]
    [InlineData("/Uyari")]
    [InlineData("/Istatistik/Disari?tablo=uyarilar")]
    public async Task GirisYapmayanGirisSayfasinaYonlendirilir(string adres)
    {
        var yanit = await YeniIstemci().GetAsync(adres);
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.StartsWith("/Hesap/Giris", yanit.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task CsrfJetonuOlmayanFormReddedilir()
    {
        var yanit = await YeniIstemci().PostAsync("/Hesap/Giris", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["KullaniciAdi"] = o.Vatandas.KullaniciAdi, ["Sifre"] = o.Sifre
        }));
        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }

    [Fact]
    public async Task VatandasPanoyaGiremez()
    {
        var istemci = YeniIstemci();
        await GirisYap(istemci, o.Vatandas.KullaniciAdi);

        Assert.Equal(HttpStatusCode.OK, (await istemci.GetAsync("/Panel")).StatusCode);
        var yanit = await istemci.GetAsync("/Istatistik");
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.StartsWith("/Hesap/ErisimEngellendi", yanit.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task YoneticiPanoyuGorurVeCsvIndirir()
    {
        var istemci = YeniIstemci();
        await GirisYap(istemci, o.Yonetici.KullaniciAdi);

        foreach (int gun in new[] { 7, 30, 90, 365, 0 })
        {
            var sayfa = await istemci.GetAsync("/Istatistik?gun=" + gun);
            Assert.Equal(HttpStatusCode.OK, sayfa.StatusCode);
            Assert.Contains("Yönetim Panosu ve İstatistik", await sayfa.Content.ReadAsStringAsync());
        }

        // Geçersiz dönem → varsayılan döneme yönlendirme (500 hatası değil)
        var gecersiz = await istemci.GetAsync("/Istatistik?gun=-5");
        Assert.Equal(HttpStatusCode.Redirect, gecersiz.StatusCode);
        Assert.Contains("gun=30", gecersiz.Headers.Location!.ToString());

        var csv = await istemci.GetAsync("/Istatistik/Disari?gun=0&tablo=bolgeler");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        byte[] b = await csv.Content.ReadAsByteArrayAsync();
        Assert.Equal(Encoding.UTF8.GetPreamble(), b.Take(3));
        string metin = Encoding.UTF8.GetString(b, 3, b.Length - 3);
        Assert.StartsWith("Bölge;Risk Seviyesi;Aktif Abone", metin);
        Assert.Contains(o.Bolge.BolgeAdi, metin);

        var yanlisTablo = await istemci.GetAsync("/Istatistik/Disari?tablo=kullanicilar");
        Assert.Equal(HttpStatusCode.Redirect, yanlisTablo.StatusCode);   // kullanıcı listesi dışa aktarılamaz
    }

    /// <summary>Giriş formunu açar, CSRF jetonunu alır, kullanıcı adı ve şifreyle gönderir.</summary>
    private async Task GirisYap(HttpClient istemci, string kullaniciAdi)
    {
        string html = await istemci.GetStringAsync("/Hesap/Giris");
        string jeton = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(jeton), "CSRF jetonu bulunamadı");

        var yanit = await istemci.PostAsync("/Hesap/Giris", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["KullaniciAdi"] = kullaniciAdi,
            ["Sifre"] = o.Sifre,
            ["__RequestVerificationToken"] = jeton
        }));
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);           // başarılı giriş yönlendirir
        Assert.DoesNotContain("/Hesap/Giris", yanit.Headers.Location!.ToString());
    }
}
