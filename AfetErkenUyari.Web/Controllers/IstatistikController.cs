using AfetErkenUyari.Web.Business;
using AfetErkenUyari.Web.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AfetErkenUyari.Web.Controllers;

/// <summary>
/// Hafta 12 · Yönetim panosu ve istatistik: abonelik/uyarı istatistikleri, grafikler, CSV dışa aktarma.
/// Yetki iki katmanda: [Authorize(Policy = "Yonetici")] + IstatistikManager içinde YoneticiOlmali().
/// </summary>
[Authorize(Policy = "Yonetici")]
public class IstatistikController(IstatistikManager istatistikManager) : TemelController
{
    public IActionResult Index(int gun = 30)
    {
        PanoVerisi? pano = null;
        if (Calistir(() => pano = istatistikManager.Pano(Kullanici, gun), out bool yasak)) return View(pano);
        if (yasak) return Yasak();
        return RedirectToAction(nameof(Index), new { gun = 30 });   // geçersiz dönem → varsayılan
    }

    /// <summary>CSV indir: tablo = "uyarilar" veya "bolgeler".</summary>
    public IActionResult Disari(int gun = 30, string tablo = "uyarilar")
    {
        (string DosyaAdi, byte[] Icerik) dosya = ("", Array.Empty<byte>());
        if (Calistir(() => dosya = istatistikManager.CsvDisaAktar(Kullanici, gun, tablo), out bool yasak))
            return File(dosya.Icerik, "text/csv; charset=utf-8", dosya.DosyaAdi);
        if (yasak) return Yasak();
        return RedirectToAction(nameof(Index), new { gun = 30 });
    }
}
