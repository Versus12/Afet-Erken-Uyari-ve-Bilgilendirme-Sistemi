namespace AfetErkenUyari.Web.Entities;

/// <summary>
/// Hafta 12 · Yönetim panosu ve istatistik modelleri.
/// Veritabanından gelen ham sayılar (GenelSayilar, BolgeIstatistigi, UyariErisimi) ve
/// iş katmanında bunlardan hesaplanan pano verisi (PanoVerisi) burada tanımlıdır.
/// </summary>
public class GenelSayilar
{
    public int VatandasSayisi { get; set; }        // aktif vatandaş hesabı
    public int AktifAbonelik { get; set; }         // aktif abonelik satırı (kullanıcı × bölge)
    public int AboneKullanici { get; set; }        // en az bir aktif aboneliği olan kişi
    public int EpostaKanali { get; set; }          // kanalı E-posta olan aktif abonelik
    public int YururlukteUyari { get; set; }       // şu an yayında olan uyarı (dönemden bağımsız)
    public int AiTaslak { get; set; }              // dönemde üretilen yapay zekâ taslağı
    public int AiGecerli { get; set; }             // bunlardan doğrulamayı geçen
}

/// <summary>Bir bölgenin abonelik / uyarı / toplanma alanı sayıları.</summary>
public class BolgeIstatistigi
{
    public int BolgeId { get; set; }
    public string BolgeAdi { get; set; } = "";
    public int RiskSeviyesi { get; set; }
    public int AktifAbone { get; set; }
    public int UyariSayisi { get; set; }           // dönemde bu bölgeye hedeflenen uyarı
    public int AlanSayisi { get; set; }
    public int ToplamKapasite { get; set; }
}

/// <summary>
/// Bir uyarının erişim bilgisi ("kaç kişiye ulaştı").
/// BolgeAbonesi: hedef bölgelerdeki aktif abone (tekil kişi).
/// UlasilanKisi: bunlardan uyarı seviyesi, kendi "en düşük seviye" tercihine uyanlar
///               = uyarıyı panelinde gören kişi sayısı (uygulama içi erişim).
/// Eposta*: Bildirimler tablosundaki gerçek gönderim kayıtları.
/// </summary>
public class UyariErisimi
{
    public int UyariId { get; set; }
    public string Baslik { get; set; } = "";
    public string AfetTuru { get; set; } = "";
    public int Seviye { get; set; }
    public DateTime YayinTarihi { get; set; }
    public DateTime? BitisTarihi { get; set; }
    public bool AktifMi { get; set; }
    public int BolgeSayisi { get; set; }
    public int BolgeAbonesi { get; set; }
    public int UlasilanKisi { get; set; }
    public int EpostaToplam { get; set; }
    public int EpostaBasarili { get; set; }
    public int EpostaBasarisiz { get; set; }

    public string SeviyeAdi => UyariSeviyeleri.Ad(Seviye);

    /// <summary>Seviye tercihi nedeniyle uyarıyı görmeyen abone sayısı.</summary>
    public int FiltrelenenKisi => BolgeAbonesi - UlasilanKisi;

    public string Durum(DateTime simdi) =>
        !AktifMi ? "Kaldırıldı" : (!BitisTarihi.HasValue || BitisTarihi.Value > simdi) ? "Yayında" : "Süresi doldu";
}

/// <summary>Grafiklerde bir çubuk: etiket + sayı.</summary>
public record SayimSatiri(string Etiket, int Sayi);

/// <summary>Panoda gösterilen her şey (iş katmanı hesaplar, sunum katmanı yalnızca gösterir).</summary>
public class PanoVerisi
{
    public int DonemGun { get; set; }                       // 0 = tüm zamanlar
    public DateTime? Baslangic { get; set; }
    public DateTime OlusturmaZamani { get; set; }
    public GenelSayilar Genel { get; set; } = new();

    public int DonemUyari { get; set; }
    public int KaldirilanUyari { get; set; }
    public int ToplamErisim { get; set; }                   // uyarı başına ulaşılan kişilerin toplamı
    public double? OrtalamaErisim { get; set; }             // uyarı yoksa null (0 değil!)
    public double? AboneOrani { get; set; }                 // abone kişi / vatandaş (%)
    public double? KullaniciBasinaAbonelik { get; set; }
    public int EpostaToplam { get; set; }
    public int EpostaBasarili { get; set; }
    public int EpostaBasarisiz { get; set; }
    public double? EpostaBasariOrani { get; set; }          // (%) gönderim kaydı yoksa null
    public double? AiGecerlilikOrani { get; set; }          // (%)

    public List<SayimSatiri> SeviyeDagilimi { get; set; } = new();
    public List<SayimSatiri> TurDagilimi { get; set; } = new();
    public List<SayimSatiri> Trend { get; set; } = new();
    public string TrendBirimi { get; set; } = "gün";        // "gün" veya "ay"
    public List<SayimSatiri> KanalDagilimi { get; set; } = new();
    public List<BolgeIstatistigi> Bolgeler { get; set; } = new();
    public List<UyariErisimi> Uyarilar { get; set; } = new();
    public List<string> OzetCumleleri { get; set; } = new();
    public List<string> VeriUyarilari { get; set; } = new(); // eksik/şüpheli veri notları

    public string DonemAdi => IstatistikDonemleri.Ad(DonemGun);
}

/// <summary>Panoda seçilebilen dönemler (gün). 0 = tüm zamanlar.</summary>
public static class IstatistikDonemleri
{
    public static readonly int[] Tumu = { 7, 30, 90, 365, 0 };

    public static string Ad(int gun) => gun switch
    {
        0 => "Tüm zamanlar",
        365 => "Son 1 yıl",
        _ => $"Son {gun} gün"
    };
}
